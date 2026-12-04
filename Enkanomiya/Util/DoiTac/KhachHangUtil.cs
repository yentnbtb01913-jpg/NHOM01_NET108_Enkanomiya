using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.DoiTac;

// Nghiệp vụ dùng chung của Danh mục › Khách hàng: mã KH000xxx, nhóm Khách VIP, gộp khách hàng trùng.
public static class KhachHangUtil
{
    public const string TienToMa = "KH";
    public const string MaNhomVip = "VIP";
    private const string KhoaDaChuyenVip = "KhachHang.DaChuyenVipSangNhom";
    public static readonly string[] GioiTinh = ["Nam", "Nữ", "Khác"];
    public static readonly string[] NgheNghiepGoiY = ["Doanh nhân", "Nhân viên văn phòng", "Công chức", "Kinh doanh tự do", "Sinh viên", "Khác"];

    public static string HienThiMa(KhachHang k) => string.IsNullOrWhiteSpace(k.Ma) ? TienToMa + k.Id.ToString("D6") : k.Ma!;

    private static int SoCuaMa(string? ma)
    {
        var m = Regex.Match(ma ?? "", "^" + TienToMa + @"(\d+)$", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var so) ? so : 0;
    }

    // Mã gợi ý tiếp theo: KH + 6 chữ số, lớn hơn mọi mã KH đang có.
    public static async Task<string> MaTiepTheoAsync(NhaHangDbContext db, int congThem = 0)
    {
        var dsMa = await db.KhachHangs.Where(x => x.Ma != null).Select(x => x.Ma).ToListAsync();
        var lonNhat = dsMa.Select(SoCuaMa).DefaultIfEmpty(0).Max();
        return $"{TienToMa}{lonNhat + 1 + congThem:D6}";
    }

    // Khách tạo từ Đặt bàn website, Lễ tân, Thu ngân... tự nhận mã kế tiếp.
    public static async Task GanMaNeuThieuAsync(NhaHangDbContext db, KhachHang k)
    {
        if (!string.IsNullOrWhiteSpace(k.Ma)) return;
        k.Ma = await MaTiepTheoAsync(db);
    }

    public static async Task<int?> LayIdNhomVipAsync(NhaHangDbContext db) =>
        (await db.NhomKhachHangs.FirstOrDefaultAsync(x => x.Ma == MaNhomVip))?.Id;

    // Cờ VIP cũ (Thu ngân hiện nhãn VIP) tính theo nhóm có mã VIP.
    public static async Task DongBoVipAsync(NhaHangDbContext db)
    {
        var idVip = await LayIdNhomVipAsync(db);
        foreach (var k in await db.KhachHangs.ToListAsync())
        {
            var vip = idVip != null && k.NhomKhachHangId == idVip;
            if (k.VIP != vip) k.VIP = vip;
        }
        await db.SaveChangesAsync();
    }

    // Chạy khi khởi động: tạo nhóm Khách VIP, chuyển khách VIP cũ vào nhóm (một lần), cấp mã cho khách chưa có mã.
    public static async Task KhoiTaoAsync(NhaHangDbContext db)
    {
        var vip = await db.NhomKhachHangs.FirstOrDefaultAsync(x => x.Ma == MaNhomVip);
        if (vip == null)
        {
            vip = new NhomKhachHang { Ma = MaNhomVip, Ten = "Khách VIP", GhiChu = "Nhóm hệ thống: Thu ngân hiện nhãn VIP cho khách thuộc nhóm này." };
            db.NhomKhachHangs.Add(vip);
            await db.SaveChangesAsync();
        }
        if (!await db.ThietLapHeThongs.AnyAsync(x => x.Ma == KhoaDaChuyenVip))
        {
            foreach (var k in await db.KhachHangs.Where(x => x.VIP && x.NhomKhachHangId == null).ToListAsync()) k.NhomKhachHangId = vip.Id;
            db.ThietLapHeThongs.Add(new ThietLapHeThong { Ma = KhoaDaChuyenVip, GiaTri = "true", CapNhatLuc = DateTime.Now });
            await db.SaveChangesAsync();
        }
        var thieuMa = await db.KhachHangs.Where(x => x.Ma == null || x.Ma == "").OrderBy(x => x.Id).ToListAsync();
        if (thieuMa.Count > 0)
        {
            var daCo = (await db.KhachHangs.Where(x => x.Ma != null && x.Ma != "").Select(x => x.Ma!).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var k in thieuMa)
            {
                // Giữ đúng mã cũ đang in trên hóa đơn (KH + Id) nếu chưa bị dùng.
                var ma = TienToMa + k.Id.ToString("D6");
                if (daCo.Contains(ma)) ma = $"{TienToMa}{daCo.Select(SoCuaMa).DefaultIfEmpty(0).Max() + 1:D6}";
                k.Ma = ma; daCo.Add(ma);
            }
            await db.SaveChangesAsync();
        }
        await DongBoVipAsync(db);
    }

