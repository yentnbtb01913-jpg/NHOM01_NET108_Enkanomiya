namespace QuanLyNhaHangMVC.Util.DiaChi;

// Cấu hình ô địa chỉ dùng chung (Views/Shared/Util/DiaChi/_ODiaChi.cshtml).
// Tên trường gửi lên: {TienTo}MaTinh, {TienTo}MaXa, {TienTo}DuongPho.
public sealed class ODiaChiCauHinh
{
    public string TienTo { get; init; } = "diaChi";
    public int? MaTinh { get; init; }
    public int? MaXa { get; init; }
    public string? TenXa { get; init; }
    public string? DuongPho { get; init; }
    public string IdGoc { get; init; } = "dc";
}
