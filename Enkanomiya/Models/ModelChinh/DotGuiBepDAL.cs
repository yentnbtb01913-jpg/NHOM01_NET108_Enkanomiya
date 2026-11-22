using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.DotGuiBeps (Đợt gửi món xuống bếp/bar).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class DotGuiBepDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public int DonHangId { get; set; }
    public int LanGui { get; set; }
    public DateTime ThoiDiemGui { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static DotGuiBepDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        DonHangId = Convert.ToInt32(dong["DonHangId"]),
        LanGui = Convert.ToInt32(dong["LanGui"]),
        ThoiDiemGui = Convert.ToDateTime(dong["ThoiDiemGui"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<DotGuiBepDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, LanGui, ThoiDiemGui FROM dbo.DotGuiBeps ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static DotGuiBepDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, LanGui, ThoiDiemGui FROM dbo.DotGuiBeps WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.DotGuiBeps (DonHangId, LanGui, ThoiDiemGui) VALUES (@p1, @p2, @p3); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { DonHangId, LanGui, ThoiDiemGui });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.DotGuiBeps SET DonHangId = @p1, LanGui = @p2, ThoiDiemGui = @p3 WHERE Id = @p4; SELECT @@ROWCOUNT;",
            new List<object> { DonHangId, LanGui, ThoiDiemGui, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.DotGuiBeps WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
