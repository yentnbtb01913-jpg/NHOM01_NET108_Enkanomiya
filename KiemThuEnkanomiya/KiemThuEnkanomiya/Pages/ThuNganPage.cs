using System.Globalization;
using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Màn hình Thu ngân: Mở / đóng ca (/ThuNgan/CaLamViec) và Tính tiền (/ThuNgan/TinhTien/{id}).</summary>
public sealed class ThuNganPage : BasePage
{
    private static readonly By FormMoCa     = By.CssSelector("form[action*='MoCa']");
    private static readonly By NutMoCa      = By.CssSelector("form[action*='MoCa'] button.primary");
    private static readonly By ConPhaiThu   = By.CssSelector("[data-tt-con-phai-thu]");
    private static readonly By NutThuTien   = By.CssSelector("[data-tt-thu-tien]");
    private static readonly By PopupThu     = By.CssSelector("#hop-thu-tien:not([hidden])");
    private static readonly By ONhapTien    = By.CssSelector("#hop-thu-tien [data-tht-nhap]");
    private static readonly By LoiThu       = By.CssSelector("#hop-thu-tien [data-tht-loi]");
    private static readonly By TienTraLai   = By.CssSelector("#hop-thu-tien [data-tht-tra-lai]");
    private static readonly By CanThu       = By.CssSelector("#hop-thu-tien [data-tht-can-thu]");
    // Lưu ý: tbody trong popup cũng có thuộc tính data-tht-dong, nên phải ghi rõ button.
    private static readonly By NutDong      = By.CssSelector("#hop-thu-tien button[data-tht-dong]");

    public ThuNganPage(IWebDriver driver) : base(driver) { }

    public ThuNganPage MoCaLamViec()
    {
        MoDuongDan("/ThuNgan/CaLamViec");
        TieuDeTrang();
        return this;
    }

    /// <summary>Trang còn form MỞ CA (tức là tài khoản này chưa có ca đang mở).</summary>
    public bool ChuaMoCa() => driver.FindElements(FormMoCa).Count > 0;

    /// <summary>Bấm MỞ CA với ca gợi ý theo giờ và tiền đầu ca mặc định.</summary>
    public void MoCa()
    {
        var trangCu = driver.FindElement(By.TagName("html"));
        TimCoTheClick(NutMoCa).Click();
        wait.Until(_ => DaBiThay(trangCu));
        ChoHtmlSanSang();
    }

    private static readonly By OTienDauCa = By.CssSelector("form[action*='MoCa'] input[name='tienDauCa']");
    private static readonly By FormDongCa = By.CssSelector("form[action*='DongCa']");

    /// <summary>Nhập tiền quỹ đầu ca rồi bấm MỞ CA, chờ trang tải lại.</summary>
    public void MoCa(decimal tienDauCa)
    {
        NhapChu(OTienDauCa, tienDauCa.ToString("0", CultureInfo.InvariantCulture));
        MoCa();
    }

    /// <summary>
    /// Nhập tiền đầu ca SAI (VD số âm) rồi bấm MỞ CA: trình duyệt chặn gửi form (min = 0).
    /// Trả về câu nhắc của trình duyệt ở ô Tiền quỹ đầu ca ("" nếu trình duyệt không nhắc).
    /// </summary>
    public string MoCaVaDocNhacTrinhDuyet(decimal tienDauCa)
    {
        NhapChu(OTienDauCa, tienDauCa.ToString("0", CultureInfo.InvariantCulture));
        TimCoTheClick(NutMoCa).Click();
        return (Tim(OTienDauCa).GetDomProperty("validationMessage") ?? "").Trim();
    }

    /// <summary>Trang đang có form Đóng ca (tài khoản này đang có ca mở).</summary>
    public bool DangCoCaMo() => driver.FindElements(FormDongCa).Count > 0;

    /// <summary>Kiểm đếm theo mệnh giá (số tờ của từng mệnh giá), bấm Đóng ca &amp; lập biên bản; trả về câu hỏi xác nhận.</summary>
    public string DongCa(IReadOnlyDictionary<int, int> soToTheoMenhGia)
    {
        foreach (var (menhGia, soTo) in soToTheoMenhGia)
        {
            var o = By.CssSelector($"form[action*='DongCa'] input[name='so{menhGia}']");
            if (driver.FindElements(o).Count == 0)
                throw new InvalidOperationException(
                    $"Form Đóng ca không có ô name=\"so{menhGia}\" (ô đang có tên \"{Tim(By.CssSelector("form[action*='DongCa'] input[type='number']")).GetDomAttribute("name")}\"). " +
                    "Máy chủ đọc số tờ theo tên so500000, so200000…, nên số tiền kiểm đếm sẽ không được ghi nhận.");
            NhapChu(o, soTo.ToString());
        }
        return BamVaDocXacNhan(By.CssSelector("form[action*='DongCa'] button"));
    }

    public ThuNganPage MoTinhTien(int donId)
    {
        MoDuongDan($"/ThuNgan/TinhTien/{donId}");
        Tim(ConPhaiThu);
        return this;
    }

