using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Util;

// Quỹ tiền (một mục trên menu, giống CUKCUK): Tiền mặt / Tiền gửi.
//  - Thu, chi tiền: phiếu thu / chi do Quản lý lập (GiaoDichQuy) + phiếu thu / hoàn tiền đặt cọc do Thu ngân lập (ThuTien, chỉ xem).
//  - Sổ chi tiết: mọi khoản làm tăng / giảm quỹ (gồm cả tiền bán hàng) kèm số dư đầu kỳ, phát sinh, số dư cuối kỳ.
public static class QuyTienUtil
{
    public const string TienMat = "Tiền mặt";
    public const string TienGui = "Tiền gửi";
    public static string TenQuy(string? ma) => ma == "TienGui" ? TienGui : TienMat;
    public static string MaQuy(string quy) => quy == TienGui ? "TienGui" : "TienMat";

    // Mục thu / chi gợi ý cho dòng chi tiết phiếu.
    public static readonly string[] MucThu = ["Thu khác", "Thu tiền bán hàng", "Thu tiền đặt cọc", "Thu nợ khách hàng", "Rút tiền gửi nhập quỹ", "Nộp tiền mặt vào tài khoản"];
    public static readonly string[] MucChi = ["Chi khác", "Chi mua nguyên vật liệu", "Chi lương, thưởng", "Chi điện, nước, internet", "Chi thuê mặt bằng", "Chi sửa chữa, bảo trì", "Hoàn tiền đặt cọc", "Nộp tiền mặt vào tài khoản", "Rút tiền gửi nhập quỹ"];

    // Tiền tố số chứng từ phiếu Quản lý lập: tiền mặt PT/PC, tiền gửi BC (báo có) / UNC (ủy nhiệm chi).
    public static string TienTo(string quy, string loai) => quy == TienGui ? (loai == "Thu" ? "BC" : "UNC") : (loai == "Thu" ? "PT" : "PC");

    // Số gợi ý theo Thiết lập hệ thống › Quy tắc đánh số chứng từ.
    public static Task<string> SoChungTuTiepTheoAsync(NhaHangDbContext db, string quy, string loai) =>
        HeThong.SoChungTuUtil.SoTiepTheoAsync(db, HeThong.SoChungTuUtil.LoaiCua(quy, loai));

    // Số chứng từ hiển thị của phiếu cũ (chưa có số): theo Id.
    public static string SoChungTu(GiaoDichQuy g) => g.SoChungTu ?? TienTo(g.Quy, g.Loai) + g.Id.ToString("D6");

    public sealed record DongPhieu(string Khoa, DateTime Ngay, string SoChungTu, string LoaiChungTu, string Loai, decimal SoTien,
        string DoiTuong, string LyDo, string NguoiLap, string TaiKhoan, bool TuDong, List<DongChiTiet> ChiTiet, int? TheId = null, ThongTinPhieu? Them = null);
    public sealed record DongChiTiet(string DienGiai, decimal SoTien, string MucThuChi, int? MucId = null);
    // Thông tin phiếu Quản lý lập (để mở Sửa / Xem / Nhân bản): loại phiếu, đối tượng nhân viên, địa chỉ, nhân viên chi/thu.
    public sealed record ThongTinPhieu(string LoaiPhieu, int? DoiTuongNhanVienId, int? MaTinh, int? MaXa, string? TenXa, string? DuongPho, string? DiaChi,
        int? NhanVienThucHienId, string NhanVienThucHien, string? TraNoCho = null);

    private static bool LaTienMat(string pt) => pt == TheNganHangUtil.PtTienMat;
    private static string HinhThucCoc(ThuTien t) => t.PhuongThuc == TheNganHangUtil.PtThe ? "bằng thẻ" : LaTienMat(t.PhuongThuc) ? "bằng tiền mặt" : "bằng chuyển khoản";

