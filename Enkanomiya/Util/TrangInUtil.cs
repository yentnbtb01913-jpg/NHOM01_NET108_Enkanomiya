namespace QuanLyNhaHangMVC.Util;

// Trang in dùng chung giữa Thu ngân và Quản lý (ThuNgan/InHoaDon).
// Quản lý bán hàng › Hóa đơn mở trang in ở tab mới; khi đó giữ giao diện Quản lý và nút quay về đúng trang Hóa đơn của Quản lý.
// Mở từ màn hình Thu ngân (Tính tiền, Danh sách hóa đơn) thì giữ giao diện máy bán hàng của Thu ngân.
public static class TrangInUtil
{
    public const string ThamSoTuQuanLy = "quan-ly";

    // Nhận biết trang in được mở từ Quản lý bán hàng › Hóa đơn: tham số ?tu=quan-ly hoặc trang trước đó là /HoaDon (cùng máy chủ).
    public static bool MoTuQuanLy(HttpRequest yeuCau)
    {
        if (string.Equals(yeuCau.Query["tu"].ToString(), ThamSoTuQuanLy, StringComparison.OrdinalIgnoreCase)) return true;
        if (!Uri.TryCreate(yeuCau.Headers.Referer.ToString(), UriKind.Absolute, out var trangTruoc)) return false;
        if (!string.Equals(trangTruoc.Host, yeuCau.Host.Host, StringComparison.OrdinalIgnoreCase)) return false;
        var duongDan = trangTruoc.AbsolutePath;
        return duongDan.Equals("/HoaDon", StringComparison.OrdinalIgnoreCase) || duongDan.StartsWith("/HoaDon/", StringComparison.OrdinalIgnoreCase);
    }
}
