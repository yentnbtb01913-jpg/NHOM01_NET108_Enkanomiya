using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.GiaoMons (Lần chạy bàn giao món).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class GiaoMonDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public long ChiTietGuiBepId { get; set; }
    public int ChiTietDonId { get; set; }
    public int SoLuongGiao { get; set; }
    public int NhanVienGiaoId { get; set; }
    public DateTime ThoiDiemGiao { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static GiaoMonDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        ChiTietGuiBepId = Convert.ToInt64(dong["ChiTietGuiBepId"]),
        ChiTietDonId = Convert.ToInt32(dong["ChiTietDonId"]),
        SoLuongGiao = Convert.ToInt32(dong["SoLuongGiao"]),
        NhanVienGiaoId = Convert.ToInt32(dong["NhanVienGiaoId"]),
        ThoiDiemGiao = Convert.ToDateTime(dong["ThoiDiemGiao"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<GiaoMonDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, ChiTietGuiBepId, ChiTietDonId, SoLuongGiao, NhanVienGiaoId, ThoiDiemGiao FROM dbo.GiaoMons ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static GiaoMonDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, ChiTietGuiBepId, ChiTietDonId, SoLuongGiao, NhanVienGiaoId, ThoiDiemGiao FROM dbo.GiaoMons WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.GiaoMons (ChiTietGuiBepId, ChiTietDonId, SoLuongGiao, NhanVienGiaoId, ThoiDiemGiao) VALUES (@p1, @p2, @p3, @p4, @p5); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { ChiTietGuiBepId, ChiTietDonId, SoLuongGiao, NhanVienGiaoId, ThoiDiemGiao });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.GiaoMons SET ChiTietGuiBepId = @p1, ChiTietDonId = @p2, SoLuongGiao = @p3, NhanVienGiaoId = @p4, ThoiDiemGiao = @p5 WHERE Id = @p6; SELECT @@ROWCOUNT;",
            new List<object> { ChiTietGuiBepId, ChiTietDonId, SoLuongGiao, NhanVienGiaoId, ThoiDiemGiao, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.GiaoMons WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
