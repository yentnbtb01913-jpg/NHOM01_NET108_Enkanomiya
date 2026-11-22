using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.MonAns (Món ăn / đồ uống / combo).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class MonAnDAL
{
    public int Id { get; set; }  // Khóa chính, SQL tự tăng
    public string MaMon { get; set; } = "";
    public string TenMon { get; set; } = "";
    public int NhomMonId { get; set; }
    public string LoaiMon { get; set; } = "";
    public decimal GiaBanMacDinh { get; set; }
    public int KhuVucCheBienId { get; set; }
    public string TrangThaiBan { get; set; } = "";

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static MonAnDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt32(dong["Id"]),
        MaMon = Convert.ToString(dong["MaMon"]) ?? "",
        TenMon = Convert.ToString(dong["TenMon"]) ?? "",
        NhomMonId = Convert.ToInt32(dong["NhomMonId"]),
        LoaiMon = Convert.ToString(dong["LoaiMon"]) ?? "",
        GiaBanMacDinh = Convert.ToDecimal(dong["GiaBanMacDinh"]),
        KhuVucCheBienId = Convert.ToInt32(dong["KhuVucCheBienId"]),
        TrangThaiBan = Convert.ToString(dong["TrangThaiBan"]) ?? "",
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<MonAnDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaMon, TenMon, NhomMonId, LoaiMon, GiaBanMacDinh, KhuVucCheBienId, TrangThaiBan FROM dbo.MonAns ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static MonAnDAL? GetById(int id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, MaMon, TenMon, NhomMonId, LoaiMon, GiaBanMacDinh, KhuVucCheBienId, TrangThaiBan FROM dbo.MonAns WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public int Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.MonAns (MaMon, TenMon, NhomMonId, LoaiMon, GiaBanMacDinh, KhuVucCheBienId, TrangThaiBan) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new List<object> { MaMon, TenMon, NhomMonId, LoaiMon, GiaBanMacDinh, KhuVucCheBienId, TrangThaiBan });
        Id = Convert.ToInt32(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.MonAns SET MaMon = @p1, TenMon = @p2, NhomMonId = @p3, LoaiMon = @p4, GiaBanMacDinh = @p5, KhuVucCheBienId = @p6, TrangThaiBan = @p7 WHERE Id = @p8; SELECT @@ROWCOUNT;",
            new List<object> { MaMon, TenMon, NhomMonId, LoaiMon, GiaBanMacDinh, KhuVucCheBienId, TrangThaiBan, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(int id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.MonAns WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