    // Số chứng từ đang tham chiếu khách hàng (đặt bàn, đơn hàng, phiếu thu) – dùng để chặn xóa và báo khi gộp.
    public static async Task<Dictionary<int, int>> DemPhatSinhAsync(NhaHangDbContext db)
    {
        var ds = (await db.DatChos.Where(x => x.KhachHangId != null).Select(x => x.KhachHangId!.Value).ToListAsync())
            .Concat(await db.DonHangs.Where(x => x.KhachHangId != null).Select(x => x.KhachHangId!.Value).ToListAsync())
            .Concat(await db.ThuTiens.Where(x => x.KhachHangId != null).Select(x => x.KhachHangId!.Value).ToListAsync());
        return ds.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    }

    // Gộp khách hàng: chuyển toàn bộ đặt bàn, đơn hàng, phiếu thu của các khách bị gộp sang khách giữ lại,
    // bổ sung thông tin còn trống của khách giữ lại từ khách bị gộp, rồi xóa khách bị gộp.
    public static async Task<(int SoKhach, int SoChungTu)> GopAsync(NhaHangDbContext db, int giuLaiId, IReadOnlyCollection<int> gopIds)
    {
        var giu = await db.KhachHangs.FindAsync(giuLaiId) ?? throw new ArgumentException("Khách hàng giữ lại không còn tồn tại.");
        var dsGop = await db.KhachHangs.Where(x => gopIds.Contains(x.Id) && x.Id != giuLaiId).ToListAsync();
        if (dsGop.Count == 0) throw new ArgumentException("Chưa chọn khách hàng cần gộp.");
        var ids = dsGop.Select(x => x.Id).ToList();
        var soChungTu = 0;
        foreach (var x in await db.DatChos.Where(x => x.KhachHangId != null && ids.Contains(x.KhachHangId.Value)).ToListAsync()) { x.KhachHangId = giu.Id; soChungTu++; }
        foreach (var x in await db.DonHangs.Where(x => x.KhachHangId != null && ids.Contains(x.KhachHangId.Value)).ToListAsync()) { x.KhachHangId = giu.Id; soChungTu++; }
        foreach (var x in await db.ThuTiens.Where(x => x.KhachHangId != null && ids.Contains(x.KhachHangId.Value)).ToListAsync()) { x.KhachHangId = giu.Id; soChungTu++; }
        foreach (var k in dsGop)
        {
            giu.DienThoai ??= k.DienThoai; giu.Email ??= k.Email; giu.DiaChi ??= k.DiaChi; giu.NhomKhachHangId ??= k.NhomKhachHangId;
            giu.CCCD ??= k.CCCD; giu.SoHoChieu ??= k.SoHoChieu; giu.NgaySinh ??= k.NgaySinh; giu.GioiTinh ??= k.GioiTinh;
            giu.NgheNghiep ??= k.NgheNghiep; giu.TenCongTy ??= k.TenCongTy; giu.MaSoThue ??= k.MaSoThue; giu.MaDonViQhns ??= k.MaDonViQhns;
            if (!string.IsNullOrWhiteSpace(k.GhiChu) && !(giu.GhiChu ?? "").Contains(k.GhiChu))
                giu.GhiChu = KiemTraUtil.ChuanHoa(string.Join("; ", new[] { giu.GhiChu, k.GhiChu }.Where(x => !string.IsNullOrWhiteSpace(x))), 500);
        }
        await db.SaveChangesAsync();
        db.KhachHangs.RemoveRange(dsGop);
        await db.SaveChangesAsync();
        await DongBoVipAsync(db);
        return (dsGop.Count, soChungTu);
    }
}
