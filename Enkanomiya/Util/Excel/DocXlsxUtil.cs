using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace QuanLyNhaHangMVC.Util.Excel;

// Đọc file .xlsx (Excel 2007 trở lên, LibreOffice, WPS, Google Sheets): file nén chứa các tệp XML.
// Tìm trang theo workbook.xml (không mặc định sheet1), đọc chuỗi dùng chung, kiểu ô, giá trị công thức đã tính và ô ngày.
public static class DocXlsxUtil
{
    private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace NsQuanHe = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace NsGoi = "http://schemas.openxmlformats.org/package/2006/relationships";
    // Một số phần mềm ghi theo chuẩn "Strict" với namespace khác.
    private static readonly XNamespace NsStrict = "http://purl.oclc.org/ooxml/spreadsheetml/main";
    private static readonly XNamespace NsQuanHeStrict = "http://purl.oclc.org/ooxml/officeDocument/relationships";

    public static SoExcel Doc(byte[] duLieu, int gioiHanDong)
    {
        using var boNho = new MemoryStream(duLieu, false);
        ZipArchive zip;
        try { zip = new ZipArchive(boNho, ZipArchiveMode.Read); }
        catch (InvalidDataException) { throw new ArgumentException("File .xlsx bị hỏng hoặc chưa tải xong, không mở được."); }
        using (zip)
        {
            var soTay = LayEntry(zip, "xl/workbook.xml") ?? TimEntry(zip, "workbook.xml");
            if (soTay == null)
            {
                if (zip.GetEntry("word/document.xml") != null) throw new ArgumentException("Đây là file Word, không phải file Excel.");
                if (zip.GetEntry("ppt/presentation.xml") != null) throw new ArgumentException("Đây là file PowerPoint, không phải file Excel.");
                throw new ArgumentException("File nén này không phải file Excel (.xlsx).");
            }
            var thuMucSoTay = Path.GetDirectoryName(soTay.FullName)?.Replace('\\', '/') ?? "xl";
            var xmlSoTay = DocXml(soTay);
            var ns = xmlSoTay.Root?.Name.Namespace ?? Ns;
            var nsQh = ns == NsStrict ? NsQuanHeStrict : NsQuanHe;
            var he1904 = xmlSoTay.Descendants(ns + "workbookPr").Any(x => (string?)x.Attribute("date1904") is "1" or "true");

            var quanHe = DocQuanHe(zip, thuMucSoTay + "/_rels/" + Path.GetFileName(soTay.FullName) + ".rels", thuMucSoTay);
            var chuoiChung = DocChuoiChung(zip, quanHe, thuMucSoTay, ns);
            var kieuNgay = DocKieuNgay(zip, quanHe, thuMucSoTay, ns);

            var ketQua = new SoExcel { DinhDang = "xlsx" };
            foreach (var trang in xmlSoTay.Descendants(ns + "sheet"))
            {
                var ten = (string?)trang.Attribute("name") ?? "";
                var id = (string?)trang.Attribute(nsQh + "id") ?? (string?)trang.Attribute(NsQuanHe + "id") ?? "";
                if (!quanHe.TryGetValue(id, out var duongDan)) continue;
                var entry = LayEntry(zip, duongDan);
                if (entry == null) continue;
                var an = (string?)trang.Attribute("state") is "hidden" or "veryHidden";
                var bang = new TrangExcel { Ten = ten, An = an };
                DocTrang(entry, bang, chuoiChung, kieuNgay, he1904, ns, gioiHanDong);
                ketQua.Trang.Add(bang);
            }
            if (ketQua.Trang.Count == 0) throw new ArgumentException("File Excel không có trang tính nào đọc được.");
            return ketQua;
        }
    }

