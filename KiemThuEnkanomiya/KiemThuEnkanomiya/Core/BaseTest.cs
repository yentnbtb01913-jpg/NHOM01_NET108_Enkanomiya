using System.Diagnostics;
using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Core;

/// <summary>
/// Vòng đời của MỌI ca test: [SetUp] đọc config → tạo driver → mở URL;
/// [TearDown] chụp ảnh → ghi log OK/RỚT → đóng driver.
/// File test chỉ kế thừa, KHÔNG tự tạo driver, KHÔNG có [SetUp]/[TearDown].
/// </summary>
public abstract class BaseTest
{
    // Field instance (không static): mỗi ca có driver riêng → an toàn khi chạy song song.
    protected IWebDriver driver = null!;
    protected TestConfig config = null!;
    private Stopwatch dongHo = new();

    [SetUp]
    public void BaseSetUp()
    {
        dongHo = Stopwatch.StartNew();
        driver = null!;   // NUnit dùng lại 1 đối tượng class cho các ca: xóa driver của ca trước
        ReportRun.BatDauCa();   // bắt đầu ghi quá trình chạy, ảnh, so sánh KQ của ca này
        var ten = TestContext.CurrentContext.Test.Name;
        try
        {
            Log.Info($"BẮT ĐẦU: {ten}");
            config = ConfigReader.Load();
            driver = DriverFactory.Create(config);
            driver.Navigate().GoToUrl(config.BaseUrl);
            TestContext.Out.WriteLine($"Browser={config.Browser}; Headless={config.Headless}; URL={config.BaseUrl}");
        }
        catch (Exception ex)
        {
            dongHo.Stop();
            Log.Error($"SETUP LỖI: {ten}: {ex.Message}");
            // SetUp lỗi thì NUnit có thể không gọi TearDown: vẫn ghi kết quả thật vào báo cáo.
            ReportRun.Record(dongHo.Elapsed.TotalSeconds, null, "Failed", "SetUp: " + ex.Message);
            DongTrinhDuyet();
            throw;
        }
    }

    [TearDown]
    public void BaseTearDown()
    {
        string? anh = null;
        try
        {
            // Phần chụp ảnh nằm trong try: chụp lỗi cũng KHÔNG được chặn việc đóng trình duyệt.
            if (driver is not null) anh = ScreenshotHelper.Capture(driver);
        }
        catch (Exception ex)
        {
            TestContext.Out.WriteLine("Không chụp được ảnh: " + ex.Message);
        }
        finally
        {
            DongTrinhDuyet();
            dongHo.Stop();

            var ketQua = TestContext.CurrentContext.Result;
            var ten = TestContext.CurrentContext.Test.Name;
            if (ketQua.Outcome.Status == TestStatus.Failed)
                Log.Error($"RỚT: {ten}: {ketQua.Message}");
            else
                Log.Info($"OK ({ketQua.Outcome.Status}): {ten} — {dongHo.Elapsed.TotalSeconds:0.0}s");

            ReportRun.Record(dongHo.Elapsed.TotalSeconds, anh);
        }
    }

    /// <summary>Ghi một bước thao tác vào nhật ký và quá trình chạy của ca.</summary>
    protected static void Buoc(string moTa) => Log.Buoc(moTa);

    /// <summary>Ghi bước + chụp ảnh màn hình ngay lúc đó (ảnh "lúc test đang chạy", nhúng vào báo cáo).</summary>
    protected void ChupBuoc(string moTa)
    {
        Log.Buoc(moTa);
        try { ScreenshotHelper.Capture(driver, moTa); }
        catch (Exception ex) { Log.Error("Không chụp được ảnh bước: " + ex.Message); }
    }

    private void DongTrinhDuyet()
    {
        if (driver is null) return;
        try { driver.Quit(); }
        catch (Exception ex) { TestContext.Out.WriteLine("Quit: " + ex.Message); }
        try { driver.Dispose(); }
        catch (Exception ex) { TestContext.Out.WriteLine("Dispose: " + ex.Message); }
    }

    // ===================== Hàm nghiệp vụ dùng chung cho các file Wxx =====================