    // ===================== THU, CHI TIỀN =====================
    public static async Task<List<DongPhieu>> LayPhieuAsync(NhaHangDbContext db, string quy, DateTime tu, DateTime den)
    {
        var denHet = den.Date.AddDays(1);
        var nhanVien = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        var muc = await db.MucThuChis.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var ds = new List<DongPhieu>();

        var dsPhieu = await db.GiaoDichQuys.AsNoTracking().Include(x => x.ChiTiets).Include(x => x.TheNganHang)
            .Where(x => x.Quy == quy && x.Ngay >= tu.Date && x.Ngay < denHet).ToListAsync();
        // Phiếu chi trả nợ NCC: kèm danh sách phiếu nhập được trả (để báo khi xóa).
        var phanBo = await MuaHang.CongNoNhaCungCapUtil.LayPhanBoTheoPhieuChiAsync(db,
            dsPhieu.Where(x => x.LoaiPhieu == MuaHang.CongNoNhaCungCapUtil.LoaiPhieuTraNo).Select(x => x.Id));
        foreach (var g in dsPhieu)
        {
            var ct = g.ChiTiets.Count > 0
                ? g.ChiTiets.OrderBy(x => x.Id).Select(x => new DongChiTiet(x.DienGiai, x.SoTien, x.MucThuChiId is int m && muc.TryGetValue(m, out var tm) ? tm : x.MucThuChi ?? "", x.MucThuChiId)).ToList()
                : [new DongChiTiet(g.NoiDung, g.SoTien, g.Loai == "Thu" ? "Thu khác" : "Chi khác")];
            var loaiCt = quy == TienGui ? (g.Loai == "Thu" ? "Thu tiền gửi" : "Chi tiền gửi") : (g.Loai == "Thu" ? "Phiếu thu tiền mặt" : "Phiếu chi tiền mặt");
            // Phiếu chi tự sinh từ Mua hàng › Nhập hàng (thanh toán ngay): chỉ xem ở đây, sửa / xóa tại phiếu nhập hàng.
            var tuMuaHang = g.LoaiPhieu == MuaHang.NhapHangUtil.LoaiPhieuChiMuaHang;
            if (tuMuaHang) loaiCt += " (mua hàng)";
            var traNo = phanBo.GetValueOrDefault(g.Id);
            if (g.LoaiPhieu == MuaHang.CongNoNhaCungCapUtil.LoaiPhieuTraNo) loaiCt += " (trả nợ NCC)";
            ds.Add(new DongPhieu("q" + g.Id, g.Ngay, SoChungTu(g), loaiCt, g.Loai, g.SoTien, g.DoiTuong ?? "", g.NoiDung,
                g.NguoiLapId is int n ? nhanVien.GetValueOrDefault(n, "") : "", g.TheNganHang == null ? "" : TheNganHangUtil.TenHienThi(g.TheNganHang, ""), tuMuaHang, ct, g.TheNganHangId,
                new ThongTinPhieu(g.LoaiPhieu ?? "Khác", g.DoiTuongNhanVienId, g.MaTinh, g.MaXa, g.TenXa, g.DuongPho, g.DiaChi,
                    g.NhanVienThucHienId, g.NhanVienThucHienId is int th ? nhanVien.GetValueOrDefault(th, "") : "",
                    traNo == null ? null : string.Join(", ", traNo.Select(x => $"{x.SoPhieu} ({MuaHang.CongNoNhaCungCapUtil.Tien(x.SoTien)})")))));
        }

        // Phiếu thu / hoàn cọc và trả cọc dư của Thu ngân (chỉ xem).
        var qThu = db.ThuTiens.AsNoTracking().Include(x => x.TheNganHang).Include(x => x.KhachHang).Include(x => x.CaLamViec).ThenInclude(x => x!.NhanVien)
            .Include(x => x.DatCho).ThenInclude(x => x!.KhachHang)
            .Where(x => x.DatChoId != null || x.Loai.StartsWith("Cọc dư"))
            .Where(x => x.TaoLuc >= tu.Date && x.TaoLuc < denHet);
        qThu = quy == TienMat ? qThu.Where(x => x.PhuongThuc == TheNganHangUtil.PtTienMat) : qThu.Where(x => x.PhuongThuc != TheNganHangUtil.PtTienMat);
        foreach (var t in await qThu.ToListAsync())
        {
            var khach = t.DatCho?.KhachHang?.Ten ?? t.KhachHang?.Ten ?? "Khách lẻ";
            var laChi = t.SoTien < 0 || t.Loai == "Cọc dư trả khách";
            if (t.Loai == "Cọc dư khách không lấy") continue; // không phát sinh tiền
            var soTien = Math.Abs(t.Loai == "Cọc dư trả khách" ? t.TienTraLai : t.SoTien);
            string loaiCt, lyDo;
            if (t.Loai == "Hoàn cọc") { loaiCt = "Hoàn tiền đặt cọc " + HinhThucCoc(t); lyDo = $"Hoàn cọc cho {khach}"; }
            else if (t.Loai.StartsWith("Cọc dư")) { loaiCt = "Trả lại tiền cọc dư"; lyDo = $"Trả lại {khach} phần tiền cọc dư"; }
            else { loaiCt = "Thu đặt cọc " + HinhThucCoc(t); lyDo = $"{khach} đặt cọc đặt chỗ"; }
            var so = quy == TienGui ? "NTTK" + t.Id.ToString("D6") : (laChi ? "PCK" : "PTK") + t.Id.ToString("D6");
            ds.Add(new DongPhieu("t" + t.Id, t.TaoLuc, so, loaiCt, laChi ? "Chi" : "Thu", soTien, khach, lyDo, t.CaLamViec?.NhanVien?.HoTen ?? "",
                quy == TienGui ? TheNganHangUtil.TenHienThi(t.TheNganHang, t.PhuongThuc) : "", true,
                [new DongChiTiet(lyDo, soTien, laChi ? "Hoàn tiền đặt cọc" : "Thu tiền đặt cọc")]));
        }
        return ds.OrderByDescending(x => x.Ngay).ThenByDescending(x => x.SoChungTu).ToList();
    }

