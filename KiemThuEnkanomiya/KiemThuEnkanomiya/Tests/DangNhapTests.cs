using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>TC_DN: đăng nhập 6 vai trò, đăng nhập lỗi, đăng xuất.</summary>
[Category("DangNhap")]
public class DangNhapTests : BaseTest
{
    // BẮT BUỘC static: NUnit gọi hàm này lúc dò test, trước khi tạo đối tượng của class.
    private static IEnumerable<TestCaseData> CacTaiKhoan()
    {
        var i = 0;
        foreach (var tk in DuLieuTest.Doc<List<TaiKhoan>>("users.json"))
            yield return new TestCaseData(tk)
                .SetName($"DN_{++i:00}_ThanhCong_{tk.TenDangNhap}")
                .SetDescription($"Đăng nhập vai trò {tk.VaiTro}, về {tk.TrangChu}");
    }

    private static IEnumerable<TestCaseData> CacCaLoi()
    {
        var i = DuLieuTest.Doc<List<TaiKhoan>>("users.json").Count;
        foreach (var ca in DuLieuTest.Doc<List<CaDangNhapLoi>>("dang_nhap_loi.json"))
            yield return new TestCaseData(ca)
                .SetName($"DN_{++i:00}_Loi_{ca.Ma}")
                .SetDescription(ca.GhiChu);
    }

    [TestCaseSource(nameof(CacTaiKhoan))]
    public void DangNhap_ThanhCong(TaiKhoan tk)
    {
        // Trước khi đăng nhập: tài khoản phải có thật trong SQL Server, đang làm việc, đúng vai trò.
        var sql = DuLieuTest.KiemChungTaiKhoan(tk);
        ReportRun.GhiKiemChung($"NhanViens '{sql.TenDangNhap}' ({sql.HoTen}): vai trò [{string.Join(", ", sql.VaiTro)}], đang làm việc");

        var trang = new DangNhapPage(driver).Mo();
        trang.DangNhap(tk.TenDangNhap, tk.MatKhau);

        Assert.That(trang.ChoDuongDan(tk.TrangChu), Is.True,
            $"Đăng nhập {tk.TenDangNhap} phải về {tk.TrangChu}, thực tế: {trang.DuongDanHienTai()}");
        Assert.That(trang.TieuDeTrang(), Does.StartWith(tk.TieuDe), "Tiêu đề tab không đúng trang chủ của vai trò.");
    }

    [TestCaseSource(nameof(CacCaLoi))]
    public void DangNhap_Loi(CaDangNhapLoi ca)
    {
        var trang = new DangNhapPage(driver).Mo();
        trang.DangNhap(ca.TenDangNhap, ca.MatKhau);

        if (string.IsNullOrEmpty(ca.OTrong))
        {
            // Lỗi do server trả về: kiểm ĐÚNG nội dung thông báo, không chỉ "không vào được".
            Assert.That(trang.ThongBaoLoi(), Is.EqualTo(ca.ThongBao));
        }
        else
        {
            // Bỏ trống ô: trình duyệt chặn gửi form và hiện nhắc nhở ở đúng ô đó.
            Assert.That(trang.ThongBaoTrinhDuyet(ca.OTrong), Is.Not.Empty,
                $"Ô '{ca.OTrong}' bỏ trống phải bị trình duyệt nhắc nhập.");
        }
        Assert.That(trang.DuongDanHienTai(), Does.StartWith("/TaiKhoan/DangNhap"), "Đăng nhập lỗi không được rời trang đăng nhập.");
    }

    /// <summary>
    /// Luồng Nghịch W03-N4: tài khoản đã Ngừng làm việc không đăng nhập được.
    /// Tài khoản lấy TRỰC TIẾP từ SQL Server (không viết cứng): database chưa có thì bỏ qua ca, ghi rõ lý do.
    /// </summary>
    [Test]
    public void DN_12_Loi_TaiKhoanNgungLamViec_LayTuSql()
    {
        var ten = CoSoDuLieu.TaiKhoanNgungLamViec();
        if (string.IsNullOrEmpty(ten))
            Assert.Ignore("Database kiểm thử chưa có tài khoản Ngừng làm việc (NhanViens.DangLamViec = 0).");
        ReportRun.GhiKiemChung($"NhanViens '{ten}': DangLamViec = 0 (lấy từ SQL Server)");

        var trang = new DangNhapPage(driver).Mo();
        trang.DangNhap(ten!, "Demo@123456");

        Assert.That(trang.ThongBaoLoi(), Is.EqualTo("Tên đăng nhập hoặc mật khẩu không đúng."),
            "Tài khoản Ngừng làm việc phải nhận thông báo chung, không lộ lý do.");
        Assert.That(trang.DuongDanHienTai(), Does.StartWith("/TaiKhoan/DangNhap"), "Tài khoản Ngừng làm việc không được rời trang đăng nhập.");
    }

    [Test]
    public void DN_11_DangXuat_QuayVeTrangDangNhap()
    {
        var tk = DuLieuTest.TaiKhoanCua("QuanLy");
        new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);

        var trangNoiBo = new TrangNoiBoPage(driver);
        trangNoiBo.DangXuat();
        Assert.That(new DangNhapPage(driver).DaHienThi(), Is.True, "Sau khi đăng xuất phải thấy form đăng nhập.");

        // Phiên đã hết thật: vào lại trang quản lý thì bị đưa về đăng nhập.
        trangNoiBo.Mo(tk.TrangChu);
        Assert.That(trangNoiBo.ChoDuongDan("/TaiKhoan/DangNhap"), Is.True, "Đăng xuất rồi vẫn vào được trang quản lý.");
    }
}
