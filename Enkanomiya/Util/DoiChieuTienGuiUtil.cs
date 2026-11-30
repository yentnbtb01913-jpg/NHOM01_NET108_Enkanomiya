using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Util;

// Quỹ tiền › Tiền gửi › Đối chiếu: lấy các khoản thu không bằng tiền mặt (thẻ, QR/chuyển khoản),
// đánh dấu đã đối chiếu với sao kê ngân hàng, xuất Excel, và dựng dữ liệu popup hóa đơn / phiếu thu cọc.
public static class DoiChieuTienGuiUtil
{
    public const string TienMat = "Tiền mặt";
    public const string TrangThaiChua = "chua";
    public const string TrangThaiDa = "da";
    public const string TrangThaiTatCa = "tatca";

    public sealed record DieuKien(DateTime TuNgay, DateTime DenNgay, string? The, string TrangThai);

    public sealed record DongDoiChieu(int Id, string SoChungTu, string LoaiGiaoDich, string The, DateTime NgayGio, decimal SoTien,
        bool DaDoiChieu, string? NguoiDoiChieu, DateTime? DoiChieuLuc, int? HoaDonId, string PhuongThuc, string? NguoiThu);

    // Đọc điều kiện lọc từ query string; ngày sai hoặc đảo ngược thì đưa về hôm nay / đổi chỗ.
    public static DieuKien ChuanHoa(DateTime? tuNgay, DateTime? denNgay, string? the, string? trangThai)
    {
        var tu = (tuNgay ?? DateTime.Today).Date;
        var den = (denNgay ?? tu).Date;
        if (den < tu) (tu, den) = (den, tu);
        var tt = trangThai is TrangThaiDa or TrangThaiTatCa ? trangThai : TrangThaiChua;
        return new DieuKien(tu, den, string.IsNullOrWhiteSpace(the) ? null : the.Trim(), tt);
    }

    public static async Task<List<DongDoiChieu>> LayDanhSachAsync(NhaHangDbContext db, DieuKien dk)
    {
        var denHet = dk.DenNgay.AddDays(1);
        var q = db.ThuTiens.AsNoTracking()
            .Include(x => x.TheNganHang)
            .Include(x => x.CaLamViec).ThenInclude(x => x!.NhanVien)
            .Where(x => x.PhuongThuc != TienMat && x.TaoLuc >= dk.TuNgay && x.TaoLuc < denHet);
        if (dk.The == "0") q = q.Where(x => x.TheNganHangId == null);
        else if (int.TryParse(dk.The, out var theId)) q = q.Where(x => x.TheNganHangId == theId);
        if (dk.TrangThai == TrangThaiChua) q = q.Where(x => !x.DaDoiChieu);
        else if (dk.TrangThai == TrangThaiDa) q = q.Where(x => x.DaDoiChieu);
        var ds = await q.OrderBy(x => x.TaoLuc).ThenBy(x => x.Id).ToListAsync();

        var dsNguoi = ds.Where(x => x.NguoiDoiChieuId != null).Select(x => x.NguoiDoiChieuId!.Value).Distinct().ToList();
        var tenNguoi = dsNguoi.Count == 0 ? new Dictionary<int, string>()
            : await db.NhanViens.AsNoTracking().Where(x => dsNguoi.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.HoTen);

        return ds.Select(x => new DongDoiChieu(x.Id, TheNganHangUtil.SoChungTu(x), TenLoai(x.Loai),
            TheNganHangUtil.TenHienThi(x.TheNganHang, x.PhuongThuc), x.TaoLuc, x.SoTien, x.DaDoiChieu,
            x.NguoiDoiChieuId is int n ? tenNguoi.GetValueOrDefault(n) : null, x.DoiChieuLuc, x.HoaDonId, x.PhuongThuc,
            x.CaLamViec?.NhanVien?.HoTen)).ToList();
    }

    // "Bán hàng (khách không lấy tiền thừa)" vẫn là bán hàng trên lưới đối chiếu.
    public static string TenLoai(string loai) => loai.StartsWith("Bán hàng") ? "Bán hàng" : TheNganHangUtil.TenLoaiGiaoDich(loai);

