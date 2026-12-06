using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Lab 6 – Bài 1: Quản lý bán hàng › Hóa đơn (chỉ Quản lý).
// Danh sách hóa đơn theo khoảng ngày, xem chi tiết (món, số lượng, đơn giá, thành tiền, nhân viên, ngày tạo) và Hủy hóa đơn.
// Hủy không xóa dữ liệu: chuyển trạng thái "Đã hủy" + lưu lý do, người hủy, thời điểm để truy vết; báo cáo doanh thu tự loại ra.
[Authorize(Policy = "ChiQuanLy")]
public class HoaDonController(NhaHangDbContext db) : CoSoController
{
    public const string DaHuy = "Đã hủy";
    private const int SoNgayToiDa = 366;

    // Danh sách hóa đơn: mặc định tháng hiện tại. Thu ngân vẫn dùng trang Hóa đơn riêng của mình (không đổi).
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? tuNgay = null, DateTime? denNgay = null)
    {
        var homNay = DateTime.Today;
        var tu = (tuNgay ?? new DateTime(homNay.Year, homNay.Month, 1)).Date;
        var den = (denNgay ?? homNay).Date;
        if (den < tu)
        {
            this.BaoLoi("Khoảng ngày không hợp lệ: \"Đến ngày\" phải sau hoặc bằng \"Từ ngày\".");
            return RedirectToAction(nameof(Index));
        }
        if ((den - tu).TotalDays > SoNgayToiDa)
        {
            this.BaoLoi($"Chỉ xem tối đa {SoNgayToiDa} ngày mỗi lần để trang không quá nặng.");
            return RedirectToAction(nameof(Index));
        }

        var ds = await db.HoaDons.AsNoTracking()
            .Include(x => x.DonHang).ThenInclude(x => x.BanAn).ThenInclude(x => x!.KhuVucLienKet)
            .Include(x => x.DonHang).ThenInclude(x => x.NhanVien)
            .Include(x => x.DonHang).ThenInclude(x => x.KhachHang)
            .Include(x => x.DonHang).ThenInclude(x => x.ChiTiets).ThenInclude(x => x.MonAn)
            .Where(x => x.LapLuc >= tu && x.LapLuc < den.AddDays(1))
            .OrderByDescending(x => x.LapLuc).ToListAsync();
        var dsNguoiHuy = ds.Where(x => x.NguoiHuyId != null).Select(x => x.NguoiHuyId!.Value).Distinct().ToList();
        ViewBag.NguoiHuy = await db.NhanViens.AsNoTracking().Where(x => dsNguoiHuy.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.HoTen);
        ViewBag.BanGhep = await GhepOrderUtil.LayBanGhepAsync(db, ds.Select(x => x.DonHangId));
        ViewBag.TuNgay = tu;
        ViewBag.DenNgay = den;
        return View(ds);
    }

    // Hủy hóa đơn đã thanh toán: bắt buộc có lý do; chỉ đổi trạng thái, không xóa hóa đơn / chi tiết / phiếu thu.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Huy(int id, string? lyDo, DateTime? tuNgay, DateTime? denNgay)
    {
        lyDo = (lyDo ?? "").Trim();
        var h = await db.HoaDons.Include(x => x.DonHang).FirstOrDefaultAsync(x => x.Id == id);
        if (h == null) this.BaoLoi("Không tìm thấy hóa đơn cần hủy.");
        else if (h.TrangThai == DaHuy) this.BaoLoi($"Hóa đơn HD{h.Id:D6} đã được hủy trước đó.");
        else if (h.TrangThai != "Đã thanh toán") this.BaoLoi($"Hóa đơn HD{h.Id:D6} chưa thanh toán xong. Hãy xử lý ở màn hình Thu ngân.");
        else if (lyDo.Length < 5) this.BaoLoi("Vui lòng nhập lý do hủy (ít nhất 5 ký tự).");
        else if (lyDo.Length > 250) this.BaoLoi("Lý do hủy tối đa 250 ký tự.");
        else
        {
            h.TrangThai = DaHuy;
            h.LyDoHuy = lyDo;
            h.HuyLuc = DateTime.Now;
            h.NguoiHuyId = NhanVienId;
            // Mục 3: hóa đơn đã xuất kho bán hàng → tự sinh phiếu nhập kho trả lại nguyên vật liệu đã trừ.
            await using var giaoDich = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var soNhapLai = await QuanLyNhaHangMVC.Util.KhoHang.XuatKhoBanHangUtil.NhapLaiKhiHuyHoaDonAsync(db, h.Id, NhanVienId);
            KhoUtil.GhiNhatKy(db, NhanVienId, "HoaDon", KiemTraUtil.ChuanHoa($"Hủy hóa đơn HD{h.Id:D6} (order {h.DonHang.Ma}, {h.PhaiThu:N0} đ). Lý do: {lyDo}"
                + (soNhapLai != null ? $". Nhập lại kho: {soNhapLai}" : ""), 300));
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
            this.ThanhCong($"Đã hủy hóa đơn HD{h.Id:D6}. Hóa đơn không còn tính vào doanh thu và báo cáo."
                + (soNhapLai != null ? $" Nguyên vật liệu đã xuất kho được nhập lại bằng phiếu {soNhapLai}." : ""));
        }
        return RedirectToAction(nameof(Index), new { tuNgay = tuNgay?.ToString("yyyy-MM-dd"), denNgay = denNgay?.ToString("yyyy-MM-dd") });
    }
}
