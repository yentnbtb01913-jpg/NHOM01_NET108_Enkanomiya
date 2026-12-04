using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace QuanLyNhaHangMVC.Util.Excel;

// Ghi file .xlsx có định dạng thật (tự viết theo chuẩn Open XML, không dùng thư viện ngoài):
// phông chữ, nền, viền, ô gộp, cố định tiêu đề, độ rộng/ẩn/nhóm cột, ô sổ xuống, ràng buộc nhập,
// công thức, liên kết trong file, sheet ẩn và tên vùng. Dùng để tạo file mẫu nhập khẩu và file xuất khẩu.

public sealed record KieuChu(bool Dam = false, bool Nghieng = false, bool GachChan = false,
    string Mau = "000000", double Co = 11, string Phong = "Times New Roman");

public sealed record KieuO(KieuChu? Chu = null, string? Nen = null, bool Vien = false, string CanhNgang = "general",
    string CanhDoc = "center", bool XuongDong = false, string? DinhDangSo = null, int Xoay = 0);

// Một đoạn chữ có định dạng riêng trong cùng một ô (ví dụ chữ đậm nghiêng giữa câu hướng dẫn).
public sealed record DoanChu(string Chu, bool Dam = false, bool Nghieng = false, string? Mau = null);

public sealed class TrangGhi
{
    internal readonly SortedDictionary<int, SortedDictionary<int, (string Xml, KieuO? Kieu)>> O = new();
    internal readonly SortedDictionary<int, KieuO> KieuNen = new();
    internal readonly Dictionary<(int, int), KieuO> KieuRieng = new();
    internal readonly List<string> VungGop = new();
    internal readonly SortedDictionary<int, (double Rong, bool An, int Cap, bool Thu)> Cot = new();
    internal readonly Dictionary<int, double> CaoDong = new();
    internal readonly List<string> RangBuoc = new();
    internal readonly List<string> LienKet = new();
    internal (int Dong, int Cot)? CoDinhTai;
    internal readonly List<(int D1, int C1, int D2, int C2, KieuO Kieu)> VungKieu = new();

    public string Ten { get; }
    public bool An { get; init; }
    public string? MauTab { get; init; }
    public bool NutNhomBenTrai { get; init; }

    internal TrangGhi(string ten) => Ten = ten;

    // Chỉ số dòng/cột bắt đầu từ 1 như trong Excel.
    public void Ghi(int dong, int cot, string? chu, KieuO? kieu = null)
    {
        if (string.IsNullOrEmpty(chu)) { if (kieu != null) DatKieu(dong, cot, kieu); return; }
        DatO(dong, cot, $"<is><t xml:space=\"preserve\">{Ma(chu)}</t></is>", "inlineStr", kieu);
    }

    public void GhiSo(int dong, int cot, double so, KieuO? kieu = null) =>
        DatO(dong, cot, $"<v>{so.ToString("R", CultureInfo.InvariantCulture)}</v>", null, kieu);

    public void GhiCongThuc(int dong, int cot, string congThuc, KieuO? kieu = null) =>
        DatO(dong, cot, $"<f>{Ma(congThuc.TrimStart('='))}</f>", "str", kieu);

    public void GhiNhieuDoan(int dong, int cot, IEnumerable<DoanChu> doan, KieuO? kieu = null)
    {
        var co = kieu?.Chu ?? new KieuChu();
        var xml = new StringBuilder("<is>");
        foreach (var d in doan)
        {
            xml.Append("<r><rPr>");
            if (d.Dam || co.Dam) xml.Append("<b/>");
            if (d.Nghieng || co.Nghieng) xml.Append("<i/>");
            xml.Append($"<sz val=\"{co.Co.ToString(CultureInfo.InvariantCulture)}\"/><color rgb=\"FF{d.Mau ?? co.Mau}\"/><rFont val=\"{Ma(co.Phong)}\"/>");
            xml.Append($"</rPr><t xml:space=\"preserve\">{Ma(d.Chu)}</t></r>");
        }
        xml.Append("</is>");
        DatO(dong, cot, xml.ToString(), "inlineStr", kieu);
    }

