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

    private const string DuongDanDangNhap = "/TaiKhoan/DangNhap";
    private const string LoiDangNhap = "Tên đăng nhập hoặc mật khẩu không đúng.";

    [TestCaseSource(nameof(CacTaiKhoan))]
    [Workflow("W03", "W03-T", "UC04, UC05")]
    public void DangNhap_ThanhCong(TaiKhoan tk)
    {
        // Trước khi đăng nhập: tài khoản phải có thật trong SQL Server, đang làm việc, đúng vai trò.
        var sql = DuLieuTest.KiemChungTaiKhoan(tk);
        ReportRun.GhiKiemChung($"NhanViens '{sql.TenDangNhap}' ({sql.HoTen}): vai trò [{string.Join(", ", sql.VaiTro)}], đang làm việc");

        var trang = new DangNhapPage(driver).Mo();
        Buoc($"Nhập tài khoản '{tk.TenDangNhap}' và mật khẩu");
        trang.NhapThongTin(tk.TenDangNhap, tk.MatKhau);
        ChupBuoc("Đã nhập tài khoản, chuẩn bị bấm ĐĂNG NHẬP");
        trang.BamDangNhap();
        trang.ChoDuongDan(tk.TrangChu);

        KiemTra.ThongBaoVaHanhDong(
            "Đăng nhập thành công. Chào mừng đến với Enkanomiya.", HanhDong.ChuyenToi(tk.TrangChu),
            trang.ThongBaoMayChu(), HanhDong.TuDuongDan(DuongDanDangNhap, trang.DuongDanHienTai(), tk.TrangChu));
        Assert.That(trang.TieuDeTrang(), Does.StartWith(tk.TieuDe), "Tiêu đề tab không đúng trang chủ của vai trò.");
    }

    [TestCaseSource(nameof(CacCaLoi))]
    public void DangNhap_Loi(CaDangNhapLoi ca)
    {
        ReportRun.GanWorkflow("W03", ca.Luong, "UC04");
        var trang = new DangNhapPage(driver).Mo();
        Buoc($"Nhập tài khoản '{ca.TenDangNhap}', mật khẩu '{(ca.MatKhau.Length == 0 ? "(trống)" : "***")}' ({ca.GhiChu})");
        trang.NhapThongTin(ca.TenDangNhap, ca.MatKhau);
        trang.BamDangNhap();
        ChupBuoc("Sau khi bấm ĐĂNG NHẬP");

        if (string.IsNullOrEmpty(ca.OTrong))
        {
            // Lỗi do server trả về: so ĐÚNG câu thông báo VÀ hành động (ở lại trang đăng nhập).
            KiemTra.ThongBaoVaHanhDong(ca.ThongBao, HanhDong.OLai(DuongDanDangNhap),
                trang.ThongBaoLoi(), HanhDong.TuDuongDan(DuongDanDangNhap, trang.DuongDanHienTai()));
        }
        else
        {
            // Bỏ trống ô: trình duyệt chặn gửi form và hiện nhắc nhở ở đúng ô đó.
            // Câu nhắc phụ thuộc ngôn ngữ trình duyệt nên so theo "có nhắc ở ô nào", câu gốc ghi vào nhật ký.
            var tenO = ca.OTrong == "ten" ? "Tên đăng nhập" : "Mật khẩu";
            var nhac = trang.ThongBaoTrinhDuyet(ca.OTrong);
            Log.Info($"Trình duyệt nhắc ở ô {tenO}: \"{nhac}\"");
            KiemTra.ThongBaoVaHanhDong($"Trình duyệt nhắc nhập ô {tenO}", HanhDong.OLai(DuongDanDangNhap),
                nhac.Length > 0 ? $"Trình duyệt nhắc nhập ô {tenO}" : "Không có nhắc nhở",
                HanhDong.TuDuongDan(DuongDanDangNhap, trang.DuongDanHienTai()));
        }
    }

    /// <summary>
    /// Luồng Nghịch W03-N4: tài khoản đã Ngừng làm việc không đăng nhập được.
    /// Tài khoản lấy TRỰC TIẾP từ SQL Server (không viết cứng): database chưa có thì bỏ qua ca, ghi rõ lý do.
    /// </summary>
    [Test]
    [Workflow("W03", "W03-N4", "UC04")]
    public void DN_12_Loi_TaiKhoanNgungLamViec_LayTuSql()
    {
        var ten = CoSoDuLieu.TaiKhoanNgungLamViec();
        if (string.IsNullOrEmpty(ten))
            Assert.Ignore("Database kiểm thử chưa có tài khoản Ngừng làm việc (NhanViens.DangLamViec = 0).");
        ReportRun.GhiKiemChung($"NhanViens '{ten}': DangLamViec = 0 (lấy từ SQL Server)");

        var trang = new DangNhapPage(driver).Mo();
        Buoc($"Đăng nhập bằng tài khoản Ngừng làm việc '{ten}'");
        trang.DangNhap(ten!, "Demo@123456");
        ChupBuoc("Sau khi bấm ĐĂNG NHẬP");

        // Thông báo chung, không lộ lý do; không được rời trang đăng nhập.
        KiemTra.ThongBaoVaHanhDong(LoiDangNhap, HanhDong.OLai(DuongDanDangNhap),
            trang.ThongBaoLoi(), HanhDong.TuDuongDan(DuongDanDangNhap, trang.DuongDanHienTai()));
    }

    [Test]
    [Workflow("W03", "W03-T", "UC04, UC05")]
    public void DN_11_DangXuat_QuayVeTrangDangNhap()
    {
        var tk = DuLieuTest.TaiKhoanCua("QuanLy");
        Buoc("Đăng nhập Quản lý");
        new DangNhapPage(driver).DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);

        var trangNoiBo = new TrangNoiBoPage(driver);
        var truoc = trangNoiBo.DuongDanHienTai();
        ChupBuoc("Đã vào trang chủ Quản lý, chuẩn bị đăng xuất");
        trangNoiBo.DangXuat();
        KiemTra.ThongBaoVaHanhDong("", HanhDong.ChuyenToi(DuongDanDangNhap),
            trangNoiBo.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, trangNoiBo.DuongDanHienTai()));
        Assert.That(new DangNhapPage(driver).DaHienThi(), Is.True, "Sau khi đăng xuất phải thấy form đăng nhập.");

        // Phiên đã hết thật: vào lại trang quản lý thì bị đưa về đăng nhập.
        trangNoiBo.Mo(tk.TrangChu);
        Assert.That(trangNoiBo.ChoDuongDan("/TaiKhoan/DangNhap"), Is.True, "Đăng xuất rồi vẫn vào được trang quản lý.");
    }
}
