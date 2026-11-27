namespace QuanLyNhaHangMVC.Models;

// Dữ liệu cho màn hình Lễ tân gồm 3 tab: Sổ đặt chỗ, Chờ xếp bàn, Khách sắp đến.
public class LeTanTrang
{
    // "so" = Sổ đặt chỗ, "cho-xep" = Chờ xếp bàn, "sap-den" = Khách sắp đến.
    public string Tab { get; set; } = "so";
    // Bộ lọc thời gian của Sổ đặt chỗ: hom-nay, ngay-mai, 7-ngay, tu-hom-nay, tat-ca.
    public string ThoiGian { get; set; } = "tu-hom-nay";
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public List<DatCho> DanhSach { get; set; } = [];
    // Số phiếu ở hai tab còn lại, hiện thành huy hiệu trên tab.
    public int SoChoXepBan { get; set; }
    public int SoSapDen { get; set; }
    // Thực đơn cho popup Xem thực đơn (chỉ món đang bán, hiện trên thực đơn).
    public List<MonAn> ThucDon { get; set; } = [];
    // Quy định giữ bàn do Quản lý thiết lập, dùng để tô đỏ phiếu quá giờ và báo bàn đã nhả.
    public QuanLyNhaHangMVC.Util.QuyDinhGiuBanUtil.BoQuyDinh? QuyDinh { get; set; }
    // Số khách đã quá giờ hẹn (cộng thời gian chờ) mà chưa đến, hiện thành dòng nhắc trên Sổ đặt chỗ.
    public int SoQuaGio { get; set; }
}

// Một dòng món đặt trước gửi lên từ popup Xem thực đơn.
public class MonDatTruocGui
{
    public int MonId { get; set; }
    public int SoLuong { get; set; }
    public string? GhiChu { get; set; }
}
