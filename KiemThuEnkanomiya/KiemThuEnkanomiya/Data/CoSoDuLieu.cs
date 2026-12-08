using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Utilities;
using Microsoft.Data.SqlClient;

namespace KiemThuEnkanomiya.Data;

/// <summary>
/// Đọc và kiểm chứng dữ liệu trực tiếp trong SQL Server (database kiểm thử Enkanomiya_KiemThu).
///  - Trước khi test: lấy dữ liệu thật (tài khoản, món, bàn) thay cho dữ liệu viết cứng.
///  - Sau khi test: truy vấn lại để chứng minh thao tác trên giao diện đã ghi đúng (hoặc KHÔNG ghi gì với luồng Nghịch).
/// Mọi câu lệnh dùng tham số (SqlParameter), không ghép chuỗi giá trị vào SQL.
/// Mỗi truy vấn đều ghi một dòng [SQL] vào nhật ký để đối chiếu.
/// </summary>
public static class CoSoDuLieu
{
    private static string ChuoiKetNoi => ConfigReader.Load().SqlServer;

    /// <summary>Mở kết nối mới (mỗi lần gọi một kết nối riêng: an toàn khi các class test chạy song song).</summary>
    public static SqlConnection MoKetNoi()
    {
        var ketNoi = new SqlConnection(ChuoiKetNoi);
        ketNoi.Open();
        return ketNoi;
    }

    /// <summary>Tên database trong chuỗi kết nối (dùng để chặn chạy nhầm trên database thật).</summary>
    public static string TenDatabase(string chuoiKetNoi) => new SqlConnectionStringBuilder(chuoiKetNoi).InitialCatalog;

    // ===================== Hàm truy vấn chung =====================

    /// <summary>Chạy câu SELECT trả về 1 giá trị (COUNT, MAX...). Ghi nhật ký kèm kết quả.</summary>
    public static T? GiaTri<T>(string moTa, string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        using var ketNoi = MoKetNoi();
        using var lenh = TaoLenh(ketNoi, sql, thamSo);
        var kq = lenh.ExecuteScalar();
        var giaTri = kq is null or DBNull ? default : (T)Convert.ChangeType(kq, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
        Log.Info($"[SQL] {moTa} = {giaTri?.ToString() ?? "NULL"}");
        return giaTri;
    }

    /// <summary>Chạy câu SELECT trả về nhiều dòng; mỗi dòng đọc thành một Dictionary tên cột → giá trị.</summary>
    public static List<Dictionary<string, object?>> DanhSach(string moTa, string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        using var ketNoi = MoKetNoi();
        using var lenh = TaoLenh(ketNoi, sql, thamSo);
        using var doc = lenh.ExecuteReader();
        var ds = new List<Dictionary<string, object?>>();
        while (doc.Read())
        {
            var dong = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < doc.FieldCount; i++)
                dong[doc.GetName(i)] = doc.IsDBNull(i) ? null : doc.GetValue(i);
            ds.Add(dong);
        }
        Log.Info($"[SQL] {moTa}: {ds.Count} dòng");
        return ds;
    }

    /// <summary>Chạy câu lệnh không trả dữ liệu (INSERT/CREATE). Chỉ dùng cho bảng lịch sử kiểm thử.</summary>
    public static int ThucThi(string sql, params (string Ten, object? GiaTri)[] thamSo)
    {
        using var ketNoi = MoKetNoi();
        using var lenh = TaoLenh(ketNoi, sql, thamSo);
        return lenh.ExecuteNonQuery();
    }

    private static SqlCommand TaoLenh(SqlConnection ketNoi, string sql, (string Ten, object? GiaTri)[] thamSo)
    {
        var lenh = new SqlCommand(sql, ketNoi) { CommandTimeout = 30 };
        foreach (var (ten, giaTri) in thamSo)
            lenh.Parameters.AddWithValue(ten, giaTri ?? DBNull.Value);
        return lenh;
    }

    // ===================== Kiểm tra đầu lượt chạy =====================

    /// <summary>
    /// Kết nối thử và đếm dữ liệu nền. Gọi 1 lần ở đầu lượt chạy (VongDoiLuotChay).
    /// Trả về câu mô tả để ghi nhật ký và báo cáo.
    /// </summary>
    public static ThongTinCoSoDuLieu KiemTraKetNoi()
    {
        using var ketNoi = MoKetNoi();
        using var lenh = new SqlCommand(
            """
            SELECT ISNULL(@@SERVERNAME, HOST_NAME()), DB_NAME(), CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(50)),
                   (SELECT COUNT(*) FROM dbo.NhanViens WHERE DangLamViec = 1),
                   (SELECT COUNT(*) FROM dbo.MonAns),
                   (SELECT COUNT(*) FROM dbo.BanAns),
                   (SELECT COUNT(*) FROM dbo.DonHangs)
            """, ketNoi);
        using var doc = lenh.ExecuteReader();
        doc.Read();
        var tt = new ThongTinCoSoDuLieu(
            doc.GetString(0), doc.GetString(1), doc.GetString(2),
            doc.GetInt32(3), doc.GetInt32(4), doc.GetInt32(5), doc.GetInt32(6));
        Log.Info($"[SQL] Kết nối {tt.MayChu} / {tt.Database} (SQL Server {tt.PhienBan}): " +
                 $"{tt.SoNhanVien} nhân viên đang làm, {tt.SoMon} món, {tt.SoBan} bàn, {tt.SoDonHang} order");
        return tt;
    }

    // ===================== Dữ liệu dùng trong test =====================

