using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.VaiTros (Vai trò nội bộ).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class VaiTroDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaVaiTro { get; set; } = "";
    public string TenVaiTro { get; set; } = "";
    public bool TrangThai { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static VaiTroDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaVaiTro = Convert.ToString(dong["MaVaiTro"]) ?? "",
        TenVaiTro = Convert.ToString(dong["TenVaiTro"]) ?? "",
        TrangThai = Convert.ToBoolean(dong["TrangThai"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<VaiTroDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaVaiTro, TenVaiTro, TrangThai FROM dbo.VaiTros ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static VaiTroDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaVaiTro, TenVaiTro, TrangThai FROM dbo.VaiTros WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.VaiTros (MaVaiTro, TenVaiTro, TrangThai) VALUES (@p1, @p2, @p3); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaVaiTro, TenVaiTro, TrangThai });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.VaiTros SET MaVaiTro = @p1, TenVaiTro = @p2, TrangThai = @p3 WHERE Id = @p4; SELECT @@ROWCOUNT;",
            new List<object> { MaVaiTro, TenVaiTro, TrangThai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.VaiTros WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
