using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích dùng chung cho Danh mục › Thẻ & tài khoản ngân hàng và Quỹ tiền gửi › Đối chiếu.
public static class TheNganHangUtil
{
    public const string TienToMa = "TNH";
    public static readonly string[] CacLoai = [TheNganHang.LoaiThe, TheNganHang.LoaiQr];

    // Danh sách thẻ phổ biến như CUKCUK. Thêm một lần khi danh mục còn trống; Quản lý tự bật/tắt sau đó.
    private static readonly (string Ma, string Ten, bool DangDung)[] TheMacDinh =
    [
        ("ATM", "ATM", true), ("VISA", "VISA", true), ("MASTER", "MASTER", true), ("VISA-DEBIT", "VISA Debit", false),
        ("MASTER-DEBIT", "MASTER Debit", false), ("AMEX-DEBIT", "American Express Debit", false), ("AMEX", "American Express", false),
        ("JCB", "JCB", true), ("UNIONPAY", "Union Pay", false), ("DISCOVER", "Discover", false), ("DINERS", "Diners Club", false),
    ];

    public static async Task DamBaoMacDinhAsync(NhaHangDbContext db)
    {
        var dsThem = new List<TheNganHang>();
        try
        {
            if (await db.TheNganHangs.AnyAsync()) return;
            var thuTu = 1;
            foreach (var (ma, ten, dangDung) in TheMacDinh)
                dsThem.Add(new TheNganHang { Ma = ma, Ten = ten, Loai = TheNganHang.LoaiThe, ThuTu = thuTu++, DangDung = dangDung });
            db.TheNganHangs.AddRange(dsThem);
            await db.SaveChangesAsync();
        }
        catch (Exception)
        {
            // CSDL chưa có bảng (chưa chạy nâng cấp) hoặc hai màn hình cùng thêm: bỏ các dòng vừa thêm, lần mở sau thử lại.
            foreach (var the in dsThem) db.TheNganHangs.Remove(the);
        }
    }

    public static string ChuanHoaMa(string? ma) => KiemTraUtil.ChuanHoa(ma, 20).ToUpperInvariant();
    public static bool MaHopLe(string ma) => Regex.IsMatch(ma, @"^[A-Z0-9_-]{1,20}$");

    public static string MaTiepTheo(IEnumerable<string> dsMa)
    {
        var tap = new HashSet<string>(dsMa, StringComparer.OrdinalIgnoreCase);
        var so = tap.Select(x => Regex.Match(x, "^" + TienToMa + @"(\d+)$", RegexOptions.IgnoreCase))
            .Where(x => x.Success).Select(x => int.Parse(x.Groups[1].Value)).DefaultIfEmpty(0).Max() + 1;
        while (tap.Contains(TienToMa + so.ToString("000"))) so++;
        return TienToMa + so.ToString("000");
    }

    // Tên hiển thị trên lưới đối chiếu và hóa đơn: "VISA", "QR/Chuyển khoản · Vietcombank 0123...".
    public static string TenHienThi(TheNganHang? the, string phuongThuc)
    {
        if (the == null) return phuongThuc == "Tiền mặt" ? "Tiền mặt" : phuongThuc == PtChuyenKhoan ? "Chuyển khoản" : phuongThuc + " (chưa gắn thẻ)";
        if (the.Loai == TheNganHang.LoaiQr)
            return string.Join(" · ", new[] { the.Ten, the.NganHang, the.SoTaiKhoan }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct());
        return the.Ten;
    }

    // Số chứng từ: thu bán hàng theo số hóa đơn (giống phiếu in HDxxxxxx); thu/hoàn cọc theo số phiếu thu tài khoản.
    public static string SoChungTu(ThuTien t) => t.HoaDonId is int hd ? "HD" + hd.ToString("D6") : "NTTK" + t.Id.ToString("D6");

    public static string TenLoaiGiaoDich(string loai) => loai switch
    {
        "Bán hàng" => "Bán hàng",
        "Đặt cọc" => "Thu tiền đặt cọc",
        "Hoàn cọc" => "Hoàn tiền đặt cọc",
        _ => loai
    };

    // ===================== HÌNH THỨC THANH TOÁN CỦA THU NGÂN =====================
    public const string PtTienMat = "Tiền mặt";
    public const string PtChuyenKhoan = "QR/chuyển khoản";
    public const string PtThe = "Thẻ";
    public static readonly string[] CacPhuongThuc = [PtTienMat, PtChuyenKhoan, PtThe];

    public sealed record HinhThuc(string Khoa, string Ten, string PhuongThuc, int? TheId, string? AnhQr, string? NganHang,
        string? SoTaiKhoan, string? ChuTaiKhoan);

    // Cấu hình thu tiền (một dòng Id = 1). Chưa có bảng hoặc chưa có dòng thì dùng giá trị mặc định.
    public static async Task<CauHinhThuNgan> LayCauHinhAsync(NhaHangDbContext db)
    {
        try { return await db.CauHinhThuNgans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1) ?? new CauHinhThuNgan(); }
        catch (Exception) { return new CauHinhThuNgan(); }
    }

    public static int[] DocMenhGia(string? chuoi) =>
        (chuoi ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0).Where(x => x is > 0 and <= 100000).Distinct().Take(12).ToArray();

    // Danh sách nút hình thức thanh toán theo đúng thứ tự trên popup Thu tiền:
    // Tiền mặt → Chuyển khoản chung (nếu bật) → thẻ / tài khoản đang dùng theo thứ tự hiển thị.
    public static async Task<List<HinhThuc>> LayHinhThucAsync(NhaHangDbContext db, CauHinhThuNgan cauHinh)
    {
        await DamBaoMacDinhAsync(db);
        var ds = new List<HinhThuc> { new("tien-mat", "Tiền mặt", PtTienMat, null, null, null, null, null) };
        var dsThe = new List<TheNganHang>();
        try { dsThe = await db.TheNganHangs.AsNoTracking().Where(x => x.DangDung).OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync(); }
        catch (Exception) { }
        if (cauHinh.HienChuyenKhoanChung) ds.Add(new("chuyen-khoan", "Chuyển khoản", PtChuyenKhoan, null, null, null, null, null));
        ds.AddRange(dsThe.Select(t => new HinhThuc("the-" + t.Id, t.Ten, t.Loai == TheNganHang.LoaiQr ? PtChuyenKhoan : PtThe, t.Id,
            t.AnhQr, t.NganHang, t.SoTaiKhoan, t.ChuTaiKhoan)));
        return ds;
    }
}
