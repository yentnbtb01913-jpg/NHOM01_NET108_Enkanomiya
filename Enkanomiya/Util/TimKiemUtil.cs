namespace QuanLyNhaHangMVC.Util;

// Tiện ích chuẩn hóa từ khóa trước khi dùng trong điều kiện tìm kiếm.
public static class TimKiemUtil
{
    // Loại khoảng trắng thừa và giới hạn độ dài để tránh truy vấn không cần thiết.
    public static string ChuanHoaTuKhoa(string? tuKhoa, int doDaiToiDa = 120)
    {
        if (string.IsNullOrWhiteSpace(tuKhoa)) return string.Empty;
        var ketQua = string.Join(' ', tuKhoa.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return ketQua[..Math.Min(ketQua.Length, doDaiToiDa)];
    }
}
