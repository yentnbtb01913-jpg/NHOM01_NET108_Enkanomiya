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

    // Popup Đổi mật khẩu (menu tài khoản của nhân viên, Quản lý không có popup này)
    private static readonly By NutMoDoiMatKhau = By.CssSelector("[data-mo-doi-mat-khau]");
    private static readonly By PopupDoiMatKhau = By.CssSelector("#hop-doi-mat-khau:not([hidden])");
    private static readonly By OMatKhauCu      = By.Id("tk-mk-cu");
    private static readonly By OMatKhauMoi     = By.Id("tk-mk-moi");
    private static readonly By ONhapLai        = By.Id("tk-mk-nhap-lai");
    private static readonly By NutLuuMatKhau   = By.CssSelector("#form-doi-mat-khau button[type=submit]");

    public TrangNoiBoPage(IWebDriver driver) : base(driver) { }

    /// <summary>Mở menu tài khoản, bấm Đổi mật khẩu, chờ popup hiện.</summary>
    public TrangNoiBoPage MoDoiMatKhau()
    {
        ClickChoDenKhi(MenuTaiKhoan, d => d.FindElement(NutMoDoiMatKhau).Displayed);
        ClickChoDenKhi(NutMoDoiMatKhau, d => d.FindElement(PopupDoiMatKhau).Displayed);
        return this;
    }

    /// <summary>Nhập 3 ô của popup Đổi mật khẩu, bấm Lưu mật khẩu mới; trả về câu hỏi xác nhận.</summary>
    public string NhapVaLuuMatKhau(string matKhauCu, string matKhauMoi, string nhapLai)
    {
        NhapChu(OMatKhauCu, matKhauCu);
        NhapChu(OMatKhauMoi, matKhauMoi);
        NhapChu(ONhapLai, nhapLai);
        return BamVaDocXacNhan(NutLuuMatKhau);
    }

    public bool PopupDoiMatKhauDangMo() => driver.FindElements(PopupDoiMatKhau).Any(e => e.Displayed);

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
