using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Excel Danh mục › Nguyên vật liệu theo bố cục CUKCUK: file mẫu (ô sổ xuống + ghi chú từng cột), xuất khẩu,
// đọc file, kiểm tra từng dòng (cột Tình trạng), lưu dòng hợp lệ và file kết quả nhập khẩu.
public static class ExcelNguyenVatLieuUtil
{
    public sealed record Cot(string Ma, string TieuDe, bool BatBuoc, double DoRong, bool NhomChuyenDoi, string GoiY, string[] BiDanh);

    // GoiY: "Tiêu đề|Nội dung" hiện thành ô ghi chú vàng khi chọn ô (Excel giới hạn 32 / 255 ký tự).
    public static readonly IReadOnlyList<Cot> CacCot =
    [
        new("MA", "Mã", true, 16, false, "Mã (*)|Mã nguyên vật liệu, không được trùng. Gõ mã đầu (VD NVL001) rồi kéo xuống để Excel tự tăng mã.", ["ma", "ma nguyen vat lieu", "ma nvl", "ma nguyen lieu", "ma hang"]),
        new("TEN", "Tên", true, 34, false, "Tên (*)|Tên nguyên vật liệu: thịt, cá, rau củ quả... dùng để định lượng món hoặc quản lý tồn kho. Tối đa 150 ký tự.", ["ten", "ten nguyen vat lieu", "ten nvl", "ten nguyen lieu", "ten hang"]),
        new("TINHCHAT", "Tính chất", false, 22, false, "Tính chất|Chọn trong danh sách: Nguyên vật liệu, Đồ uống đóng chai, Mặt hàng khác. Bỏ trống = Nguyên vật liệu.", ["tinh chat"]),
        new("NHOM", "Nhóm NVL", false, 20, false, "Nhóm NVL|Chọn nhóm có sẵn (Danh mục › Nhóm nguyên vật liệu). Gõ tên nhóm mới thì hệ thống tự tạo nhóm khi nhập.", ["nhom nvl", "nhom nguyen vat lieu", "nhom"]),
        new("DVT", "Đơn vị tính", true, 16, false, "Đơn vị tính (*)|Đơn vị NHỎ NHẤT dùng khi định lượng, VD Gram. Chọn trong danh sách hoặc gõ đơn vị mới.", ["don vi tinh", "dvt", "don vi tinh chinh", "dvt chinh", "don vi"]),
        new("KHO", "Kho ngầm định", false, 20, false, "Kho ngầm định|Kho tự được chọn khi nhập hàng, xuất kho nguyên vật liệu này. Chọn trong Thiết lập hệ thống › Kho.", ["kho ngam dinh", "kho"]),
        new("NCC", "Mã NCC", false, 22, false, "Mã NCC|Mã nhà cung cấp thường mua (Danh mục › Nhà cung cấp). Nhiều nhà cung cấp: ghi các mã cách nhau dấu phẩy, VD NCC000001, NCC000002.", ["ma ncc", "ma nha cung cap", "nha cung cap", "ncc"]),
        new("GHICHU", "Ghi chú", false, 30, false, "Ghi chú|Tối đa 500 ký tự.", ["ghi chu", "mo ta"]),
        new("NGUNG", "Ngừng theo dõi", false, 15, false, "Ngừng theo dõi|Chọn Có nếu không còn dùng nguyên vật liệu này. Bỏ trống = Không.", ["ngung theo doi"]),
        new("CD_DVT", "Đơn vị chuyển đổi", false, 19, true, "Đơn vị chuyển đổi|Đơn vị lớn hơn dùng khi nhập hàng, VD Kg, Thùng. Nhiều đơn vị: ghi thêm dòng bên dưới, lặp lại Mã.", ["don vi chuyen doi", "don vi quy doi"]),
        new("CD_TYLE", "Tỷ lệ chuyển đổi", false, 17, true, "Tỷ lệ chuyển đổi|Nhập tỉ lệ từ đơn vị chuyển đổi về ĐVT chính. VD: ĐVT chính là Chai, đơn vị chuyển đổi là Thùng (1 Thùng = 24 Chai) => nhập 24.", ["ty le chuyen doi", "ty le quy doi", "ty le"]),
        new("CD_PHEP", "Phép tính", false, 13, true, "Phép tính|Bỏ trống hoặc chọn * (nhân), / (chia). Bỏ trống = nhân. Quy đổi từ nhỏ sang lớn (1 Kg = 1000 Gram) chọn nhân, ngược lại chọn chia.", ["phep tinh"]),
    ];

