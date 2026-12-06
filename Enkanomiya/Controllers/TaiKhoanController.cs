using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Services;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.ThuDienTu;
namespace QuanLyNhaHangMVC.Controllers;
public class TaiKhoanController(NhaHangDbContext db, IDataProtectionProvider baoVe):Controller
{
    // Số ngày giữ đăng nhập khi tick "Ghi nhớ đăng nhập".
    private const int SoNgayGhiNho = 7;

    // Hiển thị form đăng nhập. Đã đăng nhập rồi thì vào thẳng màn hình làm việc của vai trò.
    [AllowAnonymous, HttpGet]
    public IActionResult DangNhap([FromQuery(Name = "ReturnUrl")] string? duongDanTroVe)
    {
        if (User.Identity?.IsAuthenticated == true && QuyenTruyCapUtil.TrangChu(QuyenTruyCapUtil.VaiTroChinh(User)) is { } trangChu)
            return RedirectToAction(trangChu.Action, trangChu.Controller);
        ViewData["DuongDanTroVe"] = duongDanTroVe;
        return View();
    }

    [AllowAnonymous,HttpPost,ValidateAntiForgeryToken]
    // Xác thực tài khoản và tạo cookie phân quyền.
    public async Task<IActionResult> DangNhap(string? tenDangNhap, string? matKhau, string? duongDanTroVe, bool nhoDangNhap)
    {
        // Bỏ lỗi mặc định tiếng Anh của ASP.NET, chỉ hiện thông báo tiếng Việt.
        ModelState.Clear();
        // Giữ lại tên đăng nhập và đường dẫn trả về khi phải nhập lại.
        tenDangNhap = (tenDangNhap ?? "").Trim();
        ViewData["DuongDanTroVe"] = duongDanTroVe;
        ViewData["TenDangNhap"] = tenDangNhap;
        ViewData["NhoDangNhap"] = nhoDangNhap;
        IActionResult BaoLoi(string noiDung) { ModelState.AddModelError("", noiDung); return View(); }

        if (tenDangNhap.Length == 0 || string.IsNullOrEmpty(matKhau)) return BaoLoi("Hãy nhập tên đăng nhập và mật khẩu.");
        // Đăng nhập sai được ghi vào Nhật ký tài khoản kèm lý do (thông báo cho người dùng vẫn chung chung để không lộ thông tin).
        async Task<IActionResult> Sai(QuanLyNhaHangMVC.Models.NhanVien? nvSai, string lyDo, string thongBao)
        {
            try { NhatKyTaiKhoanUtil.GhiDangNhapSai(db, HttpContext, tenDangNhap, nvSai, lyDo); await db.SaveChangesAsync(); } catch (Exception) { }
            return BaoLoi(thongBao);
        }
        var nvTen=await db.NhanViens.FirstOrDefaultAsync(x=>x.TenDangNhap==tenDangNhap);
        if(nvTen==null) return await Sai(null, "Tên đăng nhập không tồn tại", "Tên đăng nhập hoặc mật khẩu không đúng.");
        if(!MatKhauService.KiemTra(matKhau,nvTen.MatKhauHash)) return await Sai(nvTen, "Sai mật khẩu", "Tên đăng nhập hoặc mật khẩu không đúng.");
        if(!nvTen.DangLamViec) return await Sai(nvTen, "Tài khoản đã ngừng làm việc", "Tên đăng nhập hoặc mật khẩu không đúng.");
        var nv=nvTen;

        // Đọc nhiều vai trò từ bảng trung gian, nhưng vẫn hỗ trợ tài khoản demo cũ.
        var cacVaiTro = await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id)
            .Select(x => x.VaiTro).ToListAsync();
        if (!cacVaiTro.Contains(nv.VaiTro)) cacVaiTro.Add(nv.VaiTro);
        var vaiTroChinh = cacVaiTro.Contains("QuanLy") ? "QuanLy" : nv.VaiTro;
        var trangChu = QuyenTruyCapUtil.TrangChu(vaiTroChinh);
        if (trangChu == null) return await Sai(nv, "Chưa được cấp vai trò", "Tài khoản chưa được cấp vai trò sử dụng hệ thống. Hãy liên hệ Quản lý.");

