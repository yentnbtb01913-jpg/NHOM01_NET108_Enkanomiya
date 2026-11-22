using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.QuyenTruyCaps (Quyền truy cập chức năng).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class QuyenTruyCapDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaQuyen { get; set; } = "";
    public string NhomChucNang { get; set; } = "";
    public string TenQuyen { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static QuyenTruyCapDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaQuyen = Convert.ToString(dong["MaQuyen"]) ?? "",
        NhomChucNang = Convert.ToString(dong["NhomChucNang"]) ?? "",
        TenQuyen = Convert.ToString(dong["TenQuyen"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<QuyenTruyCapDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaQuyen, NhomChucNang, TenQuyen FROM dbo.QuyenTruyCaps ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static QuyenTruyCapDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaQuyen, NhomChucNang, TenQuyen FROM dbo.QuyenTruyCaps WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.QuyenTruyCaps (MaQuyen, NhomChucNang, TenQuyen) VALUES (@p1, @p2, @p3); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaQuyen, NhomChucNang, TenQuyen });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.QuyenTruyCaps SET MaQuyen = @p1, NhomChucNang = @p2, TenQuyen = @p3 WHERE Id = @p4; SELECT @@ROWCOUNT;",
            new List<object> { MaQuyen, NhomChucNang, TenQuyen, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.QuyenTruyCaps WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