    // Đánh dấu / bỏ đánh dấu đối chiếu. Chỉ tác động khoản không phải tiền mặt và đang ở trạng thái ngược lại.
    public static async Task<int> DatTrangThaiAsync(NhaHangDbContext db, IEnumerable<int> dsId, bool daDoiChieu, int? nhanVienId)
    {
        var ids = dsId.Distinct().ToList();
        if (ids.Count == 0) return 0;
        var ds = await db.ThuTiens.Where(x => ids.Contains(x.Id) && x.PhuongThuc != TienMat && x.DaDoiChieu != daDoiChieu).ToListAsync();
        var luc = DateTime.Now;
        foreach (var t in ds)
        {
            t.DaDoiChieu = daDoiChieu;
            t.DoiChieuLuc = daDoiChieu ? luc : null;
            t.NguoiDoiChieuId = daDoiChieu ? nhanVienId : null;
        }
        return ds.Count;
    }

    // ===================== POPUP HÓA ĐƠN / PHIẾU THU =====================
    public static async Task<object?> ChiTietHoaDonAsync(NhaHangDbContext db, int hoaDonId)
    {
        var h = await db.HoaDons.AsNoTracking()
            .Include(x => x.DonHang).ThenInclude(x => x.BanAn)
            .Include(x => x.DonHang).ThenInclude(x => x.KhachHang)
            .Include(x => x.DonHang).ThenInclude(x => x.NhanVien)
            .Include(x => x.DonHang).ThenInclude(x => x.ChiTiets).ThenInclude(x => x.MonAn)
            .FirstOrDefaultAsync(x => x.Id == hoaDonId);
        if (h == null) return null;
        var bangGhep = await GhepOrderUtil.LayBanGhepAsync(db, [h.DonHangId]);
        var dsThu = await db.ThuTiens.AsNoTracking().Include(x => x.TheNganHang).Include(x => x.CaLamViec).ThenInclude(x => x!.NhanVien)
            .Where(x => x.HoaDonId == h.Id).OrderBy(x => x.TaoLuc).ToListAsync();
        var dong = h.DonHang.ChiTiets.Where(x => x.TrangThai != "Đã hủy" && x.SoLuongTinhTien > 0).OrderBy(x => x.Id)
            .Select((x, i) => new
            {
                stt = i + 1, ten = x.MonAn?.Ten ?? "", soLuong = x.SoLuongTinhTien, donGia = x.DonGia,
                tienHang = x.ThanhTien, tienKm = x.TienGiam, thanhTien = x.ThanhTien - x.TienGiam,
                ghiChu = x.KieuGiam != null ? TinhTienUtil.MoTaGiam(x) + (string.IsNullOrEmpty(x.GhiChu) ? "" : " · " + x.GhiChu) : x.GhiChu
            }).ToList();
        var ban = h.DonHang.BanAn == null ? (h.DonHang.MangVe ? "Mang về" : "") : "Bàn " + GhepOrderUtil.NoiSoBan(h.DonHang, bangGhep);
        return new
        {
            loai = "hoaDon", so = "HD" + h.Id.ToString("D6"), maOrder = h.DonHang.Ma, lapLuc = h.LapLuc,
            gioVao = h.DonHang.TaoLuc, thanhToanLuc = h.DonHang.ThanhToanLuc,
            thuNgan = dsThu.Select(x => x.CaLamViec?.NhanVien?.HoTen).FirstOrDefault(x => !string.IsNullOrEmpty(x)) ?? "",
            phucVu = h.DonHang.NhanVien?.HoTen ?? "", ban, soNguoi = h.DonHang.SoNguoi,
            khach = h.DonHang.KhachHang?.Ten ?? "Khách lẻ", dienThoai = h.DonHang.KhachHang?.DienThoai ?? "",
            trangThai = h.TrangThai, dong,
            tienHang = h.TienHang, giamGia = h.GiamGia, phiDichVu = h.PhiDichVu, thue = h.Thue, tienCoc = h.TienCoc,
            phaiThu = h.PhaiThu, daThu = h.DaThu,
            khachTra = dsThu.Select(x => new
            {
                phuongThuc = x.PhuongThuc == TienMat ? TienMat : TheNganHangUtil.TenHienThi(x.TheNganHang, x.PhuongThuc),
                soTien = x.SoTien, tienKhachDua = x.TienKhachDua, tienTraLai = x.TienTraLai, luc = x.TaoLuc, daDoiChieu = x.DaDoiChieu
            })
        };
    }

