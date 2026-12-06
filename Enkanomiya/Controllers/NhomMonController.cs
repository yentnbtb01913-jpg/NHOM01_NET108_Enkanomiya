using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục › Nhóm món (loại sản phẩm của nhà hàng) – CRUD theo Lab 4.
// Phân quyền bằng policy khai báo ở ChuongTrinh.cs: cả trang là màn hình Quản lý (ChiQuanLy) –
// nhân viên không vào được màn hình quản lý (Yên chốt 04/12). Thêm, sửa, xóa vẫn ghi rõ ChiQuanLy.
[Authorize(Policy = "ChiQuanLy")]
public class NhomMonController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    // Danh sách nhóm món (Index). Lần mở đầu tiên tự lấy các nhóm đang có trong thực đơn.
    public async Task<IActionResult> Index()
    {
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        var dsNhom = await db.NhomMons.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.TenNhom).ToListAsync();
        var soMon = await DemMonDangBanAsync();
        var dsDong = dsNhom.Select(x => new NhomMonDong
        {
            Id = x.Id, MaNhom = x.MaNhom, TenNhom = x.TenNhom, ThuTu = x.ThuTu, GhiChu = x.GhiChu,
            CapNhatLuc = x.CapNhatLuc, SoMonDangBan = soMon.GetValueOrDefault(x.TenNhom),
            TenTiengAnh = x.TenTiengAnh, AnhBia = QuanLyNhaHangMVC.Util.Website.WebsiteUtil.DuongDanAnhBia(x.AnhBia, moiTruong.WebRootPath), HienTrenWeb = x.HienTrenWeb
        }).ToList();
        ViewBag.LaQuanLy = User.IsInRole("QuanLy");
        ViewBag.MaGoiY = NhomMonUtil.MaTiepTheo(dsNhom.Select(x => x.MaNhom));
        ViewBag.ThuTuGoiY = dsNhom.Count == 0 ? 1 : dsNhom.Max(x => x.ThuTu) + 1;
        return View(dsDong);
    }

    // Chi tiết một nhóm (Details): thông tin nhóm và các món đang bán thuộc nhóm.
    [HttpGet]
    public async Task<IActionResult> ChiTiet(int id)
    {
        var nhom = await db.NhomMons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (nhom == null) return NotFound(new { thongBao = "Không tìm thấy nhóm món. Hãy bấm Nạp để tải lại danh sách." });
        var dsMon = await db.MonAns.AsNoTracking().Where(x => x.DangBan && x.Nhom == nhom.TenNhom)
            .OrderBy(x => x.ThuTuHienThi).ThenBy(x => x.Ten)
            .Select(x => new { x.Id, x.MaMon, x.Ten, x.LoaiMon, x.Gia, x.DonVi, x.HetMon }).ToListAsync();
        return Json(new
        {
            nhom.Id, nhom.MaNhom, nhom.TenNhom, nhom.ThuTu, GhiChu = nhom.GhiChu ?? "",
            CapNhatLuc = nhom.CapNhatLuc.ToString("dd/MM/yyyy HH:mm"),
            // Món chưa có mã thì hiện mã theo số thứ tự như lưới Thực đơn (MON009).
            Mon = dsMon.Select(x => new { MaMon = x.MaMon ?? $"MON{x.Id:000}", x.Ten, x.LoaiMon, x.Gia, x.DonVi, x.HetMon })
        });
    }

    // Thêm (id = 0) hoặc sửa (id > 0) nhóm món từ popup. Đổi tên nhóm thì cập nhật tên nhóm trong các món.
    [Authorize(Policy = "ChiQuanLy")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? maNhom, string? tenNhom, int thuTu, string? ghiChu, bool luuVaThem, string? tenTiengAnh)
    {
        var ma = NhomMonUtil.ChuanHoaMa(maNhom);
        var tenEn = KiemTraUtil.ChuanHoa(tenTiengAnh, 80);
        var ten = KiemTraUtil.ChuanHoa(tenNhom, 60);
        var ghiChuSach = KiemTraUtil.ChuanHoa(ghiChu, 250);

        IActionResult TraLoi(string loi)
        {
            // Mở lại popup với đúng dữ liệu vừa nhập để Quản lý sửa tiếp.
            this.BaoLoi(loi);
            TempData["MoLaiNhomMon"] = JsonSerializer.Serialize(new { id, maNhom = ma, tenNhom = ten, thuTu, ghiChu = ghiChuSach, tenTiengAnh = tenEn });
            return RedirectToAction(nameof(Index), id > 0 ? new { chon = id } : null);
        }

        if (ma.Length == 0) return TraLoi("Mã nhóm là bắt buộc.");
        if (!NhomMonUtil.MaHopLe(ma)) return TraLoi("Mã nhóm chỉ gồm chữ không dấu, chữ số, dấu gạch ngang hoặc gạch dưới (tối đa 20 ký tự).");
        if (ten.Length == 0) return TraLoi("Tên nhóm là bắt buộc.");
        if (thuTu < 0 || thuTu > 9999) return TraLoi("Thứ tự hiển thị là số nguyên từ 0 đến 9999.");

        NhomMon? nhom = null;
        if (id > 0)
        {
            nhom = await db.NhomMons.FirstOrDefaultAsync(x => x.Id == id);
            if (nhom == null) return TraLoi("Không tìm thấy nhóm món cần sửa. Hãy bấm Nạp để tải lại danh sách.");
        }
        if (await db.NhomMons.AnyAsync(x => x.MaNhom.ToUpper() == ma && x.Id != id))
            return TraLoi($"Mã nhóm \"{ma}\" đã tồn tại. Hãy nhập mã khác.");
        var tenThuong = ten.ToLower();
        if (await db.NhomMons.AnyAsync(x => x.TenNhom.ToLower() == tenThuong && x.Id != id))
            return TraLoi($"Đã có nhóm món tên \"{ten}\". Hãy đặt tên khác.");

        // Website khách hàng: tên tiếng Anh + ảnh bìa (thư viện / tải mới / bỏ). Bật nhóm trên web làm ở Website khách hàng.
        var anhBia = await QuanLyNhaHangMVC.Util.Website.WebsiteUtil.DocAnhAsync(Request.Form, "anhBia", "bia", moiTruong.WebRootPath);
        if (anhBia.Loi != null) return TraLoi(anhBia.Loi);

        var laMoi = nhom == null;
        var tenCu = nhom?.TenNhom;
        nhom ??= new NhomMon();
        nhom.MaNhom = ma;
        nhom.TenNhom = ten;
        nhom.ThuTu = thuTu;
        nhom.GhiChu = ghiChuSach.Length == 0 ? null : ghiChuSach;
        nhom.TenTiengAnh = tenEn.Length == 0 ? null : tenEn;
        if (!anhBia.KhongDoi) nhom.AnhBia = anhBia.GiaTri;
        nhom.CapNhatLuc = DateTime.Now;
        if (laMoi) db.NhomMons.Add(nhom);
        // Thứ tự không trùng: nhóm vừa lưu giữ số đã nhập, các nhóm đang giữ số đó trở xuống lùi 1.
        var dsDoi = await ThuTuUtil.GiaiTrungNhomAsync(db, nhom);

        // Lưu nhóm và đổi tên nhóm trong món cùng một giao dịch: lỗi thì không bên nào thay đổi.
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var soMonDoiTen = 0;
        if (tenCu != null && !string.Equals(tenCu, ten, StringComparison.Ordinal))
            soMonDoiTen = await NhomMonUtil.DoiTenTrongMonAsync(db, tenCu, ten);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", laMoi
            ? $"Thêm nhóm món \"{ten}\" ({ma})"
            : $"Sửa nhóm món \"{ten}\" ({ma})" + (tenCu != ten ? $", đổi tên từ \"{tenCu}\"" : "")
            + (dsDoi.Count > 0 ? $"; dời thứ tự: {ThuTuUtil.MoTa(dsDoi)}" : ""));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();

        this.ThanhCong($"Đã lưu nhóm món \"{ten}\"." + (soMonDoiTen > 0 ? $" Đã cập nhật tên nhóm cho {soMonDoiTen} món." : "")
            + (dsDoi.Count > 0 ? $" Đã dời thứ tự: {ThuTuUtil.MoTa(dsDoi)}." : ""));
        if (luuVaThem) TempData["MoLaiThemNhomMon"] = true;
        return RedirectToAction(nameof(Index), new { chon = nhom.Id });
    }

    // Đánh lại thứ tự nhóm 1, 2, 3... theo đúng thứ tự đang hiển thị.
    [Authorize(Policy = "ChiQuanLy")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DanhLaiThuTu()
    {
        var doi = ThuTuUtil.DanhLai(await db.NhomMons.ToListAsync(), x => x.ThuTu, (x, v) => { x.ThuTu = v; x.CapNhatLuc = DateTime.Now; }, x => x.TenNhom);
        if (doi.Count == 0) { this.ThanhCong("Thứ tự nhóm đã liên tục 1, 2, 3..., không cần đánh lại."); return RedirectToAction(nameof(Index)); }
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", $"Đánh lại thứ tự nhóm món: {doi.Count} nhóm");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã đánh lại thứ tự {doi.Count} nhóm món.");
        return RedirectToAction(nameof(Index));
    }

    // Xóa nhóm món. Không cho xóa khi nhóm còn món đang bán, để món không bị mất nhóm.
    [Authorize(Policy = "ChiQuanLy")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var nhom = await db.NhomMons.FirstOrDefaultAsync(x => x.Id == id);
        if (nhom == null)
        {
            this.BaoLoi("Không tìm thấy nhóm món cần xóa. Hãy bấm Nạp để tải lại danh sách.");
            return RedirectToAction(nameof(Index));
        }
        var soMon = await db.MonAns.CountAsync(x => x.DangBan && x.Nhom == nhom.TenNhom);
        if (soMon > 0)
        {
            this.BaoLoi($"Không xóa được nhóm \"{nhom.TenNhom}\" vì còn {soMon} món đang bán. Hãy chuyển các món này sang nhóm khác tại Danh mục › Thực đơn trước.");
            return RedirectToAction(nameof(Index), new { chon = id });
        }
        db.NhomMons.Remove(nhom);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", $"Xóa nhóm món \"{nhom.TenNhom}\" ({nhom.MaNhom})");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa nhóm món \"{nhom.TenNhom}\".");
        return RedirectToAction(nameof(Index));
    }

    // Đếm món đang bán theo tên nhóm (không phân biệt hoa thường, bỏ khoảng trắng thừa).
    private async Task<Dictionary<string, int>> DemMonDangBanAsync()
    {
        var dsNhomCuaMon = await db.MonAns.AsNoTracking().Where(x => x.DangBan).Select(x => x.Nhom).ToListAsync();
        return dsNhomCuaMon.GroupBy(x => KiemTraUtil.ChuanHoa(x, 60), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase);
    }
}
