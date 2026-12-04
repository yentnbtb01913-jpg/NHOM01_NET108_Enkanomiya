using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Ghi Nhật ký tài khoản: phiên đăng nhập (thiết bị, IP, thời lượng), đăng nhập sai (lý do) và thay đổi tài khoản.
public static class NhatKyTaiKhoanUtil
{
    public const string ClaimMaPhien = "enka:ma-phien";
    // Không có hoạt động quá 30 phút (và chưa đăng xuất) thì coi như phiên đã dừng (không đăng xuất / hết phiên).
    public static readonly TimeSpan NguongHoatDong = TimeSpan.FromMinutes(30);

    public static string TenSuKien(string suKien) => suKien switch
    {
        NhatKyTaiKhoan.DangNhap => "Đăng nhập",
        NhatKyTaiKhoan.DangNhapSai => "Đăng nhập sai",
        NhatKyTaiKhoan.TaoTaiKhoan => "Tạo tài khoản",
        NhatKyTaiKhoan.SuaThongTin => "Sửa thông tin",
        NhatKyTaiKhoan.DoiMatKhau => "Đặt lại mật khẩu",
        NhatKyTaiKhoan.DoiVaiTro => "Đổi vai trò",
        NhatKyTaiKhoan.NgungLamViec => "Ngừng làm việc",
        NhatKyTaiKhoan.LamViecLai => "Làm việc lại",
        NhatKyTaiKhoan.XoaTaiKhoan => "Xóa tài khoản",
        NhatKyTaiKhoan.GuiOtp => "Quên mật khẩu (gửi OTP)",
        NhatKyTaiKhoan.CapLaiMatKhau => "Cấp lại mật khẩu qua email",
        NhatKyTaiKhoan.TuDoiMatKhau => "Tự đổi mật khẩu",
        _ => suKien
    };

    // Phân tích User-Agent: trình duyệt + phiên bản chính, hệ điều hành, loại thiết bị.
    public static (string TrinhDuyet, string HeDieuHanh, string ThietBi) PhanTich(string? ua)
    {
        ua ??= "";
        string Ban(string mau) { var m = Regex.Match(ua, mau); return m.Success ? m.Groups[1].Value.Split('.')[0] : ""; }
        string trinhDuyet =
            ua.Contains("Edg/") ? $"Microsoft Edge {Ban(@"Edg/([\d.]+)")}" :
            ua.Contains("OPR/") ? $"Opera {Ban(@"OPR/([\d.]+)")}" :
            ua.Contains("SamsungBrowser/") ? $"Samsung Internet {Ban(@"SamsungBrowser/([\d.]+)")}" :
            ua.Contains("CocCoc") ? $"Cốc Cốc {Ban(@"coc_coc_browser/([\d.]+)")}" :
            ua.Contains("Firefox/") ? $"Firefox {Ban(@"Firefox/([\d.]+)")}" :
            ua.Contains("Chrome/") ? $"Chrome {Ban(@"Chrome/([\d.]+)")}" :
            ua.Contains("Safari/") && ua.Contains("Version/") ? $"Safari {Ban(@"Version/([\d.]+)")}" :
            ua.Length == 0 ? "Không xác định" : "Trình duyệt khác";
        string heDieuHanh =
            Regex.IsMatch(ua, "iPhone|iPad|iPod") ? $"iOS {Ban(@"OS (\d+)[_\d]*")}" :
            ua.Contains("Android") ? $"Android {Ban(@"Android ([\d.]+)")}" :
            ua.Contains("Windows NT 10") ? "Windows 10/11" :
            ua.Contains("Windows NT 6.3") ? "Windows 8.1" :
            ua.Contains("Windows NT 6.1") ? "Windows 7" :
            ua.Contains("Windows") ? "Windows" :
            ua.Contains("Mac OS X") ? "macOS" :
            ua.Contains("CrOS") ? "ChromeOS" :
            ua.Contains("Linux") ? "Linux" : "Không xác định";
        string thietBi =
            Regex.IsMatch(ua, "iPad|Tablet") || (ua.Contains("Android") && !ua.Contains("Mobile")) ? "Máy tính bảng" :
            Regex.IsMatch(ua, "Mobile|iPhone|iPod") ? "Điện thoại" :
            ua.Length == 0 ? "Không xác định" : "Máy tính";
        return (trinhDuyet.Trim(), heDieuHanh.Trim(), thietBi);
    }

    private static string DiaChiIp(HttpContext http)
    {
        var ip = http.Connection.RemoteIpAddress;
        if (ip == null) return "";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return ip.ToString();
    }

