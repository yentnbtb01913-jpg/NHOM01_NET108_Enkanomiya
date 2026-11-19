using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="LeTan,QuanLy")]
public class LeTanController(NhaHangDbContext db):CoSoController
{
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public async Task<IActionResult> Index(string? trangThai,string? tim)
    {
        var q=db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn).Include(x=>x.ChiTietMon).ThenInclude(x=>x.MonAn).AsQueryable();
        if(!string.IsNullOrEmpty(trangThai))q=q.Where(x=>x.TrangThai==trangThai);
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.KhachHang!=null && (x.KhachHang.Ten.Contains(tim)||(x.KhachHang.DienThoai??"").Contains(tim)));
        ViewBag.BanAns=await db.BanAns.OrderBy(x=>x.Tang).ThenBy(x=>x.SoBan).ToListAsync();
        ViewBag.MonAns=await db.MonAns.Where(x=>x.DangBan).OrderBy(x=>x.Ten).ToListAsync();
        return View(await q.OrderBy(x=>x.GioDen).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Tạo mới nghiệp vụ theo dữ liệu đầu vào đã kiểm tra.
    public async Task<IActionResult> Tao(string khach,string sdt,DateTime gioDen,int soNguoi,int? banId,string? yeuCau,string? monDatTruoc)
    {
        if(string.IsNullOrWhiteSpace(khach)||string.IsNullOrWhiteSpace(sdt)||soNguoi<1)
        {
            TempData["Loi"]="Thiếu tên, số điện thoại hoặc số khách không hợp lệ.";
            return RedirectToAction("Index");
        }
        var person=await db.KhachHangs.FirstOrDefaultAsync(x=>x.DienThoai==sdt);
        if(person==null){person=new KhachHang{Ten=khach.Trim(),DienThoai=sdt.Trim()};db.KhachHangs.Add(person);await db.SaveChangesAsync();}
        if(banId.HasValue && await db.DatChos.AnyAsync(x=>x.BanAnId==banId && x.GioDen.Date==gioDen.Date && Math.Abs(EF.Functions.DateDiffMinute(x.GioDen,gioDen))<120 && x.TrangThai!="Đã hủy" && x.TrangThai!="Đã nhận bàn"))
        {
            TempData["Loi"]="Bàn đã được giữ trong khung giờ này.";
            return RedirectToAction("Index");
        }
        db.DatChos.Add(new DatCho
        {
            KhachHangId=person.Id,GioDen=gioDen,SoNguoi=soNguoi,BanAnId=banId,YeuCau=yeuCau??"",MonDatTruoc=monDatTruoc??"",TrangThai=banId.HasValue?"Đã xếp bàn":"Chờ xếp bàn"
        }
        );
        await db.SaveChangesAsync(); return QuayLai("Đã ghi nhận đặt chỗ.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Đổi bàn được gán cho khách đặt chỗ.
    public async Task<IActionResult> DoiBan(int id,int banId)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null||dat.TrangThai=="Đã hủy")return NotFound();
        dat.BanAnId=banId;
        dat.TrangThai="Đã xếp bàn";
        await db.SaveChangesAsync();
        return QuayLai("Đã xếp bàn.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Cập nhật thông tin hiện tại và lưu vào database.
    public async Task<IActionResult> Sua(int id,DateTime gioDen,int soNguoi,string? yeuCau)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        dat.GioDen=gioDen;
        dat.SoNguoi=Math.Max(1,soNguoi);
        dat.YeuCau=yeuCau??"";
        await db.SaveChangesAsync();
        return QuayLai("Đã cập nhật đặt chỗ.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Bổ sung món đặt trước cho phiếu đặt chỗ.
    public async Task<IActionResult> ThemMonDatTruoc(int id,int monId,int soLuong)
    {
        var dat=await db.DatChos.Include(x=>x.ChiTietMon).FirstOrDefaultAsync(x=>x.Id==id);
        var mon=await db.MonAns.FindAsync(monId);
        if(dat==null||mon==null)return NotFound();
        if(dat.DaGuiBep||dat.TrangThai=="Đã hủy"||mon.HetMon||soLuong<1)return BadRequest("Không thể thêm món đặt trước.");
        var old=dat.ChiTietMon.FirstOrDefault(x=>x.MonAnId==monId);
        if(old==null)db.ChiTietDatChos.Add(new ChiTietDatCho{DatChoId=id,MonAnId=monId,SoLuong=soLuong});else old.SoLuong+=soLuong;
        await db.SaveChangesAsync();return QuayLai("Đã thêm món khách đặt trước.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Chỉ gửi món chưa gửi đến khu chế biến liên quan.
    public async Task<IActionResult> GuiBep(int id)
    {
        var dat=await db.DatChos.Include(x=>x.ChiTietMon).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.DaGuiBep||dat.TrangThai=="Đã hủy"||!dat.BanAnId.HasValue||!dat.ChiTietMon.Any())return BadRequest("Cần xếp bàn, chọn món và chưa gửi bếp.");
        var order=await db.DonHangs.FirstOrDefaultAsync(x=>x.DatChoId==id);
        if(order==null)
        {
            order=new DonHang
            {
                Ma=$"DC{DateTime.Now:MMddHHmmss}{id}",DatChoId=id,KhachHangId=dat.KhachHangId,BanAnId=dat.BanAnId,SoNguoi=dat.SoNguoi,NhanVienId=NhanVienId
            }
            ;
            db.DonHangs.Add(order);
            await db.SaveChangesAsync();
        }
        foreach(var x in dat.ChiTietMon)
        {
            var mon=await db.MonAns.FindAsync(x.MonAnId);
            if(mon==null)continue;
            db.ChiTietDons.Add(new ChiTietDon
            {
                DonHangId=order.Id,MonAnId=x.MonAnId,SoLuong=x.SoLuong,DonGia=mon.Gia,TrangThai="Chờ chế biến",GuiBepLuc=DateTime.Now
            }
            );
        }
        dat.DaGuiBep=true;await db.SaveChangesAsync();return QuayLai("Đã gửi món đặt trước vào hàng chờ chế biến của Bếp/Bar.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận khách đến và tiếp nhận bàn đã đặt.
    public async Task<IActionResult> NhanBan(int id)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        if(!dat.BanAnId.HasValue)
        {
            TempData["Loi"]="Cần xếp bàn trước.";
            return RedirectToAction("Index");
        }
        dat.TrangThai="Đã nhận bàn";
        if(!await db.DonHangs.AnyAsync(x=>x.DatChoId==id))
        {
            var order=new DonHang
            {
                Ma=$"DC{DateTime.Now:HHmmss}{id}",DatChoId=id,KhachHangId=dat.KhachHangId,BanAnId=dat.BanAnId,SoNguoi=dat.SoNguoi,NhanVienId=NhanVienId,TrangThai="Đang phục vụ"
            }
            ;
            db.DonHangs.Add(order);
        }
        await db.SaveChangesAsync();return QuayLai("Đã xác nhận khách nhận bàn; order đã tạo.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Hủy nghiệp vụ theo điều kiện và lưu lý do nếu cần.
    public async Task<IActionResult> Huy(int id)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        dat.TrangThai="Đã hủy";
        await db.SaveChangesAsync();
        return QuayLai("Đã hủy đặt chỗ.");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận số tiền đặt cọc theo phiếu đặt chỗ.
    public async Task<IActionResult> DatCoc(int id,decimal soTien)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        if(soTien<=0)return BadRequest();
        dat.TienCoc+=soTien;
        db.ThuTiens.Add(new ThuTien
        {
            KhachHangId=dat.KhachHangId,Loai="Đặt cọc",SoTien=soTien,TienKhachDua=soTien
        }
        );
        await db.SaveChangesAsync();
        return QuayLai("Đã ghi nhận tiền đặt cọc.");
    }
}
