namespace QuanLyNhaHangMVC.Util.PopUp;

// Cấu hình vỏ popup dùng chung. Nội dung nghiệp vụ luôn nằm trong partial riêng
// để mỗi trang chỉ thay phần cần thiết mà không sao chép khung giao diện.
public sealed class PopUpCauHinh
{
    public required string Id { get; init; }
    public required string TieuDe { get; init; }
    public required string DuongDanNoiDung { get; init; }
    public string LopNen { get; init; } = "";
    public string LopCuaSo { get; init; } = "";
    public bool CanhBaoKhiDong { get; init; }
    // Đóng khi có thay đổi: hỏi kiểu CUKCUK "Dữ liệu đã thay đổi, bạn có muốn cất không?" (Có / Không / Hủy bỏ).
    public bool HoiCatKhiDong { get; init; }
    public bool TuDongMo { get; init; }
}
