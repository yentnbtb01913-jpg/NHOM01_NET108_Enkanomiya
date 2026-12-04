using System.Collections.Concurrent;
using System.Globalization;

namespace QuanLyNhaHangMVC.Util.Excel;

// Excel dùng chung cho các danh mục "một dòng = một bản ghi" (Khách hàng, Nhà cung cấp...) theo chuẩn file của Enkanomiya:
// dòng tiêu đề có ghi chú vàng từng cột, ô sổ xuống (mũi tên), ô đủ rộng/cao, cố định tiêu đề; đọc file, cột Tình trạng,
// lưu tạm giữa bước Kiểm tra và Thực hiện, file kết quả nhập khẩu.
public static class ExcelDanhMucUtil
{
    // Kieu: chu | so | nguyen | ngay | ds. DanhSach: tên vùng DS_... (lấy từ từ điển danh sách) hoặc "\"Có,Không\"".
    // ChanDs = false: gõ giá trị ngoài danh sách chỉ cảnh báo (VD nhóm mới, nghề nghiệp khác).
    public sealed record CotExcel(string Ma, string TieuDe, bool BatBuoc, double DoRong, string GoiY, string[] BiDanh,
        string Kieu = "chu", int DoDai = 0, string? DanhSach = null, bool ChanDs = true, string Nhom = "Thông tin chung");

    public sealed record MauExcel(string TenTrang, string MauTab, string TieuDeMau, string TenDoiTuong, IReadOnlyList<CotExcel> Cot);

    public const int DongNhom = 2, DongTieuDe = 3, DongDuLieu = 4, SoDongNhap = 2000;
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly string[] MauNhom = ["CCC0DA", "339966", "F4B183", "9DC3E6"];
    private static readonly KieuO KieuTinhTrang = new(new KieuChu(Dam: true, Co: 11, Mau: "C00000"), "FFF2CC", true, "center", "center", true);

    public sealed class DongGhi : Dictionary<string, object?> { }

    private static string Canh(CotExcel c) => c.Kieu is "so" or "nguyen" ? "right" : c.Kieu == "ngay" || c.DanhSach == "\"Có,Không\"" ? "center" : "left";
    private static string? DinhDang(CotExcel c) => c.Kieu switch { "so" => "#,##0.##", "nguyen" => "0", "ngay" => "dd/mm/yyyy", _ => "@" };

