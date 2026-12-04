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
