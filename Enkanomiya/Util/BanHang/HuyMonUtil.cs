using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Util.BanHang;

// Quy tắc hủy món và hủy Order của Phục vụ (chống thất thoát nguyên liệu):
//  - Món chưa gửi Bếp/Bar: hủy tự do.
//  - Món đã gửi Bếp/Bar: chỉ hủy được trong N phút kể từ lúc gửi (N đặt tại Danh mục › Chức năng nhân viên › Phục vụ, mặc định 15).
//    Quá N phút thì cấm hẳn, Quản lý và Phục vụ như nhau.
//  - Món Bếp/Bar đã làm xong hoặc đã mang ra bàn: không được hủy.
//  - Hủy cả Order: không được khi Order còn món đã gửi Bếp/Bar (đang chờ, đang nấu, đã xong hoặc khách đang ăn).
//    Muốn hủy thì hủy từng món còn trong thời gian cho phép trước.
public static class HuyMonUtil
{
    // Khóa lưu trong bảng ThietLapHeThongs (khai báo mặc định ở ThietLapUtil.CacMuc).
    public const string KhoaPhutHuyMon = "PV.PhutHuyMon";
    public const int PhutMacDinh = 15;
    public const int PhutToiThieu = 1;
    public const int PhutToiDa = 120;

    // Trạng thái món đang ở Bếp/Bar (đã gửi, chưa làm xong).
    public static bool DangOBep(string trangThai) => trangThai is "Chờ chế biến" or "Đang chế biến";

    // Món đã ra khỏi tay Phục vụ: đã gửi bếp và chưa hủy (đang nấu hoặc đang ăn).
    public static bool DaGuiBep(string trangThai) => trangThai is not ("Chưa gửi" or "Đã hủy");

    // Đọc số phút cho phép hủy; giá trị lỗi hoặc ngoài khoảng thì dùng mặc định.
    public static int DocPhut(IReadOnlyDictionary<string, string> thietLap) =>
        thietLap.TryGetValue(KhoaPhutHuyMon, out var v) && int.TryParse(v, out var phut) && phut is >= PhutToiThieu and <= PhutToiDa
            ? phut : PhutMacDinh;

    public static async Task<int> LayPhutAsync(NhaHangDbContext db) => DocPhut(await ThietLapUtil.LayAsync(db));

    // Hạn cuối được hủy của món đã gửi bếp; null khi món chưa gửi hoặc dữ liệu cũ không có giờ gửi.
    public static DateTime? HanHuy(ChiTietDon dong, int phut) =>
        DangOBep(dong.TrangThai) && dong.GuiBepLuc.HasValue ? dong.GuiBepLuc.Value.AddMinutes(phut) : null;

    // Lý do không được hủy món; null nghĩa là được hủy.
    public static string? LyDoKhongHuyMon(ChiTietDon dong, int phut, DateTime bayGio)
    {
        if (dong.TrangThai == "Đã hủy") return "Món này đã được hủy trước đó.";
        if (dong.TrangThai == "Đã trả") return "Món đã mang ra bàn, không được hủy.";
        if (dong.TrangThai == "Đã xong") return "Bếp/Bar đã làm xong món, không được hủy.";
        if (dong.TrangThai == "Chưa gửi") return null;
        // Dữ liệu cũ thiếu giờ gửi bếp thì không tính được hạn, cho hủy như trước đây.
        var han = HanHuy(dong, phut);
        if (han.HasValue && bayGio > han.Value)
            return $"Đã quá {phut} phút kể từ lúc gửi Bếp/Bar (gửi lúc {dong.GuiBepLuc:HH:mm}), không được hủy món.";
        return null;
    }

    // Lý do không được hủy cả Order; null nghĩa là được hủy.
    public static string? LyDoKhongHuyOrder(string trangThaiDon, IEnumerable<ChiTietDon> dsMon)
    {
        if (trangThaiDon == "Đã thanh toán") return "Order đã thanh toán, không được hủy.";
        if (trangThaiDon == "Đã hủy") return "Order đã được hủy trước đó.";
        if (trangThaiDon == "Chờ thanh toán") return "Order đang chờ Thu ngân thanh toán. Hãy thu hồi yêu cầu thanh toán trước.";
        var soMon = dsMon.Count(x => DaGuiBep(x.TrangThai));
        if (soMon > 0)
            return $"Order còn {soMon} món đã gửi Bếp/Bar (đang nấu hoặc khách đang dùng), không được hủy cả Order. "
                + "Hãy hủy từng món còn trong thời gian cho phép trước.";
        return null;
    }
}
