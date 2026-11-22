using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.ChiTietGuiBeps (Dòng món trong một đợt gửi bếp).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class ChiTietGuiBepDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public long DotGuiBepId { get; set; }
    public int ChiTietDonId { get; set; }
    public int KhuVucCheBienId { get; set; }
    public int SoLuongGui { get; set; }
    public int SoLuongDaXong { get; set; }
    public string TrangThai { get; set; } = "";
    public int? NhanVienCheBienId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static ChiTietGuiBepDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        DotGuiBepId = Convert.ToInt64(dong["DotGuiBepId"]),
        ChiTietDonId = Convert.ToInt32(dong["ChiTietDonId"]),
        KhuVucCheBienId = Convert.ToInt32(dong["KhuVucCheBienId"]),
        SoLuongGui = Convert.ToInt32(dong["SoLuongGui"]),
        SoLuongDaXong = Convert.ToInt32(dong["SoLuongDaXong"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
        NhanVienCheBienId = dong["NhanVienCheBienId"] == DBNull.Value ? null : Convert.ToInt32(dong["NhanVienCheBienId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<ChiTietGuiBepDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DotGuiBepId, ChiTietDonId, KhuVucCheBienId, SoLuongGui, SoLuongDaXong, TrangThai, NhanVienCheBienId FROM dbo.ChiTietGuiBeps ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static ChiTietGuiBepDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DotGuiBepId, ChiTietDonId, KhuVucCheBienId, SoLuongGui, SoLuongDaXong, TrangThai, NhanVienCheBienId FROM dbo.ChiTietGuiBeps WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.ChiTietGuiBeps (DotGuiBepId, ChiTietDonId, KhuVucCheBienId, SoLuongGui, SoLuongDaXong, TrangThai, NhanVienCheBienId) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { DotGuiBepId, ChiTietDonId, KhuVucCheBienId, SoLuongGui, SoLuongDaXong, TrangThai, (object?)NhanVienCheBienId ?? DBNull.Value });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.ChiTietGuiBeps SET DotGuiBepId = @p1, ChiTietDonId = @p2, KhuVucCheBienId = @p3, SoLuongGui = @p4, SoLuongDaXong = @p5, TrangThai = @p6, NhanVienCheBienId = @p7 WHERE Id = @p8; SELECT @@ROWCOUNT;",
            new List<object> { DotGuiBepId, ChiTietDonId, KhuVucCheBienId, SoLuongGui, SoLuongDaXong, TrangThai, (object?)NhanVienCheBienId ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.ChiTietGuiBeps WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
