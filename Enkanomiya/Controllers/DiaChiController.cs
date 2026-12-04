using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục địa chỉ hành chính 2 cấp cho ô chọn địa chỉ dùng chung (EnkaDiaChi): Tỉnh/Thành phố → Phường/Xã.
// Chỉ đọc, mọi nhân viên đã đăng nhập đều dùng được (phiếu chi, hồ sơ nhân viên...).
[Authorize]
public class DiaChiController(NhaHangDbContext db) : CoSoController
{
    private static readonly StringComparer SoSanhVi = StringComparer.Create(new System.Globalization.CultureInfo("vi-VN"), true);
    // Xếp theo tên riêng, bỏ phần loại ở đầu ("Thành phố", "Tỉnh", "Phường", "Xã", "Đặc khu").
    private static string TenRieng(string ten, string loai) =>
        loai.Length > 0 && ten.StartsWith(loai, StringComparison.OrdinalIgnoreCase) ? ten[loai.Length..].Trim()
        : System.Text.RegularExpressions.Regex.Replace(ten, @"^(Thành phố|Tỉnh|Phường|Xã|Đặc khu)\s+", "");

    [HttpGet]
    public async Task<IActionResult> Tinh()
    {
        var ds = await db.TinhThanhs.AsNoTracking().Where(x => x.DangDung).Select(x => new { ma = x.Id, ten = x.Ten, loai = x.Loai }).ToListAsync();
        return Json(ds.OrderBy(x => TenRieng(x.ten, x.loai), SoSanhVi));
    }

    // Phường/Xã của một tỉnh (kèm đơn vị đã ngừng dùng nếu đang được chọn sẵn, để hồ sơ cũ vẫn hiện đúng tên).
    [HttpGet]
    public async Task<IActionResult> PhuongXa(int tinh, int? giu)
    {
        if (tinh <= 0) return Json(Array.Empty<object>());
        var ds = await db.PhuongXas.AsNoTracking().Where(x => x.TinhThanhId == tinh && (x.DangDung || x.Id == giu))
            .Select(x => new { ma = x.Id, ten = x.Ten, loai = x.Loai, dangDung = x.DangDung }).ToListAsync();
        return Json(ds.OrderBy(x => TenRieng(x.ten, x.loai), SoSanhVi));
    }
}
