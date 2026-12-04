namespace QuanLyNhaHangMVC.Util.PopUp;

// Cấu hình popup Nhập khẩu 3 bước dùng chung (Views/Shared/Util/NhapKhau/_NoiDungNhapKhau.cshtml + util/nhap-khau/nhap-khau.js).
// Controller phải có các action MauExcel, KiemTraNhap, ThucHienNhap, TaiKetQuaNhap (xem CoSoDanhMucExcelController).
public sealed class NhapKhauCauHinh
{
    public required string IdPopup { get; init; }
    public required string Controller { get; init; }
    public required string TenDoiTuong { get; init; }   // VD "khách hàng"
    public required string TenMa { get; init; }         // VD "mã khách hàng"
    public string GiaiThichCapNhat { get; init; } = "Ô có dữ liệu trong tệp thay giá trị cũ, ô để trống giữ nguyên.";
    public string GiaiThichGhiDe { get; init; } = "Thay toàn bộ thông tin bằng dữ liệu trong tệp: ô để trống sẽ xóa giá trị cũ (trừ các ô bắt buộc).";
    public string GiaiThichBoQua { get; init; } = "Không thay đổi bản ghi đã có, chỉ thêm bản ghi mới.";
}
