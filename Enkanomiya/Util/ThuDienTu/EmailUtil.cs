using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.ThuDienTu;

// Lab 5 – Gửi email qua SMTP bằng System.Net.Mail có sẵn trong .NET (không cài thêm gói).
// Cấu hình (máy chủ, cổng, email gửi, mật khẩu ứng dụng) do Quản lý nhập ở Thiết lập hệ thống › Thông tin chung,
// lưu trong bảng ThietLapHeThongs; mật khẩu ứng dụng được mã hóa bằng ASP.NET Core Data Protection, không nằm trong code/appsettings.
public static class EmailUtil
{
    public const string KhoaMayChu = "Email.MayChu", KhoaCong = "Email.Cong", KhoaTls = "Email.Tls",
        KhoaDiaChi = "Email.DiaChi", KhoaTenHienThi = "Email.TenHienThi", KhoaMatKhau = "Email.MatKhau";
    private const string MucDichMaHoa = "Enkanomiya.Email.MatKhauUngDung";
    private const int ThoiGianChoGuiMs = 20_000;

    public sealed record CauHinhEmail(string MayChu, int Cong, bool Tls, string DiaChi, string TenHienThi, bool CoMatKhau)
    {
        public bool DaThietLap => MayChu.Length > 0 && DiaChi.Length > 0 && CoMatKhau;
    }

    public static async Task<CauHinhEmail> LayCauHinhAsync(NhaHangDbContext db)
    {
        var d = await db.ThietLapHeThongs.AsNoTracking().Where(x => x.Ma.StartsWith("Email.")).ToDictionaryAsync(x => x.Ma, x => x.GiaTri);
        string G(string k, string macDinh = "") => d.TryGetValue(k, out var v) && v.Length > 0 ? v : macDinh;
        return new CauHinhEmail(G(KhoaMayChu, "smtp.gmail.com"), int.TryParse(G(KhoaCong, "587"), out var c) ? c : 587, G(KhoaTls, "true") == "true",
            G(KhoaDiaChi), G(KhoaTenHienThi, "Enkanomiya"), G(KhoaMatKhau).Length > 0);
    }

    // Lưu cấu hình; matKhauMoi rỗng = giữ mật khẩu cũ. Trả danh sách thay đổi để ghi nhật ký (không bao giờ ghi mật khẩu).
    public static async Task<List<string>> LuuCauHinhAsync(NhaHangDbContext db, IDataProtectionProvider baoVe, int nguoiId,
        string mayChu, int cong, bool tls, string diaChi, string tenHienThi, string? matKhauMoi, bool xoaMatKhau)
    {
        var cu = await db.ThietLapHeThongs.Where(x => x.Ma.StartsWith("Email.")).ToDictionaryAsync(x => x.Ma);
        var doi = new List<string>();
        void Ghi(string khoa, string giaTri, string ten, bool an = false)
        {
            if (!cu.TryGetValue(khoa, out var dong)) { dong = new ThietLapHeThong { Ma = khoa }; db.ThietLapHeThongs.Add(dong); cu[khoa] = dong; }
            if (dong.GiaTri == giaTri) return;
            doi.Add(an ? ten : $"{ten}: {(dong.GiaTri.Length == 0 ? "(trống)" : dong.GiaTri)} → {(giaTri.Length == 0 ? "(trống)" : giaTri)}");
            dong.GiaTri = giaTri; dong.CapNhatLuc = DateTime.Now; dong.NguoiCapNhatId = nguoiId;
        }
        Ghi(KhoaMayChu, mayChu, "Máy chủ SMTP");
        Ghi(KhoaCong, cong.ToString(), "Cổng");
        Ghi(KhoaTls, tls ? "true" : "false", "Mã hóa TLS");
        Ghi(KhoaDiaChi, diaChi, "Email gửi");
        Ghi(KhoaTenHienThi, tenHienThi, "Tên hiển thị");
        if (xoaMatKhau) Ghi(KhoaMatKhau, "", "Xóa mật khẩu ứng dụng", true);
        else if (!string.IsNullOrEmpty(matKhauMoi))
            Ghi(KhoaMatKhau, baoVe.CreateProtector(MucDichMaHoa).Protect(matKhauMoi.Replace(" ", "")), "Đổi mật khẩu ứng dụng", true);
        return doi;
    }