    public static async Task<object?> ChiTietPhieuThuAsync(NhaHangDbContext db, int thuTienId)
    {
        var t = await db.ThuTiens.AsNoTracking().Include(x => x.TheNganHang).Include(x => x.KhachHang)
            .Include(x => x.CaLamViec).ThenInclude(x => x!.NhanVien)
            .Include(x => x.DatCho).ThenInclude(x => x!.KhachHang)
            .Include(x => x.DatCho).ThenInclude(x => x!.BanAn)
            .FirstOrDefaultAsync(x => x.Id == thuTienId);
        if (t == null) return null;
        string? nguoiDoiChieu = null;
        if (t.NguoiDoiChieuId is int n) nguoiDoiChieu = await db.NhanViens.Where(x => x.Id == n).Select(x => x.HoTen).FirstOrDefaultAsync();
        var khach = t.DatCho?.KhachHang ?? t.KhachHang;
        return new
        {
            loai = "phieuThu", so = TheNganHangUtil.SoChungTu(t), loaiGiaoDich = TenLoai(t.Loai), luc = t.TaoLuc,
            nguoiThu = t.CaLamViec?.NhanVien?.HoTen ?? "", khach = khach?.Ten ?? "Khách lẻ", dienThoai = khach?.DienThoai ?? "",
            maDatCho = t.DatChoId is int dc ? "DC" + dc.ToString("D6") : "", gioDen = t.DatCho?.GioDen, soNguoi = t.DatCho?.SoNguoi,
            ban = t.DatCho?.BanAn == null ? "" : "Bàn " + t.DatCho.BanAn.SoBan,
            phuongThuc = t.PhuongThuc, the = TheNganHangUtil.TenHienThi(t.TheNganHang, t.PhuongThuc), soTien = t.SoTien,
            dienGiai = t.SoTien < 0 ? "Hoàn trả tiền đặt cọc cho khách" : t.Loai.StartsWith("Bán hàng") ? "Thu tiền bán hàng" : t.DatChoId != null ? "Thu tiền đặt cọc giữ chỗ" : t.Loai,
            daDoiChieu = t.DaDoiChieu, doiChieuLuc = t.DoiChieuLuc, nguoiDoiChieu
        };
    }

    // ===================== XUẤT EXCEL =====================
    private static readonly KieuChu Chu = new(Co: 11);
    private static readonly KieuO KieuTieuDeCot = new(new KieuChu(Dam: true), Nen: "D9E1F2", Vien: true, CanhNgang: "center", XuongDong: true);
    private static readonly KieuO KieuO_ = new(Chu, Vien: true);
    private static readonly KieuO KieuGiua = new(Chu, Vien: true, CanhNgang: "center");
    private static readonly KieuO KieuTien = new(Chu, Vien: true, CanhNgang: "right", DinhDangSo: "#,##0");
    private static readonly KieuO KieuNgay = new(Chu, Vien: true, CanhNgang: "center", DinhDangSo: "dd/mm/yyyy hh:mm");
    private static readonly KieuO KieuTong = new(new KieuChu(Dam: true), Nen: "F2F2F2", Vien: true, CanhNgang: "right", DinhDangSo: "#,##0");
    private static readonly KieuO KieuTongChu = new(new KieuChu(Dam: true), Nen: "F2F2F2", Vien: true);

