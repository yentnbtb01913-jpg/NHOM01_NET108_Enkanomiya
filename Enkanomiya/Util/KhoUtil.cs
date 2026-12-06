using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích dùng chung cho tồn kho thủ công và nhật ký quản trị.
public static class KhoUtil
{
    // Số tồn = tổng nhập - tổng xuất; không dùng giá trị lưu trùng trên nguyên liệu.
    // Phiếu chuyển kho không đổi tổng tồn (trừ kho xuất, cộng kho nhập) nên bỏ qua ở tổng theo nguyên vật liệu.
    // denLuc != null: chỉ tính chứng từ có ngày giờ ≤ denLuc (kiểm tra tồn tại thời điểm lập phiếu).
    public static async Task<Dictionary<int, decimal>> LayTonAsync(NhaHangDbContext db, DateTime? denLuc = null)
    {
        var truyVan = db.ChiTietPhieuKhos.AsNoTracking().Where(x => x.PhieuKho.Loai != "Chuyển");
        if (denLuc is DateTime d) truyVan = truyVan.Where(x => x.PhieuKho.Ngay <= d);
        var chiTiets = await truyVan.Select(x => new { x.NguyenVatLieuId, x.SoLuong, x.PhieuKho.Loai }).ToListAsync();

        return chiTiets.GroupBy(x => x.NguyenVatLieuId)
            .ToDictionary(x => x.Key, x => x.Sum(y => y.Loai == "Nhập" ? y.SoLuong : -y.SoLuong));
    }

    // Tồn theo từng kho (nhiều kho): khóa = (nguyên vật liệu, kho). khoId != null thì chỉ lấy kho đó.
    // Tổng tồn các kho của một nguyên vật liệu luôn bằng LayTonAsync (dòng cũ đã được gán kho ngầm định).
    // Dòng chuyển kho: trừ ở KhoId (kho xuất), cộng ở KhoNhapId (kho nhập). boQuaPhieuId: bỏ phiếu đang sửa.
    public static async Task<Dictionary<(int NguyenVatLieuId, int KhoId), decimal>> LayTonTheoKhoAsync(NhaHangDbContext db, int? khoId = null,
        DateTime? denLuc = null, int? boQuaPhieuId = null)
    {
        var truyVan = db.ChiTietPhieuKhos.AsNoTracking().Where(x => x.KhoId != null);
        if (denLuc is DateTime d) truyVan = truyVan.Where(x => x.PhieuKho.Ngay <= d);
        if (boQuaPhieuId is int bq) truyVan = truyVan.Where(x => x.PhieuKhoId != bq);
        var chiTiets = await truyVan.Select(x => new { x.NguyenVatLieuId, KhoId = x.KhoId!.Value, x.KhoNhapId, x.SoLuong, x.PhieuKho.Loai }).ToListAsync();
        var kq = new Dictionary<(int, int), decimal>();
        void Cong((int, int) k, decimal v) => kq[k] = kq.GetValueOrDefault(k) + v;
        foreach (var x in chiTiets)
        {
            if (x.Loai == "Nhập") Cong((x.NguyenVatLieuId, x.KhoId), x.SoLuong);
            else Cong((x.NguyenVatLieuId, x.KhoId), -x.SoLuong);
            if (x.Loai == "Chuyển" && x.KhoNhapId is int kn) Cong((x.NguyenVatLieuId, kn), x.SoLuong);
        }
        return khoId is int k ? kq.Where(x => x.Key.Item2 == k).ToDictionary(x => x.Key, x => x.Value) : kq;
    }

    // Khóa thiết lập lưu Id kho mặc định (Thiết lập hệ thống › Kho). Trống = chưa chọn.
    public const string KhoaKhoMacDinh = "KHO.KhoMacDinh";

    // Kho mặc định của hệ thống: kho chọn ở Thiết lập hệ thống › Kho (còn theo dõi);
    // chưa chọn thì KHO01, không có thì kho đang theo dõi đầu tiên; null nếu chưa có kho nào.
    public static async Task<int?> LayKhoMacDinhAsync(NhaHangDbContext db)
    {
        var dsKho = await db.Khos.AsNoTracking().OrderBy(x => x.NgungTheoDoi).ThenBy(x => x.Id).Select(x => new { x.Id, x.Ma, x.NgungTheoDoi }).ToListAsync();
        var daChon = await db.ThietLapHeThongs.AsNoTracking().Where(x => x.Ma == KhoaKhoMacDinh).Select(x => x.GiaTri).FirstOrDefaultAsync();
        if (int.TryParse(daChon, out var id) && dsKho.Any(x => x.Id == id && !x.NgungTheoDoi)) return id;
        return (dsKho.FirstOrDefault(x => x.Ma == KhoHang.NguyenVatLieuUtil.MaKhoMacDinh) ?? dsKho.FirstOrDefault())?.Id;
    }

    // Kho dùng cho một nguyên vật liệu khi chứng từ không chọn kho: kho ngầm định của NVL, không có thì kho mặc định.
    public static async Task<Dictionary<int, int?>> LayKhoNgamDinhAsync(NhaHangDbContext db, IEnumerable<int> dsNguyenVatLieuId)
    {
        var ids = dsNguyenVatLieuId.Distinct().ToList();
        var macDinh = await LayKhoMacDinhAsync(db);
        var ngamDinh = await db.NguyenVatLieux.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.KhoNgamDinhId);
        return ids.ToDictionary(id => id, id => ngamDinh.GetValueOrDefault(id) ?? macDinh);
    }

    // Ghi nhật ký thành công; không lưu mật khẩu và dữ liệu bí mật.
    public static void GhiNhatKy(NhaHangDbContext db, int? nhanVienId, string chucNang, string noiDung)
    {
        db.NhatKyThaoTacs.Add(new NhatKyThaoTac
        {
            NhanVienId = nhanVienId,
            ChucNang = KiemTraUtil.ChuanHoa(chucNang, 50),
            NoiDung = KiemTraUtil.ChuanHoa(noiDung, 300)
        });
    }
}