    // Kiểu cho cả một vùng (kể cả ô trống), ví dụ kẻ viền vùng nhập dữ liệu.
    public void KieuVung(int d1, int c1, int d2, int c2, KieuO kieu) => VungKieu.Add((d1, c1, d2, c2, kieu));

    public void DatKieu(int dong, int cot, KieuO kieu) => KieuRieng[(dong, cot)] = kieu;

    public void Gop(int d1, int c1, int d2, int c2) => VungGop.Add($"{DiaChi(d1, c1)}:{DiaChi(d2, c2)}");

    // capNhom > 0: cột thuộc nhóm có thể thu gọn/mở rộng bằng nút +/− trên đầu trang.
    public void DoRongCot(int cot, double rong, bool an = false, int capNhom = 0, bool thuGon = false) => Cot[cot] = (rong, an, capNhom, thuGon);

    public void ChieuCaoDong(int dong, double cao) => CaoDong[dong] = cao;

    public void CoDinh(int soDongTren, int soCotTrai) => CoDinhTai = (soDongTren, soCotTrai);

    // Ô sổ xuống: congThuc là tên vùng (DS_Loai) hoặc danh sách trong ngoặc kép ("Có,Không").
    // chan = true: gõ giá trị ngoài danh sách bị chặn; false: chỉ cảnh báo, vẫn cho nhập.
    public void RangBuocDanhSach(string vung, string congThuc, string thongBaoLoi, string? goiY = null, bool chan = true) =>
        RangBuoc.Add($"<dataValidation type=\"list\" allowBlank=\"1\" showInputMessage=\"{(goiY == null ? 0 : 1)}\" showErrorMessage=\"1\" errorStyle=\"{(chan ? "stop" : "warning")}\" " +
                     $"errorTitle=\"Giá trị không hợp lệ\" error=\"{Ma(thongBaoLoi)}\"{GoiY(goiY)} sqref=\"{vung}\"><formula1>{Ma(congThuc)}</formula1></dataValidation>");

    public void RangBuocSo(string vung, double nhoNhat, double? lonNhat, bool soNguyen, string thongBaoLoi, string? goiY = null)
    {
        var kieu = soNguyen ? "whole" : "decimal";
        var toanTu = lonNhat == null ? "greaterThanOrEqual" : "between";
        var cong2 = lonNhat == null ? "" : $"<formula2>{lonNhat.Value.ToString(CultureInfo.InvariantCulture)}</formula2>";
        RangBuoc.Add($"<dataValidation type=\"{kieu}\" operator=\"{toanTu}\" allowBlank=\"1\" showInputMessage=\"{(goiY == null ? 0 : 1)}\" showErrorMessage=\"1\" " +
                     $"errorTitle=\"Giá trị không hợp lệ\" error=\"{Ma(thongBaoLoi)}\"{GoiY(goiY)} sqref=\"{vung}\"><formula1>{nhoNhat.ToString(CultureInfo.InvariantCulture)}</formula1>{cong2}</dataValidation>");
    }

    public void RangBuocDoDai(string vung, int toiDa, string thongBaoLoi, string? goiY = null) =>
        RangBuoc.Add($"<dataValidation type=\"textLength\" operator=\"lessThanOrEqual\" allowBlank=\"1\" showInputMessage=\"{(goiY == null ? 0 : 1)}\" showErrorMessage=\"1\" " +
                     $"errorTitle=\"Quá dài\" error=\"{Ma(thongBaoLoi)}\"{GoiY(goiY)} sqref=\"{vung}\"><formula1>{toiDa}</formula1></dataValidation>");

    // Ô ngày: chỉ nhận ngày hợp lệ (từ 01/01/1900).
    public void RangBuocNgay(string vung, string thongBaoLoi, string? goiY = null) =>
        RangBuoc.Add($"<dataValidation type=\"date\" operator=\"greaterThanOrEqual\" allowBlank=\"1\" showInputMessage=\"{(goiY == null ? 0 : 1)}\" showErrorMessage=\"1\" " +
                     $"errorTitle=\"Ngày không hợp lệ\" error=\"{Ma(thongBaoLoi)}\"{GoiY(goiY)} sqref=\"{vung}\"><formula1>1</formula1></dataValidation>");

