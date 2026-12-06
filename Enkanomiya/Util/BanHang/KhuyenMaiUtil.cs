using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;
using static QuanLyNhaHangMVC.Util.Excel.ExcelDanhMucUtil;

namespace QuanLyNhaHangMVC.Util.BanHang;

// Quản lý bán hàng › Khuyến mại: quy tắc dùng chung cho trang quản lý, Excel và Thu ngân.
// Thu ngân chỉ thấy chương trình "Đang áp dụng" và hôm nay nằm trong Thời gian áp dụng (trống = không giới hạn).
public static class KhuyenMaiUtil
{
    public const string TienToMa = "KM";
    public const string DangApDung = "Đang áp dụng", TamDung = "Tạm dừng", ChuaDenNgay = "Chưa đến ngày", HetHan = "Hết hạn";
    public static readonly string[] CacTrangThai = [DangApDung, ChuaDenNgay, HetHan, TamDung];
    // Ô "Trạng thái" trong Excel chỉ nhận hai giá trị bật / tắt; Chưa đến ngày / Hết hạn do thời gian áp dụng tự suy ra.
    public static readonly string[] TrangThaiNhap = [DangApDung, TamDung];

    // Điều kiện "Thu ngân được chọn" (dùng trong truy vấn EF).
    public static Expression<Func<KhuyenMai, bool>> DangHieuLuc(DateTime ngay)
    {
        var d = ngay.Date;
        return x => x.DangApDung && (x.TuNgay == null || x.TuNgay <= d) && (x.DenNgay == null || x.DenNgay >= d);
    }

    public static string TrangThai(KhuyenMai k, DateTime? ngay = null)
    {
        var d = (ngay ?? DateTime.Today).Date;
        if (!k.DangApDung) return TamDung;
        if (k.TuNgay is DateTime tu && tu.Date > d) return ChuaDenNgay;
        if (k.DenNgay is DateTime den && den.Date < d) return HetHan;
        return DangApDung;
    }

    private static int SoCuaMa(string? ma) =>
        ma != null && ma.StartsWith(TienToMa, StringComparison.OrdinalIgnoreCase) && int.TryParse(ma[TienToMa.Length..], out var n) ? n : 0;

    public static async Task<string> MaTiepTheoAsync(NhaHangDbContext db, int congThem = 0)
    {
        var dsMa = await db.KhuyenMais.Where(x => x.Ma != null).Select(x => x.Ma).ToListAsync();
        return $"{TienToMa}{dsMa.Select(SoCuaMa).DefaultIfEmpty(0).Max() + 1 + congThem:D6}";
    }

    // Dữ liệu cũ (trước khi có mã): gán KM + số kế tiếp. NangCapCauTruc cũng gán bằng SQL; hàm này đề phòng CSDL tạo mới.
    public static async Task GanMaThieuAsync(NhaHangDbContext db)
    {
        var thieu = await db.KhuyenMais.Where(x => x.Ma == null || x.Ma == "").OrderBy(x => x.Id).ToListAsync();
        if (thieu.Count == 0) return;
        var so = (await db.KhuyenMais.Where(x => x.Ma != null).Select(x => x.Ma).ToListAsync()).Select(SoCuaMa).DefaultIfEmpty(0).Max();
        foreach (var k in thieu) k.Ma = $"{TienToMa}{++so:D6}";
        await db.SaveChangesAsync();
    }

    // Số hóa đơn đã dùng từng chương trình (mọi trạng thái hóa đơn) – chặn xóa chương trình đã dùng.
    public static async Task<Dictionary<int, int>> DemHoaDonAsync(NhaHangDbContext db) =>
        (await db.HoaDons.AsNoTracking().Where(x => x.KhuyenMaiId != null).Select(x => x.KhuyenMaiId!.Value).ToListAsync())
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

