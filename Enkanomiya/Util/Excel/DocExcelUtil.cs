using Microsoft.AspNetCore.Http;

namespace QuanLyNhaHangMVC.Util.Excel;

// Cửa vào duy nhất để đọc file người dùng tải lên.
// Không tin đuôi file: nhận dạng bằng mấy byte đầu của nội dung rồi giao cho bộ đọc phù hợp,
// tất cả đều trả về cùng một dạng bảng (SoExcel), nên nghiệp vụ phía sau không phân biệt .xlsx hay .xls.
public static class DocExcelUtil
{
    public const long DungLuongToiDa = 15 * 1024 * 1024;
    public const string DinhDangChapNhan = ".xlsx,.xls,.xlsm,.csv,.xml,.htm,.html";

    public static async Task<SoExcel> DocAsync(IFormFile? tep, int gioiHanDong = 5000)
    {
        if (tep == null || tep.Length <= 0) throw new ArgumentException("Vui lòng chọn file Excel cần nhập.");
        if (tep.Length > DungLuongToiDa) throw new ArgumentException("File vượt quá 15 MB. Vui lòng chia nhỏ file rồi nhập từng phần.");
        using var boNho = new MemoryStream();
        await tep.CopyToAsync(boNho);
        return Doc(boNho.ToArray(), Path.GetExtension(tep.FileName), gioiHanDong);
    }

    public static SoExcel Doc(byte[] d, string? duoiFile, int gioiHanDong = 5000)
    {
        // "PK": file nén → .xlsx/.xlsm (Excel 2007 trở lên, LibreOffice, WPS, Google Sheets).
        if (d.Length >= 4 && d[0] == 0x50 && d[1] == 0x4B && d[2] is 3 or 5 or 7)
            return DocXlsxUtil.Doc(d, gioiHanDong);
        // D0 CF 11 E0: file kép OLE2 → .xls Excel 97-2003 (hoặc .xlsx đặt mật khẩu).
        if (d.Length >= 8 && d[0] == 0xD0 && d[1] == 0xCF && d[2] == 0x11 && d[3] == 0xE0)
            return DocXlsUtil.Doc(d, gioiHanDong);
        if (d.Length >= 4 && d[0] == 0x25 && d[1] == 0x50 && d[2] == 0x44 && d[3] == 0x46)
            throw new ArgumentException("Đây là file PDF, không phải file Excel. Vui lòng chọn file .xlsx hoặc .xls.");
        if (d.Length >= 3 && ((d[0] == 0xFF && d[1] == 0xD8) || (d[0] == 0x89 && d[1] == 0x50)))
            throw new ArgumentException("Đây là file ảnh, không phải file Excel. Vui lòng chọn file .xlsx hoặc .xls.");

        // Còn lại là văn bản: HTML, XML 2003 hoặc CSV (nhiều phần mềm cũ đặt đuôi .xls cho các dạng này).
        if (d.Take(2000).Count(b => b == 0) > 20)
            throw new ArgumentException("Không nhận dạng được file. Vui lòng chọn file Excel (.xlsx, .xls) hoặc .csv.");
        var vanBan = DocVanBanUtil.GiaiMa(d);
        if (DocVanBanUtil.LaXml2003(vanBan)) return DocVanBanUtil.DocXml2003(vanBan, gioiHanDong);
        if (DocVanBanUtil.LaHtml(vanBan)) return DocVanBanUtil.DocHtml(vanBan, gioiHanDong);
        var duoi = (duoiFile ?? "").ToLowerInvariant();
        if (duoi is ".csv" or ".txt" or ".tsv" or ".xls" or "")
            return DocVanBanUtil.DocCsv(vanBan, gioiHanDong);
        throw new ArgumentException("Không nhận dạng được file. Vui lòng chọn file Excel (.xlsx, .xls) hoặc .csv.");
    }
}
