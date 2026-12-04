using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.Website;

namespace QuanLyNhaHangMVC.Controllers;

// Thiết lập hệ thống › Thiết lập chung › Website khách hàng:
//  - Thông tin hiển thị + Chân trang dùng chung mọi trang web khách (mạng xã hội, bản quyền, bật/tắt cột).
//  - Trang thực đơn: lời mở đầu; nhóm (tên tiếng Anh, ảnh bìa, thứ tự, lên web); món (lên web, nổi bật, ảnh, thứ tự).
// Món trên web luôn là món của Danh mục › Thực đơn (một nguồn dữ liệu, giá web = giá thu ngân). Chỉ Quản lý; mọi thao tác qua popup xác nhận.
[Authorize(Policy = "ChiQuanLy")]
public class WebsiteKhachController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    private string Goc => moiTruong.WebRootPath;
    private IActionResult VeTrang(string muc, object? them = null) =>
        RedirectToAction(nameof(Index), muc == "thuc-don" ? new { muc, nhom = them } : new { muc, nhom = (object?)null });

    [HttpGet]
    public async Task<IActionResult> Index(string? muc, int? chonMon)
    {
        var m = new WebsiteKhachTrang { Muc = muc == "thuc-don" ? "thuc-don" : "chung", ChonMon = chonMon };
        m.CauHinh = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1) ?? new CauHinhNhaHang();
        m.ThietLap = await ThietLapUtil.LayAsync(db);
        if (m.Muc == "thuc-don")
        {
            await NhomMonUtil.DongBoTuThucDonAsync(db);
            m.Nhom = await LayNhomAsync();
            // Popup Thêm món đầy đủ (giống Danh mục › Thực đơn) dùng các danh sách này.
            ViewBag.DsMon = await db.MonAns.Where(x => x.LoaiMon != "Combo").OrderBy(x => x.Ten).ToListAsync();
            ViewBag.DsNguyenLieu = await db.NguyenVatLieux.OrderBy(x => x.Ten).ToListAsync();
            ViewBag.DsNhomMon = await NhomMonUtil.LayDanhSachTenAsync(db);
        }
        return View(m);
    }

    private async Task<List<WebsiteNhomDong>> LayNhomAsync()
    {
        var dsNhom = await db.NhomMons.AsNoTracking().ToListAsync();
        var dsMon = await db.MonAns.AsNoTracking().Where(x => x.DangBan).OrderBy(x => x.ThuTuHienThi).ThenBy(x => x.Ten).ToListAsync();
        var theoTen = dsMon.GroupBy(x => WebsiteUtil.ChuanTen(x.Nhom)).ToDictionary(x => x.Key, x => x.ToList());
        return dsNhom.OrderBy(x => x.HienTrenWeb ? 0 : 1).ThenBy(x => x.HienTrenWeb ? x.ThuTuWeb : 0)
            .ThenBy(x => x.TenNhom, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), true))
            .Select(n => new WebsiteNhomDong
            {
                Nhom = n,
                AnhBia = WebsiteUtil.DuongDanAnhBia(n.AnhBia, Goc),
                Mon = (theoTen.GetValueOrDefault(WebsiteUtil.ChuanTen(n.TenNhom)) ?? []).Select(x => new WebsiteMonDong
                {
                    Mon = x, LaCombo = WebsiteUtil.LaCombo(x),
                    Anh = WebsiteUtil.CoAnhMon(x, Goc) ? TapTinUtil.DuongDanAnhMon(x.Anh) : null
                }).ToList()
            }).ToList();
    }

    // Thư viện ảnh (ô chọn ảnh dùng chung): loai = mon | bia.
    [HttpGet]
    public async Task<IActionResult> ThuVienAnh(string? loai) =>
        Json((loai == "bia" ? await WebsiteUtil.ThuVienAnhBiaAsync(db, Goc) : await WebsiteUtil.ThuVienAnhMonAsync(db, Goc))
            .Select(x => new { duongDan = x.DuongDan, dangDungCho = x.DangDungCho ?? "" }));

    // ===================== CHÂN TRANG =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuChanTrang()
    {
        var (giaTri, loi) = ThietLapUtil.DocForm(Request.Form, "web-ct");
        if (loi != null) { this.BaoLoi(loi); return VeTrang("chung"); }
        foreach (var (ma, _) in WebsiteUtil.CacMangXaHoi)
        {
            var loiLink = WebsiteUtil.KiemTraLink(ma, giaTri[ma]);
            if (loiLink != null) { this.BaoLoi(loiLink); return VeTrang("chung"); }
        }
        var doi = await ThietLapUtil.GhiAsync(db, giaTri, NhanVienId);
        if (doi.Count > 0) KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa("Sửa chân trang website: " + string.Join("; ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong(doi.Count > 0 ? "Đã lưu chân trang website." : "Chân trang không có thay đổi.");
        return VeTrang("chung");
    }

    // ===================== LỜI MỞ ĐẦU =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuLoiMoDau()
    {
        var (giaTri, loi) = ThietLapUtil.DocForm(Request.Form, "web-td");
        if (loi != null) { this.BaoLoi(loi); return VeTrang("thuc-don"); }
        if (giaTri["WEB.TD.TieuDe"].Length == 0) { this.BaoLoi("Tiêu đề lời mở đầu là bắt buộc."); return VeTrang("thuc-don"); }
        var doi = await ThietLapUtil.GhiAsync(db, giaTri, NhanVienId);
        if (doi.Count > 0) KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa("Sửa lời mở đầu trang thực đơn: " + string.Join("; ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong(doi.Count > 0 ? "Đã lưu lời mở đầu." : "Lời mở đầu không có thay đổi.");
        return VeTrang("thuc-don");
    }

    // ===================== NHÓM =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuNhom(int id, string? tenTiengAnh, bool hienTrenWeb)
    {
        var nhom = await db.NhomMons.FirstOrDefaultAsync(x => x.Id == id);
        if (nhom == null) { this.BaoLoi("Không tìm thấy nhóm món. Hãy tải lại trang."); return VeTrang("thuc-don"); }
        var anh = await WebsiteUtil.DocAnhAsync(Request.Form, "anhBia", "bia", Goc);
        if (anh.Loi != null) { this.BaoLoi(anh.Loi); return VeTrang("thuc-don", id); }
        var doi = new List<string>();
        var en = KiemTraUtil.ChuanHoa(tenTiengAnh, 80);
        if ((nhom.TenTiengAnh ?? "") != en) { doi.Add($"tên tiếng Anh \"{en}\""); nhom.TenTiengAnh = en.Length == 0 ? null : en; }
        if (!anh.KhongDoi && nhom.AnhBia != anh.GiaTri) { doi.Add(anh.GiaTri == null ? "bỏ ảnh bìa" : "đổi ảnh bìa"); nhom.AnhBia = anh.GiaTri; }
        if (nhom.HienTrenWeb != hienTrenWeb)
        {
            doi.Add(hienTrenWeb ? "đưa lên web" : "ẩn khỏi web");
            if (hienTrenWeb && !nhom.HienTrenWeb) nhom.ThuTuWeb = (await db.NhomMons.Where(x => x.HienTrenWeb).MaxAsync(x => (int?)x.ThuTuWeb) ?? 0) + 1;
            nhom.HienTrenWeb = hienTrenWeb;
        }
        if (doi.Count == 0) { this.ThanhCong("Nhóm không có thay đổi."); return VeTrang("thuc-don", id); }
        nhom.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa($"Nhóm \"{nhom.TenNhom}\" trên web: " + string.Join(", ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu nhóm \"{nhom.TenNhom}\".");
        return VeTrang("thuc-don", id);
    }

    // Thứ tự nhóm trên web: ids theo thứ tự mới (chỉ các nhóm đang lên web).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThuTuNhom(int[]? ids)
    {
        ids ??= [];
        var dsNhom = await db.NhomMons.Where(x => x.HienTrenWeb).ToListAsync();
        if (ids.Length != dsNhom.Count || ids.Distinct().Count() != ids.Length || ids.Any(i => dsNhom.All(x => x.Id != i)))
        { this.BaoLoi("Danh sách nhóm đã thay đổi. Hãy tải lại trang rồi xếp lại."); return VeTrang("thuc-don"); }
        for (var i = 0; i < ids.Length; i++) dsNhom.First(x => x.Id == ids[i]).ThuTuWeb = i + 1;
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa("Xếp thứ tự nhóm trên web: " + string.Join(" → ", ids.Select(i => dsNhom.First(x => x.Id == i).TenNhom)), 300));
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu thứ tự nhóm trên web.");
        return VeTrang("thuc-don");
    }

    // Thứ tự món trong nhóm: chỉ hoán đổi số "Thứ tự món" giữa các món đang lên web của nhóm (món khác giữ nguyên số).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThuTuMon(int nhomId, int[]? ids)
    {
        ids ??= [];
        var nhom = await db.NhomMons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == nhomId);
        if (nhom == null) { this.BaoLoi("Không tìm thấy nhóm món."); return VeTrang("thuc-don"); }
        var dsMon = (await db.MonAns.Where(x => x.DangBan && x.HienTrenWeb).ToListAsync())
            .Where(x => WebsiteUtil.ChuanTen(x.Nhom) == WebsiteUtil.ChuanTen(nhom.TenNhom)).ToList();
        if (ids.Length != dsMon.Count || ids.Distinct().Count() != ids.Length || ids.Any(i => dsMon.All(x => x.Id != i)))
        { this.BaoLoi("Danh sách món đã thay đổi. Hãy tải lại trang rồi xếp lại."); return VeTrang("thuc-don", nhomId); }
        var cacSo = dsMon.Select(x => x.ThuTuHienThi).OrderBy(x => x).ToList();
        for (var i = 0; i < ids.Length; i++) dsMon.First(x => x.Id == ids[i]).ThuTuHienThi = cacSo[i];
        var dsDoi = await ThuTuUtil.GiaiTrungMonAsync(db, nhom.TenNhom, dsMon);
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa($"Xếp thứ tự món nhóm \"{nhom.TenNhom}\": " + string.Join(" → ", ids.Select(i => dsMon.First(x => x.Id == i).Ten))
            + (dsDoi.Count > 0 ? $"; dời: {ThuTuUtil.MoTa(dsDoi)}" : ""), 300));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu thứ tự món nhóm \"{nhom.TenNhom}\" (dùng chung với máy order).");
        return VeTrang("thuc-don", nhomId);
    }

    // ===================== MÓN =====================
    // Đưa món lên web / đổi ảnh món. Món (trừ combo) phải có ảnh. Nhóm của món chưa lên web thì bật nhóm luôn
    // với tên tiếng Anh, ảnh bìa và vị trí Quản lý chọn trong cùng popup.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DuaMonLenWeb(int monId, string? tenTiengAnhNhom, int? sauNhomId)
    {
        var mon = await db.MonAns.FirstOrDefaultAsync(x => x.Id == monId && x.DangBan);
        if (mon == null) { this.BaoLoi("Không tìm thấy món đang kinh doanh. Hãy tải lại trang."); return VeTrang("thuc-don"); }
        var anh = await WebsiteUtil.DocAnhAsync(Request.Form, "anhMon", "mon", Goc);
        if (anh.Loi != null) { this.BaoLoi(anh.Loi); return VeTrang("thuc-don"); }
        var anhSau = anh.KhongDoi ? mon.Anh : anh.GiaTri;
        var laCombo = WebsiteUtil.LaCombo(mon);
        if (!laCombo && !(TapTinUtil.DuongDanFileAnhMon(anhSau, Goc) is { } f && System.IO.File.Exists(f)))
        { this.BaoLoi($"Món \"{mon.Ten}\" chưa có ảnh. Hãy chọn ảnh trong thư viện hoặc tải ảnh mới."); return VeTrang("thuc-don"); }

        var nhom = (await db.NhomMons.ToListAsync()).FirstOrDefault(x => WebsiteUtil.ChuanTen(x.TenNhom) == WebsiteUtil.ChuanTen(mon.Nhom));
        var ghi = new List<string>();
        if (nhom != null && !nhom.HienTrenWeb && !laCombo)
        {
            var anhBia = await WebsiteUtil.DocAnhAsync(Request.Form, "anhBia", "bia", Goc);
            if (anhBia.Loi != null) { this.BaoLoi(anhBia.Loi); return VeTrang("thuc-don"); }
            var dsWeb = await db.NhomMons.Where(x => x.HienTrenWeb).OrderBy(x => x.ThuTuWeb).ToListAsync();
            var viTri = sauNhomId is int s && dsWeb.FindIndex(x => x.Id == s) is var i && i >= 0 ? i + 1 : sauNhomId == 0 ? 0 : dsWeb.Count;
            dsWeb.Insert(viTri, nhom);
            for (var k = 0; k < dsWeb.Count; k++) dsWeb[k].ThuTuWeb = k + 1;
            nhom.HienTrenWeb = true;
            var en = KiemTraUtil.ChuanHoa(tenTiengAnhNhom, 80);
            if (en.Length > 0) nhom.TenTiengAnh = en;
            if (!anhBia.KhongDoi) nhom.AnhBia = anhBia.GiaTri;
            nhom.CapNhatLuc = DateTime.Now;
            ghi.Add($"bật nhóm \"{nhom.TenNhom}\" trên web (vị trí {viTri + 1})");
        }
        var daHien = mon.HienTrenWeb;
        if (!anh.KhongDoi && mon.Anh != anh.GiaTri) { mon.Anh = anh.GiaTri; ghi.Add("đổi ảnh món"); }
        mon.HienTrenWeb = true;
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", KiemTraUtil.ChuanHoa((daHien ? $"Sửa món \"{mon.Ten}\" trên web" : $"Đưa món \"{mon.Ten}\" lên web")
            + (ghi.Count > 0 ? ": " + string.Join(", ", ghi) : ""), 300));
        await db.SaveChangesAsync();
        this.ThanhCong(daHien ? $"Đã cập nhật món \"{mon.Ten}\" trên web." : $"Đã đưa món \"{mon.Ten}\" lên web." + (mon.HetMon ? " Món đang hết nên tạm ẩn cho tới khi Bếp báo còn." : ""));
        return VeTrang("thuc-don", nhom?.Id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnMon(int monId)
    {
        var mon = await db.MonAns.FirstOrDefaultAsync(x => x.Id == monId);
        if (mon == null) { this.BaoLoi("Không tìm thấy món."); return VeTrang("thuc-don"); }
        mon.HienTrenWeb = false;
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", $"Ẩn món \"{mon.Ten}\" khỏi web");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã ẩn món \"{mon.Ten}\" khỏi web (máy order không bị ảnh hưởng).");
        return VeTrang("thuc-don", await NhomIdAsync(mon));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiNoiBat(int monId, bool bat)
    {
        var mon = await db.MonAns.FirstOrDefaultAsync(x => x.Id == monId);
        if (mon == null) { this.BaoLoi("Không tìm thấy món."); return VeTrang("thuc-don"); }
        mon.LaMonDacTrung = bat;
        KhoUtil.GhiNhatKy(db, NhanVienId, "Website", (bat ? "Đặt" : "Bỏ") + $" món nổi bật \"{mon.Ten}\"");
        await db.SaveChangesAsync();
        this.ThanhCong(bat ? $"\"{mon.Ten}\" là món nổi bật (nhãn \"Nên thử\" trên web)." : $"Đã bỏ món nổi bật \"{mon.Ten}\".");
        return VeTrang("thuc-don", await NhomIdAsync(mon));
    }

    private async Task<int?> NhomIdAsync(MonAn mon) =>
        (await db.NhomMons.AsNoTracking().ToListAsync()).FirstOrDefault(x => WebsiteUtil.ChuanTen(x.TenNhom) == WebsiteUtil.ChuanTen(mon.Nhom))?.Id;
}