    private static NhatKyTaiKhoan Tao(HttpContext http, string suKien, int? nhanVienId, string tenDangNhap, string? hoTen, string? chiTiet)
    {
        var ua = http.Request.Headers.UserAgent.ToString();
        var (td, hdh, tb) = PhanTich(ua);
        return new NhatKyTaiKhoan
        {
            NhanVienId = nhanVienId, TenDangNhap = KiemTraUtil.ChuanHoa(tenDangNhap, 60), HoTen = hoTen, SuKien = suKien, ThoiGian = DateTime.Now,
            DiaChiIp = KiemTraUtil.ChuanHoa(DiaChiIp(http), 45), TrinhDuyet = td, HeDieuHanh = hdh, ThietBi = tb,
            UserAgent = ua.Length > 400 ? ua[..400] : ua, ChiTiet = chiTiet == null ? null : KiemTraUtil.ChuanHoa(chiTiet, 400)
        };
    }

    // Đăng nhập thành công: tạo phiên, trả mã phiên để đưa vào cookie.
    public static string GhiDangNhap(NhaHangDbContext db, HttpContext http, NhanVien nv, bool ghiNho, string vaiTro)
    {
        var dong = Tao(http, NhatKyTaiKhoan.DangNhap, nv.Id, nv.TenDangNhap, nv.HoTen, $"Vai trò: {vaiTro}");
        dong.MaPhien = Guid.NewGuid().ToString("N");
        dong.HoatDongCuoi = dong.ThoiGian;
        dong.GhiNhoDangNhap = ghiNho;
        db.NhatKyTaiKhoans.Add(dong);
        return dong.MaPhien;
    }

    public static void GhiDangNhapSai(NhaHangDbContext db, HttpContext http, string tenDangNhap, NhanVien? nv, string lyDo) =>
        db.NhatKyTaiKhoans.Add(Tao(http, NhatKyTaiKhoan.DangNhapSai, nv?.Id, tenDangNhap, nv?.HoTen, lyDo));

    // Đăng xuất: đóng phiên theo mã phiên trong cookie.
    public static async Task GhiDangXuatAsync(NhaHangDbContext db, ClaimsPrincipal user)
    {
        var ma = user.FindFirstValue(ClaimMaPhien);
        if (string.IsNullOrEmpty(ma)) return;
        var phien = await db.NhatKyTaiKhoans.FirstOrDefaultAsync(x => x.MaPhien == ma && x.SuKien == NhatKyTaiKhoan.DangNhap);
        if (phien == null || phien.KetThucLuc != null) return;
        phien.KetThucLuc = DateTime.Now; phien.HoatDongCuoi = phien.KetThucLuc; phien.CachKetThuc = "Đăng xuất";
        DaCapNhat.TryRemove(ma, out _);
    }

    // Thay đổi tài khoản do Quản lý thực hiện (tạo, sửa, đổi mật khẩu, đổi vai trò, ngừng / làm việc lại, xóa).
    public static void GhiSuKien(NhaHangDbContext db, HttpContext http, string suKien, NhanVien nv, int? nguoiThucHienId, string? chiTiet)
    {
        var dong = Tao(http, suKien, nv.Id, nv.TenDangNhap, nv.HoTen, chiTiet);
        dong.NguoiThucHienId = nguoiThucHienId;
        db.NhatKyTaiKhoans.Add(dong);
    }

    // Cập nhật "hoạt động cuối" của phiên (tối đa 2 phút / lần) để tính thời lượng sử dụng khi không bấm Đăng xuất.
    private static readonly ConcurrentDictionary<string, DateTime> DaCapNhat = new();
    public static async Task GhiHoatDongAsync(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated != true) return;
        var ma = http.User.FindFirstValue(ClaimMaPhien);
        if (string.IsNullOrEmpty(ma)) return;
        var bayGio = DateTime.Now;
        if (DaCapNhat.TryGetValue(ma, out var lan) && bayGio - lan < TimeSpan.FromMinutes(2)) return;
        DaCapNhat[ma] = bayGio;
        try
        {
            var db = http.RequestServices.GetRequiredService<NhaHangDbContext>();
            var phien = await db.NhatKyTaiKhoans.FirstOrDefaultAsync(x => x.MaPhien == ma && x.SuKien == NhatKyTaiKhoan.DangNhap);
            if (phien == null || phien.KetThucLuc != null) return;
            phien.HoatDongCuoi = bayGio;
            await db.SaveChangesAsync();
        }
        catch (Exception) { /* Nhật ký không được làm hỏng yêu cầu chính. */ }
    }

    // Trạng thái phiên để hiển thị: Đang hoạt động / Đăng xuất / Không đăng xuất (hết phiên).
    public static (string TrangThai, DateTime Den, TimeSpan ThoiLuong) TrangThaiPhien(NhatKyTaiKhoan p, DateTime bayGio)
    {
        if (p.KetThucLuc is DateTime kt) return (p.CachKetThuc ?? "Đăng xuất", kt, kt - p.ThoiGian);
        var cuoi = p.HoatDongCuoi ?? p.ThoiGian;
        return bayGio - cuoi <= NguongHoatDong ? ("Đang hoạt động", cuoi, cuoi - p.ThoiGian) : ("Không đăng xuất (hết phiên)", cuoi, cuoi - p.ThoiGian);
    }
}
