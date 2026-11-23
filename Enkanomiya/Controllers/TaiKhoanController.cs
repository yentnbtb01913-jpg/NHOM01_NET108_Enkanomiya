using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Services;
namespace QuanLyNhaHangMVC.Controllers;
public class TaiKhoanController(NhaHangDbContext db):Controller
{
    // Xác thực tài khoản và tạo cookie phân quyền.
    [AllowAnonymous, HttpGet]
    public IActionResult DangNhap([FromQuery(Name = "ReturnUrl")] string? duongDanTroVe)
    {
        ViewData["DuongDanTroVe"] = duongDanTroVe;
        return View();
    }
    [AllowAnonymous,HttpPost,ValidateAntiForgeryToken]
    // Xác thực tài khoản và tạo cookie phân quyền.
    public async Task<IActionResult> DangNhap(string tenDangNhap, string matKhau, string? duongDanTroVe)
    {
        var nv=await db.NhanViens.FirstOrDefaultAsync(x=>x.TenDangNhap==tenDangNhap && x.DangLamViec);
        if(nv==null || !MatKhauService.KiemTra(matKhau,nv.MatKhauHash)){
            ModelState.AddModelError("","Tên đăng nhập hoặc mật khẩu không đúng.");return View();
        }
        // Đọc nhiều vai trò từ bảng trung gian, nhưng vẫn hỗ trợ tài khoản demo cũ.
        var cacVaiTro = await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id)
            .Select(x => x.VaiTro).ToListAsync();
        if (!cacVaiTro.Contains(nv.VaiTro)) cacVaiTro.Add(nv.VaiTro);
        var vaiTroChinh = cacVaiTro.Contains("QuanLy") ? "QuanLy" : nv.VaiTro;
        var danhSachQuyen = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, nv.Id.ToString()),
            new Claim(ClaimTypes.Name, nv.HoTen)
        };
        danhSachQuyen.Add(new Claim(ClaimTypes.Role, vaiTroChinh));
        foreach (var quyen in cacVaiTro.Where(x => x != vaiTroChinh).Distinct())
            danhSachQuyen.Add(new Claim(ClaimTypes.Role, quyen));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(danhSachQuyen, CookieAuthenticationDefaults.AuthenticationScheme)));
        // Ghi nhật ký truy cập (Thu ngân xem ở menu "Nhật ký truy cập").
        QuanLyNhaHangMVC.Util.KhoUtil.GhiNhatKy(db, nv.Id, "DangNhap", "Đăng nhập hệ thống");
        await db.SaveChangesAsync();
        TempData["ThongBao"] = "Đăng nhập thành công. Chào mừng đến với Enkanomiya.";
        // Quay lại đường dẫn nội bộ khách đã mở trước đó khi đường dẫn an toàn và cùng hệ thống.
        if (Url.IsLocalUrl(duongDanTroVe)) return LocalRedirect(duongDanTroVe);
        // Điều hướng thẳng vào màn hình công việc đầu tiên của đúng vai trò.
        return vaiTroChinh switch
        {
            "QuanLy" => RedirectToAction("Index", "QuanLy"),
            "LeTan" => RedirectToAction("Index", "LeTan"),
            "PhucVu" => RedirectToAction("Index", "PhucVu"),
            "Bep" => RedirectToAction("Index", "Bep"),
            "ChayBan" => RedirectToAction("Index", "ChayBan"),
            "ThuNgan" => RedirectToAction("Index", "ThuNgan"),
            _ => RedirectToAction(nameof(DangNhap))
        };
    }
    [Authorize,HttpPost,ValidateAntiForgeryToken]
    // Đăng xuất an toàn và xóa phiên xác thực.
    public async Task<IActionResult> DangXuat()
    {
        // Ghi nhật ký trước khi xóa cookie đăng nhập.
        if(int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var nhanVienId))
        {
            QuanLyNhaHangMVC.Util.KhoUtil.GhiNhatKy(db,nhanVienId,"DangXuat","Đăng xuất hệ thống");
            await db.SaveChangesAsync();
        }
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(DangNhap));
    }
    // Thông báo từ chối khi vai trò không có quyền truy cập.
    [AllowAnonymous] public IActionResult KhongCoQuyen()=>View();
    // Hiển thị thông báo lỗi hệ thống.
    [AllowAnonymous] public IActionResult Loi()=>View();
}