    // Kiểm tra một chương trình (popup và Excel dùng chung). dsCu: toàn bộ chương trình hiện có để kiểm tra trùng.
    public static List<string> KiemTra(string ma, string ten, decimal? tyLe, DateTime? tuNgay, DateTime? denNgay, string? ghiChu,
        IEnumerable<KhuyenMai> dsCu, int idBoQua)
    {
        var loi = new List<string>();
        if (ma.Length == 0) loi.Add("Mã khuyến mại là bắt buộc.");
        else if (ma.Length > 30 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi.Add("Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).");
        else if (dsCu.Any(x => x.Id != idBoQua && string.Equals(x.Ma, ma, StringComparison.OrdinalIgnoreCase))) loi.Add($"Mã khuyến mại \"{ma}\" đã tồn tại.");
        if (ten.Length == 0) loi.Add("Tên chương trình là bắt buộc.");
        else if (ten.Length > 150) loi.Add("Tên chương trình tối đa 150 ký tự.");
        else if (dsCu.FirstOrDefault(x => x.Id != idBoQua && string.Equals(x.Ten.Trim(), ten, StringComparison.OrdinalIgnoreCase)) is { } trung)
            loi.Add($"Tên chương trình đã dùng cho {trung.Ma} – {trung.Ten}.");
        if (tyLe == null) loi.Add("Tỷ lệ giảm là bắt buộc.");
        else if (tyLe <= 0 || tyLe > 100) loi.Add("Tỷ lệ giảm phải lớn hơn 0 và không quá 100%.");
        else if (decimal.Round(tyLe.Value, 2) != tyLe.Value) loi.Add("Tỷ lệ giảm tối đa 2 chữ số thập phân.");
        if (tuNgay is DateTime tu && denNgay is DateTime den && tu.Date > den.Date) loi.Add("Áp dụng từ ngày không được sau đến ngày.");
        if ((ghiChu ?? "").Length > 500) loi.Add("Ghi chú tối đa 500 ký tự.");
        return loi;
    }

    // ===================== EXCEL (file mẫu, xuất khẩu, nhập khẩu 3 bước) =====================
    public static readonly MauExcel Mau = new("Khuyến mại", "C55A11",
        "MẪU NHẬP KHẨU CHƯƠNG TRÌNH KHUYẾN MẠI – ENKANOMIYA (cột có dấu (*) là bắt buộc; chọn ô để xem hướng dẫn)", "chương trình khuyến mại",
    [
        new("MA", "Mã khuyến mại", true, 17, "Mã khuyến mại (*)|Không được trùng, VD KM000001. Mã đã có: cập nhật theo chế độ chọn khi nhập.", ["ma khuyen mai", "ma km", "ma ctkm", "ma"], DoDai: 30),
        new("TEN", "Tên chương trình", true, 36, "Tên chương trình (*)|Tên hiển thị cho Thu ngân chọn khi tính tiền, tối đa 150 ký tự, không trùng chương trình khác.", ["ten chuong trinh", "ten khuyen mai", "ten ctkm", "ten"], DoDai: 150),
        new("TYLE", "Tỷ lệ giảm (%)", true, 14, "Tỷ lệ giảm (%) (*)|Phần trăm giảm trên tiền hàng của hóa đơn, lớn hơn 0 và không quá 100, VD 10 hoặc 12,5.", ["ty le giam %", "ty le giam", "ty le %", "ty le", "giam gia %", "giam gia", "phan tram giam", "phan tram", "%"], Kieu: "so"),
        new("TUNGAY", "Áp dụng từ ngày", false, 15, "Áp dụng từ ngày|Ngày bắt đầu (dd/mm/yyyy). Để trống = áp dụng ngay.", ["ap dung tu ngay", "tu ngay", "ngay bat dau"], Kieu: "ngay"),
        new("DENNGAY", "Đến ngày", false, 15, "Đến ngày|Ngày kết thúc (dd/mm/yyyy), tính cả ngày này. Để trống = không giới hạn.", ["den ngay", "ngay ket thuc", "ap dung den ngay"], Kieu: "ngay"),
        new("TRANGTHAI", "Trạng thái", false, 16, "Trạng thái|Chọn Đang áp dụng hoặc Tạm dừng. Để trống: chương trình mới = Đang áp dụng, chương trình đã có giữ nguyên.", ["trang thai", "ap dung"], DanhSach: "DS_TrangThaiKM"),
        new("GHICHU", "Ghi chú", false, 40, "Ghi chú|Điều kiện, đối tượng áp dụng… tối đa 500 ký tự.", ["ghi chu", "dien giai", "mo ta"], DoDai: 500),
    ]);

    public static Dictionary<string, IEnumerable<string>> LayDanhSach() => new() { ["DS_TrangThaiKM"] = TrangThaiNhap };

    public static async Task<List<DongGhi>> TaoDongXuatAsync(NhaHangDbContext db) =>
        (await db.KhuyenMais.AsNoTracking().ToListAsync()).OrderBy(x => x.Ma).Select(k => new DongGhi
        {
            ["MA"] = k.Ma, ["TEN"] = k.Ten, ["TYLE"] = k.TyLe, ["TUNGAY"] = k.TuNgay, ["DENNGAY"] = k.DenNgay,
            ["TRANGTHAI"] = k.DangApDung ? DangApDung : TamDung, ["GHICHU"] = k.GhiChu
        }).ToList();

    private sealed record DongHopLe(DongKeHoach Dong, string Ma, KhuyenMai? Cu);

    public static async Task<KeHoach> LapKeHoachAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo) => (await LapAsync(db, dsDong, cheDo)).KeHoach;

