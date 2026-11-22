using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.HoaDons (Hóa đơn).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class HoaDonDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string SoHoaDon { get; set; } = "";
    public int DonHangId { get; set; }
    public int CaLamViecId { get; set; }
    public int NhanVienLapId { get; set; }
    public DateOnly NgayKinhDoanh { get; set; }
    public decimal TongTienHang { get; set; }
    public decimal GiamGiaMon { get; set; }
    public decimal GiamGiaHoaDon { get; set; }
    public decimal TongPhaiThu { get; set; }  // Cột tính toán: chỉ đọc, SQL tự tính
    public string TrangThai { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static HoaDonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        SoHoaDon = Convert.ToString(dong["SoHoaDon"]) ?? "",
        DonHangId = Convert.ToInt32(dong["DonHangId"]),
        CaLamViecId = Convert.ToInt32(dong["CaLamViecId"]),
        NhanVienLapId = Convert.ToInt32(dong["NhanVienLapId"]),
        NgayKinhDoanh = DateOnly.FromDateTime(Convert.ToDateTime(dong["NgayKinhDoanh"])),
        TongTienHang = Convert.ToDecimal(dong["TongTienHang"]),
        GiamGiaMon = Convert.ToDecimal(dong["GiamGiaMon"]),
        GiamGiaHoaDon = Convert.ToDecimal(dong["GiamGiaHoaDon"]),
        TongPhaiThu = Convert.ToDecimal(dong["TongPhaiThu"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<HoaDonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, SoHoaDon, DonHangId, CaLamViecId, NhanVienLapId, NgayKinhDoanh, TongTienHang, GiamGiaMon, GiamGiaHoaDon, TongPhaiThu, TrangThai FROM dbo.HoaDons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static HoaDonDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, SoHoaDon, DonHangId, CaLamViecId, NhanVienLapId, NgayKinhDoanh, TongTienHang, GiamGiaMon, GiamGiaHoaDon, TongPhaiThu, TrangThai FROM dbo.HoaDons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.HoaDons (SoHoaDon, DonHangId, CaLamViecId, NhanVienLapId, NgayKinhDoanh, TongTienHang, GiamGiaMon, GiamGiaHoaDon, TrangThai) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { SoHoaDon, DonHangId, CaLamViecId, NhanVienLapId, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), TongTienHang, GiamGiaMon, GiamGiaHoaDon, TrangThai });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.HoaDons SET SoHoaDon = @p1, DonHangId = @p2, CaLamViecId = @p3, NhanVienLapId = @p4, NgayKinhDoanh = @p5, TongTienHang = @p6, GiamGiaMon = @p7, GiamGiaHoaDon = @p8, TrangThai = @p9 WHERE Id = @p10; SELECT @@ROWCOUNT;",
            new List<object> { SoHoaDon, DonHangId, CaLamViecId, NhanVienLapId, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), TongTienHang, GiamGiaMon, GiamGiaHoaDon, TrangThai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.HoaDons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
