using System.Data;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Models.Lab3;

// LAB 3 - Bài 4: lớp thực thể ánh xạ bảng dbo.GiaoDichTiens (Giao dịch thu / chi tiền).
// Kiểu dữ liệu của từng thuộc tính tương ứng kiểu cột trong CSDL EnkanomiyaLab3.
public class GiaoDichTienDAL
{
    public long Id { get; set; }  // Khóa chính, SQL tự tăng
    public string SoPhieu { get; set; } = "";
    public Guid MaYeuCau { get; set; }
    public string LoaiGiaoDich { get; set; } = "";
    public string Huong { get; set; } = "";
    public int PhuongThucThanhToanId { get; set; }
    public int QuyId { get; set; }
    public int? CaLamViecId { get; set; }
    public int? HoaDonId { get; set; }
    public int? DatChoId { get; set; }
    public decimal SoTien { get; set; }
    public decimal? TienKhachDua { get; set; }
    public string TrangThai { get; set; } = "";
    public int NhanVienLapId { get; set; }

    // Chuyển một dòng DataRow lấy từ DBUtil thành đối tượng thực thể.
    private static GiaoDichTienDAL TuDong(DataRow dong) => new()
    {
        Id = Convert.ToInt64(dong["Id"]),
        SoPhieu = Convert.ToString(dong["SoPhieu"]) ?? "",
        MaYeuCau = (Guid)dong["MaYeuCau"],
        LoaiGiaoDich = Convert.ToString(dong["LoaiGiaoDich"]) ?? "",
        Huong = Convert.ToString(dong["Huong"]) ?? "",
        PhuongThucThanhToanId = Convert.ToInt32(dong["PhuongThucThanhToanId"]),
        QuyId = Convert.ToInt32(dong["QuyId"]),
        CaLamViecId = dong["CaLamViecId"] == DBNull.Value ? null : Convert.ToInt32(dong["CaLamViecId"]),
        HoaDonId = dong["HoaDonId"] == DBNull.Value ? null : Convert.ToInt32(dong["HoaDonId"]),
        DatChoId = dong["DatChoId"] == DBNull.Value ? null : Convert.ToInt32(dong["DatChoId"]),
        SoTien = Convert.ToDecimal(dong["SoTien"]),
        TienKhachDua = dong["TienKhachDua"] == DBNull.Value ? null : Convert.ToDecimal(dong["TienKhachDua"]),
        TrangThai = Convert.ToString(dong["TrangThai"]) ?? "",
        NhanVienLapId = Convert.ToInt32(dong["NhanVienLapId"]),
    };

    // Lấy toàn bộ bản ghi của bảng.
    public static List<GiaoDichTienDAL> GetAll()
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, SoPhieu, MaYeuCau, LoaiGiaoDich, Huong, PhuongThucThanhToanId, QuyId, CaLamViecId, HoaDonId, DatChoId, SoTien, TienKhachDua, TrangThai, NhanVienLapId FROM dbo.GiaoDichTiens ORDER BY Id");
        return bang.Rows.Cast<DataRow>().Select(TuDong).ToList();
    }

    // Lấy một bản ghi theo khóa chính; trả về null nếu không tồn tại.
    public static GiaoDichTienDAL? GetById(long id)
    {
        var bang = DbUtil.QueryDataTable("SELECT Id, SoPhieu, MaYeuCau, LoaiGiaoDich, Huong, PhuongThucThanhToanId, QuyId, CaLamViecId, HoaDonId, DatChoId, SoTien, TienKhachDua, TrangThai, NhanVienLapId FROM dbo.GiaoDichTiens WHERE Id = @p1", new List<object> { id });
        return bang.Rows.Count == 0 ? null : TuDong(bang.Rows[0]);
    }

    // Thêm mới bản ghi, gán và trả về Id vừa được SQL Server sinh ra.
    public long Insert()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "INSERT INTO dbo.GiaoDichTiens (SoPhieu, MaYeuCau, LoaiGiaoDich, Huong, PhuongThucThanhToanId, QuyId, CaLamViecId, HoaDonId, DatChoId, SoTien, TienKhachDua, TrangThai, NhanVienLapId) VALUES (@p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, @p13); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
            new List<object> { SoPhieu, MaYeuCau, LoaiGiaoDich, Huong, PhuongThucThanhToanId, QuyId, (object?)CaLamViecId ?? DBNull.Value, (object?)HoaDonId ?? DBNull.Value, (object?)DatChoId ?? DBNull.Value, SoTien, (object?)TienKhachDua ?? DBNull.Value, TrangThai, NhanVienLapId });
        Id = Convert.ToInt64(ketQua);
        return Id;
    }

    // Cập nhật bản ghi theo Id; trả về true nếu có dòng được thay đổi.
    public bool Update()
    {
        var ketQua = DbUtil.ExecuteScalar(
            "UPDATE dbo.GiaoDichTiens SET SoPhieu = @p1, MaYeuCau = @p2, LoaiGiaoDich = @p3, Huong = @p4, PhuongThucThanhToanId = @p5, QuyId = @p6, CaLamViecId = @p7, HoaDonId = @p8, DatChoId = @p9, SoTien = @p10, TienKhachDua = @p11, TrangThai = @p12, NhanVienLapId = @p13 WHERE Id = @p14; SELECT @@ROWCOUNT;",
            new List<object> { SoPhieu, MaYeuCau, LoaiGiaoDich, Huong, PhuongThucThanhToanId, QuyId, (object?)CaLamViecId ?? DBNull.Value, (object?)HoaDonId ?? DBNull.Value, (object?)DatChoId ?? DBNull.Value, SoTien, (object?)TienKhachDua ?? DBNull.Value, TrangThai, NhanVienLapId, Id });
        return Convert.ToInt32(ketQua) > 0;
    }

    // Xóa bản ghi theo Id; trả về true nếu xóa thành công.
    public static bool Delete(long id)
    {
        var ketQua = DbUtil.ExecuteScalar("DELETE FROM dbo.GiaoDichTiens WHERE Id = @p1; SELECT @@ROWCOUNT;", new List<object> { id });
        return Convert.ToInt32(ketQua) > 0;
    }
}