    private static async Task<(KeHoach KeHoach, List<DongHopLe> HopLe)> LapAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo)
    {
        var kh = new KeHoach();
        var hopLe = new List<DongHopLe>();
        var dsCu = await db.KhuyenMais.ToListAsync();
        var theoMa = dsCu.Where(x => x.Ma != null).GroupBy(x => x.Ma!, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tenTrongFile = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var cd = GopDanhSachUtil.ChuanHoa(cheDo);
        foreach (var d in dsDong)
        {
            var dk = new DongKeHoach { SoDong = d.SoDong, GiaTri = d.GiaTri };
            kh.Dong.Add(dk);
            string G(string cot) => (d.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            var loi = new List<string>();
            var ma = KiemTraUtil.ChuanHoa(G("MA"), 40).ToUpperInvariant();
            var cu = ma.Length > 0 ? theoMa.GetValueOrDefault(ma) : null;
            if (ma.Length > 0 && !maTrongFile.Add(ma)) loi.Add($"Mã {ma} bị lặp trong file.");
            // Dòng cập nhật (mã đã có) được để trống Tên / Tỷ lệ = giữ giá trị cũ.
            var ten = KiemTraUtil.ChuanHoa(G("TEN"), 200);
            var tyLe = DocSo(G("TYLE"));
            if (G("TYLE").Length > 0 && tyLe == null) loi.Add("Tỷ lệ giảm phải là số.");
            var tu = DocNgay(G("TUNGAY")); var den = DocNgay(G("DENNGAY"));
            if (G("TUNGAY").Length > 0 && tu == null) loi.Add("Áp dụng từ ngày không đúng định dạng ngày/tháng/năm.");
            if (G("DENNGAY").Length > 0 && den == null) loi.Add("Đến ngày không đúng định dạng ngày/tháng/năm.");
            if (G("TRANGTHAI").Length > 0 && Khop(TrangThaiNhap, G("TRANGTHAI")) == null) loi.Add("Trạng thái chỉ nhận Đang áp dụng hoặc Tạm dừng.");
            var ghiDe = cu != null && cd == GopDanhSachUtil.GhiDe;
            var tenKt = ten.Length > 0 ? ten : cu?.Ten ?? "";
            var tyLeKt = tyLe ?? cu?.TyLe;
            var tuKt = tu ?? (ghiDe ? null : cu?.TuNgay); var denKt = den ?? (ghiDe ? null : cu?.DenNgay);
            loi.AddRange(KiemTra(ma, tenKt, tyLeKt, tuKt, denKt, G("GHICHU"), dsCu, cu?.Id ?? 0));
            if (tenKt.Length > 0 && tenTrongFile.TryGetValue(tenKt, out var maKhac) && maKhac != ma) loi.Add($"Tên chương trình bị lặp trong file (mã {maKhac}).");
            else if (tenKt.Length > 0) tenTrongFile[tenKt] = ma;
            if (loi.Count > 0) { dk.Loai = "loi"; dk.TinhTrang = string.Join(" ", loi.Distinct()); continue; }
            if (cu != null && cd == GopDanhSachUtil.BoQua) { dk.Loai = "bo-qua"; dk.TinhTrang = "Hợp lệ – đã có mã này, bỏ qua (không thay đổi)."; continue; }
            dk.TinhTrang = cu == null ? "Hợp lệ – thêm mới." : ghiDe
                ? "Hợp lệ – ghi đè chương trình đã có (ô trống trong file sẽ xóa thời gian áp dụng / ghi chú cũ)." : "Hợp lệ – cập nhật chương trình đã có.";
            hopLe.Add(new DongHopLe(dk, ma, cu));
        }
        return (kh, hopLe);
    }

    public static async Task<KeHoach> LuuAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo, int nhanVienId)
    {
        var (kh, hopLe) = await LapAsync(db, dsDong, cheDo);
        var ghiDe = GopDanhSachUtil.ChuanHoa(cheDo) == GopDanhSachUtil.GhiDe;
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var h in hopLe)
        {
            string G(string cot) => (h.Dong.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            var k = h.Cu;
            var moi = k == null;
            if (moi) { k = new KhuyenMai { Ma = h.Ma, DangApDung = true }; db.KhuyenMais.Add(k); }
            if (G("TEN").Length > 0) k!.Ten = KiemTraUtil.ChuanHoa(G("TEN"), 150);
            if (DocSo(G("TYLE")) is decimal tl) k!.TyLe = tl;
            k!.TuNgay = DocNgay(G("TUNGAY"))?.Date ?? (ghiDe ? null : k.TuNgay);
            k.DenNgay = DocNgay(G("DENNGAY"))?.Date ?? (ghiDe ? null : k.DenNgay);
            if (Khop(TrangThaiNhap, G("TRANGTHAI")) is string tt) k.DangApDung = tt == DangApDung;
            var gc = KiemTraUtil.ChuanHoa(G("GHICHU"), 500);
            k.GhiChu = gc.Length > 0 ? gc : ghiDe ? null : k.GhiChu;
            k.CapNhatLuc = DateTime.Now;
            await db.SaveChangesAsync();
            h.Dong.TinhTrang = moi ? "Nhập khẩu thành công – thêm mới." : "Nhập khẩu thành công – đã cập nhật.";
        }
        KhoUtil.GhiNhatKy(db, nhanVienId, "KhuyenMai", $"Nhập khẩu Excel: {hopLe.Count} chương trình khuyến mại");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return kh;
    }
}
