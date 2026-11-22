using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.VaiTroQuyens (Bảng trung gian vai trò - quyền).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class VaiTroQuyenDAL
{
    public int VaiTroId { get; set; }  // Một phần của khóa chính kép
    public int QuyenTruyCapId { get; set; }  // Một phần của khóa chính kép

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static VaiTroQuyenDAL TuDong(DataRow dong) => new()
    {
        VaiTroId = Convert.ToInt32(dong["VaiTroId"]),
        QuyenTruyCapId = Convert.ToInt32(dong["QuyenTruyCapId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<VaiTroQuyenDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT VaiTroId, QuyenTruyCapId FROM dbo.VaiTroQuyens ORDER BY VaiTroId, QuyenTruyCapId");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một cặp liên kết theo khóa chính kép; trả về null nếu không tồn tại.
    public static VaiTroQuyenDAL? GetById(int vaiTroId, int quyenTruyCapId)
    {
        var bang = DbUtil.QueryDataTable("SELECT VaiTroId, QuyenTruyCapId FROM dbo.VaiTroQuyens WHERE VaiTroId = @p1 AND QuyenTruyCapId = @p2", new List<object> { vaiTroId, quyenTruyCapId });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm một cặp liên kết; trả về số dòng đã thêm (bảng không có cột tự tăng).
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.VaiTroQuyens (VaiTroId, QuyenTruyCapId) VALUES (@p1, @p2); SELECT @@ROWCOUNT;",
            new List<object> { VaiTroId, QuyenTruyCapId });
        return Convert.ToInt32(ketQua);
    }

    // Đổi cặp liên kết cũ thành cặp hiện tại của đối tượng; trả về true nếu có thay đổi.
    public bool Update(int vaiTroIdCu, int quyenTruyCapIdCu)
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.VaiTroQuyens SET VaiTroId = @p1, QuyenTruyCapId = @p2 WHERE VaiTroId = @p3 AND QuyenTruyCapId = @p4; SELECT @@ROWCOUNT;",
            new List<object> { VaiTroId, QuyenTruyCapId, vaiTroIdCu, quyenTruyCapIdCu });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa một cặp liên kết theo khóa chính kép.
    public static bool Delete(int vaiTroId, int quyenTruyCapId)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.VaiTroQuyens WHERE VaiTroId = @p1 AND QuyenTruyCapId = @p2; SELECT @@ROWCOUNT;", new List<object> { vaiTroId, quyenTruyCapId });
        return Convert.ToInt32(ketQua) > 0;
    }
}
