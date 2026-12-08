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
    public void OD_01_PhucVuGuiBep_BepNhanDuocMon()
    {
        var bep    = DuLieuTest.TaiKhoanCua("Bep");
        var phucVu = DuLieuTest.TaiKhoanCua("PhucVu");
        var chung  = DuLieuTest.Chung;

        // 1. Bếp: đếm số thẻ order trước khi gửi.
        new DangNhapPage(driver).DangNhapThanhCong(bep.TenDangNhap, bep.MatKhau);
        var manHinhBep = new BepPage(driver).Mo();
        var soTheTruoc = manHinhBep.SoTheOrder();
        manHinhBep.XoaPhienDangNhap();

        // 2. Phục vụ: chọn món, chọn bàn trống, cất và gửi bếp.
        new DangNhapPage(driver).DangNhapThanhCong(phucVu.TenDangNhap, phucVu.MatKhau);
        var order  = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(chung.SoKhach);
        TestContext.Out.WriteLine($"Món: {tenMon}; Bàn: {tenBan}");

        Assert.That(order.BamCatVaGuiBep(), Is.EqualTo(chung.CauXacNhanGuiBep), "Phải hỏi xác nhận trước khi gửi bếp.");
        order.XacNhan();
        Assert.That(order.DuongDanHienTai(), Does.Contain("donId="), "Sau khi xác nhận phải mở order vừa lưu.");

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
        new DangNhapPage(driver).DangNhapThanhCong(bep.TenDangNhap, bep.MatKhau);
        manHinhBep = new BepPage(driver).Mo();
        Assert.Multiple(() =>
        {
            Assert.That(manHinhBep.SoTheOrder(), Is.EqualTo(soTheTruoc + 1), "Bếp phải thấy thêm 1 thẻ order.");
            Assert.That(manHinhBep.TenCacMon(), Does.Contain(tenMon), $"Bếp phải thấy món '{tenMon}'.");
        });
    }

    [Test]
    public void OD_02_HuyXacNhan_KhongGuiOrder()
    {
        var phucVu = DuLieuTest.TaiKhoanCua("PhucVu");
        new DangNhapPage(driver).DangNhapThanhCong(phucVu.TenDangNhap, phucVu.MatKhau);

        // Mốc giờ lấy từ máy chủ SQL để đếm order phát sinh sau thao tác.
        var moc = CoSoDuLieu.GioMayChu();
        var monChoBepTruoc = CoSoDuLieu.DemMonChoBep();

        var order = new PhucVuPage(driver).MoOrderMoi();
        order.ChonMonDauTien();
        order.ChonBanTrongDauTien(DuLieuTest.Chung.SoKhach);
        order.BamCatVaGuiBep();
        order.HuyXacNhan();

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
