using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.KhachHangs (Khách hàng).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class KhachHangDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string HoTen { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public string? Email { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static KhachHangDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        HoTen = Convert.ToString(dong["HoTen"]) ?? "",
        SoDienThoai = Convert.ToString(dong["SoDienThoai"]) ?? "",
        Email = dong["Email"] == DBNull.Value ? null : Convert.ToString(dong["Email"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<KhachHangDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, HoTen, SoDienThoai, Email FROM dbo.KhachHangs ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static KhachHangDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, HoTen, SoDienThoai, Email FROM dbo.KhachHangs WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.KhachHangs (HoTen, SoDienThoai, Email) VALUES (@p1, @p2, @p3); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { HoTen, SoDienThoai, (object?)Email ?? DBNull.Value });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.KhachHangs SET HoTen = @p1, SoDienThoai = @p2, Email = @p3 WHERE Id = @p4; SELECT @@ROWCOUNT;",
            new List<object> { HoTen, SoDienThoai, (object?)Email ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.KhachHangs WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
