using System.Globalization;

namespace QuanLyNhaHangMVC.Util.Excel;

// Dạng bảng chung sau khi đọc file: mọi bộ đọc (xlsx, xls, csv, html, xml 2003) đều trả về dạng này,
// nên các bước kiểm tra và nhập phía sau không cần biết file gốc thuộc định dạng nào.

// Một ô đã chuẩn hóa: Chu là nội dung dạng chữ; So có giá trị khi ô là số (kể cả ngày giờ của Excel).
public sealed class OExcel
{
    public string Chu { get; init; } = "";
    public double? So { get; init; }
    public bool LaNgay { get; init; }
}

// Một trang tính: chỉ số dòng và cột bắt đầu từ 0.
public sealed class TrangExcel
{
    public string Ten { get; init; } = "";
    public bool An { get; init; }
    public SortedDictionary<int, SortedDictionary<int, OExcel>> Dong { get; } = new();

    public void Dat(int dong, int cot, OExcel o)
    {
        if (dong < 0 || cot < 0) return;
        if (!Dong.TryGetValue(dong, out var hang)) Dong[dong] = hang = new SortedDictionary<int, OExcel>();
        hang[cot] = o;
    }

    public OExcel? Lay(int dong, int cot) =>
        Dong.TryGetValue(dong, out var hang) && hang.TryGetValue(cot, out var o) ? o : null;

    public string Chu(int dong, int cot) => Lay(dong, cot)?.Chu ?? "";

    public int SoCot => Dong.Count == 0 ? 0 : Dong.Values.Where(x => x.Count > 0).Select(x => x.Keys.Max() + 1).DefaultIfEmpty(0).Max();
}

// Toàn bộ file: định dạng nhận ra được và các trang tính theo đúng thứ tự trong file.
public sealed class SoExcel
{
    public string DinhDang { get; init; } = "";
    public List<TrangExcel> Trang { get; } = new();
}

// Hàm dùng chung cho các bộ đọc: đổi số/ngày của Excel thành chữ thống nhất.
public static class OExcelUtil
{
    // Excel lưu ngày là số ngày kể từ 30/12/1899 (hệ 1900) hoặc 01/01/1904 (hệ 1904).
    public static OExcel TuSo(double so, bool laNgay, bool he1904 = false)
    {
        if (laNgay && so >= 0 && so < 2958466)
        {
            var goc = he1904 ? new DateTime(1904, 1, 1) : new DateTime(1899, 12, 30);
            var thoiDiem = goc.AddDays(so);
            // Chỉ có phần giờ (nhỏ hơn 1 ngày) thì ghi dạng giờ:phút.
            var chu = so < 1 ? thoiDiem.ToString("HH:mm", CultureInfo.InvariantCulture)
                : thoiDiem.TimeOfDay == TimeSpan.Zero ? thoiDiem.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : thoiDiem.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            return new OExcel { Chu = chu, So = so, LaNgay = true };
        }
        return new OExcel { Chu = SoThanhChu(so), So = so };
    }

    public static OExcel TuChu(string? chu) => new() { Chu = (chu ?? "").Trim() };

    // Số nguyên ghi không có phần thập phân; số lẻ ghi tối đa 10 chữ số, dấu chấm thập phân.
    public static string SoThanhChu(double so)
    {
        if (double.IsNaN(so) || double.IsInfinity(so)) return "";
        var lamTron = Math.Round(so, 10);
        return lamTron == Math.Floor(lamTron) && Math.Abs(lamTron) < 1e15
            ? ((long)lamTron).ToString(CultureInfo.InvariantCulture)
            : lamTron.ToString("0.##########", CultureInfo.InvariantCulture);
    }

    // Mã định dạng có sẵn của Excel là ngày/giờ: 14-22 và 45-47.
    public static bool MaDinhDangLaNgay(int ma) => ma is >= 14 and <= 22 or >= 45 and <= 47;

    // Chuỗi định dạng tự tạo là ngày/giờ khi có d, m, y, h, s nằm ngoài ngoặc kép và ngoặc vuông.
    public static bool ChuoiDinhDangLaNgay(string? dinhDang)
    {
        if (string.IsNullOrWhiteSpace(dinhDang)) return false;
        var trongNgoacKep = false; var trongNgoacVuong = false;
        foreach (var kyTu in dinhDang)
        {
            if (kyTu == '"') { trongNgoacKep = !trongNgoacKep; continue; }
            if (trongNgoacKep) continue;
            if (kyTu == '[') { trongNgoacVuong = true; continue; }
            if (kyTu == ']') { trongNgoacVuong = false; continue; }
            if (trongNgoacVuong) continue;
            if ("dDyYhHsS".Contains(kyTu)) return true;
            if (kyTu is 'm' or 'M') return true;
        }
        return false;
    }
}
