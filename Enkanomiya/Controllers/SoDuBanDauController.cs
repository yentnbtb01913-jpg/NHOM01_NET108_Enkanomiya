using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Controllers;

// Thiết lập hệ thống › Nhập số dư ban đầu (giống CUKCUK): số tiền đang có trong quỹ tiền mặt, từng tài khoản tiền gửi
// và tồn kho nguyên vật liệu tại thời điểm bắt đầu dùng phần mềm. Sổ quỹ và tồn kho tự cộng các số dư này.
[Authorize(Policy = "ChiQuanLy")]
public class SoDuBanDauController(NhaHangDbContext db) : CoSoController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? tab)
    {
        ViewBag.Tab = tab is "tiengui" or "tonkho" ? tab : "tienmat";
        ViewBag.TienMat = await db.SoDuBanDaus.AsNoTracking().Where(x => x.Loai == SoDuBanDau.TienMat).SumAsync(x => (decimal?)x.SoTien) ?? 0;
        ViewBag.TienGui = await db.SoDuBanDaus.AsNoTracking().Where(x => x.Loai == SoDuBanDau.TienGui && x.TheNganHangId != null)
            .GroupBy(x => x.TheNganHangId!.Value).Select(g => new { g.Key, Tong = g.Sum(y => y.SoTien) }).ToDictionaryAsync(x => x.Key, x => x.Tong);
        ViewBag.CacTaiKhoan = await db.TheNganHangs.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync();
        ViewBag.NguyenVatLieu = await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        var phieu = await SoDuKhoUtil.LayPhieuAsync(db, true);
        ViewBag.PhieuKho = phieu;
        ViewBag.CapNhat = await db.SoDuBanDaus.AsNoTracking().OrderByDescending(x => x.CapNhatLuc).Select(x => (DateTime?)x.CapNhatLuc).FirstOrDefaultAsync();
        return View();
    }

    private static readonly System.Globalization.CultureInfo Vn = new("vi-VN");
    private static string T(decimal x) => x.ToString("#,##0", Vn);

    // Số tiền nhập dạng "1.250.000" — chỉ lấy chữ số (đồng, không có phần lẻ).
    private static bool DocTien(string? s, out decimal tien)
    {
        tien = 0;
        var so = new string((s ?? "").Where(char.IsDigit).ToArray());
        if (so.Length == 0) return (s ?? "").Trim().Length == 0;
        if (so.Length > 15) return false;
        tien = decimal.Parse(so);
        return true;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuTienMat(string? soTien)
    {
        if (!DocTien(soTien, out var tien))
        {
            this.BaoLoi("Số dư tiền mặt không hợp lệ (chỉ nhập số, tối đa 15 chữ số).");
            return RedirectToAction(nameof(Index), new { tab = "tienmat" });
        }
        var cu = await db.SoDuBanDaus.Where(x => x.Loai == SoDuBanDau.TienMat).ToListAsync();
        var truoc = cu.Sum(x => x.SoTien);
        if (truoc == tien && cu.Count <= 1)
        {
            this.ThanhCong("Số dư tiền mặt không thay đổi.");
            return RedirectToAction(nameof(Index), new { tab = "tienmat" });
        }
        db.SoDuBanDaus.RemoveRange(cu);
        if (tien > 0)
            db.SoDuBanDaus.Add(new SoDuBanDau { Loai = SoDuBanDau.TienMat, SoTien = tien, CapNhatLuc = DateTime.Now, NguoiCapNhatId = NhanVienId });
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDuBanDau", $"Số dư ban đầu quỹ tiền mặt: {T(truoc)} → {T(tien)}");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã cất số dư ban đầu quỹ tiền mặt: {T(tien)} đ.");
        return RedirectToAction(nameof(Index), new { tab = "tienmat" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuTienGui(int[]? theId, string[]? soTien)
    {
        theId ??= []; soTien ??= [];
        if (theId.Length != soTien.Length || theId.Distinct().Count() != theId.Length)
        {
            this.BaoLoi("Dữ liệu tài khoản tiền gửi không hợp lệ. Hãy tải lại trang.");
            return RedirectToAction(nameof(Index), new { tab = "tiengui" });
        }
        var moi = new Dictionary<int, decimal>();
        for (var i = 0; i < theId.Length; i++)
        {
            if (!DocTien(soTien[i], out var t))
            {
                this.BaoLoi("Có số dư tiền gửi không hợp lệ (chỉ nhập số, tối đa 15 chữ số).");
                return RedirectToAction(nameof(Index), new { tab = "tiengui" });
            }
            moi[theId[i]] = t;
        }
        var hopLe = await db.TheNganHangs.Where(x => theId.Contains(x.Id)).Select(x => new { x.Id, x.Ten }).ToDictionaryAsync(x => x.Id, x => x.Ten);
        if (hopLe.Count != theId.Length)
        {
            this.BaoLoi("Có tài khoản không còn tồn tại. Hãy tải lại trang.");
            return RedirectToAction(nameof(Index), new { tab = "tiengui" });
        }

        var cu = await db.SoDuBanDaus.Where(x => x.Loai == SoDuBanDau.TienGui).ToListAsync();
        var thayDoi = new List<string>();
        foreach (var (id, tien) in moi)
        {
            var dong = cu.Where(x => x.TheNganHangId == id).ToList();
            var truoc = dong.Sum(x => x.SoTien);
            if (truoc == tien && dong.Count <= 1) continue;
            db.SoDuBanDaus.RemoveRange(dong);
            if (tien > 0)
                db.SoDuBanDaus.Add(new SoDuBanDau { Loai = SoDuBanDau.TienGui, TheNganHangId = id, SoTien = tien, CapNhatLuc = DateTime.Now, NguoiCapNhatId = NhanVienId });
            thayDoi.Add($"{hopLe[id]}: {T(truoc)} → {T(tien)}");
        }
        // Dòng lạc (không gắn tài khoản) không dùng được ở sổ chi tiết; dọn luôn.
        db.SoDuBanDaus.RemoveRange(cu.Where(x => x.TheNganHangId == null));
        if (thayDoi.Count == 0)
        {
            await db.SaveChangesAsync();
            this.ThanhCong("Số dư tiền gửi không thay đổi.");
            return RedirectToAction(nameof(Index), new { tab = "tiengui" });
        }
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDuBanDau", "Số dư ban đầu tiền gửi: " + string.Join("; ", thayDoi));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã cất số dư ban đầu tiền gửi ({thayDoi.Count} tài khoản thay đổi).");
        return RedirectToAction(nameof(Index), new { tab = "tiengui" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuTonKho(DateTime? ngay, int[]? nguyenLieuId, decimal?[]? soLuong, decimal?[]? donGia)
    {
        nguyenLieuId ??= []; soLuong ??= []; donGia ??= [];
        IActionResult Loi(string s) { this.BaoLoi(s); return RedirectToAction(nameof(Index), new { tab = "tonkho" }); }
        if (nguyenLieuId.Length != soLuong.Length || nguyenLieuId.Length != donGia.Length || nguyenLieuId.Distinct().Count() != nguyenLieuId.Length)
            return Loi("Dữ liệu tồn kho không hợp lệ. Hãy tải lại trang.");
        if (ngay is not DateTime ngaySoDu || ngaySoDu.Year < 2000 || ngaySoDu.Date > DateTime.Today)
            return Loi("Ngày số dư tồn kho không hợp lệ (không được sau ngày hôm nay).");
        for (var i = 0; i < nguyenLieuId.Length; i++)
        {
            if ((soLuong[i] ?? 0) < 0 || (donGia[i] ?? 0) < 0) return Loi("Số lượng và đơn giá không được âm.");
            if ((soLuong[i] ?? 0) > 999_999_999 || (donGia[i] ?? 0) > 999_999_999_999) return Loi("Số lượng hoặc đơn giá quá lớn.");
        }

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var nvl = await db.NguyenVatLieux.Where(x => nguyenLieuId.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        if (nvl.Count != nguyenLieuId.Length) return Loi("Có nguyên vật liệu không còn tồn tại. Hãy tải lại trang.");

        var phieu = await SoDuKhoUtil.LayPhieuAsync(db, false);
        var cu = phieu?.ChiTiets.GroupBy(x => x.NguyenVatLieuId).ToDictionary(x => x.Key, x => x.Sum(y => y.SoLuong)) ?? [];
        var ton = await KhoUtil.LayTonAsync(db);

        // Giảm số dư đầu kỳ không được làm tồn hiện tại âm (đã xuất dùng phần đó rồi).
        var am = new List<string>();
        for (var i = 0; i < nguyenLieuId.Length; i++)
        {
            var id = nguyenLieuId[i];
            var tonMoi = ton.GetValueOrDefault(id) - cu.GetValueOrDefault(id) + (soLuong[i] ?? 0);
            if (tonMoi < 0) am.Add($"{nvl[id].Ten} (tồn sẽ là {tonMoi:0.###} {nvl[id].DonVi})");
        }
        if (am.Count > 0) return Loi("Không giảm được số dư vì nguyên vật liệu đã xuất dùng: " + string.Join(", ", am.Take(5)) + (am.Count > 5 ? "…" : "") + ".");

        var dongMoi = nguyenLieuId.Select((id, i) => (id, sl: soLuong[i] ?? 0, gia: donGia[i] ?? 0)).Where(x => x.sl > 0).ToList();
        var soDong = 0;
        if (phieu == null && dongMoi.Count == 0)
        {
            this.ThanhCong("Chưa có số dư tồn kho nào để cất.");
            return RedirectToAction(nameof(Index), new { tab = "tonkho" });
        }
        var laMoi = phieu == null;
        phieu ??= new PhieuKho { SoPhieu = SoDuKhoUtil.SoPhieu, Loai = "Nhập", Nguon = SoDuKhoUtil.Nguon };
        if (!laMoi)
        {
            // Thay toàn bộ dòng cũ bằng dòng mới (không cộng dồn khi cất nhiều lần).
            db.ChiTietPhieuKhos.RemoveRange(phieu.ChiTiets.ToList());
            phieu.ChiTiets.Clear();
        }
        phieu.Ngay = ngaySoDu.Date;
        phieu.GhiChu = "Tồn kho đầu kỳ (Thiết lập hệ thống › Nhập số dư ban đầu)";
        phieu.NhanVienId = NhanVienId;
        var khoDong = await KhoUtil.LayKhoNgamDinhAsync(db, dongMoi.Select(x => x.id));
        foreach (var (id, sl, gia) in dongMoi)
        {
            var ct = new ChiTietPhieuKho { NguyenVatLieuId = id, SoLuong = sl, DonGia = gia, KhoId = khoDong.GetValueOrDefault(id) };
            phieu.ChiTiets.Add(ct);
            if (!laMoi) { ct.PhieuKhoId = phieu.Id; db.ChiTietPhieuKhos.Add(ct); }
            soDong++;
        }
        if (laMoi) { if (soDong > 0) db.PhieuKhos.Add(phieu); }
        else if (soDong == 0) db.PhieuKhos.Remove(phieu);
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDuBanDau", $"Số dư ban đầu tồn kho: {soDong} nguyên vật liệu, ngày {ngaySoDu:dd/MM/yyyy}, giá trị {T(dongMoi.Sum(x => x.sl * x.gia))}");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong($"Đã cất tồn kho đầu kỳ: {soDong} nguyên vật liệu.");
        return RedirectToAction(nameof(Index), new { tab = "tonkho" });
    }
}
