using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaHangMVC.DAL;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Services.Ai;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Quản lý được gọi AI và duyệt, nhân viên khác không thể gọi endpoint này.
[Authorize(Roles = "QuanLy")]
public class NhanDienThucDonController(
    PhienNhanDienDAL dal, INhanDienThucDonService ai,
    ILogger<NhanDienThucDonController> nhatKy) : CoSoController
{
    // Trang chính: liệt kê phiên AI và mở pop-up tải ảnh thực đơn.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.AiDaCauHinh = ai.DaCauHinh();
        return View(await dal.LayDanhSachAsync());
    }

    // Kiểm tra định dạng ảnh thật bằng chữ ký tệp, không tin MIME client gửi lên.
    private static string? LayLoaiAnh(byte[] anh)
    {
        if (anh.Length >= 3 && anh[0] == 0xFF && anh[1] == 0xD8 && anh[2] == 0xFF)
            return "image/jpeg";
        if (anh.Length >= 8 && anh.AsSpan(0, 8).SequenceEqual(
            new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return "image/png";
        if (anh.Length >= 12 && System.Text.Encoding.ASCII.GetString(anh, 0, 4) == "RIFF" &&
            System.Text.Encoding.ASCII.GetString(anh, 8, 4) == "WEBP")
            return "image/webp";
        return null;
    }

    // API AI không tự nhập món; toàn bộ kết quả được lưu thành phiên chờ Quản lý duyệt.
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> TaiAnh(IFormFile? tepAnh, CancellationToken huy)
    {
        if (!ai.DaCauHinh())
        {
            this.BaoLoi("AI chưa được bật hoặc máy chủ chưa cấu hình API Key.");
            return RedirectToAction(nameof(Index));
        }
        if (tepAnh == null || tepAnh.Length < 1 || tepAnh.Length > 5 * 1024 * 1024)
        {
            this.BaoLoi("Chọn ảnh JPEG, PNG hoặc WebP tối đa 5 MB.");
            return RedirectToAction(nameof(Index));
        }
        try
        {
            await using var luong = tepAnh.OpenReadStream();
            using var boNho = new MemoryStream();
            await luong.CopyToAsync(boNho, huy);
            var anh = boNho.ToArray();
            var loai = LayLoaiAnh(anh);
            if (loai == null) throw new ArgumentException("File không phải ảnh JPEG, PNG hoặc WebP hợp lệ.");
            var ketQua = await ai.NhanDienAsync(anh, loai, huy);
            var tenFile = Path.GetFileName(tepAnh.FileName.Replace('\\', '/'));
            if (string.IsNullOrWhiteSpace(tenFile)) tenFile = "thuc-don.jpg";
            // Không lưu ảnh hoặc khóa API; chỉ lưu mã băm và các món được đề xuất.
            var phien = new PhienNhanDienThucDon
            {
                NhanVienId = NhanVienId,
                TenTep = tenFile[..Math.Min(tenFile.Length, 150)],
                MaBamAnh = Convert.ToHexString(SHA256.HashData(anh)),
                MoHinh = ai.LayTenMoHinh(),
                CacDong = ketQua.Mons.Select(m => new DongNhanDienThucDon
                {
                    Ten = KiemTraUtil.ChuanHoa(m.Ten, 120),
                    GiaDuKien = m.Gia is >= 0 and <= 999999999999m ? m.Gia : null,
                    DonVi = string.IsNullOrWhiteSpace(m.DonVi) ? "Suất" : KiemTraUtil.ChuanHoa(m.DonVi, 30),
                    LoaiMon = m.Loai is "Món ăn" or "Đồ uống" ? m.Loai : "Chưa rõ",
                    Nhom = KiemTraUtil.ChuanHoa(m.Nhom, 60)
                }).Where(x => x.Ten.Length > 0).Take(25).ToList()
            };
            if (phien.CacDong.Count == 0)
                throw new InvalidOperationException("Không tìm thấy tên món đọc được từ ảnh.");
            var maPhien = await dal.TaoPhienAsync(phien, huy);
            this.ThanhCong($"AI đề xuất {phien.CacDong.Count} món. Vui lòng kiểm tra từng món trước khi lưu.");
            return RedirectToAction(nameof(XemPhien), new { id = maPhien });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or
            System.Text.Json.JsonException or HttpRequestException or TaskCanceledException)
        {
            this.BaoLoi("Không thể nhận diện thực đơn: " + ex.Message);
            return RedirectToAction(nameof(Index));
        }
    }

    // Hiển thị kết quả gợi ý để Quản lý sửa tên, giá, loại, đơn vị trước khi duyệt.
    [HttpGet]
    public async Task<IActionResult> XemPhien(long id)
    {
        var phien = await dal.LayChiTietAsync(id);
        return phien == null ? NotFound() : View(phien);
    }

    // Chỉ lưu những dòng người quản lý đánh dấu, trong một giao dịch có thể rollback.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duyet(YeuCauDuyetAi yeuCau, CancellationToken huy)
    {
        if (yeuCau.CacDong.Count > 25)
        {
            this.BaoLoi("Phiên nhận diện có quá nhiều dòng.");
            return RedirectToAction(nameof(XemPhien), new { id = yeuCau.PhienId });
        }
        try
        {
            var soMon = await dal.DuyetAsync(yeuCau, NhanVienId, huy);
            this.ThanhCong($"Đã lưu {soMon} món đã được kiểm tra vào thực đơn.");
            return RedirectToAction("ThucDon", "QuanLy");
        }
        catch (InvalidOperationException ex)
        {
            this.BaoLoi("Không thể duyệt thực đơn: " + ex.Message);
            return RedirectToAction(nameof(XemPhien), new { id = yeuCau.PhienId });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Không lộ SQL hoặc thông tin hạ tầng ra trình duyệt khi giao dịch lỗi.
            nhatKy.LogError(ex, "Lỗi khi duyệt phiên AI {PhienId}", yeuCau.PhienId);
            this.BaoLoi("Máy chủ không thể lưu món. Giao dịch không được xác nhận; vui lòng kiểm tra lại.");
            return RedirectToAction(nameof(XemPhien), new { id = yeuCau.PhienId });
        }
    }
}
