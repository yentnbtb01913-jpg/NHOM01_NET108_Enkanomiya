namespace QuanLyNhaHangMVC.Models;

// Lab 6 – Thực thể nhận kết quả 2 stored procedure thống kê (không phải bảng trong CSDL).

// Một món trong danh sách bán chạy: kết quả dbo.sp_ThongKeMonBanChay.
public class MonBanChay
{
    public int MonAnId { get; set; }
    public string MaMon { get; set; } = "";
    public string Ten { get; set; } = "";
    public string Nhom { get; set; } = "";
    public string DonVi { get; set; } = "";
    public int TongSoLuong { get; set; }
    public decimal DoanhThu { get; set; }
}

// Doanh thu một ngày: kết quả dbo.sp_ThongKeDoanhThuTheoNgay.
public class DoanhThuNgay
{
    public DateTime Ngay { get; set; }
    public int SoHoaDon { get; set; }
    public decimal DoanhThu { get; set; }
}
