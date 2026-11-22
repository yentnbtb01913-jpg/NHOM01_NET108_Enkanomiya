using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.PhienSuDungBans (Phiên khách ngồi tại bàn).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class PhienSuDungBanDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public int BanAnId { get; set; }
    public int? DatChoId { get; set; }
    public int SoKhach { get; set; }
    public DateTime ThoiDiemMo { get; set; }
    public DateTime? ThoiDiemDong { get; set; }
    public string TrangThai { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static PhienSuDungBanDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        BanAnId = Convert.ToInt32(dong["BanAnId"]),
        DatChoId = dong["DatChoId"] == DBNull.Value ? null : Convert.ToInt32(dong["DatChoId"]),
        SoKhach = Convert.ToInt32(dong["SoKhach"]),
        ThoiDiemMo = Convert.ToDateTime(dong["ThoiDiemMo"]),
        ThoiDiemDong = dong["ThoiDiemDong"] == DBNull.Value ? null : Convert.ToDateTime(dong["ThoiDiemDong"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<PhienSuDungBanDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, BanAnId, DatChoId, SoKhach, ThoiDiemMo, ThoiDiemDong, TrangThai FROM dbo.PhienSuDungBans ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static PhienSuDungBanDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, BanAnId, DatChoId, SoKhach, ThoiDiemMo, ThoiDiemDong, TrangThai FROM dbo.PhienSuDungBans WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.PhienSuDungBans (BanAnId, DatChoId, SoKhach, ThoiDiemMo, ThoiDiemDong, TrangThai) VALUES (@p1, @p2, @p3, @p4, @p5, @p6); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { BanAnId, (object?)DatChoId ?? DBNull.Value, SoKhach, ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, TrangThai });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.PhienSuDungBans SET BanAnId = @p1, DatChoId = @p2, SoKhach = @p3, ThoiDiemMo = @p4, ThoiDiemDong = @p5, TrangThai = @p6 WHERE Id = @p7; SELECT @@ROWCOUNT;",
            new List<object> { BanAnId, (object?)DatChoId ?? DBNull.Value, SoKhach, ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, TrangThai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.PhienSuDungBans WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
