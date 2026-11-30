using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Cách tính tiền hóa đơn dùng chung cho màn hình Tính tiền của Thu ngân (máy chủ luôn tính lại, trình duyệt chỉ xem trước):
//   Tiền hàng = Σ thành tiền các dòng không hủy
//   Giảm theo món = Σ tiền giảm từng dòng (giảm tiền / giảm % / mời món)
//   Giảm hóa đơn = % chương trình khuyến mại × (tiền hàng − giảm theo món) + giảm tay, không vượt phần còn lại
//   Phí dịch vụ = % phí × (tiền hàng − tổng giảm)          (khi bật phí dịch vụ)
//   Thuế GTGT  = % thuế × (tiền hàng − tổng giảm + phí)     (khi khách lấy hóa đơn GTGT)
//   Phải thu   = tiền hàng − tổng giảm + phí + thuế − tiền cọc (không âm)
public static class TinhTienUtil
{
    public const string KieuTien = "Tiền";
    public const string KieuPhanTram = "%";
    public const string KieuMoi = "Mời";
    public static readonly string[] CacKieuGiam = [KieuTien, KieuPhanTram, KieuMoi];

    public sealed record KetQua(decimal TienHang, decimal GiamMon, decimal GiamHoaDon, decimal GiamGia, decimal PhiDichVu,
        decimal Thue, decimal TienCoc, decimal PhaiThu);

    public static KetQua Tinh(IEnumerable<ChiTietDon> dsDong, decimal tyLeKhuyenMai, decimal tienGiamTay, bool coPhiDichVu,
        bool layHoaDonGtgt, decimal tienCoc, CauHinhThuNgan ch)
    {
        var ds = dsDong.Where(x => x.TrangThai != "Đã hủy").ToList();
        var tienHang = ds.Sum(x => x.ThanhTien);
        var giamMon = ds.Sum(x => x.TienGiam);
        var sauGiamMon = Math.Max(0, tienHang - giamMon);
        var giamHd = Math.Round(sauGiamMon * Math.Clamp(tyLeKhuyenMai, 0, 100) / 100m, 0) + Math.Max(0, tienGiamTay);
        giamHd = Math.Min(giamHd, sauGiamMon);
        var conLai = sauGiamMon - giamHd;
        var phi = coPhiDichVu ? Math.Round(conLai * ch.PhiDichVuPhanTram / 100m, 0) : 0;
        var thue = layHoaDonGtgt ? Math.Round((conLai + phi) * ch.ThueGtgtPhanTram / 100m, 0) : 0;
        var phaiThu = Math.Max(0, conLai + phi + thue - tienCoc);
        return new KetQua(tienHang, giamMon, giamHd, giamMon + giamHd, phi, thue, tienCoc, phaiThu);
    }

    // Tính lại và ghi các cột tổng của hóa đơn từ dữ liệu Order (đã Include ChiTiets, DatCho).
    public static async Task<KetQua> ApDungAsync(NhaHangDbContext db, DonHang don, HoaDon hd, CauHinhThuNgan ch)
    {
        decimal tyLe = 0;
        if (hd.KhuyenMaiId is int kmId)
            tyLe = await db.KhuyenMais.Where(x => x.Id == kmId).Select(x => (decimal?)x.TyLe).FirstOrDefaultAsync() ?? 0;
        var kq = Tinh(don.ChiTiets, tyLe, hd.TienGiamTay, hd.CoPhiDichVu, hd.LayHoaDonGtgt, don.DatCho?.TienCoc ?? 0, ch);
        hd.TienHang = kq.TienHang;
        hd.GiamGia = kq.GiamGia;
        hd.PhiDichVu = kq.PhiDichVu;
        hd.Thue = kq.Thue;
        hd.TienCoc = kq.TienCoc;
        hd.PhaiThu = kq.PhaiThu;
        return kq;
    }

    // Diễn giải dòng giảm của món, ví dụ "Giảm giá 50.000đ (Khách VIP)", "Giảm 10% (...)", "Món mời (...)".
    public static string MoTaGiam(ChiTietDon d)
    {
        var lyDo = string.IsNullOrWhiteSpace(d.LyDoGiam) ? "" : $" ({d.LyDoGiam})";
        return d.KieuGiam switch
        {
            KieuTien => $"Giảm giá {d.GiaTriGiam:N0}đ{lyDo}",
            KieuPhanTram => $"Giảm {d.GiaTriGiam:0.##}%{lyDo}",
            KieuMoi => $"Món mời{lyDo}",
            _ => ""
        };
    }

    // Gợi ý tiền mặt khách hay đưa: đúng số, làm tròn lên 1.000 / 10.000 / 50.000 / 100.000 / 500.000...
    public static List<decimal> GoiYTienMat(decimal canThu, int soGoiY)
    {
        var ds = new List<decimal> { canThu };
        foreach (var buoc in new[] { 1000m, 5000m, 10000m, 20000m, 50000m, 100000m, 200000m, 500000m, 1000000m })
            ds.Add(Math.Ceiling(canThu / buoc) * buoc);
        return ds.Where(x => x > 0).Distinct().OrderBy(x => x).Take(Math.Clamp(soGoiY, 1, 8)).ToList();
    }
}