    // ===================== SỔ CHI TIẾT =====================
    public sealed record DongSo(DateTime Ngay, string SoChungTu, string DienGiai, string DoiTuong, string TaiKhoan, decimal Thu, decimal Chi, decimal Ton, string? Khoa);
    public sealed record SoChiTiet(decimal DauKy, decimal TongThu, decimal TongChi, decimal CuoiKy, List<DongSo> Dong);

    private sealed record PhatSinh(DateTime Ngay, string SoChungTu, string DienGiai, string DoiTuong, string TaiKhoan, int? TheId, decimal Thu, decimal Chi, string? Khoa);

    private static async Task<List<PhatSinh>> LayPhatSinhAsync(NhaHangDbContext db, string quy, DateTime? truoc, DateTime? tu, DateTime? den)
    {
        var ds = new List<PhatSinh>();
        var qThu = db.ThuTiens.AsNoTracking().Include(x => x.TheNganHang).Include(x => x.KhachHang).Include(x => x.DatCho).ThenInclude(x => x!.KhachHang).AsQueryable();
        var qPhieu = db.GiaoDichQuys.AsNoTracking().Include(x => x.TheNganHang).Where(x => x.Quy == quy);
        if (truoc is DateTime t0) { qThu = qThu.Where(x => x.TaoLuc < t0); qPhieu = qPhieu.Where(x => x.Ngay < t0); }
        if (tu is DateTime t1 && den is DateTime t2) { qThu = qThu.Where(x => x.TaoLuc >= t1 && x.TaoLuc < t2); qPhieu = qPhieu.Where(x => x.Ngay >= t1 && x.Ngay < t2); }
        qThu = quy == TienMat ? qThu.Where(x => x.PhuongThuc == TheNganHangUtil.PtTienMat) : qThu.Where(x => x.PhuongThuc != TheNganHangUtil.PtTienMat);
        foreach (var t in await qThu.ToListAsync())
        {
            if (t.Loai == "Cọc dư khách không lấy") continue;
            var khach = t.DatCho?.KhachHang?.Ten ?? t.KhachHang?.Ten ?? "Khách lẻ";
            decimal thu = 0, chi = 0;
            string dienGiai;
            string so;
            if (t.Loai == "Cọc dư trả khách") { chi = t.TienTraLai; dienGiai = "Trả lại tiền cọc dư"; so = "PCK" + t.Id.ToString("D6"); }
            else if (t.SoTien < 0) { chi = -t.SoTien; dienGiai = "Hoàn tiền đặt cọc"; so = (quy == TienGui ? "NTTK" : "PCK") + t.Id.ToString("D6"); }
            else if (t.DatChoId != null) { thu = t.SoTien; dienGiai = "Thu tiền đặt cọc"; so = (quy == TienGui ? "NTTK" : "PTK") + t.Id.ToString("D6"); }
            else { thu = t.SoTien; dienGiai = "Thu tiền bán hàng"; so = t.HoaDonId is int hd ? "HD" + hd.ToString("D6") : "PTK" + t.Id.ToString("D6"); }
            ds.Add(new PhatSinh(t.TaoLuc, so, dienGiai, khach, quy == TienGui ? TheNganHangUtil.TenHienThi(t.TheNganHang, t.PhuongThuc) : "", t.TheNganHangId,
                thu, chi, t.HoaDonId is int h ? "h" + h : t.DatChoId != null || t.Loai.StartsWith("Cọc dư") ? "t" + t.Id : null));
        }
        foreach (var g in await qPhieu.ToListAsync())
            ds.Add(new PhatSinh(g.Ngay, SoChungTu(g), g.NoiDung, g.DoiTuong ?? "", g.TheNganHang == null ? "" : TheNganHangUtil.TenHienThi(g.TheNganHang, ""),
                g.TheNganHangId, g.Loai == "Thu" ? g.SoTien : 0, g.Loai == "Chi" ? g.SoTien : 0, "q" + g.Id));
        return ds;
    }

