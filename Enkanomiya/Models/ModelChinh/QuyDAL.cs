using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.Quys (Quỹ tiền).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class QuyDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaQuy { get; set; } = "";
    public string TenQuy { get; set; } = "";
    public string LoaiQuy { get; set; } = "";
    public decimal SoDuDauKy { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static QuyDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaQuy = Convert.ToString(dong["MaQuy"]) ?? "",
        TenQuy = Convert.ToString(dong["TenQuy"]) ?? "",
        LoaiQuy = Convert.ToString(dong["LoaiQuy"]) ?? "",
        SoDuDauKy = Convert.ToDecimal(dong["SoDuDauKy"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<QuyDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaQuy, TenQuy, LoaiQuy, SoDuDauKy FROM dbo.Quys ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static QuyDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaQuy, TenQuy, LoaiQuy, SoDuDauKy FROM dbo.Quys WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.Quys (MaQuy, TenQuy, LoaiQuy, SoDuDauKy) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaQuy, TenQuy, LoaiQuy, SoDuDauKy });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.Quys SET MaQuy = @p1, TenQuy = @p2, LoaiQuy = @p3, SoDuDauKy = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { MaQuy, TenQuy, LoaiQuy, SoDuDauKy, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.Quys WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
