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

    // Tạo hội thoại mới, mã bí mật đủ khó đoán để khách truy cập lại.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BatDauHoiThoai(string hoTen, string dienThoai, string? email, string noiDung)
    {
        hoTen = KiemTraUtil.ChuanHoa(hoTen, 100);
        dienThoai = KiemTraUtil.ChuanHoa(dienThoai, 25);
        email = KiemTraUtil.ChuanHoa(email, 100);
        noiDung = KiemTraUtil.ChuanHoa(noiDung, 2000);
        if (hoTen.Length < 2 || !KiemTraUtil.DienThoaiHopLe(dienThoai) ||
            noiDung.Length < 2 || noiDung.Length > 2000 || !KiemTraUtil.EmailHopLe(email))
        {
            this.BaoLoi("Vui lòng điền tên, số điện thoại và nội dung tin nhắn hợp lệ.");
            return RedirectToAction(nameof(Index));
        }
        var hoiThoai = new HoiThoai
        {
            MaTraCuu = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
            TenKhach = hoTen, DienThoai = dienThoai, Email = email,
            TrangThai = "Mới", TaoLuc = DateTime.Now, CapNhatLuc = DateTime.Now
        };
        hoiThoai.TinNhans.Add(new TinNhan
        {
            NoiDung = noiDung, VaiTroNguoiGui = "KhachHang", TaoLuc = DateTime.Now
        });
        db.HoiThoais.Add(hoiThoai);
        await db.SaveChangesAsync();
        this.ThanhCong("Tin nhắn đã được gửi đến Lễ tân. Bạn có thể tiếp tục hội thoại tại trang này.");
        return RedirectToAction(nameof(HoiThoai), new { ma = hoiThoai.MaTraCuu });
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

    // Mã tra cứu thay cho ID liên tiếp để hạn chế việc đọc hội thoại của người khác.
    [HttpGet]
    public async Task<IActionResult> HoiThoai(string ma)
    {
        if (string.IsNullOrWhiteSpace(ma) || ma.Length != 64) return NotFound();
        var hoiThoai = await db.HoiThoais.Include(x => x.TinNhans)
            .FirstOrDefaultAsync(x => x.MaTraCuu == ma);
        if (hoiThoai == null) return NotFound();
        return View(hoiThoai);
    }

    // Khách có thể gửi tiếp tin trong hội thoại đã tạo; lưu toàn bộ lịch sử.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GuiTinNhan(string ma, string noiDung)
    {
        if (string.IsNullOrWhiteSpace(ma) || ma.Length != 64) return NotFound();
        var hoiThoai = await db.HoiThoais.FirstOrDefaultAsync(x => x.MaTraCuu == ma);
        if (hoiThoai == null) return NotFound();
        noiDung = KiemTraUtil.ChuanHoa(noiDung, 2000);
        if (noiDung.Length == 0)
        {
            this.BaoLoi("Nội dung tin nhắn không được để trống.");
            return RedirectToAction(nameof(HoiThoai), new { ma });
        }
        db.TinNhans.Add(new TinNhan { HoiThoaiId = hoiThoai.Id, VaiTroNguoiGui = "KhachHang", NoiDung = noiDung });
        hoiThoai.TrangThai = "Mới";
        hoiThoai.CapNhatLuc = DateTime.Now;
        await db.SaveChangesAsync();
        this.ThanhCong("Đã gửi tin nhắn mới đến Lễ tân.");
        return RedirectToAction(nameof(HoiThoai), new { ma });
    }
}
