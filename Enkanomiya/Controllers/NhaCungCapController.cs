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

// Danh mục › Nhà cung cấp kiểu CUKCUK: lọc Tổ chức / Cá nhân / Cả hai, popup Thêm/Sửa/Nhân bản theo loại,
// nhập khẩu / xuất khẩu Excel. Lịch sử giao dịch và chính sách giá NVL sẽ có ở phần Mua hàng.
[Authorize(Roles = "QuanLy")]
public class NhaCungCapController(NhaHangDbContext db) : CoSoDanhMucExcelController
{
    protected override ExcelDanhMucUtil.MauExcel Mau => ExcelNhaCungCapUtil.Mau;
    protected override string TenTep => "NhaCungCap";
    protected override string TieuDeDanhMuc => "NHÀ CUNG CẤP";
    protected override Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync() => ExcelNhaCungCapUtil.LayDanhSachAsync(db);
    protected override Task<List<ExcelDanhMucUtil.DongGhi>> TaoDongXuatAsync() => ExcelNhaCungCapUtil.TaoDongXuatAsync(db);
    protected override Task<ExcelDanhMucUtil.KeHoach> LapKeHoachAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => ExcelNhaCungCapUtil.LapKeHoachAsync(db, dong, khiTrung);
    protected override Task<ExcelDanhMucUtil.KeHoach> LuuNhapAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => ExcelNhaCungCapUtil.LuuAsync(db, dong, khiTrung, NhanVienId);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ds = await db.NhaCungCaps.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        ViewBag.Nhom = await db.NhomNhaCungCaps.OrderBy(x => x.Ten).ToListAsync();
        ViewBag.SoNvl = await NhaCungCapUtil.DemNguyenVatLieuAsync(db);
        ViewBag.MaGoiY = NhaCungCapUtil.MaGoiY(ds.Select(x => x.Ma));
        return View(ds);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, bool laCaNhan, string? ma, string? ten, string? diaChi, string? maSoThue, string? dienThoai, string? fax,
        string? email, int? nhomNhaCungCapId, decimal soNoToiDa, int hanNo, string? soTaiKhoan, string? nganHang,
        string? xungHo, string? nguoiLienHe, string? chucDanh, string? diaChiLienHe, string? diDongLienHe, string? emailLienHe,
        string? ghiChu, bool ngungTheoDoi, bool luuVaThem, string? xungHoCaNhan = null, DateTime? ngayCap = null, string? noiCap = null)
    {
        ma = KiemTraUtil.ChuanHoa(ma, 40).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, 220);
        string C(string? s, int dai) => KiemTraUtil.ChuanHoa(s, dai);
        diaChi = C(diaChi, 255); maSoThue = C(maSoThue, 20).Replace(" ", ""); dienThoai = C(dienThoai, 20); fax = C(fax, 20); email = C(email, 100);
        soTaiKhoan = C(soTaiKhoan, 30); nganHang = C(nganHang, 150); xungHo = C(xungHo, 20); nguoiLienHe = C(nguoiLienHe, 100); chucDanh = C(chucDanh, 100);
        diaChiLienHe = C(diaChiLienHe, 255); diDongLienHe = C(diDongLienHe, 20); emailLienHe = C(emailLienHe, 100); ghiChu = C(ghiChu, 500);
        xungHoCaNhan = C(xungHoCaNhan, 20); noiCap = C(noiCap, 100);

        var n = id == 0 ? new NhaCungCap() : await db.NhaCungCaps.FindAsync(id);
        if (n == null) return NotFound();
        var loi = new List<string>();
        if (ma.Length == 0) loi.Add("Mã nhà cung cấp là bắt buộc.");
        else if (ma.Length > 30 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi.Add("Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).");
        else if (await db.NhaCungCaps.AnyAsync(x => x.Ma == ma && x.Id != id)) loi.Add($"Mã nhà cung cấp \"{ma}\" đã tồn tại.");
        if (ten.Length == 0) loi.Add("Tên nhà cung cấp là bắt buộc.");
        else if (ten.Length > 200) loi.Add("Tên tối đa 200 ký tự.");
        if (nhomNhaCungCapId is int nhomId && !await db.NhomNhaCungCaps.AnyAsync(x => x.Id == nhomId)) loi.Add("Nhóm nhà cung cấp không tồn tại.");
        loi.AddRange(NhaCungCapUtil.KiemTraTruong(laCaNhan, dienThoai, laCaNhan ? null : fax, email, maSoThue, soNoToiDa, hanNo, soTaiKhoan,
            laCaNhan ? null : diDongLienHe, laCaNhan ? null : emailLienHe, laCaNhan ? ngayCap : null));
        // Gọi từ nút + ở Mua hàng › Nhập hàng (AJAX): trả JSON thay vì chuyển trang.
        var laJson = Request.Headers.Accept.ToString().Contains("application/json");
        if (loi.Count > 0 && laJson) return BadRequest(new { thongBao = loi[0] });
        if (loi.Count > 0)
        {
            this.BaoLoi(loi[0]);
            TempData["MoLaiNhaCungCap"] = JsonSerializer.Serialize(new
            {
                id, laCaNhan, ma, ten, diaChi, maSoThue, dienThoai, fax, email, nhomId = nhomNhaCungCapId, soNoToiDa, hanNo, soTaiKhoan, nganHang,
                xungHo = laCaNhan ? xungHoCaNhan : xungHo, nguoiLienHe, chucDanh, diaChiLienHe, diDongLienHe, emailLienHe, ghiChu, ngungTheoDoi,
                ngayCap = ngayCap?.ToString("yyyy-MM-dd") ?? "", noiCap
            });
            return RedirectToAction(nameof(Index));
        }

        string? R(string s) => s.Length == 0 ? null : s;
        n.LaCaNhan = laCaNhan; n.Ma = ma; n.Ten = ten; n.DiaChi = R(diaChi); n.MaSoThue = R(maSoThue); n.DienThoai = R(dienThoai); n.Email = R(email);
        n.NhomNhaCungCapId = nhomNhaCungCapId; n.SoNoToiDa = soNoToiDa; n.HanNo = hanNo; n.SoTaiKhoan = R(soTaiKhoan); n.NganHang = R(nganHang);
        n.GhiChu = R(ghiChu); n.NgungTheoDoi = ngungTheoDoi;
        // Cá nhân không có Fax và người liên hệ, có xưng hô + ngày cấp, nơi cấp CCCD (như CUKCUK).
        n.Fax = laCaNhan ? null : R(fax);
        n.XungHo = laCaNhan ? R(xungHoCaNhan) : R(xungHo);
        n.NgayCap = laCaNhan ? ngayCap?.Date : null; n.NoiCap = laCaNhan ? R(noiCap) : null; n.NguoiLienHe = laCaNhan ? null : R(nguoiLienHe); n.ChucDanh = laCaNhan ? null : R(chucDanh);
        n.DiaChiLienHe = laCaNhan ? null : R(diaChiLienHe); n.DiDongLienHe = laCaNhan ? null : R(diDongLienHe); n.EmailLienHe = laCaNhan ? null : R(emailLienHe);
        if (id == 0) db.NhaCungCaps.Add(n);
        KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucDoiTac", (id == 0 ? "Thêm nhà cung cấp " : "Sửa nhà cung cấp ") + ma + " - " + ten);
        await db.SaveChangesAsync();
        if (laJson)
        {
            var maGoiY = NhaCungCapUtil.MaGoiY(await db.NhaCungCaps.AsNoTracking().Select(x => x.Ma).ToListAsync());
            return Json(new
            {
                thongBao = $"Đã lưu nhà cung cấp {ma} - {ten}.", maGoiY,
                ncc = new { id = n.Id, ma = n.Ma, ten = n.Ten, ngung = n.NgungTheoDoi, laCaNhan = n.LaCaNhan, diaChi = n.DiaChi ?? "", soNoToiDa = n.SoNoToiDa, hanNo = n.HanNo, conNo = 0m, quaHan = 0m }
            });
        }
        this.ThanhCong($"Đã lưu nhà cung cấp {ma} - {ten}.");
        if (luuVaThem) TempData["MoLaiThemNhaCungCap"] = laCaNhan ? "ca-nhan" : "to-chuc";
        return RedirectToAction(nameof(Index), new { chon = n.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var n = await db.NhaCungCaps.FindAsync(id);
        if (n == null) return NotFound();
        // Mục 2: nhà cung cấp đã có phiếu nhập hàng (công nợ, lịch sử mua) thì không xóa được.
        if (await db.PhieuNhapHangs.AnyAsync(x => x.NhaCungCapId == id) || await db.PhieuKhos.AnyAsync(x => x.NhaCungCapId == id))
        {
            this.BaoLoi($"Nhà cung cấp {n.Ma} - {n.Ten} đã phát sinh phiếu nhập hàng, không xóa được. Có thể chọn Ngừng theo dõi.");
            return RedirectToAction(nameof(Index));
        }
        var soNvl = await db.NguyenVatLieuNhaCungCaps.CountAsync(x => x.NhaCungCapId == id);
        db.NguyenVatLieuNhaCungCaps.RemoveRange(await db.NguyenVatLieuNhaCungCaps.Where(x => x.NhaCungCapId == id).ToListAsync());
        db.NhaCungCaps.Remove(n);
        KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucDoiTac", $"Xóa nhà cung cấp {n.Ma} - {n.Ten}" + (soNvl > 0 ? $" (bỏ khỏi {soNvl} nguyên vật liệu)" : ""));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa nhà cung cấp {n.Ma} - {n.Ten}.");
        return RedirectToAction(nameof(Index));
    }
}
