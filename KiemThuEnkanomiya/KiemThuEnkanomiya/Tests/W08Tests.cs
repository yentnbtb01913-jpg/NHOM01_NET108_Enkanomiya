using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W08 – Lập order, gửi Bếp/Bar (UC08). Luồng Thuận W08-T và W08-N6 nằm ở OrderTests (OD_01, OD_02).
/// File này bổ sung bản rút gọn các luồng Nghịch: N1 (cất khi chưa chọn món), N2 (chưa chọn bàn), N4 (gửi bếp khi không có món mới).
/// N1, N2: màn hình Order tự kiểm tra và báo lỗi ngay, không hỏi xác nhận, không gửi lên máy chủ.
/// N3 (chọn bàn đang có order) và N5 (chuyển sang bàn đang có order): ô chọn bàn và sơ đồ chỉ cho chọn bàn trống,
/// giao diện chặn trước khi gửi lên máy chủ, kiểm thử thủ công theo file Excel.
/// [NonParallelizable]: N1, N2 đếm order mới trong DonHangs, nếu ca khác lập order cùng lúc thì số đếm bị lệch.
/// </summary>
[TestFixture]
[Category("Workflow")]
[NonParallelizable]
public class W08Tests : BaseTest
{
    [Test]
    [Workflow("W08", "W08-N1", "UC08")]
    [Description("Chọn bàn nhưng chưa chọn món, bấm Cất: hệ thống báo phải chọn món, không lưu order.")]
    public void W08_N1_CatKhiChuaChonMon()
    {
        DangNhapVaiTro("PhucVu");
        var moc = CoSoDuLieu.GioMayChu();
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenBan = order.ChonBanTrongDauTien(1);
        var truoc = order.DuongDanHienTai();
        Buoc($"Phục vụ chọn {tenBan}, chưa chọn món, bấm Cất");
        var thongBao = order.BamCatVaDocThongBao();
        ChupBuoc("Hệ thống báo phải chọn món");
        KiemTra.ThongBaoVaHanhDong("Hãy chọn ít nhất một món trước khi cất Order.", HanhDong.OLai(truoc),
            thongBao, order.HopXacNhanDangMo() ? "Mở hộp xác nhận cất order" : HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        KhongCoOrderMoi(moc);
    }

    [Test]
    [Workflow("W08", "W08-N2", "UC08")]
    [Description("Chọn món nhưng không chọn bàn, không chọn mang về, bấm Cất: hệ thống báo phải chọn bàn, không lưu order.")]
    public void W08_N2_CatKhiChuaChonBan()
    {
        DangNhapVaiTro("PhucVu");
        var moc = CoSoDuLieu.GioMayChu();
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var truoc = order.DuongDanHienTai();
        Buoc($"Phục vụ chọn món {tenMon}, không chọn bàn, bấm Cất");
        var thongBao = order.BamCatVaDocThongBao();
        ChupBuoc("Hệ thống báo phải chọn bàn");
        KiemTra.ThongBaoVaHanhDong("Hãy chọn bàn hoặc đổi hình thức sang mang về.", HanhDong.OLai(truoc),
            thongBao, order.HopXacNhanDangMo() ? "Mở hộp xác nhận cất order" : HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        KhongCoOrderMoi(moc);
    }

    [Test]
    [Workflow("W08", "W08-N4", "UC08")]
    [Description("Order đã gửi hết món, bấm Gửi bếp lần nữa: hệ thống báo không có món mới, hàng chờ Bếp không đổi.")]
    public void W08_N4_GuiBepKhiKhongCoMonMoi()
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, món {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        try
        {
            var monTruoc = CoSoDuLieu.DocDongMon(donId);
            var truoc = order.DuongDanHienTai();
            Buoc($"Phục vụ bấm Gửi bếp/bar khi mọi món đã gửi. Hỏi: \"{order.BamGuiBepOrderDangMo()}\"");
            order.DongYVaChoTaiTrang();
            var thongBao = order.ThongBaoMayChu();
            ChupBuoc("Hệ thống báo không có món mới");
            KiemTra.ThongBaoVaHanhDong("Không có món mới để gửi.", HanhDong.OLai(truoc),
                thongBao, HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));

            // Kiểm chứng SQL (luồng Nghịch): giờ gửi bếp của các món không đổi.
            var monSau = CoSoDuLieu.DocDongMon(donId);
            Assert.That(monSau.Select(x => x.GuiBepLuc), Is.EqualTo(monTruoc.Select(x => x.GuiBepLuc)),
                "SQL: không có món mới nhưng giờ gửi Bếp/Bar của món vẫn bị đổi.");
            ReportRun.GhiKiemChung($"ChiTietDons của order #{donId}: {monSau.Count} món, giờ gửi bếp giữ nguyên");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }

    private static void KhongCoOrderMoi(DateTime moc)
    {
        var soDonMoi = CoSoDuLieu.DemDonHangTaoTu(moc);
        Assert.That(soDonMoi, Is.EqualTo(0), "SQL: bị báo lỗi nhưng DonHangs vẫn có order mới.");
        ReportRun.GhiKiemChung($"DonHangs: 0 order mới từ {moc:HH:mm:ss}");
    }
}
