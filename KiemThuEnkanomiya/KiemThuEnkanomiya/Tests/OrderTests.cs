using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;
using System.Text.RegularExpressions;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// TC_OD: Phục vụ tạo order tại bàn, gửi bếp qua hộp xác nhận; Bếp nhận được món.
/// Ca này GHI DỮ LIỆU (tạo order mới, chiếm 1 bàn trống): chạy trên database dành cho kiểm thử.
/// </summary>
[Category("Order")]
public class OrderTests : BaseTest
{
    [Test]
    [Workflow("W08", "W08-T", "UC08, UC10")]
    public void OD_01_PhucVuGuiBep_BepNhanDuocMon()
    {
        var bep    = DuLieuTest.TaiKhoanCua("Bep");
        var phucVu = DuLieuTest.TaiKhoanCua("PhucVu");
        var chung  = DuLieuTest.Chung;

        // 1. Bếp: đếm số thẻ order trước khi gửi.
        Buoc("Bếp đăng nhập, đếm số thẻ order đang chờ");
        new DangNhapPage(driver).DangNhapThanhCong(bep.TenDangNhap, bep.MatKhau);
        var manHinhBep = new BepPage(driver).Mo();
        var soTheTruoc = manHinhBep.SoTheOrder();
        ChupBuoc($"Màn hình Bếp trước khi gửi: {soTheTruoc} thẻ order");
        manHinhBep.XoaPhienDangNhap();

        // 2. Phục vụ: chọn món, chọn bàn trống, cất và gửi bếp.
        Buoc("Phục vụ đăng nhập, tạo order mới");
        new DangNhapPage(driver).DangNhapThanhCong(phucVu.TenDangNhap, phucVu.MatKhau);
        var order  = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(chung.SoKhach);
        ChupBuoc($"Đã chọn món '{tenMon}', {tenBan}, {chung.SoKhach} khách");

        var cauHoi = order.BamCatVaGuiBep();
        ChupBuoc("Hộp xác nhận \"Cất và gửi bếp\"");
        Assert.That(cauHoi, Is.EqualTo(chung.CauXacNhanGuiBep), "Phải hỏi xác nhận trước khi gửi bếp.");
        var truoc = order.DuongDanHienTai();
        order.XacNhan();
        ChupBuoc("Order đã lưu và gửi bếp");
        KiemTra.ThongBaoVaHanhDong(
            "Đã cất Order và gửi món đến Bếp/Bar.", HanhDong.ChuyenToi("/PhucVu (mở order vừa lưu)"),
            order.ThongBaoMayChu(),
            order.DuongDanHienTai().Contains("donId=") ? HanhDong.ChuyenToi("/PhucVu (mở order vừa lưu)") : HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));

        // Kiểm chứng SQL: order vừa lưu có thật trong DonHangs, đúng bàn, đúng số khách; món đã vào hàng chờ Bếp.
        var donId = int.Parse(Regex.Match(order.DuongDanHienTai(), @"donId=(\d+)", RegexOptions.IgnoreCase).Groups[1].Value);
        var don = CoSoDuLieu.DocDonHang(donId);
        Assert.That(don, Is.Not.Null, $"SQL: không thấy order #{donId} trong bảng DonHangs.");
        var soBan = int.Parse(Regex.Match(tenBan, @"\d+").Value);
        var mon = don!.Mon.FirstOrDefault(x => x.Ten == tenMon);
        Assert.Multiple(() =>
        {
            Assert.That(don.TrangThai, Is.EqualTo("Đang phục vụ"), "SQL: trạng thái order.");
            Assert.That(don.SoBan, Is.EqualTo(soBan), "SQL: order phải gắn đúng bàn đã chọn.");
            Assert.That(don.SoNguoi, Is.EqualTo(chung.SoKhach), "SQL: số khách của order.");
            Assert.That(mon, Is.Not.Null, $"SQL: order không có món '{tenMon}'.");
            Assert.That(mon?.TrangThai, Is.EqualTo("Chờ chế biến"), "SQL: món phải ở trạng thái Chờ chế biến.");
            Assert.That(mon?.GuiBepLuc, Is.Not.Null, "SQL: món phải có giờ gửi bếp (GuiBepLuc).");
        });
        ReportRun.GhiKiemChung($"DonHangs #{don.Id} ({don.Ma}): {don.TrangThai}, Bàn {don.SoBan}, {don.SoNguoi} khách");
        ReportRun.GhiKiemChung($"ChiTietDons: '{mon!.Ten}' x{mon.SoLuong} {mon.TrangThai}, gửi bếp lúc {mon.GuiBepLuc:HH:mm:ss}");
        order.XoaPhienDangNhap();

