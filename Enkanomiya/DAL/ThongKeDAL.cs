using System.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.DAL;

// Lab 6 – Bài 2: lớp truy cập dữ liệu thống kê, gọi 2 stored procedure qua DbUtil (tham số @p1, @p2...).
// Stored procedure được tạo tự động khi chạy web (Data/NangCapCauTruc.cs → TaoThuTucThongKeAsync).
public static class ThongKeDAL
{
    // Top món bán chạy theo tổng số lượng trong khoảng ngày (soMon = null: lấy tất cả, dùng cho bảng báo cáo).
    // loaiMon = "Đồ uống": chỉ thức uống (báo cáo Thức uống bán chạy); null = mọi món.
    public static List<MonBanChay> LayMonBanChay(DateTime tuNgay, DateTime denNgay, int? soMon = 5, string? loaiMon = null)
    {
        var bang = DbUtil.QueryDataTable("EXEC dbo.sp_ThongKeMonBanChay @p1, @p2, @p3, @p4",
            new List<object> { tuNgay.Date, denNgay.Date, soMon is int n ? n : DBNull.Value, loaiMon is null ? DBNull.Value : loaiMon });
        return bang.Rows.Cast<DataRow>().Select(d => new MonBanChay
        {
            MonAnId = Convert.ToInt32(d["MonAnId"]),
            MaMon = Convert.ToString(d["MaMon"]) ?? "",
            Ten = Convert.ToString(d["Ten"]) ?? "",
            Nhom = d["Nhom"] == DBNull.Value ? "" : Convert.ToString(d["Nhom"]) ?? "",
            DonVi = d["DonVi"] == DBNull.Value ? "" : Convert.ToString(d["DonVi"]) ?? "",
            TongSoLuong = d["TongSoLuong"] == DBNull.Value ? 0 : Convert.ToInt32(d["TongSoLuong"]),
            DoanhThu = d["DoanhThu"] == DBNull.Value ? 0 : Convert.ToDecimal(d["DoanhThu"])
        }).ToList();
    }

    // Doanh thu từng ngày (số hóa đơn đã thanh toán + tổng phải thu), ngày tăng dần.
    public static List<DoanhThuNgay> LayDoanhThuTheoNgay(DateTime tuNgay, DateTime denNgay)
    {
        var bang = DbUtil.QueryDataTable("EXEC dbo.sp_ThongKeDoanhThuTheoNgay @p1, @p2", new List<object> { tuNgay.Date, denNgay.Date });
        return bang.Rows.Cast<DataRow>().Select(d => new DoanhThuNgay
        {
            Ngay = Convert.ToDateTime(d["Ngay"]),
            SoHoaDon = Convert.ToInt32(d["SoHoaDon"]),
            DoanhThu = d["DoanhThu"] == DBNull.Value ? 0 : Convert.ToDecimal(d["DoanhThu"])
        }).ToList();
    }
}