    // danhSach: tên vùng (DS_...) → các giá trị hiện ở ô sổ xuống.
    public static byte[] TaoFile(MauExcel mau, IReadOnlyDictionary<string, IEnumerable<string>> danhSach, IReadOnlyList<DongGhi>? duLieu = null, string? tieuDe = null)
    {
        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang(mau.TenTrang, mauTab: mau.MauTab);
        var tDs = so.ThemTrang("DanhSach", an: true);
        duLieu ??= [];
        var cot = mau.Cot;
        var coTinhTrang = duLieu.Any(d => d.ContainsKey("TINHTRANG"));
        var cotCuoi = cot.Count + (coTinhTrang ? 1 : 0);

        t.Ghi(1, 1, tieuDe ?? mau.TieuDeMau, new KieuO(new KieuChu(Dam: true, Co: 12, Mau: "1F4E79")));
        t.ChieuCaoDong(1, 22);

        // Dòng nhóm cột (Thông tin chung, Người liên hệ...): gộp các cột liền nhau cùng nhóm.
        var dauNhom = 0; var soNhom = 0;
        for (var i = 1; i <= cot.Count; i++)
        {
            if (i < cot.Count && cot[i].Nhom == cot[dauNhom].Nhom) continue;
            var kieuNhom = new KieuO(new KieuChu(Dam: true, Co: 12), MauNhom[soNhom % MauNhom.Length], true, "center", "center", true);
            t.Ghi(DongNhom, dauNhom + 1, cot[dauNhom].Nhom, kieuNhom);
            t.KieuVung(DongNhom, dauNhom + 1, DongNhom, i, kieuNhom);
            if (i > dauNhom + 1) t.Gop(DongNhom, dauNhom + 1, DongNhom, i);
            for (var k = dauNhom; k < i; k++)
            {
                var c = cot[k];
                var kieu = new KieuO(new KieuChu(Dam: true, Co: 11), MauNhom[soNhom % MauNhom.Length], true, "center", "center", true);
                if (c.BatBuoc) t.GhiNhieuDoan(DongTieuDe, k + 1, [new(c.TieuDe + " "), new("(*)", Mau: "C00000")], kieu);
                else t.Ghi(DongTieuDe, k + 1, c.TieuDe, kieu);
                t.DoRongCot(k + 1, c.DoRong);
                t.GoiYO($"{TrangGhi.TenCot(k + 1)}{DongTieuDe}", c.GoiY);
            }
            dauNhom = i; soNhom++;
        }
        if (coTinhTrang)
        {
            t.Ghi(DongNhom, cotCuoi, "Kết quả", KieuTinhTrang);
            t.Ghi(DongTieuDe, cotCuoi, "Tình trạng", KieuTinhTrang);
            t.DoRongCot(cotCuoi, 60);
        }
        t.ChieuCaoDong(DongNhom, 24); t.ChieuCaoDong(DongTieuDe, 32);
        t.CoDinh(DongTieuDe, 2);

        // Vùng nhập kẻ ô sẵn, cao vừa đủ để gõ thoải mái.
        var cuoiVe = DongDuLieu + Math.Max(duLieu.Count + 50, 300) - 1;
        for (var i = 0; i < cot.Count; i++)
            t.KieuVung(DongDuLieu, i + 1, cuoiVe, i + 1, new KieuO(ChuThuong, null, true, Canh(cot[i]), "center", false, DinhDang(cot[i])));
        if (coTinhTrang && duLieu.Count > 0)
            t.KieuVung(DongDuLieu, cotCuoi, DongDuLieu + duLieu.Count - 1, cotCuoi, new KieuO(new KieuChu(Co: 11, Mau: "C00000"), "FFF2CC", true, "left", "center", true));
        for (var d = DongDuLieu; d <= cuoiVe; d++) t.ChieuCaoDong(d, 20);

        var dong = DongDuLieu;
        foreach (var d in duLieu)
        {
            for (var i = 0; i < cot.Count; i++)
            {
                if (!d.TryGetValue(cot[i].Ma, out var gt) || gt == null) continue;
                var kieu = new KieuO(ChuThuong, null, true, Canh(cot[i]), "center", false, DinhDang(cot[i]));
                switch (gt)
                {
                    case decimal soGt: t.GhiSo(dong, i + 1, (double)soGt, kieu); break;
                    case int soNguyen: t.GhiSo(dong, i + 1, soNguyen, kieu); break;
                    case DateTime ngay: t.GhiSo(dong, i + 1, ngay.Date.ToOADate(), kieu); break;
                    default: t.Ghi(dong, i + 1, gt.ToString(), kieu); break;
                }
            }
            if (d.TryGetValue("TINHTRANG", out var tt)) t.Ghi(dong, cotCuoi, tt?.ToString(), new KieuO(new KieuChu(Co: 11, Mau: "C00000"), "FFF2CC", true, "left", "center", true));
            dong++;
        }

        // Ô sổ xuống (mũi tên chọn) và ghi chú vàng cho từng cột của vùng nhập.
        var cuoiRb = DongDuLieu + SoDongNhap - 1;
        for (var i = 0; i < cot.Count; i++)
        {
            var c = cot[i];
            var tenCot = TrangGhi.TenCot(i + 1);
            var vung = $"{tenCot}{DongDuLieu}:{tenCot}{cuoiRb}";
            if (c.DanhSach != null)
                t.RangBuocDanhSach(vung, c.DanhSach, c.ChanDs ? $"Vui lòng chọn {c.TieuDe} trong danh sách." : $"{c.TieuDe} này chưa có trong danh sách. Bấm Yes để vẫn dùng giá trị mới.", c.GoiY, chan: c.ChanDs);
            else if (c.Kieu == "ngay") t.RangBuocNgay(vung, $"{c.TieuDe} phải là ngày hợp lệ (dd/mm/yyyy).", c.GoiY);
            else if (c.Kieu is "so" or "nguyen") t.RangBuocSo(vung, 0, null, c.Kieu == "nguyen", $"{c.TieuDe} phải là số không âm.", c.GoiY);
            else if (c.DoDai > 0) t.RangBuocDoDai(vung, c.DoDai, $"{c.TieuDe} tối đa {c.DoDai} ký tự.", c.GoiY);
            else t.GoiYO(vung, c.GoiY);
        }

        var cotDs = 1;
        foreach (var (ten, giaTri) in danhSach)
        {
            tDs.Ghi(1, cotDs, ten);
            var d = 2;
            foreach (var g in giaTri.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)) tDs.Ghi(d++, cotDs, g);
            so.DatTenVung(ten, $"DanhSach!${TrangGhi.TenCot(cotDs)}$2:${TrangGhi.TenCot(cotDs)}${Math.Max(2, d - 1)}");
            cotDs++;
        }
        return so.Xuat();
    }

    // ---------- Đọc file ----------

    public sealed record DongDoc(int SoDong, Dictionary<string, string> GiaTri);

    public static List<DongDoc> Doc(SoExcel so, MauExcel mau)
    {
        foreach (var trang in so.Trang.Where(x => !x.An))
        {
            var tenTrang = MauThucDonUtil.ChuanHoaTen(trang.Ten);
            if (tenTrang.Contains("danhsach") || tenTrang == "danh sach" || tenTrang.Contains("huong dan") || tenTrang.Contains("vi du")) continue;
            foreach (var (dong, hang) in trang.Dong.Where(x => x.Key < 40))
            {
                var cotCuaMa = new Dictionary<string, int>();
                foreach (var (c, o) in hang)
                {
                    var tenCot = MauThucDonUtil.ChuanHoaTen(o.Chu.Replace("(*)", ""));
                    var cot = mau.Cot.FirstOrDefault(x => x.BiDanh.Contains(tenCot) && !cotCuaMa.ContainsKey(x.Ma));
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
        throw new ArgumentException($"Không tìm thấy dòng tiêu đề có cột \"Mã\" và \"Tên\" {mau.TenDoiTuong}. Vui lòng dùng file mẫu tải tại popup Nhập khẩu.");
    }

    // Ngày trong Excel đọc ra dạng yyyy-MM-dd; số đọc dạng chữ không phân cách nghìn.
    private static string ChuO(OExcel o) => o.So is double so && !o.LaNgay ? so.ToString("0.##########", CultureInfo.InvariantCulture) : o.Chu;

    public static decimal? DocSo(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim().Replace(" ", "");
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var a) && !(s.Contains(',') && !s.Contains('.'))) return a;
        if (decimal.TryParse(s, NumberStyles.Number, Vn, out var b)) return b;
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out a) ? a : null;
    }

    public static bool? DocCoKhong(string? s)
    {
        var b = TimKiemUtil.BoDau(s ?? "").Trim();
        if (b.Length == 0) return null;
        if (b is "co" or "x" or "1" or "true" or "yes") return true;
        if (b is "khong" or "0" or "false" or "no") return false;
        return null;
    }

    private static readonly string[] DangNgay = ["yyyy-MM-dd", "yyyy-MM-dd HH:mm", "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "dd.MM.yyyy"];
    public static DateTime? DocNgay(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        if (DateTime.TryParseExact(s, DangNgay, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d.Date;
        // Ô ngày lưu dạng số (Excel) nhưng không có định dạng ngày.
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var so) && so > 1 && so < 2958466) return DateTime.FromOADate(so).Date;
        return null;
    }

    // Chọn giá trị trong danh sách cho phép, không phân biệt hoa thường / dấu.
    public static string? Khop(IEnumerable<string> ds, string? giaTri)
    {
        var g = TimKiemUtil.BoDau(giaTri ?? "").Trim();
        return g.Length == 0 ? null : ds.FirstOrDefault(x => TimKiemUtil.BoDau(x).Trim() == g);
    }

    // ---------- Kế hoạch nhập (bước Kiểm tra dữ liệu) ----------

    public sealed class DongKeHoach
    {
        public int SoDong { get; init; }
        public Dictionary<string, string> GiaTri { get; init; } = new();
        public string TinhTrang { get; set; } = "Hợp lệ";
        public string Loai { get; set; } = "hop-le"; // hop-le | loi | bo-qua
    }

    public sealed class KeHoach
    {
        public List<DongKeHoach> Dong { get; } = [];
        public int SoHopLe => Dong.Count(x => x.Loai != "loi");
        public int SoLoi => Dong.Count(x => x.Loai == "loi");
    }

    // Dữ liệu cho bảng bước 2 trên trình duyệt.
    public static object ChoTrinhDuyet(KeHoach kh, MauExcel mau) => new
    {
        tong = kh.Dong.Count, soHopLe = kh.SoHopLe, soLoi = kh.SoLoi,
        cot = mau.Cot.Select(c => c.TieuDe),
        canhPhai = mau.Cot.Select((c, i) => new { c, i }).Where(x => x.c.Kieu is "so" or "nguyen").Select(x => x.i),
        dong = kh.Dong.Select(d => new { soDong = d.SoDong, loai = d.Loai, tinhTrang = d.TinhTrang, giaTri = mau.Cot.Select(c => d.GiaTri.GetValueOrDefault(c.Ma) ?? "") })
    };

    public static List<DongGhi> TaoDongKetQua(KeHoach kh, MauExcel mau)
    {
        var kq = new List<DongGhi>();
        foreach (var d in kh.Dong)
        {
            var g = new DongGhi();
            foreach (var (k, v) in d.GiaTri)
            {
                if (v.Length == 0) continue;
                var c = mau.Cot.FirstOrDefault(x => x.Ma == k);
                g[k] = c?.Kieu is "so" or "nguyen" && DocSo(v) is decimal so ? so : c?.Kieu == "ngay" && DocNgay(v) is DateTime ngay ? ngay : v;
            }
            g["TINHTRANG"] = d.TinhTrang;
            kq.Add(g);
        }
        return kq;
    }

    // ---------- Lưu tạm file giữa bước Kiểm tra và Thực hiện (30 phút, theo người dùng và loại danh mục) ----------

    private sealed class Tam
    {
        public DateTime HetHan; public string NguoiDung = ""; public string Loai = "";
        public List<DongDoc> Dong = []; public bool DaLuu; public byte[]? FileKetQua;
    }
    private static readonly ConcurrentDictionary<string, Tam> KhoTam = new();

    public static string LuuTam(string loai, string nguoiDung, List<DongDoc> dong)
    {
        foreach (var (k, v) in KhoTam) if (v.HetHan < DateTime.Now) KhoTam.TryRemove(k, out _);
        var token = Guid.NewGuid().ToString("N");
        KhoTam[token] = new Tam { HetHan = DateTime.Now.AddMinutes(30), NguoiDung = nguoiDung, Loai = loai, Dong = dong };
        return token;
    }

    public static (List<DongDoc> Dong, bool DaLuu, byte[]? FileKetQua)? LayTam(string loai, string? token, string nguoiDung)
    {
        if (string.IsNullOrEmpty(token) || !KhoTam.TryGetValue(token, out var v) || v.NguoiDung != nguoiDung || v.Loai != loai || v.HetHan < DateTime.Now) return null;
        return (v.Dong, v.DaLuu, v.FileKetQua);
    }

    public static void DanhDauDaLuu(string token, byte[] fileKetQua)
    {
        if (KhoTam.TryGetValue(token, out var v)) { v.DaLuu = true; v.FileKetQua = fileKetQua; }
    }
}
