using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.DatChos (Phiếu đặt chỗ).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class DatChoDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaDatCho { get; set; } = "";
    public int KhachHangId { get; set; }
    public string NguonDat { get; set; } = "";
    public int SoNguoi { get; set; }
    public DateTime ThoiDiemDen { get; set; }
    public int ThoiLuongDuKienPhut { get; set; }
    public decimal TienCocYeuCau { get; set; }
    public string TrangThai { get; set; } = "";
    public int NhanVienTaoId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static DatChoDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaDatCho = Convert.ToString(dong["MaDatCho"]) ?? "",
        KhachHangId = Convert.ToInt32(dong["KhachHangId"]),
        NguonDat = Convert.ToString(dong["NguonDat"]) ?? "",
        SoNguoi = Convert.ToInt32(dong["SoNguoi"]),
        ThoiDiemDen = Convert.ToDateTime(dong["ThoiDiemDen"]),
        ThoiLuongDuKienPhut = Convert.ToInt32(dong["ThoiLuongDuKienPhut"]),
        TienCocYeuCau = Convert.ToDecimal(dong["TienCocYeuCau"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
        NhanVienTaoId = Convert.ToInt32(dong["NhanVienTaoId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<DatChoDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaDatCho, KhachHangId, NguonDat, SoNguoi, ThoiDiemDen, ThoiLuongDuKienPhut, TienCocYeuCau, TrangThai, NhanVienTaoId FROM dbo.DatChos ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static DatChoDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaDatCho, KhachHangId, NguonDat, SoNguoi, ThoiDiemDen, ThoiLuongDuKienPhut, TienCocYeuCau, TrangThai, NhanVienTaoId FROM dbo.DatChos WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.DatChos (MaDatCho, KhachHangId, NguonDat, SoNguoi, ThoiDiemDen, ThoiLuongDuKienPhut, TienCocYeuCau, TrangThai, NhanVienTaoId) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaDatCho, KhachHangId, NguonDat, SoNguoi, ThoiDiemDen, ThoiLuongDuKienPhut, TienCocYeuCau, TrangThai, NhanVienTaoId });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.DatChos SET MaDatCho = @p1, KhachHangId = @p2, NguonDat = @p3, SoNguoi = @p4, ThoiDiemDen = @p5, ThoiLuongDuKienPhut = @p6, TienCocYeuCau = @p7, TrangThai = @p8, NhanVienTaoId = @p9 WHERE Id = @p10; SELECT @@ROWCOUNT;",
            new List<object> { MaDatCho, KhachHangId, NguonDat, SoNguoi, ThoiDiemDen, ThoiLuongDuKienPhut, TienCocYeuCau, TrangThai, NhanVienTaoId, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.DatChos WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
