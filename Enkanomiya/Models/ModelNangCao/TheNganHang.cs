using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyNhaHangMVC.Models;

// Danh mục › Thẻ & tài khoản ngân hàng: các loại thẻ (ATM, VISA, MASTER...) và tài khoản nhận QR/chuyển khoản
// mà nhà hàng chấp nhận. Quản lý thiết lập; Thu ngân chọn khi thu tiền; Quỹ tiền gửi › Đối chiếu lọc theo danh mục này.
public class TheNganHang
{
    public const string LoaiThe = "Thẻ";
    public const string LoaiQr = "QR/Chuyển khoản";

    public int Id { get; set; }
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(80)] public string Ten { get; set; } = "";
    [Required, StringLength(20)] public string Loai { get; set; } = LoaiThe;
    [StringLength(100)] public string? NganHang { get; set; }
    [StringLength(30)] public string? SoTaiKhoan { get; set; }
    [StringLength(100)] public string? ChuTaiKhoan { get; set; }
    public int ThuTu { get; set; }
    // Ngừng dùng thay cho xóa khi đã có giao dịch, để lịch sử đối chiếu vẫn đúng.
    public bool DangDung { get; set; } = true;
    [StringLength(250)] public string? GhiChu { get; set; }
    // Ảnh mã QR của tài khoản (đường dẫn web /images/qr/...), hiện cho khách quét khi Thu ngân chọn tài khoản này.
    [StringLength(260)] public string? AnhQr { get; set; }
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}

// Chức năng nhân viên › Thu ngân › Thiết lập thu tiền: một dòng duy nhất (Id = 1).
// Giá trị mặc định giữ đúng cách tính cũ (phí dịch vụ 5%, thuế GTGT 10%).
public class CauHinhThuNgan
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)] public int Id { get; set; } = 1;
    // Mệnh giá nhập nhanh, đơn vị nghìn đồng, cách nhau dấu phẩy. Ví dụ "500,200,100,50,20,10,5,2,1".
    [StringLength(120)] public string MenhGiaNhanh { get; set; } = "500,200,100,50,20,10,5,2,1";
    public bool HienGoiYTienMat { get; set; } = true;
    public int SoGoiYTienMat { get; set; } = 5;
    // Số hình thức thanh toán hiện thành nút; phần còn lại nằm trong "Khác".
    public int SoHinhThucHienNgay { get; set; } = 4;
    // Nút "Chuyển khoản" chung (không chọn tài khoản cụ thể).
    public bool HienChuyenKhoanChung { get; set; } = true;
    // Nút chạy khi bấm Enter trong popup Thu tiền: "Đóng" hoặc "In & Đóng".
    [StringLength(20)] public string NutMacDinh { get; set; } = "Đóng";
    public bool ChoBotTienLe { get; set; } = true;
    [Column(TypeName = "decimal(18,2)")] public decimal BotTienLeToiDa { get; set; } = 10000;
    public bool BatBuocKiemTraChuyenKhoan { get; set; } = true;
    [Column(TypeName = "decimal(5,2)")] public decimal PhiDichVuPhanTram { get; set; } = 5;
    [Column(TypeName = "decimal(5,2)")] public decimal ThueGtgtPhanTram { get; set; } = 10;
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;
}
