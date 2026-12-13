using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W14 – Tính tiền và thanh toán (UC13). Bản rút gọn: luồng Thuận (IN &amp; ĐÓNG – F9) + N1, N3, N4.
/// Điểm dừng ⏸ "Bạn có muốn thanh toán không?" chạy ở Trợ lý AI (project TroLyAI).
/// N2 (không chọn hình thức nào): xóa hết dòng thì nút ĐÓNG / IN &amp; ĐÓNG bị khóa, màn hình chặn trước.
/// N5 (tách hóa đơn sau khi đã thu một phần): kiểm thử thủ công theo file Excel.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W14Tests : BaseTest
{
    private const decimal TienThua = 250_000m;

    [Test]
    [Workflow("W14", "W14-T", "UC13")]
    [Description("Khách đưa tiền mặt dư 250.000đ, Thu ngân nhấn F9 (IN & ĐÓNG): câu xác nhận có trả lại khách, thu xong mở trang in hóa đơn.")]
    public void W14_T_ThuTienInHoaDon()
    {
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        var thuNgan = MoPopupThuTien(donId, "Bước 1");
        var canThu = thuNgan.SoCanThu();
        var khachDua = canThu + TienThua;
        thuNgan.NhapTienKhachDua(khachDua);
        Buoc($"Bước 2: Khách đưa {khachDua.ToString("N0", SoKhongDau)}đ, cần thu {canThu.ToString("N0", SoKhongDau)}đ, trả lại {TienThua.ToString("N0", SoKhongDau)}đ");
        Assert.That(thuNgan.LoiTrongPopup(), Is.Empty, "Popup Thu tiền báo lỗi dù khách đưa đủ tiền.");
        var hoi = thuNgan.NhanF9();
        Buoc($"Bước 2: Thu ngân nhấn F9 (IN & ĐÓNG). Hỏi: \"{hoi}\"");
        Assert.That(hoi, Is.Not.Null, "Nhấn F9 mà không có hộp xác nhận.");
        Assert.That(SoKhongDauCham(hoi!), Does.Contain($"trả lại khách {TienThua:0}đ").And.Contain("in hóa đơn"),
            "Câu xác nhận phải ghi số tiền trả lại khách và hỏi in hóa đơn.");

        var truoc = thuNgan.DuongDanHienTai();
        thuNgan.DongYVaChoTaiTrang();
        ChupBuoc("Bước 3: Trang in hóa đơn");
        var maDon = CoSoDuLieu.DocDonHang(donId)!.Ma;
        KiemTra.ThongBaoVaHanhDong(
            $"Đã thu {canThu.ToString("N0", SoKhongDau)}đ cho Order #{maDon}. Trả lại khách {TienThua.ToString("N0", SoKhongDau)}đ.",
            HanhDong.ChuyenToi("/ThuNgan/InHoaDon"),
            thuNgan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai(), "/ThuNgan/InHoaDon"));

        var hd = CoSoDuLieu.DocHoaDon(donId);
        var don = CoSoDuLieu.DocDonHang(donId)!;
        Assert.Multiple(() =>
        {
            Assert.That(hd?.TrangThai, Is.EqualTo("Đã thanh toán"), "SQL: HoaDons chưa Đã thanh toán.");
            Assert.That(hd?.TongThu, Is.EqualTo(canThu), "SQL: tổng ThuTiens không khớp số tiền cần thu.");
            Assert.That(don.TrangThai, Is.EqualTo("Đã thanh toán"), "SQL: DonHangs chưa Đã thanh toán.");
        });
        ReportRun.GhiKiemChung($"HoaDons #{hd!.Id}: {hd.TrangThai}, ThuTiens {hd.TongThu:N0}đ; DonHangs #{donId}: {don.TrangThai}");
    }

    [Test]
    [Workflow("W14", "W14-N1", "UC13")]
    [Description("Khách trả thiếu 50.000đ: popup báo còn thiếu, nút ĐÓNG khóa, hóa đơn chưa đóng.")]
    public void W14_N1_KhachTraThieu50000()
    {
        var donId = TaoOrderChoThanhToan5Phan();
        var thuNgan = MoPopupThuTien(donId, "Chuẩn bị");
        var canThu = thuNgan.SoCanThu();
        if (canThu <= 50_000m) Assert.Inconclusive($"Order cần thu {canThu:N0}đ, không đủ để thử khách trả thiếu 50.000đ.");
        thuNgan.NhapTienKhachDua(canThu - 50_000m);
        Buoc($"Khách đưa {(canThu - 50_000m).ToString("N0", SoKhongDau)}đ, cần thu {canThu.ToString("N0", SoKhongDau)}đ");
        var loi = thuNgan.LoiTrongPopup();
        var hoi = thuNgan.BamDong();
        ChupBuoc("Popup báo còn thiếu");
        const string chan = "Ở lại popup, chưa đóng";
        KiemTra.ThongBaoVaHanhDong("Còn thiếu 50.000đ.", chan, loi,
            thuNgan.PopupThuTienDangMo() && hoi is null ? chan : $"Hỏi xác nhận thu tiền: \"{hoi}\"");
        Assert.That(CoSoDuLieu.DocHoaDon(donId)?.TrangThai, Is.Not.EqualTo("Đã thanh toán"), "SQL: khách trả thiếu nhưng hóa đơn đã đóng.");
        ReportRun.GhiKiemChung($"HoaDons của order #{donId}: chưa thanh toán");

        thuNgan.NhapTienKhachDua(canThu);
        DongHoaDonBangF8(thuNgan, donId);
    }

    [Test]
    [Workflow("W14", "W14-N3", "UC13")]
    [Description("Thu bằng thẻ / chuyển khoản mà chưa tick \"Đã kiểm tra giao dịch\": màn hình nhắc tick, chưa đóng hóa đơn.")]
    public void W14_N3_ChuaTickDaKiemTraGiaoDich()
    {
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        var thuNgan = MoPopupThuTien(donId, "Chuẩn bị");
        try
        {
            var hinhThuc = thuNgan.ChonHinhThucKhongPhaiTienMat();
            if (hinhThuc is null)
                Assert.Inconclusive("Nhà hàng chưa có thẻ / tài khoản nào (Quản lý › Chức năng nhân viên › Thẻ & tài khoản).");
            Buoc($"Thu ngân chọn hình thức {hinhThuc} cho toàn bộ số tiền, không tick \"Đã kiểm tra giao dịch\", nhấn F8");
            var thongBao = thuNgan.NhanF8VaDocThongBao();
            ChupBuoc("Màn hình nhắc tick đã kiểm tra giao dịch");
            const string chan = "Ở lại popup, chưa đóng";
            KiemTra.ThongBaoVaHanhDong("Hãy tick \"Đã kiểm tra giao dịch\" sau khi xác nhận tiền thẻ / chuyển khoản đã về.", chan,
                thongBao, thuNgan.PopupThuTienDangMo() ? chan : "Popup đã đóng");
            Assert.That(CoSoDuLieu.DocHoaDon(donId)?.TrangThai, Is.Not.EqualTo("Đã thanh toán"), "SQL: chưa tick kiểm tra mà hóa đơn đã đóng.");
            ReportRun.GhiKiemChung($"HoaDons của order #{donId}: chưa thanh toán");
        }
        finally
        {
            ThuTienDonDep(donId);
        }
    }

    [Test]
    [Workflow("W14", "W14-N4", "UC13")]
    [Description("Bớt tiền lẻ nhiều hơn mức Quản lý cho phép: màn hình báo mức tối đa, chưa đóng hóa đơn.")]
    public void W14_N4_BotTienLeVuotMuc()
    {
        var (choBot, toiDa) = CoSoDuLieu.MucBotTienLe();
        if (!choBot) Assert.Inconclusive("Nhà hàng đang tắt Bớt tiền lẻ (Thiết lập của Thu ngân).");
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        var thuNgan = MoPopupThuTien(donId, "Chuẩn bị");
        try
        {
            var canThu = thuNgan.SoCanThu();
            var mucChoPhep = Math.Min(toiDa, canThu);
            thuNgan.NhapTienKhachDua(canThu);
            thuNgan.NhapBotTienLe(mucChoPhep + 1_000m);
            Buoc($"Thu ngân nhập bớt tiền lẻ {(mucChoPhep + 1_000m).ToString("N0", SoKhongDau)}đ (tối đa {mucChoPhep.ToString("N0", SoKhongDau)}đ), nhấn F8");
            var thongBao = thuNgan.NhanF8VaDocThongBao();
            ChupBuoc("Màn hình báo bớt tiền lẻ vượt mức");
            const string chan = "Ở lại popup, chưa đóng";
            KiemTra.ThongBaoVaHanhDong($"Bớt tiền lẻ tối đa {mucChoPhep.ToString("N0", SoKhongDau)}đ.", chan,
                thongBao, thuNgan.PopupThuTienDangMo() ? chan : "Popup đã đóng");
            Assert.That(CoSoDuLieu.DocHoaDon(donId)?.TrangThai, Is.Not.EqualTo("Đã thanh toán"), "SQL: bớt vượt mức mà hóa đơn đã đóng.");
            ReportRun.GhiKiemChung($"HoaDons của order #{donId}: chưa thanh toán; mức bớt tối đa {mucChoPhep:N0}đ");
        }
        finally
        {
            ThuTienDonDep(donId);
        }
    }

    /// <summary>Như BaseTest.TaoOrderChoThanhToan nhưng gọi 5 phần, để số cần thu đủ lớn cho ca khách trả thiếu 50.000đ.</summary>
    private int TaoOrderChoThanhToan5Phan()
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien(5);
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, 5 × {tenMon}, bấm Cất. Hỏi: \"{order.BamCat()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        Buoc($"Chuẩn bị: Phục vụ yêu cầu thanh toán order #{donId}. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
        order.DongYVaChoTaiTrang();
        return donId;
    }

    /// <summary>Thu ngân (đã có ca) mở Tính tiền của order rồi bấm THU TIỀN.</summary>
    private ThuNganPage MoPopupThuTien(int donId, string buoc)
    {
        var thuNgan = ThuNganCoCa("ThuNgan", buoc);
        thuNgan.MoTinhTien(donId);
        Assert.That(thuNgan.BamThuTien(), Is.Empty, $"{buoc}: bấm THU TIỀN mà popup Thu tiền không mở.");
        Buoc($"{buoc}: Thu ngân mở Tính tiền order #{donId}, bấm THU TIỀN");
        return thuNgan;
    }

    /// <summary>Bỏ dấu phân cách hàng nghìn (250.000 hay 250,000 → 250000) để so câu xác nhận.</summary>
    private static string SoKhongDauCham(string s) =>
        System.Text.RegularExpressions.Regex.Replace(s, @"(?<=\d)[.,](?=\d{3}(\D|$))", "");
}
