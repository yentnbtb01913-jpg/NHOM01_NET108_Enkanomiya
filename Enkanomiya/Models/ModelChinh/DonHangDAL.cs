using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.DonHangs (Đơn hàng (order)).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class DonHangDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaDon { get; set; } = "";
    public int? DatChoId { get; set; }
    public int? KhachHangId { get; set; }
    public int SoKhach { get; set; }
    public int? NhanVienPhuTrachId { get; set; }
    public int? NhanVienThuNganId { get; set; }
    public string TrangThai { get; set; } = "";
    public DateTime ThoiDiemMo { get; set; }
    public DateTime? ThoiDiemDong { get; set; }
    public DateOnly NgayKinhDoanh { get; set; }
    public int? GopVaoDonHangId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static DonHangDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaDon = Convert.ToString(dong["MaDon"]) ?? "",
        DatChoId = dong["DatChoId"] == DBNull.Value ? null : Convert.ToInt32(dong["DatChoId"]),
        KhachHangId = dong["KhachHangId"] == DBNull.Value ? null : Convert.ToInt32(dong["KhachHangId"]),
        SoKhach = Convert.ToInt32(dong["SoKhach"]),
        NhanVienPhuTrachId = dong["NhanVienPhuTrachId"] == DBNull.Value ? null : Convert.ToInt32(dong["NhanVienPhuTrachId"]),
        NhanVienThuNganId = dong["NhanVienThuNganId"] == DBNull.Value ? null : Convert.ToInt32(dong["NhanVienThuNganId"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
        ThoiDiemMo = Convert.ToDateTime(dong["ThoiDiemMo"]),
        ThoiDiemDong = dong["ThoiDiemDong"] == DBNull.Value ? null : Convert.ToDateTime(dong["ThoiDiemDong"]),
        NgayKinhDoanh = DateOnly.FromDateTime(Convert.ToDateTime(dong["NgayKinhDoanh"])),
        GopVaoDonHangId = dong["GopVaoDonHangId"] == DBNull.Value ? null : Convert.ToInt32(dong["GopVaoDonHangId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<DonHangDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaDon, DatChoId, KhachHangId, SoKhach, NhanVienPhuTrachId, NhanVienThuNganId, TrangThai, ThoiDiemMo, ThoiDiemDong, NgayKinhDoanh, GopVaoDonHangId FROM dbo.DonHangs ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static DonHangDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaDon, DatChoId, KhachHangId, SoKhach, NhanVienPhuTrachId, NhanVienThuNganId, TrangThai, ThoiDiemMo, ThoiDiemDong, NgayKinhDoanh, GopVaoDonHangId FROM dbo.DonHangs WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.DonHangs (MaDon, DatChoId, KhachHangId, SoKhach, NhanVienPhuTrachId, NhanVienThuNganId, TrangThai, ThoiDiemMo, ThoiDiemDong, NgayKinhDoanh, GopVaoDonHangId) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaDon, (object?)DatChoId ?? DBNull.Value, (object?)KhachHangId ?? DBNull.Value, SoKhach, (object?)NhanVienPhuTrachId ?? DBNull.Value, (object?)NhanVienThuNganId ?? DBNull.Value, TrangThai, ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), (object?)GopVaoDonHangId ?? DBNull.Value });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.DonHangs SET MaDon = @p1, DatChoId = @p2, KhachHangId = @p3, SoKhach = @p4, NhanVienPhuTrachId = @p5, NhanVienThuNganId = @p6, TrangThai = @p7, ThoiDiemMo = @p8, ThoiDiemDong = @p9, NgayKinhDoanh = @p10, GopVaoDonHangId = @p11 WHERE Id = @p12; SELECT @@ROWCOUNT;",
            new List<object> { MaDon, (object?)DatChoId ?? DBNull.Value, (object?)KhachHangId ?? DBNull.Value, SoKhach, (object?)NhanVienPhuTrachId ?? DBNull.Value, (object?)NhanVienThuNganId ?? DBNull.Value, TrangThai, ThoiDiemMo, (object?)ThoiDiemDong ?? DBNull.Value, NgayKinhDoanh.ToDateTime(TimeOnly.MinValue), (object?)GopVaoDonHangId ?? DBNull.Value, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.DonHangs WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
