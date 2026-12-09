using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chromium;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>
/// Chụp ảnh trang web THẬT trong lúc ca chạy (giữa các bước) và lúc kết thúc ca.
///  - Ảnh cuối ca: lưu PNG đúng kích thước (minh chứng "Ảnh PNG" trong Excel) + một bản JPEG thu nhỏ.
///  - Ảnh giữa các bước: lưu JPEG thu nhỏ.
/// Bản JPEG (Chrome/Edge chụp qua DevTools, thu 75%, chất lượng 75) được NHÚNG vào báo cáo HTML / PDF / Excel,
/// giữ file báo cáo nhẹ. Trình duyệt không hỗ trợ (Firefox) thì dùng PNG.
/// Tên ảnh = mã minh chứng (Config/EvidenceNames.json) + tên ca + Passed/Failed/Buoc + thời điểm.
/// </summary>
public static class ScreenshotHelper
{
    /// <summary>
    /// moTa = null: ảnh cuối ca (trả về đường dẫn PNG). moTa có giá trị: ảnh giữa các bước (trả về đường dẫn ảnh đã lưu).
    /// Mọi ảnh đều được ghi vào báo cáo của ca (ReportRun.GhiAnh).
    /// </summary>
    public static string? Capture(IWebDriver driver, string? moTa = null)
    {
        var ctx    = TestContext.CurrentContext;
        var quyTac = EvidenceNames.Tim(ctx.Test.FullName, ctx.Test.Name);
        var ketQua = moTa is null ? ctx.Result.Outcome.Status.ToString() : "Buoc";
        var tenGoc = Safe($"{quyTac?.FileName ?? "TC"}_{ctx.Test.Name}_{ketQua}_{DateTime.Now:yyyyMMdd_HHmmss_fff}");
        if (tenGoc.Length > 140) tenGoc = tenGoc[..140];
        tenGoc += "_" + Guid.NewGuid().ToString("N")[..6];
        var thuMuc = ProjectPaths.EnsureOutputDirectory("screenshots");

        string? png = null;
        if (moTa is null && driver is ITakesScreenshot chup)
        {
            png = Path.Combine(thuMuc, tenGoc + ".png");
            chup.GetScreenshot().SaveAsFile(png);
            TestContext.AddTestAttachment(png, $"Ảnh trang web ({ketQua}): {ctx.Test.Name}");
            TestContext.Out.WriteLine("[SCREENSHOT] " + png);
        }

        // Bản nhỏ để nhúng vào báo cáo; không chụp được thì dùng PNG (chụp bổ sung nếu là ảnh bước).
        var nho = ChupJpegNho(driver, Path.Combine(thuMuc, tenGoc + ".jpg"));
        if (nho is null && png is null && driver is ITakesScreenshot chup2)
        {
            png = Path.Combine(thuMuc, tenGoc + ".png");
            chup2.GetScreenshot().SaveAsFile(png);
        }
        var anhBaoCao = nho ?? png;
        if (anhBaoCao is not null)
            ReportRun.GhiAnh(anhBaoCao, moTa ?? $"Kết thúc ca ({ketQua})");
        return moTa is null ? png : anhBaoCao;
    }

    /// <summary>Chụp JPEG thu nhỏ bằng lệnh DevTools Page.captureScreenshot (chỉ Chrome / Edge). Lỗi thì trả về null.</summary>
    private static string? ChupJpegNho(IWebDriver driver, string duongDan)
    {
        if (driver is not ChromiumDriver chromium) return null;
        try
        {
            var kichThuoc = (IReadOnlyCollection<object>)((IJavaScriptExecutor)driver)
                .ExecuteScript("return [window.innerWidth, window.innerHeight];")!;
            var rong = Convert.ToDouble(kichThuoc.ElementAt(0));
            var cao  = Convert.ToDouble(kichThuoc.ElementAt(1));
            var kq = chromium.ExecuteCdpCommand("Page.captureScreenshot", new Dictionary<string, object?>
            {
                ["format"] = "jpeg",
                ["quality"] = 75,
                ["clip"] = new Dictionary<string, object> { ["x"] = 0, ["y"] = 0, ["width"] = rong, ["height"] = cao, ["scale"] = 0.75 }
            }) as Dictionary<string, object>;
            if (kq is null || !kq.TryGetValue("data", out var duLieu)) return null;
            File.WriteAllBytes(duongDan, Convert.FromBase64String(Convert.ToString(duLieu)!));
            return duongDan;
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine("Không chụp được JPEG qua DevTools: " + ex.Message);
            return null;
        }
    }

    // Tên ca [TestCase] chứa " , ( ) -> ký tự cấm trong tên file: thay hết bằng "_".
    private static string Safe(string s) => Regex.Replace(s, @"[^a-zA-Z0-9_-]", "_").Trim('_');
}
