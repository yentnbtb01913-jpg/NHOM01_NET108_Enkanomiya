using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Services;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Lab 5 – Quên mật khẩu bằng OTP gửi qua email, sau đó cấp mật khẩu ngẫu nhiên.
// Quy tắc nằm một chỗ để Controller gọn và dễ kiểm thử.
public static class QuenMatKhauUtil
{
    public const int SoPhutHetHan = 5;        // OTP có hiệu lực 5 phút
    public const int SoLanSaiToiDa = 5;       // nhập sai 5 lần thì khóa mã, phải xin mã mới
    public const int SoGiayChoGuiLai = 60;    // mỗi tài khoản chỉ xin mã mới sau 60 giây
    public const int SoLanGuiToiDaMoiGio = 5; // chống spam hộp thư
    public const string ClaimPhaiDoiMatKhau = "PhaiDoiMatKhau";

    // OTP 6 chữ số, sinh bằng bộ sinh số ngẫu nhiên an toàn (không dùng Random).
    public static string TaoOtp() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    // Mã phiên trên đường dẫn: ngẫu nhiên, không đoán được, không chứa thông tin tài khoản.
    public static string TaoToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    // Mật khẩu ngẫu nhiên 10 ký tự: đủ chữ hoa, chữ thường, chữ số, ký tự đặc biệt; bỏ các ký tự dễ nhầm (0/O, 1/l/I).
    public static string TaoMatKhauNgauNhien(int doDai = 10)
    {
        const string hoa = "ABCDEFGHJKLMNPQRSTUVWXYZ", thuong = "abcdefghijkmnpqrstuvwxyz", so = "23456789", dacBiet = "@#$%&*!?";
        var tatCa = hoa + thuong + so + dacBiet;
        var kyTu = new List<char> { Chon(hoa), Chon(thuong), Chon(so), Chon(dacBiet) };
        while (kyTu.Count < doDai) kyTu.Add(Chon(tatCa));
        // Trộn Fisher–Yates bằng RandomNumberGenerator.
        for (var i = kyTu.Count - 1; i > 0; i--) { var j = RandomNumberGenerator.GetInt32(i + 1); (kyTu[i], kyTu[j]) = (kyTu[j], kyTu[i]); }
        return new string(kyTu.ToArray());
        static char Chon(string s) => s[RandomNumberGenerator.GetInt32(s.Length)];
    }

    // Mật khẩu do nhân viên tự đặt: tối thiểu 8 ký tự, có chữ cái và chữ số, không chứa khoảng trắng.
    public static string? KiemTraMatKhauMoi(string? matKhau, string tenDangNhap)
    {
        if (string.IsNullOrEmpty(matKhau) || matKhau.Length < 8) return "Mật khẩu mới phải có ít nhất 8 ký tự.";
        if (matKhau.Length > 100) return "Mật khẩu mới tối đa 100 ký tự.";
        if (matKhau.Any(char.IsWhiteSpace)) return "Mật khẩu mới không được chứa khoảng trắng.";
        if (!Regex.IsMatch(matKhau, "[A-Za-z]") || !Regex.IsMatch(matKhau, "[0-9]")) return "Mật khẩu mới phải có cả chữ cái và chữ số.";
        if (string.Equals(matKhau, tenDangNhap, StringComparison.OrdinalIgnoreCase)) return "Mật khẩu mới không được trùng tên đăng nhập.";
        return null;
    }

    // Tìm nhân viên đang làm việc khớp cả tên đăng nhập lẫn email trong hồ sơ (email không phân biệt hoa thường).
    public static async Task<NhanVien?> TimNhanVienAsync(NhaHangDbContext db, string tenDangNhap, string email)
    {
        var nv = await db.NhanViens.FirstOrDefaultAsync(x => x.TenDangNhap == tenDangNhap && x.DangLamViec);
        return nv != null && string.Equals((nv.Email ?? "").Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase) ? nv : null;
    }

    // Kiểm tra giới hạn gửi: trả về lý do nếu chưa được gửi mã mới.
    public static async Task<string?> KiemTraGioiHanGuiAsync(NhaHangDbContext db, int nhanVienId, DateTime bayGio)
    {
        var gan = await db.MaXacThucs.AsNoTracking().Where(x => x.NhanVienId == nhanVienId && x.TaoLuc > bayGio.AddHours(-1))
            .OrderByDescending(x => x.TaoLuc).Select(x => x.TaoLuc).ToListAsync();
        if (gan.Count > 0 && (bayGio - gan[0]).TotalSeconds < SoGiayChoGuiLai)
            return $"Mã OTP vừa được gửi. Vui lòng chờ {SoGiayChoGuiLai - (int)(bayGio - gan[0]).TotalSeconds} giây rồi thử lại.";
        if (gan.Count >= SoLanGuiToiDaMoiGio) return "Tài khoản đã yêu cầu mã OTP quá nhiều lần trong 1 giờ. Vui lòng thử lại sau hoặc liên hệ Quản lý.";
        return null;
    }

    // Tạo phiên OTP mới; các phiên cũ chưa dùng của tài khoản bị vô hiệu (chỉ mã mới nhất có tác dụng).
    public static async Task<(MaXacThuc PhienMoi, string MaOtp)> TaoPhienAsync(NhaHangDbContext db, NhanVien nv, string? ip, DateTime bayGio)
    {
        foreach (var cu in await db.MaXacThucs.Where(x => x.NhanVienId == nv.Id && x.DaDungLuc == null && x.HetHanLuc > bayGio).ToListAsync())
            cu.HetHanLuc = bayGio;
        var otp = TaoOtp();
        var phien = new MaXacThuc
        {
            NhanVienId = nv.Id, Token = TaoToken(), MaBam = MatKhauService.TaoHash(otp), Email = nv.Email ?? "",
            TaoLuc = bayGio, HetHanLuc = bayGio.AddMinutes(SoPhutHetHan), DiaChiIp = ip
        };
        db.MaXacThucs.Add(phien);
        return (phien, otp);
    }

    public enum KetQuaOtp { Dung, Sai, HetHan, BiKhoa }

    // So mã nhập với bản băm; nhập sai thì tăng số lần sai (nơi gọi lưu lại).
    public static KetQuaOtp KiemTraOtp(MaXacThuc? phien, string? maNhap, DateTime bayGio)
    {
        if (phien == null || phien.DaDungLuc != null || phien.HetHanLuc <= bayGio) return KetQuaOtp.HetHan;
        if (phien.SoLanSai >= SoLanSaiToiDa) return KetQuaOtp.BiKhoa;
        var ma = Regex.Replace(maNhap ?? "", @"\s", "");
        if (Regex.IsMatch(ma, @"^\d{6}$") && MatKhauService.KiemTra(ma, phien.MaBam)) return KetQuaOtp.Dung;
        phien.SoLanSai++;
        return phien.SoLanSai >= SoLanSaiToiDa ? KetQuaOtp.BiKhoa : KetQuaOtp.Sai;
    }
}
