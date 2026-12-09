using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>TC_QL: các trang chính của Quản lý mở được, không lỗi, không bị đá ra trang khác.</summary>
[Category("QuanLy")]
public class TrangQuanLyTests : BaseTest
{
    private static IEnumerable<TestCaseData> CacTrang()
    {
        var i = 0;
        foreach (var ca in DuLieuTest.Doc<List<CaMoTrang>>("trang_quan_ly.json"))
            yield return new TestCaseData(ca).SetName($"QL_{++i:00}_{ca.Ma}").SetDescription(ca.GhiChu);
    }

    [TestCaseSource(nameof(CacTrang))]
    public void QuanLy_MoTrang(CaMoTrang ca)
    {
        ReportRun.GanWorkflow(ca.Luong.Split('-')[0], ca.Luong);
        var tk = DuLieuTest.TaiKhoanCua("QuanLy");
        Buoc("Đăng nhập Quản lý");
        new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);
        new TrangNoiBoPage(driver).ThongBaoMayChu();   // bỏ qua toast đăng nhập của trang chủ

        Buoc($"Mở {ca.DuongDan} ({ca.GhiChu})");
        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);
        trang.ChoDuongDan(ca.DuongDan);
        ChupBuoc($"Trang {ca.TieuDe} đã mở");
        KiemTra.ThongBaoVaHanhDong("", HanhDong.OLai(ca.DuongDan),
            trang.ThongBaoMayChu(), HanhDong.TuDuongDan(ca.DuongDan, trang.DuongDanHienTai(), ca.DuongDan));
        Assert.That(trang.TieuDeTrang(), Does.StartWith(ca.TieuDe), "Tiêu đề tab không đúng (có thể trang lỗi).");
    }
}

/// <summary>TC_KH: website khách hàng mở được khi chưa đăng nhập.</summary>
[Category("WebsiteKhach")]
public class TrangKhachTests : BaseTest
{
    private static IEnumerable<TestCaseData> CacTrang()
    {
        var i = 0;
        foreach (var ca in DuLieuTest.Doc<List<CaMoTrang>>("trang_khach.json"))
            yield return new TestCaseData(ca).SetName($"KH_{++i:00}_{ca.Ma}").SetDescription(ca.GhiChu);
    }

    [TestCaseSource(nameof(CacTrang))]
    public void Khach_MoTrang(CaMoTrang ca)
    {
        ReportRun.GanWorkflow(ca.Luong.Split('-')[0], ca.Luong, ca.Luong.StartsWith("W02") ? "UC03" : "UC01, UC02");
        Buoc($"Khách (chưa đăng nhập) mở {ca.DuongDan}");
        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);
        trang.ChoDuongDan(ca.DuongDan);
        ChupBuoc($"Trang {ca.TieuDe} của khách");
        KiemTra.ThongBaoVaHanhDong("", HanhDong.OLai(ca.DuongDan),
            trang.ThongBaoMayChu(), HanhDong.TuDuongDan(ca.DuongDan, trang.DuongDanHienTai(), ca.DuongDan));
        Assert.That(trang.TieuDeTrang(), Does.StartWith(ca.TieuDe), "Tiêu đề tab không đúng (có thể trang lỗi).");
    }
}
