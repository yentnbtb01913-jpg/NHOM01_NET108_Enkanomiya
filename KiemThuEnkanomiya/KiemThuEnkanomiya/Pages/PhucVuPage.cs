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

    /// <summary>Bấm "Cất" (lưu order, CHƯA gửi bếp) rồi chờ hộp xác nhận; trả về câu hỏi trong hộp.</summary>
    public string BamCat() => BamVaDocXacNhan(By.CssSelector("[data-phuc-vu-luu='cat']"));

    /// <summary>Mã order trên đường dẫn hiện tại (…?donId=123).</summary>
    public int DonIdHienTai()
    {
        var m = System.Text.RegularExpressions.Regex.Match(driver.Url, @"donId=(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return m.Success ? int.Parse(m.Groups[1].Value) : throw new InvalidOperationException("Đường dẫn chưa có donId: " + driver.Url);
    }

    /// <summary>Bấm Xác nhận và chờ server lưu xong (đường dẫn có donId=).</summary>
    public void XacNhan() =>
        ClickChoDenKhi(NutDongY, d => d.Url.Contains("donId=", StringComparison.OrdinalIgnoreCase));

    /// <summary>Bấm Hủy bỏ và chờ hộp xác nhận đóng lại.</summary>
    public void HuyXacNhan() =>
        ClickChoDenKhi(NutHuyBo, d => d.FindElements(HopXacNhan).Count == 0);

    public bool HopXacNhanDangMo() => driver.FindElements(HopXacNhan).Count > 0;

    // ===================== Order đang mở (Order mở từ Lễ tân hoặc đã cất) =====================

    private static readonly By PopupThemMon   = By.CssSelector("#phuc-vu-them-mon:not([hidden])");
    private static readonly By NutThemMon     = By.CssSelector("#pv-form-them-mon button[type=submit]");
    private static readonly By NutGuiBepOrder = By.CssSelector("form[action*='GuiBep'] button.pv-nut-gui");
    private static readonly By NutThanhToan   = By.CssSelector("button.pv-nut-tt[data-toggle='phuc-vu-thanh-toan']");
    private static readonly By PanelThanhToan = By.CssSelector("#phuc-vu-thanh-toan");
    private static readonly By NutGuiYeuCau   = By.CssSelector("#phuc-vu-thanh-toan button[type=submit]");

    /// <summary>Mở danh sách Order rồi bấm vào thẻ Order của bàn (như Phục vụ làm thật).</summary>
    public PhucVuPage MoOrderCuaBan(int banId)
    {
        MoDuongDan("/PhucVu");
        ClickChoDenKhi(By.CssSelector($"article.pv-the[data-pv-ban-id='{banId}'] a.pv-the-than"),
            d => d.Url.Contains("donId=", StringComparison.OrdinalIgnoreCase));
        Tim(By.CssSelector(".pv-mon"));
        return this;
    }

    public PhucVuPage MoOrder(int donId)
    {
        MoDuongDan($"/PhucVu?donId={donId}");
        Tim(By.CssSelector(".pv-mon"));
        return this;
    }

    /// <summary>
    /// Bấm một món còn bán (đang hiện trên lưới, chưa có trong danh sách bỏ qua) → popup Thêm món → bấm Thêm món.
    /// Trả về mã món, tên món và câu hỏi trong hộp xác nhận (chưa bấm Đồng ý).
    /// </summary>
    public (int MonId, string Ten, string CauHoi) BamThemMon(ICollection<int> boQua)
    {
        var mon = wait.Until(d => d.FindElements(MonCoTheChon)
            .FirstOrDefault(e => e.Displayed && !boQua.Contains(int.Parse(e.GetDomAttribute("data-phuc-vu-mon") ?? "0"))))!;
        var monId = int.Parse(mon.GetDomAttribute("data-phuc-vu-mon") ?? "0");
        var ten = (mon.GetDomAttribute("data-phuc-vu-ten") ?? "").Trim();
        ClickChoDenKhi(By.CssSelector($".pv-mon[data-phuc-vu-mon='{monId}']"), d => d.FindElement(PopupThemMon).Displayed);
        return (monId, ten, BamVaDocXacNhan(NutThemMon));
    }

    /// <summary>Bấm Gửi bếp/bar của Order đang mở; trả về câu hỏi xác nhận.</summary>
    public string BamGuiBepOrderDangMo() => BamVaDocXacNhan(NutGuiBepOrder);

    /// <summary>Bấm Thanh toán → popup Yêu cầu thanh toán → Gửi yêu cầu; trả về câu hỏi xác nhận.</summary>
    public string BamYeuCauThanhToan()
    {
        ClickChoDenKhi(NutThanhToan, d => d.FindElement(PanelThanhToan).Displayed);
        return BamVaDocXacNhan(NutGuiYeuCau);
    }

    // Dải "Đang chờ Thu ngân tiếp nhận…" chỉ hiện khi Order đang Chờ thanh toán.
    private static readonly By NutHuyYeuCau = By.CssSelector(".pv-dai-cho-tt form button[type=submit]");

    /// <summary>Order đang mở có nút "Hủy yêu cầu" (tức là đang Chờ thanh toán) hay không.</summary>
    public bool CoNutHuyYeuCau() => driver.FindElements(NutHuyYeuCau).Any(e => e.Displayed);

    /// <summary>Bấm "Hủy yêu cầu" để thu hồi yêu cầu thanh toán; trả về câu hỏi trong hộp xác nhận.</summary>
    public string BamHuyYeuCauThanhToan() => BamVaDocXacNhan(NutHuyYeuCau);

    /// <summary>Thẻ món trên lưới: (bị khóa không bấm được, chữ "Hết món" nếu có).</summary>
    public (bool BiKhoa, string Nhan) TrangThaiTheMon(int monId)
    {
        var the = Tim(By.CssSelector($".pv-mon[data-phuc-vu-mon='{monId}']"));
        var nhan = the.FindElements(By.CssSelector(".pv-mon-het")).Select(e => e.GetDomProperty("textContent")?.Trim() ?? "").FirstOrDefault() ?? "";
        return (the.GetDomAttribute("disabled") != null, nhan);
    }

    /// <summary>Nút Hủy món của một dòng: (bị khóa, chữ gợi ý khi rê chuột = lý do không được hủy).</summary>
    public (bool BiKhoa, string GoiY) TrangThaiNutHuyMon(int dongId)
    {
        var nut = Tim(By.CssSelector($"button[data-toggle='huy-mon-{dongId}']"));
        return (nut.GetDomAttribute("disabled") != null, (nut.GetDomAttribute("title") ?? "").Trim());
    }

    // ===================== Màn hình Trả món (/PhucVu/TraMon) =====================

    public PhucVuPage MoTraMon()
    {
        MoDuongDan("/PhucVu/TraMon");
        TieuDeTrang();
        return this;
    }

    /// <summary>Bấm Trả món cho một dòng món đã xong; trả về câu hỏi xác nhận.</summary>
    public string BamTraMon(int dongId) =>
        BamVaDocXacNhan(By.CssSelector($"form.pv-tm-form:has(input[name='dongId'][value='{dongId}']) button.pv-tm-tra"));
}
