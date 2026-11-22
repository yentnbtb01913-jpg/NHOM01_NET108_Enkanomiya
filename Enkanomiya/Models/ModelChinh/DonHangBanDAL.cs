using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.DonHangBans (Bàn gắn với đơn hàng).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class DonHangBanDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public int DonHangId { get; set; }
    public int BanAnId { get; set; }
    public long PhienSuDungBanId { get; set; }
    public DateTime ThoiDiemVao { get; set; }
    public DateTime? ThoiDiemRa { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static DonHangBanDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        DonHangId = Convert.ToInt32(dong["DonHangId"]),
        BanAnId = Convert.ToInt32(dong["BanAnId"]),
        PhienSuDungBanId = Convert.ToInt64(dong["PhienSuDungBanId"]),
        ThoiDiemVao = Convert.ToDateTime(dong["ThoiDiemVao"]),
        ThoiDiemRa = dong["ThoiDiemRa"] == DBNull.Value ? null : Convert.ToDateTime(dong["ThoiDiemRa"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<DonHangBanDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, BanAnId, PhienSuDungBanId, ThoiDiemVao, ThoiDiemRa FROM dbo.DonHangBans ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static DonHangBanDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, DonHangId, BanAnId, PhienSuDungBanId, ThoiDiemVao, ThoiDiemRa FROM dbo.DonHangBans WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.DonHangBans (DonHangId, BanAnId, PhienSuDungBanId, ThoiDiemVao, ThoiDiemRa) VALUES (@p1, @p2, @p3, @p4, @p5); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { DonHangId, BanAnId, PhienSuDungBanId, ThoiDiemVao, (object?)ThoiDiemRa ?? DBNull.Value });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.DonHangBans SET DonHangId = @p1, BanAnId = @p2, PhienSuDungBanId = @p3, ThoiDiemVao = @p4, ThoiDiemRa = @p5 WHERE Id = @p6; SELECT @@ROWCOUNT;",
            new List<object> { DonHangId, BanAnId, PhienSuDungBanId, ThoiDiemVao, (object?)ThoiDiemRa ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.DonHangBans WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
