using System.ComponentModel.DataAnnotations;

namespace QuanLyNhaHangMVC.Models;

// Quy định giữ bàn cho đặt chỗ, do Quản lý tự thiết lập (Danh mục › Chức năng nhân viên › Lễ tân).
// Ba mốc thời gian (đơn vị phút):
//  - PhutDungBan: thời gian một lượt khách ngồi ăn, dùng để không xếp hai khách chồng giờ vào một bàn.
//  - PhutChoBao: quá giờ hẹn bao nhiêu phút mà khách chưa đến thì Sổ đặt chỗ tô đỏ nhạt để Lễ tân gọi khách.
//  - PhutGiuToiDa: quá giờ hẹn bao nhiêu phút thì nhả bàn cho khách khác.
// Ràng buộc: 0 < PhutChoBao < PhutGiuToiDa < PhutDungBan.
// Quy định mặc định (LaMacDinh) không có khung giờ, áp dụng khi giờ hẹn không rơi vào khung nào.
public class QuyDinhGiuBan
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string Ten { get; set; } = "";
    public int PhutDungBan { get; set; } = 120;
    public int PhutChoBao { get; set; } = 5;
    public int PhutGiuToiDa { get; set; } = 30;
    public bool LaMacDinh { get; set; }
    public bool DangApDung { get; set; } = true;
    [StringLength(250)] public string? GhiChu { get; set; }
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
    public List<KhungGioGiuBan> CacKhungGio { get; set; } = new();
}

// Một dòng khung giờ của quy định: các thứ trong tuần và khoảng giờ áp dụng.
// CacThu lưu mã thứ cách nhau bởi dấu phẩy, ví dụ "T2,T3,T4,T5,T6" hoặc "T7,CN".
public class KhungGioGiuBan
{
    public int Id { get; set; }
    public int QuyDinhGiuBanId { get; set; }
    public QuyDinhGiuBan? QuyDinh { get; set; }
    [Required, StringLength(30)] public string CacThu { get; set; } = "";
    public TimeOnly TuGio { get; set; }
    public TimeOnly DenGio { get; set; }
}

// Dữ liệu trang Danh mục › Chức năng nhân viên.
public class ChucNangNhanVienTrang
{
    // Mã vai trò đang xem: LeTan, PhucVu, Bep, ChayBan, ThuNgan.
    public string VaiTro { get; set; } = "LeTan";
    public string TenVaiTro { get; set; } = "Lễ tân";
    // Chỉ dùng cho Lễ tân: danh sách quy định giữ bàn kèm khung giờ.
    public List<QuyDinhGiuBan> DsQuyDinhGiuBan { get; set; } = [];
    // Chỉ dùng cho Thu ngân: hình thức thanh toán (thẻ, tài khoản QR) và thiết lập thu tiền.
    public List<DongTheNganHang> DsThe { get; set; } = [];
    public CauHinhThuNgan CauHinhThuNgan { get; set; } = new();
    public string MaTheGoiY { get; set; } = "";
    public int ThuTuTheGoiY { get; set; } = 1;
    // Chỉ dùng cho Thu ngân: danh sách ca làm việc (Thu ngân chọn khi mở ca).
    public List<QuanLyNhaHangMVC.Util.CaLamViecUtil.Ca> DsCa { get; set; } = [];
    // Chỉ dùng cho Phục vụ: số phút cho phép hủy món sau khi gửi Bếp/Bar và lần cập nhật cuối.
    public int PhutHuyMon { get; set; } = QuanLyNhaHangMVC.Util.BanHang.HuyMonUtil.PhutMacDinh;
    public DateTime? PhutHuyMonCapNhatLuc { get; set; }
}

public sealed record DongTheNganHang(int Id, string Ma, string Ten, string Loai, string? NganHang, string? SoTaiKhoan,
    string? ChuTaiKhoan, int ThuTu, bool DangDung, string? GhiChu, string? AnhQr, int SoGiaoDich);