    private static void DocTrang(ZipArchiveEntry entry, TrangExcel bang, List<string> chuoiChung,
        HashSet<int> kieuNgay, bool he1904, XNamespace ns, int gioiHanDong)
    {
        if (entry.Length > 60_000_000) throw new ArgumentException($"Trang \"{bang.Ten}\" quá lớn để xử lý.");
        using var luong = entry.Open();
        using var doc = XmlReader.Create(luong, CaiDatAnToan());
        var dongHienTai = -1;
        var soDong = 0;
        // Đọc tuần tự (không nạp cả trang vào bộ nhớ) để file lớn vẫn nhẹ.
        // XNode.ReadFrom tự chuyển sang nút kế tiếp, nên chỉ gọi Read() khi không lấy phần tử ô.
        doc.MoveToContent();
        while (!doc.EOF)
        {
            if (doc.NodeType != XmlNodeType.Element) { doc.Read(); continue; }
            if (doc.LocalName == "row")
            {
                var r = doc.GetAttribute("r");
                dongHienTai = int.TryParse(r, out var soR) ? soR - 1 : dongHienTai + 1;
                if (++soDong > gioiHanDong + 50) throw new ArgumentException($"Trang \"{bang.Ten}\" vượt quá {gioiHanDong} dòng trong một lần nhập.");
                doc.Read();
                continue;
            }
            if (doc.LocalName != "c") { doc.Read(); continue; }
            var o = (XElement)XNode.ReadFrom(doc);
            var (dong, cot) = DiaChi((string?)o.Attribute("r"), dongHienTai, bang);
            var giaTri = DocO(o, chuoiChung, kieuNgay, he1904, ns);
            if (giaTri != null) bang.Dat(dong, cot, giaTri);
        }
    }

