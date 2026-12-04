using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.DoiTac;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục › Khách hàng kiểu CUKCUK: lưới lọc theo cột, popup Thêm/Sửa/Nhân bản, Gộp khách hàng, nhập khẩu / xuất khẩu Excel.
// Không quản lý thẻ thành viên. Nhóm "Khách VIP" (mã VIP) thay cho cờ VIP cũ.
[Authorize(Roles = "QuanLy")]
public class KhachHangController(NhaHangDbContext db) : CoSoDanhMucExcelController
{
    protected override ExcelDanhMucUtil.MauExcel Mau => ExcelKhachHangUtil.Mau;
    protected override string TenTep => "KhachHang";
    protected override string TieuDeDanhMuc => "KHÁCH HÀNG";
    protected override Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync() => ExcelKhachHangUtil.LayDanhSachAsync(db);
    protected override Task<List<ExcelDanhMucUtil.DongGhi>> TaoDongXuatAsync() => ExcelKhachHangUtil.TaoDongXuatAsync(db);
    protected override Task<ExcelDanhMucUtil.KeHoach> LapKeHoachAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => ExcelKhachHangUtil.LapKeHoachAsync(db, dong, khiTrung);
    protected override Task<ExcelDanhMucUtil.KeHoach> LuuNhapAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => ExcelKhachHangUtil.LuuAsync(db, dong, khiTrung, NhanVienId);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ds = (await db.KhachHangs.AsNoTracking().ToListAsync()).OrderBy(KhachHangUtil.HienThiMa, StringComparer.OrdinalIgnoreCase).ToList();
        ViewBag.Nhom = await db.NhomKhachHangs.OrderBy(x => x.Ten).ToListAsync();
        ViewBag.PhatSinh = await KhachHangUtil.DemPhatSinhAsync(db);
        ViewBag.MaGoiY = await KhachHangUtil.MaTiepTheoAsync(db);
        return View(ds);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? ma, string? ten, int? nhomKhachHangId, string? cccd, string? soHoChieu, string? dienThoai,
        DateTime? ngaySinh, string? gioiTinh, string? ngheNghiep, string? tenCongTy, string? maSoThue, string? maDonViQhns,
        string? email, string? diaChi, string? ghiChu, bool luuVaThem)
    {
        ma = KiemTraUtil.ChuanHoa(ma, 40).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, 120);
        dienThoai = ExcelKhachHangUtil.ChuanHoaDienThoai(KiemTraUtil.ChuanHoa(dienThoai, 30));
        cccd = KiemTraUtil.ChuanHoa(cccd, 20); soHoChieu = KiemTraUtil.ChuanHoa(soHoChieu, 20);
        maSoThue = KiemTraUtil.ChuanHoa(maSoThue, 20).Replace(" ", ""); maDonViQhns = KiemTraUtil.ChuanHoa(maDonViQhns, 20);
        ngheNghiep = KiemTraUtil.ChuanHoa(ngheNghiep, 100); tenCongTy = KiemTraUtil.ChuanHoa(tenCongTy, 200);
        email = KiemTraUtil.ChuanHoa(email, 100); diaChi = KiemTraUtil.ChuanHoa(diaChi, 255); ghiChu = KiemTraUtil.ChuanHoa(ghiChu, 500);
        gioiTinh = ExcelDanhMucUtil.Khop(KhachHangUtil.GioiTinh, gioiTinh);

        var k = id == 0 ? new KhachHang() : await db.KhachHangs.FindAsync(id);
        if (k == null) return NotFound();
        var loi = new List<string>();
        if (ma.Length == 0) loi.Add("Mã khách hàng là bắt buộc.");
        else if (ma.Length > 30 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi.Add("Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).");
        else if (await db.KhachHangs.AnyAsync(x => x.Ma == ma && x.Id != id)) loi.Add($"Mã khách hàng \"{ma}\" đã tồn tại.");
        if (ten.Length == 0) loi.Add("Tên khách hàng là bắt buộc.");
        if (dienThoai.Length == 0) loi.Add("ĐT di động là bắt buộc.");
        else if (await db.KhachHangs.FirstOrDefaultAsync(x => x.DienThoai == dienThoai && x.Id != id) is { } trung)
            loi.Add($"ĐT {dienThoai} đã dùng cho khách {KhachHangUtil.HienThiMa(trung)} - {trung.Ten}. Có thể dùng Gộp khách hàng nếu là cùng một người.");
        if (nhomKhachHangId is int nhomId && !await db.NhomKhachHangs.AnyAsync(x => x.Id == nhomId)) loi.Add("Nhóm khách hàng không tồn tại.");
        loi.AddRange(ExcelKhachHangUtil.KiemTraTruong(ten, dienThoai, email, cccd, maSoThue, maDonViQhns, ngaySinh));
        if (loi.Count > 0)
        {
            this.BaoLoi(loi[0]);
            TempData["MoLaiKhachHang"] = JsonSerializer.Serialize(new
            {
                id, ma, ten, nhomId = nhomKhachHangId, cccd, soHoChieu, dienThoai, ngaySinh = ngaySinh?.ToString("yyyy-MM-dd") ?? "", gioiTinh,
                ngheNghiep, tenCongTy, maSoThue, maDonViQhns, email, diaChi, ghiChu
            });
            return RedirectToAction(nameof(Index));
        }

        string? R(string s) => s.Length == 0 ? null : s;
        k.Ma = ma; k.Ten = ten; k.NhomKhachHangId = nhomKhachHangId; k.CCCD = R(cccd); k.SoHoChieu = R(soHoChieu); k.DienThoai = dienThoai;
        k.NgaySinh = ngaySinh?.Date; k.GioiTinh = gioiTinh; k.NgheNghiep = R(ngheNghiep); k.TenCongTy = R(tenCongTy); k.MaSoThue = R(maSoThue);
        k.MaDonViQhns = R(maDonViQhns); k.Email = R(email); k.DiaChi = R(diaChi); k.GhiChu = R(ghiChu);
        k.VIP = nhomKhachHangId != null && nhomKhachHangId == await KhachHangUtil.LayIdNhomVipAsync(db);
        if (id == 0) db.KhachHangs.Add(k);
        KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucDoiTac", (id == 0 ? "Thêm khách hàng " : "Sửa khách hàng ") + ma + " - " + ten);
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu khách hàng {ma} - {ten}.");
        if (luuVaThem) TempData["MoLaiThemKhachHang"] = true;
        return RedirectToAction(nameof(Index), new { chon = k.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var k = await db.KhachHangs.FindAsync(id);
        if (k == null) return NotFound();
        var phatSinh = (await KhachHangUtil.DemPhatSinhAsync(db)).GetValueOrDefault(id);
        if (phatSinh > 0)
            this.BaoLoi($"Khách hàng {KhachHangUtil.HienThiMa(k)} - {k.Ten} đã phát sinh {phatSinh} đặt bàn / đơn hàng / phiếu thu, không xóa được. Nếu bị trùng, hãy dùng Gộp khách hàng.");
        else
        {
            db.KhachHangs.Remove(k);
            KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucDoiTac", $"Xóa khách hàng {KhachHangUtil.HienThiMa(k)} - {k.Ten}");
            await db.SaveChangesAsync();
            this.ThanhCong($"Đã xóa khách hàng {KhachHangUtil.HienThiMa(k)} - {k.Ten}.");
        }
        return RedirectToAction(nameof(Index));
    }

    // Gộp khách hàng trùng (cùng một người nhập nhiều lần): chứng từ chuyển sang khách giữ lại, khách bị gộp bị xóa.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Gop(int giuLaiId, int[]? gopIds)
    {
        var ds = (gopIds ?? []).Where(x => x != giuLaiId).Distinct().ToList();
        if (ds.Count == 0) { this.BaoLoi("Chọn ít nhất 2 khách hàng để gộp (khách giữ lại và khách bị gộp)."); return RedirectToAction(nameof(Index)); }
        try
        {
            await using var giaoDich = await db.Database.BeginTransactionAsync();
            var (soKhach, soChungTu) = await KhachHangUtil.GopAsync(db, giuLaiId, ds);
            var giu = await db.KhachHangs.FindAsync(giuLaiId);
            KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucDoiTac", $"Gộp {soKhach} khách hàng vào {KhachHangUtil.HienThiMa(giu!)} - {giu!.Ten} ({soChungTu} chứng từ chuyển sang)");
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
            this.ThanhCong($"Đã gộp {soKhach} khách hàng vào {KhachHangUtil.HienThiMa(giu)} - {giu.Ten}; {soChungTu} đặt bàn / đơn hàng / phiếu thu được chuyển sang.");
            return RedirectToAction(nameof(Index), new { chon = giuLaiId });
        }
        catch (ArgumentException ex) { this.BaoLoi(ex.Message); return RedirectToAction(nameof(Index)); }
    }
}