    /// <summary>
    /// Bấm THU TIỀN. Trả về "" nếu popup Thu tiền mở ra; nếu không mở được thì trả về thông báo trên màn hình
    /// (ví dụ chưa mở ca).
    /// </summary>
    public string BamThuTien()
    {
        var thongBao = ThongBaoSau(() => TimCoTheClick(NutThuTien).Click());
        if (driver.FindElements(PopupThu).Any(e => e.Displayed)) return "";
        // Trang có thể đang lưu tạm hóa đơn rồi mới mở popup: chờ thêm.
        var moRa = ChoHieuUng(d => d.FindElement(PopupThu).Displayed);
        return moRa ? "" : thongBao;
    }

    public bool PopupThuTienDangMo() => driver.FindElements(PopupThu).Any(e => e.Displayed);

    /// <summary>Số tiền còn phải thu hiện trong popup (đọc số, bỏ dấu phân cách).</summary>
    public decimal SoCanThu() => DocTien(DocChu(CanThu));

    /// <summary>Gõ số tiền khách đưa rồi Enter (thay dòng Tiền mặt đang chọn).</summary>
    public void NhapTienKhachDua(decimal soTien)
    {
        var o = TimCoTheClick(ONhapTien);
        o.Clear();
        o.SendKeys(soTien.ToString("0", CultureInfo.InvariantCulture) + Keys.Enter);
    }

    /// <summary>Dòng báo lỗi trong popup (ví dụ "Còn thiếu 50.000đ."), rỗng nếu đủ tiền.</summary>
    public string LoiTrongPopup() => (Tim(LoiThu).Text ?? "").Trim();

    public bool NutDongBiKhoa() => !Tim(NutDong).Enabled;

    public decimal SoTienTraLai() => DocTien(DocChu(TienTraLai));

    /// <summary>
    /// Bấm nút ĐÓNG bằng chuột (thu tiền, không in) đúng một lần.
    /// Trả về câu hỏi trong hộp xác nhận, hoặc null nếu bấm mà không có phản hồi nào (nút không hoạt động).
    /// </summary>
    public string? BamDong()
    {
        var nut = Tim(NutDong);
        if (!nut.Displayed || !nut.Enabled) return null;   // nút đang bị khóa (ví dụ khách đưa thiếu tiền)
        nut.Click();
        ChoHieuUng(d => CauHoiXacNhanNeuCo() != null);
        return CauHoiXacNhanNeuCo();
    }

    /// <summary>Nhấn phím tắt F9 (= IN &amp; ĐÓNG) trong popup Thu tiền; trả về câu hỏi xác nhận hoặc null.</summary>
    public string? NhanF9()
    {
        Tim(ONhapTien).SendKeys(Keys.F9);
        ChoHieuUng(d => CauHoiXacNhanNeuCo() != null);
        return CauHoiXacNhanNeuCo();
    }

    /// <summary>Gõ số tiền bớt lẻ trong popup Thu tiền.</summary>
    public void NhapBotTienLe(decimal soTien)
    {
        var o = TimCoTheClick(By.CssSelector("#hop-thu-tien [data-tht-bot]"));
        o.Clear();
        o.SendKeys(soTien.ToString("0", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Bấm hình thức thanh toán đầu tiên KHÔNG phải tiền mặt (Thẻ / chuyển khoản) với ô nhập để trống, để nó nhận phần còn thiếu.
    /// Trả về tên hình thức, hoặc null nếu nhà hàng chưa khai báo thẻ / tài khoản nào.
    /// </summary>
    public string? ChonHinhThucKhongPhaiTienMat()
    {
        var nut = driver.FindElements(By.CssSelector("#hop-thu-tien [data-tht-ht]"))
            .FirstOrDefault(e => e.Displayed && !e.Text.Contains("TIỀN MẶT", StringComparison.OrdinalIgnoreCase));
        if (nut is null) return null;
        var ten = nut.Text.Trim();
        // Bỏ dòng tiền mặt tự điền lúc mở popup để dòng thẻ nhận đủ số còn phải thu.
        foreach (var bo in driver.FindElements(By.CssSelector("#hop-thu-tien [data-tht-bo]")).Reverse()) bo.Click();
        var o = Tim(ONhapTien); o.Clear(); o.SendKeys("0");
        nut.Click();
        return ten;
    }

    /// <summary>Thông báo góc phải xuất hiện sau khi nhấn F8 (khi màn hình tự chặn, không có hộp xác nhận).</summary>
    public string NhanF8VaDocThongBao() => ThongBaoSau(() => Tim(ONhapTien).SendKeys(Keys.F8));

    /// <summary>Nhấn phím tắt F8 (= ĐÓNG) trong popup Thu tiền; trả về câu hỏi xác nhận hoặc null.</summary>
    public string? NhanF8()
    {
        Tim(ONhapTien).SendKeys(Keys.F8);
        ChoHieuUng(d => CauHoiXacNhanNeuCo() != null);
        return CauHoiXacNhanNeuCo();
    }

    private static decimal DocTien(string chu)
    {
        var so = new string(chu.Where(char.IsDigit).ToArray());
        return so.Length == 0 ? 0 : decimal.Parse(so, CultureInfo.InvariantCulture);
    }
}