    private static OExcel? DocO(XElement o, List<string> chuoiChung, HashSet<int> kieuNgay, bool he1904, XNamespace ns)
    {
        var kieu = (string?)o.Attribute("t") ?? "n";
        var v = (string?)o.Element(ns + "v");
        switch (kieu)
        {
            case "s":
                return int.TryParse(v, out var chiSo) && chiSo >= 0 && chiSo < chuoiChung.Count ? OExcelUtil.TuChu(chuoiChung[chiSo]) : null;
            case "inlineStr":
                return OExcelUtil.TuChu(string.Concat(o.Descendants(ns + "t").Select(x => x.Value)));
            case "str":
                return OExcelUtil.TuChu(v);
            case "b":
                return OExcelUtil.TuChu(v == "1" ? "TRUE" : "FALSE");
            case "e":
                return null;
            case "d":
                return DateTime.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var ngay)
                    ? OExcelUtil.TuSo(ngay.ToOADate(), true) : OExcelUtil.TuChu(v);
            default:
                if (string.IsNullOrEmpty(v)) return null;
                if (!double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var so))
                    return OExcelUtil.TuChu(v);
                var laNgay = int.TryParse((string?)o.Attribute("s"), out var kieuO) && kieuNgay.Contains(kieuO);
                return OExcelUtil.TuSo(so, laNgay, he1904);
        }
    }

    // Địa chỉ ô "AB12" thành chỉ số (dòng, cột) từ 0; ô thiếu địa chỉ thì nối tiếp ô trước trên cùng dòng.
    private static (int, int) DiaChi(string? r, int dongHienTai, TrangExcel bang)
    {
        if (!string.IsNullOrEmpty(r))
        {
            var cot = 0; var i = 0;
            while (i < r.Length && char.IsLetter(r[i])) { cot = cot * 26 + char.ToUpperInvariant(r[i]) - 'A' + 1; i++; }
            if (cot > 0 && int.TryParse(r[i..], out var dong)) return (dong - 1, cot - 1);
        }
        var cotTruoc = bang.Dong.TryGetValue(dongHienTai, out var hang) && hang.Count > 0 ? hang.Keys.Max() : -1;
        return (dongHienTai, cotTruoc + 1);
    }

    private static List<string> DocChuoiChung(ZipArchive zip, Dictionary<string, string> quanHe, string thuMuc, XNamespace ns)
    {
        var entry = TimTheoLoai(zip, quanHe, "sharedStrings") ?? LayEntry(zip, thuMuc + "/sharedStrings.xml");
        if (entry == null) return [];
        if (entry.Length > 80_000_000) throw new ArgumentException("File chứa quá nhiều chữ để xử lý.");
        var ketQua = new List<string>();
        using var luong = entry.Open();
        using var doc = XmlReader.Create(luong, CaiDatAnToan());
        doc.MoveToContent();
        while (!doc.EOF)
        {
            if (doc.NodeType != XmlNodeType.Element || doc.LocalName != "si") { doc.Read(); continue; }
            var si = (XElement)XNode.ReadFrom(doc);
            // Bỏ phần phiên âm (rPh) của tiếng Nhật, chỉ lấy chữ thật.
            ketQua.Add(string.Concat(si.Descendants().Where(x => x.Name.LocalName == "t" && x.Parent?.Name.LocalName != "rPh").Select(x => x.Value)));
        }
        return ketQua;
    }

    // Tập các kiểu ô (chỉ số cellXfs) có định dạng ngày/giờ.
    private static HashSet<int> DocKieuNgay(ZipArchive zip, Dictionary<string, string> quanHe, string thuMuc, XNamespace ns)
    {
        var ketQua = new HashSet<int>();
        var entry = TimTheoLoai(zip, quanHe, "styles") ?? LayEntry(zip, thuMuc + "/styles.xml");
        if (entry == null) return ketQua;
        var xml = DocXml(entry);
        var dinhDangRieng = xml.Descendants(ns + "numFmt").ToDictionary(
            x => (int?)x.Attribute("numFmtId") ?? -1, x => (string?)x.Attribute("formatCode") ?? "");
        var chiSo = 0;
        foreach (var xf in xml.Descendants(ns + "cellXfs").Elements(ns + "xf"))
        {
            var ma = (int?)xf.Attribute("numFmtId") ?? 0;
            if (OExcelUtil.MaDinhDangLaNgay(ma) || (dinhDangRieng.TryGetValue(ma, out var chuoi) && OExcelUtil.ChuoiDinhDangLaNgay(chuoi)))
                ketQua.Add(chiSo);
            chiSo++;
        }
        return ketQua;
    }

    private static Dictionary<string, string> DocQuanHe(ZipArchive zip, string duongDan, string thuMucGoc)
    {
        var ketQua = new Dictionary<string, string>();
        var entry = LayEntry(zip, duongDan);
        if (entry == null) return ketQua;
        foreach (var qh in DocXml(entry).Descendants().Where(x => x.Name.LocalName == "Relationship"))
        {
            var id = (string?)qh.Attribute("Id"); var dich = (string?)qh.Attribute("Target");
            if (id == null || dich == null) continue;
            var day = dich.StartsWith('/') ? dich.TrimStart('/') : thuMucGoc + "/" + dich;
            ketQua[id] = ChuanHoaDuongDan(day) + "|" + ((string?)qh.Attribute("Type") ?? "");
        }
        // Giá trị lưu dạng "đường dẫn|loại quan hệ"; tách ra khi dùng.
        return ketQua;
    }

    private static ZipArchiveEntry? TimTheoLoai(ZipArchive zip, Dictionary<string, string> quanHe, string loai)
    {
        var muc = quanHe.Values.FirstOrDefault(x => x.Split('|')[1].EndsWith("/" + loai, StringComparison.OrdinalIgnoreCase));
        return muc == null ? null : LayEntry(zip, muc.Split('|')[0]);
    }

    private static ZipArchiveEntry? LayEntry(ZipArchive zip, string duongDan)
    {
        var sach = ChuanHoaDuongDan(duongDan.Split('|')[0]);
        return zip.GetEntry(sach) ?? zip.Entries.FirstOrDefault(x => string.Equals(x.FullName.Replace('\\', '/'), sach, StringComparison.OrdinalIgnoreCase));
    }

    private static ZipArchiveEntry? TimEntry(ZipArchive zip, string tenTep) =>
        zip.Entries.FirstOrDefault(x => x.FullName.EndsWith("/" + tenTep, StringComparison.OrdinalIgnoreCase));

    // Gộp "a/b/../c" thành "a/c".
    private static string ChuanHoaDuongDan(string duongDan)
    {
        var phan = new List<string>();
        foreach (var p in duongDan.Replace('\\', '/').Split('/'))
        {
            if (p is "" or ".") continue;
            if (p == "..") { if (phan.Count > 0) phan.RemoveAt(phan.Count - 1); continue; }
            phan.Add(p);
        }
        return string.Join('/', phan);
    }

    private static XDocument DocXml(ZipArchiveEntry entry)
    {
        if (entry.Length > 30_000_000) throw new ArgumentException("Một phần của file Excel quá lớn để xử lý.");
        using var luong = entry.Open();
        using var doc = XmlReader.Create(luong, CaiDatAnToan());
        return XDocument.Load(doc);
    }

    // Cấm DTD và thực thể bên ngoài khi đọc XML do người dùng tải lên.
    private static XmlReaderSettings CaiDatAnToan() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true };
}
