using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W06 – Đổi mật khẩu (UC04). Nhân viên đổi mật khẩu bằng popup ở menu tài khoản (gửi AJAX, trang không tải lại).
/// Dùng tài khoản Lễ tân. Sau MỌI ca, mật khẩu được trả về như cũ bằng SQL (ghi lại mã băm cũ),
/// để các ca khác vẫn đăng nhập được bằng Data/users.json.
/// [NonParallelizable]: trong lúc ca W06 đổi mật khẩu Lễ tân, không ca nào khác được chạy cùng lúc
/// (nếu không, ca khác đăng nhập Lễ tân sẽ bị từ chối vì mật khẩu đang tạm đổi).
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Workflow")]
public class W06Tests : BaseTest
{
    private const string VaiTro = "LeTan";
    private const string MatKhauMoi = "KiemThu2026a";
    private const string CauHoiDoiMatKhau = "Đổi mật khẩu tài khoản của bạn?";
    private const string ODaiPopup = "Ở lại popup Đổi mật khẩu, mật khẩu không đổi";

    [Test]
    [Workflow("W06", "W06-T", "UC04")]
    [Description("Đổi mật khẩu hợp lệ: báo thành công, popup đóng. Đăng nhập lại: mật khẩu mới vào được, mật khẩu cũ bị từ chối.")]
    public void W06_T_DoiMatKhauThanhCong()
    {
        var tk = DuLieuTest.TaiKhoanCua(VaiTro);
        var bamCu = CoSoDuLieu.MaBamMatKhau(tk.TenDangNhap);
        try
        {
            DangNhapVaiTro(VaiTro);
            var trang = new TrangNoiBoPage(driver).MoDoiMatKhau();
            var truoc = trang.DuongDanHienTai();
            var hoi = trang.NhapVaLuuMatKhau(tk.MatKhau, MatKhauMoi, MatKhauMoi);
            Buoc($"Bước 1: Nhập mật khẩu hiện tại, mật khẩu mới và nhập lại, bấm Lưu. Hỏi: \"{hoi}\"");
            Assert.That(hoi, Is.EqualTo(CauHoiDoiMatKhau), "Phải hỏi xác nhận trước khi đổi mật khẩu.");
            var thongBao = trang.DongYVaDocThongBao();
            ChupBuoc("Bước 1: Đổi mật khẩu thành công");
            const string dongPopup = "Đóng popup, ở lại màn hình đang làm";
            KiemTra.ThongBaoVaHanhDong("Đã đổi mật khẩu thành công. Lần đăng nhập sau dùng mật khẩu mới.", dongPopup,
                thongBao, !trang.PopupDoiMatKhauDangMo() && trang.DuongDanHienTai() == truoc ? dongPopup : "Popup vẫn mở hoặc trang bị chuyển");
            Assert.That(CoSoDuLieu.MaBamMatKhau(tk.TenDangNhap), Is.Not.EqualTo(bamCu), "SQL: báo thành công nhưng MatKhauHash không đổi.");
            ReportRun.GhiKiemChung($"NhanViens '{tk.TenDangNhap}': MatKhauHash đã đổi");

            // Bước 2: đăng xuất, mật khẩu cũ bị từ chối
            trang.DangXuat();
            var dangNhap = new DangNhapPage(driver).Mo();
            Buoc("Bước 2: Đăng xuất, đăng nhập lại bằng mật khẩu CŨ");
            dangNhap.DangNhap(tk.TenDangNhap, tk.MatKhau);
            KiemTra.ThongBaoVaHanhDong("Tên đăng nhập hoặc mật khẩu không đúng.", HanhDong.OLai("/TaiKhoan/DangNhap"),
                dangNhap.ThongBaoLoi(), HanhDong.TuDuongDan("/TaiKhoan/DangNhap", dangNhap.DuongDanHienTai()));

            // Bước 3: mật khẩu mới vào được
            Buoc("Bước 3: Đăng nhập bằng mật khẩu MỚI");
            dangNhap.DangNhapThanhCong(tk.TenDangNhap, MatKhauMoi);
            ChupBuoc("Bước 3: Mật khẩu mới đăng nhập được");
            Assert.That(dangNhap.DuongDanHienTai(), Does.StartWith(tk.TrangChu), "Mật khẩu mới không đưa về trang chủ của vai trò.");
        }
        finally
        {
            CoSoDuLieu.KhoiPhucMatKhau(tk.TenDangNhap, bamCu);
        }
    }

