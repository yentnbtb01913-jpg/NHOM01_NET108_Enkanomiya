using System.Collections.Concurrent;
using System.Text.Json;

namespace KiemThuEnkanomiya.Data;

/// <summary>
/// Đọc dữ liệu test từ các file JSON trong Data/. Test KHÔNG viết cứng tài khoản,
/// mã sản phẩm hay thông báo — thêm/sửa dữ liệu chỉ cần sửa JSON, không sửa file .cs.
/// </summary>
public static class DuLieuTest
{
    private static readonly ConcurrentDictionary<string, object> Cache = new();

    /// <summary>Đọc 1 file JSON trong thư mục Data (đã chép ra bin/ khi build). Đọc 1 lần, dùng lại.</summary>
    public static T Doc<T>(string tenFile) where T : class =>
        (T)Cache.GetOrAdd(tenFile, ten =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", ten);
            if (!File.Exists(path))
                throw new FileNotFoundException($"Không thấy Data/{ten} trong output — kiểm tra CopyToOutputDirectory.", path);
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path))
                   ?? throw new InvalidDataException($"Data/{ten} rỗng hoặc sai định dạng.");
        });

    /// <summary>Dữ liệu chung: tài khoản theo vai trò, số khách, câu xác nhận gửi bếp.</summary>
    public static DuLieuChung Chung => Doc<DuLieuChung>("du_lieu_test.json");

    /// <summary>
    /// Lấy tài khoản theo mã vai trò (QuanLy, PhucVu, Bep...) trong users.json,
    /// rồi KIỂM CHỨNG trong SQL Server: tài khoản phải có thật, đang làm việc và có đúng vai trò.
    /// </summary>
    public static TaiKhoan TaiKhoanCua(string vaiTro)
    {
        var tk = Doc<List<TaiKhoan>>("users.json").FirstOrDefault(x => x.VaiTro == vaiTro)
                 ?? throw new InvalidDataException($"Data/users.json chưa có tài khoản vai trò '{vaiTro}'.");
        KiemChungTaiKhoan(tk);
        return tk;
    }

    private static readonly ConcurrentDictionary<string, TaiKhoanSql> DaKiemChung = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Đối chiếu tài khoản trong users.json với bảng NhanViens (SQL Server). Sai lệch thì báo rõ để sửa dữ liệu,
    /// không để ca test rớt vì "đăng nhập không được" mà không biết lý do. Mỗi tài khoản chỉ đọc SQL 1 lần.
    /// </summary>
    public static TaiKhoanSql KiemChungTaiKhoan(TaiKhoan tk) =>
        DaKiemChung.GetOrAdd(tk.TenDangNhap, _ =>
        {
            var sql = CoSoDuLieu.DocTaiKhoan(tk.TenDangNhap)
                      ?? throw new InvalidDataException(
                          $"Tài khoản '{tk.TenDangNhap}' (users.json) không có trong bảng NhanViens của SQL Server. " +
                          "Chạy ChayWebKiemThu.ps1 để nạp dữ liệu demo, hoặc sửa users.json.");
            if (!sql.DangLamViec)
                throw new InvalidDataException($"Tài khoản '{tk.TenDangNhap}' đang Ngừng làm việc trong SQL Server.");
            if (!sql.VaiTro.Contains(tk.VaiTro))
                throw new InvalidDataException(
                    $"Tài khoản '{tk.TenDangNhap}' trong SQL Server có vai trò [{string.Join(", ", sql.VaiTro)}], không có '{tk.VaiTro}'.");
            return sql;
        });
}

/// <summary>Một tài khoản nhân viên (users.json): đăng nhập đúng thì về TrangChu, tab có TieuDe.</summary>
public sealed class TaiKhoan
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhau     { get; set; } = "";
    public string VaiTro      { get; set; } = "";
    public string TrangChu    { get; set; } = "";
    public string TieuDe      { get; set; } = "";
    public override string ToString() => TenDangNhap;
}

/// <summary>Ca đăng nhập lỗi (dang_nhap_loi.json). OTrong = "ten" | "matkhau" | "" (không bỏ trống).</summary>
public sealed class CaDangNhapLoi
{
    public string Ma          { get; set; } = "";
    /// <summary>Luồng workflow của ca (VD "W03-N1"), xem Config/Workflow.json.</summary>
    public string Luong { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    public string MatKhau     { get; set; } = "";
    public string OTrong      { get; set; } = "";
    public string ThongBao    { get; set; } = "";
    public string GhiChu      { get; set; } = "";
    public override string ToString() => Ma;
}

/// <summary>Ca phân quyền (phan_quyen.json). TenDangNhap rỗng = chưa đăng nhập.</summary>
public sealed class CaPhanQuyen
{
    public string Ma             { get; set; } = "";
    /// <summary>Luồng workflow của ca (VD "W03-N1"), xem Config/Workflow.json.</summary>
    public string Luong { get; set; } = "";
    public string TenDangNhap    { get; set; } = "";
    public string DuongDan       { get; set; } = "";
    public string KyVongDuongDan { get; set; } = "";
    public string GhiChu         { get; set; } = "";
    public override string ToString() => Ma;
}

/// <summary>Một trang cần mở được (trang_quan_ly.json, trang_khach.json): tiêu đề tab bắt đầu bằng TieuDe.</summary>
public sealed class CaMoTrang
{
    public string Ma       { get; set; } = "";
    /// <summary>Luồng workflow của ca (VD "W03-N1"), xem Config/Workflow.json.</summary>
    public string Luong { get; set; } = "";
    public string DuongDan { get; set; } = "";
    public string TieuDe   { get; set; } = "";
    public string GhiChu   { get; set; } = "";
    public override string ToString() => Ma;
}

public sealed class DuLieuChung
{
    public int    SoKhach             { get; set; } = 2;
    public string CauXacNhanGuiBep    { get; set; } = "";
    public string TrangDangNhap       { get; set; } = "/TaiKhoan/DangNhap";
}
