using System.Text.RegularExpressions;

namespace QuanLyNhaHangMVC.Util;

// Các kiểm tra dữ liệu dùng lại ở thực đơn, kho, khách hàng và nhân viên.
public static class KiemTraUtil
{
    // Chuẩn hóa khoảng trắng và chống dữ liệu đầu vào quá dài.
    public static string ChuanHoa(string? giaTri, int doDaiToiDa = 150)
    {
        var daChuanHoa = Regex.Replace(giaTri?.Trim() ?? "", @"\s+", " ");
        return daChuanHoa.Length <= doDaiToiDa ? daChuanHoa : daChuanHoa[..doDaiToiDa];
    }

    // Giá và số lượng phải dương; dùng decimal để không lỗi số thực tiền tệ.
    public static bool SoDuong(decimal giaTri) => giaTri > 0m;

    // Giá tiền được phép bằng không đối với những mục miễn phí.
    public static bool SoKhongAm(decimal giaTri) => giaTri >= 0m;

    // Kiểm tra email cơ bản; chỉ sử dụng khi khách có nhập email liên hệ.
    public static bool EmailHopLe(string? giaTri)
    {
        var s = ChuanHoa(giaTri, 100);
        if (s.Length == 0) return true;
        return s.Length <= 100 && Regex.IsMatch(s, @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
    }

    // Số điện thoại Việt Nam dạng đơn giản; bỏ trống khi không bắt buộc.
    public static bool DienThoaiHopLe(string? giaTri, bool batBuoc = false)
    {
        var s = ChuanHoa(giaTri, 30);
        if (s.Length == 0) return !batBuoc;
        return Regex.IsMatch(s, @"^\+?[0-9 .-]{9,20}$");
    }
}
