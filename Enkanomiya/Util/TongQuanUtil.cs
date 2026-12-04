using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Số liệu cho trang Tổng quan của Quản lý. Cách tính dùng chung với Báo cáo để hai nơi ra cùng một số:
//  - Doanh thu = tổng "phải thu" của hóa đơn đã thanh toán, tính theo ngày lập hóa đơn (như báo cáo Doanh thu/Thu chi).
//  - Chi phí = các khoản chi đã ghi nhận ở Chi phí (như báo cáo Thu chi theo thời gian).
//  - Order đang phục vụ = mọi order đang mở (kể cả mở từ hôm trước); không đếm order ghép vào order khác và order đặt trước.
//  - Tiền món chỉ tính món chưa hủy và trừ phần khách trả lại.
public static class TongQuanUtil
{
    public static readonly string[] CacKy = ["HomNay", "TuanNay", "ThangNay", "NamNay"];
    private static readonly string[] TrangThaiKhongMo = ["Đã thanh toán", "Đã hủy", "Đặt trước", "Đã ghép"];

    public static string TenKy(string ky) => ky switch
    {
        "HomNay" => "Hôm nay", "TuanNay" => "Tuần này", "NamNay" => "Năm nay", _ => "Tháng này"
    };

    public static string ChuanHoaKy(string? ky) => CacKy.Contains(ky) ? ky! : "ThangNay";

