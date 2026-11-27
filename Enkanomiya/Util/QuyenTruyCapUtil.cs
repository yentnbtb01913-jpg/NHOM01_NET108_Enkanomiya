using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace QuanLyNhaHangMVC.Util;

// Kiểm tra quyền truy cập của tài khoản với một đường dẫn nội bộ, TRƯỚC khi cho vào hệ thống.
// Dùng khi đăng nhập kèm đường dẫn trả về: tài khoản không có quyền với trang đó thì chặn ngay
// ở màn đăng nhập, không tạo phiên đăng nhập.
public static class QuyenTruyCapUtil
{
    // Màn hình làm việc đầu tiên của từng vai trò.
    public static (string Action, string Controller)? TrangChu(string? vaiTro) => vaiTro switch
    {
        "QuanLy" => ("Index", "QuanLy"),
        "LeTan" => ("Index", "LeTan"),
        "PhucVu" => ("Index", "PhucVu"),
        "Bep" => ("Index", "Bep"),
        "ChayBan" => ("Index", "ChayBan"),
        "ThuNgan" => ("Index", "ThuNgan"),
        _ => null
    };

    // Vai trò chính của người đang đăng nhập: Quản lý nếu có, không thì vai trò đầu tiên trong cookie.
    public static string? VaiTroChinh(ClaimsPrincipal user) =>
        user.IsInRole("QuanLy") ? "QuanLy" : user.FindFirst(ClaimTypes.Role)?.Value;

    // Tài khoản (chưa đăng nhập) có được mở đường dẫn nội bộ này không.
    // Đường dẫn theo mẫu {controller=Khach}/{action=Index}/{id?}; không tìm thấy trang thì coi như được phép
    // (trang không tồn tại sẽ báo lỗi riêng).
    public static async Task<bool> CoQuyenAsync(HttpContext ctx, ClaimsPrincipal taiKhoan, string duongDan)
    {
        var phan = duongDan.Split('?', '#')[0].Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var controller = phan.Length > 0 ? phan[0] : "Khach";
        var action = phan.Length > 1 ? phan[1] : "Index";

        var dsAction = ctx.RequestServices.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Where(x => string.Equals(x.ControllerName, controller, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(x.ActionName, action, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (dsAction.Count == 0) return true;

        var nhaCungCap = ctx.RequestServices.GetRequiredService<IAuthorizationPolicyProvider>();
        var dichVu = ctx.RequestServices.GetRequiredService<IAuthorizationService>();
        foreach (var a in dsAction)
        {
            // Trang cho phép ẩn danh thì ai cũng vào được.
            if (a.EndpointMetadata.OfType<IAllowAnonymous>().Any()) return true;
            var duLieuQuyen = a.EndpointMetadata.OfType<IAuthorizeData>().ToList();
            if (duLieuQuyen.Count == 0) return true;
            var chinhSach = await AuthorizationPolicy.CombineAsync(nhaCungCap, duLieuQuyen);
            if (chinhSach == null || (await dichVu.AuthorizeAsync(taiKhoan, null, chinhSach)).Succeeded) return true;
        }
        return false;
    }
}
