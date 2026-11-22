using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.BanAns (Bàn ăn).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class BanAnDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public int KhuVucId { get; set; }
    public string SoBan { get; set; } = "";
    public int SoGhe { get; set; }
    public string TrangThai { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static BanAnDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        KhuVucId = Convert.ToInt32(dong["KhuVucId"]),
        SoBan = Convert.ToString(dong["SoBan"]) ?? "",
        SoGhe = Convert.ToInt32(dong["SoGhe"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<BanAnDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, KhuVucId, SoBan, SoGhe, TrangThai FROM dbo.BanAns ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static BanAnDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, KhuVucId, SoBan, SoGhe, TrangThai FROM dbo.BanAns WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.BanAns (KhuVucId, SoBan, SoGhe, TrangThai) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { KhuVucId, SoBan, SoGhe, TrangThai });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.BanAns SET KhuVucId = @p1, SoBan = @p2, SoGhe = @p3, TrangThai = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { KhuVucId, SoBan, SoGhe, TrangThai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.BanAns WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
