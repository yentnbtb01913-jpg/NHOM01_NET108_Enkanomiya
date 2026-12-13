using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W07 – Lễ tân: đặt chỗ → xếp bàn → đặt món trước, gửi Bếp → nhận bàn (UC07).
/// Bản rút gọn: luồng Thuận + 3 luồng Nghịch của popup Đặt chỗ (N1–N3). Khi máy chủ báo lỗi, trang tải lại
/// rồi tự mở lại popup với đúng dữ liệu Lễ tân vừa nhập.
/// N4 (xếp vào bàn đang có khách), N5 (gửi Bếp khi chưa xếp bàn), N6 (thao tác trên phiếu đã hủy):
/// giao diện đã chặn trước khi gửi lên máy chủ (bàn không bấm được / không có nút / nút khóa), kiểm thử thủ công theo file Excel.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W07Tests : BaseTest
{
    [Test]
    [Workflow("W07", "W07-T", "UC07")]
    [Description("Lễ tân thêm đặt chỗ, xếp bàn trống, đặt 2 món trước và gửi Bếp, khách đến nhận bàn: mở Order phục vụ.")]
    public void W07_T_DatCho_XepBan_GuiBep_NhanBan()
    {
        var (ten, sdt) = KhachKiemThu("W07");
        var gioDen = LeTanPage.LamTron5Phut(DateTime.Now.AddMinutes(60));
        var ban = CoSoDuLieu.BanTrong(2, gioDen, id => PhucVuPage.ThuGiuBan(id.ToString()))
                  ?? throw new InconclusiveException("Database kiểm thử không còn bàn trống nào để xếp cho khách.");
        int? donId = null;
        try
        {
            // ---- Bước 1: Thêm đặt chỗ
            DangNhapVaiTro("LeTan");
            var leTan = new LeTanPage(driver).MoTab("so").MoPopupDatChoMoi();
            var truoc = leTan.DuongDanHienTai();
            Buoc($"Bước 1: Lễ tân thêm đặt chỗ {ten}, {sdt}, 2 người, {gioDen:HH:mm dd/MM}. Hỏi: \"{leTan.NhapVaCatDatCho(ten, sdt, gioDen, 2)}\"");
            leTan.DongYVaChoTaiTrang();
            ChupBuoc("Bước 1: Đã thêm đặt chỗ");
            KiemTra.ThongBaoVaHanhDong("Đã thêm đặt chỗ.", HanhDong.OLai(truoc),
                leTan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));
            var dat = DocDatCho(sdt);
            Assert.Multiple(() =>
            {
                Assert.That(dat.TrangThai, Is.EqualTo("Chờ xếp bàn"), "SQL: phiếu mới chưa xếp bàn phải ở trạng thái Chờ xếp bàn.");
                Assert.That(dat.NguonDat, Is.EqualTo("Lễ tân"), "SQL: phiếu Lễ tân thêm phải có nguồn Lễ tân.");
            });
            ReportRun.GhiKiemChung($"DatChos #{dat.Id}: {dat.TrangThai}, nguồn {dat.NguonDat}");

            // ---- Bước 2: Xếp bàn
            leTan.MoTab("so");
            truoc = leTan.DuongDanHienTai();
            Buoc($"Bước 2: Lễ tân xếp bàn {ban.SoBan}. Hỏi: \"{leTan.XepBan(dat.Id, ban.Id, ban.KhuVucId)}\"");
            leTan.DongYVaChoTaiTrang();
            ChupBuoc($"Bước 2: Đã xếp bàn {ban.SoBan}");
            KiemTra.ThongBaoVaHanhDong($"Đã xếp bàn {ban.SoBan}.", HanhDong.OLai(truoc),
                leTan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));

            // ---- Bước 3: Đặt 2 món trước, gửi Bếp
            leTan.MoTab("so");
            Buoc($"Bước 3: Lễ tân đặt 2 món trước. Hỏi: \"{leTan.DatMonTruoc(dat.Id, 2)}\"");
            leTan.DongYVaChoTaiTrang();
            KiemTra.ThongBaoVaHanhDong("Đã lưu 2 món đặt trước.", HanhDong.OLai("/LeTan"),
                leTan.ThongBaoMayChu(), HanhDong.TuDuongDan("/LeTan", leTan.DuongDanHienTai()));
            leTan.MoTab("sap-den");
            truoc = leTan.DuongDanHienTai();
            Buoc($"Bước 3: Lễ tân bấm Gửi Bếp/Bar ở tab Khách sắp đến. Hỏi: \"{leTan.BamGuiBepDatTruoc(dat.Id)}\"");
            leTan.DongYVaChoTaiTrang();
            ChupBuoc("Bước 3: Món đặt trước đã vào hàng chờ Bếp/Bar");
            KiemTra.ThongBaoVaHanhDong("Đã gửi món đặt trước vào hàng chờ chế biến của Bếp/Bar.", HanhDong.OLai(truoc),
                leTan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));

            // ---- Bước 4: Khách đến, nhận bàn
            leTan.MoTab("so");
            truoc = leTan.DuongDanHienTai();
            Buoc($"Bước 4: Khách đến, Lễ tân bấm Nhận bàn. Hỏi: \"{leTan.BamNhanBan(dat.Id)}\"");
            leTan.DongYVaChoTaiTrang();
            var thongBao = leTan.ThongBaoMayChu();
            ChupBuoc("Bước 4: Khách đã nhận bàn, Order phục vụ đã mở");
            dat = DocDatCho(sdt);
            KiemTra.ThongBaoVaHanhDong(
                $"Khách {dat.TenKhach} đã nhận bàn {ban.SoBan} lúc {dat.NhanBanLuc:HH:mm}. Order phục vụ đã mở.", HanhDong.OLai(truoc),
                thongBao, HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));

            donId = CoSoDuLieu.DonHangCuaDatCho(dat.Id);
            var don = donId is int id ? CoSoDuLieu.DocDonHang(id) : null;
            Assert.Multiple(() =>
            {
                Assert.That(dat.TrangThai, Is.EqualTo("Đã nhận bàn"), "SQL: phiếu chưa chuyển sang Đã nhận bàn.");
                Assert.That(don?.TrangThai, Is.EqualTo("Đang phục vụ"), "SQL: nhận bàn nhưng không có Order Đang phục vụ.");
                Assert.That(don?.SoBan, Is.EqualTo(ban.SoBan), "SQL: Order không ở đúng bàn đã xếp.");
                Assert.That(don?.Mon.Count, Is.EqualTo(2), "SQL: Order phải có 2 món đặt trước.");
            });
            ReportRun.GhiKiemChung($"DatChos #{dat.Id}: Đã nhận bàn; DonHangs #{donId}: {don?.TrangThai}, bàn {don?.SoBan}, {don?.Mon.Count} món");
        }
        finally
        {
            if (donId is int id) DongOrderDonDep(id);
        }
    }

    /// <summary>Một bộ dữ liệu sai cho popup Đặt chỗ của Lễ tân.</summary>
    public sealed record CaDatChoSai(string Luong, string MoTa, string TenKhach, string Sdt, int PhutTuBayGio, string ThongBao);

    private static IEnumerable<TestCaseData> CacCaSai()
    {
        // Ô Khách hàng có required: gõ toàn khoảng trắng thì trình duyệt cho gửi, máy chủ phải tự chặn.
        yield return Ca(new("W07-N1", "Tên khách chỉ có khoảng trắng", "   ", "", 60, "Vui lòng nhập tên khách hàng."), "W07_N1_BoTrongTenKhach");
        // 12 chữ số: qua được pattern 9–15 ký tự của ô nhưng quá 11 chữ số theo quy định.
        yield return Ca(new("W07-N2", "SĐT 12 chữ số", "[KT] Khách W07-N2", "091234567890", 60, "Số điện thoại phải có 9 đến 11 chữ số."), "W07_N2_SoDienThoaiSaiDoDai");
        yield return Ca(new("W07-N3", "Giờ đến là hôm qua", "[KT] Khách W07-N3", "", -24 * 60, "Giờ đến đã qua. Vui lòng kiểm tra lại ngày và giờ."), "W07_N3_GioDenDaQua");

        static TestCaseData Ca(CaDatChoSai ca, string ten) => new TestCaseData(ca).SetName(ten).SetDescription(ca.MoTa);
    }

    [TestCaseSource(nameof(CacCaSai))]
    public void W07_N_DatChoSai(CaDatChoSai ca)
    {
        ReportRun.GanWorkflow("W07", ca.Luong, "UC07");
        var sdt = ca.Sdt.Length > 0 ? ca.Sdt : KhachKiemThu(ca.Luong).Sdt;
        var gioDen = DateTime.Now.AddMinutes(ca.PhutTuBayGio);

        DangNhapVaiTro("LeTan");
        var leTan = new LeTanPage(driver).MoTab("so").MoPopupDatChoMoi();
        Buoc($"Lễ tân thêm đặt chỗ: {ca.MoTa}. Tên '{ca.TenKhach}', SĐT {sdt}, {gioDen:HH:mm dd/MM}. Hỏi: \"{leTan.NhapVaCatDatCho(ca.TenKhach, sdt, gioDen, 2)}\"");
        leTan.DongYVaChoTaiTrang();
        var thongBao = leTan.ThongBaoMayChu();
        ChupBuoc("Hệ thống báo lỗi, không lưu phiếu");
        // Web tải lại trang rồi tự mở lại popup với dữ liệu vừa nhập (so SĐT trong popup với SĐT đã gõ).
        const string oLaiPopup = "Không lưu, ở lại popup, giữ dữ liệu đã nhập";
        var thucTe = !leTan.PopupDatChoDangMo() ? "Không lưu, popup Đặt chỗ đóng"
                   : leTan.SdtTrongPopup() == sdt ? oLaiPopup
                   : "Không lưu, popup mở lại nhưng mất dữ liệu đã nhập";
        KiemTra.ThongBaoVaHanhDong(ca.ThongBao, oLaiPopup, thongBao, thucTe);

        // Kiểm chứng SQL (luồng Nghịch): không có phiếu nào mang SĐT này.
        Assert.That(CoSoDuLieu.DocDatChoTheoSdt(sdt), Is.Null, $"SQL: dữ liệu sai nhưng DatChos vẫn có phiếu của SĐT {sdt}.");
        ReportRun.GhiKiemChung($"DatChos: không có phiếu nào của SĐT {sdt}");
    }
}
