using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Lab 5 – Đăng nhập bằng mật khẩu được cấp lại qua email thì phải đổi mật khẩu trước khi dùng chức năng khác.
// Cookie đăng nhập mang claim PhaiDoiMatKhau; bộ lọc chặn mọi trang (trừ Đổi mật khẩu, Đăng xuất) và chuyển về trang Đổi mật khẩu.
public sealed class BatDoiMatKhauFilter : IActionFilter
{
    private static readonly string[] ChoPhep = ["DoiMatKhau", "DangXuat", "DangNhap", "Loi"];

    public void OnActionExecuting(ActionExecutingContext nguCanh)
    {
        var nguoiDung = nguCanh.HttpContext.User;
        if (nguoiDung.Identity?.IsAuthenticated != true || !nguoiDung.HasClaim(QuenMatKhauUtil.ClaimPhaiDoiMatKhau, "1")) return;
        var controller = nguCanh.RouteData.Values["controller"]?.ToString();
        var action = nguCanh.RouteData.Values["action"]?.ToString();
        if (controller == "TaiKhoan" && ChoPhep.Contains(action)) return;
        var laAjax = nguCanh.HttpContext.Request.Headers.XRequestedWith == "XMLHttpRequest"
            || nguCanh.HttpContext.Request.Headers.Accept.ToString().Contains("application/json");
        nguCanh.Result = laAjax
            ? new JsonResult(new { thanhCong = false, thongBao = "Bạn cần đổi mật khẩu trước khi tiếp tục." }) { StatusCode = 403 }
            : new RedirectToActionResult("DoiMatKhau", "TaiKhoan", null);
    }

    public void OnActionExecuted(ActionExecutedContext nguCanh) { }
}
