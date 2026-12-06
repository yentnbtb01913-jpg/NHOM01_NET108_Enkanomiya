namespace QuanLyNhaHangMVC.Util.BaoCao;

// Khung báo cáo dùng chung (giống CUKCUK): nút Chọn báo cáo (popup chọn báo cáo cùng nhóm + kỳ + điều kiện riêng),
// tiêu đề in hoa ở giữa, Giúp; thanh lọc Kỳ · Từ ngày · Đến ngày · Lấy dữ liệu · In · Xuất khẩu.
// Vẽ bằng Views/Shared/Util/BaoCao/_KhungBaoCao.cshtml, điều khiển bằng wwwroot/util/bao-cao/khung-bao-cao.js.
public sealed class KhungBaoCao
{
    public sealed record BaoCaoChon(string Ten, string Url, bool DangXem);
    public sealed record LuaChon(string GiaTri, string Ten);
    // Điều kiện riêng của báo cáo trong popup Chọn báo cáo (VD Kho, Nhóm NVL, Đơn vị tính). Giá trị trống = --Tất cả--.
    public sealed record TruongLoc(string Nhan, string TenThamSo, string GiaTri, IReadOnlyList<LuaChon> CacLuaChon);

    public string TieuDe { get; init; } = "";
    public string UrlTrang { get; init; } = "";
    public string Ky { get; init; } = "ThangNay";
    public DateTime Tu { get; init; }
    public DateTime Den { get; init; }
    // Danh sách trong ô "Báo cáo" của popup: chỉ các báo cáo cùng nhóm.
    public IReadOnlyList<BaoCaoChon> CungNhom { get; init; } = [];
    public IReadOnlyList<TruongLoc> TruongThem { get; init; } = [];
    // Tham số ẩn giữ nguyên khi Lấy dữ liệu (VD loai của báo cáo).
    public IReadOnlyDictionary<string, string> ThamSoAn { get; init; } = new Dictionary<string, string>();
    // Xuất khẩu: đường dẫn tải Excel; CoDuLieu = false thì nút mờ (như CUKCUK khi chưa có dữ liệu).
    public string? UrlXuatKhau { get; init; }
    public bool CoDuLieu { get; init; } = true;
    // In: có đường dẫn thì mở bản in ở tab mới, không có thì in trang đang xem.
    public string? UrlIn { get; init; }
    public string IdPopupGiup { get; init; } = "";
}
