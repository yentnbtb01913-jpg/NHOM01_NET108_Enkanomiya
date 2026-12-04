using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="Bep,QuanLy")]
public class BepController(NhaHangDbContext db):CoSoController
{
    // Màn hình Chế biến: món chờ làm gộp theo món, sắp theo thời gian gọi (gọi trước làm trước),
    // hàng thẻ bàn ở dưới để xem riêng món của từng bàn.
    public async Task<IActionResult> Index(string? khu,string? tim)
    {
        var q=db.ChiTietDons.Include(x=>x.MonAn).Include(x=>x.DonHang).ThenInclude(x=>x.BanAn).ThenInclude(x=>x!.KhuVucLienKet).Where(x=>x.TrangThai=="Chờ chế biến"||x.TrangThai=="Đang chế biến");
        if(!string.IsNullOrEmpty(khu))q=q.Where(x=>x.MonAn.KhuCheBien==khu);
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.MonAn.Ten.Contains(tim)||x.DonHang.Ma.Contains(tim));
        ViewBag.HetMon=await db.MonAns.Where(x=>x.HetMon).OrderBy(x=>x.Ten).ToListAsync();
        // Danh sách món đang bán để Bếp báo hết / báo còn trong popup Món hết.
        ViewBag.TatCaMon=await db.MonAns.Where(x=>x.DangBan&&!x.NgungBan&&!x.KhongHienThiTrenThucDon).OrderBy(x=>x.KhuCheBien).ThenBy(x=>x.Ten).ToListAsync();
        ViewBag.Khu=khu;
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
    // Bấm chuông "Xong": các dòng món chọn (chờ hoặc đang chế biến) chuyển sang Đã xong
    // và hiện ngay trên màn hình Chạy bàn / Trả món của Phục vụ.
    public async Task<IActionResult> HoanThanhNhieu(List<int>? ids)
    {
        var danhSachId=ids??[];
        var cacDong=await db.ChiTietDons.Where(x=>danhSachId.Contains(x.Id)&&(x.TrangThai=="Chờ chế biến"||x.TrangThai=="Đang chế biến")).ToListAsync();
        if(cacDong.Count==0)
        {
            TempData["Loi"]="Món đã được xử lý hoặc không còn chờ chế biến.";
            return RedirectToAction(nameof(Index));
        }
        var luc=DateTime.Now;
        foreach(var d in cacDong){d.TrangThai="Đã xong";d.HoanThanhLuc=luc;}
        await db.SaveChangesAsync();
        return QuayLai($"Đã xong {cacDong.Sum(x=>x.SoLuong)} phần. Chạy bàn đã nhận thông báo mang món ra.");
    }
    [HttpGet]
    // Dấu vân tay hàng chờ để màn hình Bếp tự tải lại khi có món mới hoặc món đổi trạng thái.
    public async Task<IActionResult> TrangThai()
    {
        var cho=await db.ChiTietDons.Where(x=>x.TrangThai=="Chờ chế biến"||x.TrangThai=="Đang chế biến").OrderBy(x=>x.Id).Select(x=>x.Id+":"+x.SoLuong).ToListAsync();
        var het=await db.MonAns.Where(x=>x.HetMon).OrderBy(x=>x.Id).Select(x=>x.Id).ToListAsync();
        return Json(new{vanTay=string.Join(",",cho)+"|"+string.Join(",",het)});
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
