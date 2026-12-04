using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Util.Website;

// Website khách hàng: chân trang dùng chung, trang thực đơn (lời mở đầu, nhóm, món), thư viện ảnh món/ảnh bìa.
// Mọi nội dung lấy từ Thiết lập hệ thống › Thiết lập chung › Website khách hàng và Danh mục (món, nhóm món).
public static class WebsiteUtil
{
    public const string KhoaDaKhoiTao = "WEB.DaKhoiTao";
    public const string ThuMucAnhBia = "nhom-mon";
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");

    // ===================== CHÂN TRANG =====================
    public sealed record MangXaHoi(string Ma, string Ten, string Link);
    public sealed record ChanTrang(string TenNhaHang, string? DiaChi, string? DienThoai, string? SoGoi, string? Email,
        string? GioMo, string? GioDong, string? GhiChuGio, bool HienDiaChi, bool HienGio, bool HienLienHe,
        List<MangXaHoi> MangXaHoi, string? BanQuyen);

    // Các mạng xã hội theo thứ tự hiện trên chân trang (mã thiết lập, tên, biểu tượng SVG tự vẽ trong _ChanTrangKhach).
    public static readonly (string Ma, string Ten)[] CacMangXaHoi =
    [
        ("WEB.CT.Facebook", "Facebook"), ("WEB.CT.Zalo", "Zalo"), ("WEB.CT.TikTok", "TikTok"),
        ("WEB.CT.Instagram", "Instagram"), ("WEB.CT.YouTube", "YouTube"), ("WEB.CT.BanDo", "Google Maps")
    ];

