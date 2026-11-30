namespace QuanLyNhaHangMVC.Util.Excel;

// Nhập khẩu Excel (giống CUKCUK) - "Khi gặp dữ liệu đã có trong hệ thống thì":
//   Cập nhật: cập nhật dữ liệu từ tệp, KHÔNG xóa thông tin đã có. Danh sách con (định lượng, sở thích...) được GỘP:
//             dòng trùng khóa thì sửa, dòng mới thì thêm, dòng cũ không có trong tệp thì giữ nguyên.
//   Ghi đè:   như Cập nhật, riêng danh sách được chỉ định (thực đơn: Định lượng NVL) THAY TOÀN BỘ bằng dữ liệu trong tệp.
//             Tệp không có dòng nào cho danh sách đó thì giữ nguyên (không xóa trắng).
//   Bỏ qua:   không thay đổi dữ liệu đã có, chỉ thêm mới.
// Dùng chung cho các màn hình nhập khẩu (Thực đơn, sau này Nguyên vật liệu, Chi phí...).
public static class GopDanhSachUtil
{
    public const string CapNhat = "capNhat";
    public const string GhiDe = "ghiDe";
    public const string BoQua = "boQua";

    public static string ChuanHoa(string? cheDo) => cheDo is GhiDe or BoQua ? cheDo : CapNhat;
    public static string TenCheDo(string cheDo) => cheDo switch { GhiDe => "Ghi đè", BoQua => "Bỏ qua", _ => "Cập nhật" };

    // Kết quả so sánh một danh sách con: thêm / sửa / giữ (gộp) hoặc bỏ (thay toàn bộ).
    public sealed record SoSanh(int Them, int Sua, int Giu, int Bo, bool Thay)
    {
        public bool CoDoi => Them + Sua + Bo > 0;
    }

    // cu, moi: (khóa so khớp, giá trị so sánh). Khóa không phân biệt hoa thường; khóa trùng trong tệp thì dòng sau thắng.
    public static SoSanh SoSanhDs(IEnumerable<(string Khoa, string GiaTri)> cu, IEnumerable<(string Khoa, string GiaTri)> moi, bool thayToanBo)
    {
        var dCu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in cu) dCu.TryAdd(k, v);
        var dMoi = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in moi) dMoi[k] = v;
        int them = 0, sua = 0;
        foreach (var (k, v) in dMoi)
        {
            if (!dCu.TryGetValue(k, out var c)) them++;
            else if (!string.Equals(c, v, StringComparison.Ordinal)) sua++;
        }
        var khongCoTrongTep = dCu.Keys.Count(k => !dMoi.ContainsKey(k));
        return thayToanBo ? new(them, sua, 0, khongCoTrongTep, true) : new(them, sua, khongCoTrongTep, 0, false);
    }

    // Mô tả ngắn cho cột thay đổi ở bước Kiểm tra dữ liệu.
    public static string MoTa(SoSanh s, int soCu, int soMoi)
    {
        if (s.Thay) return $"thay {soCu} dòng bằng {soMoi} dòng" + (s.Bo > 0 ? $" (bỏ {s.Bo})" : "");
        var phan = new List<string>();
        if (s.Them > 0) phan.Add($"thêm {s.Them}");
        if (s.Sua > 0) phan.Add($"sửa {s.Sua}");
        if (s.Giu > 0) phan.Add($"giữ {s.Giu}");
        return string.Join(", ", phan);
    }

    // Ghi vào CSDL: gộp (thayToanBo = false) hoặc thay toàn bộ (true) danh sách con đang có bằng dữ liệu trong tệp.
    public static void Gop<TE, TM>(List<TE> dsCu, IEnumerable<TM> dsMoi, Func<TE, string> khoaCu, Func<TM, string> khoaMoi,
        Action<TE, TM> sua, Func<TM, TE> tao, Action<TE> them, Action<TE> xoa, bool thayToanBo)
    {
        var theoKhoa = new Dictionary<string, TE>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in dsCu)
        {
            var k = khoaCu(e);
            if (theoKhoa.ContainsKey(k)) { if (thayToanBo) xoa(e); continue; }
            theoKhoa[k] = e;
        }
        var coTrongTep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in dsMoi)
        {
            var k = khoaMoi(m);
            coTrongTep.Add(k);
            if (theoKhoa.TryGetValue(k, out var e)) sua(e, m);
            else { var moi = tao(m); theoKhoa[k] = moi; them(moi); }
        }
        if (thayToanBo)
            foreach (var (k, e) in theoKhoa)
                if (!coTrongTep.Contains(k)) xoa(e);
    }
}
