using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Màn hình Chế biến của Bếp (/Bep).</summary>
public sealed class BepPage : BasePage
{
    private static readonly By TheDon  = By.CssSelector("[data-bep-loc-don]");
    private static readonly By DongMon = By.CssSelector("[data-bep-mon]");

    public BepPage(IWebDriver driver) : base(driver) { }

    public BepPage Mo()
    {
        MoDuongDan("/Bep");
        TieuDeTrang();   // chờ trang tải xong
        return this;
    }

    /// <summary>Số thẻ order (bàn) đang chờ chế biến.</summary>
    public int SoTheOrder() => driver.FindElements(TheDon).Count;

    /// <summary>Tên các món đang có trên màn hình bếp.</summary>
    public List<string> TenCacMon() =>
        driver.FindElements(DongMon).Select(e => (e.GetDomAttribute("data-bep-ten") ?? "").Trim()).ToList();
}