    public static async Task<ChanTrang> LayChanTrangAsync(NhaHangDbContext db)
    {
        CauHinhNhaHang? ch = null;
        try { ch = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1); } catch (Exception) { }
        ch ??= new CauHinhNhaHang(); // chưa lưu Thông tin chung: dùng giờ mở cửa mặc định như các khối khác của web
        var tl = await ThietLapUtil.LayAsync(db);
        string? Gt(string ma) => tl.TryGetValue(ma, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
        string? Rong(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        var ten = Rong(ch?.Ten) ?? "Enkanomiya";
        var dt = Rong(ch?.DienThoai);
        var mxh = CacMangXaHoi.Select(x => (x, link: LinkMangXaHoi(x.Ma, Gt(x.Ma))))
            .Where(x => x.link != null).Select(x => new MangXaHoi(x.x.Ma, x.x.Ten, x.link!)).ToList();
        var banQuyen = Gt("WEB.CT.BanQuyen")?.Replace("{Nam}", DateTime.Today.Year.ToString()).Replace("{TenNhaHang}", ten);
        return new ChanTrang(ten, Rong(ch?.DiaChi), dt, dt == null ? null : new string(dt.Where(c => char.IsDigit(c) || c == '+').ToArray()),
            Rong(ch?.Email), Rong(ch?.GioMo), Rong(ch?.GioDong), Gt("WEB.CT.GhiChuGio"),
            ThietLapUtil.Bat(tl, "WEB.CT.HienDiaChi"), ThietLapUtil.Bat(tl, "WEB.CT.HienGio"), ThietLapUtil.Bat(tl, "WEB.CT.HienLienHe"),
            mxh, banQuyen);
    }

    // Kiểm tra link mạng xã hội khi lưu; trả lỗi hoặc null. Zalo nhận số điện thoại hoặc link zalo.me.
    public static string? KiemTraLink(string ma, string giaTri)
    {
        if (string.IsNullOrWhiteSpace(giaTri)) return null;
        var ten = CacMangXaHoi.FirstOrDefault(x => x.Ma == ma).Ten ?? ma;
        if (ma == "WEB.CT.Zalo" && Regex.IsMatch(giaTri, @"^\+?\d{8,15}$")) return null;
        if (!Uri.TryCreate(giaTri, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)
            return $"{ten}: phải là đường dẫn bắt đầu bằng https://" + (ma == "WEB.CT.Zalo" ? " hoặc số điện thoại Zalo." : ".");
        var host = u.Host.ToLowerInvariant();
        bool La(params string[] mien) => mien.Any(m => host == m || host.EndsWith("." + m));
        var dung = ma switch
        {
            "WEB.CT.Facebook" => La("facebook.com", "fb.com", "fb.me"),
            "WEB.CT.Zalo" => La("zalo.me", "zalo.vn"),
            "WEB.CT.TikTok" => La("tiktok.com"),
            "WEB.CT.Instagram" => La("instagram.com"),
            "WEB.CT.YouTube" => La("youtube.com", "youtu.be"),
            "WEB.CT.BanDo" => La("google.com", "maps.app.goo.gl", "goo.gl", "google.com.vn"),
            _ => true
        };
        return dung ? null : $"{ten}: đường dẫn không thuộc {ten}.";
    }

    private static string? LinkMangXaHoi(string ma, string? giaTri)
    {
        if (giaTri == null) return null;
        if (ma == "WEB.CT.Zalo" && Regex.IsMatch(giaTri, @"^\+?\d{8,15}$")) return "https://zalo.me/" + giaTri.TrimStart('+');
        return KiemTraLink(ma, giaTri) == null ? giaTri : null;
    }

    // ===================== TRANG THỰC ĐƠN =====================
    public sealed record NhomWeb(string Ma, string Ten, string? TenTiengAnh, string AnhBia, List<MonAn> Mon);
    public sealed record ThucDonWeb(bool HienLoiMoDau, string TieuDeLoiMoDau, List<string> LoiVi, List<string> LoiEn,
        List<NhomWeb> Nhom, List<MonAn> Combo);

    public const string AnhBiaMacDinh = "/images/thuc-don/td-bia-mac-dinh.jpg";

    public static bool LaCombo(MonAn mon) =>
        string.Equals(mon.LoaiMon, "Combo", StringComparison.OrdinalIgnoreCase) || TaoMa(mon.Nhom) == "combo";

    // Món lên web: đang bán, chưa hết, Quản lý đã tick "Hiện trên web".
    public static IQueryable<MonAn> MonTrenWeb(NhaHangDbContext db) => db.MonAns.Where(x => x.DangBan && !x.NgungBan && !x.HetMon && x.HienTrenWeb);

    public static async Task<ThucDonWeb> LayThucDonAsync(NhaHangDbContext db, string thuMucWwwroot)
    {
        var tl = await ThietLapUtil.LayAsync(db);
        var ch = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1);
        var ten = string.IsNullOrWhiteSpace(ch?.Ten) ? "Enkanomiya" : ch!.Ten.Trim();
        List<string> Doan(string ma) => (tl.GetValueOrDefault(ma) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.Replace("{TenNhaHang}", ten)).ToList();

        var mon = await MonTrenWeb(db).AsNoTracking().OrderBy(x => x.ThuTuHienThi).ThenBy(x => x.Ten).Take(800).ToListAsync();
        var dsNhom = await db.NhomMons.AsNoTracking().ToListAsync();
        var theoTen = dsNhom.GroupBy(x => ChuanTen(x.TenNhom)).ToDictionary(x => x.Key, x => x.First());

        var nhomWeb = new List<(int ThuTu, NhomWeb Nhom)>();
        foreach (var g in mon.Where(x => !LaCombo(x)).GroupBy(x => ChuanTen(x.Nhom)))
        {
            if (theoTen.TryGetValue(g.Key, out var n))
            {
                if (!n.HienTrenWeb) continue;
                nhomWeb.Add((n.ThuTuWeb, new NhomWeb(TaoMa(n.TenNhom), n.TenNhom, n.TenTiengAnh, DuongDanAnhBia(n.AnhBia, thuMucWwwroot) ?? AnhBiaMacDinh, g.ToList())));
            }
            else
            {
                // Món mang tên nhóm chưa có trong Danh mục › Nhóm món: vẫn hiện (cuối trang) để không mất món.
                var tenHien = g.First().Nhom?.Trim() is { Length: > 0 } t ? t : "Khác";
                nhomWeb.Add((int.MaxValue, new NhomWeb(TaoMa(tenHien), tenHien, null, AnhBiaMacDinh, g.ToList())));
            }
        }
        return new ThucDonWeb(ThietLapUtil.Bat(tl, "WEB.TD.HienLoiMoDau"), tl.GetValueOrDefault("WEB.TD.TieuDe") is { Length: > 0 } td ? td : "Lời mở đầu",
            Doan("WEB.TD.LoiVi"), Doan("WEB.TD.LoiEn"),
            nhomWeb.OrderBy(x => x.ThuTu).ThenBy(x => x.Nhom.Ten, StringComparer.Create(Vn, true)).Select(x => x.Nhom).ToList(),
            mon.Where(LaCombo).ToList());
    }

    public static string ChuanTen(string? ten)
    {
        var kq = string.Join(' ', (ten ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        return kq.Length > 0 ? kq : "khác";
    }

    // Mã không dấu của nhóm (neo cuộn trang #nhom-{ma}, tên file ảnh bìa cũ td-nhom-{ma}.jpg).
    public static string TaoMa(string? ten)
    {
        var chuoi = (ten ?? "").Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var kq = new StringBuilder();
        foreach (var c in chuoi)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) kq.Append(c);
            else if (kq.Length > 0 && kq[^1] != '-') kq.Append('-');
        }
        var ma = kq.ToString().Trim('-');
        return ma.Length == 0 ? "khac" : ma;
    }

    // ===================== ẢNH =====================
    // Ảnh bìa chỉ nhận đường dẫn trong /images/thuc-don/ hoặc /images/nhom-mon/ và file phải còn tồn tại.
    public static string? DuongDanAnhBia(string? anh, string thuMucWwwroot)
    {
        if (string.IsNullOrWhiteSpace(anh)) return null;
        var g = anh.Trim().Replace('\\', '/');
        if (g.Contains("..") || !(g.StartsWith("/images/thuc-don/", StringComparison.OrdinalIgnoreCase) || g.StartsWith($"/images/{ThuMucAnhBia}/", StringComparison.OrdinalIgnoreCase))) return null;
        return File.Exists(Path.Combine(thuMucWwwroot, g.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))) ? g : null;
    }

