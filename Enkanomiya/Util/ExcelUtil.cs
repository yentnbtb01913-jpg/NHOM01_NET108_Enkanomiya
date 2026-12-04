using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;

namespace QuanLyNhaHangMVC.Util;

// Tạo và đọc file Excel XLSX trực tiếp bằng chuẩn Open XML, dùng chung cho các danh mục.
public static class ExcelUtil
{
    public record DongMon(string LoaiMon, string MaMon, string Ten, string Nhom,
        string DonVi, decimal Gia, string KhuCheBien, string? LoaiDoUong);

    public record DongNguyenLieu(string Ma, string Ten, string DonVi,
        string DonViQuyDoi, decimal TyLeQuyDoi, decimal GiaDonVi);

    // Xuất dữ liệu thực đơn ra file XLSX thật, không đổi đuôi CSV thành XLSX.
    public static byte[] TaoFile(IEnumerable<DongMon> duLieu) => TaoBang(
        "DanhMuc",
        new[] { "LoaiMon", "MaMon", "TenMon", "Nhom", "DonVi", "GiaBan", "KhuCheBien", "LoaiDoUong" },
        duLieu.Select(x => new[] { x.LoaiMon, x.MaMon, x.Ten, x.Nhom, x.DonVi,
            x.Gia.ToString(CultureInfo.InvariantCulture), x.KhuCheBien, x.LoaiDoUong ?? "" }));

    // File mẫu nhập nguyên vật liệu dùng chung cùng hàm tạo bảng XLSX.
    public static byte[] TaoMauNguyenLieu() => TaoBang(
        "NguyenLieu",
        new[] { "MaNguyenLieu", "TenNguyenLieu", "DonViTinh", "DonViQuyDoi", "TyLeQuyDoi", "GiaThamKhao" },
        new[] { new[] { "NVL001", "Gạo", "kg", "g", "1000", "22000" } });

    // Đọc và kiểm tra thực đơn trước khi gửi từng dòng đến lớp xử lý nghiệp vụ.
    public static async Task<List<DongMon>> DocFileAsync(IFormFile tepExcel)
    {
        var bang = await DocBangAsync(tepExcel, 8, new[]
        {
            "LoaiMon", "MaMon", "TenMon", "Nhom", "DonVi", "GiaBan", "KhuCheBien", "LoaiDoUong"
        });
        var ketQua = new List<DongMon>();
        foreach (var (cot, soDong) in bang)
        {
            if (!decimal.TryParse(cot[5], NumberStyles.Number, CultureInfo.InvariantCulture, out var gia))
                throw new ArgumentException($"Giá bán không hợp lệ ở dòng {soDong}.");
            ketQua.Add(new DongMon(cot[0], cot[1], cot[2], cot[3], cot[4], gia, cot[6], cot[7]));
        }
        return ketQua;
    }

    // Đọc nguyên liệu dùng Excel mẫu: cột trống được phát hiện và thông báo đúng dòng.
    public static async Task<List<DongNguyenLieu>> DocNguyenLieuAsync(IFormFile tepExcel)
    {
        var bang = await DocBangAsync(tepExcel, 6, new[]
        {
            "MaNguyenLieu", "TenNguyenLieu", "DonViTinh", "DonViQuyDoi", "TyLeQuyDoi", "GiaThamKhao"
        });
        var ketQua = new List<DongNguyenLieu>();
        foreach (var (cot, soDong) in bang)
        {
            if (!decimal.TryParse(cot[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var tyLe) ||
                !decimal.TryParse(cot[5], NumberStyles.Number, CultureInfo.InvariantCulture, out var gia) ||
                tyLe <= 0 || gia < 0)
                throw new ArgumentException($"Tỷ lệ quy đổi hoặc giá không hợp lệ ở dòng {soDong}.");
            ketQua.Add(new DongNguyenLieu(cot[0], cot[1], cot[2], cot[3], tyLe, gia));
        }
        return ketQua;
    }

    // Dùng một hàm cho tất cả bảng XLSX; mọi giá trị đều là chuỗi có mã hóa XML.
    // Tạo bảng XLSX thật cho thực đơn, báo cáo và các biểu mẫu nghiệp vụ.
    public static byte[] TaoBang(string tenTrang, string[] tieuDe, IEnumerable<string[]> duLieu)
    {
        var hang = new List<string[]> { tieuDe };
        hang.AddRange(duLieu);
        using var boNho = new MemoryStream();
        using (var zip = new ZipArchive(boNho, ZipArchiveMode.Create, true))
        {
            Ghi(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="utf-8"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                <Default Extension="xml" ContentType="application/xml"/>
                <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);
            Ghi(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="utf-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            var tenTrangAnToan = System.Security.SecurityElement.Escape(tenTrang) ?? "DuLieu";
            Ghi(zip, "xl/workbook.xml", $"""
                <?xml version="1.0" encoding="utf-8"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                <sheets><sheet name="{tenTrangAnToan}" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            Ghi(zip, "xl/_rels/workbook.xml.rels", """
                <?xml version="1.0" encoding="utf-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var trang = new XElement(ns + "worksheet",
                new XElement(ns + "sheetData", hang.Select((cot, i) =>
                    new XElement(ns + "row", new XAttribute("r", i + 1),
                        cot.Select((giaTri, j) => new XElement(ns + "c",
                            new XAttribute("r", (char)('A' + j) + (i + 1).ToString()),
                            new XAttribute("t", "inlineStr"),
                            new XElement(ns + "is", new XElement(ns + "t", giaTri ?? ""))))))));
            Ghi(zip, "xl/worksheets/sheet1.xml",
                new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), trang).ToString());
        }
        return boNho.ToArray();
    }

