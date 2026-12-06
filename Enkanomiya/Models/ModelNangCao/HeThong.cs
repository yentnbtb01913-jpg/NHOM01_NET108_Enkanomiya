using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyNhaHangMVC.Models;

// Đơn vị hành chính sau sáp nhập (từ 07/2025): 2 cấp Tỉnh/Thành phố → Phường/Xã/Đặc khu, không còn Quận/Huyện.
// Mã lấy đúng theo provinces.open-api.vn phiên bản 2 để đồng bộ. Dữ liệu nạp sẵn khi chạy (Data/DiaChi), Quản lý có thể
// bấm "Đồng bộ địa chỉ" để cập nhật. Đơn vị bị bỏ thì chỉ đánh dấu ngừng dùng, không xóa (chứng từ cũ vẫn tra được).
public class TinhThanh
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)] public int Id { get; set; }
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(40)] public string Loai { get; set; } = "";
    public bool DangDung { get; set; } = true;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}

public class PhuongXa
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)] public int Id { get; set; }
    public int TinhThanhId { get; set; }
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(20)] public string Loai { get; set; } = "";
    public bool DangDung { get; set; } = true;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}

// Thiết lập hệ thống › Mục thu/chi: phân loại khoản thu/chi (tiền điện, tiền nước, thuê mặt bằng...) để báo cáo theo mục.
// Mục đã dùng trên phiếu thì không xóa được, chỉ ngừng dùng.
public class MucThuChi
{
    public const string Thu = "Thu";
    public const string Chi = "Chi";

    public int Id { get; set; }
    [Required, StringLength(30)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [Required, StringLength(10)] public string Loai { get; set; } = Chi;
    [StringLength(250)] public string? DienGiai { get; set; }
    public bool DangDung { get; set; } = true;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}

// Thiết lập hệ thống dạng khóa – giá trị (Thiết lập chung › Thông tin chung, Mua hàng/Bán hàng...).
// Thêm tùy chọn mới không phải sửa cấu trúc bảng; giá trị mặc định nằm ở ThietLapUtil.
public class ThietLapHeThong
{
    [Key, StringLength(100)] public string Ma { get; set; } = "";
    public string GiaTri { get; set; } = "";
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
    public int? NguoiCapNhatId { get; set; }
}

// Thiết lập hệ thống › Quy tắc đánh số chứng từ: tiền tố + độ dài phần số + số tiếp theo cho từng loại chứng từ.
public class QuyTacSoChungTu
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string LoaiChungTu { get; set; } = "";
    [Required, StringLength(100)] public string TenLoai { get; set; } = "";
    [Required, StringLength(10)] public string TienTo { get; set; } = "";
    public int DoDaiSo { get; set; } = 6;
    public int SoTiepTheo { get; set; } = 1;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}

// Dữ liệu trang Thiết lập hệ thống › Thiết lập chung.
public class ThietLapHeThongTrang
{
    public string Tab { get; set; } = "thong-tin-chung";
    public List<MucThuChi> DsMuc { get; set; } = [];
    // Số dòng phiếu quỹ đã dùng từng mục (mục đã dùng không xóa được).
    public Dictionary<int, int> SoLanDungMuc { get; set; } = [];
    public int SoTinh { get; set; }
    public int SoPhuongXa { get; set; }
    public DateTime? DiaChiCapNhatLuc { get; set; }
    public List<QuyTacSoChungTu> DsQuyTac { get; set; } = [];
    public CauHinhNhaHang CauHinh { get; set; } = new();
    public Dictionary<string, string> ThietLap { get; set; } = [];
    // Số lớn nhất đã dùng theo từng tiền tố (để gợi ý, cảnh báo số tiếp theo nhỏ hơn số đã dùng).
    public Dictionary<string, int> SoDaDung { get; set; } = [];
    // Lab 5: cấu hình email gửi OTP / mật khẩu khi nhân viên quên mật khẩu.
    public QuanLyNhaHangMVC.Util.ThuDienTu.EmailUtil.CauHinhEmail? CauHinhEmail { get; set; }
    // Thẻ Kho: danh sách kho (lưới Thêm/Sửa/Xóa) và kho mặc định đang dùng.
    public List<QuanLyNhaHangMVC.Controllers.DanhMucKhoController.DongDanhMuc> DsKho { get; set; } = [];
    public int? KhoMacDinhId { get; set; }
}

