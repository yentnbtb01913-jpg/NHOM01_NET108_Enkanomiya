using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Mục 3 – Xuất kho bán hàng (kiểu CUKCUK):
// - Xuất tay: thẻ Xuất kho › "Chọn món đã bán" tổng hợp các món đã bán (hóa đơn đã thanh toán, chưa xuất kho) → tính NVL theo định lượng.
// - Tự động (Thiết lập hệ thống › Kho): ngay sau khi thu tiền hóa đơn, hoặc gom tại các mốc giờ trong ngày.
// Chỉ trừ kho món có định lượng, đồ uống đóng chai / mặt hàng khác / bán thành phẩm (NVL liên kết với món, trừ 1:1); combo tính theo món thành phần.
// Mỗi dòng món chỉ xuất kho một lần (bảng XuatKhoHoaDons). Hủy hóa đơn đã xuất kho → tự sinh phiếu nhập kho trả lại.
public static class XuatKhoBanHangUtil
{
    // Khóa thiết lập (ThietLapUtil.CacMuc, khối "kho").
    public const string TuDongXuat = "KHO.TuDongXuat";
    public const string CachXuat = "KHO.CachXuat";
    public const string MocGio = "KHO.MocGio";
    public const string CanhBaoQuaTon = "KHO.CanhBaoQuaTon";
    // Khóa nội bộ: lúc bật tự động (chỉ xuất hóa đơn thanh toán từ lúc này) và mốc giờ đã chạy gần nhất.
    public const string BatTuLuc = "KHO.BatTuLuc";
    public const string MocDaChay = "KHO.MocDaChay";

    public const string CachNgay = "Xuất kho ngay sau khi thu tiền hóa đơn";
    public const string CachTheoMoc = "Xuất kho tại thời điểm cụ thể trong ngày";

    // Các mốc giờ chọn được (như CUKCUK): mỗi giờ tròn và 23:55 (cuối ngày).
    public static readonly string[] CacMocGio = Enumerable.Range(0, 24).Select(h => $"{h:00}:00").Append("23:55").ToArray();

    private const string DaThanhToan = "Đã thanh toán";

    // ===================== MÓN ĐÃ BÁN =====================
    public sealed record DongMon(int ChiTietDonId, int HoaDonId, int MonAnId, int SoLuong, DateTime NgayBan);

    // Dòng món của hóa đơn đã thanh toán (lập trong khoảng ngày) chưa được xuất kho bằng phiếu nào.
    public static async Task<List<DongMon>> LayDongChuaXuatAsync(NhaHangDbContext db, DateTime tu, DateTime den)
    {
        var dsHd = await db.HoaDons.AsNoTracking()
            .Where(x => x.TrangThai == DaThanhToan && x.LapLuc >= tu.Date && x.LapLuc < den.Date.AddDays(1))
            .Select(x => new { x.Id, x.DonHangId, x.LapLuc }).ToListAsync();
        return await LocDongChuaXuatAsync(db, dsHd.Select(x => (x.Id, x.DonHangId, x.LapLuc)).ToList(), chiChuaXet: false);
    }

    // chiChuaXet = true (tự động): bỏ cả dòng đã xét nhưng không có NVL; false (xuất tay): chỉ bỏ dòng đã có phiếu xuất.
    private static async Task<List<DongMon>> LocDongChuaXuatAsync(NhaHangDbContext db, List<(int HoaDonId, int DonHangId, DateTime Ngay)> dsHd, bool chiChuaXet)
    {
        if (dsHd.Count == 0) return [];
        var idsDon = dsHd.Select(x => x.DonHangId).ToList();
        var theoDon = dsHd.GroupBy(x => x.DonHangId).ToDictionary(g => g.Key, g => g.First());
        var dong = await db.ChiTietDons.AsNoTracking().Where(x => idsDon.Contains(x.DonHangId) && x.TrangThai != "Đã hủy")
            .Select(x => new { x.Id, x.DonHangId, x.MonAnId, x.SoLuong, x.SoLuongTraLai }).ToListAsync();
        var idsDong = dong.Select(x => x.Id).ToList();
        var daXet = await db.XuatKhoHoaDons.AsNoTracking().Where(x => idsDong.Contains(x.ChiTietDonId))
            .Select(x => new { x.ChiTietDonId, x.PhieuKhoId }).ToListAsync();
        var boQua = daXet.Where(x => chiChuaXet || x.PhieuKhoId != null).Select(x => x.ChiTietDonId).ToHashSet();
        return dong.Where(x => !boQua.Contains(x.Id) && x.SoLuong - x.SoLuongTraLai > 0)
            .Select(x => { var hd = theoDon[x.DonHangId]; return new DongMon(x.Id, hd.HoaDonId, x.MonAnId, x.SoLuong - x.SoLuongTraLai, hd.Ngay); })
            .ToList();
    }

