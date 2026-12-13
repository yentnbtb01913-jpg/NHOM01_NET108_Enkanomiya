using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Trang Đặt lịch trực tuyến của website khách (/Khach/DatCho), không cần đăng nhập.</summary>
public sealed class KhachDatChoPage : BasePage
{
    private static readonly By OHoTen     = By.CssSelector("input[name='hoTen']");
    private static readonly By OEmail     = By.CssSelector("input[name='email']");
    private static readonly By ODienThoai = By.CssSelector("input[name='dienThoai']");
    private static readonly By ONgay      = By.CssSelector("input[name='ngayDen']");
    private static readonly By OGio       = By.CssSelector("input[name='gioDen']");
    private static readonly By OSoNguoi   = By.CssSelector("input[name='soNguoi']");
    private static readonly By OYeuCau    = By.CssSelector("textarea[name='yeuCau']");
    private static readonly By NutGui     = By.CssSelector("button.khach-dat-cho-hoan-thanh");

    public KhachDatChoPage(IWebDriver driver) : base(driver) { }

    public KhachDatChoPage Mo()
    {
        MoDuongDan("/Khach/DatCho");
        Tim(OHoTen);
        return this;
    }

    /// <summary>
    /// Điền form đặt bàn (ngày, giờ gán bằng JS cho không phụ thuộc ngôn ngữ Windows) rồi bấm Hoàn thành.
    /// guiThangMayChu = true: gỡ giới hạn min/max của các ô (trình duyệt và JS của trang sẽ không chặn nữa)
    /// để dữ liệu sai đi thẳng tới máy chủ,
    /// dùng cho ca kiểm tra máy chủ có tự chặn hay không.
    /// </summary>
    public void DatBan(string hoTen, string email, string dienThoai, DateTime gioDen, int soNguoi, string yeuCau, bool guiThangMayChu = false)
    {
        if (guiThangMayChu)
            ((IJavaScriptExecutor)driver).ExecuteScript(
                "arguments[0].form.querySelectorAll('[min],[max]').forEach(o => { o.removeAttribute('min'); o.removeAttribute('max'); });",
                Tim(OSoNguoi));
        NhapChu(OHoTen, hoTen);
        NhapChu(OEmail, email);
        NhapChu(ODienThoai, dienThoai);
        GanGiaTri(ONgay, gioDen.ToString("yyyy-MM-dd"));
        GanGiaTri(OGio, gioDen.ToString("HH:mm"));
        NhapChu(OSoNguoi, soNguoi.ToString());
        NhapChu(OYeuCau, yeuCau);
        var trangCu = driver.FindElement(By.TagName("html"));
        TimCoTheClick(NutGui).Click();
        wait.Until(_ => DaBiThay(trangCu));
        ChoHtmlSanSang();
    }
}
