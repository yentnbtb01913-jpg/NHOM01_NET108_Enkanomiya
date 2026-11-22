using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.DatChoBans (Bàn được giữ cho phiếu đặt chỗ).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class DatChoBanDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public int DatChoId { get; set; }
    public int BanAnId { get; set; }
    public DateTime ThoiDiemXep { get; set; }
    public DateTime? ThoiDiemBoGiu { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static DatChoBanDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        DatChoId = Convert.ToInt32(dong["DatChoId"]),
        BanAnId = Convert.ToInt32(dong["BanAnId"]),
        ThoiDiemXep = Convert.ToDateTime(dong["ThoiDiemXep"]),
        ThoiDiemBoGiu = dong["ThoiDiemBoGiu"] == DBNull.Value ? null : Convert.ToDateTime(dong["ThoiDiemBoGiu"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<DatChoBanDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DatChoId, BanAnId, ThoiDiemXep, ThoiDiemBoGiu FROM dbo.DatChoBans ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static DatChoBanDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DatChoId, BanAnId, ThoiDiemXep, ThoiDiemBoGiu FROM dbo.DatChoBans WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.DatChoBans (DatChoId, BanAnId, ThoiDiemXep, ThoiDiemBoGiu) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { DatChoId, BanAnId, ThoiDiemXep, (object?)ThoiDiemBoGiu ?? DBNull.Value });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.DatChoBans SET DatChoId = @p1, BanAnId = @p2, ThoiDiemXep = @p3, ThoiDiemBoGiu = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { DatChoId, BanAnId, ThoiDiemXep, (object?)ThoiDiemBoGiu ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.DatChoBans WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
