using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;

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
        var tk = DuLieuTest.TaiKhoanCua("QuanLy");
        new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);

        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);
        Assert.That(trang.ChoDuongDan(ca.DuongDan), Is.True, $"Không ở lại {ca.DuongDan}, thực tế: {trang.DuongDanHienTai()}");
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
        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);
        Assert.That(trang.ChoDuongDan(ca.DuongDan), Is.True, $"Không ở lại {ca.DuongDan}, thực tế: {trang.DuongDanHienTai()}");
        Assert.That(trang.TieuDeTrang(), Does.StartWith(ca.TieuDe), "Tiêu đề tab không đúng (có thể trang lỗi).");
    }
}