        // 3. Bếp: thấy thêm đúng 1 thẻ order và có món vừa gửi.
        Buoc("Bếp đăng nhập lại, kiểm tra món vừa gửi");
        new DangNhapPage(driver).DangNhapThanhCong(bep.TenDangNhap, bep.MatKhau);
        manHinhBep = new BepPage(driver).Mo();
        ChupBuoc("Màn hình Bếp sau khi Phục vụ gửi món");
        Assert.Multiple(() =>
        {
            Assert.That(manHinhBep.SoTheOrder(), Is.EqualTo(soTheTruoc + 1), "Bếp phải thấy thêm 1 thẻ order.");
            Assert.That(manHinhBep.TenCacMon(), Does.Contain(tenMon), $"Bếp phải thấy món '{tenMon}'.");
        });
    }

    [Test]
    [Workflow("W08", "W08-N6", "UC08")]
    public void OD_02_HuyXacNhan_KhongGuiOrder()
    {
        var phucVu = DuLieuTest.TaiKhoanCua("PhucVu");
        new DangNhapPage(driver).DangNhapThanhCong(phucVu.TenDangNhap, phucVu.MatKhau);

        // Mốc giờ lấy từ máy chủ SQL để đếm order phát sinh sau thao tác.
        var moc = CoSoDuLieu.GioMayChu();
        var monChoBepTruoc = CoSoDuLieu.DemMonChoBep();

        Buoc("Phục vụ tạo order mới, chọn món và bàn");
        var order = new PhucVuPage(driver).MoOrderMoi();
        order.ChonMonDauTien();
        order.ChonBanTrongDauTien(DuLieuTest.Chung.SoKhach);
        order.BamCatVaGuiBep();
        ChupBuoc("Hộp xác nhận hiện ra, chuẩn bị bấm Hủy bỏ");
        var truoc = order.DuongDanHienTai();
        // Chỉ tính thông báo MỚI sau khi bấm Hủy bỏ (toast "Đã cập nhật thông tin phục vụ." của bước chọn bàn vẫn còn hiện).
        var thongBaoMoi = order.ThongBaoSau(order.HuyXacNhan);
        ChupBuoc("Sau khi bấm Hủy bỏ");
        KiemTra.ThongBaoVaHanhDong("", HanhDong.OLai(truoc),
            thongBaoMoi, HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));

        // Kiểm chứng SQL (luồng Nghịch): hủy xác nhận thì KHÔNG có order mới, hàng chờ Bếp không đổi.
        var soDonMoi = CoSoDuLieu.DemDonHangTaoTu(moc);
        var monChoBepSau = CoSoDuLieu.DemMonChoBep();
        Assert.That(soDonMoi, Is.EqualTo(0), "SQL: hủy xác nhận nhưng DonHangs vẫn có order mới.");
        Assert.That(monChoBepSau, Is.EqualTo(monChoBepTruoc), "SQL: hủy xác nhận nhưng hàng chờ Bếp vẫn thêm món.");
        ReportRun.GhiKiemChung($"DonHangs: 0 order mới từ {moc:HH:mm:ss}; hàng chờ Bếp giữ nguyên {monChoBepSau} món");

        Assert.Multiple(() =>
        {
            Assert.That(order.HopXacNhanDangMo(), Is.False, "Bấm Hủy bỏ thì hộp xác nhận phải đóng.");
            Assert.That(order.DuongDanHienTai(), Does.Not.Contain("donId="), "Đã hủy xác nhận nhưng order vẫn được lưu.");
        });
    }
}