    // Gửi một thư HTML. Trả về null nếu thành công, ngược lại là lý do lỗi (tiếng Việt, không lộ mật khẩu).
    public static async Task<string?> GuiAsync(NhaHangDbContext db, IDataProtectionProvider baoVe, string den, string tieuDe, string noiDungHtml)
    {
        var ch = await LayCauHinhAsync(db);
        if (!ch.DaThietLap) return "Hệ thống chưa cấu hình email gửi. Hãy liên hệ Quản lý (Thiết lập hệ thống › Thông tin chung › Email gửi thông báo).";
        string matKhau;
        try
        {
            var maHoa = await db.ThietLapHeThongs.AsNoTracking().Where(x => x.Ma == KhoaMatKhau).Select(x => x.GiaTri).FirstAsync();
            matKhau = baoVe.CreateProtector(MucDichMaHoa).Unprotect(maHoa);
        }
        catch (Exception)
        {
            return "Không giải mã được mật khẩu ứng dụng (khóa mã hóa đã đổi). Quản lý hãy nhập lại mật khẩu ứng dụng ở Thiết lập hệ thống.";
        }
        try
        {
            using var thu = new MailMessage(new MailAddress(ch.DiaChi, ch.TenHienThi), new MailAddress(den))
            {
                Subject = tieuDe, Body = noiDungHtml, IsBodyHtml = true,
                SubjectEncoding = System.Text.Encoding.UTF8, BodyEncoding = System.Text.Encoding.UTF8
            };
            using var may = new SmtpClient(ch.MayChu, ch.Cong)
            {
                EnableSsl = ch.Tls, DeliveryMethod = SmtpDeliveryMethod.Network, UseDefaultCredentials = false,
                Credentials = new NetworkCredential(ch.DiaChi, matKhau), Timeout = ThoiGianChoGuiMs
            };
            await may.SendMailAsync(thu);
            return null;
        }
        catch (SmtpException ex) when (ex.StatusCode is SmtpStatusCode.MustIssueStartTlsFirst || ex.Message.Contains("5.7.0") || ex.Message.Contains("Authentication", StringComparison.OrdinalIgnoreCase) || ex.Message.Contains("5.7.8"))
        {
            return "Máy chủ email từ chối đăng nhập: kiểm tra email gửi và mật khẩu ứng dụng (Gmail cần bật Xác minh 2 bước rồi tạo Mật khẩu ứng dụng).";
        }
        catch (SmtpException ex)
        {
            return "Không gửi được email: " + ex.Message;
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException or IOException or System.Net.Sockets.SocketException)
        {
            return "Không kết nối được máy chủ email: " + ex.Message;
        }
    }

    // Che bớt email khi hiển thị: yentnbtb01913@gmail.com → ye***13@gmail.com.
    public static string CheEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains('@')) return "";
        var (ten, mien) = (email[..email.IndexOf('@')], email[email.IndexOf('@')..]);
        return ten.Length <= 3 ? ten[..1] + "***" + mien : ten[..2] + "***" + ten[^2..] + mien;
    }

    // ---------- Mẫu thư ----------
    private static string Khung(string tenNhaHang, string tieuDe, string noiDung) => $"""
        <div style="font-family:Arial,Helvetica,sans-serif;max-width:560px;margin:0 auto;border:1px solid #d6dee3;border-radius:6px;overflow:hidden">
          <div style="background:#0b5c99;color:#fff;padding:14px 20px;font-size:18px;font-weight:bold">{HtmlEncoder.Default.Encode(tenNhaHang)}</div>
          <div style="padding:20px;color:#1f2d36;font-size:14px;line-height:1.6">
            <h2 style="margin:0 0 12px;font-size:17px;color:#0b5c99">{HtmlEncoder.Default.Encode(tieuDe)}</h2>
            {noiDung}
          </div>
          <div style="background:#f3f6f8;color:#647983;padding:10px 20px;font-size:12px">Thư gửi tự động từ hệ thống Enkanomiya, vui lòng không trả lời thư này.</div>
        </div>
        """;

    public static string ThuOtp(string tenNhaHang, string hoTen, string maOtp, int soPhut) => Khung(tenNhaHang, "Mã xác thực quên mật khẩu", $"""
        <p>Xin chào <b>{HtmlEncoder.Default.Encode(hoTen)}</b>,</p>
        <p>Bạn (hoặc ai đó) vừa yêu cầu cấp lại mật khẩu tài khoản Enkanomiya. Mã xác thực (OTP) của bạn là:</p>
        <p style="font-size:30px;font-weight:bold;letter-spacing:8px;color:#0b5c99;margin:16px 0">{maOtp}</p>
        <p>Mã có hiệu lực trong <b>{soPhut} phút</b> và chỉ dùng được một lần. Không chia sẻ mã này cho bất kỳ ai.</p>
        <p>Nếu bạn không yêu cầu, hãy bỏ qua thư này – mật khẩu hiện tại vẫn giữ nguyên.</p>
        """);

    public static string ThuMatKhauMoi(string tenNhaHang, string hoTen, string tenDangNhap, string matKhau) => Khung(tenNhaHang, "Mật khẩu mới của bạn", $"""
        <p>Xin chào <b>{HtmlEncoder.Default.Encode(hoTen)}</b>,</p>
        <p>Mật khẩu tài khoản <b>{HtmlEncoder.Default.Encode(tenDangNhap)}</b> đã được cấp lại. Mật khẩu mới:</p>
        <p style="font-size:22px;font-weight:bold;font-family:Consolas,monospace;color:#0b5c99;margin:16px 0">{HtmlEncoder.Default.Encode(matKhau)}</p>
        <p>Bạn đã được đăng nhập ngay sau khi xác minh mã OTP. Từ lần sau hãy đăng nhập bằng mật khẩu này; muốn đặt mật khẩu của riêng mình thì vào menu tài khoản › <b>Đổi mật khẩu</b>.</p>
        <p>Nếu bạn không yêu cầu cấp lại mật khẩu, hãy báo ngay cho Quản lý.</p>
        """);

    public static string ThuGuiThu(string tenNhaHang, string nguoiGui) => Khung(tenNhaHang, "Thư gửi thử", $"""
        <p>Cấu hình email gửi thông báo của Enkanomiya đã hoạt động.</p>
        <p>Người gửi thử: <b>{HtmlEncoder.Default.Encode(nguoiGui)}</b> – {DateTime.Now:dd/MM/yyyy HH:mm}.</p>
        """);
}