    // Kỳ đang xem tính từ đầu kỳ tới thời điểm hiện tại; kỳ trước có cùng độ dài, tính tới cùng thời điểm tương ứng.
    public static (DateTime Tu, DateTime Den, DateTime TuTruoc, DateTime DenTruoc) KhoangKy(string ky, DateTime bayGio)
    {
        var homNay = bayGio.Date;
        switch (ky)
        {
            case "HomNay":
                return (homNay, bayGio, homNay.AddDays(-1), bayGio.AddDays(-1));
            case "TuanNay":
            {
                var dauTuan = homNay.AddDays(-(((int)homNay.DayOfWeek + 6) % 7));
                return (dauTuan, bayGio, dauTuan.AddDays(-7), bayGio.AddDays(-7));
            }
            case "NamNay":
            {
                var dauNam = new DateTime(homNay.Year, 1, 1);
                var dauNamTruoc = dauNam.AddYears(-1);
                return (dauNam, bayGio, dauNamTruoc, Min(bayGio.AddYears(-1), dauNam));
            }
            default:
            {
                var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
                var dauThangTruoc = dauThang.AddMonths(-1);
                // Tháng trước ngắn hơn thì dừng ở cuối tháng trước (ví dụ 31/3 so với 28/2).
                return (dauThang, bayGio, dauThangTruoc, Min(bayGio.AddMonths(-1), dauThang));
            }
        }
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

    // ---------- 1. Hoạt động trong ngày ----------
    public sealed record HoatDongTrongNgay(
        DateTime Luc,
        decimal DoanhThuDaThanhToan, decimal DoanhThuDangPhucVu,
        decimal ThuBanHang, decimal ThuDatCoc,
        int SoDonDaThanhToan, int SoDonDangPhucVu, int SoDonHuy, decimal TienDonHuy,
        int KhachDaPhucVuXong, int KhachDangPhucVu, int KhachDangNgoi, int TongSoCho)
    {
        public decimal DoanhThuUocTinh => DoanhThuDaThanhToan + DoanhThuDangPhucVu;
        public decimal TienThu => ThuBanHang + ThuDatCoc;
        public int SoKhach => KhachDaPhucVuXong + KhachDangPhucVu;
        public int CongSuat => TongSoCho <= 0 ? 0 : (int)Math.Round(Math.Min(100m, KhachDangNgoi * 100m / TongSoCho));
    }

    public static async Task<HoatDongTrongNgay> LayHoatDongAsync(NhaHangDbContext db, DateTime bayGio)
    {
        var tu = bayGio.Date;
        var den = tu.AddDays(1);
        var hoaDonDaTT = await db.HoaDons.AsNoTracking().Include(x => x.DonHang)
            .Where(x => x.TrangThai == "Đã thanh toán" && x.LapLuc >= tu && x.LapLuc < den).ToListAsync();
        var donMo = await db.DonHangs.AsNoTracking().Include(x => x.ChiTiets)
            .Where(x => !TrangThaiKhongMo.Contains(x.TrangThai)).ToListAsync();
        var donHuy = await db.DonHangs.AsNoTracking().Include(x => x.ChiTiets)
            .Where(x => x.TrangThai == "Đã hủy" && x.TaoLuc >= tu && x.TaoLuc < den).ToListAsync();
        var thuTien = await db.ThuTiens.AsNoTracking().Where(x => x.TaoLuc >= tu && x.TaoLuc < den)
            .Select(x => new { x.Loai, x.SoTien }).ToListAsync();
        var tongSoCho = await db.BanAns.SumAsync(x => x.SoCho);

        return new HoatDongTrongNgay(
            bayGio,
            hoaDonDaTT.Sum(x => x.PhaiThu),
            donMo.Sum(TienMonChuaHuy),
            thuTien.Where(x => x.Loai.StartsWith("Bán hàng")).Sum(x => x.SoTien),
            // Đặt cọc thuần: tiền cọc thu vào trừ tiền cọc đã hoàn hoặc trả lại khách (phiếu hoàn lưu số âm).
            thuTien.Where(x => !x.Loai.StartsWith("Bán hàng")).Sum(x => x.SoTien),
            hoaDonDaTT.Select(x => x.DonHangId).Distinct().Count(),
            donMo.Count,
            donHuy.Count,
            donHuy.Sum(x => x.ChiTiets.Sum(c => c.ThanhTien)),
            hoaDonDaTT.GroupBy(x => x.DonHangId).Sum(x => x.First().DonHang.SoNguoi),
            donMo.Sum(x => x.SoNguoi),
            donMo.Where(x => x.BanAnId != null && !x.MangVe).Sum(x => x.SoNguoi),
            tongSoCho);
    }

    private static decimal TienMonChuaHuy(DonHang don) => don.ChiTiets.Where(c => c.TrangThai != "Đã hủy").Sum(c => c.ThanhTien);

    // ---------- 2. Tổng quan doanh thu (có so sánh kỳ trước) ----------
    public sealed record ChiSoKy(decimal DoanhThu, int SoHoaDon, int SoKhach, decimal ChiPhi)
    {
        public decimal TrungBinhHoaDon => SoHoaDon == 0 ? 0 : Math.Round(DoanhThu / SoHoaDon);
        public decimal TrungBinhKhach => SoKhach == 0 ? 0 : Math.Round(DoanhThu / SoKhach);
    }

    public sealed record DiemBieuDo(string Nhan, decimal GiaTri);

    public sealed record TongQuanDoanhThu(string Ky, string TenKy, ChiSoKy HienTai, ChiSoKy KyTruoc,
        string MoTaKyTruoc, List<DiemBieuDo> DuongDoanhThu);

    public static async Task<TongQuanDoanhThu> LayTongQuanDoanhThuAsync(NhaHangDbContext db, string ky, DateTime bayGio)
    {
        ky = ChuanHoaKy(ky);
        var (tu, den, tuTruoc, denTruoc) = KhoangKy(ky, bayGio);
        var hienTai = await LayHoaDonDaTTAsync(db, tu, den);
        var truoc = await LayHoaDonDaTTAsync(db, tuTruoc, denTruoc);
        // Chi phí = Phiếu chi (tiền mặt + tiền gửi) trong kỳ — nguồn duy nhất của tiền chi.
        var chiHienTai = await PhieuChi(db, tu, den).SumAsync(x => (decimal?)x.SoTien) ?? 0;
        var chiTruoc = await PhieuChi(db, tuTruoc, denTruoc).SumAsync(x => (decimal?)x.SoTien) ?? 0;

        // Đường doanh thu nhỏ: theo giờ (hôm nay), theo ngày (tuần/tháng), theo tháng (năm).
        var duong = new List<DiemBieuDo>();
        if (ky == "HomNay")
            for (var gio = 0; gio <= bayGio.Hour; gio++)
                duong.Add(new($"{gio}h", hienTai.Where(x => x.LapLuc.Hour == gio).Sum(x => x.PhaiThu)));
        else if (ky == "NamNay")
            for (var thang = 1; thang <= bayGio.Month; thang++)
                duong.Add(new($"T{thang}", hienTai.Where(x => x.LapLuc.Month == thang).Sum(x => x.PhaiThu)));
        else
            for (var ngay = tu; ngay <= bayGio.Date; ngay = ngay.AddDays(1))
                duong.Add(new(ngay.ToString("dd/MM"), hienTai.Where(x => x.LapLuc.Date == ngay).Sum(x => x.PhaiThu)));

        return new TongQuanDoanhThu(ky, TenKy(ky), ChiSo(hienTai, chiHienTai), ChiSo(truoc, chiTruoc),
            $"{tuTruoc:dd/MM/yyyy HH:mm} – {denTruoc:dd/MM/yyyy HH:mm}", duong);
    }

    private static IQueryable<GiaoDichQuy> PhieuChi(NhaHangDbContext db, DateTime tu, DateTime den) =>
        db.GiaoDichQuys.AsNoTracking().Where(x => x.Loai == "Chi" && x.Ngay >= tu && x.Ngay < den);

    private static Task<List<HoaDon>> LayHoaDonDaTTAsync(NhaHangDbContext db, DateTime tu, DateTime den) =>
        db.HoaDons.AsNoTracking().Include(x => x.DonHang)
            .Where(x => x.TrangThai == "Đã thanh toán" && x.LapLuc >= tu && x.LapLuc < den).ToListAsync();

    private static ChiSoKy ChiSo(List<HoaDon> hoaDon, decimal chiPhi) =>
        new(hoaDon.Sum(x => x.PhaiThu), hoaDon.Count, hoaDon.GroupBy(x => x.DonHangId).Sum(x => x.First().DonHang.SoNguoi), chiPhi);

    // Phần trăm thay đổi so với kỳ trước; kỳ trước bằng 0 thì không so sánh được (trả về null).
    public static decimal? PhanTramThayDoi(decimal hienTai, decimal truoc) =>
        truoc == 0 ? null : Math.Round((hienTai - truoc) * 100 / Math.Abs(truoc), 1);

    // ---------- 3. Doanh thu, chi phí, lợi nhuận theo kỳ (biểu đồ 3 cột) ----------
    public sealed record CotThuChi(string Nhan, decimal DoanhThu, decimal ChiPhi)
    {
        public decimal LoiNhuan => DoanhThu - ChiPhi;
    }

    public static async Task<List<CotThuChi>> LayThuChiAsync(NhaHangDbContext db, string ky, DateTime bayGio)
    {
        ky = ChuanHoaKy(ky);
        var (tu, den, _, _) = KhoangKy(ky, bayGio);
        var hoaDon = await LayHoaDonDaTTAsync(db, tu, den);
        var chiPhi = await PhieuChi(db, tu, den).ToListAsync();
        var ketQua = new List<CotThuChi>();
        if (ky == "NamNay")
            for (var thang = 1; thang <= bayGio.Month; thang++)
                ketQua.Add(new($"Tháng {thang}", hoaDon.Where(x => x.LapLuc.Month == thang).Sum(x => x.PhaiThu),
                    chiPhi.Where(x => x.Ngay.Month == thang).Sum(x => x.SoTien)));
        else
            for (var ngay = tu.Date; ngay <= bayGio.Date; ngay = ngay.AddDays(1))
                ketQua.Add(new(ngay.ToString("dd/MM"), hoaDon.Where(x => x.LapLuc.Date == ngay).Sum(x => x.PhaiThu),
                    chiPhi.Where(x => x.Ngay.Date == ngay).Sum(x => x.SoTien)));
        return ketQua;
    }

    // ---------- 4. Doanh thu theo thời gian và mặt hàng bán chạy ----------
    public static async Task<(List<DiemBieuDo> DoanhThu, List<DiemBieuDo> MatHang)> LayBieuDoAsync(
        NhaHangDbContext db, string ky, DateTime bayGio)
    {
        ky = ChuanHoaKy(ky);
        var (tu, den, _, _) = KhoangKy(ky, bayGio);
        var hoaDon = await LayHoaDonDaTTAsync(db, tu, den);
        var doanhThu = ky == "HomNay"
            ? Enumerable.Range(0, bayGio.Hour + 1).Select(g => new DiemBieuDo($"{g}h", hoaDon.Where(x => x.LapLuc.Hour == g).Sum(x => x.PhaiThu))).ToList()
            : ky == "NamNay"
                ? Enumerable.Range(1, bayGio.Month).Select(t => new DiemBieuDo($"Tháng {t}", hoaDon.Where(x => x.LapLuc.Month == t).Sum(x => x.PhaiThu))).ToList()
                : Enumerable.Range(0, (bayGio.Date - tu.Date).Days + 1).Select(i => tu.Date.AddDays(i))
                    .Select(n => new DiemBieuDo(n.ToString("dd/MM"), hoaDon.Where(x => x.LapLuc.Date == n).Sum(x => x.PhaiThu))).ToList();

        // Mặt hàng bán chạy: món của các order đã thanh toán trong kỳ, bỏ món hủy, xếp theo số lượng.
        var dsDon = hoaDon.Select(x => x.DonHangId).Distinct().ToList();
        var chiTiet = await db.ChiTietDons.AsNoTracking().Include(x => x.MonAn)
            .Where(x => dsDon.Contains(x.DonHangId) && x.TrangThai != "Đã hủy").ToListAsync();
        var matHang = chiTiet.GroupBy(x => x.MonAn.Ten)
            .Select(g => new DiemBieuDo(g.Key, g.Sum(x => x.SoLuongTinhTien)))
            .Where(x => x.GiaTri > 0).OrderByDescending(x => x.GiaTri).Take(8).ToList();
        return (doanhThu, matHang);
    }
}
