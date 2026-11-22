using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.NhanViens (Nhân viên).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class NhanVienDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaNhanVien { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public int? KhuVucCheBienId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static NhanVienDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaNhanVien = Convert.ToString(dong["MaNhanVien"]) ?? "",
        TenDangNhap = Convert.ToString(dong["TenDangNhap"]) ?? "",
        HoTen = Convert.ToString(dong["HoTen"]) ?? "",
        SoDienThoai = Convert.ToString(dong["SoDienThoai"]) ?? "",
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
        KhuVucCheBienId = dong["KhuVucCheBienId"] == DBNull.Value ? null : Convert.ToInt32(dong["KhuVucCheBienId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<NhanVienDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaNhanVien, TenDangNhap, HoTen, SoDienThoai, TrangThai, KhuVucCheBienId FROM dbo.NhanViens ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static NhanVienDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaNhanVien, TenDangNhap, HoTen, SoDienThoai, TrangThai, KhuVucCheBienId FROM dbo.NhanViens WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.NhanViens (MaNhanVien, TenDangNhap, HoTen, SoDienThoai, TrangThai, KhuVucCheBienId) VALUES (@p1, @p2, @p3, @p4, @p5, @p6); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaNhanVien, TenDangNhap, HoTen, SoDienThoai, TrangThai, (object?)KhuVucCheBienId ?? DBNull.Value });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.NhanViens SET MaNhanVien = @p1, TenDangNhap = @p2, HoTen = @p3, SoDienThoai = @p4, TrangThai = @p5, KhuVucCheBienId = @p6 WHERE Id = @p7; SELECT @@ROWCOUNT;",
            new List<object> { MaNhanVien, TenDangNhap, HoTen, SoDienThoai, TrangThai, (object?)KhuVucCheBienId ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.NhanViens WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