        var danhSachQuyen = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, nv.Id.ToString()),
            new Claim(ClaimTypes.Name, nv.HoTen)
        };
        danhSachQuyen.Add(new Claim(ClaimTypes.Role, vaiTroChinh));
        foreach (var quyen in cacVaiTro.Where(x => x != vaiTroChinh).Distinct())
            danhSachQuyen.Add(new Claim(ClaimTypes.Role, quyen));
        var taiKhoan = new ClaimsPrincipal(new ClaimsIdentity(danhSachQuyen, CookieAuthenticationDefaults.AuthenticationScheme));

        // Có đường dẫn trả về mà tài khoản không có quyền với trang đó: chặn ngay, không đăng nhập vào hệ thống.
        var coDuongDanTroVe = !string.IsNullOrEmpty(duongDanTroVe) && Url.IsLocalUrl(duongDanTroVe);
        if (coDuongDanTroVe && !await QuyenTruyCapUtil.CoQuyenAsync(HttpContext, taiKhoan, duongDanTroVe!))
        {
            return await Sai(nv, $"Không có quyền với trang yêu cầu ({duongDanTroVe})", "Tài khoản này không có quyền truy cập chức năng bạn vừa mở. Hãy đăng nhập bằng tài khoản có quyền.");
        }

        // Ghi nhớ đăng nhập: cookie còn sau khi đóng trình duyệt trong số ngày quy định;
        // không tick thì cookie mất khi đóng trình duyệt.
        // Mã phiên để Nhật ký tài khoản theo dõi thời lượng sử dụng và đăng xuất.
        var maPhien = NhatKyTaiKhoanUtil.GhiDangNhap(db, HttpContext, nv, nhoDangNhap,
            string.Join(", ", cacVaiTro.Distinct().Select(NhanVienUtil.TenVaiTro)));
        ((ClaimsIdentity)taiKhoan.Identity!).AddClaim(new Claim(NhatKyTaiKhoanUtil.ClaimMaPhien, maPhien));
        var thuocTinh = new AuthenticationProperties { IsPersistent = nhoDangNhap };
        if (nhoDangNhap) thuocTinh.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(SoNgayGhiNho);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, taiKhoan, thuocTinh);
        // Lịch sử đăng nhập chỉ ghi ở Nhật ký tài khoản (phiên đăng nhập ở trên); không còn nhật ký truy cập riêng.
        await db.SaveChangesAsync();
        TempData["ThongBao"] = "Đăng nhập thành công. Chào mừng đến với Enkanomiya.";
        // Quay lại đường dẫn nội bộ đã mở trước đó (đã kiểm tra quyền ở trên).
        if (coDuongDanTroVe) return LocalRedirect(duongDanTroVe!);
        // Điều hướng thẳng vào màn hình công việc đầu tiên của đúng vai trò.
        return RedirectToAction(trangChu.Value.Action, trangChu.Value.Controller);
    }
    [Authorize,HttpPost,ValidateAntiForgeryToken]
    // Đăng xuất an toàn và xóa phiên xác thực.
    public async Task<IActionResult> DangXuat()
    {
        // Ghi nhật ký trước khi xóa cookie đăng nhập.
        if(int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out _))
        {
            await NhatKyTaiKhoanUtil.GhiDangXuatAsync(db,User);
            await db.SaveChangesAsync();
        }
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(DangNhap));
    }
    // Vào chức năng không có quyền: không mở trang nào trong hệ thống, chỉ báo "không có quyền"
    // và đưa về màn hình làm việc của chính vai trò đó.
    [AllowAnonymous] public IActionResult KhongCoQuyen()
    {
        if (User.Identity?.IsAuthenticated != true) return RedirectToAction(nameof(DangNhap));
        TempData["Loi"] = "Tài khoản của bạn không có quyền truy cập chức năng này.";
        if (QuyenTruyCapUtil.TrangChu(QuyenTruyCapUtil.VaiTroChinh(User)) is { } trangChu)
            return RedirectToAction(trangChu.Action, trangChu.Controller);
        return View();
    }
    // Hiển thị thông báo lỗi hệ thống.
    [AllowAnonymous] public IActionResult Loi()=>View();

    // ===================== LAB 5 – QUÊN MẬT KHẨU (OTP QUA EMAIL) =====================
    // Bước 1: nhập tên đăng nhập + email trong hồ sơ.
    [AllowAnonymous, HttpGet]
    public IActionResult QuenMatKhau() => View();

    // Bước 1 (gửi): khớp tài khoản thì gửi OTP 6 số qua email. Không khớp vẫn chuyển sang bước 2 với thông báo chung,
    // để người lạ không dò được tài khoản nào có thật (mã nhập vào sẽ luôn sai).
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuenMatKhau(string? tenDangNhap, string? email)
    {
        ModelState.Clear();
        tenDangNhap = (tenDangNhap ?? "").Trim();
        email = (email ?? "").Trim();
        ViewData["TenDangNhap"] = tenDangNhap;
        ViewData["Email"] = email;
        IActionResult BaoLoi(string noiDung) { ModelState.AddModelError("", noiDung); return View(); }
        if (tenDangNhap.Length == 0 || email.Length == 0) return BaoLoi("Hãy nhập tên đăng nhập và email đã khai trong hồ sơ nhân viên.");
        if (!KiemTraUtil.EmailHopLe(email)) return BaoLoi("Email không đúng định dạng.");
        var cauHinh = await EmailUtil.LayCauHinhAsync(db);
        if (!cauHinh.DaThietLap) return BaoLoi("Hệ thống chưa cấu hình email gửi nên chưa cấp lại mật khẩu được. Hãy liên hệ Quản lý.");

        var bayGio = DateTime.Now;
        var nv = await QuenMatKhauUtil.TimNhanVienAsync(db, tenDangNhap, email);
        string token;
        if (nv == null)
        {
            try { NhatKyTaiKhoanUtil.GhiDangNhapSai(db, HttpContext, tenDangNhap, null, "Quên mật khẩu: tên đăng nhập và email không khớp hồ sơ"); await db.SaveChangesAsync(); } catch (Exception) { }
            token = QuenMatKhauUtil.TaoToken();
        }
        else
        {
            if (await QuenMatKhauUtil.KiemTraGioiHanGuiAsync(db, nv.Id, bayGio) is { } loiGioiHan) return BaoLoi(loiGioiHan);
            var (phien, otp) = await QuenMatKhauUtil.TaoPhienAsync(db, nv, HttpContext.Connection.RemoteIpAddress?.ToString(), bayGio);
            var tenNhaHang = (await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync())?.Ten ?? "Nhà hàng Enkanomiya";
            var loiGui = await EmailUtil.GuiAsync(db, baoVe, nv.Email!, $"[{tenNhaHang}] Mã OTP cấp lại mật khẩu: {otp}",
                EmailUtil.ThuOtp(tenNhaHang, nv.HoTen, otp, QuenMatKhauUtil.SoPhutHetHan));
            if (loiGui != null) return BaoLoi(loiGui);
            NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, QuanLyNhaHangMVC.Models.NhatKyTaiKhoan.GuiOtp, nv, null, "Gửi OTP tới " + EmailUtil.CheEmail(nv.Email));
            await db.SaveChangesAsync();
            token = phien.Token;
        }
        TempData["EmailDaChe"] = EmailUtil.CheEmail(email);
        return RedirectToAction(nameof(NhapOtp), new { token });
    }

    // Bước 2: nhập mã OTP.
    [AllowAnonymous, HttpGet]
    public IActionResult NhapOtp(string? token)
    {
        if (string.IsNullOrEmpty(token)) return RedirectToAction(nameof(QuenMatKhau));
        ViewData["Token"] = token;
        ViewData["EmailDaChe"] = TempData["EmailDaChe"];
        return View();
    }

    // Bước 2 (xác nhận): đúng OTP → tạo mật khẩu ngẫu nhiên, lưu bản băm vào CSDL, gửi mật khẩu mới qua email.
    // Gửi email lỗi thì KHÔNG đổi mật khẩu (tránh trường hợp mật khẩu đã đổi mà nhân viên không nhận được).
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapOtp(string? token, string? maOtp)
    {
        ModelState.Clear();
        ViewData["Token"] = token;
        IActionResult BaoLoi(string noiDung) { ModelState.AddModelError("", noiDung); return View(); }
        if (string.IsNullOrEmpty(token)) return RedirectToAction(nameof(QuenMatKhau));
        var bayGio = DateTime.Now;
        var phien = await db.MaXacThucs.FirstOrDefaultAsync(x => x.Token == token);
        ViewData["EmailDaChe"] = phien != null ? EmailUtil.CheEmail(phien.Email) : null;
        switch (QuenMatKhauUtil.KiemTraOtp(phien, maOtp, bayGio))
        {
            case QuenMatKhauUtil.KetQuaOtp.HetHan:
                return BaoLoi("Mã OTP không đúng hoặc đã hết hạn. Hãy yêu cầu mã mới.");
            case QuenMatKhauUtil.KetQuaOtp.BiKhoa:
                await db.SaveChangesAsync();
                ViewData["BiKhoa"] = true;
                return BaoLoi($"Bạn đã nhập sai {QuenMatKhauUtil.SoLanSaiToiDa} lần, mã OTP này đã bị khóa. Hãy yêu cầu mã mới.");
            case QuenMatKhauUtil.KetQuaOtp.Sai:
                await db.SaveChangesAsync();
                return BaoLoi($"Mã OTP không đúng. Bạn còn {QuenMatKhauUtil.SoLanSaiToiDa - phien!.SoLanSai} lần thử.");
        }

        var nv = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == phien!.NhanVienId && x.DangLamViec);
        if (nv == null) return BaoLoi("Tài khoản không còn hoạt động. Hãy liên hệ Quản lý.");
        var matKhauMoi = QuenMatKhauUtil.TaoMatKhauNgauNhien();
        var tenNhaHang = (await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync())?.Ten ?? "Nhà hàng Enkanomiya";
        var loiGui = await EmailUtil.GuiAsync(db, baoVe, phien!.Email, $"[{tenNhaHang}] Mật khẩu mới của tài khoản {nv.TenDangNhap}",
            EmailUtil.ThuMatKhauMoi(tenNhaHang, nv.HoTen, nv.TenDangNhap, matKhauMoi));
        if (loiGui != null) return BaoLoi(loiGui + " Mật khẩu chưa bị thay đổi, bạn có thể thử lại.");
        nv.MatKhauHash = MatKhauService.TaoHash(matKhauMoi);
        // Yên chốt 05/12: không bắt đổi mật khẩu – OTP đúng là đã xác minh chủ email; muốn đổi thì tự vào menu tài khoản › Đổi mật khẩu.
        nv.PhaiDoiMatKhau = false;
        phien.DaDungLuc = bayGio;
        NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, QuanLyNhaHangMVC.Models.NhatKyTaiKhoan.CapLaiMatKhau, nv, null, "Mật khẩu ngẫu nhiên gửi tới " + EmailUtil.CheEmail(phien.Email));
        await db.SaveChangesAsync();
        // Vào thẳng màn hình làm việc của vai trò (không quay lại trang đăng nhập). Tài khoản chưa có vai trò → trang báo đã gửi mật khẩu như cũ.
        if (await DangNhapSauCapLaiAsync(nv) is { } trangChu)
        {
            TempData["ThongBao"] = $"Đã cấp lại mật khẩu và đăng nhập. Mật khẩu mới đã gửi tới {EmailUtil.CheEmail(phien.Email)} – dùng cho lần đăng nhập sau (đổi được ở menu tài khoản › Đổi mật khẩu).";
            return RedirectToAction(trangChu.Action, trangChu.Controller);
        }
        TempData["EmailDaChe"] = EmailUtil.CheEmail(phien.Email);
        return RedirectToAction(nameof(DaCapLaiMatKhau));
    }

    // Đăng nhập ngay sau khi xác minh OTP (cùng cách tạo phiên như DangNhap: vai trò, mã phiên Nhật ký tài khoản; không ghi nhớ đăng nhập).
    // Trả về màn hình làm việc của vai trò chính, hoặc null nếu tài khoản chưa được cấp vai trò.
    private async Task<(string Action, string Controller)?> DangNhapSauCapLaiAsync(QuanLyNhaHangMVC.Models.NhanVien nv)
    {
        var cacVaiTro = await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id).Select(x => x.VaiTro).ToListAsync();
        if (!cacVaiTro.Contains(nv.VaiTro)) cacVaiTro.Add(nv.VaiTro);
        var vaiTroChinh = cacVaiTro.Contains("QuanLy") ? "QuanLy" : nv.VaiTro;
        if (QuyenTruyCapUtil.TrangChu(vaiTroChinh) is not { } trangChu) return null;
        var quyen = new List<Claim> { new(ClaimTypes.NameIdentifier, nv.Id.ToString()), new(ClaimTypes.Name, nv.HoTen), new(ClaimTypes.Role, vaiTroChinh) };
        quyen.AddRange(cacVaiTro.Where(x => x != vaiTroChinh).Distinct().Select(x => new Claim(ClaimTypes.Role, x)));
        var maPhien = NhatKyTaiKhoanUtil.GhiDangNhap(db, HttpContext, nv, false, string.Join(", ", cacVaiTro.Distinct().Select(NhanVienUtil.TenVaiTro)));
        quyen.Add(new Claim(NhatKyTaiKhoanUtil.ClaimMaPhien, maPhien));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(quyen, CookieAuthenticationDefaults.AuthenticationScheme)), new AuthenticationProperties { IsPersistent = false });
        await db.SaveChangesAsync();
        return (trangChu.Action, trangChu.Controller);
    }

    // Bước 3: thông báo đã gửi mật khẩu mới.
    [AllowAnonymous, HttpGet]
    public IActionResult DaCapLaiMatKhau()
    {
        ViewData["EmailDaChe"] = TempData["EmailDaChe"];
        return View();
    }

    // Đổi mật khẩu (Yên chốt 05/12): nhân viên tự đổi bằng popup ở menu tài khoản, không có trang riêng, không ép đổi.
    // Quản lý đổi mật khẩu ở Danh mục › Nhân viên. Trả JSON để popup báo lỗi đúng ô và hiện thông báo góc phải.
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiMatKhau(string? matKhauHienTai, string? matKhauMoi, string? nhapLaiMatKhau)
    {
        IActionResult BaoLoi(string noiDung, string truong) => Json(new { thanhCong = false, thongBao = noiDung, truong });
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return BaoLoi("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.", "");
        var nv = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == id);
        if (nv == null) return BaoLoi("Không tìm thấy tài khoản, vui lòng đăng nhập lại.", "");
        if (string.IsNullOrEmpty(matKhauHienTai) || !MatKhauService.KiemTra(matKhauHienTai, nv.MatKhauHash)) return BaoLoi("Mật khẩu hiện tại không đúng.", "matKhauHienTai");
        if (QuenMatKhauUtil.KiemTraMatKhauMoi(matKhauMoi, nv.TenDangNhap) is { } loi) return BaoLoi(loi, "matKhauMoi");
        if (matKhauMoi != nhapLaiMatKhau) return BaoLoi("Nhập lại mật khẩu mới không khớp.", "nhapLaiMatKhau");
        if (matKhauMoi == matKhauHienTai) return BaoLoi("Mật khẩu mới phải khác mật khẩu hiện tại.", "matKhauMoi");
        nv.MatKhauHash = MatKhauService.TaoHash(matKhauMoi!);
        nv.PhaiDoiMatKhau = false;
        NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, QuanLyNhaHangMVC.Models.NhatKyTaiKhoan.TuDoiMatKhau, nv, nv.Id, null);
        await db.SaveChangesAsync();
        return Json(new { thanhCong = true, thongBao = "Đã đổi mật khẩu thành công. Lần đăng nhập sau dùng mật khẩu mới." });
    }
}
