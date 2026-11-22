using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.ChiTietDons (Dòng món trong đơn hàng).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class ChiTietDonDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public int DonHangId { get; set; }
    public int MonAnId { get; set; }
    public int? BienTheMonId { get; set; }
    public string TenMonLucBan { get; set; } = "";
    public decimal DonGia { get; set; }
    public int SoLuongDat { get; set; }
    public int SoLuongDaTra { get; set; }
    public int SoLuongDaHuy { get; set; }
    public string TrangThaiHienTai { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static ChiTietDonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        DonHangId = Convert.ToInt32(dong["DonHangId"]),
        MonAnId = Convert.ToInt32(dong["MonAnId"]),
        BienTheMonId = dong["BienTheMonId"] == DBNull.Value ? null : Convert.ToInt32(dong["BienTheMonId"]),
        TenMonLucBan = Convert.ToString(dong["TenMonLucBan"]) ?? "",
        DonGia = Convert.ToDecimal(dong["DonGia"]),
        SoLuongDat = Convert.ToInt32(dong["SoLuongDat"]),
        SoLuongDaTra = Convert.ToInt32(dong["SoLuongDaTra"]),
        SoLuongDaHuy = Convert.ToInt32(dong["SoLuongDaHuy"]),
        TrangThaiHienTai = Convert.ToString(dong["TrangThaiHienTai"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<ChiTietDonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, MonAnId, BienTheMonId, TenMonLucBan, DonGia, SoLuongDat, SoLuongDaTra, SoLuongDaHuy, TrangThaiHienTai FROM dbo.ChiTietDons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static ChiTietDonDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, MonAnId, BienTheMonId, TenMonLucBan, DonGia, SoLuongDat, SoLuongDaTra, SoLuongDaHuy, TrangThaiHienTai FROM dbo.ChiTietDons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.ChiTietDons (DonHangId, MonAnId, BienTheMonId, TenMonLucBan, DonGia, SoLuongDat, SoLuongDaTra, SoLuongDaHuy, TrangThaiHienTai) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { DonHangId, MonAnId, (object?)BienTheMonId ?? DBNull.Value, TenMonLucBan, DonGia, SoLuongDat, SoLuongDaTra, SoLuongDaHuy, TrangThaiHienTai });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.ChiTietDons SET DonHangId = @p1, MonAnId = @p2, BienTheMonId = @p3, TenMonLucBan = @p4, DonGia = @p5, SoLuongDat = @p6, SoLuongDaTra = @p7, SoLuongDaHuy = @p8, TrangThaiHienTai = @p9 WHERE Id = @p10; SELECT @@ROWCOUNT;",
            new List<object> { DonHangId, MonAnId, (object?)BienTheMonId ?? DBNull.Value, TenMonLucBan, DonGia, SoLuongDat, SoLuongDaTra, SoLuongDaHuy, TrangThaiHienTai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.ChiTietDons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