    /// <summary>Một bộ dữ liệu sai cho popup Đổi mật khẩu. null nghĩa là dùng mật khẩu đúng của tài khoản.</summary>
    public sealed record CaDoiMatKhauSai(string Luong, string MoTa, string? MatKhauCu, string? MatKhauMoi, string? NhapLai, string ThongBao);

    private static IEnumerable<TestCaseData> CacCaSai()
    {
        yield return Ca(new("W06-N1", "Mật khẩu hiện tại sai", "SaiMatKhau99", MatKhauMoi, MatKhauMoi, "Mật khẩu hiện tại không đúng."), "W06_N1_MatKhauHienTaiSai");
        yield return Ca(new("W06-N2", "Mật khẩu mới dưới 8 ký tự (Ab1)", null, "Ab1", "Ab1", "Mật khẩu mới phải có ít nhất 8 ký tự."), "W06_N2_MatKhauMoiQuaNgan");
        yield return Ca(new("W06-N3", "Nhập lại không khớp", null, MatKhauMoi, MatKhauMoi + "x", "Nhập lại mật khẩu mới không khớp."), "W06_N3_NhapLaiKhongKhop");
        yield return Ca(new("W06-N4", "Mật khẩu mới trùng mật khẩu hiện tại", null, null, null, "Mật khẩu mới phải khác mật khẩu hiện tại."), "W06_N4_TrungMatKhauCu");

        static TestCaseData Ca(CaDoiMatKhauSai ca, string ten) => new TestCaseData(ca).SetName(ten).SetDescription(ca.MoTa);
    }

    [TestCaseSource(nameof(CacCaSai))]
    public void W06_N_DoiMatKhauSai(CaDoiMatKhauSai ca)
    {
        ReportRun.GanWorkflow("W06", ca.Luong, "UC04");
        var tk = DuLieuTest.TaiKhoanCua(VaiTro);
        var bamCu = CoSoDuLieu.MaBamMatKhau(tk.TenDangNhap);
        try
        {
            DangNhapVaiTro(VaiTro);
            var trang = new TrangNoiBoPage(driver).MoDoiMatKhau();
            var hoi = trang.NhapVaLuuMatKhau(ca.MatKhauCu ?? tk.MatKhau, ca.MatKhauMoi ?? tk.MatKhau, ca.NhapLai ?? tk.MatKhau);
            Buoc($"Nhập popup Đổi mật khẩu: {ca.MoTa}, bấm Lưu. Hỏi: \"{hoi}\"");
            var thongBao = trang.DongYVaDocThongBao();
            ChupBuoc("Hệ thống báo lỗi, popup vẫn mở");
            KiemTra.ThongBaoVaHanhDong(ca.ThongBao, ODaiPopup,
                thongBao, trang.PopupDoiMatKhauDangMo() ? ODaiPopup : "Popup đã đóng");

            // Kiểm chứng SQL (luồng Nghịch): mật khẩu không đổi.
            Assert.That(CoSoDuLieu.MaBamMatKhau(tk.TenDangNhap), Is.EqualTo(bamCu), "SQL: bị báo lỗi nhưng MatKhauHash vẫn đổi.");
            ReportRun.GhiKiemChung($"NhanViens '{tk.TenDangNhap}': MatKhauHash giữ nguyên");
        }
        finally
        {
            // Phòng khi web đổi nhầm: trả mật khẩu về như cũ.
            if (CoSoDuLieu.MaBamMatKhau(tk.TenDangNhap) != bamCu) CoSoDuLieu.KhoiPhucMatKhau(tk.TenDangNhap, bamCu);
        }
    }
}