    public static async Task<SoChiTiet> LaySoChiTietAsync(NhaHangDbContext db, string quy, DateTime tu, DateTime den, string? the)
    {
        bool Loc(PhatSinh p) => quy != TienGui || string.IsNullOrEmpty(the) || (the == "0" ? p.TheId == null : int.TryParse(the, out var id) && p.TheId == id);
        var truoc = (await LayPhatSinhAsync(db, quy, tu.Date, null, null)).Where(Loc).ToList();
        var trong = (await LayPhatSinhAsync(db, quy, null, tu.Date, den.Date.AddDays(1))).Where(Loc).OrderBy(x => x.Ngay).ThenBy(x => x.SoChungTu).ToList();
        // Số dư ban đầu (Thiết lập hệ thống › Nhập số dư ban đầu) cộng vào đầu kỳ của mọi kỳ xem.
        var dauKy = truoc.Sum(x => x.Thu - x.Chi) + await LaySoDuBanDauAsync(db, quy, the);
        var ton = dauKy;
        var dong = new List<DongSo>();
        foreach (var p in trong)
        {
            ton += p.Thu - p.Chi;
            dong.Add(new DongSo(p.Ngay, p.SoChungTu, p.DienGiai, p.DoiTuong, p.TaiKhoan, p.Thu, p.Chi, ton, p.Khoa));
        }
        return new SoChiTiet(dauKy, trong.Sum(x => x.Thu), trong.Sum(x => x.Chi), ton, dong);
    }

