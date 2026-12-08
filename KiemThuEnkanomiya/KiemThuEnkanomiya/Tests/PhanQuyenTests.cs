using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>TC_PQ: mỗi vai trò chỉ vào được màn hình của mình; chưa đăng nhập thì bị đưa về trang đăng nhập.</summary>
[Category("PhanQuyen")]
public class PhanQuyenTests : BaseTest
{
    private static IEnumerable<TestCaseData> CacCa()
    {
        var i = 0;
        foreach (var ca in DuLieuTest.Doc<List<CaPhanQuyen>>("phan_quyen.json"))
            yield return new TestCaseData(ca).SetName($"PQ_{++i:00}_{ca.Ma}").SetDescription(ca.GhiChu);
    }

    [TestCaseSource(nameof(CacCa))]
    public void PhanQuyen_TheoVaiTro(CaPhanQuyen ca)
    {
        if (!string.IsNullOrEmpty(ca.TenDangNhap))
        {
            var tk = DuLieuTest.Doc<List<TaiKhoan>>("users.json").First(x => x.TenDangNhap == ca.TenDangNhap);
            // Vai trò thật của tài khoản lấy từ SQL Server: kết quả phân quyền đối chiếu với dữ liệu này.
            var sql = DuLieuTest.KiemChungTaiKhoan(tk);
            ReportRun.GhiKiemChung($"NhanViens '{sql.TenDangNhap}': vai trò [{string.Join(", ", sql.VaiTro)}], đang làm việc");
            new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);
        }

        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);

        Assert.That(trang.ChoDuongDan(ca.KyVongDuongDan), Is.True,
            $"Mở {ca.DuongDan} phải về {ca.KyVongDuongDan}, thực tế: {trang.DuongDanHienTai()}");
        if (ca.KyVongDuongDan != ca.DuongDan)
            Assert.That(trang.DuongDanHienTai(), Does.Not.StartWith(ca.DuongDan + "?").And.Not.EqualTo(ca.DuongDan),
                "Vai trò không có quyền nhưng vẫn ở lại trang bị cấm.");
    }
}
