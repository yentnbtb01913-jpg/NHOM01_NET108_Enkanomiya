using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.NhomMons (Nhóm món).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class NhomMonDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaNhom { get; set; } = "";
    public string TenNhom { get; set; } = "";
    public int KhuVucCheBienId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static NhomMonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaNhom = Convert.ToString(dong["MaNhom"]) ?? "",
        TenNhom = Convert.ToString(dong["TenNhom"]) ?? "",
        KhuVucCheBienId = Convert.ToInt32(dong["KhuVucCheBienId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<NhomMonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaNhom, TenNhom, KhuVucCheBienId FROM dbo.NhomMons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static NhomMonDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaNhom, TenNhom, KhuVucCheBienId FROM dbo.NhomMons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.NhomMons (MaNhom, TenNhom, KhuVucCheBienId) VALUES (@p1, @p2, @p3); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaNhom, TenNhom, KhuVucCheBienId });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.NhomMons SET MaNhom = @p1, TenNhom = @p2, KhuVucCheBienId = @p3 WHERE Id = @p4; SELECT @@ROWCOUNT;",
            new List<object> { MaNhom, TenNhom, KhuVucCheBienId, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.NhomMons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