    // Chỉ hiện gợi ý khi chọn ô, không ràng buộc giá trị.
    public void GoiYO(string vung, string goiY) =>
        RangBuoc.Add($"<dataValidation type=\"none\" allowBlank=\"1\" showInputMessage=\"1\"{GoiY(goiY)} sqref=\"{vung}\"/>");

    // Liên kết đến một ô trong chính file (ví dụ sang trang "Ví dụ mẫu").
    public void LienKetTrong(int dong, int cot, string dich, string? chu = null) =>
        LienKet.Add($"<hyperlink ref=\"{DiaChi(dong, cot)}\" location=\"{Ma(dich)}\" display=\"{Ma(chu ?? dich)}\"/>");

    private static string GoiY(string? goiY)
    {
        if (goiY == null) return "";
        var dong = goiY.Split('|', 2);
        var tieuDe = dong.Length == 2 ? dong[0] : "Gợi ý";
        var noiDung = dong.Length == 2 ? dong[1] : dong[0];
        // Excel giới hạn tiêu đề 32 và nội dung 255 ký tự.
        return $" promptTitle=\"{Ma(Cat(tieuDe, 32))}\" prompt=\"{Ma(Cat(noiDung, 250))}\"";
    }

    private void DatO(int dong, int cot, string xml, string? kieu, KieuO? kieuO)
    {
        if (!O.TryGetValue(dong, out var hang)) O[dong] = hang = new SortedDictionary<int, (string, KieuO?)>();
        hang[cot] = ((kieu == null ? "" : $" t=\"{kieu}\"") + "|" + xml, kieuO);
    }

    internal static string Cat(string s, int n) => s.Length <= n ? s : s[..n];
    internal static string Ma(string s) => SecurityElement.Escape(s) ?? "";

    public static string TenCot(int cot)
    {
        var ten = "";
        while (cot > 0) { var du = (cot - 1) % 26; ten = (char)('A' + du) + ten; cot = (cot - 1) / 26; }
        return ten;
    }

    public static string DiaChi(int dong, int cot) => TenCot(cot) + dong;
    public static string DiaChiTuyetDoi(int dong, int cot) => "$" + TenCot(cot) + "$" + dong;
}

public sealed class SoGhi
{
    private readonly List<TrangGhi> _trang = new();
    private readonly List<(string Ten, string Vung)> _tenVung = new();
    private readonly List<string> _phong = new();
    private readonly List<string> _nen = new() { "<fill><patternFill patternType=\"none\"/></fill>", "<fill><patternFill patternType=\"gray125\"/></fill>" };
    private readonly List<string> _vien = new() { "<border><left/><right/><top/><bottom/><diagonal/></border>" };
    private readonly Dictionary<string, int> _dinhDangSo = new();
    private readonly List<string> _xf = new();
    private readonly Dictionary<KieuO, int> _maKieu = new();
    private readonly KieuChu _chuMacDinh;

    public SoGhi(KieuChu? chuMacDinh = null)
    {
        _chuMacDinh = chuMacDinh ?? new KieuChu();
        _phong.Add(XmlPhong(_chuMacDinh));
        _xf.Add("<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>");
    }

    public TrangGhi ThemTrang(string ten, bool an = false, string? mauTab = null, bool nutNhomBenTrai = false)
    {
        var trang = new TrangGhi(ten) { An = an, MauTab = mauTab, NutNhomBenTrai = nutNhomBenTrai };
        _trang.Add(trang);
        return trang;
    }

    // Tên vùng dùng cho ô sổ xuống, ví dụ DS_Loai → DanhSach!$A$2:$A$8.
    public void DatTenVung(string ten, string vung) => _tenVung.Add((ten, vung));

