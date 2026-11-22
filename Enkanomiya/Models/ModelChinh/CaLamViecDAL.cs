using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.CaLamViecs (Ca làm việc của thu ngân).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class CaLamViecDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaCa { get; set; } = "";
    public int NhanVienId { get; set; }
    public int QuyId { get; set; }
    public DateOnly NgayKinhDoanh { get; set; }
    public DateTime ThoiDiemMo { get; set; }
    public DateTime? ThoiDiemDong { get; set; }
    public decimal TienDauCa { get; set; }
    public decimal? TienMatThucDem { get; set; }
    public string TrangThai { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static CaLamViecDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaCa = Convert.ToString(dong["MaCa"]) ?? "",
        NhanVienId = Convert.ToInt32(dong["NhanVienId"]),
        QuyId = Convert.ToInt32(dong["QuyId"]),
        NgayKinhDoanh = DateOnly.FromDateTime(Convert.ToDateTime(dong["NgayKinhDoanh"])),
        ThoiDiemMo = Convert.ToDateTime(dong["ThoiDiemMo"]),
        ThoiDiemDong = dong["ThoiDiemDong"] == DBNull.Value ? null : Convert.ToDateTime(dong["ThoiDiemDong"]),
        TienDauCa = Convert.ToDecimal(dong["TienDauCa"]),
        TienMatThucDem = dong["TienMatThucDem"] == DBNull.Value ? null : Convert.ToDecimal(dong["TienMatThucDem"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<CaLamViecDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaCa, NhanVienId, QuyId, NgayKinhDoanh, ThoiDiemMo, ThoiDiemDong, TienDauCa, TienMatThucDem, TrangThai FROM dbo.CaLamViecs ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static CaLamViecDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaCa, NhanVienId, QuyId, NgayKinhDoanh, ThoiDiemMo, ThoiDiemDong, TienDauCa, TienMatThucDem, TrangThai FROM dbo.CaLamViecs WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.CaLamViecs (MaCa, NhanVienId, QuyId, NgayKinhDoanh, ThoiDiemMo, ThoiDiemDong, TienDauCa, TienMatThucDem, TrangThai) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaCa, NhanVienId, QuyId, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, TienDauCa, (object?)TienMatThucDem ?? DBNull.Value, TrangThai });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.CaLamViecs SET MaCa = @p1, NhanVienId = @p2, QuyId = @p3, NgayKinhDoanh = @p4, ThoiDiemMo = @p5, ThoiDiemDong = @p6, TienDauCa = @p7, TienMatThucDem = @p8, TrangThai = @p9 WHERE Id = @p10; SELECT @@ROWCOUNT;",
            new List<object> { MaCa, NhanVienId, QuyId, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, TienDauCa, (object?)TienMatThucDem ?? DBNull.Value, TrangThai, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.CaLamViecs WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