    public static bool CoAnhMon(MonAn mon, string thuMucWwwroot) =>
        TapTinUtil.DuongDanFileAnhMon(mon.Anh, thuMucWwwroot) is { } f && File.Exists(f);

    private static readonly string[] DuoiAnh = [".jpg", ".jpeg", ".png", ".webp"];
    private static IEnumerable<string> CacAnh(string thuMucWwwroot, string thuMucCon, Func<string, bool>? loc = null)
    {
        var tm = Path.Combine(thuMucWwwroot, "images", thuMucCon);
        if (!Directory.Exists(tm)) return [];
        return Directory.EnumerateFiles(tm).Where(f => DuoiAnh.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Select(Path.GetFileName).Where(f => loc == null || loc(f!)).OrderBy(f => f).Select(f => $"/images/{thuMucCon}/{f}");
    }

    // Thư viện ảnh món: ảnh mẫu (images/mon-an) + ảnh Quản lý đã tải lên (images/mon), kèm tên món đang dùng ảnh đó.
    public sealed record AnhThuVien(string DuongDan, string? DangDungCho);
    public static async Task<List<AnhThuVien>> ThuVienAnhMonAsync(NhaHangDbContext db, string thuMucWwwroot)
    {
        var dung = (await db.MonAns.AsNoTracking().Where(x => x.Anh != null && x.Anh != "").Select(x => new { x.Anh, x.Ten }).ToListAsync())
            .GroupBy(x => TapTinUtil.DuongDanAnhMon(x.Anh)!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => string.Join(", ", x.Select(y => y.Ten).Distinct().Take(3)), StringComparer.OrdinalIgnoreCase);
        return CacAnh(thuMucWwwroot, "mon-an").Concat(CacAnh(thuMucWwwroot, "mon"))
            .Select(d => new AnhThuVien(d, dung.GetValueOrDefault(d))).ToList();
    }

    // Thư viện ảnh bìa: ảnh bìa có sẵn (images/thuc-don/td-nhom-*, td-bia-mac-dinh) + ảnh bìa đã tải lên (images/nhom-mon).
    public static async Task<List<AnhThuVien>> ThuVienAnhBiaAsync(NhaHangDbContext db, string thuMucWwwroot)
    {
        var dung = (await db.NhomMons.AsNoTracking().Where(x => x.AnhBia != null && x.AnhBia != "").Select(x => new { x.AnhBia, x.TenNhom }).ToListAsync())
            .GroupBy(x => x.AnhBia!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => string.Join(", ", x.Select(y => y.TenNhom)), StringComparer.OrdinalIgnoreCase);
        return CacAnh(thuMucWwwroot, "thuc-don", f => f.StartsWith("td-nhom-") || f.StartsWith("td-bia-")).Concat(CacAnh(thuMucWwwroot, ThuMucAnhBia))
            .Select(d => new AnhThuVien(d, dung.GetValueOrDefault(d))).ToList();
    }

    // Đường dẫn chọn từ thư viện phải đúng là một ảnh đang có trong thư viện (không nhận đường dẫn tùy ý).
    public static bool LaAnhMonTrongThuVien(string duongDan, string thuMucWwwroot) =>
        CacAnh(thuMucWwwroot, "mon-an").Concat(CacAnh(thuMucWwwroot, "mon")).Contains(duongDan, StringComparer.OrdinalIgnoreCase);
    public static bool LaAnhBiaTrongThuVien(string duongDan, string thuMucWwwroot) =>
        CacAnh(thuMucWwwroot, "thuc-don", f => f.StartsWith("td-nhom-") || f.StartsWith("td-bia-")).Concat(CacAnh(thuMucWwwroot, ThuMucAnhBia))
            .Contains(duongDan, StringComparer.OrdinalIgnoreCase);

    // Ảnh mẫu (images/mon-an) lưu theo tên file như dữ liệu cũ; ảnh tải lên lưu nguyên đường dẫn.
    public static string GiaTriAnhMon(string duongDan) =>
        duongDan.StartsWith("/images/mon-an/", StringComparison.OrdinalIgnoreCase) ? Path.GetFileName(duongDan) : duongDan;

    // Đọc 3 trường của ô chọn ảnh dùng chung ({ten}Chon, {ten}Moi, {ten}Xoa). Trả về giá trị ảnh mới (đã lưu file nếu tải lên).
    // loai "mon": giá trị lưu vào MonAn.Anh; "bia": đường dẫn lưu vào NhomMon.AnhBia. KhongDoi = giữ nguyên ảnh hiện tại.
    public sealed record KetQuaAnh(bool KhongDoi, string? GiaTri, string? Loi);
    public static async Task<KetQuaAnh> DocAnhAsync(IFormCollection form, string ten, string loai, string thuMucWwwroot)
    {
        var tep = form.Files.GetFile(ten + "Moi");
        var chon = form[ten + "Chon"].ToString().Trim();
        var xoa = form[ten + "Xoa"].ToString() == "true";
        if (tep != null && tep.Length > 0)
        {
            try { return new(false, await TapTinUtil.LuuAnhAsync(tep, thuMucWwwroot, loai == "bia" ? ThuMucAnhBia : "mon"), null); }
            catch (ArgumentException ex) { return new(true, null, ex.Message); }
        }
        if (chon.Length > 0)
        {
            var hopLe = loai == "bia" ? LaAnhBiaTrongThuVien(chon, thuMucWwwroot) : LaAnhMonTrongThuVien(chon, thuMucWwwroot);
            if (!hopLe) return new(true, null, "Ảnh chọn không có trong thư viện. Hãy mở lại thư viện và chọn lại.");
            return new(false, loai == "bia" ? chon : GiaTriAnhMon(chon), null);
        }
        return xoa ? new(false, null, null) : new(true, null, null);
    }

    // ===================== KHỞI TẠO LẦN ĐẦU =====================
    // Tên tiếng Anh gợi ý và thứ tự ưu tiên (trước đây viết cứng trong Views/Khach/ThucDon.cshtml).
    private static readonly Dictionary<string, string> TenTiengAnhGoiY = new()
    {
        ["khai-vi"] = "Appetizers", ["sushi"] = "Sushi & Sashimi", ["mon-an"] = "Main dishes", ["mon-chinh"] = "Main dishes",
        ["trang-mieng"] = "Desserts", ["do-uong"] = "Beverages", ["goi"] = "Salads", ["salad"] = "Salads", ["hai-san"] = "Seafood",
        ["khac"] = "Others", ["lau"] = "Hot pot", ["nuong"] = "Grilled", ["combo"] = "Combo"
    };
    private static readonly string[] ThuTuQuenThuoc = ["khai-vi", "sushi", "mon-an", "mon-chinh", "trang-mieng", "do-uong"];

    private static string? TheoMa<T>(IReadOnlyDictionary<string, T> d, string ma, Func<T, string> lay) =>
        d.TryGetValue(ma, out var v) ? lay(v) : d.Where(x => ma.StartsWith(x.Key + "-")).OrderByDescending(x => x.Key.Length).Select(x => lay(x.Value)).FirstOrDefault();

    // Chạy một lần (cờ WEB.DaKhoiTao): giữ trang khách y như trước khi nâng cấp —
    // món đang hiện trên thực đơn → lên web; nhóm có sẵn → bật, gắn tên tiếng Anh, ảnh bìa td-nhom-{mã}.jpg, thứ tự cũ.
    public static async Task KhoiTaoAsync(NhaHangDbContext db, string thuMucWwwroot)
    {
        if (await db.ThietLapHeThongs.AnyAsync(x => x.Ma == KhoaDaKhoiTao)) return;
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        foreach (var m in await db.MonAns.ToListAsync()) m.HienTrenWeb = !m.KhongHienThiTrenThucDon;

        var anhCo = CacAnh(thuMucWwwroot, "thuc-don", f => f.StartsWith("td-nhom-"))
            .ToDictionary(d => Path.GetFileNameWithoutExtension(d)["td-nhom-".Length..], d => d);
        var dsNhom = await db.NhomMons.ToListAsync();
        var xep = dsNhom.Select(n => (n, ma: TaoMa(n.TenNhom)))
            .OrderBy(x => Array.FindIndex(ThuTuQuenThuoc, k => x.ma == k || x.ma.StartsWith(k + "-")) is var i && i >= 0 ? i : ThuTuQuenThuoc.Length)
            .ThenBy(x => x.n.TenNhom, StringComparer.Create(Vn, true)).ToList();
        var thuTu = 1;
        foreach (var (n, ma) in xep)
        {
            n.HienTrenWeb = true;
            n.ThuTuWeb = thuTu++;
            n.TenTiengAnh ??= TheoMa(TenTiengAnhGoiY, ma, x => x);
            n.AnhBia ??= TheoMa(anhCo, ma, x => x);
        }
        db.ThietLapHeThongs.Add(new ThietLapHeThong { Ma = KhoaDaKhoiTao, GiaTri = "true", CapNhatLuc = DateTime.Now });
        await db.SaveChangesAsync();
    }
}
