using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích dùng chung cho tồn kho thủ công và nhật ký quản trị.
public static class KhoUtil
{
    // Số tồn = tổng nhập - tổng xuất; không dùng giá trị lưu trùng trên nguyên liệu.
    public static async Task<Dictionary<int, decimal>> LayTonAsync(NhaHangDbContext db)
    {
        var chiTiets = await db.ChiTietPhieuKhos.AsNoTracking()
            .Select(x => new { x.NguyenVatLieuId, x.SoLuong, x.PhieuKho.Loai })
            .ToListAsync();

        return chiTiets.GroupBy(x => x.NguyenVatLieuId)
            .ToDictionary(x => x.Key, x => x.Sum(y => y.Loai == "Nhập" ? y.SoLuong : -y.SoLuong));
    }

    // Tồn theo từng kho (nhiều kho): khóa = (nguyên vật liệu, kho). khoId != null thì chỉ lấy kho đó.
    // Tổng tồn các kho của một nguyên vật liệu luôn bằng LayTonAsync (dòng cũ đã được gán kho ngầm định).
    public static async Task<Dictionary<(int NguyenVatLieuId, int KhoId), decimal>> LayTonTheoKhoAsync(NhaHangDbContext db, int? khoId = null)
    {
        var truyVan = db.ChiTietPhieuKhos.AsNoTracking().Where(x => x.KhoId != null);
        if (khoId is int k) truyVan = truyVan.Where(x => x.KhoId == k);
        var chiTiets = await truyVan.Select(x => new { x.NguyenVatLieuId, KhoId = x.KhoId!.Value, x.SoLuong, x.PhieuKho.Loai }).ToListAsync();
        return chiTiets.GroupBy(x => (x.NguyenVatLieuId, x.KhoId))
            .ToDictionary(x => x.Key, x => x.Sum(y => y.Loai == "Nhập" ? y.SoLuong : -y.SoLuong));
    }

    // Kho mặc định của hệ thống (KHO01, không có thì kho đang theo dõi đầu tiên); null nếu chưa có kho nào.
    public static async Task<int?> LayKhoMacDinhAsync(NhaHangDbContext db)
    {
        var dsKho = await db.Khos.AsNoTracking().OrderBy(x => x.NgungTheoDoi).ThenBy(x => x.Id).Select(x => new { x.Id, x.Ma }).ToListAsync();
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
