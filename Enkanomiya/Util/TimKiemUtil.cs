using System.Globalization;
using System.Text;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích tìm kiếm dùng chung cho mọi màn hình.
// Quy tắc khớp giống hệt bản JavaScript ở wwwroot/util/tim-kiem.js:
// bỏ dấu (đ -> d), không phân biệt hoa thường, bỏ khoảng trắng,
// gõ chữ cái đầu ("btc" tìm ra "Bánh tráng cuốn"), hoặc khớp một từ bất kỳ.
public static class TimKiemUtil
{
    // Loại khoảng trắng thừa và giới hạn độ dài để tránh truy vấn không cần thiết.
    public static string ChuanHoaTuKhoa(string? tuKhoa, int doDaiToiDa = 120)
    {
        if (string.IsNullOrWhiteSpace(tuKhoa)) return string.Empty;
        var ketQua = string.Join(' ', tuKhoa.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return ketQua[..Math.Min(ketQua.Length, doDaiToiDa)];
    }

    // Bỏ dấu tiếng Việt và chuyển về chữ thường: "Đặng Thị Ánh" -> "dang thi anh".
    public static string BoDau(string? giaTri)
    {
        if (string.IsNullOrWhiteSpace(giaTri)) return string.Empty;
        var tachDau = giaTri.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var ketQua = new StringBuilder(tachDau.Length);
        foreach (var kyTu in tachDau)
        {
            // Bỏ các dấu thanh và dấu mũ đã bị tách thành ký tự phụ.
            if (CharUnicodeInfo.GetUnicodeCategory(kyTu) != UnicodeCategory.NonSpacingMark) ketQua.Append(kyTu);
        }
        return ketQua.ToString().Normalize(NormalizationForm.FormC);
    }

    // Lấy chữ cái đầu của từng từ sau khi bỏ dấu: "Bánh tráng cuốn" -> "btc".
    public static string ChuCaiDau(string? giaTri)
    {
        var cacTu = BoDau(giaTri).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(cacTu.Select(tu => tu[0]));
    }

    // Kiểm tra một giá trị có khớp từ khóa không.
    // Từ khóa rỗng xem như khớp tất cả để bộ lọc không làm mất dữ liệu.
    public static bool KhopTuKhoa(string? giaTri, string? tuKhoa)
    {
        var tuKhoaGon = BoDau(ChuanHoaTuKhoa(tuKhoa));
        if (tuKhoaGon.Length == 0) return true;
        var giaTriGon = BoDau(giaTri);
        if (giaTriGon.Length == 0) return false;

        // 1. Khớp nguyên cụm, bỏ qua khoảng trắng: "chinga" vẫn tìm ra "Chị Nga".
        var tuKhoaLien = tuKhoaGon.Replace(" ", "");
        if (giaTriGon.Replace(" ", "").Contains(tuKhoaLien)) return true;

        // 2. Khớp chữ cái đầu: "btc" tìm ra "Bánh tráng cuốn".
        if (tuKhoaLien.Length >= 2 && ChuCaiDau(giaTri).Contains(tuKhoaLien)) return true;

        // 3. Khớp một từ bất kỳ (từ có từ 2 ký tự) ở đầu một từ của giá trị.
        var cacTuGiaTri = giaTriGon.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tuKhoaGon.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(tu => tu.Length >= 2)
            .Any(tu => cacTuGiaTri.Any(x => x.StartsWith(tu, StringComparison.Ordinal)));
    }

    // Lọc danh sách đã tải về bộ nhớ theo nhiều trường; khớp một trường là giữ lại.
    // Dùng sau khi đã giới hạn dữ liệu bằng SQL (ngày, trạng thái) để tránh tải cả bảng.
    public static List<T> LocDanhSach<T>(IEnumerable<T> danhSach, string? tuKhoa, params Func<T, string?>[] cacTruong)
    {
        if (string.IsNullOrWhiteSpace(tuKhoa)) return danhSach.ToList();
        return danhSach.Where(x => cacTruong.Any(truong => KhopTuKhoa(truong(x), tuKhoa))).ToList();
    }
}