    public static byte[] XuatExcel(List<DongDoiChieu> ds, DieuKien dk, string tenThe, string tenNhaHang)
    {
        var so = new SoGhi(Chu);
        var t = so.ThemTrang("Đối chiếu tiền gửi");
        var coDaDoiChieu = dk.TrangThai != TrangThaiChua;
        string[] tieuDe = coDaDoiChieu
            ? ["STT", "Số chứng từ", "Loại giao dịch", "Loại thẻ / Tài khoản", "Ngày giờ", "Số tiền", "Đã đối chiếu", "Người đối chiếu", "Thời điểm đối chiếu", "Người thu"]
            : ["STT", "Số chứng từ", "Loại giao dịch", "Loại thẻ / Tài khoản", "Ngày giờ", "Số tiền", "Đã đối chiếu", "Người thu"];
        double[] rong = coDaDoiChieu ? [6, 14, 18, 30, 18, 15, 12, 22, 18, 22] : [6, 14, 18, 30, 18, 15, 12, 22];
        var soCot = tieuDe.Length;

        t.Ghi(1, 1, tenNhaHang, new KieuO(new KieuChu(Dam: true)));
        t.Ghi(2, 1, "ĐỐI CHIẾU TIỀN GỬI", new KieuO(new KieuChu(Dam: true, Co: 15, Mau: "1F4E79"), CanhNgang: "center"));
        t.Gop(2, 1, 2, soCot);
        var trangThai = dk.TrangThai switch { TrangThaiDa => "Đã đối chiếu", TrangThaiTatCa => "Tất cả", _ => "Chưa đối chiếu" };
        t.Ghi(3, 1, $"Từ ngày {dk.TuNgay:dd/MM/yyyy} đến ngày {dk.DenNgay:dd/MM/yyyy} · Loại thẻ: {tenThe} · Trạng thái: {trangThai}",
            new KieuO(new KieuChu(Nghieng: true), CanhNgang: "center"));
        t.Gop(3, 1, 3, soCot);
        for (var c = 0; c < soCot; c++) { t.Ghi(5, c + 1, tieuDe[c], KieuTieuDeCot); t.DoRongCot(c + 1, rong[c]); }
        t.ChieuCaoDong(5, 30);

        var dong = 6;
        foreach (var (x, i) in ds.Select((x, i) => (x, i)))
        {
            t.GhiSo(dong, 1, i + 1, KieuGiua);
            t.Ghi(dong, 2, x.SoChungTu, KieuO_);
            t.Ghi(dong, 3, x.LoaiGiaoDich, KieuO_);
            t.Ghi(dong, 4, x.The, KieuO_);
            t.GhiSo(dong, 5, x.NgayGio.ToOADate(), KieuNgay);
            t.GhiSo(dong, 6, (double)x.SoTien, KieuTien);
            t.Ghi(dong, 7, x.DaDoiChieu ? "Có" : "Không", KieuGiua);
            if (coDaDoiChieu)
            {
                t.Ghi(dong, 8, x.NguoiDoiChieu ?? "", KieuO_);
                if (x.DoiChieuLuc is DateTime luc) t.GhiSo(dong, 9, luc.ToOADate(), KieuNgay); else t.Ghi(dong, 9, "", KieuO_);
                t.Ghi(dong, 10, x.NguoiThu ?? "", KieuO_);
            }
            else t.Ghi(dong, 8, x.NguoiThu ?? "", KieuO_);
            dong++;
        }
        t.Ghi(dong, 1, $"Tổng cộng ({ds.Count} giao dịch)", KieuTongChu);
        t.Gop(dong, 1, dong, 5);
        for (var c = 2; c <= 5; c++) t.DatKieu(dong, c, KieuTongChu);
        if (ds.Count > 0) t.GhiCongThuc(dong, 6, $"SUM({TrangGhi.DiaChi(6, 6)}:{TrangGhi.DiaChi(dong - 1, 6)})", KieuTong);
        else t.GhiSo(dong, 6, 0, KieuTong);
        for (var c = 7; c <= soCot; c++) t.Ghi(dong, c, "", KieuTongChu);
        t.Ghi(dong + 2, 1, $"Xuất lúc {DateTime.Now:dd/MM/yyyy HH:mm}", new KieuO(new KieuChu(Nghieng: true, Mau: "595959")));
        t.CoDinh(5, 0);
        return so.Xuat();
    }