// Nhật ký tài khoản (Thiết lập hệ thống › Nhật ký tài khoản): đăng nhập, đăng nhập sai, đăng xuất / hết phiên
// và các thay đổi tài khoản (tạo, sửa hồ sơ, đổi mật khẩu, đổi vai trò, ngừng / làm việc lại, xóa).
// Không gắn khóa ngoại tới NhanViens để vẫn giữ lịch sử khi nhân viên bị xóa (lưu kèm tên đăng nhập, họ tên lúc ghi).
public class NhatKyTaiKhoan
{
    public const string DangNhap = "DangNhap";
    public const string DangNhapSai = "DangNhapSai";
    public const string TaoTaiKhoan = "TaoTaiKhoan";
    public const string SuaThongTin = "SuaThongTin";
    public const string DoiMatKhau = "DoiMatKhau";
    public const string DoiVaiTro = "DoiVaiTro";
    public const string NgungLamViec = "NgungLamViec";
    public const string LamViecLai = "LamViecLai";
    public const string XoaTaiKhoan = "XoaTaiKhoan";
    // Lab 5: quên mật khẩu (gửi OTP), cấp lại mật khẩu qua email, nhân viên tự đổi mật khẩu.
    public const string GuiOtp = "GuiOtp";
    public const string CapLaiMatKhau = "CapLaiMatKhau";
    public const string TuDoiMatKhau = "TuDoiMatKhau";

    public int Id { get; set; }
    public int? NhanVienId { get; set; }
    [StringLength(60)] public string TenDangNhap { get; set; } = "";
    [StringLength(100)] public string? HoTen { get; set; }
    [Required, StringLength(30)] public string SuKien { get; set; } = DangNhap;
    public DateTime ThoiGian { get; set; } = DateTime.Now;
    // Phiên đăng nhập: mã phiên (trong cookie), hoạt động cuối, lúc kết thúc và cách kết thúc (Đăng xuất...).
    [StringLength(36)] public string? MaPhien { get; set; }
    public DateTime? HoatDongCuoi { get; set; }
    public DateTime? KetThucLuc { get; set; }
    [StringLength(30)] public string? CachKetThuc { get; set; }
    public bool GhiNhoDangNhap { get; set; }
    // Thiết bị truy cập.
    [StringLength(45)] public string? DiaChiIp { get; set; }
    [StringLength(60)] public string? TrinhDuyet { get; set; }
    [StringLength(60)] public string? HeDieuHanh { get; set; }
    [StringLength(30)] public string? ThietBi { get; set; }
    [StringLength(400)] public string? UserAgent { get; set; }
    // Lý do đăng nhập sai / nội dung thay đổi; người thực hiện thay đổi (Quản lý).
    [StringLength(400)] public string? ChiTiet { get; set; }
    public int? NguoiThucHienId { get; set; }
}

// Thiết lập hệ thống › Nhập số dư ban đầu: tiền đang có khi bắt đầu dùng phần mềm (quỹ tiền mặt, từng tài khoản tiền gửi).
// Tồn kho đầu kỳ của nguyên vật liệu lưu thành một phiếu nhập kho đặc biệt (Nguồn "Số dư đầu kỳ") để mọi chỗ tính tồn dùng chung.
public class SoDuBanDau
{
    public const string TienMat = "TienMat";
    public const string TienGui = "TienGui";

    public int Id { get; set; }
    [Required, StringLength(10)] public string Loai { get; set; } = TienMat;
    public int? TheNganHangId { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal SoTien { get; set; }
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
    public int? NguoiCapNhatId { get; set; }
}

// Lab 5 – Quên mật khẩu: mỗi lần nhân viên yêu cầu là một phiên OTP.
// Chỉ lưu bản băm của mã OTP (không lưu mã gốc); mã hết hạn sau vài phút và bị khóa khi nhập sai quá số lần cho phép.
public class MaXacThuc
{
    public int Id { get; set; }
    public int NhanVienId { get; set; }
    [Required, StringLength(64)] public string Token { get; set; } = "";
    [Required, StringLength(100)] public string MaBam { get; set; } = "";
    [StringLength(100)] public string Email { get; set; } = "";
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public DateTime HetHanLuc { get; set; }
    public int SoLanSai { get; set; }
    public DateTime? DaDungLuc { get; set; }
    [StringLength(60)] public string? DiaChiIp { get; set; }
}