    protected const string EmailKiemThu = "kiemthu@enkanomiya.vn";
    /// <summary>Định dạng số tiền giống câu thông báo của web (110,000).</summary>
    protected static readonly System.Globalization.CultureInfo SoKhongDau = System.Globalization.CultureInfo.InvariantCulture;

    /// <summary>Tên và số điện thoại khách kiểm thử, khác nhau mỗi lần chạy.</summary>
    private static int demSdt = Random.Shared.Next(100);

    /// <summary>
    /// Tên và SĐT riêng cho mỗi lần gọi. SĐT = 09 + ngày giờ phút (ddHHmm) + số đếm 2 chữ số:
    /// các test chạy song song trong cùng một giây vẫn không bị trùng số.
    /// </summary>
    protected static (string Ten, string Sdt) KhachKiemThu(string ma)
    {
        var luc = DateTime.Now;
        var dem = Interlocked.Increment(ref demSdt) % 100;
        return ($"[KT] Khách {ma} {luc:HHmmss}", "09" + luc.ToString("ddHHmm") + dem.ToString("00"));
    }

    /// <summary>Đăng xuất phiên cũ (xóa cookie) rồi đăng nhập bằng tài khoản của vai trò.</summary>
    protected TaiKhoan DangNhapVaiTro(string vaiTro)
    {
        var tk = DuLieuTest.TaiKhoanCua(vaiTro);
        var trang = new DangNhapPage(driver);
        trang.XoaPhienDangNhap();
        trang.DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);
        Buoc($"Đăng nhập '{tk.TenDangNhap}' ({vaiTro})");
        return tk;
    }

    protected static DatChoSql DocDatCho(string sdt) =>
        CoSoDuLieu.DocDatChoTheoSdt(sdt) ?? throw new AssertionException($"SQL: không thấy phiếu đặt chỗ của SĐT {sdt}.");

    /// <summary>Khách đặt bàn trên website (chưa đăng nhập) và kiểm tra thông báo, phiếu trong SQL.</summary>
    protected DatChoSql KhachDatBan(string tenKhach, string sdt, DateTime gioDen, string buoc, string maTest = "W00")
    {
        XoaPhien();
        var khach = new KhachDatChoPage(driver).Mo();
        var truoc = khach.DuongDanHienTai();
        Buoc($"{buoc}: Khách đặt bàn trên website: {tenKhach}, {sdt}, 2 người, {gioDen:HH:mm dd/MM}");
        khach.DatBan(tenKhach, EmailKiemThu, sdt, gioDen, 2, $"[KT] Kiểm thử tự động {maTest}");
        var thongBao = khach.ThongBaoMayChu();
        ChupBuoc($"{buoc}: Khách gửi yêu cầu đặt bàn");
        KiemTra.ThongBaoVaHanhDong("Đã nhận yêu cầu đặt bàn. Lễ tân sẽ liên hệ xác nhận trong thời gian sớm nhất.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, khach.DuongDanHienTai()));
        var dat = DocDatCho(sdt);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Chờ xếp bàn"), "SQL: phiếu mới phải ở trạng thái Chờ xếp bàn.");
            Assert.That(dat.NguonDat, Is.EqualTo("Web"), "SQL: phiếu đặt từ website phải có nguồn Web.");
        });
        ReportRun.GhiKiemChung($"DatChos #{dat.Id}: {dat.TrangThai}, nguồn {dat.NguonDat}, khách {dat.TenKhach}, giờ đến {dat.GioDen:HH:mm dd/MM}");
        return dat;
    }

    protected void XoaPhien() => new DangNhapPage(driver).XoaPhienDangNhap();

    /// <summary>Đăng nhập Thu ngân; nếu tài khoản chưa có ca đang mở thì mở ca (kiểm tra thông báo).</summary>
    protected ThuNganPage ThuNganCoCa(string vaiTro, string buoc)
    {
        var tk = DangNhapVaiTro(vaiTro);
        var thuNgan = new ThuNganPage(driver);
        if (CoSoDuLieu.CoCaDangMo(tk.TenDangNhap)) return thuNgan;
        thuNgan.MoCaLamViec();
        var truoc = thuNgan.DuongDanHienTai();
        Buoc($"{buoc}: '{tk.TenDangNhap}' chưa có ca, bấm MỞ CA");
        thuNgan.MoCa();
        KiemTra.ThongBaoVaHanhDong("Đã mở ca làm việc.", HanhDong.OLai(truoc),
            thuNgan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai()));
        Assert.That(CoSoDuLieu.CoCaDangMo(tk.TenDangNhap), Is.True, "SQL: mở ca nhưng CaLamViecs không có ca đang mở.");
        return thuNgan;
    }

    /// <summary>Phục vụ lập order 1 món (Cất, chưa gửi bếp) rồi yêu cầu thanh toán; trả về mã order.</summary>
    protected int TaoOrderChoThanhToan(string buoc)
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"{buoc}: Phục vụ lập order {tenBan}, món {tenMon}, bấm Cất. Hỏi: \"{order.BamCat()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        Buoc($"{buoc}: Phục vụ yêu cầu thanh toán order #{donId}. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
        order.DongYVaChoTaiTrang();
        Assert.That(CoSoDuLieu.DocDonHang(donId)!.TrangThai, Is.EqualTo("Chờ thanh toán"), $"{buoc}: order chưa Chờ thanh toán.");
        return donId;
    }

    /// <summary>Dọn dữ liệu: Thu ngân thu đủ tiền để đóng order (trả bàn). Lỗi khi dọn chỉ ghi nhật ký.</summary>
    protected void ThuTienDonDep(int donId)
    {
        try
        {
            var thuNgan = ThuNganCoCa("ThuNgan", "Dọn dữ liệu");
            thuNgan.MoTinhTien(donId);
            if (thuNgan.BamThuTien().Length > 0) return;
            thuNgan.NhapTienKhachDua(thuNgan.SoCanThu());
            DongHoaDonBangF8(thuNgan, donId);
        }
        catch (Exception ex)
        {
            Log.Info($"[CANH BAO] Không dọn được order #{donId}: {ex.Message}");
        }
    }

    /// <summary>
    /// Dọn dữ liệu: order do ca test mở (đang phục vụ) được Phục vụ yêu cầu thanh toán rồi Thu ngân thu đủ tiền,
    /// để trả bàn cho các ca sau. Lỗi khi dọn chỉ ghi nhật ký.
    /// </summary>
    protected void DongOrderDonDep(int donId)
    {
        try
        {
            if (CoSoDuLieu.DocDonHang(donId)?.TrangThai == "Đang phục vụ")
            {
                DangNhapVaiTro("PhucVu");
                var order = new PhucVuPage(driver).MoOrder(donId);
                Buoc($"Dọn dữ liệu: Phục vụ yêu cầu thanh toán order #{donId}. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
                order.DongYVaChoTaiTrang();
            }
            ThuTienDonDep(donId);
        }
        catch (Exception ex)
        {
            Log.Info($"[CANH BAO] Không dọn được order #{donId}: {ex.Message}");
        }
    }

    /// <summary>Dọn dữ liệu: nhấn F8 trong popup Thu tiền để đóng hóa đơn (trả bàn).</summary>
    protected static void DongHoaDonBangF8(ThuNganPage thuNgan, int donId)
    {
        var hoi = thuNgan.NhanF8();
        if (hoi is null) { Log.Info($"[CANH BAO] Dọn dữ liệu: nhấn F8 không có hộp xác nhận, order #{donId} chưa đóng."); return; }
        Buoc($"Dọn dữ liệu: nhấn F8 thu đủ tiền order #{donId}. Hỏi: \"{hoi}\"");
        thuNgan.DongYVaChoTaiTrang();
    }

    /// <summary>Dọn dữ liệu: Bếp báo còn món đã báo hết trong ca test. Lỗi khi dọn chỉ ghi nhật ký.</summary>
    protected void TraLaiMon(int monId, string tenMon)
    {
        try
        {
            if (!CoSoDuLieu.MonDangHet(monId)) return;
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            Buoc($"Dọn dữ liệu: Bếp báo còn món {tenMon}. Hỏi: \"{bep.BamBaoHetHoacCon(monId, false)}\"");
            bep.DongYVaChoTaiTrang();
        }
        catch (Exception ex)
        {
            Log.Info($"[CANH BAO] Không báo còn được món #{monId} {tenMon}: {ex.Message}");
        }
    }
}
