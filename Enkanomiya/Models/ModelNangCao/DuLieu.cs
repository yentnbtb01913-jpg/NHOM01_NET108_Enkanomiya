using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyNhaHangMVC.Models;

// Ten file va ten lop Viet khong dau, nhan hien thi dung tieng Viet co dau.
public class NhanVien
{
    public int Id { get; set; }
    [Required, StringLength(60)] public string TenDangNhap { get; set; } = "";
    [Required] public string MatKhauHash { get; set; } = "";
    [Required, StringLength(100)] public string HoTen { get; set; } = "";
    [Required, StringLength(30)] public string VaiTro { get; set; } = "";
    public bool DangLamViec { get; set; } = true;
    public string? DienThoai { get; set; }
    public string? Email { get; set; }
    // Lab 5: đăng nhập bằng mật khẩu được cấp lại qua email thì bắt đổi mật khẩu trước khi làm việc.
    public bool PhaiDoiMatKhau { get; set; }
    // Hồ sơ nhân viên (Danh mục › Nhân viên, kiểu lưới Thực đơn). Mã NV dùng làm "Đối tượng" trên phiếu chi.
    [StringLength(20)] public string? MaNhanVien { get; set; }
    [StringLength(10)] public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    // Địa chỉ 2 cấp sau sáp nhập: lưu cả mã lẫn tên lúc lưu (đơn vị đổi tên sau này hồ sơ vẫn đúng) + chuỗi đầy đủ.
    public int? MaTinh { get; set; }
    [StringLength(100)] public string? TenTinh { get; set; }
    public int? MaXa { get; set; }
    [StringLength(100)] public string? TenXa { get; set; }
    [StringLength(200)] public string? DuongPho { get; set; }
    [StringLength(420)] public string? DiaChi { get; set; }
    // Giấy tờ (không bắt buộc, chỉ Quản lý xem; lưới chỉ hiện 4 số cuối).
    [StringLength(12)] public string? SoCccd { get; set; }
    public DateTime? NgayCapCccd { get; set; }
    [StringLength(150)] public string? NoiCapCccd { get; set; }
    public DateTime? CapNhatLuc { get; set; }
}
public class BanAn
{
    public int Id { get; set; }
    public int SoBan { get; set; }
    public int Tang { get; set; } = 1;
    public int SoCho { get; set; } = 4;
    public string KhuVuc { get; set; } = "T1";
    // Khóa ngoại tới danh mục khu vực; giữ tên khu vực cũ để tương thích dữ liệu.
    public int? KhuVucId { get; set; }
    public KhuVucNhaHang? KhuVucLienKet { get; set; }
    // Vị trí bàn trên sơ đồ một nhà hàng.
    public double ToaDoX { get; set; }
    public double ToaDoY { get; set; }
    public string HinhDang { get; set; } = "Vuong";
}
public class MonAn
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string Ten { get; set; } = "";
    [StringLength(60)] public string Nhom { get; set; } = "Món ăn";
    [Column(TypeName="decimal(18,2)")] public decimal Gia { get; set; }
    public string DonVi { get; set; } = "Suất";
    public string? Anh { get; set; }
    public string KhuCheBien { get; set; } = "Bếp";
    public bool HetMon { get; set; }
    public bool DangBan { get; set; } = true;
    // Phân loại theo biểu mẫu CUKCUK; không bổ sung công tắc trạng thái kinh doanh.
    [StringLength(50)] public string? MaMon { get; set; }
    [StringLength(120)] public string? TenNgonNguKhac { get; set; }
    [StringLength(50)] public string? MaVach { get; set; }
    public int ThuTuHienThi { get; set; }
    public string LoaiMon { get; set; } = "Món ăn";
    public string? LoaiDoUong { get; set; }
    public string? MoTa { get; set; }
    public string? LoaiCombo { get; set; }
    public bool LaMonDacTrung { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal GiaVon { get; set; }
    public bool ThayDoiTheoThoiGia { get; set; }
    public bool DieuChinhGiaTuDo { get; set; }
    [StringLength(100)] public string? NhomNganhNghe { get; set; }
    public bool KhongHienThiTrenThucDon { get; set; }
    // Ngừng bán (CUKCUK): món vẫn trong danh mục nhưng ẩn khỏi màn order, đặt món trước và website khách. Khác DangBan=false (đã xóa).
    public bool NgungBan { get; set; }
    public bool LaBanThanhPham { get; set; }
    // Website khách hàng › Trang thực đơn: Quản lý tự tick món nào lên web (tách riêng với "Không hiển thị trên thực đơn" của máy order).
    public bool HienTrenWeb { get; set; }
}
public class KhachHang
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Ten { get; set; } = "";
    public string? DienThoai { get; set; }
    [StringLength(100)] public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public bool VIP { get; set; }
    // Danh mục › Khách hàng kiểu CUKCUK. VIP được tính lại theo nhóm có mã VIP.
    [StringLength(30)] public string? Ma { get; set; }
    public int? NhomKhachHangId { get; set; }
    [StringLength(20)] public string? CCCD { get; set; }
    [StringLength(20)] public string? SoHoChieu { get; set; }
    public DateTime? NgaySinh { get; set; }
    [StringLength(10)] public string? GioiTinh { get; set; }
    [StringLength(100)] public string? NgheNghiep { get; set; }
    [StringLength(200)] public string? TenCongTy { get; set; }
    [StringLength(20)] public string? MaSoThue { get; set; }
    [StringLength(20)] public string? MaDonViQhns { get; set; }
    [StringLength(500)] public string? GhiChu { get; set; }
}
public class DatCho
{
    public int Id { get; set; }
    public int? KhachHangId { get; set; }
    public KhachHang? KhachHang { get; set; }
    public DateTime GioDen { get; set; }
    public int SoNguoi { get; set; }
    public int? BanAnId { get; set; }
    public BanAn? BanAn { get; set; }
    public string YeuCau { get; set; } = "";
    public string MonDatTruoc { get; set; } = "";
    public string TrangThai { get; set; } = "Chờ xếp bàn";
    [Column(TypeName="decimal(18,2)")] public decimal TienCoc { get; set; }
    public bool DaGuiBep { get; set; }
    public List<ChiTietDatCho> ChiTietMon { get; set; } = [];
    // Nguồn tạo phiếu: "Web" (khách tự đặt) hoặc "Lễ tân" (nhập tại quầy/điện thoại).
    [StringLength(20)] public string NguonDat { get; set; } = "Lễ tân";
    // Lý do hủy, ví dụ "Khách báo hủy" hoặc "Khách không đến".
    [StringLength(250)] public string? LyDoHuy { get; set; }
    // Giờ khách thực tế nhận bàn; khác giờ hẹn GioDen.
    public DateTime? NhanBanLuc { get; set; }
    // Số tiền cọc Lễ tân yêu cầu; TienCoc là số Thu ngân đã thực thu (trừ phần đã hoàn).
    [Column(TypeName="decimal(18,2)")] public decimal TienCocYeuCau { get; set; }
    // Cách xử lý cọc khi hủy: "Giữ cọc", "Chờ hoàn cọc", "Đã hoàn cọc". Null khi chưa phát sinh.
    [StringLength(20)] public string? XuLyCoc { get; set; }
}
public class ChiTietDatCho
{
    public int Id { get; set; }
    public int DatChoId { get; set; }
    public DatCho DatCho { get; set; } = null!;
    public int MonAnId { get; set; }
    public MonAn MonAn { get; set; } = null!;
    public int SoLuong { get; set; } = 1;
    // Ghi chú nhanh cho từng món đặt trước, ví dụ "ít cay", "mang ra sau".
    [StringLength(250)] public string? GhiChu { get; set; }
}
public class DonHang
{
    public int Id { get; set; }
    public string Ma { get; set; } = "";
    public int? BanAnId { get; set; }
    public BanAn? BanAn { get; set; }
    public int? DatChoId { get; set; }
    public DatCho? DatCho { get; set; }
    public int? KhachHangId { get; set; }
    public KhachHang? KhachHang { get; set; }
    public int SoNguoi { get; set; } = 1;
    public bool MangVe { get; set; }
    public string TrangThai { get; set; } = "Đang phục vụ";
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public DateTime? ThanhToanLuc { get; set; }
    public int NhanVienId { get; set; }
    public NhanVien? NhanVien { get; set; }
    public string? LyDoHuy { get; set; }
    // Ghép order: order này đã được ghép vào order nào (trạng thái "Đã ghép"). Bàn của order
    // vẫn được giữ cho đến khi order chính thanh toán hoặc bị hủy. Xem GhepOrderUtil.
    public int? GhepVaoDonId { get; set; }

