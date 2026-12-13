using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W12 – Chạy bàn giao món (UC11). Bản rút gọn: luồng Thuận + N1. N2 (Chạy bàn mở trang Quản lý) thuộc nhóm phân quyền (PhanQuyenTests).
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W12Tests : BaseTest
{
    [Test]
    [Workflow("W12", "W12-T", "UC11")]
    [Description("Bếp xong món: màn hình Chạy bàn hiện món kèm tên bàn; Phục vụ ghi nhận mang ra thì món rời màn hình Chạy bàn.")]
    public void W12_T_ChayBanGiaoMon()
    {
        var (donId, tenBan) = TaoOrderGuiBep(out var dong);
        try
        {
            // Bước 1: Bếp xong món
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            Buoc($"Bước 1: Bếp bấm Xong món {dong.Ten}. Hỏi: \"{bep.BamXongDongMon(donId, dong.Id)}\"");
            bep.DongYVaChoTaiTrang();

            DangNhapVaiTro("ChayBan");
            var chayBan = new ChayBanPage(driver).Mo();
            ChupBuoc("Bước 1: Màn hình Chạy bàn");
            var dsCho = chayBan.MonChoMangRa();
            var mon = dsCho.FirstOrDefault(x => x.Id == dong.Id);
            Assert.Multiple(() =>
            {
                Assert.That(mon.Id, Is.EqualTo(dong.Id), $"Màn hình Chạy bàn không có món {dong.Ten}.");
                Assert.That(mon.Ban, Is.EqualTo(tenBan), "Màn hình Chạy bàn ghi sai tên bàn.");
                Assert.That(mon.SoLuong, Is.EqualTo(dong.SoLuong), "Màn hình Chạy bàn ghi sai số phần.");
            });
            Buoc($"Bước 1: Chạy bàn thấy {mon.Ten} × {mon.SoLuong} – {mon.Ban}");

            // Bước 2: Phục vụ ghi nhận mang ra
            DangNhapVaiTro("PhucVu");
            var order = new PhucVuPage(driver).MoTraMon();
            var truoc = order.DuongDanHienTai();
            Buoc($"Bước 2: Phục vụ bấm Trả món {dong.Ten}. Hỏi: \"{order.BamTraMon(dong.Id)}\"");
            order.DongYVaChoTaiTrang();
            ChupBuoc("Bước 2: Đã ghi nhận món mang ra");
            KiemTra.ThongBaoVaHanhDong("Đã ghi nhận món mang ra bàn.", HanhDong.OLai(truoc),
                order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));

            DangNhapVaiTro("ChayBan");
            Assert.That(new ChayBanPage(driver).Mo().MonChoMangRa().Any(x => x.Id == dong.Id), Is.False,
                "Món đã mang ra mà vẫn nằm trên màn hình Chạy bàn.");
            var sau = CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id);
            Assert.That(sau.TrangThai, Is.EqualTo("Đã trả"), "SQL: món chưa chuyển sang Đã trả.");
            ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: {sau.TrangThai}; không còn trên /ChayBan/DanhSach");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }

    [Test]
    [Workflow("W12", "W12-N1", "UC11")]
    [Description("Món Bếp chưa làm xong: không hiện trên màn hình Chạy bàn và màn hình Trả món của Phục vụ.")]
    public void W12_N1_MonChuaXongKhongHien()
    {
        var (donId, _) = TaoOrderGuiBep(out var dong);
        try
        {
            DangNhapVaiTro("ChayBan");
            var coTrenChayBan = new ChayBanPage(driver).Mo().MonChoMangRa().Any(x => x.Id == dong.Id);
            DangNhapVaiTro("PhucVu");
            var order = new PhucVuPage(driver).MoTraMon();
            var coTrenTraMon = order.CoDongTraMon(dong.Id);
            ChupBuoc("Màn hình Trả món khi món chưa xong");
            const string khongHien = "Món không hiện trên Chạy bàn và Trả món";
            KiemTra.ThongBaoVaHanhDong("(không có)", khongHien, "(không có)",
                !coTrenChayBan && !coTrenTraMon ? khongHien
                : $"Món hiện trên {(coTrenChayBan ? "Chạy bàn" : "")}{(coTrenChayBan && coTrenTraMon ? " và " : "")}{(coTrenTraMon ? "Trả món" : "")}");
            Assert.That(CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id).TrangThai, Is.EqualTo("Chờ chế biến"),
                "SQL: món phải vẫn Chờ chế biến.");
            ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: Chờ chế biến; không có trên /ChayBan/DanhSach và /PhucVu/TraMon");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }

    /// <summary>Phục vụ lập order 1 món, Cất và gửi bếp; trả về mã order, tên bàn như màn hình Chạy bàn ghi ("Bàn 3 - Tầng 1").</summary>
    private (int DonId, string TenBan) TaoOrderGuiBep(out DongMonSql dong)
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, món {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        dong = CoSoDuLieu.DocDongMon(donId).First();
        var ban = tenBan.Split(" (")[0];   // "Bàn 3 - Tầng 1 (4 chỗ)" → "Bàn 3 - Tầng 1"
        return (donId, ban);
    }
}
