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

    /// <summary>Bấm món đầu tiên còn bán (bấm <paramref name="soLan"/> lần = gọi số lượng đó), trả về tên món (thuộc tính data-phuc-vu-ten).</summary>
    public string ChonMonDauTien(int soLan = 1)
    {
        var mon = TimCoTheClick(MonCoTheChon);
        var ten = mon.GetDomAttribute("data-phuc-vu-ten") ?? "";
        for (var i = 0; i < soLan; i++) TimCoTheClick(MonCoTheChon).Click();
        return ten.Trim();
    }

    // Các test chạy song song (tối đa 3 luồng) cùng thấy một danh sách bàn trống: nếu cùng chọn một bàn
    // thì 2 order / 2 phiếu đặt chỗ tranh 1 bàn. Bàn nào đã được một ca chọn thì giữ chỗ 3 phút cho ca đó.
    private static readonly Dictionary<string, DateTime> BanDangGiu = new();
    private static readonly TimeSpan ThoiGianGiuBan = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Giữ chỗ bàn (theo mã bàn) cho ca đang chạy. Trả về false nếu bàn đang được ca khác giữ.
    /// Dùng chung cho Phục vụ chọn bàn và Lễ tân xếp bàn (CoSoDuLieu.BanTrong).
    /// </summary>
    public static bool ThuGiuBan(string maBan)
    {
        lock (BanDangGiu)
        {
            var bayGio = DateTime.Now;
            foreach (var cu in BanDangGiu.Where(x => bayGio - x.Value > ThoiGianGiuBan).Select(x => x.Key).ToList())
                BanDangGiu.Remove(cu);
            if (BanDangGiu.ContainsKey(maBan)) return false;
            BanDangGiu[maBan] = bayGio;
            return true;
        }
    }

    /// <summary>
    /// Mở popup hình thức, chọn bàn trống đầu tiên chưa bị ca khác giữ, nhập số khách, bấm lưu. Trả về tên bàn.
    /// </summary>
    public string ChonBanTrongDauTien(int soKhach)
    {
        ClickChoDenKhi(NutHinhThuc, d => d.FindElement(ChonBan).Displayed);
        var chon = new SelectElement(TimCoTheClick(ChonBan));
        var cacBan = chon.Options.Where(o => o.Enabled && !string.IsNullOrEmpty(o.GetDomAttribute("value")))
                     .Select(o => (Ma: o.GetDomAttribute("value")!, Ten: o.Text.Trim())).ToList();
        if (cacBan.Count == 0) throw new InvalidOperationException("Không còn bàn trống nào để tạo order.");
        var ban = cacBan.FirstOrDefault(b => ThuGiuBan(b.Ma));
        if (ban.Ma is null) ban = cacBan[0];   // mọi bàn trống đều đang được giữ: đành dùng bàn đầu
        var tenBan = ban.Ten;
        chon.SelectByValue(ban.Ma);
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

    /// <summary>
    /// Bấm "Cất" khi dữ liệu order chưa đủ (chưa chọn món / chưa chọn bàn): màn hình tự báo lỗi, không hỏi xác nhận.
    /// Trả về thông báo góc phải xuất hiện sau khi bấm.
    /// </summary>
    public string BamCatVaDocThongBao() => ThongBaoSau(() => TimCoTheClick(By.CssSelector("[data-phuc-vu-luu='cat']")).Click());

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

    /// <summary>
    /// Mở menu ⋮ của dòng món, bấm Hủy món, chọn lý do rồi bấm nút Hủy món trong khung; trả về câu hỏi xác nhận.
    /// </summary>
    public string HuyMon(int dongId, string lyDo)
    {
        var nut = By.CssSelector($"button[data-toggle='huy-mon-{dongId}']");
        var khung = By.CssSelector($"#huy-mon-{dongId}");
        var menu = Tim(nut).FindElement(By.XPath("./ancestor::details[1]/summary"));
        menu.Click();
        ClickChoDenKhi(nut, d => d.FindElement(khung).Displayed);
        new SelectElement(Tim(By.CssSelector($"#huy-mon-{dongId} select[name='lyDo']"))).SelectByText(lyDo);
        return BamVaDocXacNhan(By.CssSelector($"#huy-mon-{dongId} button[type=submit]"));
    }

    /// <summary>
    /// Kiểm đồ một dòng món trên màn order: mở menu ⋮ › Kiểm đồ, nhập số lượng khách trả lại, bấm Cất (trang tải lại).
    /// </summary>
    public void KiemDoDong(int dongId, int soLuongTraLai)
    {
        var nut = By.CssSelector($"button[data-toggle='kiem-do-{dongId}']");
        Tim(nut).FindElement(By.XPath("./ancestor::details[1]/summary")).Click();
        ClickChoDenKhi(nut, d => d.FindElement(By.Id($"kiem-do-{dongId}")).Displayed);
        NhapChu(By.CssSelector($"#kiem-do-{dongId} input[name='soLuongTraLai']"), soLuongTraLai.ToString());
        var trangCu = driver.FindElement(By.TagName("html"));
        TimCoTheClick(By.CssSelector($"#kiem-do-{dongId} button[type=submit]")).Click();
        wait.Until(_ => DaBiThay(trangCu));
        ChoHtmlSanSang();
    }

    /// <summary>
    /// Kiểm đồ từ danh sách Order (/PhucVu): bấm nút Kiểm đồ trên thẻ order, nhập số lượng khách trả lại của một dòng món,
    /// bấm Cất; trả về câu hỏi xác nhận.
    /// </summary>
    public string KiemDoTuDanhSach(int donId, int dongId, int soLuongTraLai)
    {
        MoDuongDan("/PhucVu");
        ClickChoDenKhi(By.CssSelector($".pv-the[data-pv-don='{donId}'] [data-pv-kiem-do]"),
            d => d.FindElement(By.CssSelector("#pv-popup-kiem-do:not([hidden])")).Displayed);
        NhapChu(By.CssSelector($"#pv-popup-kiem-do input[name='traLai[{dongId}]']"), soLuongTraLai.ToString());
        return BamVaDocXacNhan(By.CssSelector("#pv-popup-kiem-do button[type=submit]"));
    }

    private static By NutHuyOrder(int donId) => By.CssSelector($"button.pv-nut-huy[data-toggle='huy-order-{donId}']");

    /// <summary>Nút Hủy bỏ (hủy cả Order): (bị khóa, chữ gợi ý khi rê chuột = lý do không được hủy).</summary>
    public (bool BiKhoa, string GoiY) TrangThaiNutHuyOrder(int donId)
    {
        var nut = Tim(NutHuyOrder(donId));
        return (nut.GetDomAttribute("disabled") != null, (nut.GetDomAttribute("title") ?? "").Trim());
    }

    /// <summary>Bấm Hủy bỏ, chọn lý do, bấm Hủy Order; trả về câu hỏi xác nhận.</summary>
    public string HuyOrder(int donId, string lyDo)
    {
        ClickChoDenKhi(NutHuyOrder(donId), d => d.FindElement(By.Id($"huy-order-{donId}")).Displayed);
        new SelectElement(Tim(By.CssSelector($"#huy-order-{donId} select[name='lyDo']"))).SelectByText(lyDo);
        return BamVaDocXacNhan(By.CssSelector($"#huy-order-{donId} button[type=submit]"));
    }

    // ===================== Màn hình Trả món (/PhucVu/TraMon) =====================

    public PhucVuPage MoTraMon()
    {
        MoDuongDan("/PhucVu/TraMon");
        TieuDeTrang();
        return this;
    }

    /// <summary>Màn hình Trả món có dòng món này hay không (chỉ món Bếp đã xong mới hiện).</summary>
    public bool CoDongTraMon(int dongId) =>
        driver.FindElements(By.CssSelector($"form.pv-tm-form input[name='dongId'][value='{dongId}']")).Count > 0;

    /// <summary>Bấm Trả món cho một dòng món đã xong; trả về câu hỏi xác nhận.</summary>
    public string BamTraMon(int dongId) =>
        BamVaDocXacNhan(By.CssSelector($"form.pv-tm-form:has(input[name='dongId'][value='{dongId}']) button.pv-tm-tra"));
}
