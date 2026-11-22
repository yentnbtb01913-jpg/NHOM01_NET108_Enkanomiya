using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.ChiTietHoaDons (Dòng phân bổ món vào hóa đơn).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class ChiTietHoaDonDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public int HoaDonId { get; set; }
    public int ChiTietDonId { get; set; }
    public int SoLuongPhanBo { get; set; }
    public decimal DonGiaLucBan { get; set; }
    public decimal ThanhTien { get; set; }  // Cột tính toán: chỉ đọc, SQL tự tính

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static ChiTietHoaDonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        HoaDonId = Convert.ToInt32(dong["HoaDonId"]),
        ChiTietDonId = Convert.ToInt32(dong["ChiTietDonId"]),
        SoLuongPhanBo = Convert.ToInt32(dong["SoLuongPhanBo"]),
        DonGiaLucBan = Convert.ToDecimal(dong["DonGiaLucBan"]),
        ThanhTien = Convert.ToDecimal(dong["ThanhTien"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<ChiTietHoaDonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, HoaDonId, ChiTietDonId, SoLuongPhanBo, DonGiaLucBan, ThanhTien FROM dbo.ChiTietHoaDons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static ChiTietHoaDonDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, HoaDonId, ChiTietDonId, SoLuongPhanBo, DonGiaLucBan, ThanhTien FROM dbo.ChiTietHoaDons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.ChiTietHoaDons (HoaDonId, ChiTietDonId, SoLuongPhanBo, DonGiaLucBan) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { HoaDonId, ChiTietDonId, SoLuongPhanBo, DonGiaLucBan });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.ChiTietHoaDons SET HoaDonId = @p1, ChiTietDonId = @p2, SoLuongPhanBo = @p3, DonGiaLucBan = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { HoaDonId, ChiTietDonId, SoLuongPhanBo, DonGiaLucBan, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.ChiTietHoaDons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
