namespace QuanLyNhaHangMVC.Services.Ai;

// Thông tin món gửi cho AI: chỉ chữ (không gửi ảnh, giá hay dữ liệu khách hàng).
public sealed record YeuCauMoTaMon(string Ten, string LoaiMon, string? Nhom, string? DonVi, string? TenNgonNguKhac);

// Dịch vụ AI gợi ý mô tả món (Danh mục › Thực đơn › Thêm/Sửa món). Có thể thay nhà cung cấp AI mà không sửa Controller.
public interface IMoTaMonAiService
{
    // Đã bật AI trong cấu hình và có khóa Gemini ở máy chủ: dùng để ẩn / hiện nút trên giao diện.
    bool DaCauHinh();

    // Trả về đoạn mô tả gợi ý (1–2 câu). Không lưu gì vào CSDL; Quản lý đọc lại rồi tự bấm Cất.
    Task<string> TaoMoTaMonAsync(YeuCauMoTaMon yeuCau, int nguoiDungId, CancellationToken huy);
}
