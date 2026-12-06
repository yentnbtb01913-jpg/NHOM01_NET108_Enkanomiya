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
    // Mục 3 – Kho: loại chứng từ hiển thị ở lưới (Xuất kho bán hàng, Hủy nguyên vật liệu, Chuyển kho, Nhập kho do hủy hóa đơn...).
    // Phiếu cũ để trống thì tự suy ra từ Loai + Nguon (KhoHang.PhieuKhoUtil.TenLoaiChungTu).
    [StringLength(60)] public string? LoaiChungTu { get; set; }
    // Đối tượng nhận (phiếu xuất): NhanVien | NhaCungCap | KhachHang + Id; tên và địa chỉ lưu lại lúc lập phiếu.
    [StringLength(20)] public string? DoiTuongLoai { get; set; }
    public int? DoiTuongId { get; set; }
    [StringLength(200)] public string? DoiTuong { get; set; }
    [StringLength(255)] public string? DiaChi { get; set; }
    [StringLength(100)] public string? ThamChieu { get; set; }
    // Phiếu chuyển kho: nhân viên vận chuyển.
    public int? NguoiVanChuyenId { get; set; }
    public DateTime? CapNhatLuc { get; set; }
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
    // Phiếu chuyển kho: KhoId là kho xuất, KhoNhapId là kho nhập (tồn trừ ở kho xuất, cộng ở kho nhập).
    public int? KhoId { get; set; }
    public int? KhoNhapId { get; set; }
    // Đơn vị và số lượng người dùng nhập (có thể là đơn vị chuyển đổi); SoLuong luôn quy về ĐVT chính.
    [StringLength(30)] public string? DonViNhap { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal? SoLuongNhap { get; set; }
    public DateTime? HanSuDung { get; set; }
    [StringLength(250)] public string? GhiChu { get; set; }
    public int ThuTu { get; set; }
}

// Tài liệu đính kèm của phiếu xuất kho / chuyển kho (ảnh, PDF) – lưu ngoài wwwroot giống phiếu nhập hàng.
public class TepPhieuKho
{
    public int Id { get; set; }
    public int PhieuKhoId { get; set; }
    [Required, StringLength(200)] public string TenGoc { get; set; } = "";
    [Required, StringLength(300)] public string DuongDan { get; set; } = "";
    public long KichThuoc { get; set; }
    public DateTime TaiLuc { get; set; } = DateTime.Now;
}

// Mục 3 – Kho › Kiểm kê kho (kiểu CUKCUK): biên bản kiểm kê một kho tính đến hết ngày DenNgay.
// Trạng thái không lưu mà suy ra: còn phiếu kho Nguon = "Kiểm kê", NguonId = Id → "Đã xử lý";
// ngược lại có dòng chênh lệch → "Chưa xử lý", không có → "Không có chênh lệch" (KhoHang.KiemKeKhoUtil).
public class KiemKeKho
{
    public int Id { get; set; }
    [Required, StringLength(50)] public string SoPhieu { get; set; } = "";
    public int KhoId { get; set; }
    // Kiểm kê đến ngày: số "Theo sổ" = tồn của kho tính đến hết ngày này.
    public DateTime DenNgay { get; set; }
    // Ngày giờ kiểm kê (ngày giờ của phiếu xuất / nhập xử lý chênh lệch).
    public DateTime Ngay { get; set; } = DateTime.Now;
    [StringLength(255)] public string? MucDich { get; set; }
    [StringLength(1000)] public string? KetLuan { get; set; }
    public int NguoiLapId { get; set; }
    public DateTime? CapNhatLuc { get; set; }
    public List<ChiTietKiemKeKho> ChiTiets { get; set; } = [];
    public List<ThanhVienKiemKeKho> ThanhViens { get; set; } = [];
}

// Một dòng nguyên vật liệu kiểm kê (ĐVT chính). Chênh lệch = KiemKe - TheoSo; DonGia = giá bình quân lúc cất (tính giá trị).
public class ChiTietKiemKeKho
{
    public int Id { get; set; }
    public int KiemKeKhoId { get; set; }
    public int NguyenVatLieuId { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal TheoSo { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal KiemKe { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DonGia { get; set; }
    [StringLength(250)] public string? NguyenNhan { get; set; }
    public int ThuTu { get; set; }
}

// Thẻ "Thành viên tham gia" của biên bản kiểm kê. NhanVienId chỉ để chọn nhanh; họ tên lưu lại lúc lập.
public class ThanhVienKiemKeKho
{
    public int Id { get; set; }
    public int KiemKeKhoId { get; set; }
    public int? NhanVienId { get; set; }
    [Required, StringLength(100)] public string HoTen { get; set; } = "";
    [StringLength(100)] public string? ChucDanh { get; set; }
    [StringLength(150)] public string? DaiDien { get; set; }
    public int ThuTu { get; set; }
}

// Tài liệu đính kèm của biên bản kiểm kê (lưu App_Data/kho).
public class TepKiemKeKho
{
    public int Id { get; set; }
    public int KiemKeKhoId { get; set; }
    [Required, StringLength(200)] public string TenGoc { get; set; } = "";
    [Required, StringLength(300)] public string DuongDan { get; set; } = "";
    public long KichThuoc { get; set; }
    public DateTime TaiLuc { get; set; } = DateTime.Now;
}

// Dòng món (ChiTietDon) của hóa đơn nào đã được xét xuất kho bán hàng – mỗi dòng món chỉ xuất kho một lần.
// PhieuKhoId = phiếu xuất kho đã trừ nguyên vật liệu của dòng; null = đã xét tự động nhưng món chưa có định lượng
// (vẫn chọn được ở "Chọn món đã bán") hoặc phiếu xuất đã bị xóa.
public class XuatKhoHoaDon
{
    public int Id { get; set; }
    public int HoaDonId { get; set; }
    public int ChiTietDonId { get; set; }
    public int? PhieuKhoId { get; set; }
    // Số lượng món đã tính khi xuất kho (để nhập lại đúng khi hủy hóa đơn).
    public int SoLuongMon { get; set; }
    public DateTime Luc { get; set; } = DateTime.Now;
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