    // --- Liên kết Phục vụ ↔ Thu ngân: theo dõi yêu cầu thanh toán ---
    // Thời điểm nhân viên phục vụ bấm "Yêu cầu thanh toán". Dùng để xếp hàng chờ
    // và để Thu ngân biết đơn nào vừa được gửi, thay vì chỉ đếm tổng số.
    public DateTime? YeuCauThanhToanLuc { get; set; }
    // Nhân viên phục vụ gửi yêu cầu, phục vụ truy vết và hiển thị "ai gọi".
    public int? NguoiYeuCauId { get; set; }
    public NhanVien? NguoiYeuCau { get; set; }
    // Thu ngân đã mở đơn này ra xem hay chưa, để tô đậm các đơn chưa đọc.
    public bool DaTiepNhan { get; set; }
    // Thời điểm Thu ngân thu xong. Phục vụ đọc mốc này để tự đóng bàn,
    // không cần tải lại trang.
    public DateTime? ThuNganDongLuc { get; set; }

    public List<ChiTietDon> ChiTiets { get; set; } = [];
    public HoaDon? HoaDon { get; set; }
}
public class ChiTietDon
{
    public int Id { get; set; }
    public int DonHangId { get; set; }
    public DonHang DonHang { get; set; } = null!;
    public int MonAnId { get; set; }
    public MonAn MonAn { get; set; } = null!;
    public int SoLuong { get; set; }
    public int DaTra { get; set; }
    public int SoLuongTraLai { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal DonGia { get; set; }
    public string TrangThai { get; set; } = "Chưa gửi";
    public string? GhiChu { get; set; }
    public string? LyDoHuy { get; set; }
    public DateTime? GuiBepLuc { get; set; }
    public DateTime? HoanThanhLuc { get; set; }
    public int SoLuongTinhTien => Math.Max(0, SoLuong-SoLuongTraLai);
    public decimal ThanhTien => DonGia*SoLuongTinhTien;
    // Khuyến mại theo món do Thu ngân đặt (nút quà trên màn hình Tính tiền):
    // KieuGiam = "Tiền" (GiaTriGiam là số tiền) | "%" (GiaTriGiam là phần trăm) | "Mời" (GiaTriGiam là số lượng mời).
    [StringLength(10)] public string? KieuGiam { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal GiaTriGiam { get; set; }
    [StringLength(100)] public string? LyDoGiam { get; set; }
    // Số tiền giảm của dòng, không vượt thành tiền của dòng.
    [NotMapped] public decimal TienGiam => KieuGiam switch
    {
        "Tiền" => Math.Min(ThanhTien, Math.Max(0, GiaTriGiam)),
        "%" => Math.Min(ThanhTien, Math.Round(ThanhTien*Math.Clamp(GiaTriGiam, 0, 100)/100m, 0)),
        "Mời" => Math.Min(ThanhTien, DonGia*Math.Max(0, Math.Min(SoLuongTinhTien, (int)GiaTriGiam))),
        _ => 0
    };
}

// Dữ liệu một dòng được gửi từ màn hình POS trước khi tạo Order chính thức.
public class DongPos
{
    public int? MonId { get; set; }
    public string? TenMon { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public string? GhiChu { get; set; }
}

// Gom dữ liệu cần có để màn hình Phục vụ hiển thị POS và các Order đang mở.
public class PhucVuPos
{
    public List<DonHang> DanhSachDon { get; set; } = [];
    public DonHang? DonHienTai { get; set; }
    public List<MonAn> DanhSachMon { get; set; } = [];
    public List<BanAn> DanhSachBan { get; set; } = [];
    public List<DatCho> DanhSachDatCho { get; set; } = [];
}
public class HoaDon
{
    public int Id { get; set; }
    public int DonHangId { get; set; }
    public DonHang DonHang { get; set; } = null!;
    [Column(TypeName="decimal(18,2)")] public decimal TienHang { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal GiamGia { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal PhiDichVu { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal Thue { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienCoc { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal PhaiThu { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal DaThu { get; set; }
    public string PhuongThuc { get; set; } = "Tiền mặt";
    public string TrangThai { get; set; } = "Chưa thanh toán";
    public DateTime LapLuc { get; set; } = DateTime.Now;
    // Thiết lập của màn hình Tính tiền: chương trình khuyến mại áp cho cả hóa đơn, giảm giá tay (số tiền),
    // có tính phí dịch vụ không, khách có lấy hóa đơn GTGT không (có thì tính thuế GTGT).
    public int? KhuyenMaiId { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienGiamTay { get; set; }
    public bool CoPhiDichVu { get; set; }
    public bool LayHoaDonGtgt { get; set; }
    // Lab 6: Quản lý hủy hóa đơn đã thanh toán (giữ lại dữ liệu để truy vết, không tính vào doanh thu).
    [StringLength(250)] public string? LyDoHuy { get; set; }
    public DateTime? HuyLuc { get; set; }
    public int? NguoiHuyId { get; set; }
}
public class ThuTien
{
    public int Id { get; set; }
    public int? HoaDonId { get; set; }
    public HoaDon? HoaDon { get; set; }
    public int? KhachHangId { get; set; }
    public KhachHang? KhachHang { get; set; }
    public int? CaLamViecId { get; set; }
    public CaLamViec? CaLamViec { get; set; }
    // Phiếu cọc/hoàn cọc gắn với đặt chỗ nào. Phiếu chi (hoàn) lưu SoTien âm.
    public int? DatChoId { get; set; }
    public DatCho? DatCho { get; set; }
    public string Loai { get; set; } = "Bán hàng";
    public string PhuongThuc { get; set; } = "Tiền mặt";
    [Column(TypeName="decimal(18,2)")] public decimal SoTien { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienKhachDua { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienTraLai { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    // Thẻ / tài khoản ngân hàng nhận tiền (khi thu bằng thẻ hoặc QR). Phiếu cũ để trống.
    public int? TheNganHangId { get; set; }
    public TheNganHang? TheNganHang { get; set; }
    // Quỹ tiền gửi › Đối chiếu: khoản tiền đã về tài khoản ngân hàng hay chưa, ai xác nhận, lúc nào.
    public bool DaDoiChieu { get; set; }
    public DateTime? DoiChieuLuc { get; set; }
    public int? NguoiDoiChieuId { get; set; }
}
public class CaLamViec
{
    public int Id { get; set; }
    public int NhanVienId { get; set; }
    public NhanVien NhanVien { get; set; } = null!;
    public string TenCa { get; set; } = "Sáng";
    public DateTime MoLuc { get; set; } = DateTime.Now;
    public DateTime? DongLuc { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienDauCa { get; set; }
    [Column(TypeName="decimal(18,2)")] public decimal TienThucDem { get; set; }
    public int SoHoaDonNhan { get; set; }
    public int SoCuongTheNhan { get; set; }
    public int SoVoucherNhan { get; set; }
    public string? NguoiBanGiao { get; set; }
    public string ChiTietKiemDem { get; set; } = "{}";
}
// Chương trình khuyến mại giảm % trên hóa đơn (Quản lý bán hàng › Khuyến mại; Thu ngân chọn khi tính tiền).
// Thu ngân chỉ thấy chương trình đang áp dụng và còn trong thời gian áp dụng (Util/BanHang/KhuyenMaiUtil.DangHieuLuc).
public class KhuyenMai
{
    public int Id { get; set; }
    // Mã chương trình KM000001... (dữ liệu cũ được gán tự động khi khởi động).
    [StringLength(30)] public string? Ma { get; set; }
    public string Ten { get; set; } = "";
    public decimal TyLe { get; set; }
    public bool DangApDung { get; set; } = true;
    // Thời gian áp dụng (theo ngày, cả hai đầu); để trống = không giới hạn.
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    [StringLength(500)] public string? GhiChu { get; set; }
    public DateTime? CapNhatLuc { get; set; }
}
public class GiaoDichQuy
{
    public int Id { get; set; }
    public string Loai { get; set; } = "Thu";
    // Lý do của phiếu (phiếu cũ chỉ có nội dung này).
    public string NoiDung { get; set; } = "";
    public string Quy { get; set; } = "Tiền mặt";
    // Tổng tiền của phiếu = tổng các dòng chi tiết (phiếu cũ không có dòng chi tiết).
    [Column(TypeName="decimal(18,2)")] public decimal SoTien { get; set; }
    public DateTime Ngay { get; set; } = DateTime.Now;
    // Quỹ tiền (CUKCUK): số chứng từ PT/PC (tiền mặt), BC/UNC (tiền gửi); đối tượng nộp/nhận; người lập; tài khoản ngân hàng.
    [StringLength(20)] public string? SoChungTu { get; set; }
    [StringLength(120)] public string? DoiTuong { get; set; }
    public int? NguoiLapId { get; set; }
    public int? TheNganHangId { get; set; }
    public TheNganHang? TheNganHang { get; set; }
    public DateTime? CapNhatLuc { get; set; }
    public List<ChiTietGiaoDichQuy> ChiTiets { get; set; } = [];
    // Phiếu chi/thu kiểu CUKCUK: loại phiếu (Khác...), đối tượng là nhân viên (phiếu chi), địa chỉ 2 cấp,
    // nhân viên chi/thu (người thực tế đưa/nhận tiền). Người lập (NguoiLapId) luôn là tài khoản lập phiếu, không sửa được.
    [StringLength(40)] public string? LoaiPhieu { get; set; }
    public int? DoiTuongNhanVienId { get; set; }
    public int? MaTinh { get; set; }
    [StringLength(100)] public string? TenTinh { get; set; }
    public int? MaXa { get; set; }
    [StringLength(100)] public string? TenXa { get; set; }
    [StringLength(200)] public string? DuongPho { get; set; }
    [StringLength(420)] public string? DiaChi { get; set; }
    public int? NhanVienThucHienId { get; set; }
}
public class ChiTietGiaoDichQuy
{
    public int Id { get; set; }
    public int GiaoDichQuyId { get; set; }
    public GiaoDichQuy GiaoDichQuy { get; set; } = null!;
    [StringLength(250)] public string DienGiai { get; set; } = "";
    [Column(TypeName="decimal(18,2)")] public decimal SoTien { get; set; }
    [StringLength(60)] public string? MucThuChi { get; set; }
    // Mục thu/chi theo danh mục (Thiết lập hệ thống › Mục thu/chi). Phiếu cũ chỉ có tên mục ở cột MucThuChi.
    public int? MucThuChiId { get; set; }
}
