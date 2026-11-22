using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.BienTheMons (Biến thể món (size, ly lớn...)).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class BienTheMonDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public int MonAnId { get; set; }
    public string MaBienThe { get; set; } = "";
    public string TenBienThe { get; set; } = "";
    public decimal GiaBan { get; set; }
    public bool LaMacDinh { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static BienTheMonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MonAnId = Convert.ToInt32(dong["MonAnId"]),
        MaBienThe = Convert.ToString(dong["MaBienThe"]) ?? "",
        TenBienThe = Convert.ToString(dong["TenBienThe"]) ?? "",
        GiaBan = Convert.ToDecimal(dong["GiaBan"]),
        LaMacDinh = Convert.ToBoolean(dong["LaMacDinh"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<BienTheMonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MonAnId, MaBienThe, TenBienThe, GiaBan, LaMacDinh FROM dbo.BienTheMons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static BienTheMonDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MonAnId, MaBienThe, TenBienThe, GiaBan, LaMacDinh FROM dbo.BienTheMons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.BienTheMons (MonAnId, MaBienThe, TenBienThe, GiaBan, LaMacDinh) VALUES (@p1, @p2, @p3, @p4, @p5); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MonAnId, MaBienThe, TenBienThe, GiaBan, LaMacDinh });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.BienTheMons SET MonAnId = @p1, MaBienThe = @p2, TenBienThe = @p3, GiaBan = @p4, LaMacDinh = @p5 WHERE Id = @p6; SELECT @@ROWCOUNT;",
            new List<object> { MonAnId, MaBienThe, TenBienThe, GiaBan, LaMacDinh, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.BienTheMons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
