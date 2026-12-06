using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BanHang;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Controllers;

// Quản lý bán hàng › Khuyến mại (giao diện như Danh mục › Thực đơn): lưới lọc theo cột, phân trang, popup Thêm / Nhân bản / Sửa,
// Xóa (chặn khi đã dùng trong hóa đơn), Tạm dừng / Áp dụng, nhập khẩu 3 bước / xuất khẩu Excel. Chỉ Quản lý.
// Thu ngân chỉ thấy chương trình đang áp dụng và còn trong thời gian áp dụng (KhuyenMaiUtil.DangHieuLuc).
[Authorize(Roles = "QuanLy")]
public class KhuyenMaiController(NhaHangDbContext db) : CoSoDanhMucExcelController
{
    protected override ExcelDanhMucUtil.MauExcel Mau => KhuyenMaiUtil.Mau;
    protected override string TenTep => "KhuyenMai";
    protected override string TieuDeDanhMuc => "CHƯƠNG TRÌNH KHUYẾN MẠI";
    protected override Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync() => Task.FromResult(KhuyenMaiUtil.LayDanhSach());
    protected override Task<List<ExcelDanhMucUtil.DongGhi>> TaoDongXuatAsync() => KhuyenMaiUtil.TaoDongXuatAsync(db);
    protected override Task<ExcelDanhMucUtil.KeHoach> LapKeHoachAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => KhuyenMaiUtil.LapKeHoachAsync(db, dong, khiTrung);
    protected override Task<ExcelDanhMucUtil.KeHoach> LuuNhapAsync(List<ExcelDanhMucUtil.DongDoc> dong, string? khiTrung) => KhuyenMaiUtil.LuuAsync(db, dong, khiTrung, NhanVienId);

    private static string Pt(decimal x) => x.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN"));

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await KhuyenMaiUtil.GanMaThieuAsync(db);
        var ds = (await db.KhuyenMais.AsNoTracking().ToListAsync()).OrderBy(x => x.Ma, StringComparer.OrdinalIgnoreCase).ToList();
        ViewBag.SoHoaDon = await KhuyenMaiUtil.DemHoaDonAsync(db);
        ViewBag.MaGoiY = await KhuyenMaiUtil.MaTiepTheoAsync(db);
        return View(ds);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? ma, string? ten, string? tyLe, DateTime? tuNgay, DateTime? denNgay, bool dangApDung, string? ghiChu, bool luuVaThem)
    {
        ma = KiemTraUtil.ChuanHoa(ma, 40).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, 200);
        ghiChu = KiemTraUtil.ChuanHoa(ghiChu, 600);
        var tl = ExcelDanhMucUtil.DocSo(tyLe);
        var k = id == 0 ? new KhuyenMai() : await db.KhuyenMais.FindAsync(id);
        if (k == null) return NotFound();
        var loi = KhuyenMaiUtil.KiemTra(ma, ten, tl, tuNgay, denNgay, ghiChu, await db.KhuyenMais.AsNoTracking().ToListAsync(), id);
        if (!string.IsNullOrWhiteSpace(tyLe) && tl == null) loi.Insert(0, "Tỷ lệ giảm phải là số.");
        if (loi.Count > 0)
        {
            this.BaoLoi(loi[0]);
            TempData["MoLaiKhuyenMai"] = JsonSerializer.Serialize(new
            {
                id, ma, ten, tyLe = tyLe ?? "", tuNgay = tuNgay?.ToString("yyyy-MM-dd") ?? "", denNgay = denNgay?.ToString("yyyy-MM-dd") ?? "", dangApDung, ghiChu
            });
            return RedirectToAction(nameof(Index));
        }
        var tyLeCu = k.TyLe;
        k.Ma = ma; k.Ten = ten; k.TyLe = tl!.Value; k.TuNgay = tuNgay?.Date; k.DenNgay = denNgay?.Date; k.DangApDung = dangApDung;
        k.GhiChu = ghiChu.Length == 0 ? null : ghiChu; k.CapNhatLuc = DateTime.Now;
        if (id == 0) db.KhuyenMais.Add(k);
        KhoUtil.GhiNhatKy(db, NhanVienId, "KhuyenMai", (id == 0 ? "Thêm khuyến mại " : "Sửa khuyến mại ") + $"{ma} - {ten} ({Pt(k.TyLe)}%)"
            + (id != 0 && tyLeCu != k.TyLe ? $", tỷ lệ cũ {Pt(tyLeCu)}%" : ""));
        await db.SaveChangesAsync();
        var tt = KhuyenMaiUtil.TrangThai(k);
        this.ThanhCong($"Đã lưu khuyến mại {ma} - {ten}." + (tt is KhuyenMaiUtil.ChuaDenNgay or KhuyenMaiUtil.HetHan
            ? $" Trạng thái hiện tại: {tt} – Thu ngân chưa chọn được chương trình này." : ""));
        if (luuVaThem) TempData["MoLaiThemKhuyenMai"] = true;
        return RedirectToAction(nameof(Index), new { chon = k.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var k = await db.KhuyenMais.FindAsync(id);
        if (k == null) return NotFound();
        var soHd = await db.HoaDons.CountAsync(x => x.KhuyenMaiId == id);
        if (soHd > 0)
            this.BaoLoi($"Khuyến mại {k.Ma} - {k.Ten} đã dùng ở {soHd} hóa đơn nên không xóa được (hóa đơn cũ cần giữ thông tin khuyến mại). Hãy bấm Tạm dừng để ngừng áp dụng.");
        else
        {
            db.KhuyenMais.Remove(k);
            KhoUtil.GhiNhatKy(db, NhanVienId, "KhuyenMai", $"Xóa khuyến mại {k.Ma} - {k.Ten}");
            await db.SaveChangesAsync();
            this.ThanhCong($"Đã xóa khuyến mại {k.Ma} - {k.Ten}.");
        }
        return RedirectToAction(nameof(Index));
    }

    // Tạm dừng ↔ Áp dụng (giữ nguyên thời gian áp dụng).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThai(int id)
    {
        var k = await db.KhuyenMais.FindAsync(id);
        if (k == null) return NotFound();
        k.DangApDung = !k.DangApDung; k.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "KhuyenMai", $"{(k.DangApDung ? "Áp dụng" : "Tạm dừng")} khuyến mại {k.Ma} - {k.Ten}");
        await db.SaveChangesAsync();
        var tt = KhuyenMaiUtil.TrangThai(k);
        this.ThanhCong(!k.DangApDung ? $"Đã tạm dừng khuyến mại {k.Ma} - {k.Ten}. Thu ngân không còn chọn được chương trình này."
            : tt == KhuyenMaiUtil.DangApDung ? $"Đã áp dụng lại khuyến mại {k.Ma} - {k.Ten}."
            : $"Đã bật khuyến mại {k.Ma} - {k.Ten} nhưng trạng thái là \"{tt}\" theo thời gian áp dụng – sửa Thời gian áp dụng nếu muốn dùng ngay.");
        return RedirectToAction(nameof(Index), new { chon = k.Id });
    }
}
