using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W09 – Hủy món và hủy Order (UC08). Bản rút gọn: luồng Thuận + N5 + N6.
/// N1 (hủy món không có lý do): ô Lý do là danh sách chọn sẵn, không bỏ trống được, kiểm thử thủ công.
/// N2/N3 (món quá thời gian được hủy): đã có ở W00-N3. N4 (Bếp đã làm xong): kiểm thử thủ công theo file Excel.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W09Tests : BaseTest
{
    private const string LyDoHuyMon = "Khách đổi món";
    private const string LyDoHuyOrder = "Khách không đến";

    [Test]
    [Workflow("W09", "W09-T", "UC08")]
    [Description("Hủy món vừa gửi Bếp (còn trong thời gian) có lý do; order không còn món đã gửi thì hủy cả Order: bàn trở về trống.")]
    public void W09_T_HuyMon_HuyOrder()
    {
        var donId = TaoOrderDaGuiBep(out var order);
        var dong = CoSoDuLieu.DocDongMon(donId).First();

        // Bước 1: hủy món
        var truoc = order.DuongDanHienTai();
        Buoc($"Bước 1: Phục vụ bấm ⋮ › Hủy món {dong.Ten}, chọn lý do \"{LyDoHuyMon}\". Hỏi: \"{order.HuyMon(dong.Id, LyDoHuyMon)}\"");
        order.DongYVaChoTaiTrang();
        ChupBuoc("Bước 1: Đã hủy món");
        KiemTra.ThongBaoVaHanhDong($"Đã hủy món với lý do: {LyDoHuyMon}", HanhDong.OLai(truoc),
            order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        var sau = CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id);
        Assert.Multiple(() =>
        {
            Assert.That(sau.TrangThai, Is.EqualTo("Đã hủy"), "SQL: món chưa chuyển sang Đã hủy.");
            Assert.That(CoSoDuLieu.LyDoHuyMon(dong.Id), Is.EqualTo(LyDoHuyMon), "SQL: lý do hủy món không đúng.");
        });
        ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: Đã hủy, lý do \"{LyDoHuyMon}\"");

        // Bước 2: hủy cả Order
        Buoc($"Bước 2: Order không còn món đã gửi, bấm Hủy bỏ, chọn lý do \"{LyDoHuyOrder}\". Hỏi: \"{order.HuyOrder(donId, LyDoHuyOrder)}\"");
        order.DongYVaChoTaiTrang();
        ChupBuoc("Bước 2: Đã hủy Order");
        // Màn order và danh sách order cùng đường dẫn /PhucVu, khác nhau ở tham số donId.
        const string veDanhSach = "Đóng màn order, về danh sách Order (/PhucVu)";
        var sauHuy = order.DuongDanHienTai();
        KiemTra.ThongBaoVaHanhDong("Đã hủy Order và lưu lý do.", veDanhSach,
            order.ThongBaoMayChu(), HanhDong.DuongDanGon(sauHuy) == "/PhucVu" && !sauHuy.Contains("donId=") ? veDanhSach : HanhDong.TuDuongDan(truoc, sauHuy));
        var don = CoSoDuLieu.DocDonHang(donId)!;
        Assert.Multiple(() =>
        {
            Assert.That(don.TrangThai, Is.EqualTo("Đã hủy"), "SQL: order chưa chuyển sang Đã hủy.");
            Assert.That(CoSoDuLieu.LyDoHuyDon(donId), Is.EqualTo(LyDoHuyOrder), "SQL: lý do hủy order không đúng.");
        });
        ReportRun.GhiKiemChung($"DonHangs #{donId}: Đã hủy, lý do \"{LyDoHuyOrder}\"");
    }

    [Test]
    [Workflow("W09", "W09-N5", "UC08")]
    [Description("Order còn món đã gửi Bếp/Bar: nút Hủy bỏ (hủy cả Order) bị khóa, rê chuột thấy lý do; order vẫn Đang phục vụ.")]
    public void W09_N5_HuyOrderConMonDaGuiBep()
    {
        var donId = TaoOrderDaGuiBep(out var order);
        try
        {
            var (biKhoa, goiY) = order.TrangThaiNutHuyOrder(donId);
            ChupBuoc("Nút Hủy bỏ bị khóa");
            const string khoa = "Nút Hủy bỏ khóa, order vẫn Đang phục vụ";
            KiemTra.ThongBaoVaHanhDong(
                "Order còn 1 món đã gửi Bếp/Bar (đang nấu hoặc khách đang dùng), không được hủy cả Order. Hãy hủy từng món còn trong thời gian cho phép trước.",
                khoa, goiY, biKhoa ? khoa : "Nút Hủy bỏ vẫn bấm được");
            var don = CoSoDuLieu.DocDonHang(donId)!;
            Assert.That(don.TrangThai, Is.EqualTo("Đang phục vụ"), "SQL: order phải giữ trạng thái Đang phục vụ.");
            ReportRun.GhiKiemChung($"DonHangs #{donId}: vẫn {don.TrangThai}");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }

    [Test]
    [Workflow("W09", "W09-N6", "UC08")]
    [Description("Order đang Chờ thanh toán: nút Hủy bỏ bị khóa, rê chuột thấy phải thu hồi yêu cầu thanh toán trước.")]
    public void W09_N6_HuyOrderDangChoThanhToan()
    {
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        try
        {
            var order = new PhucVuPage(driver).MoOrder(donId);
            var (biKhoa, goiY) = order.TrangThaiNutHuyOrder(donId);
            ChupBuoc("Nút Hủy bỏ bị khóa");
            const string khoa = "Nút Hủy bỏ khóa, order vẫn Chờ thanh toán";
            KiemTra.ThongBaoVaHanhDong("Order đang chờ Thu ngân thanh toán. Hãy thu hồi yêu cầu thanh toán trước.",
                khoa, goiY, biKhoa ? khoa : "Nút Hủy bỏ vẫn bấm được");
            var don = CoSoDuLieu.DocDonHang(donId)!;
            Assert.That(don.TrangThai, Is.EqualTo("Chờ thanh toán"), "SQL: order phải giữ trạng thái Chờ thanh toán.");
            ReportRun.GhiKiemChung($"DonHangs #{donId}: vẫn {don.TrangThai}");
        }
        finally
        {
            ThuTienDonDep(donId);
        }
    }

    /// <summary>Phục vụ lập order 1 món, Cất và gửi bếp; trả về mã order (trang đang mở order đó).</summary>
    private int TaoOrderDaGuiBep(out PhucVuPage order)
    {
        DangNhapVaiTro("PhucVu");
        order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, món {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        return order.DonIdHienTai();
    }
}
