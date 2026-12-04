using System.Text.RegularExpressions;
using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>
/// Chụp ảnh trang web THẬT ngay trước khi đóng trình duyệt (gọi từ BaseTest.TearDown).
/// Tên ảnh = mã minh chứng (Config/EvidenceNames.json) + tên ca + Passed/Failed + thời điểm,
/// nên ảnh của ca rớt nhìn tên là biết. Ảnh nằm phẳng trong KiemThuEnkanomiya/screenshots/.
/// </summary>
public static class ScreenshotHelper
{
    public static string? Capture(IWebDriver driver)
    {
        if (driver is not ITakesScreenshot chup) return null;

        var ctx     = TestContext.CurrentContext;
        var quyTac  = EvidenceNames.Tim(ctx.Test.FullName, ctx.Test.Name);
        var ketQua  = ctx.Result.Outcome.Status.ToString();
        var tienTo  = quyTac?.FileName ?? "TC";
        var tenGoc  = Safe($"{tienTo}_{ctx.Test.Name}_{ketQua}_{DateTime.Now:yyyyMMdd_HHmmss_fff}");
        if (tenGoc.Length > 140) tenGoc = tenGoc[..140];

        var thuMuc = ProjectPaths.EnsureOutputDirectory("screenshots");
        var path   = Path.Combine(thuMuc, $"{tenGoc}_{Guid.NewGuid().ToString("N")[..6]}.png");

        chup.GetScreenshot().SaveAsFile(path);
        TestContext.AddTestAttachment(path, $"Ảnh trang web ({ketQua}): {ctx.Test.Name}");
        TestContext.Out.WriteLine("[SCREENSHOT] " + path);
        return path;
    }

    // Tên ca [TestCase] chứa " , ( ) -> ký tự cấm trong tên file: thay hết bằng "_".
    private static string Safe(string s) => Regex.Replace(s, @"[^a-zA-Z0-9_-]", "_").Trim('_');
}
