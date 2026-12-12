using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Nhập khẩu dòng chi tiết cho popup Phiếu xuất kho / Phiếu chuyển kho (nút Nhập khẩu): file mẫu kiểu CUKCUK
// (ghi chú vàng khi chọn ô, mũi tên chọn ở cột Kho / ĐVT, cột rộng vừa nhập) và đọc file thành các dòng để đổ vào lưới.
public static class ExcelPhieuKhoUtil
{
    public sealed record Cot(string Ma, string TieuDe, bool BatBuoc, double DoRong, string GoiY, string[] BiDanh);

    private static readonly Cot CotMa = new("MA", "Mã NVL", true, 16, "Mã NVL (*)|Mã nguyên vật liệu trong Danh mục › Nguyên vật liệu, VD NVL001. Chọn trong danh sách hoặc gõ mã.", ["ma nvl", "ma", "ma nguyen vat lieu"]);
    private static readonly Cot CotTen = new("TEN", "Tên nguyên vật liệu", false, 32, "Tên NVL|Chỉ để đối chiếu, hệ thống lấy theo Mã NVL.", ["ten nguyen vat lieu", "ten nvl", "nguyen vat lieu", "ten"]);
    private static readonly Cot CotDvt = new("DVT", "ĐVT", false, 12, "ĐVT|Đơn vị tính chính hoặc đơn vị chuyển đổi đã khai báo của NVL. Bỏ trống = ĐVT chính.", ["dvt", "don vi tinh", "don vi"]);
    private static readonly Cot CotSl = new("SL", "Số lượng", true, 13, "Số lượng (*)|Số lớn hơn 0, theo đơn vị ở cột ĐVT.", ["so luong", "sl"]);
    private static readonly Cot CotGc = new("GHICHU", "Ghi chú", false, 28, "Ghi chú|Tối đa 250 ký tự.", ["ghi chu"]);

    public static IReadOnlyList<Cot> CacCot(bool chuyenKho) => chuyenKho
        ? [CotMa, CotTen,
            new("KHO", "Xuất tại kho", true, 20, "Xuất tại kho (*)|Chọn kho xuất trong danh sách (Thiết lập hệ thống › Kho).", ["xuat tai kho", "kho xuat"]),
            new("KHONHAP", "Nhập tại kho", true, 20, "Nhập tại kho (*)|Chọn kho nhập, khác kho xuất.", ["nhap tai kho", "kho nhap"]),
            CotDvt, CotSl,
            new("HSD", "Hạn sử dụng", false, 14, "Hạn sử dụng|Ngày dạng dd/mm/yyyy, có thể bỏ trống.", ["han su dung", "hsd"]),
            CotGc]
        : [CotMa, CotTen,
            new("KHO", "Kho", false, 20, "Kho|Chọn kho xuất trong danh sách. Bỏ trống = kho ngầm định của NVL.", ["kho", "kho xuat", "xuat tai kho"]),
            CotDvt, CotSl, CotGc];

