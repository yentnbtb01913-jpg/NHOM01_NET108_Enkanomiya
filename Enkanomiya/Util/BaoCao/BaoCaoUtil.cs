namespace QuanLyNhaHangMVC.Util.BaoCao;

// Danh sách báo cáo của Quản lý (menu Báo cáo dạng bảng lớn, tiêu đề trang, Tổng hợp báo cáo).
public static class BaoCaoUtil
{
    public sealed record MucBaoCao(string Ma, string Ten, string Nhom);

    public const string NhomBanHang = "Bán hàng";
    public const string NhomTaiChinh = "Tài chính";

    public static readonly MucBaoCao[] CacBaoCao =
    [
        new("DoanhThuThoiGian", "Doanh thu theo thời gian", NhomBanHang),
        new("DoanhThuMatHang", "Doanh thu theo món ăn", NhomBanHang),
        new("ThucUongBanChay", "Thức uống bán chạy", NhomBanHang),
        new("DoanhThuKhuVuc", "Doanh thu theo khu vực / bàn", NhomBanHang),
        new("SoLuongKhach", "Lượt khách theo thời gian", NhomBanHang),
        new("ThuTheoPhuongThuc", "Thu tiền theo phương thức thanh toán", NhomBanHang),
        new("ThuChiThoiGian", "Tổng hợp thu - chi theo thời gian", NhomTaiChinh),
        new("ChiPhiTheoMuc", "Chi phí theo mục", NhomTaiChinh),
        new("CaThuNgan", "Ca làm việc thu ngân", NhomTaiChinh),
    ];

    public static bool HopLe(string? ma) => CacBaoCao.Any(x => x.Ma == ma);
    public static string Ten(string? ma) => CacBaoCao.FirstOrDefault(x => x.Ma == ma)?.Ten ?? "Báo cáo";
}
