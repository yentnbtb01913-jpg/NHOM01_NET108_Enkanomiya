using System.Diagnostics;
using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Utilities;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Core;

/// <summary>
/// Vòng đời của MỌI ca test: [SetUp] đọc config → tạo driver → mở URL;
/// [TearDown] chụp ảnh → ghi log OK/RỚT → đóng driver.
/// File test chỉ kế thừa, KHÔNG tự tạo driver, KHÔNG có [SetUp]/[TearDown].
/// </summary>
public abstract class BaseTest
{
    // Field instance (không static): mỗi ca có driver riêng → an toàn khi chạy song song.
    protected IWebDriver driver = null!;
    protected TestConfig config = null!;
    private Stopwatch dongHo = new();

    [SetUp]
    public void BaseSetUp()
    {
        dongHo = Stopwatch.StartNew();
        driver = null!;   // NUnit dùng lại 1 đối tượng class cho các ca: xóa driver của ca trước
        var ten = TestContext.CurrentContext.Test.Name;
        try
        {
            Log.Info($"BẮT ĐẦU: {ten}");
            config = ConfigReader.Load();
            driver = DriverFactory.Create(config);
            driver.Navigate().GoToUrl(config.BaseUrl);
            TestContext.Out.WriteLine($"Browser={config.Browser}; Headless={config.Headless}; URL={config.BaseUrl}");
        }
        catch (Exception ex)
        {
            dongHo.Stop();
            Log.Error($"SETUP LỖI: {ten}: {ex.Message}");
            // SetUp lỗi thì NUnit có thể không gọi TearDown: vẫn ghi kết quả thật vào báo cáo.
            ReportRun.Record(dongHo.Elapsed.TotalSeconds, null, "Failed", "SetUp: " + ex.Message);
            DongTrinhDuyet();
            throw;
        }
    }

    [TearDown]
    public void BaseTearDown()
    {
        string? anh = null;
        try
        {
            // Phần chụp ảnh nằm trong try: chụp lỗi cũng KHÔNG được chặn việc đóng trình duyệt.
            if (driver is not null) anh = ScreenshotHelper.Capture(driver);
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine("Không chụp được ảnh: " + ex.Message);
        }
        finally
        {
            DongTrinhDuyet();
            dongHo.Stop();

            var ketQua = TestContext.CurrentContext.Result;
            var ten = TestContext.CurrentContext.Test.Name;
            if (ketQua.Outcome.Status == TestStatus.Failed)
                Log.Error($"RỚT: {ten}: {ketQua.Message}");
            else
                Log.Info($"OK ({ketQua.Outcome.Status}): {ten} — {dongHo.Elapsed.TotalSeconds:0.0}s");

            ReportRun.Record(dongHo.Elapsed.TotalSeconds, anh);
        }
    }

    private void DongTrinhDuyet()
    {
        if (driver is null) return;
        try { driver.Quit(); }
        catch (Exception ex) { TestContext.Out.WriteLine("Quit: " + ex.Message); }
        try { driver.Dispose(); }
        catch (Exception ex) { TestContext.Out.WriteLine("Dispose: " + ex.Message); }
    }
}
