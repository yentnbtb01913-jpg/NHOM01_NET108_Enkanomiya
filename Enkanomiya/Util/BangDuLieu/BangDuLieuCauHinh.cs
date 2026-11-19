namespace QuanLyNhaHangMVC.Util.BangDuLieu;

// Cấu hình lưới dùng chung cho các danh sách nghiệp vụ, không gắn riêng với thực đơn.
public sealed class BangDuLieuCauHinh
{
    public string Id { get; init; } = "bang-du-lieu";
    public IReadOnlyList<BangDuLieuCot> CacCot { get; init; } = [];
    public IReadOnlyList<BangDuLieuDong> CacDong { get; init; } = [];
    public string NoiDungTrong { get; init; } = "Không có dữ liệu trong khoảng thời gian đã chọn.";
    public string? ChuThich { get; init; }
}

// Lựa chọn lọc có dữ liệu thì hiển thị sổ xuống; không có thì dùng ô tìm kiếm theo cột.
public sealed class BangDuLieuCot
{
    public string TieuDe { get; init; } = "";
    public IReadOnlyList<string> LuaChonLoc { get; init; } = [];
    public string Canh { get; init; } = "trai";
}

// Giá trị đã được chuẩn bị tại màn hình gọi để partial chỉ lo hiển thị nhất quán.
public sealed class BangDuLieuDong
{
    public IReadOnlyList<string> GiaTri { get; init; } = [];
}