    // Một file XLSX nhiều trang (Tổng hợp báo cáo): mỗi phần tử là (tên trang, tiêu đề cột, các dòng).
    public static byte[] TaoNhieuBang(IEnumerable<(string TenTrang, string[] TieuDe, IEnumerable<string[]> DuLieu)> cacTrang)
    {
        var ds = cacTrang.ToList();
        if (ds.Count == 0) throw new ArgumentException("Không có trang dữ liệu để xuất.");
        // Tên trang Excel: tối đa 31 ký tự, không chứa : \ / ? * [ ] và không trùng nhau.
        var daDung = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string TenHopLe(string ten, int so)
        {
            var t = new string((ten ?? "").Where(c => !":\\/?*[]".Contains(c)).ToArray()).Trim();
            t = string.Join(" ", t.Split(" ", StringSplitOptions.RemoveEmptyEntries));
            if (t.Length == 0) t = $"Trang {so}";
            if (t.Length > 31) t = t[..31].Trim();
            var goc = t; var k = 2;
            while (!daDung.Add(t)) { var hau = $" ({k++})"; t = (goc.Length + hau.Length > 31 ? goc[..(31 - hau.Length)] : goc) + hau; }
            return t;
        }
        var tenTrang = ds.Select((x, i) => TenHopLe(x.TenTrang, i + 1)).ToList();
        using var boNho = new MemoryStream();
        using (var zip = new ZipArchive(boNho, ZipArchiveMode.Create, true))
        {
            Ghi(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="utf-8"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                <Default Extension="xml" ContentType="application/xml"/>
                <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                """ + string.Concat(ds.Select((_, i) => $"""<Override PartName="/xl/worksheets/sheet{i + 1}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""")) + "</Types>");
            Ghi(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="utf-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            Ghi(zip, "xl/workbook.xml", """
                <?xml version="1.0" encoding="utf-8"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>
                """ + string.Concat(tenTrang.Select((t, i) => $"""<sheet name="{System.Security.SecurityElement.Escape(t)}" sheetId="{i + 1}" r:id="rId{i + 1}"/>""")) + "</sheets></workbook>");
            Ghi(zip, "xl/_rels/workbook.xml.rels", """
                <?xml version="1.0" encoding="utf-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                """ + string.Concat(ds.Select((_, i) => $"""<Relationship Id="rId{i + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i + 1}.xml"/>""")) + "</Relationships>");
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            for (var so = 0; so < ds.Count; so++)
            {
                var hang = new List<string[]> { ds[so].TieuDe };
                hang.AddRange(ds[so].DuLieu);
                var trang = new XElement(ns + "worksheet",
                    new XElement(ns + "sheetData", hang.Select((cot, i) =>
                        new XElement(ns + "row", new XAttribute("r", i + 1),
                            cot.Select((giaTri, j) => new XElement(ns + "c",
                                new XAttribute("r", (char)('A' + j) + (i + 1).ToString()),
                                new XAttribute("t", "inlineStr"),
                                new XElement(ns + "is", new XElement(ns + "t", giaTri ?? ""))))))));
                Ghi(zip, $"xl/worksheets/sheet{so + 1}.xml", new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), trang).ToString());
            }
        }
        return boNho.ToArray();
    }

    // Đọc nội dung theo vị trí cột để hỗ trợ cả chuỗi inline và sharedString của Excel.
    private static async Task<List<(string[] Cot, int SoDong)>> DocBangAsync(
        IFormFile tepExcel, int soCot, string[] tenCot)
    {
        if (tepExcel == null || tepExcel.Length <= 0 || tepExcel.Length > 3_000_000 ||
            !Path.GetExtension(tepExcel.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Chỉ chấp nhận file .xlsx có dung lượng tối đa 3 MB.");
        using var boNho = new MemoryStream();
        await tepExcel.CopyToAsync(boNho);
        boNho.Position = 0;
        using var zip = new ZipArchive(boNho, ZipArchiveMode.Read);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var tuDien = new List<string>();
        var chuoi = zip.GetEntry("xl/sharedStrings.xml");
        if (chuoi != null)
        {
            if (chuoi.Length > 5_000_000) throw new ArgumentException("File chứa quá nhiều chuỗi chia sẻ.");
            using var luong = chuoi.Open();
            tuDien = DocXmlAnToan(luong).Descendants(ns + "si")
                .Select(x => string.Join("", x.Descendants(ns + "t").Select(y => y.Value))).ToList();
        }
        var trang = zip.GetEntry("xl/worksheets/sheet1.xml")
            ?? throw new ArgumentException("Không tìm thấy trang tính sheet1 trong file Excel.");
        if (trang.Length > 10_000_000) throw new ArgumentException("Trang tính vượt quá dung lượng xử lý.");
        using var luongTrang = trang.Open();
        var cacDong = DocXmlAnToan(luongTrang).Descendants(ns + "row").ToList();
        if (cacDong.Count > 1001) throw new ArgumentException("Chỉ nhập tối đa 1000 dòng trong một lần.");
        var ketQua = new List<(string[], int)>();
        foreach (var (dong, chiSo) in cacDong.Select((dong, i) => (dong, i)))
        {
            var cot = new string[soCot];
            foreach (var o in dong.Elements(ns + "c"))
            {
                var maCot = ((string?)o.Attribute("r") ?? "").TakeWhile(char.IsLetter).ToArray();
                var viTri = 0;
                foreach (var kyTu in maCot)
                    viTri = viTri * 26 + char.ToUpperInvariant(kyTu) - 'A' + 1;
                viTri--;
                if (viTri < 0 || viTri >= soCot) continue;
                var giaTri = (string?)o.Element(ns + "v") ?? "";
                if ((string?)o.Attribute("t") == "s" && int.TryParse(giaTri, out var index) && index >= 0 && index < tuDien.Count)
                    giaTri = tuDien[index];
                if ((string?)o.Attribute("t") == "inlineStr")
                    giaTri = string.Join("", o.Descendants(ns + "t").Select(x => x.Value));
                cot[viTri] = giaTri.Trim();
            }
            var soDong = (int?)dong.Attribute("r") ?? chiSo + 1;
            if (chiSo == 0)
            {
                for (var i = 0; i < soCot; i++)
                    if (!string.Equals(cot[i], tenCot[i], StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException($"Sai tiêu đề cột {i + 1}: phải là {tenCot[i]}.");
                continue;
            }
            if (cot.All(string.IsNullOrWhiteSpace)) continue;
            ketQua.Add((cot, soDong));
        }
        return ketQua;
    }

    // Cấm DTD và các thực thể bên ngoài khi đọc dữ liệu XLSX từ người dùng.
    private static XDocument DocXmlAnToan(Stream luong)
    {
        using var docXml = XmlReader.Create(luong, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        return XDocument.Load(docXml);
    }

    // Ghi từng thành phần XML vào gói XLSX hợp lệ.
    private static void Ghi(ZipArchive zip, string duongDan, string noiDung)
    {
        var phan = zip.CreateEntry(duongDan, CompressionLevel.Optimal);
        using var ghi = new StreamWriter(phan.Open(), new System.Text.UTF8Encoding(false));
        ghi.Write(noiDung);
    }
}