    private const int DongTieuDe = 3, DongDuLieu = 4, SoDongNhap = 1000;
    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true, Co: 11), "CCC0DA", true, "center", "center", true);

    public static async Task<byte[]> TaoMauAsync(NhaHangDbContext db, bool chuyenKho)
    {
        var cot = CacCot(chuyenKho);
        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang(chuyenKho ? "Phiếu chuyển kho" : "Phiếu xuất kho", mauTab: "7030A0");
        var tDs = so.ThemTrang("DanhSach", an: true);
        t.Ghi(1, 1, (chuyenKho ? "MẪU NHẬP KHẨU CHI TIẾT PHIẾU CHUYỂN KHO" : "MẪU NHẬP KHẨU CHI TIẾT PHIẾU XUẤT KHO")
            + " – ENKANOMIYA (cột có dấu (*) là bắt buộc; chọn ô để xem hướng dẫn)", new KieuO(new KieuChu(Dam: true, Co: 12, Mau: "1F4E79")));
        t.ChieuCaoDong(1, 22);
        for (var i = 0; i < cot.Count; i++)
        {
            var c = cot[i];
            if (c.BatBuoc) t.GhiNhieuDoan(DongTieuDe, i + 1, [new(c.TieuDe + " "), new("(*)", Mau: "C00000")], KieuTieuDe);
            else t.Ghi(DongTieuDe, i + 1, c.TieuDe, KieuTieuDe);
            t.DoRongCot(i + 1, c.DoRong);
            t.GoiYO($"{TrangGhi.TenCot(i + 1)}{DongTieuDe}", c.GoiY);
        }
        t.ChieuCaoDong(DongTieuDe, 30);
        t.CoDinh(DongTieuDe, 2);
        var cuoiVe = DongDuLieu + 199;
        for (var i = 0; i < cot.Count; i++)
        {
            var canh = cot[i].Ma is "SL" ? "right" : cot[i].Ma == "HSD" ? "center" : "left";
            t.KieuVung(DongDuLieu, i + 1, cuoiVe, i + 1, new KieuO(ChuThuong, null, true, canh, "center", false,
                cot[i].Ma == "MA" ? "@" : cot[i].Ma is "SL" ? "#,##0.###" : cot[i].Ma == "HSD" ? "dd/mm/yyyy" : null));
        }
        for (var d = DongDuLieu; d <= cuoiVe; d++) t.ChieuCaoDong(d, 20);
        var cuoiRb = DongDuLieu + SoDongNhap - 1;
        string Vung(string ma) { var c = TrangGhi.TenCot(cot.ToList().FindIndex(x => x.Ma == ma) + 1); return $"{c}{DongDuLieu}:{c}{cuoiRb}"; }
        string GoiY(string ma) => cot.First(x => x.Ma == ma).GoiY;
        t.RangBuocDanhSach(Vung("MA"), "DS_Ma", "Mã NVL chưa có trong danh mục. Bấm Yes để vẫn giữ (hệ thống sẽ báo khi nhập).", GoiY("MA"), chan: false);
        t.GoiYO(Vung("TEN"), GoiY("TEN"));
        t.RangBuocDanhSach(Vung("KHO"), "DS_Kho", "Vui lòng chọn kho trong danh sách (Thiết lập hệ thống › Kho).", GoiY("KHO"));
        if (chuyenKho) t.RangBuocDanhSach(Vung("KHONHAP"), "DS_Kho", "Vui lòng chọn kho trong danh sách (Thiết lập hệ thống › Kho).", GoiY("KHONHAP"));
        t.RangBuocDanhSach(Vung("DVT"), "DS_DonVi", "Đơn vị chưa có trong danh sách. Bấm Yes để vẫn dùng.", GoiY("DVT"), chan: false);
        t.RangBuocSo(Vung("SL"), 0.000001, null, false, "Số lượng phải là số lớn hơn 0.", GoiY("SL"));
        if (chuyenKho) t.RangBuocNgay(Vung("HSD"), "Hạn sử dụng phải là ngày (dd/mm/yyyy).", GoiY("HSD"));
        t.RangBuocDoDai(Vung("GHICHU"), 250, "Ghi chú tối đa 250 ký tự.", GoiY("GHICHU"));

        void CotDs(int c, string tieuDeCot, string tenVung, IEnumerable<string> giaTri)
        {
            tDs.Ghi(1, c, tieuDeCot);
            var d = 2;
            foreach (var g in giaTri.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)) tDs.Ghi(d++, c, g);
            so.DatTenVung(tenVung, $"DanhSach!${TrangGhi.TenCot(c)}$2:${TrangGhi.TenCot(c)}${Math.Max(2, d - 1)}");
        }
        CotDs(1, "Mã NVL", "DS_Ma", await db.NguyenVatLieux.AsNoTracking().Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ma).Select(x => x.Ma).ToListAsync());
        CotDs(2, "Kho", "DS_Kho", await db.Khos.AsNoTracking().Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ma).Select(x => x.Ten).ToListAsync());
        CotDs(3, "Đơn vị", "DS_DonVi", (await db.DonViTinhs.AsNoTracking().Where(x => !x.NgungTheoDoi).Select(x => x.Ten).ToListAsync()).Concat(NguyenVatLieuUtil.DonViTinhMacDinh));
        return so.Xuat();
    }

    public sealed record DongDoc(int Dong, string Ma, string? Kho, string? KhoNhap, string? DonVi, decimal SoLuong, DateTime? HanSuDung, string? GhiChu);

    // Đọc file thành dòng (chưa đối chiếu danh mục). Lỗi định dạng số / ngày trả về danh sách lỗi theo dòng.
    public static (List<DongDoc> Dong, List<string> Loi) Doc(SoExcel so, bool chuyenKho)
    {
        var cot = CacCot(chuyenKho);
        var kq = new List<DongDoc>();
        var loi = new List<string>();
        foreach (var trang in so.Trang.Where(x => !x.An))
        {
            foreach (var (dong, hang) in trang.Dong.Where(x => x.Key < 40))
            {
                var cotCuaMa = new Dictionary<string, int>();
                foreach (var (c, o) in hang)
                {
                    var tenCot = MauThucDonUtil.ChuanHoaTen(o.Chu).Replace("(*)", "").Trim();
                    var x = cot.FirstOrDefault(k => k.BiDanh.Contains(tenCot));
                    if (x != null) cotCuaMa.TryAdd(x.Ma, c);
                }
                if (!cotCuaMa.ContainsKey("MA") || !cotCuaMa.ContainsKey("SL")) continue;
                foreach (var (d, h) in trang.Dong.Where(x => x.Key > dong))
                {
                    string Lay(string ma) => cotCuaMa.TryGetValue(ma, out var c) && h.TryGetValue(c, out var o) ? ChuO(o).Trim() : "";
                    var ma = Lay("MA");
                    var slChu = Lay("SL");
                    if (ma.Length == 0 && slChu.Length == 0) continue;
                    var soDong = d + 1;
                    if (ma.Length == 0) { loi.Add($"Dòng {soDong}: thiếu Mã NVL."); continue; }
                    if (!decimal.TryParse(slChu.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var sl) || sl <= 0)
                    { loi.Add($"Dòng {soDong}: số lượng của {ma} phải là số lớn hơn 0."); continue; }
                    DateTime? hsd = null;
                    var hsdChu = Lay("HSD");
                    if (hsdChu.Length > 0)
                    {
                        if (h.TryGetValue(cotCuaMa.GetValueOrDefault("HSD"), out var oh) && oh.So is double sn && oh.LaNgay) hsd = DateTime.FromOADate(sn).Date;
                        else if (DateTime.TryParseExact(hsdChu, ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var nd)) hsd = nd;
                        else { loi.Add($"Dòng {soDong}: hạn sử dụng của {ma} phải dạng dd/mm/yyyy."); continue; }
                    }
                    kq.Add(new DongDoc(soDong, ma, Lay("KHO") is { Length: > 0 } k ? k : null, Lay("KHONHAP") is { Length: > 0 } kn ? kn : null,
                        Lay("DVT") is { Length: > 0 } dv ? dv : null, sl, hsd, Lay("GHICHU") is { Length: > 0 } gc ? gc : null));
                    if (kq.Count >= 500) return (kq, loi);
                }
                return (kq, loi);
            }
        }
        loi.Add("Không tìm thấy dòng tiêu đề (cần có cột Mã NVL và Số lượng). Hãy dùng file mẫu.");
        return (kq, loi);
    }

    private static string ChuO(OExcel o) => o.So is double so && !o.LaNgay ? so.ToString("0.##########", CultureInfo.InvariantCulture) : o.Chu;
}
