using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Sửa lỗi 06/12: vai trò được lưu trong cookie lúc đăng nhập, phiên tự gia hạn khi còn thao tác.
// Trước đây Quản lý cho nghỉ việc / đổi vai trò / đặt lại mật khẩu thì người đang đăng nhập vẫn dùng quyền cũ.
// Nay mỗi yêu cầu đều đối chiếu lại với CSDL; không còn khớp thì đăng xuất ngay và báo lý do ở trang đăng nhập.
// Thay đổi do chính người đó làm (tự đổi mật khẩu, Quản lý tự thêm vai trò cho mình) thì không đăng xuất.
public static class KiemTraPhienUtil
{
    // Gắn vào cookie đăng nhập (gọi trong ChuongTrinh.cs, không sửa khối AddCookie).
    public static void DangKy(IServiceCollection dichVu) =>
        dichVu.PostConfigure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme,
            tuyChon => tuyChon.Events.OnValidatePrincipal = KiemTraAsync);

    public static async Task KiemTraAsync(CookieValidatePrincipalContext nguCanh)
    {
        var user = nguCanh.Principal;
        if (user?.Identity?.IsAuthenticated != true || !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return;
        var http = nguCanh.HttpContext;
        var db = http.RequestServices.GetRequiredService<NhaHangDbContext>();

        var nv = await db.NhanViens.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.VaiTro, x.DangLamViec }).FirstOrDefaultAsync();
        if (nv == null) { await DangXuatAsync(nguCanh, db, "Tài khoản không còn tồn tại.", "Bị đăng xuất (đã xóa)"); return; }
        if (!nv.DangLamViec) { await DangXuatAsync(nguCanh, db, "Tài khoản đã được chuyển sang Ngừng làm việc.", "Bị đăng xuất (ngừng làm việc)"); return; }

        // Vai trò: cookie phải đúng bằng vai trò trong CSDL (cách tính giống lúc đăng nhập).
        var vaiTroCsdl = await db.NhanVienVaiTros.AsNoTracking().Where(x => x.NhanVienId == id).Select(x => x.VaiTro).ToListAsync();
        if (!vaiTroCsdl.Contains(nv.VaiTro)) vaiTroCsdl.Add(nv.VaiTro);
        if (!user.FindAll(ClaimTypes.Role).Select(x => x.Value).ToHashSet().SetEquals(vaiTroCsdl))
        {
            var nguoiDoi = await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.NhanVienId == id && x.SuKien == NhatKyTaiKhoan.DoiVaiTro)
                .OrderByDescending(x => x.Id).Select(x => x.NguoiThucHienId).FirstOrDefaultAsync();
            if (nguoiDoi == id) { CapLaiVaiTro(nguCanh, user, vaiTroCsdl, nv.VaiTro); return; }
            await DangXuatAsync(nguCanh, db, "Vai trò của tài khoản vừa được Quản lý thay đổi.", "Bị đăng xuất (đổi vai trò)");
            return;
        }

        // Mật khẩu: Quản lý đặt lại hoặc cấp lại qua OTP sau lúc phiên này đăng nhập thì phiên cũ hết hiệu lực.
        var maPhien = user.FindFirstValue(NhatKyTaiKhoanUtil.ClaimMaPhien);
        if (string.IsNullOrEmpty(maPhien)) return;
        var batDau = await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.MaPhien == maPhien && x.SuKien == NhatKyTaiKhoan.DangNhap)
            .Select(x => (DateTime?)x.ThoiGian).FirstOrDefaultAsync();
        if (batDau != null && await db.NhatKyTaiKhoans.AsNoTracking().AnyAsync(x => x.NhanVienId == id && x.ThoiGian > batDau && x.NguoiThucHienId != id
                && (x.SuKien == NhatKyTaiKhoan.DoiMatKhau || x.SuKien == NhatKyTaiKhoan.CapLaiMatKhau)))
            await DangXuatAsync(nguCanh, db, "Mật khẩu của tài khoản vừa được đặt lại.", "Bị đăng xuất (đổi mật khẩu)");
    }

    // Người dùng tự đổi vai trò của chính mình: cấp lại cookie với vai trò mới, không đăng xuất.
    private static void CapLaiVaiTro(CookieValidatePrincipalContext nguCanh, ClaimsPrincipal user, List<string> vaiTro, string vaiTroMacDinh)
    {
        var chinh = vaiTro.Contains("QuanLy") ? "QuanLy" : vaiTroMacDinh;
        var cacClaim = user.Claims.Where(x => x.Type != ClaimTypes.Role).ToList();
        cacClaim.Add(new Claim(ClaimTypes.Role, chinh));
        cacClaim.AddRange(vaiTro.Where(x => x != chinh).Distinct().Select(x => new Claim(ClaimTypes.Role, x)));
        nguCanh.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(cacClaim, CookieAuthenticationDefaults.AuthenticationScheme)));
        nguCanh.ShouldRenew = true;
    }

    private static async Task DangXuatAsync(CookieValidatePrincipalContext nguCanh, NhaHangDbContext db, string lyDo, string cachKetThuc)
    {
        var http = nguCanh.HttpContext;
        var maPhien = nguCanh.Principal?.FindFirstValue(NhatKyTaiKhoanUtil.ClaimMaPhien);
        nguCanh.RejectPrincipal();
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        // Đóng phiên trong Nhật ký tài khoản với lý do bị đăng xuất.
        if (!string.IsNullOrEmpty(maPhien))
        {
            var phien = await db.NhatKyTaiKhoans.FirstOrDefaultAsync(x => x.MaPhien == maPhien && x.SuKien == NhatKyTaiKhoan.DangNhap && x.KetThucLuc == null);
            if (phien != null)
            {
                phien.KetThucLuc = DateTime.Now; phien.HoatDongCuoi = phien.KetThucLuc; phien.CachKetThuc = cachKetThuc;
                try { await db.SaveChangesAsync(); } catch (Exception) { } // không lưu được nhật ký thì vẫn đăng xuất
            }
        }
        // Thông báo góc phải ở trang đăng nhập.
        var tamThoi = http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);
        tamThoi["Loi"] = $"Bạn đã bị đăng xuất: {lyDo} Hãy đăng nhập lại.";
        tamThoi.Save();
    }
}
