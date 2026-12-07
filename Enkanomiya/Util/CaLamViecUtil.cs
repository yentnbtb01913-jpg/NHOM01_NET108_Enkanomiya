using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Danh sách ca làm việc của Thu ngân do Quản lý thiết lập (Chức năng nhân viên › Thu ngân › Ca làm việc).
// Lưu một dòng JSON trong bảng ThietLapHeThongs (khóa TN.CaLamViec), không cần thêm bảng.
// Ca đã mở lưu TÊN ca vào CaLamViecs.TenCa nên đổi tên / ngừng dùng ca không làm sai lịch sử.
public static class CaLamViecUtil
{
    public const string Khoa = "TN.CaLamViec";
    public const int SoCaToiDa = 10;
    public const int DoDaiTenToiDa = 30;

    // Một ca: tên, giờ bắt đầu, giờ kết thúc ("HH:mm"; kết thúc nhỏ hơn bắt đầu = ca qua đêm), đang dùng.
    public sealed record Ca(string Ten, string Tu, string Den, bool DangDung);

    // Giá trị khởi tạo khi Quản lý chưa thiết lập (giữ đúng 3 ca Sáng / Chiều / Tối hệ thống đang dùng).
    public static readonly Ca[] MacDinh =
    [
        new("Sáng", "06:00", "14:00", true),
        new("Chiều", "14:00", "18:00", true),
        new("Tối", "18:00", "23:00", true),
    ];

    private static readonly JsonSerializerOptions TuyChonJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Toàn bộ danh sách (kể cả ca ngừng dùng); chưa thiết lập hoặc dữ liệu hỏng thì dùng mặc định.
    public static async Task<List<Ca>> LayAsync(NhaHangDbContext db)
    {
        try
        {
            var dong = await db.ThietLapHeThongs.AsNoTracking().FirstOrDefaultAsync(x => x.Ma == Khoa);
            if (dong != null && !string.IsNullOrWhiteSpace(dong.GiaTri))
            {
                var ds = JsonSerializer.Deserialize<List<Ca>>(dong.GiaTri, TuyChonJson);
                if (ds != null && ds.Count > 0 && ds.Any(x => x.DangDung)) return ds;
            }
        }
        catch (Exception) { /* Bảng chưa có hoặc JSON hỏng: dùng mặc định. */ }
        return [.. MacDinh];
    }

    // Ca đang dùng, đúng thứ tự Quản lý sắp.
    public static List<Ca> DangDung(IEnumerable<Ca> ds) => ds.Where(x => x.DangDung).ToList();

    // Ca có khung giờ chứa thời điểm đang xét (để chọn sẵn khi mở ca); không có thì ca đang dùng đầu tiên.
    public static Ca? ChonTheoGio(IEnumerable<Ca> ds, TimeOnly luc)
    {
        var dung = DangDung(ds);
        foreach (var c in dung)
        {
            if (!TimeOnly.TryParseExact(c.Tu, "HH:mm", out var tu) || !TimeOnly.TryParseExact(c.Den, "HH:mm", out var den)) continue;
            var trongCa = tu < den ? luc >= tu && luc < den : luc >= tu || luc < den;
            if (trongCa) return c;
        }
        return dung.FirstOrDefault();
    }

    // Đọc các mảng song song gửi từ bảng ca; trả về (danh sách, lỗi).
    public static (List<Ca> Ds, string? Loi) DocForm(string[]? ten, string[]? tu, string[]? den, string[]? dangDung)
    {
        ten ??= []; tu ??= []; den ??= []; dangDung ??= [];
        var ds = new List<Ca>();
        if (ten.Length == 0) return (ds, "Hãy có ít nhất một ca làm việc.");
        if (ten.Length > SoCaToiDa) return (ds, $"Tối đa {SoCaToiDa} ca làm việc.");
        if (tu.Length != ten.Length || den.Length != ten.Length || dangDung.Length != ten.Length) return (ds, "Dữ liệu ca không hợp lệ, hãy tải lại trang.");
        for (var i = 0; i < ten.Length; i++)
        {
            var dong = i + 1;
            var t = KiemTraUtil.ChuanHoa(ten[i], DoDaiTenToiDa + 1);
            if (t.Length == 0) return (ds, $"Dòng {dong}: hãy nhập tên ca.");
            if (t.Length > DoDaiTenToiDa) return (ds, $"Dòng {dong}: tên ca tối đa {DoDaiTenToiDa} ký tự.");
            if (ds.Any(x => string.Equals(x.Ten, t, StringComparison.OrdinalIgnoreCase))) return (ds, $"Dòng {dong}: tên ca \"{t}\" bị trùng.");
            if (!TimeOnly.TryParseExact(tu[i], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gioTu))
                return (ds, $"Dòng {dong}: giờ bắt đầu không hợp lệ.");
            if (!TimeOnly.TryParseExact(den[i], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gioDen))
                return (ds, $"Dòng {dong}: giờ kết thúc không hợp lệ.");
            if (gioTu == gioDen) return (ds, $"Dòng {dong}: giờ bắt đầu và kết thúc phải khác nhau.");
            ds.Add(new Ca(t, gioTu.ToString("HH:mm"), gioDen.ToString("HH:mm"), dangDung[i] == "true"));
        }
        if (!ds.Any(x => x.DangDung)) return (ds, "Phải có ít nhất một ca đang dùng.");
        return (ds, null);
    }

    // Ghi danh sách; trả về true nếu có thay đổi.
    public static async Task<bool> LuuAsync(NhaHangDbContext db, List<Ca> ds, int nguoiId)
    {
        var giaTri = JsonSerializer.Serialize(ds, TuyChonJson);
        var dong = await db.ThietLapHeThongs.FirstOrDefaultAsync(x => x.Ma == Khoa);
        if (dong == null) { dong = new ThietLapHeThong { Ma = Khoa }; db.ThietLapHeThongs.Add(dong); }
        else if (dong.GiaTri == giaTri) return false;
        dong.GiaTri = giaTri; dong.CapNhatLuc = DateTime.Now; dong.NguoiCapNhatId = nguoiId;
        return true;
    }
}
