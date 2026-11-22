using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.KhuVucNhaHangs (Khu vực / tầng của nhà hàng).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class KhuVucNhaHangDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaKhuVuc { get; set; } = "";
    public string TenKhuVuc { get; set; } = "";
    public int Tang { get; set; }
    public string LoaiKhuVuc { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static KhuVucNhaHangDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaKhuVuc = Convert.ToString(dong["MaKhuVuc"]) ?? "",
        TenKhuVuc = Convert.ToString(dong["TenKhuVuc"]) ?? "",
        Tang = Convert.ToInt32(dong["Tang"]),
        LoaiKhuVuc = Convert.ToString(dong["LoaiKhuVuc"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<KhuVucNhaHangDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaKhuVuc, TenKhuVuc, Tang, LoaiKhuVuc FROM dbo.KhuVucNhaHangs ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static KhuVucNhaHangDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaKhuVuc, TenKhuVuc, Tang, LoaiKhuVuc FROM dbo.KhuVucNhaHangs WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.KhuVucNhaHangs (MaKhuVuc, TenKhuVuc, Tang, LoaiKhuVuc) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaKhuVuc, TenKhuVuc, Tang, LoaiKhuVuc });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.KhuVucNhaHangs SET MaKhuVuc = @p1, TenKhuVuc = @p2, Tang = @p3, LoaiKhuVuc = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { MaKhuVuc, TenKhuVuc, Tang, LoaiKhuVuc, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.KhuVucNhaHangs WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
