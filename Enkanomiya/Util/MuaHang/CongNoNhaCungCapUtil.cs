using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.MuaHang;

// Mục 2 – Mua hàng: công nợ nhà cung cấp.
// Nợ phát sinh = tổng tiền các phiếu nhập hàng "Ghi nợ"; đã trả = tổng phân bổ của phiếu chi trả nợ vào phiếu đó.
public static class CongNoNhaCungCapUtil
{
    // GiaoDichQuy.LoaiPhieu của phiếu chi trả nợ nhà cung cấp (lập ở Mua hàng › Trả nợ).
    public const string LoaiPhieuTraNo = "Trả nợ NCC";
    private static readonly System.Globalization.CultureInfo Vn = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    // Số tiền hiển thị trong thông báo / nhật ký: "1.250.000đ" (không phụ thuộc ngôn ngữ của máy chủ).
    public static string Tien(decimal soTien) => soTien.ToString("N0", Vn) + "đ";

    // Phân bổ của các phiếu chi trả nợ: Id phiếu chi → danh sách (số phiếu nhập, số trả).
    public static async Task<Dictionary<int, List<(string SoPhieu, decimal SoTien)>>> LayPhanBoTheoPhieuChiAsync(NhaHangDbContext db, IEnumerable<int> idsPhieuChi)
    {
        var ids = idsPhieuChi.Distinct().ToList();
        if (ids.Count == 0) return [];
        var ds = await db.PhanBoTraNoNhaCungCaps.AsNoTracking().Where(x => ids.Contains(x.GiaoDichQuyId)).ToListAsync();
        var idsPhieu = ds.Select(x => x.PhieuNhapHangId).Distinct().ToList();
        var so = await db.PhieuNhapHangs.AsNoTracking().Where(x => idsPhieu.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.SoPhieu);
        return ds.GroupBy(x => x.GiaoDichQuyId).ToDictionary(g => g.Key,
            g => g.OrderBy(x => x.Id).Select(x => (so.GetValueOrDefault(x.PhieuNhapHangId, "?"), x.SoTien)).ToList());
    }

    public record PhieuNo(int PhieuNhapHangId, string SoPhieu, DateTime Ngay, int NhaCungCapId, decimal TongTien, decimal DaTra)
    {
        public decimal ConNo => Math.Max(0, TongTien - DaTra);
    }

    public record NoNhaCungCap(int NhaCungCapId, string Ma, string Ten, decimal TongNo, decimal DaTra, int SoPhieuConNo)
    {
        public decimal ConNo => Math.Max(0, TongNo - DaTra);
    }

    // Các phiếu ghi nợ còn nợ (mặc định) của một hoặc mọi nhà cung cấp, phiếu cũ trước.
    public static async Task<List<PhieuNo>> LayPhieuNoAsync(NhaHangDbContext db, int? nhaCungCapId = null, bool chiPhieuConNo = true)
    {
        var truyVan = db.PhieuNhapHangs.AsNoTracking().Where(x => x.HinhThuc == PhieuNhapHang.GhiNo && x.NhaCungCapId != null);
        if (nhaCungCapId is int n) truyVan = truyVan.Where(x => x.NhaCungCapId == n);
        var dsPhieu = await truyVan.Select(x => new { x.Id, x.SoPhieu, x.Ngay, NhaCungCapId = x.NhaCungCapId!.Value, x.TongTien }).ToListAsync();
        var ids = dsPhieu.Select(x => x.Id).ToList();
        var daTra = (await db.PhanBoTraNoNhaCungCaps.AsNoTracking().Where(x => ids.Contains(x.PhieuNhapHangId))
                .Select(x => new { x.PhieuNhapHangId, x.SoTien }).ToListAsync())
            .GroupBy(x => x.PhieuNhapHangId).ToDictionary(g => g.Key, g => g.Sum(x => x.SoTien));
        return dsPhieu.Select(x => new PhieuNo(x.Id, x.SoPhieu, x.Ngay, x.NhaCungCapId, x.TongTien, daTra.GetValueOrDefault(x.Id)))
            .Where(x => !chiPhieuConNo || x.ConNo > 0)
            .OrderBy(x => x.Ngay).ThenBy(x => x.PhieuNhapHangId).ToList();
    }

    // Danh sách nhà cung cấp đang nợ (màn Trả nợ): trả hết nợ thì không còn trong danh sách.
    public static async Task<List<NoNhaCungCap>> LayNhaCungCapDangNoAsync(NhaHangDbContext db)
    {
        var dsPhieu = await LayPhieuNoAsync(db);
        var ids = dsPhieu.Select(x => x.NhaCungCapId).Distinct().ToList();
        var ncc = await db.NhaCungCaps.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        return dsPhieu.GroupBy(x => x.NhaCungCapId)
            .Select(g => new NoNhaCungCap(g.Key, ncc[g.Key].Ma, ncc[g.Key].Ten, g.Sum(x => x.TongTien), g.Sum(x => x.DaTra), g.Count()))
            .OrderBy(x => x.Ma).ToList();
    }

    // Tổng nợ còn lại của một nhà cung cấp (kiểm tra Số nợ tối đa khi ghi nợ thêm).
    public static async Task<decimal> LayConNoAsync(NhaHangDbContext db, int nhaCungCapId) =>
        (await LayPhieuNoAsync(db, nhaCungCapId)).Sum(x => x.ConNo);

    // Chia số tiền trả vào các phiếu còn nợ: phiếu cũ trả trước, mỗi phiếu không vượt số còn nợ.
    // Trả về danh sách (phiếu, số tiền) và phần thừa (> 0 khi trả nhiều hơn tổng nợ).
    public static (List<(int PhieuNhapHangId, decimal SoTien)> PhanBo, decimal Thua) PhanBo(decimal soTien, IEnumerable<PhieuNo> dsPhieuNo)
    {
        var ketQua = new List<(int, decimal)>();
        var conLai = Math.Max(0, soTien);
        foreach (var p in dsPhieuNo.Where(x => x.ConNo > 0).OrderBy(x => x.Ngay).ThenBy(x => x.PhieuNhapHangId))
        {
            if (conLai <= 0) break;
            var tra = Math.Min(conLai, p.ConNo);
            ketQua.Add((p.PhieuNhapHangId, tra));
            conLai -= tra;
        }
        return (ketQua, conLai);
    }
}
