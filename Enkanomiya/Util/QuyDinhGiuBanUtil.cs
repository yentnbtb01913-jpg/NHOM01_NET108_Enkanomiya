using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Đọc và áp dụng quy định giữ bàn do Quản lý thiết lập.
// Không có con số nào ghi cứng ở đây ngoài giá trị khởi tạo cho quy định mặc định
// (chỉ dùng khi CSDL chưa có quy định nào, sau đó Quản lý tự sửa trên màn hình).
public static class QuyDinhGiuBanUtil
{
    // Mã thứ theo thứ tự hiển thị trên màn hình: Thứ 2 ... Chủ nhật.
    public static readonly string[] MaThu = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

    // Số liệu của một quy định đã chọn cho một giờ hẹn cụ thể.
    public sealed record SoLieu(int Id, string Ten, int PhutDungBan, int PhutChoBao, int PhutGiuToiDa);

    // Bộ quy định đã nạp sẵn để tra nhiều lần trong một yêu cầu mà không truy vấn lại CSDL.
    public sealed class BoQuyDinh
    {
        private readonly List<QuyDinhGiuBan> _theoKhung;
        public SoLieu MacDinh { get; }

        public BoQuyDinh(QuyDinhGiuBan macDinh, List<QuyDinhGiuBan> theoKhung)
        {
            MacDinh = ChuyenDoi(macDinh);
            _theoKhung = theoKhung;
        }

        // Thời gian dùng bàn dài nhất, dùng để giới hạn vùng truy vấn đặt chỗ.
        public int PhutDungBanLonNhat => Math.Max(MacDinh.PhutDungBan, _theoKhung.Select(x => x.PhutDungBan).DefaultIfEmpty(0).Max());

        // Chọn quy định theo thứ và giờ của giờ hẹn; không rơi vào khung nào thì dùng quy định mặc định.
        public SoLieu ApDung(DateTime gioHen)
        {
            var thu = MaThuCua(gioHen);
            var gio = TimeOnly.FromDateTime(gioHen);
            var qd = _theoKhung.FirstOrDefault(q => q.CacKhungGio.Any(k =>
                TachThu(k.CacThu).Contains(thu) && gio >= k.TuGio && gio < k.DenGio));
            return qd == null ? MacDinh : ChuyenDoi(qd);
        }

        // Tình trạng giữ bàn của một phiếu đặt chỗ tại thời điểm "bayGio" (dùng cho Sổ đặt chỗ Lễ tân).
        public TinhTrangGiu Xet(DatCho d, DateTime bayGio)
        {
            var qd = ApDung(d.GioDen);
            var conCho = d.TrangThai is "Chờ xếp bàn" or "Đã xếp bàn";
            var baoLuc = d.GioDen.AddMinutes(qd.PhutChoBao);
            var nhaLuc = d.GioDen.AddMinutes(qd.PhutGiuToiDa);
            return new TinhTrangGiu(qd, conCho && bayGio > baoLuc, d.TrangThai == "Đã xếp bàn" && bayGio > nhaLuc,
                baoLuc, nhaLuc, d.GioDen.AddMinutes(-qd.PhutDungBan), d.GioDen.AddMinutes(qd.PhutDungBan));
        }
    }

    // QuaGioChoBao: khách quá giờ hẹn + thời gian chờ mà chưa đến (Lễ tân cần gọi khách).
    // DaNhaBan: quá thời gian giữ tối đa, bàn đã được nhả cho khách khác.
    // KhongNhanTu / BanDenHet: khoảng bàn bị chặn quanh giờ hẹn (theo thời gian dùng bàn).
    public sealed record TinhTrangGiu(SoLieu QuyDinh, bool QuaGioChoBao, bool DaNhaBan,
        DateTime BaoLuc, DateTime NhaLuc, DateTime KhongNhanTu, DateTime BanDenHet);

    private static SoLieu ChuyenDoi(QuyDinhGiuBan q) => new(q.Id, q.Ten, q.PhutDungBan, q.PhutChoBao, q.PhutGiuToiDa);

    public static string MaThuCua(DateTime ngay) => ngay.DayOfWeek switch
    {
        DayOfWeek.Monday => "T2",
        DayOfWeek.Tuesday => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday => "T5",
        DayOfWeek.Friday => "T6",
        DayOfWeek.Saturday => "T7",
        _ => "CN"
    };

