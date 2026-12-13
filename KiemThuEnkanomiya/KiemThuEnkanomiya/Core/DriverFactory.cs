using KiemThuEnkanomiya.Config;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;

namespace KiemThuEnkanomiya.Core;

public static class DriverFactory
{
    /// <summary>Trả về IWebDriver (không phải ChromeDriver) — chỗ tính đa hình phát huy tác dụng.</summary>
    public static IWebDriver Create(TestConfig cfg)
    {
        ArgumentNullException.ThrowIfNull(cfg);

        IWebDriver driver = cfg.Browser.Trim().ToLowerInvariant() switch
        {
            "chrome"  => new ChromeDriver(ChromeOpts(cfg)),
            "firefox" => new FirefoxDriver(FirefoxOpts(cfg)),
            "edge"    => new EdgeDriver(EdgeOpts(cfg)),
            _ => throw new ArgumentException(
                     $"Trình duyệt không hỗ trợ: '{cfg.Browser}'. Hợp lệ: chrome | firefox | edge")
        };

        try
        {
            // Chỉ dùng Explicit Wait (BasePage). Không trộn Implicit Wait.
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(cfg.TimeoutSeconds * 2);
            return driver;
        }
        catch
        {
            driver.Quit();
            driver.Dispose();
            throw;
        }
    }

    /// <summary>Headless khi cấu hình bật HOẶC đang chạy trên CI (GitHub Actions đặt CI=true).</summary>
    private static bool LaHeadless(TestConfig cfg) =>
        cfg.Headless ||
        string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);

    private static ChromeOptions ChromeOpts(TestConfig cfg)
    {
        var o = new ChromeOptions();
        if (LaHeadless(cfg))
        {
            o.AddArgument("--headless=new");          // Chrome/Edge: có "=new"
            o.AddArgument("--no-sandbox");             // cần trên máy ảo Linux của CI
            o.AddArgument("--disable-dev-shm-usage");
            o.AddArgument("--disable-gpu");
        }
        // Kích thước cửa sổ lấy từ config cho cả headless lẫn có giao diện (không Maximize()).
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");
        o.AddArgument("--disable-notifications");
        ChayKhiBiChe(o);
        // Tắt hộp thoại "đổi mật khẩu" của Chrome — nó che trang và làm click bị nuốt.
        o.AddUserProfilePreference("credentials_enable_service", false);
        o.AddUserProfilePreference("profile.password_manager_enabled", false);
        o.AddUserProfilePreference("profile.password_manager_leak_detection", false);
        return o;
    }

    private static FirefoxOptions FirefoxOpts(TestConfig cfg)
    {
        var o = new FirefoxOptions();
        if (LaHeadless(cfg)) o.AddArgument("--headless"); // Firefox: KHÔNG có "=new"
        o.AddArgument($"--width={cfg.WindowWidth}");
        o.AddArgument($"--height={cfg.WindowHeight}");
        return o;
    }

    private static EdgeOptions EdgeOpts(TestConfig cfg)
    {
        var o = new EdgeOptions();
        if (LaHeadless(cfg))
        {
            o.AddArgument("--headless=new");
            o.AddArgument("--no-sandbox");
            o.AddArgument("--disable-dev-shm-usage");
        }
        o.AddArgument($"--window-size={cfg.WindowWidth},{cfg.WindowHeight}");
        ChayKhiBiChe(o);
        return o;
    }

    /// <summary>
    /// Giữ trình duyệt chạy đủ tốc độ khi cửa sổ bị che hoặc không được chọn (VD đang gõ trả lời trong console TroLyAI):
    /// mặc định Chrome/Edge làm chậm trang nằm dưới cửa sổ khác, trang tải lâu hơn ~5 giây thì lỡ mất thông báo (toast).
    /// </summary>
    private static void ChayKhiBiChe(ChromiumOptions o)
    {
        o.AddArgument("--disable-backgrounding-occluded-windows");
        o.AddArgument("--disable-renderer-backgrounding");
        o.AddArgument("--disable-background-timer-throttling");
        o.AddArgument("--disable-features=CalculateNativeWinOcclusion");
    }
}