    /// <summary>
    /// Đọc tài khoản trong bảng NhanViens kèm mọi vai trò (cột VaiTro chính + bảng NhanVienVaiTros).
    /// Trả về null nếu không có tài khoản này.
    /// </summary>
    public static TaiKhoanSql? DocTaiKhoan(string tenDangNhap)
    {
        var ds = DanhSach($"Đọc tài khoản '{tenDangNhap}'",
            """
            SELECT nv.Id, nv.TenDangNhap, nv.HoTen, nv.DangLamViec, nv.VaiTro,
                   STUFF((SELECT ',' + vt.VaiTro FROM dbo.NhanVienVaiTros vt
                          WHERE vt.NhanVienId = nv.Id FOR XML PATH('')), 1, 1, '') AS VaiTroPhu
            FROM dbo.NhanViens nv
            WHERE nv.TenDangNhap = @ten
            """, ("@ten", tenDangNhap));
        if (ds.Count == 0) return null;
        var d = ds[0];
        var vaiTro = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Convert.ToString(d["VaiTro"]) ?? "" };
        foreach (var x in (Convert.ToString(d["VaiTroPhu"]) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            vaiTro.Add(x.Trim());
        return new TaiKhoanSql(Convert.ToInt32(d["Id"]), Convert.ToString(d["TenDangNhap"]) ?? "",
            Convert.ToString(d["HoTen"]) ?? "", Convert.ToBoolean(d["DangLamViec"]), vaiTro);
    }

    /// <summary>Một tài khoản đã Ngừng làm việc trong database (null nếu chưa có).</summary>
    public static string? TaiKhoanNgungLamViec() =>
        GiaTri<string>("Tài khoản Ngừng làm việc đầu tiên",
            "SELECT TOP 1 TenDangNhap FROM dbo.NhanViens WHERE DangLamViec = 0 ORDER BY Id");

    /// <summary>Đọc 1 order kèm số bàn và các món (dùng sau khi Phục vụ cất order).</summary>
    public static DonHangSql? DocDonHang(int donId)
    {
        var don = DanhSach($"Đọc order #{donId}",
            """
            SELECT d.Id, d.Ma, d.TrangThai, d.SoNguoi, d.MangVe, d.TaoLuc, b.SoBan
            FROM dbo.DonHangs d LEFT JOIN dbo.BanAns b ON b.Id = d.BanAnId
            WHERE d.Id = @id
            """, ("@id", donId));
        if (don.Count == 0) return null;
        var mon = DanhSach($"Đọc món của order #{donId}",
            """
            SELECT m.Ten, c.SoLuong, c.TrangThai, c.GuiBepLuc
            FROM dbo.ChiTietDons c JOIN dbo.MonAns m ON m.Id = c.MonAnId
            WHERE c.DonHangId = @id ORDER BY c.Id
            """, ("@id", donId));
        var d = don[0];
        return new DonHangSql(
            Convert.ToInt32(d["Id"]), Convert.ToString(d["Ma"]) ?? "", Convert.ToString(d["TrangThai"]) ?? "",
            d["SoBan"] is null ? null : Convert.ToInt32(d["SoBan"]), Convert.ToInt32(d["SoNguoi"]),
            mon.Select(x => new MonTrongDonSql(Convert.ToString(x["Ten"]) ?? "", Convert.ToInt32(x["SoLuong"]),
                Convert.ToString(x["TrangThai"]) ?? "", x["GuiBepLuc"] is DateTime t ? t : null)).ToList());
    }

    /// <summary>Đếm order tạo từ một mốc thời gian (dùng cho luồng Nghịch: hủy xác nhận thì không được có order mới).</summary>
    public static int DemDonHangTaoTu(DateTime moc) =>
        GiaTri<int>($"Số order tạo từ {moc:HH:mm:ss}", "SELECT COUNT(*) FROM dbo.DonHangs WHERE TaoLuc >= @moc", ("@moc", moc));

    /// <summary>Số món đang Chờ chế biến / Đang chế biến (hàng chờ của Bếp/Bar).</summary>
    public static int DemMonChoBep() =>
        GiaTri<int>("Số món đang ở hàng chờ Bếp/Bar",
            "SELECT COUNT(*) FROM dbo.ChiTietDons WHERE TrangThai IN (N'Chờ chế biến', N'Đang chế biến')");

    /// <summary>Giờ hiện tại của máy chủ SQL (mốc so sánh, tránh lệch giờ giữa máy test và máy chủ).</summary>
    public static DateTime GioMayChu() => GiaTri<DateTime>("Giờ máy chủ SQL", "SELECT GETDATE()");
}

/// <summary>Thông tin database lấy được lúc bắt đầu lượt chạy.</summary>
public sealed record ThongTinCoSoDuLieu(string MayChu, string Database, string PhienBan,
    int SoNhanVien, int SoMon, int SoBan, int SoDonHang);

/// <summary>Tài khoản đọc từ bảng NhanViens.</summary>
public sealed record TaiKhoanSql(int Id, string TenDangNhap, string HoTen, bool DangLamViec, IReadOnlySet<string> VaiTro);

/// <summary>Một order đọc từ bảng DonHangs (SoBan null = mang về).</summary>
public sealed record DonHangSql(int Id, string Ma, string TrangThai, int? SoBan, int SoNguoi, List<MonTrongDonSql> Mon);

/// <summary>Một dòng món của order (bảng ChiTietDons).</summary>
public sealed record MonTrongDonSql(string Ten, int SoLuong, string TrangThai, DateTime? GuiBepLuc);
