using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Quỹ tiền (một mục trên menu, giống CUKCUK): chọn quỹ Tiền mặt / Tiền gửi, mỗi quỹ có các tab
// Thu, chi tiền · (Đối chiếu - chỉ tiền gửi, ở TienGuiController) · Sổ chi tiết. Chỉ Quản lý.
[Authorize(Roles = "QuanLy")]
public class QuyTienController(NhaHangDbContext db) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public async Task<IActionResult> Index(string? quy, string? tab)
    {
        var tenQuy = QuyTienUtil.TenQuy(quy);
        ViewBag.Quy = tenQuy;
        ViewBag.Tab = tab == "so-chi-tiet" ? "so-chi-tiet" : "thu-chi";
        await TheNganHangUtil.DamBaoMacDinhAsync(db);
        ViewBag.DsThe = await db.TheNganHangs.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync();
        ViewBag.DsDoiTuong = (await db.KhachHangs.AsNoTracking().Select(x => x.Ten).ToListAsync())
            .Concat(await db.NhanViens.AsNoTracking().Select(x => x.HoTen).ToListAsync()).Distinct().OrderBy(x => x).Take(500).ToList();
        return View();
    }

    private static (DateTime Tu, DateTime Den) KhoangNgay(DateTime? tuNgay, DateTime? denNgay)
    {
        var tu = (tuNgay ?? DateTime.Today).Date;
        var den = (denNgay ?? tu).Date;
        return den < tu ? (den, tu) : (tu, den);
    }

    [HttpGet]
    public async Task<IActionResult> DuLieu(string? quy, DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var ds = await QuyTienUtil.LayPhieuAsync(db, QuyTienUtil.TenQuy(quy), tu, den);
        return Json(new
        {
            dong = ds.Select(x => new
            {
                khoa = x.Khoa, ngay = x.Ngay, soChungTu = x.SoChungTu, loaiChungTu = x.LoaiChungTu, loai = x.Loai, soTien = x.SoTien,
                doiTuong = x.DoiTuong, lyDo = x.LyDo, nguoiLap = x.NguoiLap, taiKhoan = x.TaiKhoan, theId = x.TheId, tuDong = x.TuDong,
                chiTiet = x.ChiTiet.Select(c => new { dienGiai = c.DienGiai, soTien = c.SoTien, mucThuChi = c.MucThuChi })
            })
        });
    }

    [HttpGet]
    public async Task<IActionResult> SoChiTiet(string? quy, DateTime? tuNgay, DateTime? denNgay, string? the)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var s = await QuyTienUtil.LaySoChiTietAsync(db, QuyTienUtil.TenQuy(quy), tu, den, the);
        return Json(new
        {
            dauKy = s.DauKy, tongThu = s.TongThu, tongChi = s.TongChi, cuoiKy = s.CuoiKy,
            dong = s.Dong.Select(x => new { ngay = x.Ngay, soChungTu = x.SoChungTu, dienGiai = x.DienGiai, doiTuong = x.DoiTuong, taiKhoan = x.TaiKhoan, thu = x.Thu, chi = x.Chi, ton = x.Ton, khoa = x.Khoa })
        });
    }

    [HttpGet]
    public async Task<IActionResult> SoMoi(string? quy, string? loai) =>
        Json(new { so = await QuyTienUtil.SoChungTuTiepTheoAsync(db, QuyTienUtil.TenQuy(quy), loai == "Chi" ? "Chi" : "Thu") });

    public sealed class DongGui { public string? DienGiai { get; set; } public decimal SoTien { get; set; } public string? MucThuChi { get; set; } }
    public sealed class PhieuGui
    {
        public int Id { get; set; } public string? Quy { get; set; } public string? Loai { get; set; } public DateTime Ngay { get; set; }
        public string? SoChungTu { get; set; } public string? DoiTuong { get; set; } public string? LyDo { get; set; } public int? TheNganHangId { get; set; }
        public List<DongGui> Dong { get; set; } = [];
    }

    // Thêm / sửa phiếu thu, chi (JSON). Phiếu tự sinh từ thu cọc của Thu ngân không sửa ở đây.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu([FromForm] string duLieu)
    {
        PhieuGui? p;
        try { p = JsonSerializer.Deserialize<PhieuGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return BadRequest(new { thongBao = "Dữ liệu phiếu không hợp lệ." });
        var quy = QuyTienUtil.TenQuy(p.Quy);
        if (p.Loai is not ("Thu" or "Chi")) return BadRequest(new { thongBao = "Loại phiếu không hợp lệ." });
        if (p.Ngay == default || p.Ngay > DateTime.Now.AddDays(1) || p.Ngay.Year < 2000) return BadRequest(new { thongBao = "Ngày chứng từ không hợp lệ." });
        var soCt = KiemTraUtil.ChuanHoa(p.SoChungTu, 20).ToUpperInvariant();
        if (soCt.Length == 0) return BadRequest(new { thongBao = "Số chứng từ là bắt buộc." });
        if (!System.Text.RegularExpressions.Regex.IsMatch(soCt, @"^[A-Z0-9_./-]{1,20}$")) return BadRequest(new { thongBao = "Số chứng từ chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự)." });
        var lyDo = KiemTraUtil.ChuanHoa(p.LyDo, 250);
        if (lyDo.Length == 0) return BadRequest(new { thongBao = "Lý do là bắt buộc." });
        var doiTuong = KiemTraUtil.ChuanHoa(p.DoiTuong, 120);
        var dong = p.Dong.Select(x => new { DienGiai = KiemTraUtil.ChuanHoa(x.DienGiai, 250), x.SoTien, Muc = KiemTraUtil.ChuanHoa(x.MucThuChi, 60) })
            .Where(x => x.DienGiai.Length > 0 || x.SoTien != 0).ToList();
        if (dong.Count == 0) return BadRequest(new { thongBao = "Phiếu cần ít nhất một dòng chi tiết (diễn giải và số tiền)." });
        for (var i = 0; i < dong.Count; i++)
        {
            if (dong[i].DienGiai.Length == 0) return BadRequest(new { thongBao = $"Dòng {i + 1}: diễn giải là bắt buộc." });
            if (dong[i].SoTien <= 0 || dong[i].SoTien > 100_000_000_000m) return BadRequest(new { thongBao = $"Dòng {i + 1}: số tiền phải lớn hơn 0." });
        }
        if (quy == QuyTienUtil.TienGui)
        {
            if (p.TheNganHangId is not int theId || !await db.TheNganHangs.AnyAsync(x => x.Id == theId && x.Loai == TheNganHang.LoaiQr))
                return BadRequest(new { thongBao = "Phiếu tiền gửi cần chọn tài khoản ngân hàng (khai báo tại Danh mục › Chức năng nhân viên › Thu ngân)." });
        }
        if (await db.GiaoDichQuys.AnyAsync(x => x.SoChungTu == soCt && x.Id != p.Id)) return BadRequest(new { thongBao = $"Số chứng từ {soCt} đã tồn tại." });

        GiaoDichQuy? g = null;
        if (p.Id > 0)
        {
            g = await db.GiaoDichQuys.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == p.Id);
            if (g == null) return NotFound(new { thongBao = "Không tìm thấy phiếu. Hãy bấm Lấy dữ liệu để tải lại." });
            db.ChiTietGiaoDichQuys.RemoveRange(g.ChiTiets);
            g.ChiTiets = [];
        }
        var laMoi = g == null;
        g ??= new GiaoDichQuy { NguoiLapId = NhanVienId };
        g.Quy = quy; g.Loai = p.Loai; g.Ngay = p.Ngay; g.SoChungTu = soCt; g.DoiTuong = doiTuong.Length == 0 ? null : doiTuong;
        g.NoiDung = lyDo; g.TheNganHangId = quy == QuyTienUtil.TienGui ? p.TheNganHangId : null; g.CapNhatLuc = DateTime.Now;
        g.ChiTiets = dong.Select(x => new ChiTietGiaoDichQuy { DienGiai = x.DienGiai, SoTien = x.SoTien, MucThuChi = x.Muc.Length == 0 ? null : x.Muc }).ToList();
        g.SoTien = g.ChiTiets.Sum(x => x.SoTien);
        if (laMoi) db.GiaoDichQuys.Add(g);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"{(laMoi ? "Thêm" : "Sửa")} phiếu {(p.Loai == "Thu" ? "thu" : "chi")} {quy.ToLower()} {soCt}: {g.SoTien:N0}đ");
        await db.SaveChangesAsync();
        return Json(new { id = g.Id, khoa = "q" + g.Id, thongBao = $"Đã lưu phiếu {soCt}." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var g = await db.GiaoDichQuys.FirstOrDefaultAsync(x => x.Id == id);
        if (g == null) return NotFound(new { thongBao = "Không tìm thấy phiếu cần xóa." });
        var so = QuyTienUtil.SoChungTu(g);
        db.GiaoDichQuys.Remove(g);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"Xóa phiếu {so} ({g.Quy.ToLower()}, {g.SoTien:N0}đ)");
        await db.SaveChangesAsync();
        return Json(new { thongBao = $"Đã xóa phiếu {so}." });
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(string? quy, string? tab, DateTime? tuNgay, DateTime? denNgay, string? the)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var tenQuy = QuyTienUtil.TenQuy(quy);
        var tenNhaHang = await db.CauHinhNhaHangs.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Enkanomiya";
        var maQuy = QuyTienUtil.MaQuy(tenQuy);
        if (tab == "so-chi-tiet")
        {
            var s = await QuyTienUtil.LaySoChiTietAsync(db, tenQuy, tu, den, the);
            var tenTk = string.IsNullOrEmpty(the) ? "Tất cả" : the == "0" ? "Chưa gắn tài khoản"
                : int.TryParse(the, out var id) ? await db.TheNganHangs.Where(x => x.Id == id).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Tất cả" : "Tất cả";
            return File(QuyTienUtil.XuatSo(s, tenQuy, tu, den, tenTk, tenNhaHang), LoaiXlsx, $"SoChiTiet{maQuy}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
        }
        var ds = await QuyTienUtil.LayPhieuAsync(db, tenQuy, tu, den);
        return File(QuyTienUtil.XuatPhieu(ds, tenQuy, tu, den, tenNhaHang), LoaiXlsx, $"ThuChi{maQuy}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }
}
