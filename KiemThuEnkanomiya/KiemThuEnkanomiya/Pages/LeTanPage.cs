using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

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

    // ===================== Popup Đặt chỗ (thêm mới) =====================
    private static readonly By NutDatChoMoi  = By.CssSelector("[data-lt-dat-cho-moi]");
    private static readonly By PopupDatCho   = By.CssSelector("#lt-popup-dat-cho:not([hidden])");
    private static readonly By FormDatCho    = By.Id("lt-form-dat-cho");
    private static readonly By OKhach        = By.CssSelector("#lt-form-dat-cho input[name='khach']");
    private static readonly By OSdt          = By.CssSelector("#lt-form-dat-cho input[name='sdt']");
    private static readonly By ONgay         = By.CssSelector("#lt-form-dat-cho input[name='ngay']");
    private static readonly By OGio          = By.CssSelector("#lt-form-dat-cho input[name='gio']");
    private static readonly By OSoNguoi      = By.CssSelector("#lt-form-dat-cho input[name='soNguoi']");
    private static readonly By NutCatDatCho  = By.CssSelector("#lt-form-dat-cho button[type=submit]");

    /// <summary>Bấm "Đặt chỗ mới", chờ popup Đặt chỗ hiện.</summary>
    public LeTanPage MoPopupDatChoMoi()
    {
        ClickChoDenKhi(NutDatChoMoi, d => d.FindElement(PopupDatCho).Displayed);
        return this;
    }

    /// <summary>
    /// Nhập popup Đặt chỗ rồi bấm Cất; trả về câu hỏi xác nhận. Ô giờ có bước 5 phút nên giờ đến được làm tròn xuống 5 phút
    /// (ngày, giờ gán bằng JS để không phụ thuộc ngôn ngữ của Windows).
    /// </summary>
    public string NhapVaCatDatCho(string khach, string sdt, DateTime gioDen, int soNguoi)
    {
        var gio = LamTron5Phut(gioDen);
        GanGiaTri(ONgay, gio.ToString("yyyy-MM-dd"));
        GanGiaTri(OGio, gio.ToString("HH:mm"));
        NhapChu(OKhach, khach);
        NhapChu(OSdt, sdt);
        NhapChu(OSoNguoi, soNguoi.ToString());
        Tim(FormDatCho);
        return BamVaDocXacNhan(NutCatDatCho);
    }

    public static DateTime LamTron5Phut(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute / 5 * 5, 0);

    /// <summary>
    /// Popup Đặt chỗ đang mở hay không. Sau khi máy chủ báo lỗi, trang tải lại rồi JS mới mở lại popup,
    /// nên chờ tối đa 2 giây trước khi kết luận là popup đã đóng.
    /// </summary>
    public bool PopupDatChoDangMo()
    {
        var cho = new WebDriverWait(driver, TimeSpan.FromSeconds(2)) { PollingInterval = TimeSpan.FromMilliseconds(150) };
        try { return cho.Until(d => d.FindElements(PopupDatCho).Any(e => e.Displayed)); }
        catch (WebDriverTimeoutException) { return false; }
    }

    /// <summary>Chữ đang có trong ô Số điện thoại của popup Đặt chỗ (để biết dữ liệu đã nhập còn giữ hay không).</summary>
    public string SdtTrongPopup() => (Tim(OSdt).GetDomProperty("value") ?? "").Trim();

    // ===================== Món đặt trước =====================
    private static readonly By PopupThucDon   = By.CssSelector("#lt-popup-thuc-don:not([hidden])");
    private static readonly By NutThemMonTd   = By.CssSelector("#lt-popup-thuc-don [data-lt-td-them]:not([disabled])");
    private static readonly By NutDongYThucDon = By.CssSelector("#lt-popup-thuc-don [data-lt-td-dong-y]");

    /// <summary>
    /// Bấm Món trên dòng (tab Sổ đặt chỗ) → popup Thực đơn → bấm + ở <paramref name="soMon"/> món đầu tiên còn bán → Đồng ý.
    /// Trả về câu hỏi xác nhận lưu món.
    /// </summary>
    public string DatMonTruoc(int datChoId, int soMon)
    {
        ClickChoDenKhi(NutTrenDong(datChoId, "mon"), d => d.FindElement(PopupThucDon).Displayed);
        var cacNut = wait.Until(d => { var ds = d.FindElements(NutThemMonTd).Where(e => e.Displayed).ToList(); return ds.Count >= soMon ? ds : null; })!;
        for (var i = 0; i < soMon; i++) cacNut[i].Click();
        return BamVaDocXacNhan(NutDongYThucDon);
    }

    /// <summary>Bấm Gửi Bếp/Bar trên dòng (tab Khách sắp đến); trả về câu hỏi xác nhận.</summary>
    public string BamGuiBepDatTruoc(int datChoId) => BamVaDocXacNhan(NutTrenDong(datChoId, "gui-bep"));

    /// <summary>Bấm Nhận bàn trên dòng đặt chỗ; trả về câu hỏi trong hộp xác nhận.</summary>
    public string BamNhanBan(int datChoId) => BamVaDocXacNhan(NutTrenDong(datChoId, "nhan"));
}
