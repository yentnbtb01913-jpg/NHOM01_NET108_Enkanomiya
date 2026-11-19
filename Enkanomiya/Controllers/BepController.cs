using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="Bep,QuanLy")]
public class BepController(NhaHangDbContext db):CoSoController
{
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public async Task<IActionResult> Index(string? khu,string? tim)
    {
        var q=db.ChiTietDons.Include(x=>x.MonAn).Include(x=>x.DonHang).ThenInclude(x=>x.BanAn).Where(x=>x.TrangThai=="Chờ chế biến"||x.TrangThai=="Đang chế biến");
        if(!string.IsNullOrEmpty(khu))q=q.Where(x=>x.MonAn.KhuCheBien==khu);
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.MonAn.Ten.Contains(tim)||x.DonHang.Ma.Contains(tim));
        ViewBag.HetMon=await db.MonAns.Where(x=>x.HetMon).OrderBy(x=>x.Ten).ToListAsync();
        var danhSach=await q.OrderBy(x=>x.GuiBepLuc).ToListAsync();
        ViewBag.TongHop=danhSach.GroupBy(x=>x.MonAn.Ten).OrderByDescending(x=>x.Sum(d=>d.SoLuong)).ToDictionary(x=>x.Key,x=>x.Sum(d=>d.SoLuong));
        return View(danhSach);
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> CheBien(int id)
    {
        var d=await db.ChiTietDons.Include(x=>x.MonAn).FirstOrDefaultAsync(x=>x.Id==id);if(d==null)return NotFound();
        if(d.MonAn.HetMon||d.TrangThai!="Chờ chế biến")return BadRequest("Món đã báo hết hoặc không còn chờ.");
        d.TrangThai="Đang chế biến";await db.SaveChangesAsync();return QuayLai("Đã nhận chế biến.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Xác nhận món đã chế biến xong.
    public async Task<IActionResult> HoanThanh(int id)
    {
        var d=await db.ChiTietDons.FindAsync(id);if(d==null)return NotFound();if(d.TrangThai!="Đang chế biến")return BadRequest();
        d.TrangThai="Đã xong";
        d.HoanThanhLuc=DateTime.Now;
        await db.SaveChangesAsync();
        return QuayLai("Đã thông báo món xong cho chạy bàn và phục vụ.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận thông báo món hết nguyên liệu.
    public async Task<IActionResult> BaoHet(int monId)
    {
        var mon=await db.MonAns.FindAsync(monId);
        if(mon==null)return NotFound();
        mon.HetMon=true;
        await db.SaveChangesAsync();
        return QuayLai("Đã báo hết món.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Cập nhật thông tin món đã có nguyên liệu.
    public async Task<IActionResult> BaoCon(int monId)
    {
        var mon=await db.MonAns.FindAsync(monId);
        if(mon==null)return NotFound();
        mon.HetMon=false;
        await db.SaveChangesAsync();
        return QuayLai("Đã báo còn món.");
    }
}