    public byte[] Xuat()
    {
        // Lập bảng kiểu trước khi ghi các trang để chỉ số kiểu ổn định.
        var xmlTrang = _trang.Select(XmlTrang).ToList();
        using var boNho = new MemoryStream();
        using (var zip = new ZipArchive(boNho, ZipArchiveMode.Create, true))
        {
            var loaiTrang = string.Concat(_trang.Select((_, i) =>
                $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"));
            Ghi(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>" +
                "<Override PartName=\"/docProps/app.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>" +
                loaiTrang + "</Types>");
            Ghi(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/>" +
                "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" Target=\"docProps/app.xml\"/></Relationships>");
            var bayGio = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            Ghi(zip, "docProps/core.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" " +
                "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
                $"<dc:creator>Enkanomiya</dc:creator><dcterms:created xsi:type=\"dcterms:W3CDTF\">{bayGio}</dcterms:created><dcterms:modified xsi:type=\"dcterms:W3CDTF\">{bayGio}</dcterms:modified></cp:coreProperties>");
            Ghi(zip, "docProps/app.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\"><Application>Enkanomiya</Application></Properties>");

            var trangDau = _trang.FindIndex(x => !x.An);
            var sheets = string.Concat(_trang.Select((t, i) =>
                $"<sheet name=\"{TrangGhi.Ma(t.Ten)}\" sheetId=\"{i + 1}\"{(t.An ? " state=\"hidden\"" : "")} r:id=\"rId{i + 1}\"/>"));
            var tenVung = _tenVung.Count == 0 ? "" : "<definedNames>" + string.Concat(_tenVung.Select(x =>
                $"<definedName name=\"{TrangGhi.Ma(x.Ten)}\">{TrangGhi.Ma(x.Vung)}</definedName>")) + "</definedNames>";
            Ghi(zip, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
                "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><workbookPr/>" +
                $"<bookViews><workbookView activeTab=\"{Math.Max(0, trangDau)}\" firstSheet=\"0\"/></bookViews><sheets>{sheets}</sheets>{tenVung}<calcPr calcId=\"191029\" fullCalcOnLoad=\"1\"/></workbook>");
            var qhTrang = string.Concat(_trang.Select((_, i) =>
                $"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"));
            Ghi(zip, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                qhTrang + $"<Relationship Id=\"rId{_trang.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
            for (var i = 0; i < xmlTrang.Count; i++)
            {
                // Trang hiện đầu tiên được chọn sẵn khi mở file.
                var xml = i == trangDau ? xmlTrang[i].Replace("<sheetView ", "<sheetView tabSelected=\"1\" ") : xmlTrang[i];
                Ghi(zip, $"xl/worksheets/sheet{i + 1}.xml", xml);
            }
            Ghi(zip, "xl/styles.xml", XmlKieu());
        }
        return boNho.ToArray();
    }

    private string XmlTrang(TrangGhi t)
    {
        var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        sb.Append("<sheetPr>");
        if (t.MauTab != null) sb.Append($"<tabColor rgb=\"FF{t.MauTab}\"/>");
        sb.Append($"<outlinePr summaryBelow=\"1\" summaryRight=\"{(t.NutNhomBenTrai ? 0 : 1)}\"/>");
        // In vừa một trang theo chiều ngang, dài bao nhiêu trang theo chiều dọc cũng được.
        sb.Append("<pageSetUpPr fitToPage=\"1\"/></sheetPr>");
        sb.Append("<sheetViews><sheetView workbookViewId=\"0\" zoomScale=\"90\" zoomScaleNormal=\"90\">");
        if (t.CoDinhTai is { } cd && (cd.Dong > 0 || cd.Cot > 0))
        {
            var oDau = TrangGhi.DiaChi(cd.Dong + 1, cd.Cot + 1);
            var khung = cd.Dong > 0 && cd.Cot > 0 ? "bottomRight" : cd.Dong > 0 ? "bottomLeft" : "topRight";
            sb.Append($"<pane{(cd.Cot > 0 ? $" xSplit=\"{cd.Cot}\"" : "")}{(cd.Dong > 0 ? $" ySplit=\"{cd.Dong}\"" : "")} topLeftCell=\"{oDau}\" activePane=\"{khung}\" state=\"frozen\"/>");
            sb.Append($"<selection pane=\"{khung}\" activeCell=\"{oDau}\" sqref=\"{oDau}\"/>");
        }
        sb.Append("</sheetView></sheetViews>");
        var capCot = t.Cot.Values.Select(x => x.Cap).DefaultIfEmpty(0).Max();
        sb.Append($"<sheetFormatPr defaultRowHeight=\"16.5\"{(capCot > 0 ? $" outlineLevelCol=\"{capCot}\"" : "")}/>");
        if (t.Cot.Count > 0)
        {
            sb.Append("<cols>");
            foreach (var (cot, (rong, an, cap, thu)) in t.Cot)
                sb.Append($"<col min=\"{cot}\" max=\"{cot}\" width=\"{rong.ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"{(an ? " hidden=\"1\"" : "")}{(cap > 0 ? $" outlineLevel=\"{cap}\"" : "")}{(thu ? " collapsed=\"1\"" : "")}/>");
            sb.Append("</cols>");
        }

        // Gộp ô có giá trị, kiểu vùng và kiểu riêng thành bảng ô cuối cùng.
        var bang = new SortedDictionary<int, SortedDictionary<int, (string? Xml, KieuO? Kieu)>>();
        void Dat(int d, int c, string? xml, KieuO? k, bool ghiDe)
        {
            if (!bang.TryGetValue(d, out var h)) bang[d] = h = new SortedDictionary<int, (string?, KieuO?)>();
            if (h.TryGetValue(c, out var cu)) h[c] = (xml ?? cu.Xml, ghiDe ? k ?? cu.Kieu : cu.Kieu ?? k);
            else h[c] = (xml, k);
        }
        foreach (var (d1, c1, d2, c2, k) in t.VungKieu)
            for (var d = d1; d <= d2; d++) for (var c = c1; c <= c2; c++) Dat(d, c, null, k, true);
        foreach (var ((d, c), k) in t.KieuRieng) Dat(d, c, null, k, true);
        foreach (var (d, h) in t.O) foreach (var (c, (xml, k)) in h) Dat(d, c, xml, k, true);

        sb.Append("<sheetData>");
        var cacDong = bang.Keys.Union(t.CaoDong.Keys).Distinct().OrderBy(x => x);
        foreach (var d in cacDong)
        {
            var cao = t.CaoDong.TryGetValue(d, out var h) ? $" ht=\"{h.ToString(CultureInfo.InvariantCulture)}\" customHeight=\"1\"" : "";
            sb.Append($"<row r=\"{d}\"{cao}>");
            if (bang.TryGetValue(d, out var hang))
                foreach (var (c, (xml, k)) in hang)
                {
                    var s = k == null ? "" : $" s=\"{MaKieu(k)}\"";
                    if (xml == null) { sb.Append($"<c r=\"{TrangGhi.DiaChi(d, c)}\"{s}/>"); continue; }
                    var phan = xml.Split('|', 2);
                    sb.Append($"<c r=\"{TrangGhi.DiaChi(d, c)}\"{s}{phan[0]}>{phan[1]}</c>");
                }
            sb.Append("</row>");
        }
        sb.Append("</sheetData>");
        if (t.VungGop.Count > 0) sb.Append($"<mergeCells count=\"{t.VungGop.Count}\">" + string.Concat(t.VungGop.Select(x => $"<mergeCell ref=\"{x}\"/>")) + "</mergeCells>");
        if (t.RangBuoc.Count > 0) sb.Append($"<dataValidations count=\"{t.RangBuoc.Count}\">" + string.Concat(t.RangBuoc) + "</dataValidations>");
        if (t.LienKet.Count > 0) sb.Append("<hyperlinks>" + string.Concat(t.LienKet) + "</hyperlinks>");
        sb.Append("<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.6\" bottom=\"0.6\" header=\"0.3\" footer=\"0.3\"/>");
        sb.Append("<pageSetup orientation=\"landscape\" paperSize=\"9\" fitToWidth=\"1\" fitToHeight=\"0\"/>");
        sb.Append("</worksheet>");
        return sb.ToString();
    }

    private int MaKieu(KieuO k)
    {
        if (_maKieu.TryGetValue(k, out var ma)) return ma;
        var chu = k.Chu ?? _chuMacDinh;
        var phong = ThemVao(_phong, XmlPhong(chu));
        var nen = k.Nen == null ? 0 : ThemVao(_nen, $"<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF{k.Nen}\"/><bgColor indexed=\"64\"/></patternFill></fill>");
        var vien = !k.Vien ? 0 : ThemVao(_vien,
            "<border><left style=\"thin\"><color rgb=\"FF808080\"/></left><right style=\"thin\"><color rgb=\"FF808080\"/></right>" +
            "<top style=\"thin\"><color rgb=\"FF808080\"/></top><bottom style=\"thin\"><color rgb=\"FF808080\"/></bottom><diagonal/></border>");
        var so = 0;
        if (k.DinhDangSo != null)
        {
            so = k.DinhDangSo switch { "0" => 1, "0.00" => 2, "#,##0" => 3, "#,##0.00" => 4, "@" => 49, _ => 0 };
            if (so == 0 && !_dinhDangSo.TryGetValue(k.DinhDangSo, out so)) _dinhDangSo[k.DinhDangSo] = so = 164 + _dinhDangSo.Count;
        }
        var canh = $"<alignment horizontal=\"{k.CanhNgang}\" vertical=\"{k.CanhDoc}\"{(k.XuongDong ? " wrapText=\"1\"" : "")}{(k.Xoay != 0 ? $" textRotation=\"{k.Xoay}\"" : "")}/>";
        _xf.Add($"<xf numFmtId=\"{so}\" fontId=\"{phong}\" fillId=\"{nen}\" borderId=\"{vien}\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\">{canh}</xf>");
        return _maKieu[k] = _xf.Count - 1;
    }

    private static int ThemVao(List<string> ds, string xml)
    {
        var i = ds.IndexOf(xml);
        if (i >= 0) return i;
        ds.Add(xml);
        return ds.Count - 1;
    }

    private static string XmlPhong(KieuChu c) =>
        "<font>" + (c.Dam ? "<b/>" : "") + (c.Nghieng ? "<i/>" : "") + (c.GachChan ? "<u/>" : "") +
        $"<sz val=\"{c.Co.ToString(CultureInfo.InvariantCulture)}\"/><color rgb=\"FF{c.Mau}\"/><name val=\"{TrangGhi.Ma(c.Phong)}\"/><family val=\"1\"/></font>";

    private string XmlKieu()
    {
        var sb = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        if (_dinhDangSo.Count > 0)
            sb.Append($"<numFmts count=\"{_dinhDangSo.Count}\">" + string.Concat(_dinhDangSo.Select(x => $"<numFmt numFmtId=\"{x.Value}\" formatCode=\"{TrangGhi.Ma(x.Key)}\"/>")) + "</numFmts>");
        sb.Append($"<fonts count=\"{_phong.Count}\">{string.Concat(_phong)}</fonts>");
        sb.Append($"<fills count=\"{_nen.Count}\">{string.Concat(_nen)}</fills>");
        sb.Append($"<borders count=\"{_vien.Count}\">{string.Concat(_vien)}</borders>");
        sb.Append("<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>");
        sb.Append($"<cellXfs count=\"{_xf.Count}\">{string.Concat(_xf)}</cellXfs>");
        sb.Append("<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>");
        sb.Append("<dxfs count=\"0\"/><tableStyles count=\"0\"/></styleSheet>");
        return sb.ToString();
    }

    private static void Ghi(ZipArchive zip, string duongDan, string noiDung)
    {
        var phan = zip.CreateEntry(duongDan, CompressionLevel.Optimal);
        using var ghi = new StreamWriter(phan.Open(), new UTF8Encoding(false));
        ghi.Write(noiDung);
    }
}
