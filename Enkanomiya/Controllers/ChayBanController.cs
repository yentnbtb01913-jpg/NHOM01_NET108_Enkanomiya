using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="ChayBan,QuanLy,PhucVu")]
public class ChayBanController(NhaHangDbContext db):CoSoController
{
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public IActionResult Index()=>View();
    [HttpGet]
    // Trả dữ liệu món hoàn thành để màn hình TV cập nhật.
    public async Task<IActionResult> DanhSach()
    {
        var rows=await db.ChiTietDons.AsNoTracking().Include(x=>x.MonAn).Include(x=>x.DonHang).ThenInclude(x=>x.BanAn)
        .Where(x=>x.TrangThai=="Đã xong" && x.SoLuong>x.DaTra)
        .OrderBy(x=>x.HoanThanhLuc).Select(x=>new{
            id=x.Id,ten=x.MonAn.Ten,soLuong=x.SoLuong-x.DaTra,ban=x.DonHang.MangVe?"Mang về":x.DonHang.BanAn!=null?$"Bàn {x.DonHang.BanAn.SoBan} - Tầng {x.DonHang.BanAn.Tang}":"Chưa xếp bàn",
            luc=x.HoanThanhLuc,don=x.DonHang.Ma
        }).ToListAsync();
        return Json(rows);
    }
}
