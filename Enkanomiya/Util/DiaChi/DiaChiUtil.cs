using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.DiaChi;

// Địa chỉ hành chính 2 cấp sau sáp nhập (34 tỉnh/thành, khoảng 3.321 phường/xã/đặc khu).
// - Dữ liệu nạp sẵn từ Data/DiaChi/dia-chi-v2.json (cùng mã với provinces.open-api.vn v2) nên phần mềm chạy không cần mạng.
// - Quản lý bấm "Đồng bộ địa chỉ" thì máy chủ gọi API v2 để cập nhật: thêm mới / đổi tên; đơn vị không còn thì đánh dấu ngừng dùng,
//   không xóa (chứng từ, hồ sơ cũ vẫn giữ mã và tên lúc lập).
// - Nơi lưu địa chỉ (nhân viên, phiếu chi, nhà hàng) lưu cả mã lẫn tên + chuỗi đầy đủ, dùng ChuanHoaAsync để kiểm tra.
public static class DiaChiUtil
{
    public const string TepNapSan = "Data/DiaChi/dia-chi-v2.json";
    public const string DuongDanApiMacDinh = "https://provinces.open-api.vn/api/v2";

    private sealed record DonVi(int Ma, string Ten, string Loai, List<DonVi> Con);

    public sealed record KetQuaDongBo(bool ThanhCong, string ThongBao, int TinhMoi = 0, int TinhDoi = 0, int XaMoi = 0, int XaDoi = 0, int NgungDung = 0);

    // Địa chỉ đã kiểm tra: mã + tên đơn vị và chuỗi hiển thị "Số nhà đường, Phường/Xã, Tỉnh/TP".
    public sealed record DiaChiDaKiemTra(int? MaTinh, string? TenTinh, int? MaXa, string? TenXa, string? DuongPho, string? DayDu);

    // Lần chạy đầu (bảng trống) nạp sẵn từ tệp đi kèm. Đã có dữ liệu thì không làm gì.
    public static async Task NapSanAsync(NhaHangDbContext db, string thuMucGoc)
    {
        if (await db.TinhThanhs.AnyAsync()) return;
        var duongDan = Path.Combine(thuMucGoc, TepNapSan);
        if (!File.Exists(duongDan)) return;
        await using var luong = File.OpenRead(duongDan);
        using var tai = await JsonDocument.ParseAsync(luong);
        var ds = new List<DonVi>();
        foreach (var t in tai.RootElement.GetProperty("tinh").EnumerateArray())
            ds.Add(new DonVi(t.GetProperty("c").GetInt32(), t.GetProperty("t").GetString() ?? "", t.GetProperty("l").GetString() ?? "",
                t.GetProperty("w").EnumerateArray().Select(w => new DonVi(w[0].GetInt32(), w[1].GetString() ?? "", w[2].GetString() ?? "", [])).ToList()));
        await GhiAsync(db, ds, false);
    }

