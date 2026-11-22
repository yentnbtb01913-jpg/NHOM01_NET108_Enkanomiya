using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.NhanVienVaiTros (Bảng trung gian nhân viên - vai trò).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class NhanVienVaiTroDAL
{
    public int NhanVienId { get; set; }  // Một phần của khóa chính kép
    public int VaiTroId { get; set; }  // Một phần của khóa chính kép

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static NhanVienVaiTroDAL TuDong(DataRow dong) => new()
    {
        NhanVienId = Convert.ToInt32(dong["NhanVienId"]),
        VaiTroId = Convert.ToInt32(dong["VaiTroId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<NhanVienVaiTroDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT NhanVienId, VaiTroId FROM dbo.NhanVienVaiTros ORDER BY NhanVienId, VaiTroId");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một cặp liên kết theo khóa chính kép; trả về null nếu không tồn tại.
    public static NhanVienVaiTroDAL? GetById(int nhanVienId, int vaiTroId)
    {
        var bang = DbUtil.QueryDataTable("SELECT NhanVienId, VaiTroId FROM dbo.NhanVienVaiTros WHERE NhanVienId = @p1 AND VaiTroId = @p2", new List<object> { nhanVienId, vaiTroId });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm một cặp liên kết; trả về số dòng đã thêm (bảng không có cột tự tăng).
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.NhanVienVaiTros (NhanVienId, VaiTroId) VALUES (@p1, @p2); SELECT @@ROWCOUNT;",
            new List<object> { NhanVienId, VaiTroId });
        return Convert.ToInt32(ketQua);
    }

    // Đổi cặp liên kết cũ thành cặp hiện tại của đối tượng; trả về true nếu có thay đổi.
    public bool Update(int nhanVienIdCu, int vaiTroIdCu)
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.NhanVienVaiTros SET NhanVienId = @p1, VaiTroId = @p2 WHERE NhanVienId = @p3 AND VaiTroId = @p4; SELECT @@ROWCOUNT;",
            new List<object> { NhanVienId, VaiTroId, nhanVienIdCu, vaiTroIdCu });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa một cặp liên kết theo khóa chính kép.
    public static bool Delete(int nhanVienId, int vaiTroId)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.NhanVienVaiTros WHERE NhanVienId = @p1 AND VaiTroId = @p2; SELECT @@ROWCOUNT;", new List<object> { nhanVienId, vaiTroId });
        return Convert.ToInt32(ketQua) > 0;
    }
}