    public const int DongNhom = 2, DongTieuDe = 3, DongDuLieu = 4, SoDongNhap = 2000;
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly KieuO KieuNhom = new(new KieuChu(Dam: true, Co: 12), "CCC0DA", true, "center", "center", true);
    private static readonly KieuO KieuNhomCd = new(new KieuChu(Dam: true, Co: 12), "339966", true, "center", "center", true);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true, Co: 11), "CCC0DA", true, "center", "center", true);
    private static readonly KieuO KieuTieuDeCd = new(new KieuChu(Dam: true, Co: 11), "339966", true, "center", "center", true);
    private static readonly KieuO KieuTinhTrang = new(new KieuChu(Dam: true, Co: 11, Mau: "C00000"), "FFF2CC", true, "center", "center", true);

    public sealed record DanhSach(IReadOnlyList<string> Nhom, IReadOnlyList<string> DonVi, IReadOnlyList<string> Kho, IReadOnlyList<string> Ncc);

    public static async Task<DanhSach> LayDanhSachAsync(NhaHangDbContext db) => new(
        await db.NhomNguyenVatLieus.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ten).Select(x => x.Ten).ToListAsync(),
        await db.DonViTinhs.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ten).Select(x => x.Ten).ToListAsync(),
        await db.Khos.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ma).Select(x => x.Ten).ToListAsync(),
        await db.NhaCungCaps.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ma).Select(x => x.Ma).ToListAsync());

    // Một dòng ghi ra file: khóa là mã cột, thêm khóa "TINHTRANG" khi là file kết quả.
    public sealed class DongGhi : Dictionary<string, object?> { }

    public static byte[] TaoFile(DanhSach ds, IReadOnlyList<DongGhi>? duLieu = null, string? tieuDe = null)
    {
        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang("Nguyên vật liệu", mauTab: "7030A0");
        var tDs = so.ThemTrang("DanhSach", an: true);
        duLieu ??= [];
        var coTinhTrang = duLieu.Any(d => d.ContainsKey("TINHTRANG"));
        var cuoiChung = CacCot.Count(c => !c.NhomChuyenDoi);
        var cotCuoi = CacCot.Count + (coTinhTrang ? 1 : 0);

        t.Ghi(1, 1, tieuDe ?? "MẪU NHẬP KHẨU NGUYÊN VẬT LIỆU – ENKANOMIYA (cột có dấu (*) là bắt buộc; chọn ô để xem hướng dẫn)",
            new KieuO(new KieuChu(Dam: true, Co: 12, Mau: "1F4E79")));
        t.ChieuCaoDong(1, 22);
        t.Ghi(DongNhom, 1, "Thông tin chung", KieuNhom); t.KieuVung(DongNhom, 1, DongNhom, cuoiChung, KieuNhom); t.Gop(DongNhom, 1, DongNhom, cuoiChung);
        t.Ghi(DongNhom, cuoiChung + 1, "Đơn vị chuyển đổi", KieuNhomCd); t.KieuVung(DongNhom, cuoiChung + 1, DongNhom, CacCot.Count, KieuNhomCd);
        t.Gop(DongNhom, cuoiChung + 1, DongNhom, CacCot.Count);
        for (var i = 0; i < CacCot.Count; i++)
        {
            var c = CacCot[i];
            var kieu = c.NhomChuyenDoi ? KieuTieuDeCd : KieuTieuDe;
            if (c.BatBuoc) t.GhiNhieuDoan(DongTieuDe, i + 1, [new(c.TieuDe + " "), new("(*)", Mau: "C00000")], kieu);
            else t.Ghi(DongTieuDe, i + 1, c.TieuDe, kieu);
            t.DoRongCot(i + 1, c.DoRong);
            t.GoiYO($"{TrangGhi.TenCot(i + 1)}{DongTieuDe}", c.GoiY);
        }
        if (coTinhTrang)
        {
            t.Ghi(DongNhom, cotCuoi, "Kết quả", KieuTinhTrang);
            t.Ghi(DongTieuDe, cotCuoi, "Tình trạng", KieuTinhTrang);
            t.DoRongCot(cotCuoi, 60);
        }
        t.ChieuCaoDong(DongNhom, 24); t.ChieuCaoDong(DongTieuDe, 30);
        t.CoDinh(DongTieuDe, 2);

        // Vùng nhập kẻ ô sẵn, cao vừa đủ để gõ thoải mái.
        var cuoiVe = DongDuLieu + Math.Max(duLieu.Count + 50, 300) - 1;
        for (var i = 0; i < CacCot.Count; i++)
        {
            var canh = CacCot[i].Ma is "CD_TYLE" ? "right" : CacCot[i].Ma is "NGUNG" or "CD_PHEP" ? "center" : "left";
            t.KieuVung(DongDuLieu, i + 1, cuoiVe, i + 1, new KieuO(ChuThuong, null, true, canh, "center", false, CacCot[i].Ma == "MA" ? "@" : CacCot[i].Ma == "CD_TYLE" ? "#,##0.######" : null));
        }
        if (coTinhTrang) t.KieuVung(DongDuLieu, cotCuoi, DongDuLieu + duLieu.Count - 1, cotCuoi, new KieuO(new KieuChu(Co: 11, Mau: "C00000"), "FFF2CC", true, "left", "center", true));
        for (var d = DongDuLieu; d <= cuoiVe; d++) t.ChieuCaoDong(d, 20);

        var dong = DongDuLieu;
        foreach (var d in duLieu)
        {
            for (var i = 0; i < CacCot.Count; i++)
            {
                if (!d.TryGetValue(CacCot[i].Ma, out var gt) || gt == null) continue;
                var canh = CacCot[i].Ma is "CD_TYLE" ? "right" : CacCot[i].Ma is "NGUNG" or "CD_PHEP" ? "center" : "left";
                var kieu = new KieuO(ChuThuong, null, true, canh, "center", false, CacCot[i].Ma == "CD_TYLE" ? "#,##0.######" : CacCot[i].Ma == "MA" ? "@" : null);
                if (gt is decimal soGt) t.GhiSo(dong, i + 1, (double)soGt, kieu); else t.Ghi(dong, i + 1, gt.ToString(), kieu);
            }
            if (d.TryGetValue("TINHTRANG", out var tt)) t.Ghi(dong, cotCuoi, tt?.ToString(), new KieuO(new KieuChu(Co: 11, Mau: "C00000"), "FFF2CC", true, "left", "center", true));
            dong++;
        }

        // Ô sổ xuống (mũi tên chọn) và ghi chú vàng cho từng cột của vùng nhập.
        var cuoiRb = DongDuLieu + SoDongNhap - 1;
        string Vung(string ma) { var c = TrangGhi.TenCot(CacCot.ToList().FindIndex(x => x.Ma == ma) + 1); return $"{c}{DongDuLieu}:{c}{cuoiRb}"; }
        string GoiY(string ma) => CacCot.First(x => x.Ma == ma).GoiY;
        t.RangBuocDoDai(Vung("MA"), 50, "Mã tối đa 50 ký tự.", GoiY("MA"));
        t.RangBuocDoDai(Vung("TEN"), 150, "Tên tối đa 150 ký tự.", GoiY("TEN"));
        t.RangBuocDanhSach(Vung("TINHCHAT"), "DS_TinhChat", "Vui lòng chọn Tính chất trong danh sách.", GoiY("TINHCHAT"));
        t.RangBuocDanhSach(Vung("NHOM"), "DS_Nhom", "Nhóm này chưa có. Bấm Yes để vẫn dùng – hệ thống sẽ tạo nhóm mới khi nhập.", GoiY("NHOM"), chan: false);
        t.RangBuocDanhSach(Vung("DVT"), "DS_DonVi", "Đơn vị chưa có trong danh sách. Bấm Yes để vẫn dùng đơn vị mới.", GoiY("DVT"), chan: false);
        t.RangBuocDanhSach(Vung("KHO"), "DS_Kho", "Vui lòng chọn kho trong danh sách (Thiết lập hệ thống › Kho).", GoiY("KHO"));
        t.RangBuocDanhSach(Vung("NCC"), "DS_NCC", "Mã nhà cung cấp chưa có trong danh sách. Nhiều mã thì ghi cách nhau dấu phẩy rồi bấm Yes.", GoiY("NCC"), chan: false);
        t.RangBuocDoDai(Vung("GHICHU"), 500, "Ghi chú tối đa 500 ký tự.", GoiY("GHICHU"));
        t.RangBuocDanhSach(Vung("NGUNG"), "\"Có,Không\"", "Chỉ chọn Có hoặc Không.", GoiY("NGUNG"));
        t.RangBuocDanhSach(Vung("CD_DVT"), "DS_DonVi", "Đơn vị chưa có trong danh sách. Bấm Yes để vẫn dùng đơn vị mới.", GoiY("CD_DVT"), chan: false);
        t.RangBuocSo(Vung("CD_TYLE"), 0.000001, null, false, "Tỷ lệ chuyển đổi phải là số lớn hơn 0.", GoiY("CD_TYLE"));
        t.RangBuocDanhSach(Vung("CD_PHEP"), "\"*,/\"", "Chỉ chọn * (nhân) hoặc / (chia).", GoiY("CD_PHEP"));

        void CotDs(int cot, string tieuDeCot, string tenVung, IEnumerable<string> giaTri)
        {
            tDs.Ghi(1, cot, tieuDeCot);
            var d = 2;
            foreach (var g in giaTri.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)) tDs.Ghi(d++, cot, g);
            so.DatTenVung(tenVung, $"DanhSach!${TrangGhi.TenCot(cot)}$2:${TrangGhi.TenCot(cot)}${Math.Max(2, d - 1)}");
        }
        CotDs(1, "Tính chất", "DS_TinhChat", NguyenVatLieuUtil.TinhChatChonDuoc);
        CotDs(2, "Nhóm NVL", "DS_Nhom", ds.Nhom);
        CotDs(3, "Đơn vị tính", "DS_DonVi", ds.DonVi.Concat(NguyenVatLieuUtil.DonViTinhMacDinh));
        CotDs(4, "Kho", "DS_Kho", ds.Kho);
        CotDs(5, "Mã NCC", "DS_NCC", ds.Ncc);
        return so.Xuat();
    }

    // Xuất toàn bộ danh mục đúng bố cục mẫu: sửa trong Excel rồi nhập lại để cập nhật.
    public static async Task<List<DongGhi>> TaoDongXuatAsync(NhaHangDbContext db)
    {
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        var nhom = await db.NhomNguyenVatLieus.ToDictionaryAsync(x => x.Id, x => x.Ten);
        var kho = await db.Khos.ToDictionaryAsync(x => x.Id, x => x.Ten);
        var cd = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var maNcc = await db.NhaCungCaps.ToDictionaryAsync(x => x.Id, x => x.Ma);
        var nccCuaNvl = (await db.NguyenVatLieuNhaCungCaps.AsNoTracking().OrderBy(x => x.ThuTu).ToListAsync()).ToLookup(x => x.NguyenVatLieuId, x => x.NhaCungCapId);
        var kq = new List<DongGhi>();
        foreach (var n in dsNvl)
        {
            var dau = new DongGhi
            {
                ["MA"] = n.Ma, ["TEN"] = n.Ten, ["TINHCHAT"] = n.TinhChat, ["DVT"] = n.DonVi, ["GHICHU"] = n.GhiChu,
                ["NHOM"] = n.NhomNguyenVatLieuId is int ni ? nhom.GetValueOrDefault(ni) : null,
                ["KHO"] = n.KhoNgamDinhId is int ki ? kho.GetValueOrDefault(ki) : null,
                ["NGUNG"] = n.NgungTheoDoi ? "Có" : "Không",
                ["NCC"] = nccCuaNvl[n.Id].Any() ? string.Join(", ", nccCuaNvl[n.Id].Select(i => maNcc.GetValueOrDefault(i)).Where(x => x != null)) : null
            };
            var dsCd = cd[n.Id].OrderBy(x => x.ThuTu).ToList();
            if (dsCd.Count == 0) { kq.Add(dau); continue; }
            for (var i = 0; i < dsCd.Count; i++)
            {
                var d = i == 0 ? dau : new DongGhi { ["MA"] = n.Ma };
                d["CD_DVT"] = dsCd[i].DonVi; d["CD_TYLE"] = dsCd[i].TyLe; d["CD_PHEP"] = dsCd[i].PhepTinh;
                kq.Add(d);
            }
        }
        return kq;
    }

    // ---------- Đọc file và lập kế hoạch nhập ----------

    public sealed record DongDoc(int SoDong, Dictionary<string, string> GiaTri);

    public static List<DongDoc> Doc(SoExcel so)
    {
        foreach (var trang in so.Trang.Where(x => !x.An))
        {
            var ten = MauThucDonUtil.ChuanHoaTen(trang.Ten);
            if (ten.Contains("danhsach") || ten == "danh sach" || ten.Contains("huong dan") || ten.Contains("vi du")) continue;
            foreach (var (dong, hang) in trang.Dong.Where(x => x.Key < 40))
            {
                var cotCuaMa = new Dictionary<string, int>();
                foreach (var (c, o) in hang)
                {
                    var tenCot = MauThucDonUtil.ChuanHoaTen(o.Chu);
                    var cot = CacCot.FirstOrDefault(x => x.BiDanh.Contains(tenCot));
                    if (cot != null) cotCuaMa.TryAdd(cot.Ma, c);
                }
                if (!cotCuaMa.ContainsKey("MA") || !cotCuaMa.ContainsKey("TEN")) continue;
                var kq = new List<DongDoc>();
                foreach (var (d, h) in trang.Dong.Where(x => x.Key > dong))
                {
                    var gt = cotCuaMa.ToDictionary(x => x.Key, x => (h.TryGetValue(x.Value, out var o) ? ChuO(o) : "").Trim());
                    if (gt.Values.All(string.IsNullOrEmpty)) continue;
                    kq.Add(new DongDoc(d + 1, gt));
                }
                return kq;
            }
        }
        throw new ArgumentException("Không tìm thấy dòng tiêu đề có cột \"Mã\" và \"Tên\" nguyên vật liệu. Vui lòng dùng file mẫu tải tại popup Nhập khẩu.");
    }

    // Ô Mã NCC: nhiều mã cách nhau dấu phẩy / chấm phẩy / xuống dòng.
    private static List<string> TachMaNcc(string? s) =>
        (s ?? "").Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static string ChuO(OExcel o) => o.So is double so && !o.LaNgay ? so.ToString("0.##########", CultureInfo.InvariantCulture) : o.Chu;

    public sealed record ChuyenDoi(string DonVi, decimal TyLe, string PhepTinh);

    public sealed class DongKeHoach
    {
        public int SoDong { get; init; }
        public Dictionary<string, string> GiaTri { get; init; } = new();
        public string TinhTrang { get; set; } = "Hợp lệ";
        public string Loai { get; set; } = "hop-le"; // hop-le | loi | bo-qua
    }

    public sealed class KeHoach
    {
        public string Token { get; set; } = "";
        public string TenFile { get; set; } = "";
        public List<DongKeHoach> Dong { get; } = [];
        public int SoHopLe => Dong.Count(x => x.Loai != "loi");
        public int SoLoi => Dong.Count(x => x.Loai == "loi");
    }

    private sealed class NhomDong
    {
        public string Ma = "";
        public List<DongKeHoach> Dong = [];
        public string? Loi;
        public bool BoQua;
        public NguyenVatLieu? Cu;
    }

    private static decimal? DocSo(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim().Replace(" ", "");
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var a) && !(s.Contains(',') && !s.Contains('.'))) return a;
        if (decimal.TryParse(s, NumberStyles.Number, Vn, out var b)) return b;
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out a) ? a : null;
    }

    private static bool? DocCoKhong(string s)
    {
        var b = TimKiemUtil.BoDau(s).Trim();
        if (b.Length == 0) return null;
        if (b is "co" or "x" or "1" or "true" or "yes") return true;
        if (b is "khong" or "0" or "false" or "no") return false;
        return null;
    }

    // Kiểm tra toàn bộ file với dữ liệu hiện có; không lưu gì. cheDo: CapNhat | GhiDe | BoQua (GopDanhSachUtil).
    public static async Task<KeHoach> LapKeHoachAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo)
    {
        var kh = new KeHoach();
        var nvlCu = (await db.NguyenVatLieux.ToListAsync()).ToDictionary(x => x.Ma, StringComparer.OrdinalIgnoreCase);
        var khos = await db.Khos.ToListAsync();
        var dsNcc = await db.NhaCungCaps.ToListAsync();
        var coPhatSinh = (await db.ChiTietPhieuKhos.Select(x => x.NguyenVatLieuId).Distinct().ToListAsync())
            .Concat(await db.DinhLuongMons.Select(x => x.NguyenVatLieuId).Distinct().ToListAsync()).ToHashSet();

        // Gom dòng theo Mã: dòng để trống Mã (chỉ ghi đơn vị chuyển đổi) thuộc nguyên vật liệu ở dòng trên.
        var nhom = new List<NhomDong>();
        NhomDong? dangXet = null;
        foreach (var d in dsDong)
        {
            var dk = new DongKeHoach { SoDong = d.SoDong, GiaTri = d.GiaTri };
            kh.Dong.Add(dk);
            var ma = KiemTraUtil.ChuanHoa(d.GiaTri.GetValueOrDefault("MA"), 60).ToUpperInvariant();
            if (ma.Length == 0)
            {
                var chiCoChuyenDoi = d.GiaTri.Where(x => x.Value.Length > 0).All(x => x.Key.StartsWith("CD_"));
                if (dangXet != null && chiCoChuyenDoi) { dangXet.Dong.Add(dk); continue; }
                dk.Loai = "loi"; dk.TinhTrang = "Mã không được để trống."; dangXet = null; continue;
            }
            dangXet = nhom.FirstOrDefault(x => x.Ma == ma);
            if (dangXet == null) { dangXet = new NhomDong { Ma = ma }; nhom.Add(dangXet); }
            dangXet.Dong.Add(dk);
        }

        foreach (var g in nhom)
        {
            string Gia(string ma) => g.Dong.Select(x => x.GiaTri.GetValueOrDefault(ma) ?? "").FirstOrDefault(x => x.Length > 0) ?? "";
            var loi = new List<string>();
            g.Cu = nvlCu.GetValueOrDefault(g.Ma);
            if (g.Ma.Length > 50) loi.Add("Mã tối đa 50 ký tự.");
            var tenCacDong = g.Dong.Select(x => (x.GiaTri.GetValueOrDefault("TEN") ?? "").Trim()).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (tenCacDong.Count > 1) loi.Add($"Mã {g.Ma} lặp lại ở nhiều dòng nhưng tên khác nhau.");
            var ten = Gia("TEN");
            if (ten.Length == 0 && g.Cu == null) loi.Add("Tên không được để trống.");
            if (ten.Length > 150) loi.Add("Tên tối đa 150 ký tự.");
            var tinhChat = Gia("TINHCHAT");
            if (tinhChat.Length > 0 && !NguyenVatLieuUtil.TinhChatChonDuoc.Any(x => string.Equals(x, tinhChat, StringComparison.OrdinalIgnoreCase)))
                loi.Add($"Tính chất \"{tinhChat}\" không hợp lệ (chọn Nguyên vật liệu, Đồ uống đóng chai hoặc Mặt hàng khác).");
            var dvt = Gia("DVT");
            if (dvt.Length == 0 && g.Cu == null) loi.Add("Đơn vị tính không được để trống.");
            if (dvt.Length > 30) loi.Add("Đơn vị tính tối đa 30 ký tự.");
            var kho = Gia("KHO");
            if (kho.Length > 0 && !khos.Any(k => string.Equals(k.Ma, kho, StringComparison.OrdinalIgnoreCase) || string.Equals(k.Ten.Trim(), kho, StringComparison.OrdinalIgnoreCase)))
                loi.Add($"Kho \"{kho}\" chưa có trong Thiết lập hệ thống › Kho.");
            var ngung = Gia("NGUNG");
            if (ngung.Length > 0 && DocCoKhong(ngung) == null) loi.Add("Ngừng theo dõi chỉ nhận Có hoặc Không.");
            if (Gia("GHICHU").Length > 500) loi.Add("Ghi chú tối đa 500 ký tự.");
            foreach (var m in TachMaNcc(Gia("NCC")))
                if (!dsNcc.Any(x => string.Equals(x.Ma, m, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Ten.Trim(), m, StringComparison.OrdinalIgnoreCase)))
                    loi.Add($"Nhà cung cấp \"{m}\" chưa có trong Danh mục › Nhà cung cấp.");

            if (g.Cu != null)
            {
                if (g.Cu.MonAnId != null && ((ten.Length > 0 && !string.Equals(ten, g.Cu.Ten.Trim(), StringComparison.OrdinalIgnoreCase))
                    || (dvt.Length > 0 && !string.Equals(dvt, g.Cu.DonVi.Trim(), StringComparison.OrdinalIgnoreCase))
                    || (tinhChat.Length > 0 && !string.Equals(tinhChat, g.Cu.TinhChat, StringComparison.OrdinalIgnoreCase))))
                    loi.Add("Nguyên vật liệu đồng bộ từ Thực đơn: sửa tên, đơn vị tính, tính chất tại Thực đơn.");
                if (dvt.Length > 0 && !string.Equals(dvt, g.Cu.DonVi.Trim(), StringComparison.OrdinalIgnoreCase) && coPhatSinh.Contains(g.Cu.Id))
                    loi.Add($"Đã phát sinh phiếu kho/định lượng theo {g.Cu.DonVi}, không đổi được đơn vị tính chính.");
            }

            // Đơn vị chuyển đổi.
            var dvChinh = dvt.Length > 0 ? dvt : g.Cu?.DonVi ?? "";
            var daCoDv = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in g.Dong)
            {
                var dv = (d.GiaTri.GetValueOrDefault("CD_DVT") ?? "").Trim();
                var tyLeChu = d.GiaTri.GetValueOrDefault("CD_TYLE") ?? "";
                var phep = (d.GiaTri.GetValueOrDefault("CD_PHEP") ?? "").Trim();
                if (dv.Length == 0 && tyLeChu.Length == 0 && phep.Length == 0) continue;
                if (dv.Length == 0) { loi.Add($"Dòng {d.SoDong}: thiếu Đơn vị chuyển đổi."); continue; }
                if (dv.Length > 30) loi.Add($"Dòng {d.SoDong}: đơn vị chuyển đổi tối đa 30 ký tự.");
                if (string.Equals(dv, dvChinh, StringComparison.OrdinalIgnoreCase)) loi.Add($"Dòng {d.SoDong}: đơn vị chuyển đổi trùng đơn vị tính chính.");
                if (!daCoDv.Add(dv)) loi.Add($"Dòng {d.SoDong}: đơn vị chuyển đổi {dv} bị lặp.");
                var tyLe = DocSo(tyLeChu);
                if (tyLe is not > 0) loi.Add($"Dòng {d.SoDong}: tỷ lệ chuyển đổi phải là số lớn hơn 0.");
                if (phep.Length > 0 && phep is not ("*" or "/" or "x" or "X")) loi.Add($"Dòng {d.SoDong}: phép tính chỉ nhận * hoặc /.");
            }

            if (loi.Count > 0)
            {
                g.Loi = string.Join(" ", loi.Distinct());
                foreach (var d in g.Dong) { d.Loai = "loi"; d.TinhTrang = g.Loi; }
                continue;
            }
            if (g.Cu != null && cheDo == GopDanhSachUtil.BoQua)
            {
                g.BoQua = true;
                foreach (var d in g.Dong) { d.Loai = "bo-qua"; d.TinhTrang = "Hợp lệ – đã có mã này, bỏ qua (không thay đổi)."; }
                continue;
            }
            foreach (var d in g.Dong) d.TinhTrang = g.Cu == null ? "Hợp lệ – thêm mới." : "Hợp lệ – cập nhật nguyên vật liệu đã có.";
        }
        return kh;
    }

    // Lưu các nguyên vật liệu hợp lệ trong một giao dịch; dòng lỗi giữ lại trong file kết quả.
    public static async Task<(int ThanhCong, int KhongThanhCong, KeHoach KeHoach)> LuuAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo, int nhanVienId)
    {
        var kh = await LapKeHoachAsync(db, dsDong, cheDo);
        var khos = await db.Khos.ToListAsync();
        var nhomCu = await db.NhomNguyenVatLieus.ToListAsync();
        var dsNcc = await db.NhaCungCaps.ToListAsync();
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        var theoMa = new Dictionary<string, List<DongKeHoach>>(StringComparer.OrdinalIgnoreCase);
        string? maTruoc = null;
        foreach (var d in kh.Dong)
        {
            var ma = KiemTraUtil.ChuanHoa(d.GiaTri.GetValueOrDefault("MA"), 60).ToUpperInvariant();
            if (ma.Length == 0) ma = maTruoc ?? ""; else maTruoc = ma;
            if (ma.Length == 0 || d.Loai != "hop-le") continue;
            if (!theoMa.TryGetValue(ma, out var ds)) theoMa[ma] = ds = [];
            ds.Add(d);
        }
        var donViMoi = new List<string?>();
        foreach (var (ma, dong) in theoMa)
        {
            string Gia(string k) => dong.Select(x => x.GiaTri.GetValueOrDefault(k) ?? "").FirstOrDefault(x => x.Length > 0) ?? "";
            var n = await db.NguyenVatLieux.FirstOrDefaultAsync(x => x.Ma == ma);
            var moi = n == null;
            if (moi)
            {
                n = new NguyenVatLieu { Ma = ma, TinhChat = NguyenVatLieuUtil.NguyenVatLieu };
                db.NguyenVatLieux.Add(n);
            }
            if (Gia("TEN") is { Length: > 0 } ten) n!.Ten = KiemTraUtil.ChuanHoa(ten, 150);
            if (Gia("DVT") is { Length: > 0 } dvt) { n!.DonVi = KiemTraUtil.ChuanHoa(dvt, 30); donViMoi.Add(n.DonVi); }
            if (Gia("TINHCHAT") is { Length: > 0 } tc) n!.TinhChat = NguyenVatLieuUtil.TinhChatChonDuoc.First(x => string.Equals(x, tc, StringComparison.OrdinalIgnoreCase));
            if (Gia("GHICHU") is { Length: > 0 } gc) n!.GhiChu = KiemTraUtil.ChuanHoa(gc, 500);
            if (Gia("NGUNG") is { Length: > 0 } ng) n!.NgungTheoDoi = DocCoKhong(ng) == true;
            if (Gia("KHO") is { Length: > 0 } kho)
                n!.KhoNgamDinhId = khos.First(k => string.Equals(k.Ma, kho, StringComparison.OrdinalIgnoreCase) || string.Equals(k.Ten.Trim(), kho, StringComparison.OrdinalIgnoreCase)).Id;
            if (Gia("NHOM") is { Length: > 0 } tenNhom)
            {
                var nh = nhomCu.FirstOrDefault(x => string.Equals(x.Ten.Trim(), tenNhom, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Ma, tenNhom, StringComparison.OrdinalIgnoreCase));
                if (nh == null)
                {
                    var so = nhomCu.Count + 1;
                    while (nhomCu.Any(x => x.Ma == $"NHOM{so:00}")) so++;
                    nh = new NhomNguyenVatLieu { Ma = $"NHOM{so:00}", Ten = KiemTraUtil.ChuanHoa(tenNhom, 100) };
                    db.NhomNguyenVatLieus.Add(nh);
                    await db.SaveChangesAsync();
                    nhomCu.Add(nh);
                }
                n!.NhomNguyenVatLieuId = nh.Id;
            }
            await db.SaveChangesAsync();

            // Mã NCC: ô có dữ liệu thì thay danh sách nhà cung cấp của nguyên vật liệu, ô trống giữ nguyên.
            var maNccFile = TachMaNcc(Gia("NCC"));
            if (maNccFile.Count > 0)
                await DoiTac.NhaCungCapUtil.GanChoNguyenVatLieuAsync(db, n!.Id, maNccFile.Select(m => dsNcc.First(x =>
                    string.Equals(x.Ma, m, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Ten.Trim(), m, StringComparison.OrdinalIgnoreCase)).Id));

            var cdFile = dong.Where(x => (x.GiaTri.GetValueOrDefault("CD_DVT") ?? "").Length > 0)
                .Select(x => new ChuyenDoi(x.GiaTri["CD_DVT"].Trim(), DocSo(x.GiaTri.GetValueOrDefault("CD_TYLE") ?? "") ?? 1,
                    (x.GiaTri.GetValueOrDefault("CD_PHEP") ?? "").Trim() == "/" ? "/" : "*")).ToList();
            if (cdFile.Count > 0)
            {
                var cdCu = await db.DonViChuyenDoiNguyenLieus.Where(x => x.NguyenVatLieuId == n!.Id).ToListAsync();
                if (cheDo == GopDanhSachUtil.GhiDe) { db.DonViChuyenDoiNguyenLieus.RemoveRange(cdCu); cdCu.Clear(); }
                var thuTu = cdCu.Select(x => x.ThuTu).DefaultIfEmpty(0).Max();
                foreach (var c in cdFile)
                {
                    var co = cdCu.FirstOrDefault(x => string.Equals(x.DonVi, c.DonVi, StringComparison.OrdinalIgnoreCase));
                    if (co != null) { co.TyLe = c.TyLe; co.PhepTinh = c.PhepTinh; }
                    else db.DonViChuyenDoiNguyenLieus.Add(new DonViChuyenDoiNguyenLieu { NguyenVatLieuId = n!.Id, DonVi = c.DonVi, TyLe = c.TyLe, PhepTinh = c.PhepTinh, ThuTu = ++thuTu });
                    donViMoi.Add(c.DonVi);
                }
            }
            foreach (var d in dong) d.TinhTrang = moi ? "Nhập khẩu thành công – thêm mới." : "Nhập khẩu thành công – đã cập nhật.";
        }
        await NguyenVatLieuUtil.ThemDonViThieuAsync(db, donViMoi);
        KhoUtil.GhiNhatKy(db, nhanVienId, "NguyenLieu", $"Nhập khẩu Excel: {theoMa.Count} nguyên vật liệu");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        var thanhCong = kh.Dong.Count(x => x.Loai == "hop-le");
        return (thanhCong, kh.Dong.Count - thanhCong, kh);
    }

    public static List<DongGhi> TaoDongKetQua(KeHoach kh)
    {
        var kq = new List<DongGhi>();
        foreach (var d in kh.Dong)
        {
            var g = new DongGhi();
            foreach (var (k, v) in d.GiaTri) if (v.Length > 0) g[k] = k == "CD_TYLE" && DocSo(v) is decimal so ? so : v;
            g["TINHTRANG"] = d.TinhTrang;
            kq.Add(g);
        }
        return kq;
    }

    // ---------- Lưu tạm file giữa bước Kiểm tra và Thực hiện (30 phút, theo người dùng) ----------

    private sealed class Tam
    {
        public DateTime HetHan; public string NguoiDung = ""; public string TenFile = "";
        public List<DongDoc> Dong = []; public bool DaLuu; public byte[]? FileKetQua;
    }
    private static readonly ConcurrentDictionary<string, Tam> KhoTam = new();

    public static string LuuTam(string nguoiDung, string tenFile, List<DongDoc> dong)
    {
        foreach (var (k, v) in KhoTam) if (v.HetHan < DateTime.Now) KhoTam.TryRemove(k, out _);
        var token = Guid.NewGuid().ToString("N");
        KhoTam[token] = new Tam { HetHan = DateTime.Now.AddMinutes(30), NguoiDung = nguoiDung, TenFile = tenFile, Dong = dong };
        return token;
    }

    public static (string TenFile, List<DongDoc> Dong, bool DaLuu, byte[]? FileKetQua)? LayTam(string? token, string nguoiDung)
    {
        if (string.IsNullOrEmpty(token) || !KhoTam.TryGetValue(token, out var v) || v.NguoiDung != nguoiDung || v.HetHan < DateTime.Now) return null;
        return (v.TenFile, v.Dong, v.DaLuu, v.FileKetQua);
    }

    public static void DanhDauDaLuu(string token, byte[] fileKetQua)
    {
        if (KhoTam.TryGetValue(token, out var v)) { v.DaLuu = true; v.FileKetQua = fileKetQua; }
    }
}
