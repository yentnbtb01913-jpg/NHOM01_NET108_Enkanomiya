using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KiemThuEnkanomiya.Utilities;

internal sealed record ReportCase(
    TestRunRow Run, string Id, string Part, string Steps,
    string Expected, string Precondition);

/// <summary>
/// Xuất báo cáo cho MỖI lượt chạy: TestReport.html / .xlsx / .pdf (lượt sau: TestReport1.*, 2.*...).
/// Trạng thái Passed/Failed và lỗi luôn lấy từ NUnit; EvidenceNames.json chỉ bổ sung mô tả.
/// Mỗi định dạng xuất riêng: một định dạng lỗi (ví dụ thiếu font trên máy CI) không làm mất định dạng khác,
/// và không bao giờ làm đổi kết quả các ca test.
/// </summary>
public static class ReportExporter
{
    private const string NguoiLam = "Nhóm 01 - NET108  |  Dự án tốt nghiệp Enkanomiya";

    public static void Write(IReadOnlyList<TestRunRow> runs, DateTimeOffset started)
    {
        string lab;
        string directory;
        try
        {
            lab = Path.GetFileName(ProjectPaths.LabRoot().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            directory = ProjectPaths.EnsureOutputDirectory("TestReport");
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine("LỖI TẠO THƯ MỤC TestReport: " + ex.Message);
            return;
        }

        var cases = runs.Select(r =>
        {
            var rule = EvidenceNames.Tim(r.FullName, r.TestName);
            return new ReportCase(r,
                (rule?.FileName ?? "TC") + "_" + System.Text.RegularExpressions.Regex.Replace(r.TestName, @"[^a-zA-Z0-9_-]", "_"),
                rule?.Part ?? "ChuaPhanLoai",
                rule?.Steps ?? "Chạy ca NUnit: " + r.TestName,
                rule?.Expected ?? "Xem Assert trong ca test NUnit tương ứng",
                rule?.Precondition ?? "Cấu hình đọc từ Config/appsettings.json");
        }).ToList();

        // Một lần Run = một bộ file MỚI, không ghi đè lượt trước: TestReport, TestReport1, TestReport2...
        string suffix;
        var index = 0;
        do
        {
            suffix = index == 0 ? "" : index.ToString(CultureInfo.InvariantCulture);
            index++;
        }
        while (File.Exists(Path.Combine(directory, $"TestReport{suffix}.html")) ||
               File.Exists(Path.Combine(directory, $"TestReport{suffix}.xlsx")) ||
               File.Exists(Path.Combine(directory, $"TestReport{suffix}.pdf")));

        XuatMot("HTML",  Path.Combine(directory, $"TestReport{suffix}.html"), p => WriteHtml(cases, lab, started, p), directory);
        XuatMot("Excel", Path.Combine(directory, $"TestReport{suffix}.xlsx"), p => WriteExcel(cases, lab, started, p), directory);
        XuatMot("PDF",   Path.Combine(directory, $"TestReport{suffix}.pdf"),  p => WritePdf(cases, lab, started, p), directory);
    }

    private static void XuatMot(string loai, string path, Action<string> ghi, string directory)
    {
        try
        {
            ghi(path);
            TestContext.Progress.WriteLine($"[TESTREPORT] {path}");
        }
        catch (Exception ex)
        {
            if (File.Exists(path)) { try { File.Delete(path); } catch { /* bỏ qua */ } }
            TestContext.Progress.WriteLine($"LỖI XUẤT {loai}: {ex.Message}");
            try
            {
                File.AppendAllText(Path.Combine(directory, "LoiXuatBaoCao.txt"),
                    $"[{DateTimeOffset.Now:O}] {loai}: {ex}{Environment.NewLine}");
            }
            catch { /* ổ đĩa không ghi được: lỗi vẫn hiện trên Progress */ }
        }
    }

    private static string MoiTruong() =>
        string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            ? "GitHub Actions (CI)" : "Máy cá nhân";

    private static void WriteExcel(List<ReportCase> cases, string lab, DateTimeOffset started, string path)
    {
        using var book = new XLWorkbook();
        var detail = book.Worksheets.Add("TestCases");
        var summary = book.Worksheets.Add("TongHop");
        string[] headers = {
            "STT", "Mã Test Case", "Phần", "Tên ca kiểm thử", "Điều kiện trước", "Các bước kiểm thử",
            "Kết quả mong đợi", "Kết quả thực tế", "Trạng thái", "Thời gian (giây)",
            "Thời điểm hoàn thành", "Ảnh PNG", "Thông báo lỗi", "NUnit FullName"
        };
        detail.Range(1, 1, 1, headers.Length).Merge();
        detail.Cell(1, 1).Value = $"TEST CASE & KẾT QUẢ - {lab.ToUpperInvariant()}";
        detail.Range(1, 1, 1, headers.Length).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#17314F"));
        detail.Range(1, 1, 1, headers.Length).Style.Font.SetFontColor(XLColor.White).Font.SetBold();
        detail.Range(1, 1, 1, headers.Length).Style.Font.FontSize = 16;
        detail.Row(1).Height = 31;
        detail.Range(2, 1, 2, headers.Length).Merge();
        detail.Cell(2, 1).Value = NguoiLam + "  |  " + MoiTruong();
        for (int j = 0; j < headers.Length; j++) detail.Cell(4, j + 1).Value = headers[j];
        var heading = detail.Range(4, 1, 4, headers.Length);
        heading.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#087E8B"));
        heading.Style.Font.SetFontColor(XLColor.White).Font.SetBold();
        heading.Style.Alignment.WrapText = true;
        detail.Row(4).Height = 33;
        for (int i = 0; i < cases.Count; i++)
        {
            var c = cases[i]; int row = i + 5;
            string actual = c.Run.Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase)
                ? "Passed (NUnit)"
                : string.IsNullOrWhiteSpace(c.Run.Error)
                    ? c.Run.Outcome + " (NUnit)"
                    : c.Run.Error;
            string[] values = {
                (i+1).ToString(), c.Id, c.Part, c.Run.TestName,
                c.Precondition, c.Steps, c.Expected, actual, c.Run.Outcome,
                c.Run.DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture),
                c.Run.CompletedAt.ToString("dd/MM/yyyy HH:mm:ss"),
                string.IsNullOrWhiteSpace(c.Run.Screenshot) ? "Không có ảnh" : c.Run.Screenshot,
                c.Run.Error, c.Run.FullName
            };
            for (int j = 0; j < values.Length; j++) detail.Cell(row, j+1).Value = values[j];
            if (i % 2 == 1) detail.Range(row, 1, row, headers.Length)
                .Style.Fill.SetBackgroundColor(XLColor.FromHtml("#F3F7FA"));
            var status = detail.Cell(row, 9);
            status.Style.Fill.SetBackgroundColor(
                c.Run.Outcome == "Passed" ? XLColor.FromHtml("#D9F4DC") :
                c.Run.Outcome == "Failed" ? XLColor.FromHtml("#FCE1DF") :
                XLColor.FromHtml("#F4E9CC"));
            status.Style.Font.SetBold();
            detail.Row(row).Height = 38;
        }
        detail.Range(4, 1, Math.Max(5, cases.Count+4), headers.Length)
            .Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        detail.Range(5, 1, Math.Max(5, cases.Count+4), headers.Length).Style.Alignment.WrapText = true;
        if (cases.Count > 0) detail.Range(4, 1, cases.Count+4, headers.Length).SetAutoFilter();
        detail.SheetView.FreezeRows(4);
        double[] widths = {7,30,16,44,37,43,42,48,14,18,25,55,45,70};
        for (int j = 0; j < widths.Length; j++) detail.Column(j + 1).Width = widths[j];

