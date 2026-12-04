using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyNhaHangMVC.Models;

// Mục 2 – Mua hàng (sườn dữ liệu): phiếu nhập hàng từ nhà cung cấp, công nợ và phân bổ trả nợ.
// Cất phiếu nhập hàng sẽ tự sinh phiếu nhập kho (PhieuKho.Nguon = "Mua hàng", NguonId = Id phiếu nhập hàng).

// Phiếu nhập hàng: ghi nợ nhà cung cấp hoặc thanh toán ngay (tiền mặt / tiền gửi).
public class PhieuNhapHang
{
    public const string GhiNo = "Ghi nợ";
    public const string ThanhToanNgay = "Thanh toán ngay";

    public int Id { get; set; }
    [Required, StringLength(30)] public string SoPhieu { get; set; } = "";
    public DateTime Ngay { get; set; } = DateTime.Now;
    public int? NhaCungCapId { get; set; }
    public NhaCungCap? NhaCungCap { get; set; }
    [Required, StringLength(20)] public string HinhThuc { get; set; } = GhiNo;
    // Chỉ dùng khi thanh toán ngay: "Tiền mặt" / "Tiền gửi" (+ tài khoản ngân hàng).
    [StringLength(20)] public string? Quy { get; set; }
    public int? TheNganHangId { get; set; }
    [StringLength(500)] public string? DienGiai { get; set; }
    [StringLength(100)] public string? NguoiGiao { get; set; }
    [StringLength(100)] public string? ThamChieu { get; set; }
    // Nhân viên mua hàng (mặc định người lập); NhanVienId là người lập phiếu.
    public int? NhanVienMuaHangId { get; set; }
    // Nhận kèm hóa đơn của nhà cung cấp: ký hiệu, số, ngày hóa đơn.
    public bool NhanKemHoaDon { get; set; }
    [StringLength(20)] public string? KyHieuHoaDon { get; set; }
    [StringLength(20)] public string? SoHoaDon { get; set; }
    public DateTime? NgayHoaDon { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal TongTien { get; set; }
    public int NhanVienId { get; set; }
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public DateTime? CapNhatLuc { get; set; }
    // Chứng từ sinh kèm: phiếu nhập kho và (khi thanh toán ngay) phiếu chi.
    public int? PhieuKhoId { get; set; }
    public int? GiaoDichQuyId { get; set; }
    public List<ChiTietPhieuNhapHang> ChiTiets { get; set; } = [];
}

// Một dòng hàng: số lượng và đơn giá theo đơn vị nhập (ĐVT chính hoặc đơn vị chuyển đổi), nhập vào kho chọn.
public class ChiTietPhieuNhapHang
{
    public int Id { get; set; }
    public int PhieuNhapHangId { get; set; }
    public PhieuNhapHang PhieuNhapHang { get; set; } = null!;
    public int NguyenVatLieuId { get; set; }
    public NguyenVatLieu NguyenVatLieu { get; set; } = null!;
    [Required, StringLength(30)] public string DonVi { get; set; } = "";
    public int KhoId { get; set; }
    [Column(TypeName = "decimal(18,6)")] public decimal SoLuong { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DonGia { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal ThanhTien { get; set; }
    // Hạn sử dụng của lô hàng (mặc định = ngày nhập + hạn sử dụng khai trong danh mục NVL) và ghi chú dòng.
    public DateTime? HanSuDung { get; set; }
    [StringLength(250)] public string? GhiChu { get; set; }
    public int ThuTu { get; set; }
}

// Tài liệu đính kèm phiếu nhập hàng (ảnh / PDF hóa đơn), lưu trong wwwroot/uploads/mua-hang.
public class TepPhieuNhapHang
{
    public int Id { get; set; }
    public int PhieuNhapHangId { get; set; }
    [Required, StringLength(200)] public string TenGoc { get; set; } = "";
    [Required, StringLength(300)] public string DuongDan { get; set; } = "";
    public long KichThuoc { get; set; }
    public DateTime TaiLuc { get; set; } = DateTime.Now;
}

// Phân bổ một phiếu chi trả nợ vào từng phiếu nhập hàng ghi nợ (một phiếu chi có thể trả nhiều phiếu).
public class PhanBoTraNoNhaCungCap
{
    public int Id { get; set; }
    public int GiaoDichQuyId { get; set; }
    public int PhieuNhapHangId { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal SoTien { get; set; }
}
