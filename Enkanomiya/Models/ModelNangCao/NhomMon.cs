using System.ComponentModel.DataAnnotations;

namespace QuanLyNhaHangMVC.Models;

// Nhóm món (loại sản phẩm) do Quản lý thiết lập tại Danh mục › Nhóm món.
// Món ăn vẫn lưu tên nhóm ở cột MonAn.Nhom như trước để các màn hình đang dùng không phải đổi;
// bảng này là danh mục gốc: đổi tên nhóm thì tên nhóm trong các món được cập nhật theo (NhomMonUtil).
public class NhomMon
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string MaNhom { get; set; } = "";
    // Cùng độ dài với MonAn.Nhom để tên nhóm luôn ghi được vào món.
    [Required, StringLength(60)] public string TenNhom { get; set; } = "";
    // Thứ tự hiển thị ở cột nhóm của màn hình gọi món (số nhỏ đứng trước).
    public int ThuTu { get; set; }
    [StringLength(250)] public string? GhiChu { get; set; }
    public DateTime CapNhatLuc { get; set; } = DateTime.Now;

    // Website khách hàng › Trang thực đơn: tên tiếng Anh dưới tên nhóm, ảnh bìa, có lên web không, thứ tự trên web.
    // Nhóm mới mặc định chưa lên web; Quản lý bật khi đưa món đầu tiên của nhóm lên web.
    [StringLength(80)] public string? TenTiengAnh { get; set; }
    [StringLength(260)] public string? AnhBia { get; set; }
    public bool HienTrenWeb { get; set; }
    public int ThuTuWeb { get; set; }
}

// Một dòng của lưới Danh mục › Nhóm món (kèm số món đang bán của nhóm).
public class NhomMonDong
{
    public int Id { get; set; }
    public string MaNhom { get; set; } = "";
    public string TenNhom { get; set; } = "";
    public int ThuTu { get; set; }
    public string? GhiChu { get; set; }
    public DateTime CapNhatLuc { get; set; }
    public int SoMonDangBan { get; set; }
    public string? TenTiengAnh { get; set; }
    public string? AnhBia { get; set; }
    public bool HienTrenWeb { get; set; }
}
