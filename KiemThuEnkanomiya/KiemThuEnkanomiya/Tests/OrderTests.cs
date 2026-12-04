using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;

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

        var order = new PhucVuPage(driver).MoOrderMoi();
        order.ChonMonDauTien();
        order.ChonBanTrongDauTien(DuLieuTest.Chung.SoKhach);
        order.BamCatVaGuiBep();
        order.HuyXacNhan();

        Assert.Multiple(() =>
        {
            Assert.That(order.HopXacNhanDangMo(), Is.False, "Bấm Hủy bỏ thì hộp xác nhận phải đóng.");
            Assert.That(order.DuongDanHienTai(), Does.Not.Contain("donId="), "Đã hủy xác nhận nhưng order vẫn được lưu.");
        });
    }
}
