using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Quỹ tiền › Tiền gửi › Đối chiếu: Quản lý và Thu ngân tick các khoản thu bằng thẻ / QR đã về tài khoản ngân hàng
// rồi bấm Xác nhận. Bỏ đối chiếu chỉ Quản lý được làm. Mọi thao tác đều qua popup xác nhận và ghi nhật ký.
[Authorize(Roles = "QuanLy,ThuNgan")]
public class TienGuiController(NhaHangDbContext db) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private bool LaQuanLy => User.IsInRole("QuanLy");

    public async Task<IActionResult> Index()
    {
        await TheNganHangUtil.DamBaoMacDinhAsync(db);
        ViewBag.DsThe = await db.TheNganHangs.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync();
        ViewBag.LaQuanLy = LaQuanLy;
        return View();
    }

    // Dữ liệu lưới (gọi lại mỗi lần đổi bộ lọc hoặc bấm Nạp).
    [HttpGet]
    public async Task<IActionResult> DuLieu(DateTime? tuNgay, DateTime? denNgay, string? the, string? trangThai)
    {
        var dk = DoiChieuTienGuiUtil.ChuanHoa(tuNgay, denNgay, the, trangThai);
        var ds = await DoiChieuTienGuiUtil.LayDanhSachAsync(db, dk);
        return Json(new
        {
            tuNgay = dk.TuNgay.ToString("yyyy-MM-dd"), denNgay = dk.DenNgay.ToString("yyyy-MM-dd"), trangThai = dk.TrangThai,
            tong = ds.Sum(x => x.SoTien), soDong = ds.Count,
            dong = ds.Select(x => new
            {
                id = x.Id, soChungTu = x.SoChungTu, loaiGiaoDich = x.LoaiGiaoDich, the = x.The, ngayGio = x.NgayGio, soTien = x.SoTien,
                daDoiChieu = x.DaDoiChieu, nguoiDoiChieu = x.NguoiDoiChieu, doiChieuLuc = x.DoiChieuLuc, hoaDonId = x.HoaDonId,
                nguoiThu = x.NguoiThu
            })
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhan([FromForm] int[] ids)
    {
        if (ids == null || ids.Length == 0) return BadRequest(new { thongBao = "Hãy tick chọn ít nhất một giao dịch cần đối chiếu." });
        var so = await DoiChieuTienGuiUtil.DatTrangThaiAsync(db, ids, true, NhanVienId);
        if (so == 0) return BadRequest(new { thongBao = "Các giao dịch đã chọn đều đã được đối chiếu trước đó. Hãy bấm Nạp để xem dữ liệu mới nhất." });
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"Đối chiếu tiền gửi: xác nhận {so} giao dịch");
        await db.SaveChangesAsync();
        return Json(new { so, thongBao = $"Đã xác nhận đối chiếu {so} giao dịch." + (so < ids.Length ? $" {ids.Length - so} giao dịch đã được người khác đối chiếu trước." : "") });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "QuanLy")]
    public async Task<IActionResult> BoDoiChieu([FromForm] int[] ids)
    {
        if (ids == null || ids.Length == 0) return BadRequest(new { thongBao = "Hãy tick chọn ít nhất một giao dịch cần bỏ đối chiếu." });
        var so = await DoiChieuTienGuiUtil.DatTrangThaiAsync(db, ids, false, NhanVienId);
        if (so == 0) return BadRequest(new { thongBao = "Các giao dịch đã chọn đều chưa đối chiếu. Hãy bấm Nạp để xem dữ liệu mới nhất." });
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"Đối chiếu tiền gửi: bỏ đối chiếu {so} giao dịch");
        await db.SaveChangesAsync();
        return Json(new { so, thongBao = $"Đã bỏ đối chiếu {so} giao dịch." });
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay, string? the, string? trangThai)
    {
        var dk = DoiChieuTienGuiUtil.ChuanHoa(tuNgay, denNgay, the, trangThai);
        var ds = await DoiChieuTienGuiUtil.LayDanhSachAsync(db, dk);
        var tenThe = dk.The switch
        {
            null => "Tất cả",
            "0" => "Chưa gắn tài khoản",
            _ => int.TryParse(dk.The, out var id) ? await db.TheNganHangs.Where(x => x.Id == id).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Tất cả" : "Tất cả"
        };
        var file = DoiChieuTienGuiUtil.XuatExcel(ds, dk, tenThe, await TenNhaHangAsync());
        return File(file, LoaiXlsx, $"DoiChieuTienGui_{dk.TuNgay:yyyyMMdd}_{dk.DenNgay:yyyyMMdd}.xlsx");
    }

    // Popup hóa đơn chi tiết (bấm số chứng từ HDxxxxxx màu xanh).
    [HttpGet]
    public async Task<IActionResult> HoaDon(int id)
    {
        var hd = await DoiChieuTienGuiUtil.ChiTietHoaDonAsync(db, id);
        return hd == null ? NotFound(new { thongBao = "Không tìm thấy hóa đơn." }) : Json(hd);
    }

    [HttpGet]
    public async Task<IActionResult> XuatHoaDon(int id)
    {
        var hd = await DoiChieuTienGuiUtil.ChiTietHoaDonAsync(db, id);
        if (hd == null) { this.BaoLoi("Không tìm thấy hóa đơn."); return RedirectToAction(nameof(Index)); }
        return File(DoiChieuTienGuiUtil.XuatHoaDon(hd, await TenNhaHangAsync()), LoaiXlsx, $"HoaDon_HD{id:D6}.xlsx");
    }

    // Popup phiếu thu / chi tiền đặt cọc (bấm số chứng từ NTTKxxxxxx).
    [HttpGet]
    public async Task<IActionResult> PhieuThu(int id)
    {
        var pt = await DoiChieuTienGuiUtil.ChiTietPhieuThuAsync(db, id);
        return pt == null ? NotFound(new { thongBao = "Không tìm thấy phiếu thu." }) : Json(pt);
    }

    private async Task<string> TenNhaHangAsync() =>
        await db.CauHinhNhaHangs.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Enkanomiya";
}
