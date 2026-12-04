using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyNhaHangMVC.Models;

// Nguyên liệu thuộc một nhà hàng; số tồn được tính từ phiếu kho để tránh lưu trùng.
public class NguyenVatLieu
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string Ma { get; set; } = "";
    [Required, StringLength(150)] public string Ten { get; set; } = "";
    [Required, StringLength(30)] public string DonVi { get; set; } = "kg";
    [StringLength(30)] public string? DonViQuyDoi { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal TyLeQuyDoi { get; set; } = 1m;
    [Column(TypeName = "decimal(18,2)")] public decimal GiaDonVi { get; set; }
    [NotMapped] public decimal TonHienTai { get; set; }
    // Danh mục › Nguyên vật liệu kiểu CUKCUK: tính chất, nhóm, kho ngầm định, hạn sử dụng, tồn tối thiểu, ngừng theo dõi.
    [StringLength(30)] public string TinhChat { get; set; } = "Nguyên vật liệu";
    public int? NhomNguyenVatLieuId { get; set; }
    public int? KhoNgamDinhId { get; set; }
    public int HanSuDung { get; set; }
    [StringLength(10)] public string DonViHanSuDung { get; set; } = "Ngày";
    [Column(TypeName = "decimal(18,3)")] public decimal TonToiThieu { get; set; }
    [StringLength(500)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
    // Nguyên vật liệu đồng bộ từ món Đồ uống đóng chai / Mặt hàng khác / Bán thành phẩm của Thực đơn.
    public int? MonAnId { get; set; }
}

// Danh mục đơn giản có Mã + Tên (Kho, Nhóm NVL, Nhóm khách hàng, Nhóm nhà cung cấp) dùng chung một màn hình.
public interface IDanhMucMaTen
{
    int Id { get; set; }
    string Ma { get; set; }
    string Ten { get; set; }
    string? GhiChu { get; set; }
    bool NgungTheoDoi { get; set; }
}

// Danh mục › Kho: nhà hàng có thể có nhiều kho (Kho tổng, Kho bếp, Kho bar...).
public class Kho : IDanhMucMaTen
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Danh mục › Nhóm nguyên vật liệu.
public class NhomNguyenVatLieu : IDanhMucMaTen
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Danh mục › Đơn vị tính dùng cho nguyên vật liệu (ĐVT chính và đơn vị chuyển đổi).
public class DonViTinh
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Đơn vị chuyển đổi của nguyên vật liệu: 1 DonVi = TyLe (PhepTinh) ĐVT chính. "*" nhân, "/" chia.
public class DonViChuyenDoiNguyenLieu
{
    public int Id { get; set; }
    public int NguyenVatLieuId { get; set; }
    [Required, StringLength(30)] public string DonVi { get; set; } = "";
    [Column(TypeName = "decimal(18,6)")] public decimal TyLe { get; set; } = 1m;
    [Required, StringLength(1)] public string PhepTinh { get; set; } = "*";
    public int ThuTu { get; set; }
}

// Mỗi món có thể tiêu hao nhiều nguyên liệu; lưu định lượng theo đơn vị chính.
public class DinhLuongMon
{
    public int Id { get; set; }
    public int MonAnId { get; set; }
    public MonAn MonAn { get; set; } = null!;
    public int NguyenVatLieuId { get; set; }
    public NguyenVatLieu NguyenVatLieu { get; set; } = null!;
    [Column(TypeName = "decimal(18,6)")] public decimal SoLuong { get; set; }
    // Đơn vị người dùng chọn khi định lượng (Gram, Kg...) và số lượng theo đơn vị đó; SoLuong luôn quy về ĐVT chính.
    [StringLength(30)] public string? DonViNhap { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal? SoLuongNhap { get; set; }
}

// Đơn vị quy đổi chỉ phục vụ cách bán món; không sinh ra bất kỳ giao dịch kho nào.
public class DonViChuyenDoiMon
{
    public int Id { get; set; }
    public int MonAnId { get; set; }
    [Required, StringLength(30)] public string DonVi { get; set; } = "";
    [Column(TypeName = "decimal(18,6)")] public decimal TyLeQuyDoi { get; set; }
}

// Sở thích phục vụ là lựa chọn kèm theo món, ví dụ ít đá hoặc thêm cay.
public class SoThichPhucVuMon
{
    public int Id { get; set; }
    public int MonAnId { get; set; }
    [Required, StringLength(120)] public string Ten { get; set; } = "";
    [Column(TypeName = "decimal(18,2)")] public decimal GiaDieuChinh { get; set; }
}

// Giá theo khung giờ được khai báo riêng để không làm thay đổi giá bán mặc định của món.
public class GiaTheoKhungGio
{
    public int Id { get; set; }
    public int MonAnId { get; set; }
    [Required, StringLength(80)] public string TenKhungGio { get; set; } = "";
    public TimeOnly TuGio { get; set; }
    public TimeOnly DenGio { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal GiaBan { get; set; }
}

// Liên kết nhiều-nhiều giữa combo và những món thành phần.
public class ThanhPhanCombo
{
    public int Id { get; set; }
    public int ComboId { get; set; }
    public MonAn Combo { get; set; } = null!;
    public int MonThanhPhanId { get; set; }
    public MonAn MonThanhPhan { get; set; } = null!;
    public int SoLuong { get; set; } = 1;
    public bool ChoTuyChon { get; set; }
}

// Phiếu nhập/xuất là chứng từ bất biến về mặt lịch sử sau khi đã lưu.
public class PhieuKho
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string SoPhieu { get; set; } = "";
    [Required, StringLength(10)] public string Loai { get; set; } = "Nhập";
    public DateTime Ngay { get; set; } = DateTime.Now;
    [StringLength(500)] public string GhiChu { get; set; } = "";
    [StringLength(30)] public string Nguon { get; set; } = "Thủ công";
    public int? DonHangId { get; set; }
    public int NhanVienId { get; set; }
    // Chứng từ gốc sinh ra phiếu (Nguon = "Mua hàng" → Id phiếu nhập hàng; "Kiểm kê", "Chuyển kho"... dùng ở các mục sau).
    public int? NguonId { get; set; }
    // Lý do xuất kho (hư hỏng, hết hạn sử dụng...), đối tượng nhà cung cấp của phiếu nhập từ mua hàng.
    [StringLength(100)] public string? LyDo { get; set; }
    public int? NhaCungCapId { get; set; }
    public List<ChiTietPhieuKho> ChiTiets { get; set; } = [];
}

// Mỗi dòng ghi một nguyên liệu và số lượng quy về đơn vị chính.
public class ChiTietPhieuKho
{
    public int Id { get; set; }
    public int PhieuKhoId { get; set; }
    public PhieuKho PhieuKho { get; set; } = null!;
    public int NguyenVatLieuId { get; set; }
    public NguyenVatLieu NguyenVatLieu { get; set; } = null!;
    [Column(TypeName = "decimal(18,6)")] public decimal SoLuong { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DonGia { get; set; }
    // Kho chứa dòng này (nhiều kho). Dữ liệu cũ tự gán kho ngầm định của nguyên vật liệu hoặc kho mặc định.
    public int? KhoId { get; set; }
}

// Một nhân viên có thể đảm nhận nhiều quyền, không nhân bản tài khoản.
public class NhanVienVaiTro
{
    public int NhanVienId { get; set; }
    public NhanVien NhanVien { get; set; } = null!;
    [Required, StringLength(30)] public string VaiTro { get; set; } = "";
}

// Thông tin công khai cho một nhà hàng duy nhất.
public class CauHinhNhaHang
{
    public int Id { get; set; } = 1;
    [Required, StringLength(120)] public string Ten { get; set; } = "Enkanomiya";
    [StringLength(250)] public string DiaChi { get; set; } = "";
    [StringLength(25)] public string DienThoai { get; set; } = "";
    [StringLength(150)] public string Email { get; set; } = "";
    [StringLength(10)] public string GioMo { get; set; } = "09:00";
    [StringLength(10)] public string GioDong { get; set; } = "22:00";
    [StringLength(2000)] public string GioiThieu { get; set; } = "Chào mừng đến với nhà hàng Enkanomiya.";
}

// Hội thoại khách và lễ tân, mã tra cứu được tạo ngẫu nhiên và giữ bí mật.
public class HoiThoai
{
    public int Id { get; set; }
    [Required, StringLength(64)] public string MaTraCuu { get; set; } = "";
    [Required, StringLength(100)] public string TenKhach { get; set; } = "";
    [Required, StringLength(25)] public string DienThoai { get; set; } = "";
    [StringLength(100)] public string? Email { get; set; }
    [StringLength(30)] public string TrangThai { get; set; } = "Mới";
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
    public List<TinNhan> TinNhans { get; set; } = [];
}

// Tin nhắn giữ nguyên nội dung và vai trò người gửi để truy vết.
public class TinNhan
{
    public int Id { get; set; }
    public int HoiThoaiId { get; set; }
    public HoiThoai HoiThoai { get; set; } = null!;
    [Required, StringLength(20)] public string VaiTroNguoiGui { get; set; } = "KhachHang";
    [Required, StringLength(2000)] public string NoiDung { get; set; } = "";
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public int? NhanVienId { get; set; }
}

// Nhật ký các thao tác quản trị quan trọng.
public class NhatKyThaoTac
{
    public int Id { get; set; }
    public int? NhanVienId { get; set; }
    [Required, StringLength(50)] public string ChucNang { get; set; } = "";
    [Required, StringLength(300)] public string NoiDung { get; set; } = "";
    public DateTime ThoiGian { get; set; } = DateTime.Now;
}

// Khu vực của một nhà hàng có thể tồn tại trước khi bố trí bàn.
public class KhuVucNhaHang
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Ten { get; set; } = "";
    public int Tang { get; set; } = 1;
}

// Vật thể vẽ trên sơ đồ ngoài bàn: phòng (ô tường trong suốt chứa bàn), cửa vào, cửa thoát hiểm.
// Tọa độ và kích thước lưu theo phần trăm của mặt bằng chuẩn 1600 x 1000 để hiển thị đúng ở mọi màn hình.
public class VatTheSoDo
{
    public int Id { get; set; }
    public int KhuVucId { get; set; }
    public KhuVucNhaHang? KhuVuc { get; set; }
    // "Phong", "CuaVao" hoặc "CuaThoat".
    [Required, StringLength(20)] public string Loai { get; set; } = "Phong";
    [StringLength(50)] public string? Ten { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Rong { get; set; }
    public double Cao { get; set; }
    // Góc xoay của cửa: 0, 90, 180, 270.
    public int Xoay { get; set; }
}


// Danh mục vai trò được quản lý bằng khóa ngoại thay cho chuỗi tự do.
public class VaiTro
{
    [Key, StringLength(30)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
}

// Danh mục › Nhóm khách hàng (VD Khách VIP – mã VIP thay cho cờ VIP cũ).
public class NhomKhachHang : IDanhMucMaTen
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Danh mục › Nhóm nhà cung cấp.
public class NhomNhaCungCap : IDanhMucMaTen
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Danh mục › Nhà cung cấp kiểu CUKCUK: Tổ chức (có người liên hệ) hoặc Cá nhân. Số nợ tối đa / Hạn nợ dùng cho công nợ ở Mua hàng.
public class NhaCungCap
{
    public int Id { get; set; }
    public bool LaCaNhan { get; set; }
    [Required, StringLength(30)] public string Ma { get; set; } = "";
    [Required, StringLength(200)] public string Ten { get; set; } = "";
    [StringLength(255)] public string? DiaChi { get; set; }
    [StringLength(20)] public string? MaSoThue { get; set; }
    [StringLength(20)] public string? DienThoai { get; set; }
    [StringLength(20)] public string? Fax { get; set; }
    [StringLength(100)] public string? Email { get; set; }
    public int? NhomNhaCungCapId { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal SoNoToiDa { get; set; }
    public int HanNo { get; set; }
    [StringLength(30)] public string? SoTaiKhoan { get; set; }
    [StringLength(150)] public string? NganHang { get; set; }
    // Tổ chức: xưng hô của người liên hệ. Cá nhân: xưng hô của chính nhà cung cấp.
    [StringLength(20)] public string? XungHo { get; set; }
    // Chỉ dùng cho Cá nhân: ngày cấp, nơi cấp CCCD (MaSoThue lưu số CCCD).
    public DateTime? NgayCap { get; set; }
    [StringLength(100)] public string? NoiCap { get; set; }
    [StringLength(100)] public string? NguoiLienHe { get; set; }
    [StringLength(100)] public string? ChucDanh { get; set; }
    [StringLength(255)] public string? DiaChiLienHe { get; set; }
    [StringLength(20)] public string? DiDongLienHe { get; set; }
    [StringLength(100)] public string? EmailLienHe { get; set; }
    [StringLength(500)] public string? GhiChu { get; set; }
    public bool NgungTheoDoi { get; set; }
}

// Nguyên vật liệu thường mua của những nhà cung cấp nào (thẻ Nhà cung cấp trong popup NVL).
public class NguyenVatLieuNhaCungCap
{
    public int Id { get; set; }
    public int NguyenVatLieuId { get; set; }
    public int NhaCungCapId { get; set; }
    public int ThuTu { get; set; }
}
