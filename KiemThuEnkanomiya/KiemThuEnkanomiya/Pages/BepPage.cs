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

    /// <summary>
    /// Bấm chuông Xong của MỘT dòng món (đúng order, đúng dòng) sau khi lọc theo thẻ bàn.
    /// Màn Bếp tự tải lại mỗi 8 giây khi có món mới nên trước khi bấm luôn kiểm tra bộ lọc còn hiệu lực.
    /// Trả về câu hỏi trong hộp xác nhận.
    /// </summary>
    public string BamXongDongMon(int donId, int dongId)
    {
        var dong = By.CssSelector($"li[data-bep-dong='{dongId}']");
        var theBan = By.CssSelector($"[data-bep-loc-don='{donId}']");
        wait.Until(d =>
        {
            var li = d.FindElement(dong);
            if (li.Displayed) return true;
            d.FindElement(theBan).Click();   // trang vừa tải lại: lọc lại theo bàn để thấy dòng món
            return false;
        });
        return BamVaDocXacNhan(By.CssSelector($"li[data-bep-dong='{dongId}'] form button"));
    }

    /// <summary>Mở popup Món hết / Còn món rồi bấm Báo hết (hoặc Báo còn) cho một món; trả về câu hỏi xác nhận.</summary>
    public string BamBaoHetHoacCon(int monId, bool baoHet)
    {
        var popup = By.CssSelector("#bep-popup-mon-het:not([hidden])");
        ClickChoDenKhi(By.CssSelector("[data-mo-popup='bep-popup-mon-het']"), d => d.FindElement(popup).Displayed);
        var hanhDong = baoHet ? "BaoHet" : "BaoCon";
        return BamVaDocXacNhan(By.CssSelector(
            $"#bep-popup-mon-het form[action*='{hanhDong}']:has(input[name='monId'][value='{monId}']) button"));
    }

    /// <summary>Dòng món này còn nằm trên màn hình Bếp hay không (mở lại trang Bếp để đọc mới nhất).</summary>
    public bool CoDongMon(int dongId)
    {
        Mo();
        return driver.FindElements(By.CssSelector($"li[data-bep-dong='{dongId}']")).Count > 0;
    }

    /// <summary>Tên các món đang có trên màn hình bếp.</summary>
    public List<string> TenCacMon() =>
        driver.FindElements(DongMon).Select(e => (e.GetDomAttribute("data-bep-ten") ?? "").Trim()).ToList();
}