        summary.Range("A1:F1").Merge();
        summary.Cell("A1").Value = "TỔNG HỢP KẾT QUẢ TEST";
        summary.Range("A1:F1").Style.Fill.SetBackgroundColor(XLColor.FromHtml("#17314F"));
        summary.Range("A1:F1").Style.Font.SetFontColor(XLColor.White).Font.SetBold();
        summary.Range("A1:F1").Style.Font.FontSize = 17;
        summary.Cell("A3").Value = "Dự án"; summary.Cell("B3").Value = lab;
        summary.Cell("A4").Value = "Đối tượng test"; summary.Cell("B4").Value = "Website nội bộ Enkanomiya (localhost)";
        summary.Cell("A5").Value = "Nhóm"; summary.Cell("B5").Value = "Nhóm 01 - NET108";
        summary.Cell("A6").Value = "Bắt đầu"; summary.Cell("B6").Value = started.ToString("dd/MM/yyyy HH:mm:ss zzz");
        summary.Cell("A8").Value = "Tổng ca thực thi"; summary.Cell("B8").Value = cases.Count;
        summary.Cell("A9").Value = "Passed"; summary.Cell("B9").Value = cases.Count(x=>x.Run.Outcome=="Passed");
        summary.Cell("A10").Value = "Failed"; summary.Cell("B10").Value = cases.Count(x=>x.Run.Outcome=="Failed");
        summary.Cell("A11").Value = "Khác"; summary.Cell("B11").Value = cases.Count(x=>x.Run.Outcome!="Passed" && x.Run.Outcome!="Failed");
        summary.Cell("A13").Value = "Chú thích";
        summary.Cell("B13").Value = "Chỉ thống kê các ca thật sự thực thi qua NUnit trong lượt chạy này.";
        summary.Range("A8:B11").Style.Fill.SetBackgroundColor(XLColor.FromHtml("#E8F1F6"));
        summary.Range("A3:A13").Style.Font.SetBold();
        summary.Column("A").Width = 25; summary.Column("B").Width = 85;
        book.SaveAs(path);
    }

    private static void WritePdf(List<ReportCase> cases, string lab, DateTimeOffset started, string path)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        int passed = cases.Count(x => x.Run.Outcome == "Passed");
        int failed = cases.Count(x => x.Run.Outcome == "Failed");
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(26);
                page.DefaultTextStyle(style => style.FontFamily("Arial").FontSize(9));
                page.Header().Column(h =>
                {
                    h.Item().Text("Test Report").FontSize(24).Bold().FontColor("#17314F");
                    h.Item().Text($"{lab}  |  {NguoiLam}  |  {MoiTruong()}")
                        .FontSize(10).FontColor("#526274");
                    h.Item().Text($"Started: {started:yyyy-MM-ddTHH:mm:sszzz}")
                        .FontSize(8).FontColor("#68788B");
                });
                page.Content().PaddingTop(15).Column(col =>
                {
                    col.Spacing(12);
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Background("#EDF1F4").Padding(12).Column(b =>
                        {
                            b.Item().Text($"Test Classes  ({cases.Select(x=>x.Run.TestClass).Distinct().Count()})").Bold();
                            b.Item().Text("Lớp kiểm thử trong lượt chạy").FontSize(8);
                        });
                        row.ConstantItem(12);
                        row.RelativeItem().Background("#EDF1F4").Padding(12).Column(b =>
                        {
                            b.Item().Text($"Test Cases  ({cases.Count})").Bold();
                            b.Item().Text($"{passed} passed").FontColor("#257A39");
                            b.Item().Text($"{failed} failed").FontColor("#A53636");
                            b.Item().Text($"{cases.Count-passed-failed} other").FontColor("#697684");
                        });
                    });
                    foreach (var group in cases.GroupBy(x=>x.Run.TestClass))
                    {
                        col.Item().Background("#EEF0F2").Padding(9).Text(group.Key).FontSize(10).FontColor("#61707A");
                        foreach (var item in group)
                        {
                            bool ok = item.Run.Outcome == "Passed";
                            string background = ok ? "#E2F2C7" : item.Run.Outcome == "Failed" ? "#F9DAD7" : "#F3E9D1";
                            col.Item().Background(background).Padding(7).Column(line =>
                            {
                                line.Item().Row(row =>
                                {
                                    row.RelativeItem(4).Text(item.Run.TestName).Bold().FontSize(8);
                                    row.ConstantItem(64).Text(item.Run.Outcome).FontColor(ok ? "#257A39" : "#9A3838").FontSize(8);
                                    row.ConstantItem(78).AlignRight().Text($"{item.Run.DurationSeconds:0.000} s").FontSize(8);
                                });
                                // Giữ nguyên tên đầy đủ và thông báo lỗi để đối chiếu Test Explorer.
                                line.Item().Text("NUnit FullName: " + item.Run.FullName)
                                    .FontSize(7).FontColor("#637486");
                                if (!string.IsNullOrWhiteSpace(item.Run.Error))
                                    line.Item().Text("Lỗi NUnit: " + item.Run.Error)
                                        .FontSize(7).FontColor("#8A3333");
                            });
                        }
                    }
                    col.Item().Text("Kết quả chỉ lấy từ lượt chạy NUnit hiện tại. Ảnh PNG lưu trong thư mục screenshots/.")
                        .Italic().FontSize(8).FontColor("#61707A");
                });
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Trang "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                });
            });
        }).GeneratePdf(path);
    }


    // HTML: mở bằng trình duyệt để xem nhanh và chụp ảnh nộp bài.
    private static void WriteHtml(List<ReportCase> cases, string lab, DateTimeOffset started, string path)
    {
        static string E(string? value) => System.Net.WebUtility.HtmlEncode(value ?? "");
        int passed = cases.Count(c => c.Run.Outcome == "Passed");
        int failed = cases.Count(c => c.Run.Outcome == "Failed");
        double tong = cases.Sum(c => c.Run.DurationSeconds);
        string browser;
        try { browser = KiemThuEnkanomiya.Config.ConfigReader.Load().Browser; } catch { browser = "?"; }
        var sb = new StringBuilder();
        sb.AppendLine("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.AppendLine("<title>Test Report - " + E(lab) + "</title><style>body{font-family:system-ui,Segoe UI,Arial,sans-serif;color:#18283e;background:#f8fafc;max-width:1200px;margin:28px auto;padding:0 18px}h1{font-size:30px;margin-bottom:4px}p{color:#64748b;margin:4px 0}.summary{display:flex;flex-wrap:wrap;gap:16px;margin:22px 0}.tile{background:#fff;padding:16px 26px;border:1px solid #e2e8f0;border-radius:12px;min-width:120px}.tile strong{font-size:25px;display:block}.ok{color:#21763b}.fail{color:#b02929}.group{margin:22px 0 8px;padding:12px;background:#e5eaf0;border-radius:6px}table{border-collapse:collapse;width:100%;background:#fff;margin-bottom:18px}th,td{border-bottom:1px solid #e2e8f0;padding:11px;text-align:left;vertical-align:top;overflow-wrap:anywhere}th{background:#f0f3f6}tr.passed{background:#eef8e8}tr.failed{background:#ffe9e7}.trace{font-family:Consolas,monospace;white-space:pre-wrap;font-size:12px;max-width:520px}</style></head><body>");
        sb.AppendLine("<h1>Test Report</h1><p>" + E(lab) + " | " + E(NguoiLam) + "</p>");
        sb.AppendLine("<p>Bắt đầu: " + E(started.ToString("yyyy-MM-dd HH:mm:ss zzz")) + " | Môi trường: " + E(MoiTruong()) + " | Trình duyệt: " + E(browser) + "</p>");
        sb.AppendLine("<div class=\"summary\"><div class=\"tile\">Test Classes<strong>" + cases.Select(c => c.Run.TestClass).Distinct().Count() + "</strong></div><div class=\"tile\">Test Cases<strong>" + cases.Count + "</strong></div><div class=\"tile ok\">Passed<strong>" + passed + "</strong></div><div class=\"tile fail\">Failed<strong>" + failed + "</strong></div><div class=\"tile\">Other<strong>" + (cases.Count - passed - failed) + "</strong></div><div class=\"tile\">Tổng thời gian ca (s)<strong>" + tong.ToString("0.0", CultureInfo.InvariantCulture) + "</strong></div></div>");
        foreach (var group in cases.GroupBy(c => c.Run.TestClass))
        {
            sb.AppendLine("<h3 class=\"group\">" + E(group.Key) + "</h3><table><thead><tr><th>Ca kiểm thử</th><th>Kết quả mong đợi</th><th>Trạng thái (NUnit)</th><th>Giây</th><th>Lỗi NUnit</th></tr></thead><tbody>");
            foreach (var c in group)
            {
                string css = c.Run.Outcome == "Passed" ? "passed" : c.Run.Outcome == "Failed" ? "failed" : "";
                sb.AppendLine("<tr class=\"" + css + "\"><td title=\"" + E(c.Run.FullName) + "\">" + E(c.Run.TestName) + "</td><td>" + E(c.Expected) + "</td><td>" + E(c.Run.Outcome) + "</td><td>" + c.Run.DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture) + "</td><td><div class=\"trace\">" + E(c.Run.Error) + "</div></td></tr>");
            }
            sb.AppendLine("</tbody></table>");
        }
        sb.AppendLine("<p>Trạng thái và lỗi lấy trực tiếp từ NUnit của lượt chạy này. Ảnh PNG của từng ca nằm trong thư mục screenshots/.</p></body></html>");
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }
}
