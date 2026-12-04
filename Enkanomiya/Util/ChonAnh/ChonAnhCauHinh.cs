namespace QuanLyNhaHangMVC.Util.ChonAnh;

// Cấu hình ô chọn ảnh dùng chung (Views/Shared/Util/ChonAnh/_ChonAnh.cshtml + wwwroot/util/chon-anh):
// giữ ảnh hiện tại · chọn từ thư viện · tải ảnh mới · bỏ ảnh. Gửi lên máy chủ 3 trường: {Ten}Chon, {Ten}Moi (file), {Ten}Xoa.
public sealed class ChonAnhCauHinh
{
    public string Ten { get; set; } = "anh";          // tiền tố tên trường
    public string Loai { get; set; } = "mon";          // "mon" (ảnh món, khung tròn) | "bia" (ảnh bìa nhóm, khung chữ nhật)
    public string? GiaTri { get; set; }                // đường dẫn ảnh hiện tại
    public bool BatBuoc { get; set; }
    public bool ChoBoAnh { get; set; } = true;
    public string? IdGoc { get; set; }
}
