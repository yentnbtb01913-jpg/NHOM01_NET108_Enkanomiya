using Microsoft.EntityFrameworkCore;

namespace QuanLyNhaHangMVC.Util;

// Kết quả phân trang dùng lại cho các danh sách dữ liệu lớn.
public sealed record KetQuaPhanTrang<T>(IReadOnlyList<T> DuLieu, int TongSo, int Trang, int KichThuocTrang);

// Tiện ích phân trang truy vấn; dữ liệu vẫn được lọc tại máy chủ.
public static class PhanTrangUtil
{
    // Đọc một trang hợp lệ, giới hạn số bản ghi để giao diện luôn phản hồi ổn định.
    public static async Task<KetQuaPhanTrang<T>> LayTrangAsync<T>(IQueryable<T> truyVan, int trang, int kichThuocTrang,
        CancellationToken huy = default)
    {
        var kichThuocDaChuanHoa = Math.Clamp(kichThuocTrang, 10, 100);
        var tongSo = await truyVan.CountAsync(huy);
        var tongTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)kichThuocDaChuanHoa));
        var trangDaChuanHoa = Math.Clamp(trang, 1, tongTrang);
        var duLieu = await truyVan.Skip((trangDaChuanHoa - 1) * kichThuocDaChuanHoa)
            .Take(kichThuocDaChuanHoa).ToListAsync(huy);

        return new KetQuaPhanTrang<T>(duLieu, tongSo, trangDaChuanHoa, kichThuocDaChuanHoa);
    }
}
