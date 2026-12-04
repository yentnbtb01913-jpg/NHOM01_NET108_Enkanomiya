using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Màn hình order của Phục vụ (/PhucVu/Index?taoMoi=true) và hộp xác nhận nghiệp vụ.</summary>
public sealed class PhucVuPage : BasePage
{
    private static readonly By MonCoTheChon   = By.CssSelector(".pv-mon:not([disabled])");
    private static readonly By NutHinhThuc    = By.CssSelector(".pv-o-hinh-thuc");
    private static readonly By ChonBan        = By.Id("phuc-vu-ban-chon");
    private static readonly By OSoKhach       = By.Id("phuc-vu-khach-chon");
    private static readonly By NutLuuThongTin = By.CssSelector("#phuc-vu-form-thong-tin button[type=submit]");
    private static readonly By NutCatGuiBep   = By.CssSelector("[data-phuc-vu-luu='gui']");
    private static readonly By HopXacNhan     = By.CssSelector("#hop-xac-nhan-nghiep-vu:not([hidden])");
    private static readonly By NoiDungXacNhan = By.CssSelector("#hop-xac-nhan-nghiep-vu .enka-than-modal p");
    private static readonly By NutDongY       = By.CssSelector("#hop-xac-nhan-nghiep-vu [data-dong-y]");
    private static readonly By NutHuyBo       = By.CssSelector("#hop-xac-nhan-nghiep-vu [data-huy]");

    public PhucVuPage(IWebDriver driver) : base(driver) { }

    public PhucVuPage MoOrderMoi()
    {
        MoDuongDan("/PhucVu/Index?taoMoi=true");
        Tim(MonCoTheChon);
        return this;
    }

    /// <summary>Bấm món đầu tiên còn bán, trả về tên món (thuộc tính data-phuc-vu-ten).</summary>
    public string ChonMonDauTien()
    {
        var mon = TimCoTheClick(MonCoTheChon);
        var ten = mon.GetDomAttribute("data-phuc-vu-ten") ?? "";
        mon.Click();
        return ten.Trim();
    }

    /// <summary>Mở popup hình thức, chọn bàn trống đầu tiên, nhập số khách, bấm lưu. Trả về tên bàn.</summary>
    public string ChonBanTrongDauTien(int soKhach)
    {
        ClickChoDenKhi(NutHinhThuc, d => d.FindElement(ChonBan).Displayed);
        var chon = new SelectElement(TimCoTheClick(ChonBan));
        var ban = chon.Options.FirstOrDefault(o => o.Enabled && !string.IsNullOrEmpty(o.GetDomAttribute("value")))
                  ?? throw new InvalidOperationException("Không còn bàn trống nào để tạo order.");
        var tenBan = ban.Text.Trim();
        chon.SelectByValue(ban.GetDomAttribute("value")!);
        NhapChu(OSoKhach, soKhach.ToString());
        ClickChoDenKhi(NutLuuThongTin, d => d.FindElements(ChonBan).All(e => !e.Displayed));
        return tenBan;
    }

    /// <summary>Bấm "Cất và gửi bếp" rồi chờ hộp xác nhận hiện ra; trả về câu hỏi trong hộp.</summary>
    public string BamCatVaGuiBep()
    {
        ClickChoDenKhi(NutCatGuiBep, d => d.FindElement(HopXacNhan).Displayed);
        return DocChu(NoiDungXacNhan);
    }

    /// <summary>Bấm Xác nhận và chờ server lưu xong (đường dẫn có donId=).</summary>
    public void XacNhan() =>
        ClickChoDenKhi(NutDongY, d => d.Url.Contains("donId=", StringComparison.OrdinalIgnoreCase));

    /// <summary>Bấm Hủy bỏ và chờ hộp xác nhận đóng lại.</summary>
    public void HuyXacNhan() =>
        ClickChoDenKhi(NutHuyBo, d => d.FindElements(HopXacNhan).Count == 0);

    public bool HopXacNhanDangMo() => driver.FindElements(HopXacNhan).Count > 0;
}
