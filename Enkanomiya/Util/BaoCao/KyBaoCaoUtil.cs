namespace QuanLyNhaHangMVC.Util.BaoCao;

// Kỳ báo cáo giống CUKCUK (Chọn báo cáo › Kỳ báo cáo): Hôm nay … Năm trước, Tháng 1 → Tháng 12 (của năm nay), Tùy chọn.
// Cùng mã với wwwroot/util/ky/ky.js để máy chủ và trình duyệt tính ra cùng khoảng ngày. Tuần bắt đầu từ thứ hai.
// "TuChon" (Tùy chọn) = lấy đúng Từ ngày – Đến ngày người dùng nhập (Lab 6 ghi kỳ "Tháng này" hoặc "Tùy chọn").
public static class KyBaoCaoUtil
{
    public const string TuChon = "TuChon";

    public static readonly (string Ma, string Ten)[] CacKy =
    [
        ("HomNay", "Hôm nay"), ("HomQua", "Hôm qua"), ("TuanNay", "Tuần này"), ("TuanTruoc", "Tuần trước"),
        ("ThangNay", "Tháng này"), ("ThangTruoc", "Tháng trước"), ("QuyNay", "Quý này"), ("QuyTruoc", "Quý trước"),
        ("NamNay", "Năm nay"), ("NamTruoc", "Năm trước"),
        ("Thang1", "Tháng 1"), ("Thang2", "Tháng 2"), ("Thang3", "Tháng 3"), ("Thang4", "Tháng 4"), ("Thang5", "Tháng 5"), ("Thang6", "Tháng 6"),
        ("Thang7", "Tháng 7"), ("Thang8", "Tháng 8"), ("Thang9", "Tháng 9"), ("Thang10", "Tháng 10"), ("Thang11", "Tháng 11"), ("Thang12", "Tháng 12"),
        (TuChon, "Tùy chọn")
    ];

    // Khoảng ngày của một kỳ (đã chuẩn hóa về ngày); null nếu là Tùy chọn hoặc mã không hợp lệ.
    public static (DateTime Tu, DateTime Den)? Tinh(string? ky, DateTime? homNay = null)
    {
        var nay = (homNay ?? DateTime.Today).Date;
        int y = nay.Year, m = nay.Month, quy = (m - 1) / 3;
        var dauTuan = nay.AddDays(-(((int)nay.DayOfWeek + 6) % 7));
        DateTime Thang(int nam, int thang) => new DateTime(nam, 1, 1).AddMonths(thang - 1);
        (DateTime, DateTime) CaThang(DateTime dau) => (dau, dau.AddMonths(1).AddDays(-1));
        switch (ky)
        {
            case "HomNay": return (nay, nay);
            case "HomQua": return (nay.AddDays(-1), nay.AddDays(-1));
            case "TuanNay": return (dauTuan, dauTuan.AddDays(6));
            case "TuanTruoc": return (dauTuan.AddDays(-7), dauTuan.AddDays(-1));
            case "ThangNay": return CaThang(Thang(y, m));
            case "ThangTruoc": return CaThang(Thang(y, m).AddMonths(-1));
            case "QuyNay": return (Thang(y, quy * 3 + 1), Thang(y, quy * 3 + 1).AddMonths(3).AddDays(-1));
            case "QuyTruoc": return (Thang(y, quy * 3 + 1).AddMonths(-3), Thang(y, quy * 3 + 1).AddDays(-1));
            case "NamNay": return (new DateTime(y, 1, 1), new DateTime(y, 12, 31));
            case "NamTruoc": return (new DateTime(y - 1, 1, 1), new DateTime(y - 1, 12, 31));
        }
        if (ky != null && ky.StartsWith("Thang") && int.TryParse(ky[5..], out var so) && so is >= 1 and <= 12) return CaThang(Thang(y, so));
        return null;
    }

    // Kỳ + Từ/Đến từ địa chỉ trang: kỳ hợp lệ thì tính theo kỳ, Tùy chọn thì dùng ngày nhập (thiếu thì 30 ngày gần nhất).
    // Không truyền kỳ (mở báo cáo lần đầu) thì mặc định Tháng này.
    public static (DateTime Tu, DateTime Den, string Ky) ChuanHoa(string? ky, DateTime? tuNgay, DateTime? denNgay)
    {
        ky ??= "ThangNay";
        if (Tinh(ky) is var (tu, den)) return (tu, den, ky);
        return (tuNgay?.Date ?? DateTime.Today.AddDays(-30), denNgay?.Date ?? DateTime.Today, TuChon);
    }
}
