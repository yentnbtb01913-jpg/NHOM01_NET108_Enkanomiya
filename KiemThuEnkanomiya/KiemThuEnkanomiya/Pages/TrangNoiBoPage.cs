using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>
/// Trang nội bộ bất kỳ sau khi đăng nhập (dùng bố cục chung _BoCuc của Quản lý / Thu ngân / Lễ tân).
/// Dùng cho: mở trang theo đường dẫn, đọc tiêu đề tab, đăng xuất qua menu tài khoản.
/// </summary>
public sealed class TrangNoiBoPage : BasePage
{
    private static readonly By MenuTaiKhoan = By.CssSelector("details.account-dropdown > summary");
    private static readonly By NutDangXuat  = By.CssSelector("button.account-logout");

    public TrangNoiBoPage(IWebDriver driver) : base(driver) { }

    public TrangNoiBoPage Mo(string duongDan)
    {
        MoDuongDan(duongDan);
        return this;
    }

    /// <summary>Mở menu tài khoản góc phải rồi bấm Đăng xuất.</summary>
    public void DangXuat()
    {
        ClickChoDenKhi(MenuTaiKhoan, d => d.FindElement(NutDangXuat).Displayed);
        ClickChoDenKhi(NutDangXuat, d => new Uri(d.Url).AbsolutePath.StartsWith("/TaiKhoan/DangNhap", StringComparison.OrdinalIgnoreCase));
    }
}
