using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.PhuongThucThanhToans (Phương thức thanh toán).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class PhuongThucThanhToanDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaPhuongThuc { get; set; } = "";
    public string TenPhuongThuc { get; set; } = "";
    public bool CanXacNhanThuCong { get; set; }
    public bool CoTinhVaoTienMat { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static PhuongThucThanhToanDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaPhuongThuc = Convert.ToString(dong["MaPhuongThuc"]) ?? "",
        TenPhuongThuc = Convert.ToString(dong["TenPhuongThuc"]) ?? "",
        CanXacNhanThuCong = Convert.ToBoolean(dong["CanXacNhanThuCong"]),
        CoTinhVaoTienMat = Convert.ToBoolean(dong["CoTinhVaoTienMat"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<PhuongThucThanhToanDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaPhuongThuc, TenPhuongThuc, CanXacNhanThuCong, CoTinhVaoTienMat FROM dbo.PhuongThucThanhToans ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static PhuongThucThanhToanDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaPhuongThuc, TenPhuongThuc, CanXacNhanThuCong, CoTinhVaoTienMat FROM dbo.PhuongThucThanhToans WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.PhuongThucThanhToans (MaPhuongThuc, TenPhuongThuc, CanXacNhanThuCong, CoTinhVaoTienMat) VALUES (@p1, @p2, @p3, @p4); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaPhuongThuc, TenPhuongThuc, CanXacNhanThuCong, CoTinhVaoTienMat });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.PhuongThucThanhToans SET MaPhuongThuc = @p1, TenPhuongThuc = @p2, CanXacNhanThuCong = @p3, CoTinhVaoTienMat = @p4 WHERE Id = @p5; SELECT @@ROWCOUNT;",
            new List<object> { MaPhuongThuc, TenPhuongThuc, CanXacNhanThuCong, CoTinhVaoTienMat, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.PhuongThucThanhToans WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
