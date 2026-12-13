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

    /// <summary>
    /// Chạy câu lệnh không trả dữ liệu. Chỉ dùng cho bảng lịch sử kiểm thử và để lùi giờ dòng món do chính ca test tạo
    /// (LuiGioGuiBep); không sửa dữ liệu nghiệp vụ khác.
    /// </summary>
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

    // ===================== Workflow W00: đặt bàn → order → bếp → thanh toán =====================

    // Order đang chiếm bàn: giống GhepOrderUtil.DonChiemBan của web (order chưa đóng, hoặc đã ghép vào order chính chưa đóng).
    private const string DieuKienBanCoKhach = """
        EXISTS (SELECT 1 FROM dbo.DonHangs d WHERE d.BanAnId = b.Id AND (
                    d.TrangThai NOT IN (N'Đã thanh toán', N'Đã hủy', N'Đặt trước', N'Đã ghép')
                 OR (d.TrangThai = N'Đã ghép' AND EXISTS (SELECT 1 FROM dbo.DonHangs p WHERE p.Id = d.GhepVaoDonId
                                                          AND p.TrangThai NOT IN (N'Đã thanh toán', N'Đã hủy')))))
        """;

    // Bàn không bị đặt chỗ khác giữ quanh giờ đến (rộng 5 giờ hai phía cho chắc).
    private const string DieuKienKhongBiGiu = """
        NOT EXISTS (SELECT 1 FROM dbo.DatChos dc WHERE dc.BanAnId = b.Id AND dc.TrangThai = N'Đã xếp bàn'
                    AND dc.GioDen BETWEEN DATEADD(MINUTE, -300, @gio) AND DATEADD(MINUTE, 300, @gio))
        """;

    /// <summary>
    /// Bàn trống (không có khách, không bị đặt chỗ khác giữ quanh giờ đến), đủ chỗ.
    /// Lấy số bàn LỚN nhất để tránh tranh bàn với các ca Order chạy song song (các ca đó lấy bàn trống đầu tiên).
    /// chapNhan: bỏ qua bàn mà ca khác đang giữ (truyền PhucVuPage.ThuGiuBan khi chạy song song).
    /// </summary>
    public static BanSql? BanTrong(int soNguoi, DateTime gioDen, Func<int, bool>? chapNhan = null)
    {
        var ds = DanhSach("Bàn trống để xếp cho khách",
            $"SELECT b.Id, b.SoBan, b.Tang, b.KhuVucId FROM dbo.BanAns b WHERE b.SoCho >= @so AND NOT {DieuKienBanCoKhach} AND {DieuKienKhongBiGiu} ORDER BY b.SoBan DESC",
            ("@so", soNguoi), ("@gio", gioDen));
        var d = ds.FirstOrDefault(x => chapNhan?.Invoke(Convert.ToInt32(x["Id"])) ?? true);
        return d is null ? null : new BanSql(Convert.ToInt32(d["Id"]), Convert.ToInt32(d["SoBan"]), Convert.ToInt32(d["Tang"]),
            d["KhuVucId"] is null ? null : Convert.ToInt32(d["KhuVucId"]));
    }

    /// <summary>Bàn đang có khách (order chưa thanh toán) và không bị đặt chỗ khác giữ quanh giờ đến.</summary>
    public static BanSql? BanDangCoKhach(int soNguoi, DateTime gioDen) => DocBan("Bàn đang có khách phục vụ",
        $"SELECT TOP 1 b.Id, b.SoBan, b.Tang, b.KhuVucId FROM dbo.BanAns b WHERE b.SoCho >= @so AND {DieuKienBanCoKhach} AND {DieuKienKhongBiGiu} ORDER BY b.SoBan DESC",
        ("@so", soNguoi), ("@gio", gioDen));

    private static BanSql? DocBan(string moTa, string sql, params (string, object?)[] thamSo)
    {
        var ds = DanhSach(moTa, sql, thamSo);
        if (ds.Count == 0) return null;
        var d = ds[0];
        return new BanSql(Convert.ToInt32(d["Id"]), Convert.ToInt32(d["SoBan"]), Convert.ToInt32(d["Tang"]),
            d["KhuVucId"] is null ? null : Convert.ToInt32(d["KhuVucId"]));
    }

    /// <summary>Phiếu đặt chỗ mới nhất của khách có số điện thoại này.</summary>
    public static DatChoSql? DocDatChoTheoSdt(string dienThoai)
    {
        var ds = DanhSach($"Phiếu đặt chỗ của SĐT {dienThoai}",
            """
            SELECT TOP 1 d.Id, d.TrangThai, d.NguonDat, d.GioDen, d.SoNguoi, d.NhanBanLuc, d.BanAnId, k.Ten
            FROM dbo.DatChos d JOIN dbo.KhachHangs k ON k.Id = d.KhachHangId
            WHERE k.DienThoai = @sdt ORDER BY d.Id DESC
            """, ("@sdt", dienThoai));
        if (ds.Count == 0) return null;
        var d = ds[0];
        return new DatChoSql(Convert.ToInt32(d["Id"]), Convert.ToString(d["TrangThai"]) ?? "", Convert.ToString(d["NguonDat"]) ?? "",
            (DateTime)d["GioDen"]!, Convert.ToInt32(d["SoNguoi"]), d["NhanBanLuc"] as DateTime?,
            d["BanAnId"] is null ? null : Convert.ToInt32(d["BanAnId"]), Convert.ToString(d["Ten"]) ?? "");
    }

    /// <summary>Order mở từ phiếu đặt chỗ (khi Lễ tân nhận bàn); null nếu chưa có.</summary>
    public static int? DonHangCuaDatCho(int datChoId) =>
        GiaTri<int?>($"Order của đặt chỗ #{datChoId}",
            "SELECT TOP 1 Id FROM dbo.DonHangs WHERE DatChoId = @id AND TrangThai <> N'Đã hủy' ORDER BY Id DESC", ("@id", datChoId));

    /// <summary>Các dòng món của order (kèm mã dòng để thao tác đúng dòng trên Bếp / Trả món).</summary>
    public static List<DongMonSql> DocDongMon(int donId) =>
        DanhSach($"Các dòng món của order #{donId}",
            """
            SELECT c.Id, c.MonAnId, m.Ten, c.SoLuong, c.DaTra, c.TrangThai, c.GuiBepLuc, c.DonGia
            FROM dbo.ChiTietDons c JOIN dbo.MonAns m ON m.Id = c.MonAnId
            WHERE c.DonHangId = @id ORDER BY c.Id
            """, ("@id", donId))
        .Select(d => new DongMonSql(Convert.ToInt32(d["Id"]), Convert.ToInt32(d["MonAnId"]), Convert.ToString(d["Ten"]) ?? "",
            Convert.ToInt32(d["SoLuong"]), Convert.ToInt32(d["DaTra"]), Convert.ToString(d["TrangThai"]) ?? "",
            d["GuiBepLuc"] as DateTime?, Convert.ToDecimal(d["DonGia"]))).ToList();

    /// <summary>Hóa đơn của order kèm tổng tiền đã thu trong bảng ThuTiens; null nếu chưa lập hóa đơn.</summary>
    public static HoaDonSql? DocHoaDon(int donId)
    {
        var ds = DanhSach($"Hóa đơn của order #{donId}",
            """
            SELECT h.Id, h.PhaiThu, h.DaThu, h.TrangThai,
                   (SELECT ISNULL(SUM(t.SoTien), 0) FROM dbo.ThuTiens t WHERE t.HoaDonId = h.Id) AS TongThu,
                   (SELECT ISNULL(SUM(t.SoTien), 0) FROM dbo.ThuTiens t WHERE t.HoaDonId = h.Id
                       AND CAST(t.TaoLuc AS date) = CAST(GETDATE() AS date)) AS ThuHomNay
            FROM dbo.HoaDons h WHERE h.DonHangId = @id
            """, ("@id", donId));
        if (ds.Count == 0) return null;
        var d = ds[0];
        return new HoaDonSql(Convert.ToInt32(d["Id"]), Convert.ToDecimal(d["PhaiThu"]), Convert.ToDecimal(d["DaThu"]),
            Convert.ToString(d["TrangThai"]) ?? "", Convert.ToDecimal(d["TongThu"]), Convert.ToDecimal(d["ThuHomNay"]));
    }

    /// <summary>Tổng tiền đã thu bán hàng trong ngày hôm nay (doanh thu thu được).</summary>
    public static decimal DoanhThuHomNay() =>
        GiaTri<decimal>("Tổng tiền thu bán hàng hôm nay",
            "SELECT ISNULL(SUM(SoTien), 0) FROM dbo.ThuTiens WHERE HoaDonId IS NOT NULL AND CAST(TaoLuc AS date) = CAST(GETDATE() AS date)");

    /// <summary>Tài khoản đang có ca thu ngân mở (chưa đóng).</summary>
    public static bool CoCaDangMo(string tenDangNhap) =>
        GiaTri<int>($"Số ca đang mở của '{tenDangNhap}'",
            """
            SELECT COUNT(*) FROM dbo.CaLamViecs c JOIN dbo.NhanViens n ON n.Id = c.NhanVienId
            WHERE n.TenDangNhap = @ten AND c.DongLuc IS NULL
            """, ("@ten", tenDangNhap)) > 0;

    /// <summary>Số phút được hủy món sau khi gửi Bếp/Bar (Chức năng nhân viên › Phục vụ), mặc định 15.</summary>
    public static int PhutHuyMon()
    {
        var chu = GiaTri<string>("Thiết lập PV.PhutHuyMon", "SELECT TOP 1 GiaTri FROM dbo.ThietLapHeThongs WHERE Ma = N'PV.PhutHuyMon'");
        return int.TryParse(chu, out var phut) && phut is >= 1 and <= 120 ? phut : 15;
    }

    /// <summary>Món còn bán, chưa báo hết, có trên thực đơn; lấy món mã lớn nhất (ít bị ca khác chọn trùng).</summary>
    public static (int Id, string Ten)? MonDangBanCuoi()
    {
        var ds = DanhSach("Món đang bán (mã lớn nhất)",
            """
            SELECT TOP 1 Id, Ten FROM dbo.MonAns
            WHERE DangBan = 1 AND NgungBan = 0 AND HetMon = 0 AND KhongHienThiTrenThucDon = 0 ORDER BY Id DESC
            """);
        return ds.Count == 0 ? null : (Convert.ToInt32(ds[0]["Id"]), Convert.ToString(ds[0]["Ten"]) ?? "");
    }

    /// <summary>Món đang ở trạng thái Hết món hay không.</summary>
    public static bool MonDangHet(int monId) =>
        GiaTri<bool>($"Món #{monId} đang báo hết", "SELECT HetMon FROM dbo.MonAns WHERE Id = @id", ("@id", monId));

    /// <summary>
    /// Lùi giờ gửi Bếp/Bar của MỘT dòng món do chính ca test vừa tạo (thay cho việc ngồi chờ quá số phút được hủy).
    /// Chỉ đổi dòng đang Chờ chế biến; không đụng dữ liệu khác.
    /// </summary>
    public static void LuiGioGuiBep(int dongId, DateTime gioMoi)
    {
        var so = ThucThi("UPDATE dbo.ChiTietDons SET GuiBepLuc = @gio WHERE Id = @id AND TrangThai = N'Chờ chế biến'",
            ("@gio", gioMoi), ("@id", dongId));
        Log.Info($"[SQL] Lùi giờ gửi Bếp/Bar của dòng món #{dongId} về {gioMoi:HH:mm}: {so} dòng");
    }

    // ===================== Dùng cho W06 – Đổi mật khẩu =====================

    /// <summary>Mã băm mật khẩu hiện tại của tài khoản (để biết mật khẩu có bị đổi hay không, và khôi phục sau ca test).</summary>
    public static string MaBamMatKhau(string tenDangNhap) =>
        GiaTri<string>($"Mã băm mật khẩu của '{tenDangNhap}'", "SELECT MatKhauHash FROM dbo.NhanViens WHERE TenDangNhap = @ten",
            ("@ten", tenDangNhap)) ?? "";

    /// <summary>Trả mật khẩu của tài khoản về như trước ca test (ghi lại đúng mã băm cũ).</summary>
    public static void KhoiPhucMatKhau(string tenDangNhap, string maBamCu)
    {
        var so = ThucThi("UPDATE dbo.NhanViens SET MatKhauHash = @bam WHERE TenDangNhap = @ten",
            ("@bam", maBamCu), ("@ten", tenDangNhap));
        Log.Info($"[SQL] Khôi phục mật khẩu của '{tenDangNhap}' như trước ca test: {so} dòng");
    }

    // ===================== Dùng cho W09 – Hủy món, hủy Order; W10 – Kiểm đồ =====================

    /// <summary>Lý do hủy đã lưu của một dòng món (null nếu chưa hủy).</summary>
    public static string? LyDoHuyMon(int dongId) =>
        GiaTri<string>($"Lý do hủy của dòng món #{dongId}", "SELECT LyDoHuy FROM dbo.ChiTietDons WHERE Id = @id", ("@id", dongId));

    /// <summary>Lý do hủy đã lưu của order (null nếu chưa hủy).</summary>
    public static string? LyDoHuyDon(int donId) =>
        GiaTri<string>($"Lý do hủy của order #{donId}", "SELECT LyDoHuy FROM dbo.DonHangs WHERE Id = @id", ("@id", donId));

    // ===================== Dùng cho W11 – Bếp, W13 – Ca làm việc, W14 – Thu tiền =====================

    /// <summary>Giả lập "máy Bếp khác đã bấm Xong": đánh dấu dòng món Đã xong ngay trong database.</summary>
    public static void DanhDauDongMonDaXong(int dongId)
    {
        var so = ThucThi("UPDATE dbo.ChiTietDons SET TrangThai = N'Đã xong', HoanThanhLuc = GETDATE() WHERE Id = @id",
            ("@id", dongId));
        Log.Info($"[SQL] Giả lập máy Bếp khác bấm Xong dòng món #{dongId}: {so} dòng");
    }

    /// <summary>Ca mới nhất của tài khoản (đang mở hoặc vừa đóng); null nếu chưa có ca nào.</summary>
    public static CaSql? CaMoiNhat(string tenDangNhap)
    {
        var ds = DanhSach($"Ca mới nhất của '{tenDangNhap}'",
            """
            SELECT TOP 1 c.Id, c.MoLuc, c.DongLuc, c.TienDauCa, c.TienThucDem
            FROM dbo.CaLamViecs c JOIN dbo.NhanViens n ON n.Id = c.NhanVienId
            WHERE n.TenDangNhap = @ten ORDER BY c.Id DESC
            """, ("@ten", tenDangNhap));
        if (ds.Count == 0) return null;
        var d = ds[0];
        return new CaSql(Convert.ToInt32(d["Id"]), Convert.ToDateTime(d["MoLuc"]), d["DongLuc"] as DateTime?,
            Convert.ToDecimal(d["TienDauCa"]), Convert.ToDecimal(d["TienThucDem"]));
    }

    /// <summary>Đếm ca đang mở của tài khoản (đúng quy định thì luôn ≤ 1).</summary>
    public static int SoCaDangMo(string tenDangNhap) =>
        GiaTri<int>($"Số ca đang mở của '{tenDangNhap}'",
            "SELECT COUNT(*) FROM dbo.CaLamViecs c JOIN dbo.NhanViens n ON n.Id = c.NhanVienId WHERE n.TenDangNhap = @ten AND c.DongLuc IS NULL",
            ("@ten", tenDangNhap));

    /// <summary>Mức bớt tiền lẻ tối đa Quản lý thiết lập (chưa thiết lập thì web dùng mặc định: cho bớt, tối đa 10.000đ).</summary>
    public static (bool ChoBot, decimal ToiDa) MucBotTienLe()
    {
        var ds = DanhSach("Thiết lập bớt tiền lẻ của Thu ngân", "SELECT TOP 1 ChoBotTienLe, BotTienLeToiDa FROM dbo.CauHinhThuNgans");
        return ds.Count == 0 ? (true, 10000m) : (Convert.ToBoolean(ds[0]["ChoBotTienLe"]), Convert.ToDecimal(ds[0]["BotTienLeToiDa"]));
    }

    /// <summary>Số lượng khách trả lại (Kiểm đồ) của một dòng món.</summary>
    public static int SoLuongTraLai(int dongId) =>
        GiaTri<int>($"Số lượng trả lại của dòng món #{dongId}", "SELECT SoLuongTraLai FROM dbo.ChiTietDons WHERE Id = @id", ("@id", dongId));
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

/// <summary>Một bàn (bảng BanAns).</summary>
public sealed record BanSql(int Id, int SoBan, int Tang, int? KhuVucId);

/// <summary>Một phiếu đặt chỗ (bảng DatChos) kèm tên khách.</summary>
public sealed record DatChoSql(int Id, string TrangThai, string NguonDat, DateTime GioDen, int SoNguoi,
    DateTime? NhanBanLuc, int? BanAnId, string TenKhach);

/// <summary>Một dòng món của order có mã dòng (dùng cho Bếp, Trả món, Hủy món).</summary>
public sealed record DongMonSql(int Id, int MonAnId, string Ten, int SoLuong, int DaTra, string TrangThai,
    DateTime? GuiBepLuc, decimal DonGia);

/// <summary>Hóa đơn (bảng HoaDons) và số tiền đã thu (bảng ThuTiens).</summary>
/// <summary>Một ca làm việc của Thu ngân (bảng CaLamViecs).</summary>
public sealed record CaSql(int Id, DateTime MoLuc, DateTime? DongLuc, decimal TienDauCa, decimal TienThucDem);

public sealed record HoaDonSql(int Id, decimal PhaiThu, decimal DaThu, string TrangThai, decimal TongThu, decimal ThuHomNay);
