using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Lễ tân và Quản lý có thể đọc và phản hồi các hội thoại khách hàng.
[Authorize(Roles = "LeTan,QuanLy")]
public class HoiThoaiController(NhaHangDbContext db) : CoSoController
{
    [HttpGet]
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public async Task<IActionResult> Index(string? tim, string? trangThai)
    {
        var ds = db.HoiThoais.AsQueryable();
        if (!string.IsNullOrWhiteSpace(tim))
            ds = ds.Where(x => x.TenKhach.Contains(tim) || x.DienThoai.Contains(tim));
        if (!string.IsNullOrWhiteSpace(trangThai) && new[] { "Mới", "Đã trả lời", "Đã xử lý" }.Contains(trangThai))
            ds = ds.Where(x => x.TrangThai == trangThai);
        return View(await ds.OrderByDescending(x => x.CapNhatLuc).Take(300).ToListAsync());
    }

    // Mở chi tiết hội thoại theo ID chỉ dành cho nhân viên đã phân quyền.
    [HttpGet]
    // Mở thông tin chi tiết đối tượng đã chọn.
    public async Task<IActionResult> ChiTiet(int id)
    {
        var hoiThoai = await db.HoiThoais.Include(x => x.TinNhans)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (hoiThoai == null) return NotFound();
        return View(hoiThoai);
    }

    // Trả lời khách hàng; chỉ cập nhật trạng thái sau khi lưu thành công.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TraLoi(int id, string noiDung)
    {
        var hoiThoai = await db.HoiThoais.FindAsync(id);
        if (hoiThoai == null) return NotFound();
        noiDung = KiemTraUtil.ChuanHoa(noiDung, 2000);
        if (noiDung.Length == 0)
        {
            this.BaoLoi("Vui lòng nhập nội dung phản hồi khách hàng.");
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        db.TinNhans.Add(new TinNhan
        {
            HoiThoaiId = id, NoiDung = noiDung, VaiTroNguoiGui = "LeTan",
            NhanVienId = NhanVienId, TaoLuc = DateTime.Now
        });
        hoiThoai.TrangThai = "Đã trả lời";
        hoiThoai.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "HoiThoai", "Phản hồi hội thoại " + id);
        await db.SaveChangesAsync();
        this.ThanhCong("Đã gửi phản hồi đến hội thoại của khách hàng.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    // Đánh dấu đã xử lý, lịch sử và thông tin gốc không bị xóa.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DaXuLy(int id)
    {
        var hoiThoai = await db.HoiThoais.FindAsync(id);
        if (hoiThoai == null) return NotFound();
        hoiThoai.TrangThai = "Đã xử lý";
        hoiThoai.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "HoiThoai", "Đánh dấu đã xử lý hội thoại " + id);
        await db.SaveChangesAsync();
        this.ThanhCong("Hội thoại đã được đánh dấu xử lý.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