    // Số dư ban đầu của quỹ: tiền mặt một dòng; tiền gửi theo tài khoản ("" = tất cả, "0" = không gắn tài khoản → 0).
    public static async Task<decimal> LaySoDuBanDauAsync(NhaHangDbContext db, string quy, string? the)
    {
        var q = db.SoDuBanDaus.AsNoTracking();
        if (quy == TienMat) return await q.Where(x => x.Loai == SoDuBanDau.TienMat).SumAsync(x => (decimal?)x.SoTien) ?? 0;
        q = q.Where(x => x.Loai == SoDuBanDau.TienGui);
        if (string.IsNullOrEmpty(the)) return await q.SumAsync(x => (decimal?)x.SoTien) ?? 0;
        if (!int.TryParse(the, out var id) || id == 0) return 0;
        return await q.Where(x => x.TheNganHangId == id).SumAsync(x => (decimal?)x.SoTien) ?? 0;
    }

    // ===================== XUẤT EXCEL =====================
    private static readonly KieuChu Chu = new(Co: 11);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true), Nen: "D9E1F2", Vien: true, CanhNgang: "center", XuongDong: true);
    private static readonly KieuO KieuChuO = new(Chu, Vien: true);
    private static readonly KieuO KieuTien = new(Chu, Vien: true, CanhNgang: "right", DinhDangSo: "#,##0");
    private static readonly KieuO KieuNgay = new(Chu, Vien: true, CanhNgang: "center", DinhDangSo: "dd/mm/yyyy hh:mm");
    private static readonly KieuO KieuTongChu = new(new KieuChu(Dam: true), Nen: "F2F2F2", Vien: true);
    private static readonly KieuO KieuTongTien = new(new KieuChu(Dam: true), Nen: "F2F2F2", Vien: true, CanhNgang: "right", DinhDangSo: "#,##0");

    private static TrangGhi DauTrang(SoGhi so, string tenTrang, string tieuDe, string phu, string tenNhaHang, string[] cot, double[] rong)
    {
        var t = so.ThemTrang(tenTrang);
        t.Ghi(1, 1, tenNhaHang, new KieuO(new KieuChu(Dam: true)));
        t.Ghi(2, 1, tieuDe, new KieuO(new KieuChu(Dam: true, Co: 15, Mau: "1F4E79"), CanhNgang: "center"));
        t.Gop(2, 1, 2, cot.Length);
        t.Ghi(3, 1, phu, new KieuO(new KieuChu(Nghieng: true), CanhNgang: "center"));
        t.Gop(3, 1, 3, cot.Length);
        for (var c = 0; c < cot.Length; c++) { t.Ghi(5, c + 1, cot[c], KieuTieuDe); t.DoRongCot(c + 1, rong[c]); }
        t.ChieuCaoDong(5, 30);
        t.CoDinh(5, 0);
        return t;
    }

    public static byte[] XuatPhieu(List<DongPhieu> ds, string quy, DateTime tu, DateTime den, string tenNhaHang)
    {
        var so = new SoGhi(Chu);
        var t = DauTrang(so, "Thu chi " + quy.ToLower(), $"THU, CHI {quy.ToUpper()}", $"Từ ngày {tu:dd/MM/yyyy} đến ngày {den:dd/MM/yyyy}", tenNhaHang,
            ["Ngày chứng từ", "Số chứng từ", "Loại chứng từ", "Số tiền", "Đối tượng", "Lý do", "Người lập", "Tài khoản"], [18, 14, 30, 15, 24, 40, 20, 26]);
        var dong = 6;
        foreach (var x in ds)
        {
            t.GhiSo(dong, 1, x.Ngay.ToOADate(), KieuNgay); t.Ghi(dong, 2, x.SoChungTu, KieuChuO); t.Ghi(dong, 3, x.LoaiChungTu, KieuChuO);
            t.GhiSo(dong, 4, (double)(x.Loai == "Chi" ? -x.SoTien : x.SoTien), KieuTien); t.Ghi(dong, 5, x.DoiTuong, KieuChuO);
            t.Ghi(dong, 6, x.LyDo, KieuChuO); t.Ghi(dong, 7, x.NguoiLap, KieuChuO); t.Ghi(dong, 8, x.TaiKhoan, KieuChuO);
            dong++;
        }
        t.Ghi(dong, 1, $"Tổng thu {ds.Where(x => x.Loai == "Thu").Sum(x => x.SoTien):N0} · Tổng chi {ds.Where(x => x.Loai == "Chi").Sum(x => x.SoTien):N0} ({ds.Count} chứng từ)", KieuTongChu);
        t.Gop(dong, 1, dong, 8);
        return so.Xuat();
    }

    public static byte[] XuatSo(SoChiTiet s, string quy, DateTime tu, DateTime den, string tenTaiKhoan, string tenNhaHang)
    {
        var so = new SoGhi(Chu);
        var coTk = quy == TienGui;
        string[] cot = coTk ? ["Ngày", "Số chứng từ", "Diễn giải", "Đối tượng", "Tài khoản", "Thu", "Chi", "Tồn"] : ["Ngày", "Số chứng từ", "Diễn giải", "Đối tượng", "Thu", "Chi", "Tồn"];
        double[] rong = coTk ? [18, 14, 30, 24, 26, 15, 15, 16] : [18, 14, 34, 26, 15, 15, 16];
        var t = DauTrang(so, "Sổ chi tiết", $"SỔ CHI TIẾT {quy.ToUpper()}", $"Từ ngày {tu:dd/MM/yyyy} đến ngày {den:dd/MM/yyyy}" + (coTk ? $" · Tài khoản: {tenTaiKhoan}" : ""), tenNhaHang, cot, rong);
        var cThu = coTk ? 6 : 5;
        var dong = 6;
        t.Ghi(dong, 1, "Số dư đầu kỳ", KieuTongChu); t.Gop(dong, 1, dong, cThu - 1);
        for (var c = 2; c < cThu; c++) t.DatKieu(dong, c, KieuTongChu);
        t.Ghi(dong, cThu, "", KieuTongChu); t.Ghi(dong, cThu + 1, "", KieuTongChu); t.GhiSo(dong, cThu + 2, (double)s.DauKy, KieuTongTien);
        dong++;
        foreach (var x in s.Dong)
        {
            t.GhiSo(dong, 1, x.Ngay.ToOADate(), KieuNgay); t.Ghi(dong, 2, x.SoChungTu, KieuChuO); t.Ghi(dong, 3, x.DienGiai, KieuChuO); t.Ghi(dong, 4, x.DoiTuong, KieuChuO);
            if (coTk) t.Ghi(dong, 5, x.TaiKhoan, KieuChuO);
            if (x.Thu != 0) t.GhiSo(dong, cThu, (double)x.Thu, KieuTien); else t.Ghi(dong, cThu, "", KieuChuO);
            if (x.Chi != 0) t.GhiSo(dong, cThu + 1, (double)x.Chi, KieuTien); else t.Ghi(dong, cThu + 1, "", KieuChuO);
            t.GhiSo(dong, cThu + 2, (double)x.Ton, KieuTien);
            dong++;
        }
        t.Ghi(dong, 1, "Cộng phát sinh", KieuTongChu); t.Gop(dong, 1, dong, cThu - 1);
        for (var c = 2; c < cThu; c++) t.DatKieu(dong, c, KieuTongChu);
        t.GhiSo(dong, cThu, (double)s.TongThu, KieuTongTien); t.GhiSo(dong, cThu + 1, (double)s.TongChi, KieuTongTien); t.Ghi(dong, cThu + 2, "", KieuTongChu);
        dong++;
        t.Ghi(dong, 1, "Số dư cuối kỳ", KieuTongChu); t.Gop(dong, 1, dong, cThu - 1);
        for (var c = 2; c < cThu; c++) t.DatKieu(dong, c, KieuTongChu);
        t.Ghi(dong, cThu, "", KieuTongChu); t.Ghi(dong, cThu + 1, "", KieuTongChu); t.GhiSo(dong, cThu + 2, (double)s.CuoiKy, KieuTongTien);
        return so.Xuat();
    }
}