    // ===================== TÍNH NGUYÊN VẬT LIỆU =====================
    // Số lượng NVL (ĐVT chính) cho từng dòng món. Dòng không ra NVL nào (món chưa có định lượng) không có trong kết quả.
    public static async Task<Dictionary<int, Dictionary<int, decimal>>> TinhNvlTheoDongAsync(NhaHangDbContext db, IEnumerable<(int Khoa, int MonAnId, decimal SoLuong)> dsDong)
    {
        var ds = dsDong.ToList();
        var idsMon = ds.Select(x => x.MonAnId).Distinct().ToList();
        // Combo: thay bằng món thành phần bắt buộc (món tùy chọn không biết khách chọn gì nên không trừ).
        var thanhPhan = (await db.ThanhPhanCombos.AsNoTracking().Where(x => idsMon.Contains(x.ComboId) && !x.ChoTuyChon)
            .Select(x => new { x.ComboId, x.MonThanhPhanId, x.SoLuong }).ToListAsync()).ToLookup(x => x.ComboId);
        var tatCaMon = idsMon.Concat(thanhPhan.SelectMany(g => g.Select(x => x.MonThanhPhanId))).Distinct().ToList();
        var dinhLuong = (await db.DinhLuongMons.AsNoTracking().Where(x => tatCaMon.Contains(x.MonAnId))
            .Select(x => new { x.MonAnId, x.NguyenVatLieuId, x.SoLuong }).ToListAsync()).ToLookup(x => x.MonAnId);
        var nvlLienKet = await db.NguyenVatLieux.AsNoTracking().Where(x => x.MonAnId != null && tatCaMon.Contains(x.MonAnId!.Value))
            .Select(x => new { MonAnId = x.MonAnId!.Value, x.Id }).ToListAsync();
        var lienKet = nvlLienKet.GroupBy(x => x.MonAnId).ToDictionary(g => g.Key, g => g.First().Id);

        void CongMon(Dictionary<int, decimal> kq, int monId, decimal sl)
        {
            var dl = dinhLuong[monId].ToList();
            if (dl.Count > 0) { foreach (var d in dl) kq[d.NguyenVatLieuId] = kq.GetValueOrDefault(d.NguyenVatLieuId) + d.SoLuong * sl; }
            else if (lienKet.TryGetValue(monId, out var nvlId)) kq[nvlId] = kq.GetValueOrDefault(nvlId) + sl;
        }
        var ketQua = new Dictionary<int, Dictionary<int, decimal>>();
        foreach (var d in ds)
        {
            var kq = new Dictionary<int, decimal>();
            var tp = thanhPhan[d.MonAnId].ToList();
            // Combo có định lượng riêng thì dùng định lượng của combo; không thì cộng món thành phần.
            if (tp.Count > 0 && !dinhLuong[d.MonAnId].Any() && !lienKet.ContainsKey(d.MonAnId))
                foreach (var t in tp) CongMon(kq, t.MonThanhPhanId, t.SoLuong * d.SoLuong);
            else CongMon(kq, d.MonAnId, d.SoLuong);
            var coSo = kq.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);
            if (coSo.Count > 0) ketQua[d.Khoa] = coSo;
        }
        return ketQua;
    }

    // ===================== LẬP PHIẾU XUẤT TỰ ĐỘNG =====================
    // Lập một phiếu "Xuất kho bán hàng" cho các dòng món; ghi nhận mọi dòng đã xét. Trả về số phiếu (null nếu không có NVL nào).
    // Gọi trong giao dịch của người gọi; không kiểm tra tồn (tự động luôn trừ, tồn âm hiện đỏ ở Tổng hợp tồn kho).
    public static async Task<string?> LapPhieuChoDongAsync(NhaHangDbContext db, List<DongMon> dsDong, DateTime ngay, int nhanVienId, string dienGiai)
    {
        if (dsDong.Count == 0) return null;
        var nvlTheoDong = await TinhNvlTheoDongAsync(db, dsDong.Select(x => (x.ChiTietDonId, x.MonAnId, (decimal)x.SoLuong)));
        PhieuKho? phieu = null;
        if (nvlTheoDong.Count > 0)
        {
            var tong = nvlTheoDong.Values.SelectMany(x => x).GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value));
            var kho = await KhoUtil.LayKhoNgamDinhAsync(db, tong.Keys);
            var gia = await PhieuKhoUtil.GiaXuatBinhQuanAsync(db, tong.Keys, ngay);
            var idsNvl = tong.Keys.ToList();
            var tenNvl = await db.NguyenVatLieux.AsNoTracking().Where(x => idsNvl.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => (x.Ma, x.DonVi));
            var thuTu = 0;
            var dong = tong.OrderBy(x => tenNvl.GetValueOrDefault(x.Key).Ma).Select(x => new ChiTietPhieuKho
            {
                NguyenVatLieuId = x.Key, KhoId = kho.GetValueOrDefault(x.Key), SoLuong = Math.Round(x.Value, 6),
                DonViNhap = tenNvl.GetValueOrDefault(x.Key).DonVi, SoLuongNhap = Math.Round(x.Value, 6),
                DonGia = gia.GetValueOrDefault(x.Key), ThuTu = ++thuTu
            }).Where(x => x.SoLuong > 0).ToList();
            var soPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuXuatKho);
            phieu = new PhieuKho
            {
                SoPhieu = soPhieu, Loai = PhieuKhoUtil.Xuat, Ngay = ngay, LoaiChungTu = PhieuKhoUtil.XuatKhoBanHang,
                Nguon = PhieuKhoUtil.NguonBanHangTuDong, NhanVienId = nhanVienId, GhiChu = KiemTraUtil.ChuanHoa(dienGiai, 500), ChiTiets = dong
            };
            db.PhieuKhos.Add(phieu);
            await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuXuatKho, soPhieu);
            await db.SaveChangesAsync();
        }
        foreach (var d in dsDong)
            db.XuatKhoHoaDons.Add(new XuatKhoHoaDon
            {
                HoaDonId = d.HoaDonId, ChiTietDonId = d.ChiTietDonId, SoLuongMon = d.SoLuong, Luc = DateTime.Now,
                PhieuKhoId = phieu != null && nvlTheoDong.ContainsKey(d.ChiTietDonId) ? phieu.Id : null
            });
        await db.SaveChangesAsync();
        return phieu?.SoPhieu;
    }

    // Thiết lập hiện tại.
    public static async Task<(bool Bat, string Cach, List<TimeOnly> Moc, DateTime? TuLuc)> DocThietLapAsync(NhaHangDbContext db)
    {
        var tl = await ThietLapUtil.LayAsync(db);
        var moc = tl.GetValueOrDefault(MocGio, "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => TimeOnly.TryParseExact(x, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : (TimeOnly?)null)
            .Where(x => x != null).Select(x => x!.Value).Distinct().OrderBy(x => x).ToList();
        DateTime? tuLuc = DateTime.TryParse(tl.GetValueOrDefault(BatTuLuc, ""), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        return (ThietLapUtil.Bat(tl, TuDongXuat), tl.GetValueOrDefault(CachXuat, CachNgay), moc, tuLuc);
    }

    // Gọi ngay sau khi Thu ngân thu xong (đã commit giao dịch thu tiền). Lỗi ở đây không làm hỏng việc thu tiền:
    // hóa đơn chưa xuất được sẽ được dịch vụ nền xuất lại ở lượt sau.
    public static async Task SauThuTienAsync(NhaHangDbContext db, int hoaDonId, int nhanVienId)
    {
        try
        {
            var (bat, cach, _, tuLuc) = await DocThietLapAsync(db);
            if (!bat || cach != CachNgay) return;
            var hd = await db.HoaDons.AsNoTracking().Include(x => x.DonHang).FirstOrDefaultAsync(x => x.Id == hoaDonId);
            if (hd == null || hd.TrangThai != DaThanhToan) return;
            var luc = hd.DonHang?.ThanhToanLuc ?? hd.LapLuc;
            if (tuLuc is DateTime t && luc < t) return;
            await using var gd = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var dong = await LocDongChuaXuatAsync(db, [(hd.Id, hd.DonHangId, luc)], chiChuaXet: true);
            var so = await LapPhieuChoDongAsync(db, dong, luc, nhanVienId, $"Xuất kho bán hàng tự động theo hóa đơn HD{hd.Id:D6}");
            if (so != null) KhoUtil.GhiNhatKy(db, nhanVienId, "XuatKho", $"Tự động xuất kho {so} cho hóa đơn HD{hd.Id:D6}");
            await db.SaveChangesAsync();
            await gd.CommitAsync();
        }
        catch (Exception) { db.ChangeTracker.Clear(); }
    }

    // Dịch vụ nền gọi mỗi phút: chạy bù hóa đơn chưa xuất (chế độ "ngay sau thu tiền") hoặc gom theo mốc giờ.
    public static async Task ChayTuDongAsync(NhaHangDbContext db, DateTime bayGio)
    {
        var (bat, cach, dsMoc, tuLuc) = await DocThietLapAsync(db);
        if (!bat) return;
        var batDau = tuLuc ?? bayGio;
        var nguoiLap = await db.NhanViens.AsNoTracking().Where(x => x.VaiTro == "QuanLy").OrderBy(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync();
        if (cach == CachNgay)
        {
            // Hóa đơn thanh toán từ lúc bật, sau 1 phút vẫn chưa xuất (lỗi ở lần gọi ngay sau thu tiền) → xuất bù từng hóa đơn.
            var han = bayGio.AddMinutes(-1);
            // Chỉ hóa đơn chưa có dòng nào được xét xuất kho (mỗi hóa đơn được xét trọn một lần).
            var dsHd = await db.HoaDons.AsNoTracking().Where(x => x.TrangThai == DaThanhToan && x.LapLuc >= batDau.Date && !db.XuatKhoHoaDons.Any(k => k.HoaDonId == x.Id))
                .Select(x => new { x.Id, x.DonHangId, x.LapLuc, ThanhToanLuc = x.DonHang.ThanhToanLuc }).ToListAsync();
            foreach (var hd in dsHd.Where(x => (x.ThanhToanLuc ?? x.LapLuc) >= batDau && (x.ThanhToanLuc ?? x.LapLuc) <= han).Take(50))
            {
                var dong = await LocDongChuaXuatAsync(db, [(hd.Id, hd.DonHangId, hd.ThanhToanLuc ?? hd.LapLuc)], chiChuaXet: true);
                if (dong.Count == 0) continue;
                await using var gd = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var so = await LapPhieuChoDongAsync(db, dong, hd.ThanhToanLuc ?? hd.LapLuc, nguoiLap, $"Xuất kho bán hàng tự động theo hóa đơn HD{hd.Id:D6}");
                if (so != null) KhoUtil.GhiNhatKy(db, nguoiLap, "XuatKho", $"Tự động xuất kho {so} cho hóa đơn HD{hd.Id:D6} (xuất bù)");
                await db.SaveChangesAsync();
                await gd.CommitAsync();
            }
            return;
        }
        if (dsMoc.Count == 0) return;
        // Mốc gần nhất đã qua (hôm nay hoặc hôm qua).
        var cacMoc = dsMoc.Select(m => bayGio.Date + m.ToTimeSpan()).Concat(dsMoc.Select(m => bayGio.Date.AddDays(-1) + m.ToTimeSpan()))
            .Where(x => x <= bayGio && x >= batDau).OrderByDescending(x => x).ToList();
        if (cacMoc.Count == 0) return;
        var moc = cacMoc[0];
        var tl = await ThietLapUtil.LayAsync(db);
        if (DateTime.TryParse(tl.GetValueOrDefault(MocDaChay, ""), CultureInfo.InvariantCulture, DateTimeStyles.None, out var daChay) && daChay >= moc) return;
        var dsHdMoc = await db.HoaDons.AsNoTracking().Where(x => x.TrangThai == DaThanhToan && x.LapLuc >= batDau.Date && x.LapLuc <= moc && !db.XuatKhoHoaDons.Any(k => k.HoaDonId == x.Id))
            .Select(x => new { x.Id, x.DonHangId, x.LapLuc, ThanhToanLuc = x.DonHang.ThanhToanLuc }).ToListAsync();
        var chon = dsHdMoc.Where(x => (x.ThanhToanLuc ?? x.LapLuc) >= batDau && (x.ThanhToanLuc ?? x.LapLuc) <= moc)
            .Select(x => (x.Id, x.DonHangId, x.ThanhToanLuc ?? x.LapLuc)).ToList();
        await using (var gd = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable))
        {
            var dong = await LocDongChuaXuatAsync(db, chon, chiChuaXet: true);
            var so = await LapPhieuChoDongAsync(db, dong, moc, nguoiLap, $"Xuất kho bán hàng tự động lúc {moc:HH:mm dd/MM/yyyy} ({dong.Select(x => x.HoaDonId).Distinct().Count()} hóa đơn)");
            if (so != null) KhoUtil.GhiNhatKy(db, nguoiLap, "XuatKho", $"Tự động xuất kho {so} tại mốc {moc:HH:mm dd/MM/yyyy}");
            await ThietLapUtil.GhiAsync(db, new Dictionary<string, string> { [MocDaChay] = moc.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) }, nguoiLap);
            await db.SaveChangesAsync();
            await gd.CommitAsync();
        }
    }

    // ===================== HỦY HÓA ĐƠN =====================
    // Hóa đơn đã xuất kho bị hủy → phiếu nhập kho trả lại đúng NVL đã trừ (theo định lượng hiện tại × số lượng món đã xuất),
    // đơn giá lấy theo phiếu xuất gốc. Gọi trước SaveChanges của thao tác hủy; trả về số phiếu nhập (null nếu không có gì để nhập lại).
    public static async Task<string?> NhapLaiKhiHuyHoaDonAsync(NhaHangDbContext db, int hoaDonId, int nhanVienId)
    {
        var dsXet = await db.XuatKhoHoaDons.AsNoTracking().Where(x => x.HoaDonId == hoaDonId && x.PhieuKhoId != null).ToListAsync();
        if (dsXet.Count == 0) return null;
        var idsDong = dsXet.Select(d => d.ChiTietDonId).ToList();
        var monTheoDong = await db.ChiTietDons.AsNoTracking().Where(x => idsDong.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.MonAnId);
        var nvl = await TinhNvlTheoDongAsync(db, dsXet.Where(x => monTheoDong.ContainsKey(x.ChiTietDonId))
            .Select(x => (x.ChiTietDonId, monTheoDong[x.ChiTietDonId], (decimal)x.SoLuongMon)));
        var tong = nvl.Values.SelectMany(x => x).GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.Sum(x => x.Value));
        if (tong.Count == 0) return null;
        var idsPhieu = dsXet.Select(x => x.PhieuKhoId!.Value).Distinct().ToList();
        var dongGoc = await db.ChiTietPhieuKhos.AsNoTracking().Where(x => idsPhieu.Contains(x.PhieuKhoId)).ToListAsync();
        var khoNgamDinh = await KhoUtil.LayKhoNgamDinhAsync(db, tong.Keys);
        var idsNvl = tong.Keys.ToList();
        var donVi = await db.NguyenVatLieux.AsNoTracking().Where(x => idsNvl.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DonVi);
        var thuTu = 0;
        var dong = tong.Select(x =>
        {
            var goc = dongGoc.FirstOrDefault(d => d.NguyenVatLieuId == x.Key);
            return new ChiTietPhieuKho
            {
                NguyenVatLieuId = x.Key, KhoId = goc?.KhoId ?? khoNgamDinh.GetValueOrDefault(x.Key), SoLuong = Math.Round(x.Value, 6),
                DonViNhap = donVi.GetValueOrDefault(x.Key), SoLuongNhap = Math.Round(x.Value, 6), DonGia = goc?.DonGia ?? 0, ThuTu = ++thuTu
            };
        }).Where(x => x.SoLuong > 0).ToList();
        var soPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuNhapKho);
        db.PhieuKhos.Add(new PhieuKho
        {
            SoPhieu = soPhieu, Loai = PhieuKhoUtil.Nhap, Ngay = DateTime.Now, LoaiChungTu = PhieuKhoUtil.NhapKhoHuyHoaDon,
            Nguon = PhieuKhoUtil.NguonHuyHoaDon, NguonId = hoaDonId, NhanVienId = nhanVienId, ChiTiets = dong,
            GhiChu = $"Nhập lại nguyên vật liệu do hủy hóa đơn HD{hoaDonId:D6}"
        });
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuNhapKho, soPhieu);
        return soPhieu;
    }
}
