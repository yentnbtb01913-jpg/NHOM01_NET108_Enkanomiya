using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Website công khai: khách xem thực đơn và gửi hội thoại đến Lễ tân.
[AllowAnonymous]
public class KhachController(NhaHangDbContext db, IWebHostEnvironment moiTruongWeb) : Controller
{
    // Đọc thông tin công khai; không gửi dữ liệu nhân viên hoặc chi phí ra ngoài.
    [HttpGet]
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public async Task<IActionResult> Index()
    {
        ViewBag.NhaHang = await db.CauHinhNhaHangs.FindAsync(1) ?? new CauHinhNhaHang();
        return View();
    }

    // Hiển thị thực đơn công khai: món Quản lý đã tick lên web (đang bán, chưa hết), gom theo nhóm đã bật trên web.
    // Chỉ đọc dữ liệu; cấu hình nhà hàng dùng cho khối đặt bàn và thông tin liên hệ cuối trang.
    [HttpGet]
    public async Task<IActionResult> ThucDon()
    {
        // Nhóm, món, lời mở đầu theo Thiết lập hệ thống › Website khách hàng › Trang thực đơn.
        var thucDon = await QuanLyNhaHangMVC.Util.Website.WebsiteUtil.LayThucDonAsync(db, moiTruongWeb.WebRootPath);
        ViewBag.NhaHang = await db.CauHinhNhaHangs.FindAsync(1) ?? new CauHinhNhaHang();
        return View(thucDon);
    }

    // Hiển thị trang "Về chúng tôi"; chỉ đọc cấu hình nhà hàng để in địa chỉ, giờ mở cửa, liên hệ ở chân trang.
    [HttpGet]
    public async Task<IActionResult> VeChungToi()
    {
        var nhaHang = await db.CauHinhNhaHangs.FindAsync(1) ?? new CauHinhNhaHang();
        return View(nhaHang);
    }

    // Hiển thị trang đặt chỗ riêng; khách không phải nhập biểu mẫu trong popup trang chủ.
    [HttpGet]
    public async Task<IActionResult> DatCho()
    {
        var nhaHang = await db.CauHinhNhaHangs.FindAsync(1) ?? new CauHinhNhaHang();
        return View(nhaHang);
    }

    // Ghi nhận yêu cầu đặt bàn công khai để Lễ tân kiểm tra bàn trống và liên hệ xác nhận.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatBan(string hoTen, string email, string dienThoai,
        DateOnly ngayDen, TimeOnly gioDen, int soNguoi, string? yeuCau)
    {
        hoTen = KiemTraUtil.ChuanHoa(hoTen, 100);
        email = KiemTraUtil.ChuanHoa(email, 100);
        dienThoai = KiemTraUtil.ChuanHoa(dienThoai, 25);
        yeuCau = KiemTraUtil.ChuanHoa(yeuCau, 1000);
        var thoiGianDen = ngayDen.ToDateTime(gioDen);

        if (hoTen.Length < 2 || email.Length == 0 || !KiemTraUtil.EmailHopLe(email) ||
            !KiemTraUtil.DienThoaiHopLe(dienThoai, true) || soNguoi is < 1 or > 50 ||
            thoiGianDen < DateTime.Now.AddMinutes(30))
        {
            this.BaoLoi("Vui lòng nhập họ tên, email, số điện thoại, thời gian đặt trước ít nhất 30 phút và số khách hợp lệ.");
            return RedirectToAction(nameof(DatCho));
        }

        var khachHang = await db.KhachHangs.FirstOrDefaultAsync(x => x.DienThoai == dienThoai);
        if (khachHang == null)
        {
            khachHang = new KhachHang { Ten = hoTen, DienThoai = dienThoai, Email = email };
            await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.GanMaNeuThieuAsync(db, khachHang);
            db.KhachHangs.Add(khachHang);
        }
        else
        {
            khachHang.Ten = hoTen;
            khachHang.Email = email;
        }

        db.DatChos.Add(new DatCho
        {
            KhachHang = khachHang,
            GioDen = thoiGianDen,
            SoNguoi = soNguoi,
            // Đánh dấu nguồn để tab "Chờ xếp bàn" của Lễ tân phân biệt đơn từ website.
            NguonDat = "Web",
            YeuCau = yeuCau,
            TrangThai = "Chờ xếp bàn"
        });
        await db.SaveChangesAsync();
        this.ThanhCong("Đã nhận yêu cầu đặt bàn. Lễ tân sẽ liên hệ xác nhận trong thời gian sớm nhất.");
        return RedirectToAction(nameof(DatCho));
    }
}
