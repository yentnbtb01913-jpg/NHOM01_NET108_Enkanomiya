using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Sổ đặt chỗ của Lễ tân (/LeTan): xếp bàn trên sơ đồ, nhận bàn.</summary>
public sealed class LeTanPage : BasePage
{
    private static readonly By SoDoCoBan = By.CssSelector("#popup-so-do .sd-ban");
    private static readonly By NutDongYSoDo = By.CssSelector("#popup-so-do [data-sd-dong-y]");

    public LeTanPage(IWebDriver driver) : base(driver) { }

    /// <summary>Mở một tab: "cho-xep" (Chờ xếp bàn), "sap-den" (Khách sắp đến) hoặc "so" (Sổ đặt chỗ).</summary>
    public LeTanPage MoTab(string tab)
    {
        MoDuongDan(tab == "so" ? "/LeTan" : $"/LeTan?tab={tab}");
        TieuDeTrang();
        return this;
    }

    private static By NutTrenDong(int datChoId, string thaoTac) =>
        By.CssSelector($"tr[data-dat-cho-id='{datChoId}'] [data-lt-thao-tac='{thaoTac}']");

    public bool CoDong(int datChoId) => driver.FindElements(By.CssSelector($"tr[data-dat-cho-id='{datChoId}']")).Count > 0;

    /// <summary>
    /// Bấm Xếp trên dòng đặt chỗ → chọn đúng bàn trên sơ đồ (chuyển khu nếu cần) → Đồng ý.
    /// Trả về câu hỏi trong hộp xác nhận (chưa bấm Đồng ý của hộp xác nhận).
    /// </summary>
    public string XepBan(int datChoId, int banId, int? khuVucId)
    {
        ClickChoDenKhi(NutTrenDong(datChoId, "xep"), d => d.FindElement(SoDoCoBan).Displayed);
        var ban = By.CssSelector($"#popup-so-do [data-sd-ban='{banId}']");
        if (khuVucId is int khu && driver.FindElements(ban).All(e => !e.Displayed))
            ClickChoDenKhi(By.CssSelector($"#popup-so-do [data-sd-khu-id='{khu}']"), d => d.FindElement(ban).Displayed);
        ClickChoDenKhi(ban, d => d.FindElement(NutDongYSoDo).Enabled);
        return BamVaDocXacNhan(NutDongYSoDo);
    }

    /// <summary>Bấm Nhận bàn trên dòng đặt chỗ; trả về câu hỏi trong hộp xác nhận.</summary>
    public string BamNhanBan(int datChoId) => BamVaDocXacNhan(NutTrenDong(datChoId, "nhan"));
}
