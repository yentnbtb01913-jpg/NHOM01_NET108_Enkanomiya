using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace QuanLyNhaHangMVC.Util.Excel;

// Các dạng "Excel" thực chất là văn bản mà phần mềm cũ hay xuất ra (nhiều khi vẫn đặt đuôi .xls):
//  - CSV (phân cách bằng dấu phẩy, chấm phẩy hoặc tab);
//  - bảng HTML (nhiều phần mềm web xuất "Excel" theo kiểu này);
//  - XML Spreadsheet 2003 của Excel.
public static class DocVanBanUtil
{
    static DocVanBanUtil() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    // Nhận ra mã hóa: có BOM thì theo BOM; không có thì thử UTF-8, sai thì dùng bảng mã tiếng Việt Windows-1258.
    public static string GiaiMa(byte[] d)
    {
        if (d.Length >= 3 && d[0] == 0xEF && d[1] == 0xBB && d[2] == 0xBF) return Encoding.UTF8.GetString(d, 3, d.Length - 3);
        if (d.Length >= 2 && d[0] == 0xFF && d[1] == 0xFE) return Encoding.Unicode.GetString(d, 2, d.Length - 2);
        if (d.Length >= 2 && d[0] == 0xFE && d[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(d, 2, d.Length - 2);
        try { return new UTF8Encoding(false, true).GetString(d); }
        catch (DecoderFallbackException) { return Encoding.GetEncoding(1258).GetString(d); }
    }

    public static bool LaHtml(string vanBan)
    {
        var dau = vanBan.Length > 4000 ? vanBan[..4000] : vanBan;
        return Regex.IsMatch(dau, @"<\s*(html|table|tr)\b", RegexOptions.IgnoreCase);
    }

    public static bool LaXml2003(string vanBan)
    {
        var dau = vanBan.Length > 4000 ? vanBan[..4000] : vanBan;
        return dau.TrimStart().StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) &&
               dau.Contains("urn:schemas-microsoft-com:office:spreadsheet", StringComparison.OrdinalIgnoreCase);
    }

    // CSV theo chuẩn RFC 4180: ô có dấu ngoặc kép được phép chứa dấu phân cách và xuống dòng.
    public static SoExcel DocCsv(string vanBan, int gioiHanDong)
    {
        var dongDau = vanBan.Split('\n', 2)[0];
        var phanCach = new[] { ';', '\t', ',' }.OrderByDescending(x => dongDau.Count(c => c == x)).First();
        var trang = new TrangExcel { Ten = "CSV" };
        int dong = 0, cot = 0;
        var o = new StringBuilder();
        var trongNgoac = false;
        for (var i = 0; i < vanBan.Length; i++)
        {
            var c = vanBan[i];
            if (trongNgoac)
            {
                if (c == '"' && i + 1 < vanBan.Length && vanBan[i + 1] == '"') { o.Append('"'); i++; }
                else if (c == '"') trongNgoac = false;
                else o.Append(c);
                continue;
            }
            if (c == '"' && o.Length == 0) { trongNgoac = true; continue; }
            if (c == phanCach) { Ghi(); cot++; continue; }
            if (c == '\r') continue;
            if (c == '\n')
            {
                Ghi(); dong++; cot = 0;
                if (dong > gioiHanDong + 50) throw new ArgumentException($"File CSV vượt quá {gioiHanDong} dòng trong một lần nhập.");
                continue;
            }
            o.Append(c);
        }
        Ghi();
        var ketQua = new SoExcel { DinhDang = "csv" };
        ketQua.Trang.Add(trang);
        return ketQua;

        void Ghi()
        {
            if (o.Length > 0) trang.Dat(dong, cot, OExcelUtil.TuChu(o.ToString()));
            o.Clear();
        }
    }

    // Bảng HTML: mỗi thẻ table là một trang; tôn trọng colspan/rowspan để cột không bị lệch.
    public static SoExcel DocHtml(string vanBan, int gioiHanDong)
    {
        var ketQua = new SoExcel { DinhDang = "html" };
        var soBang = 0;
        foreach (Match bang in Regex.Matches(vanBan, @"<table\b.*?</table\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(5)))
        {
            var trang = new TrangExcel { Ten = "Bảng " + (++soBang) };
            var daChiem = new HashSet<(int, int)>();
            var dong = 0;
            foreach (Match tr in Regex.Matches(bang.Value, @"<tr\b.*?</tr\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(5)))
            {
                if (dong > gioiHanDong + 50) throw new ArgumentException($"Bảng vượt quá {gioiHanDong} dòng trong một lần nhập.");
                var cot = 0;
                foreach (Match td in Regex.Matches(tr.Value, @"<t[dh]\b([^>]*)>(.*?)</t[dh]\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromSeconds(5)))
                {
                    while (daChiem.Contains((dong, cot))) cot++;
                    var thuocTinh = td.Groups[1].Value;
                    var ngang = SoThuocTinh(thuocTinh, "colspan"); var doc = SoThuocTinh(thuocTinh, "rowspan");
                    var chu = Regex.Replace(td.Groups[2].Value, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
                    chu = WebUtility.HtmlDecode(Regex.Replace(chu, "<[^>]+>", "")).Replace(' ', ' ').Trim();
                    if (chu.Length > 0) trang.Dat(dong, cot, OExcelUtil.TuChu(chu));
                    for (var a = 0; a < doc; a++) for (var b = 0; b < ngang; b++) daChiem.Add((dong + a, cot + b));
                    cot += ngang;
                }
                dong++;
            }
            ketQua.Trang.Add(trang);
        }
        if (ketQua.Trang.Count == 0) throw new ArgumentException("File không có bảng dữ liệu nào đọc được.");
        return ketQua;
    }

    // XML Spreadsheet 2003: Workbook › Worksheet › Table › Row › Cell › Data (có ss:Index khi bỏ qua ô).
    public static SoExcel DocXml2003(string vanBan, int gioiHanDong)
    {
        XDocument xml;
        using (var doc = XmlReader.Create(new StringReader(vanBan), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            xml = XDocument.Load(doc);
        XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";
        var ketQua = new SoExcel { DinhDang = "xml" };
        foreach (var ws in xml.Descendants(ss + "Worksheet"))
        {
            var trang = new TrangExcel { Ten = (string?)ws.Attribute(ss + "Name") ?? "Trang" };
            var dong = -1;
            foreach (var row in ws.Descendants(ss + "Row"))
            {
                dong = int.TryParse((string?)row.Attribute(ss + "Index"), out var sd) ? sd - 1 : dong + 1;
                if (dong > gioiHanDong + 50) throw new ArgumentException($"Trang \"{trang.Ten}\" vượt quá {gioiHanDong} dòng.");
                var cot = -1;
                foreach (var cell in row.Elements(ss + "Cell"))
                {
                    cot = int.TryParse((string?)cell.Attribute(ss + "Index"), out var sc) ? sc - 1 : cot + 1;
                    var data = cell.Element(ss + "Data");
                    if (data != null)
                    {
                        var kieu = (string?)data.Attribute(ss + "Type");
                        if (kieu == "Number" && double.TryParse(data.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var so))
                            trang.Dat(dong, cot, OExcelUtil.TuSo(so, false));
                        else if (kieu == "DateTime" && DateTime.TryParse(data.Value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var ngay))
                            trang.Dat(dong, cot, OExcelUtil.TuSo(ngay.ToOADate(), true));
                        else trang.Dat(dong, cot, OExcelUtil.TuChu(data.Value));
                    }
                    if (int.TryParse((string?)cell.Attribute(ss + "MergeAcross"), out var gop)) cot += gop;
                }
            }
            ketQua.Trang.Add(trang);
        }
        return ketQua;
    }

    private static int SoThuocTinh(string thuocTinh, string ten)
    {
        var m = Regex.Match(thuocTinh, ten + @"\s*=\s*[""']?(\d+)", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var so) ? Math.Clamp(so, 1, 200) : 1;
    }
}
