using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Services;
using QuanLyNhaHangMVC.Util;
namespace QuanLyNhaHangMVC.Controllers;
public class TaiKhoanController(NhaHangDbContext db):Controller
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
        var nv=await db.NhanViens.FirstOrDefaultAsync(x=>x.TenDangNhap==tenDangNhap && x.DangLamViec);
        if(nv==null || !MatKhauService.KiemTra(matKhau,nv.MatKhauHash)) return BaoLoi("Tên đăng nhập hoặc mật khẩu không đúng.");

        // Đọc nhiều vai trò từ bảng trung gian, nhưng vẫn hỗ trợ tài khoản demo cũ.
        var cacVaiTro = await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id)
            .Select(x => x.VaiTro).ToListAsync();
        if (!cacVaiTro.Contains(nv.VaiTro)) cacVaiTro.Add(nv.VaiTro);
        var vaiTroChinh = cacVaiTro.Contains("QuanLy") ? "QuanLy" : nv.VaiTro;
        var trangChu = QuyenTruyCapUtil.TrangChu(vaiTroChinh);
        if (trangChu == null) return BaoLoi("Tài khoản chưa được cấp vai trò sử dụng hệ thống. Hãy liên hệ Quản lý.");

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
            return BaoLoi("Tài khoản này không có quyền truy cập chức năng bạn vừa mở. Hãy đăng nhập bằng tài khoản có quyền.");

        // Ghi nhớ đăng nhập: cookie còn sau khi đóng trình duyệt trong số ngày quy định;
        // không tick thì cookie mất khi đóng trình duyệt.
        var thuocTinh = new AuthenticationProperties { IsPersistent = nhoDangNhap };
        if (nhoDangNhap) thuocTinh.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(SoNgayGhiNho);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, taiKhoan, thuocTinh);
        // Ghi nhật ký truy cập (Thu ngân xem ở menu "Nhật ký truy cập").
        KhoUtil.GhiNhatKy(db, nv.Id, "DangNhap", "Đăng nhập hệ thống");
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
        if(int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var nhanVienId))
        {
            KhoUtil.GhiNhatKy(db,nhanVienId,"DangXuat","Đăng xuất hệ thống");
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
}
