using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W10 – Kiểm đồ và yêu cầu thanh toán (UC09). Bản rút gọn: luồng Thuận.
/// Điểm dừng ⏸ "Tiếp tục thanh toán hay thu hồi?" chạy ở Trợ lý AI (project TroLyAI).
/// N1 (trả lại nhiều hơn đã gọi): ô số lượng có giới hạn tối đa, trình duyệt chặn trước khi gửi.
/// N2, N3 (gửi yêu cầu lần 2, gửi món khi Chờ thanh toán): màn order khóa các nút này. N4 (thu hồi khi đã nhận tiền):
/// kiểm thử thủ công theo file Excel.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W10Tests : BaseTest
{
    [Test]
    [Workflow("W10", "W10-T", "UC09")]
    [Description("Order gọi 5 phần một món: Kiểm đồ khách trả lại 2, rồi yêu cầu thanh toán: order sang Chờ thanh toán.")]
    public void W10_T_KiemDo_YeuCauThanhToan()
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien(5);
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, 5 × {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        try
        {
            var dong = CoSoDuLieu.DocDongMon(donId).First();
            Assert.That(dong.SoLuong, Is.EqualTo(5), "Chuẩn bị: order phải có 5 phần món.");

            // Bước 1: Kiểm đồ
            Buoc($"Bước 1: Phục vụ mở Kiểm đồ ở danh sách Order, nhập khách trả lại 2 {dong.Ten}. Hỏi: \"{order.KiemDoTuDanhSach(donId, dong.Id, 2)}\"");
            var truoc = order.DuongDanHienTai();
            order.DongYVaChoTaiTrang();
            ChupBuoc("Bước 1: Đã kiểm đồ");
            var ma = CoSoDuLieu.DocDonHang(donId)!.Ma;
            KiemTra.ThongBaoVaHanhDong($"Đã kiểm đồ Order #{ma}.", HanhDong.OLai(truoc),
                order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
            Assert.That(CoSoDuLieu.SoLuongTraLai(dong.Id), Is.EqualTo(2), "SQL: số lượng trả lại phải là 2.");
            ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: đã gọi 5, trả lại 2, tính tiền 3");

            // Bước 2: Yêu cầu thanh toán
            order.MoOrder(donId);
            truoc = order.DuongDanHienTai();
            Buoc($"Bước 2: Phục vụ bấm Yêu cầu thanh toán. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
            order.DongYVaChoTaiTrang();
            ChupBuoc("Bước 2: Order chuyển sang Chờ thanh toán");
            KiemTra.ThongBaoVaHanhDong("Đã chuyển yêu cầu thanh toán tới Thu ngân.", HanhDong.OLai(truoc),
                order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
            var don = CoSoDuLieu.DocDonHang(donId)!;
            Assert.That(don.TrangThai, Is.EqualTo("Chờ thanh toán"), "SQL: order chưa chuyển sang Chờ thanh toán.");
            ReportRun.GhiKiemChung($"DonHangs #{donId}: {don.TrangThai}");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }
}
