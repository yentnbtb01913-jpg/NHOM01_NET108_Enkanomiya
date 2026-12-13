using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Utilities;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace KiemThuEnkanomiya.Pages;

/// <summary>
/// Lớp cha của mọi Page Object: giữ driver, WebDriverWait và các hàm tìm/click/nhập KÈM CHỜ.
/// Page con không tự khai báo lại driver/wait. Mọi chờ đợi đều là Explicit Wait.
/// </summary>
public abstract class BasePage
{
    protected readonly IWebDriver    driver;
    protected readonly WebDriverWait wait;
    private readonly TimeSpan        thoiGianChoHieuUng;
    private readonly string          diaChiGoc;

    protected BasePage(IWebDriver driver)
    {
        this.driver = driver;
        var cfg = ConfigReader.Load();
        diaChiGoc = cfg.BaseUrl.TrimEnd('/');
        // Thời gian chờ lấy từ config, không viết cứng trong code.
        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(cfg.TimeoutSeconds));
        thoiGianChoHieuUng = TimeSpan.FromSeconds(cfg.EffectTimeoutSeconds);

        // Enkanomiya dùng JS vẽ lại danh sách (popup, lọc, đếm giờ): DOM có thể thay node.
        // - NoSuchElement: phần tử chưa kịp render -> chờ tiếp thay vì ném ngay.
        // - StaleElement: node vừa tìm được đã bị thay bằng node mới -> tìm lại.
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException),
                                  typeof(StaleElementReferenceException));
    }

    /// <summary>Mở một đường dẫn tương đối của Enkanomiya, ví dụ "/QuanLy/BaoCao" (gốc lấy từ BaseUrl).</summary>
    public void MoDuongDan(string duongDan) =>
        driver.Navigate().GoToUrl(diaChiGoc + "/" + duongDan.TrimStart('/'));

    /// <summary>Đường dẫn hiện tại (không gồm gốc), ví dụ "/QuanLy" hoặc "/TaiKhoan/DangNhap?ReturnUrl=...".</summary>
    public string DuongDanHienTai()
    {
        var u = new Uri(driver.Url);
        return Uri.UnescapeDataString(u.PathAndQuery);
    }

    /// <summary>Chờ tới khi đường dẫn (phần Path, bỏ query) bắt đầu bằng giá trị mong đợi. Trả về false nếu hết giờ.</summary>
    public bool ChoDuongDan(string batDauBang)
    {
        try
        {
            wait.Until(d => new Uri(d.Url).AbsolutePath.StartsWith(batDauBang, StringComparison.OrdinalIgnoreCase));
            return true;
        }
        catch (WebDriverTimeoutException) { return false; }
    }

    /// <summary>Tiêu đề tab của trang (thẻ title), chờ trang tải xong.</summary>
    public string TieuDeTrang()
    {
        wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState")?.ToString() == "complete");
        return driver.Title.Trim();
    }

    /// <summary>
    /// Thông báo hiện ở góc phải trên sau thao tác (toast). Máy chủ đặt câu thông báo vào thẻ ẩn
    /// [data-thong-bao-tu-may-chu], JS của web đọc rồi hiện thành hộp .enka-tb (giữ câu gốc ở data-noi-dung, tự ẩn sau ~5 giây).
    /// Hàm đọc cả hai nơi, chờ tối đa 1,5 giây. Không có thông báo thì trả về "".
    /// </summary>
    public string ThongBaoMayChu() => DocThongBaoCho(new HashSet<IWebElement>());

    /// <summary>
    /// Thông báo xuất hiện SAU một thao tác trên cùng trang: toast của bước trước (vẫn còn hiện ~5 giây) không bị tính.
    /// Dùng khi thao tác không tải lại trang (VD bấm Hủy bỏ trong hộp xác nhận).
    /// </summary>
    public string ThongBaoSau(Action thaoTac)
    {
        var cu = driver.FindElements(TheThongBao).ToHashSet();   // WebElement so sánh theo mã phần tử của trình duyệt
        thaoTac();
        return DocThongBaoCho(cu);
    }

    private static readonly By TheThongBao = By.CssSelector("[data-thong-bao-tu-may-chu], .enka-tb[data-noi-dung], .login-error li, .validation-summary-errors li");

    /// <summary>
    /// Chờ HTML của trang đã đọc xong (readyState interactive hoặc complete), KHÔNG chờ ảnh / âm thanh tải xong.
    /// Thông báo (toast) chỉ hiện khoảng 5 giây ngay khi HTML xong; trang nặng có thể "complete" sau khi toast đã ẩn.
    /// </summary>
    protected void ChoHtmlSanSang() =>
        wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState")?.ToString() is "interactive" or "complete");

    private string DocThongBaoCho(HashSet<IWebElement> boQua)
    {
        ChoHtmlSanSang();   // đọc thông báo ngay khi HTML xong, không chờ cả trang
        // Explicit Wait ngắn (1,5 giây, đọc lại mỗi 150 ms): trang không có thông báo thì trả "" chứ không báo lỗi.
        var cho = new WebDriverWait(driver, TimeSpan.FromSeconds(1.5)) { PollingInterval = TimeSpan.FromMilliseconds(150) };
        cho.IgnoreExceptionTypes(typeof(StaleElementReferenceException));   // JS vừa đổi thẻ ẩn thành toast: đọc lại
        try { return cho.Until(d => { var ds = DocThongBao(d, boQua); return ds.Count > 0 ? string.Join(" | ", ds) : null; })!; }
        catch (WebDriverTimeoutException) { return ""; }
    }

    private static List<string> DocThongBao(IWebDriver d, HashSet<IWebElement> boQua) =>
        d.FindElements(TheThongBao)
            .Where(e => !boQua.Contains(e))
            .Select(e => e.GetDomAttribute("data-thong-bao-tu-may-chu")      // thẻ ẩn do máy chủ đặt
                      ?? e.GetDomAttribute("data-noi-dung")                  // toast do thong-bao.js tạo
                      ?? e.Text)                                             // lỗi server hiện trên form (VD trang đăng nhập)
            .Select(x => (x ?? "").Trim())
            .Where(x => x.Length > 0)
            .Distinct()
            .ToList();

    // ===================== Hộp xác nhận nghiệp vụ (#hop-xac-nhan-nghiep-vu) =====================
    // Mọi form có data-confirm đều hỏi lại qua hộp này trước khi gửi lên máy chủ.

    private static readonly By HopXacNhanMo    = By.CssSelector("#hop-xac-nhan-nghiep-vu:not([hidden])");
    private static readonly By CauHoiXacNhan   = By.CssSelector("#hop-xac-nhan-nghiep-vu .enka-than-modal p");
    private static readonly By NutDongYXacNhan = By.CssSelector("#hop-xac-nhan-nghiep-vu [data-dong-y]");

    /// <summary>Bấm nút rồi chờ hộp xác nhận hiện ra; trả về câu hỏi trong hộp.</summary>
    protected string BamVaDocXacNhan(By nut)
    {
        ClickChoDenKhi(nut, d => d.FindElement(HopXacNhanMo).Displayed);
        return DocChu(CauHoiXacNhan);
    }

    /// <summary>Câu hỏi của hộp xác nhận nếu hộp đang mở; null nếu không có hộp nào.</summary>
    protected string? CauHoiXacNhanNeuCo() =>
        driver.FindElements(HopXacNhanMo).Any(e => e.Displayed) ? DocChu(CauHoiXacNhan) : null;

    /// <summary>Bấm Đồng ý trong hộp xác nhận và chờ máy chủ xử lý xong (trang được tải lại).</summary>
    public void DongYVaChoTaiTrang()
    {
        var trangCu = driver.FindElement(By.TagName("html"));
        TimCoTheClick(NutDongYXacNhan).Click();
        wait.Until(_ => DaBiThay(trangCu));
        ChoHtmlSanSang();   // trang mới đã có HTML (thông báo của máy chủ nằm sẵn trong HTML)
    }

    /// <summary>
    /// Bấm Đồng ý trong hộp xác nhận khi thao tác gửi bằng AJAX (trang KHÔNG tải lại, VD Đổi mật khẩu);
    /// trả về thông báo góc phải xuất hiện sau khi bấm.
    /// </summary>
    public string DongYVaDocThongBao() => ThongBaoSau(() => TimCoTheClick(NutDongYXacNhan).Click());

    /// <summary>Phần tử cũ không còn trên trang (trang đã tải lại / chuyển trang).</summary>
    protected static bool DaBiThay(IWebElement e)
    {
        try { _ = e.TagName; return false; }
        catch (StaleElementReferenceException) { return true; }
    }

    /// <summary>Gán giá trị bằng JavaScript cho ô ngày / giờ (gõ phím vào input date phụ thuộc ngôn ngữ của Windows).</summary>
    protected void GanGiaTri(By by, string giaTri) =>
        ((IJavaScriptExecutor)driver).ExecuteScript(JsGanGiaTriKieuReact, Tim(by), giaTri);

    /// <summary>Xóa cookie đăng nhập: dùng khi một ca cần đổi tài khoản (vd phục vụ rồi bếp).</summary>
    public void XoaPhienDangNhap() => driver.Manage().Cookies.DeleteAllCookies();

    /// <summary>Tìm phần tử KÈM chờ. Mọi Page class dùng chung.</summary>
    protected IWebElement Tim(By by) => wait.Until(d => d.FindElement(by));

    /// <summary>Tìm phần tử ĐANG HIỂN THỊ và ĐANG BẬT — tức là click được thật.</summary>
    protected IWebElement TimCoTheClick(By by) =>
        wait.Until(d =>
        {
            var e = d.FindElement(by);
            return e.Displayed && e.Enabled ? e : null;   // null = chưa thoả -> chờ tiếp
        })!;

    /// <summary>Đọc chữ của phần tử (có chờ).</summary>
    protected string DocChu(By by) => Tim(by).Text.Trim();

    /// <summary>
    /// Đọc chữ của MỘT DANH SÁCH phần tử. Đọc trong wait.Until để nếu JS vẽ lại giữa chừng
    /// (StaleElement) thì đọc lại cả danh sách, không trả về danh sách lẫn cũ/mới.
    /// </summary>
    protected List<string> DocDanhSachChu(By by, bool choPhepRong = false)
    {
        if (choPhepRong && driver.FindElements(by).Count == 0) return new List<string>();
        return wait.Until(d =>
        {
            var ds = d.FindElements(by).Select(e => e.Text.Trim()).ToList();
            return ds.Count > 0 ? ds : null;
        })!;
    }

    /// <summary>
    /// Click RỒI KIỂM TRA hiệu ứng; nếu cú click bị "rơi" (không có hiệu ứng) thì click lại.
    /// Lý do: JS của trang có thể thay node giữa lúc tìm và lúc click; khi chạy song song
    /// nhiều Chrome cùng lúc thì hiện tượng này dễ xảy ra hơn.
    /// Lần thử cuối mới hạ xuống click bằng JavaScript (phao cứu sinh).
    /// </summary>
    protected void ClickChoDenKhi(By by, Func<IWebDriver, bool> hieuUng, int soLanThu = 3)
    {
        for (var lan = 1; lan <= soLanThu; lan++)
        {
            try
            {
                var e = TimCoTheClick(by);
                if (lan == soLanThu)
                {
                    Log.Info($"[CANH BAO] Click thật vào {by} không ăn -> chuyển sang click bằng JS.");
                    ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", e);
                }
                else
                {
                    e.Click();
                }
            }
            catch (StaleElementReferenceException) { continue; }       // node bị thay -> thử lại
            catch (ElementNotInteractableException) { continue; }      // bị che / đang chạy hiệu ứng -> thử lại

            if (ChoHieuUng(hieuUng)) return;
        }

        throw new WebDriverTimeoutException(
            $"Đã click {soLanThu} lần vào {by} mà không thấy hiệu ứng mong đợi.");
    }

    /// <summary>Chờ ngắn (EffectTimeoutSeconds) xem cú click vừa rồi có tạo ra hiệu ứng hay không.</summary>
    protected bool ChoHieuUng(Func<IWebDriver, bool> hieuUng)
    {
        var w = new WebDriverWait(driver, thoiGianChoHieuUng);
        w.IgnoreExceptionTypes(typeof(NoSuchElementException),
                               typeof(StaleElementReferenceException));
        try   { return w.Until(hieuUng); }
        catch (WebDriverTimeoutException) { return false; }
    }

    /// <summary>
    /// Nhập chữ RỒI KIỂM TRA ô đã nhận đúng giá trị. JS vẽ lại ô input có thể làm mất chữ,
    /// dẫn tới lỗi giả kiểu "First Name is required" dù test đã gõ tên.
    /// Chuỗi rỗng = để trống ô (dùng cho ca bỏ trống).
    /// </summary>
    protected void NhapChu(By by, string chu, int soLanThu = 3)
    {
        for (var lan = 1; lan <= soLanThu; lan++)
        {
            try
            {
                var o = TimCoTheClick(by);
                if (lan == soLanThu)
                {
                    Log.Info($"[CANH BAO] Gõ thật vào {by} không ăn -> chuyển sang gán bằng JS.");
                    ((IJavaScriptExecutor)driver).ExecuteScript(JsGanGiaTriKieuReact, o, chu);
                }
                else
                {
                    o.Clear();
                    if (chu.Length > 0) o.SendKeys(chu);
                }

                if ((o.GetDomProperty("value") ?? "") == chu) return;
            }
            catch (StaleElementReferenceException)
            {
                // node bị thay giữa lúc gõ -> thử lại
            }
        }

        throw new WebDriverException($"Không nhập được '{chu}' vào {by} sau {soLanThu} lần thử.");
    }

    /// <summary>
    /// Gán giá trị cho ô input bị JS quản lý: phải gọi setter gốc rồi bắn sự kiện input/change,
    /// gán thẳng element.value thì JS có thể không nhận.
    /// </summary>
    private const string JsGanGiaTriKieuReact = """
        var o = arguments[0], v = arguments[1];
        var setter = Object.getOwnPropertyDescriptor(window.HTMLInputElement.prototype, 'value').set;
        setter.call(o, v);
        o.dispatchEvent(new Event('input',  { bubbles: true }));
        o.dispatchEvent(new Event('change', { bubbles: true }));
        """;
}
