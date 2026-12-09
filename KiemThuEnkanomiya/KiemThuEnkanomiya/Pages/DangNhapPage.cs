using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>Trang /TaiKhoan/DangNhap của Enkanomiya.</summary>
public sealed class DangNhapPage : BasePage
{
    private static readonly By OTenDangNhap = By.Id("ten-dang-nhap");
    private static readonly By OMatKhau     = By.Id("mat-khau");
    private static readonly By NutDangNhap  = By.CssSelector("button.enka-nut-dang-nhap-chinh");
    private static readonly By VungLoi      = By.CssSelector(".login-error");

    public DangNhapPage(IWebDriver driver) : base(driver) { }

    public DangNhapPage Mo()
    {
        MoDuongDan("/TaiKhoan/DangNhap");
        Tim(OTenDangNhap);
        return this;
    }

    public bool DaHienThi() => ChoHieuUng(d => d.FindElement(NutDangNhap).Displayed);

    /// <summary>Nhập tài khoản, mật khẩu (chuỗi rỗng = bỏ trống ô) rồi bấm ĐĂNG NHẬP.</summary>
    public void DangNhap(string tenDangNhap, string matKhau)
    {
        NhapThongTin(tenDangNhap, matKhau);
        BamDangNhap();
    }

    /// <summary>Chỉ nhập tài khoản, mật khẩu (chưa bấm), để chụp ảnh bước trước khi gửi.</summary>
    public void NhapThongTin(string tenDangNhap, string matKhau)
    {
        NhapChu(OTenDangNhap, tenDangNhap);
        NhapChu(OMatKhau, matKhau);
    }

    /// <summary>Bấm nút ĐĂNG NHẬP.</summary>
    public void BamDangNhap() => TimCoTheClick(NutDangNhap).Click();

    /// <summary>Mở trang đăng nhập, đăng nhập và chờ rời khỏi trang đăng nhập (dùng làm bước chuẩn bị).</summary>
    public void DangNhapThanhCong(string tenDangNhap, string matKhau)
    {
        Mo();
        DangNhap(tenDangNhap, matKhau);
        // Chờ 1 trong 2: rời trang đăng nhập (thành công) hoặc web báo lỗi (sai mật khẩu, tài khoản ngừng làm việc…).
        var loi = wait.Until(d =>
        {
            if (!new Uri(d.Url).AbsolutePath.StartsWith("/TaiKhoan/DangNhap", StringComparison.OrdinalIgnoreCase)) return "";
            var vung = d.FindElements(VungLoi);
            var chu = vung.Count > 0 ? vung[0].Text.Trim() : "";
            return chu.Length > 0 ? chu : null;
        })!;
        if (loi.Length > 0)
            throw new InvalidOperationException(
                $"Bước chuẩn bị: đăng nhập '{tenDangNhap}' không thành công. Web báo: \"{loi}\". " +
                "Kiểm tra mật khẩu của tài khoản này trong database kiểm thử có còn khớp Data/users.json không.");
    }

    /// <summary>Thông báo lỗi của server (vùng .login-error), chờ tới khi có chữ.</summary>
    public string ThongBaoLoi() => wait.Until(d =>
    {
        var chu = d.FindElement(VungLoi).Text.Trim();
        return chu.Length > 0 ? chu : null;
    })!;

    /// <summary>Thông báo kiểm tra của trình duyệt cho ô bị bỏ trống (thuộc tính required).</summary>
    public string ThongBaoTrinhDuyet(string oTrong)
    {
        var o = Tim(oTrong == "ten" ? OTenDangNhap : OMatKhau);
        return (o.GetDomProperty("validationMessage") ?? "").Trim();
    }
}