    // Hóa đơn chi tiết (popup) ra Excel.
    public static byte[] XuatHoaDon(dynamic hd, string tenNhaHang)
    {
        var so = new SoGhi(Chu);
        var t = so.ThemTrang("Hóa đơn");
        t.Ghi(1, 1, tenNhaHang, new KieuO(new KieuChu(Dam: true)));
        t.Ghi(2, 1, "HÓA ĐƠN BÁN HÀNG", new KieuO(new KieuChu(Dam: true, Co: 15, Mau: "1F4E79"), CanhNgang: "center"));
        t.Gop(2, 1, 2, 7);
        t.Ghi(3, 1, $"Số: {hd.so}  ·  Order: {hd.maOrder}", new KieuO(Chu, CanhNgang: "center"));
        t.Gop(3, 1, 3, 7);
        DateTime gioVao = hd.gioVao; DateTime? thanhToan = hd.thanhToanLuc;
        t.Ghi(4, 1, $"Ngày: {gioVao:dd/MM/yyyy}  ·  Giờ vào: {gioVao:HH:mm}  ·  Thanh toán: {(thanhToan is DateTime tt ? tt.ToString("HH:mm") : "--")}", new KieuO(Chu, CanhNgang: "center"));
        t.Gop(4, 1, 4, 7);
        t.Ghi(5, 1, $"Thu ngân: {hd.thuNgan}  ·  {hd.ban}  ·  Khách hàng: {hd.khach}", new KieuO(Chu, CanhNgang: "center"));
        t.Gop(5, 1, 5, 7);
        string[] tieuDe = ["STT", "Tên món", "SL", "Đơn giá", "Tiền hàng", "Tiền KM", "Thành tiền"];
        double[] rong = [6, 34, 7, 14, 15, 13, 15];
        for (var c = 0; c < 7; c++) { t.Ghi(7, c + 1, tieuDe[c], KieuTieuDeCot); t.DoRongCot(c + 1, rong[c]); }
        var dong = 8;
        foreach (var d in hd.dong)
        {
            t.GhiSo(dong, 1, (int)d.stt, KieuGiua);
            t.Ghi(dong, 2, (string)d.ten, KieuO_);
            t.GhiSo(dong, 3, (int)d.soLuong, KieuGiua);
            t.GhiSo(dong, 4, (double)(decimal)d.donGia, KieuTien);
            t.GhiSo(dong, 5, (double)(decimal)d.tienHang, KieuTien);
            t.GhiSo(dong, 6, (double)(decimal)d.tienKm, KieuTien);
            t.GhiSo(dong, 7, (double)(decimal)d.thanhTien, KieuTien);
            dong++;
        }
        dong++;
        void Tong(string nhan, decimal giaTri)
        {
            t.Ghi(dong, 5, nhan, KieuTongChu); t.Gop(dong, 5, dong, 6); t.DatKieu(dong, 6, KieuTongChu);
            t.GhiSo(dong, 7, (double)giaTri, KieuTong); dong++;
        }
        Tong("Tổng tiền hàng", (decimal)hd.tienHang);
        if ((decimal)hd.giamGia != 0) Tong("Giảm giá", -(decimal)hd.giamGia);
        if ((decimal)hd.phiDichVu != 0) Tong("Phí dịch vụ", (decimal)hd.phiDichVu);
        if ((decimal)hd.thue != 0) Tong("Thuế", (decimal)hd.thue);
        if ((decimal)hd.tienCoc != 0) Tong("Trừ tiền cọc", -(decimal)hd.tienCoc);
        Tong("Tổng thanh toán", (decimal)hd.phaiThu);
        foreach (var k in hd.khachTra) Tong("Khách trả - " + (string)k.phuongThuc, (decimal)k.soTien);
        return so.Xuat();
    }
}