    // Gọi API v2 rồi cập nhật bảng. Thử lấy cả cây một lần (?depth=2); không được thì lấy từng tỉnh.
    public static async Task<KetQuaDongBo> DongBoAsync(NhaHangDbContext db, HttpClient http, string? duongDanApi, CancellationToken huy = default)
    {
        var goc = (string.IsNullOrWhiteSpace(duongDanApi) ? DuongDanApiMacDinh : duongDanApi).TrimEnd('/');
        List<DonVi> ds;
        try
        {
            ds = DocCay(await LayJsonAsync(http, $"{goc}/?depth=2", huy));
            if (ds.Count == 0 || ds.All(x => x.Con.Count == 0))
            {
                var dsTinh = DocCay(await LayJsonAsync(http, $"{goc}/p/", huy));
                ds = [];
                foreach (var t in dsTinh)
                {
                    var chiTiet = DocCay(await LayJsonAsync(http, $"{goc}/p/{t.Ma}?depth=2", huy));
                    ds.Add(chiTiet.FirstOrDefault(x => x.Ma == t.Ma) ?? t);
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return new(false, "Không kết nối được dịch vụ địa chỉ (provinces.open-api.vn). Dữ liệu đang có vẫn dùng bình thường; vui lòng thử lại sau.");
        }
        if (ds.Count < 30 || ds.Sum(x => x.Con.Count) < 3000)
            return new(false, $"Dữ liệu nhận về không đầy đủ ({ds.Count} tỉnh, {ds.Sum(x => x.Con.Count)} phường/xã) nên chưa cập nhật để tránh mất dữ liệu.");
        return await GhiAsync(db, ds, true);
    }

    private static async Task<JsonElement> LayJsonAsync(HttpClient http, string url, CancellationToken huy)
    {
        using var phanHoi = await http.GetAsync(url, huy);
        phanHoi.EnsureSuccessStatusCode();
        await using var luong = await phanHoi.Content.ReadAsStreamAsync(huy);
        using var tai = await JsonDocument.ParseAsync(luong, cancellationToken: huy);
        return tai.RootElement.Clone();
    }

    // Nhận cả dạng mảng tỉnh lẫn một đối tượng tỉnh; tỉnh có mảng "wards".
    private static List<DonVi> DocCay(JsonElement goc)
    {
        var dsTinh = goc.ValueKind == JsonValueKind.Array ? goc.EnumerateArray().ToList()
            : goc.ValueKind == JsonValueKind.Object && goc.TryGetProperty("code", out _) ? [goc] : new List<JsonElement>();
        return dsTinh.Select(t => new DonVi(DocSo(t, "code"), DocChu(t, "name"), DocChu(t, "division_type"),
            t.TryGetProperty("wards", out var w) && w.ValueKind == JsonValueKind.Array
                ? w.EnumerateArray().Select(x => new DonVi(DocSo(x, "code"), DocChu(x, "name"), DocChu(x, "division_type"), [])).ToList()
                : [])).Where(x => x.Ma > 0 && x.Ten.Length > 0).ToList();
    }

    private static int DocSo(JsonElement e, string ten) =>
        e.TryGetProperty(ten, out var v) ? v.ValueKind == JsonValueKind.Number ? v.GetInt32() : int.TryParse(v.GetString(), out var n) ? n : 0 : 0;
    private static string DocChu(JsonElement e, string ten) => e.TryGetProperty(ten, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";

    private static async Task<KetQuaDongBo> GhiAsync(NhaHangDbContext db, List<DonVi> ds, bool danhDauNgung)
    {
        var bay = DateTime.Now;
        var tinhCu = await db.TinhThanhs.ToDictionaryAsync(x => x.Id);
        var xaCu = await db.PhuongXas.ToDictionaryAsync(x => x.Id);
        int tinhMoi = 0, tinhDoi = 0, xaMoi = 0, xaDoi = 0, ngung = 0;
        var coTinh = new HashSet<int>(); var coXa = new HashSet<int>();
        foreach (var t in ds)
        {
            coTinh.Add(t.Ma);
            if (!tinhCu.TryGetValue(t.Ma, out var tc)) { db.TinhThanhs.Add(new TinhThanh { Id = t.Ma, Ten = t.Ten, Loai = t.Loai, CapNhatLuc = bay }); tinhMoi++; }
            else if (tc.Ten != t.Ten || tc.Loai != t.Loai || !tc.DangDung) { tc.Ten = t.Ten; tc.Loai = t.Loai; tc.DangDung = true; tc.CapNhatLuc = bay; tinhDoi++; }
            foreach (var x in t.Con)
            {
                if (!coXa.Add(x.Ma)) continue;
                if (!xaCu.TryGetValue(x.Ma, out var xc)) { db.PhuongXas.Add(new PhuongXa { Id = x.Ma, TinhThanhId = t.Ma, Ten = x.Ten, Loai = x.Loai, CapNhatLuc = bay }); xaMoi++; }
                else if (xc.Ten != x.Ten || xc.Loai != x.Loai || xc.TinhThanhId != t.Ma || !xc.DangDung)
                { xc.Ten = x.Ten; xc.Loai = x.Loai; xc.TinhThanhId = t.Ma; xc.DangDung = true; xc.CapNhatLuc = bay; xaDoi++; }
            }
        }
        if (danhDauNgung)
        {
            foreach (var t in tinhCu.Values.Where(x => x.DangDung && !coTinh.Contains(x.Id))) { t.DangDung = false; t.CapNhatLuc = bay; ngung++; }
            foreach (var x in xaCu.Values.Where(x => x.DangDung && !coXa.Contains(x.Id))) { x.DangDung = false; x.CapNhatLuc = bay; ngung++; }
        }
        await db.SaveChangesAsync();
        var tb = tinhMoi + tinhDoi + xaMoi + xaDoi + ngung == 0 ? "Dữ liệu địa chỉ đã mới nhất, không có thay đổi."
            : $"Đã đồng bộ địa chỉ: thêm {tinhMoi} tỉnh/{xaMoi} phường xã, cập nhật {tinhDoi} tỉnh/{xaDoi} phường xã" + (ngung > 0 ? $", ngừng dùng {ngung} đơn vị" : "") + ".";
        return new(true, tb, tinhMoi, tinhDoi, xaMoi, xaDoi, ngung);
    }

    // Kiểm tra địa chỉ gửi lên: tỉnh phải có, xã phải thuộc tỉnh. Cho phép bỏ trống toàn bộ (trừ khi batBuoc).
    // Trả lỗi dạng chuỗi (null = hợp lệ). Đơn vị đã ngừng dùng vẫn chấp nhận nếu giữ nguyên giá trị cũ (giuMaXa).
    public static async Task<(DiaChiDaKiemTra? DiaChi, string? Loi)> ChuanHoaAsync(NhaHangDbContext db, int? maTinh, int? maXa, string? duongPho,
        bool batBuoc = false, int? giuMaXa = null)
    {
        duongPho = KiemTraUtil.ChuanHoa(duongPho, 200);
        if (maTinh is null or 0)
        {
            if (maXa is > 0) return (null, "Chọn Tỉnh/Thành phố trước khi chọn Phường/Xã.");
            if (batBuoc) return (null, "Địa chỉ: chưa chọn Tỉnh/Thành phố.");
            return (new(null, null, null, null, duongPho.Length == 0 ? null : duongPho, duongPho.Length == 0 ? null : duongPho), null);
        }
        var tinh = await db.TinhThanhs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == maTinh);
        if (tinh == null) return (null, "Tỉnh/Thành phố không có trong danh mục địa chỉ.");
        PhuongXa? xa = null;
        if (maXa is > 0)
        {
            xa = await db.PhuongXas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == maXa);
            if (xa == null || xa.TinhThanhId != tinh.Id) return (null, $"Phường/Xã không thuộc {tinh.Ten}.");
            if (!xa.DangDung && xa.Id != giuMaXa) return (null, $"{xa.Ten} đã ngừng sử dụng (đã sáp nhập/đổi tên). Vui lòng chọn lại.");
        }
        else if (batBuoc) return (null, "Địa chỉ: chưa chọn Phường/Xã.");
        return (new(tinh.Id, tinh.Ten, xa?.Id, xa?.Ten, duongPho.Length == 0 ? null : duongPho, MoTa(duongPho, xa?.Ten, tinh.Ten)), null);
    }

    public static string MoTa(string? duongPho, string? tenXa, string? tenTinh) =>
        string.Join(", ", new[] { duongPho, tenXa, tenTinh }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));
}
