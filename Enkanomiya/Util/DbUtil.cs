using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using QuanLyNhaHangMVC.Data;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích thực thi nhiều bước dữ liệu trong một giao dịch SQL Server.
// Không nuốt ngoại lệ: nếu một bước lỗi, không được báo lưu thành công.
public static class DbUtil
{
    private static string? chuoiKetNoi;

    // Nhận chuỗi kết nối khi ứng dụng khởi động; không đặt tên máy chủ hoặc mật khẩu trong mã nguồn.
    public static void CauHinhChuoiKetNoi(string? giaTri)
    {
        chuoiKetNoi = giaTri;
    }

    // Lấy nhiều dòng dữ liệu theo mẫu LAB 3, dùng tham số @p1, @p2... để không ghép dữ liệu người dùng vào SQL.
    public static DataTable QueryDataTable(string sql, List<object>? parameters = null)
    {
        KiemTraCauLenh(sql);
        var bangDuLieu = new DataTable();
        using var ketNoi = new SqlConnection(LayChuoiKetNoi());
        using var lenh = new SqlCommand(sql, ketNoi) { CommandType = CommandType.Text };
        ThemThamSo(lenh, parameters);
        using var boDieuPhoi = new SqlDataAdapter(lenh);
        boDieuPhoi.Fill(bangDuLieu);
        return bangDuLieu;
    }

    // Lấy một giá trị đơn như COUNT, SUM hoặc mã vừa phát sinh theo đúng mẫu tiện ích của LAB 3.
    public static object? ExecuteScalar(string sql, List<object>? parameters = null)
    {
        KiemTraCauLenh(sql);
        using var ketNoi = new SqlConnection(LayChuoiKetNoi());
        using var lenh = new SqlCommand(sql, ketNoi) { CommandType = CommandType.Text };
        ThemThamSo(lenh, parameters);
        ketNoi.Open();
        var ketQua = lenh.ExecuteScalar();
        return ketQua == DBNull.Value ? null : ketQua;
    }

    // Chỉ cho phép dùng chuỗi kết nối đã cấu hình để lỗi cấu hình được báo rõ khi gọi DBUtil.
    private static string LayChuoiKetNoi()
    {
        if (string.IsNullOrWhiteSpace(chuoiKetNoi))
            throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối cho DBUtil.");
        return chuoiKetNoi;
    }

    // Chuỗi dùng NVARCHAR để giữ tiếng Việt; đối tượng SqlParameter được giữ kiểu dữ liệu do nơi gọi xác định.
    private static void ThemThamSo(SqlCommand lenh, List<object>? parameters)
    {
        if (parameters == null) return;
        for (var chiSo = 0; chiSo < parameters.Count; chiSo++)
        {
            var giaTri = parameters[chiSo];
            if (giaTri is SqlParameter thamSo)
            {
                lenh.Parameters.Add((SqlParameter)((ICloneable)thamSo).Clone());
                continue;
            }

            var tenThamSo = $"@p{chiSo + 1}";
            if (giaTri is string chuoi)
            {
                lenh.Parameters.Add(tenThamSo, SqlDbType.NVarChar).Value = chuoi;
                continue;
            }

            lenh.Parameters.AddWithValue(tenThamSo, giaTri ?? DBNull.Value);
        }
    }

    // Không cho phép gọi nhầm câu lệnh rỗng khiến lỗi SQL khó hiểu ở tầng nghiệp vụ.
    private static void KiemTraCauLenh(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            throw new ArgumentException("Câu lệnh SQL không được để trống.", nameof(sql));
    }

    // Giao dịch SERIALIZABLE giúp hai lần duyệt đồng thời không tạo hai bộ món.
    public static async Task<T> ChayGiaoDichAsync<T>(
        NhaHangDbContext db, Func<Task<T>> thaoTac, CancellationToken huy = default)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
        try
        {
            var ketQua = await thaoTac();
            await giaoDich.CommitAsync(huy);
            return ketQua;
        }
        catch
        {
            await giaoDich.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
