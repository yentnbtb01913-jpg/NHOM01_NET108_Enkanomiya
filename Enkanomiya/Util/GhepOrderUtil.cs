using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Ghép order (giống CUKCUK): order bị ghép chuyển sang "Đã ghép", ghi GhepVaoDonId là order chính
// và VẪN GIỮ BÀN. Bàn đó còn tính là đang phục vụ chừng nào order chính còn mở;
// order chính thanh toán hoặc bị hủy thì mọi bàn ghép tự trống.
public static class GhepOrderUtil
{
    // Order đang chiếm bàn: order còn mở (trừ đặt trước, đã ghép) hoặc order đã ghép mà order chính còn mở.
    public static IQueryable<DonHang> DonChiemBan(NhaHangDbContext db) =>
        db.DonHangs.Where(x => x.BanAnId != null && (
            (x.TrangThai != "Đã thanh toán" && x.TrangThai != "Đã hủy" && x.TrangThai != "Đặt trước" && x.TrangThai != "Đã ghép")
            || (x.TrangThai == "Đã ghép" && db.DonHangs.Any(p => p.Id == x.GhepVaoDonId
                    && p.TrangThai != "Đã thanh toán" && p.TrangThai != "Đã hủy"))));

    // Các bàn ghép của từng order chính: khóa là Id order chính, giá trị là danh sách bàn theo số bàn.
    public static async Task<Dictionary<int, List<BanAn>>> LayBanGhepAsync(NhaHangDbContext db, IEnumerable<int> dsDonChinhId)
    {
        var ids = dsDonChinhId.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, List<BanAn>>();
        var ds = await db.DonHangs.AsNoTracking().Include(x => x.BanAn).ThenInclude(x => x!.KhuVucLienKet)
            .Where(x => x.TrangThai == "Đã ghép" && x.GhepVaoDonId != null && ids.Contains(x.GhepVaoDonId.Value) && x.BanAnId != null)
            .ToListAsync();
        return ds.Where(x => x.BanAn != null).GroupBy(x => x.GhepVaoDonId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.BanAn!).OrderBy(b => b.SoBan).ToList());
    }

    // "2 + 8 + 9": số bàn chính trước, các bàn ghép sau. Không có bàn chính thì trả về chuỗi rỗng.
    public static string NoiSoBan(BanAn? banChinh, IEnumerable<BanAn>? banGhep) =>
        banChinh == null ? "" : string.Join(" + ", new[] { banChinh.SoBan }.Concat((banGhep ?? []).Select(b => b.SoBan)));

    // Lấy chuỗi số bàn cho một order từ bảng bàn ghép đã nạp.
    public static string NoiSoBan(DonHang don, IReadOnlyDictionary<int, List<BanAn>>? bangGhep) =>
        NoiSoBan(don.BanAn, bangGhep != null && bangGhep.TryGetValue(don.Id, out var ds) ? ds : null);
}