    public static HashSet<string> TachThu(string? cacThu) =>
        (cacThu ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => MaThu.Contains(x)).ToHashSet();

    // Ghép mã thứ theo đúng thứ tự T2 → CN, bỏ mã lạ.
    public static string GhepThu(IEnumerable<string> cacThu)
    {
        var tap = cacThu.Select(x => x.Trim()).ToHashSet();
        return string.Join(",", MaThu.Where(tap.Contains));
    }

    // Hiển thị gọn cho người dùng: "T2–T6", "T7, CN", "Cả tuần".
    public static string MoTaThu(string? cacThu)
    {
        var tap = TachThu(cacThu);
        if (tap.Count == 7) return "Cả tuần";
        var chiSo = MaThu.Select((m, i) => (m, i)).Where(x => tap.Contains(x.m)).Select(x => x.i).ToList();
        if (chiSo.Count >= 3 && chiSo[^1] - chiSo[0] == chiSo.Count - 1) return $"{MaThu[chiSo[0]]}–{MaThu[chiSo[^1]]}";
        return string.Join(", ", chiSo.Select(i => MaThu[i]));
    }

    // Bảo đảm luôn có đúng một quy định mặc định; tạo mới nếu CSDL chưa có.
    public static async Task<QuyDinhGiuBan> BaoDamMacDinhAsync(NhaHangDbContext db)
    {
        var macDinh = await db.QuyDinhGiuBans.FirstOrDefaultAsync(x => x.LaMacDinh);
        if (macDinh != null) return macDinh;
        macDinh = new QuyDinhGiuBan
        {
            Ten = "Mặc định cả ngày",
            PhutDungBan = 120,
            PhutChoBao = 5,
            PhutGiuToiDa = 30,
            LaMacDinh = true,
            DangApDung = true,
            GhiChu = "Áp dụng khi giờ hẹn không rơi vào khung giờ của quy định nào khác."
        };
        db.QuyDinhGiuBans.Add(macDinh);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (Exception)
        {
            // Hai yêu cầu cùng tạo quy định mặc định một lúc: bỏ bản vừa thêm, đọc lại bản đã có
            // (nếu lỗi do nguyên nhân khác thì lần đọc lại cũng báo lỗi như bình thường).
            db.QuyDinhGiuBans.Remove(macDinh);
            macDinh = await db.QuyDinhGiuBans.FirstAsync(x => x.LaMacDinh);
        }
        return macDinh;
    }

    // Nạp toàn bộ quy định đang áp dụng kèm khung giờ.
    public static async Task<BoQuyDinh> TaiAsync(NhaHangDbContext db)
    {
        var macDinh = await BaoDamMacDinhAsync(db);
        var theoKhung = await db.QuyDinhGiuBans.AsNoTracking().Include(x => x.CacKhungGio)
            .Where(x => !x.LaMacDinh && x.DangApDung).OrderBy(x => x.Id).ToListAsync();
        return new BoQuyDinh(macDinh, theoKhung);
    }

    // Kiểm tra ba mốc phút. Trả về thông báo lỗi hoặc null nếu hợp lệ.
    public static string? KiemTraSoPhut(int phutDungBan, int phutChoBao, int phutGiuToiDa)
    {
        if (phutDungBan <= 0 || phutChoBao <= 0 || phutGiuToiDa <= 0) return "Các mốc thời gian phải lớn hơn 0 phút.";
        if (phutDungBan > 1440) return "Thời gian dùng bàn tối đa 1440 phút (24 giờ).";
        if (phutChoBao >= phutGiuToiDa) return "Thời gian chờ trước khi báo phải nhỏ hơn thời gian giữ bàn tối đa.";
        if (phutGiuToiDa >= phutDungBan) return "Thời gian giữ bàn tối đa phải nhỏ hơn thời gian dùng bàn.";
        return null;
    }

    // Hai khung trùng nhau khi có chung ít nhất một thứ và khoảng giờ giao nhau.
    public static bool KhungTrungNhau(KhungGioGiuBan a, KhungGioGiuBan b) =>
        TachThu(a.CacThu).Overlaps(TachThu(b.CacThu)) && a.TuGio < b.DenGio && b.TuGio < a.DenGio;

    public static string MoTaKhung(KhungGioGiuBan k) => $"{MoTaThu(k.CacThu)} {k.TuGio:HH:mm}–{k.DenGio:HH:mm}";
}
