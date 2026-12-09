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
        ReportRun.GanWorkflow(ca.Luong.Split('-')[0], ca.Luong, "UC04");
        if (!string.IsNullOrEmpty(ca.TenDangNhap))
        {
            var tk = DuLieuTest.Doc<List<TaiKhoan>>("users.json").First(x => x.TenDangNhap == ca.TenDangNhap);
            // Vai trò thật của tài khoản lấy từ SQL Server: kết quả phân quyền đối chiếu với dữ liệu này.
            var sql = DuLieuTest.KiemChungTaiKhoan(tk);
            ReportRun.GhiKiemChung($"NhanViens '{sql.TenDangNhap}': vai trò [{string.Join(", ", sql.VaiTro)}], đang làm việc");
            Buoc($"Đăng nhập '{tk.TenDangNhap}'");
            new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);
            new TrangNoiBoPage(driver).ThongBaoMayChu();   // chờ toast "Đăng nhập thành công" của trang chủ qua đi
        }

        Buoc($"Mở {ca.DuongDan} ({ca.GhiChu})");
        var trang = new TrangNoiBoPage(driver).Mo(ca.DuongDan);
        trang.ChoDuongDan(ca.KyVongDuongDan);
        ChupBuoc($"Sau khi mở {ca.DuongDan}");

        // Thông báo mong đợi: bị chặn (đã đăng nhập) → "không có quyền"; chưa đăng nhập hoặc được phép → không có thông báo.
        var biChan = ca.KyVongDuongDan != ca.DuongDan;
        var mongDoiThongBao = biChan && !string.IsNullOrEmpty(ca.TenDangNhap)
            ? "Tài khoản của bạn không có quyền truy cập chức năng này." : "";
        var mongDoiHanhDong = biChan ? HanhDong.ChuyenToi(ca.KyVongDuongDan) : HanhDong.OLai(ca.DuongDan);
        KiemTra.ThongBaoVaHanhDong(mongDoiThongBao, mongDoiHanhDong,
            trang.ThongBaoMayChu(), HanhDong.TuDuongDan(ca.DuongDan, trang.DuongDanHienTai(), ca.KyVongDuongDan));
    }
}
