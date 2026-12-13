using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W02 – Đặt bàn trực tuyến (UC03). Khách chưa đăng nhập đặt bàn ở /Khach/DatCho, Lễ tân thấy yêu cầu chờ xếp bàn.
/// 4 luồng Nghịch dùng chung một câu báo lỗi của máy chủ, chạy bằng một hàm với 4 bộ dữ liệu.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W02Tests : BaseTest
{
    private const string LoiDatBan = "Vui lòng nhập họ tên, email, số điện thoại, thời gian đặt trước ít nhất 30 phút và số khách hợp lệ.";

    [Test]
    [Workflow("W02", "W02-T", "UC03")]
    [Description("Khách đặt bàn hợp lệ trên website: hệ thống nhận yêu cầu, phiếu nguồn Web chờ xếp bàn, Lễ tân thấy phiếu.")]
    public void W02_T_KhachDatBanTrucTuyen()
    {
        var (ten, sdt) = KhachKiemThu("W02");
        var dat = KhachDatBan(ten, sdt, DateTime.Now.AddHours(3), "Bước 1", "W02");

        DangNhapVaiTro("LeTan");
        var leTan = new LeTanPage(driver).MoTab("cho-xep");
        ChupBuoc("Bước 2: Lễ tân mở tab Chờ xếp bàn");
        Assert.That(leTan.CoDong(dat.Id), Is.True, $"Lễ tân không thấy phiếu #{dat.Id} của khách {ten} trong tab Chờ xếp bàn.");
    }

    /// <summary>Một bộ dữ liệu sai cho form đặt bàn.</summary>
    public sealed record CaDatBanSai(string Luong, string MoTa, string HoTen, string Email, int PhutTuBayGio, int SoKhach, bool GuiThangMayChu);

    private static IEnumerable<TestCaseData> CacCaSai()
    {
        yield return Ca(new("W02-N1", "Giờ đến còn dưới 30 phút", "[KT] Khách N1", EmailKiemThu, 10, 2, false), "W02_N1_GioDenDuoi30Phut");
        yield return Ca(new("W02-N2", "Email sai định dạng (hoa@gmail)", "[KT] Khách N2", "hoa@gmail", 180, 2, false), "W02_N2_EmailSaiDinhDang");
        // Ô số người có max=50, trình duyệt chặn trước: tắt kiểm tra trình duyệt để xem máy chủ có tự chặn không.
        yield return Ca(new("W02-N3", "Số khách 51 (vượt 50), gửi thẳng lên máy chủ", "[KT] Khách N3", EmailKiemThu, 180, 51, true), "W02_N3_SoKhachVuot50");
        yield return Ca(new("W02-N4", "Họ tên 1 ký tự", "K", EmailKiemThu, 180, 2, false), "W02_N4_HoTenMotKyTu");

        static TestCaseData Ca(CaDatBanSai ca, string ten) => new TestCaseData(ca).SetName(ten).SetDescription(ca.MoTa);
    }

    [TestCaseSource(nameof(CacCaSai))]
    public void W02_N_DatBanSai(CaDatBanSai ca)
    {
        ReportRun.GanWorkflow("W02", ca.Luong, "UC03");
        var (_, sdt) = KhachKiemThu(ca.Luong);
        var gioDen = DateTime.Now.AddMinutes(ca.PhutTuBayGio);

        var khach = new KhachDatChoPage(driver).Mo();
        var truoc = khach.DuongDanHienTai();
        Buoc($"Khách đặt bàn: {ca.MoTa}. Họ tên '{ca.HoTen}', email '{ca.Email}', {sdt}, {ca.SoKhach} người, {gioDen:HH:mm dd/MM}");
        khach.DatBan(ca.HoTen, ca.Email, sdt, gioDen, ca.SoKhach, $"[KT] Kiểm thử tự động {ca.Luong}", ca.GuiThangMayChu);
        var thongBao = khach.ThongBaoMayChu();
        ChupBuoc("Hệ thống báo lỗi, không nhận yêu cầu");
        KiemTra.ThongBaoVaHanhDong(LoiDatBan, HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, khach.DuongDanHienTai()));

        // Kiểm chứng SQL (luồng Nghịch): không có phiếu nào mang SĐT của ca này.
        Assert.That(CoSoDuLieu.DocDatChoTheoSdt(sdt), Is.Null, $"SQL: dữ liệu sai nhưng DatChos vẫn có phiếu của SĐT {sdt}.");
        ReportRun.GhiKiemChung($"DatChos: không có phiếu nào của SĐT {sdt}");
    }
}
