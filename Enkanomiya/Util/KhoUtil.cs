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
