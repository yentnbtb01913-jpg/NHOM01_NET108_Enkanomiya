namespace QuanLyNhaHangMVC.Util.HeThong;

// Cây mục của hệ thống, khai báo ở MỘT chỗ: mục cha (menu trái) → mục con (thẻ ngang trong trang của mục cha).
// Nguyên tắc (Yên chốt 04/12): bấm mục cha mở một trang, không sổ xuống; mục con là thẻ, mỗi thẻ chỉ tải dữ liệu khi được bấm.
// Báo cáo / Danh mục / Thiết lập hệ thống giữ kiểu bảng lớn (nhiều mục con) nên không khai ở đây.
// Menu trái (_BoCuc), thanh thẻ trong trang (_TheMucCon) cùng đọc từ cây này để không "thiếu gì đắp đó".
public static class CayMucUtil
{
    // Ten: chữ trên thẻ; Controller/Action/The: đường dẫn (The = ?the=... cho trang có thẻ tải bằng AJAX); ChuaApDung: thẻ mờ.
    // ThamSo: tên tham số mang giá trị The trên đường dẫn (mặc định "the"; Chức năng nhân viên dùng "vaiTro").
    public sealed record MucCon(string Ma, string Ten, string Controller, string Action, string? The = null, bool ChuaApDung = false, string ThamSo = "the");
    public sealed record MucCha(string Ma, string Ten, string BieuTuong, MucCon[] Con, string[] CacController);

    // ----- Quản lý (Admin) -----
    public static readonly MucCha BanHang = new("ban-hang", "Quản lý bán hàng", "store",
    [
        new("hoa-don", "Hóa đơn", "HoaDon", "Index"),
        new("khuyen-mai", "Khuyến mại", "KhuyenMai", "Index"),
    ], ["HoaDon", "KhuyenMai"]);

    public static readonly MucCha MuaHang = new("mua-hang", "Mua hàng", "shopping-cart",
    [
        new("nhap-hang", "Nhập hàng", "MuaHang", "Index"),
        new("tra-no", "Trả nợ", "MuaHang", "TraNo"),
    ], ["MuaHang"]);

    public static readonly MucCha Kho = new("kho", "Kho", "boxes",
    [
        new("nhap", "Nhập kho", "Kho", "Index", "nhap"),
        new("xuat", "Xuất kho", "Kho", "Index", "xuat"),
        new("chuyen", "Chuyển kho", "Kho", "Index", "chuyen"),
        new("kiem-ke", "Kiểm kê kho", "Kho", "Index", "kiem-ke"),
        new("ton-kho", "Tổng hợp tồn kho", "Kho", "Index", "ton-kho"),
        new("xuat-ban-hang", "Tổng hợp xuất kho bán hàng", "Kho", "Index", "xuat-ban-hang", ChuaApDung: true),
    ], ["Kho"]);

    // Mục cha đang mở theo controller / action hiện tại (Khuyến mại nằm trong QuanLyController nên xét thêm action).
    public static bool DangMo(MucCha m, string controller, string action) =>
        m.CacController.Contains(controller) || m.Con.Any(c => c.Controller == controller && c.Action == action && c.The == null);

    // ----- Danh mục › Chức năng nhân viên (Yên chốt 04/12) -----
    // Một mục trong bảng Danh mục, bấm vào mở một trang; mỗi vai trò là một thẻ ngang (?vaiTro=...).
    // Mỗi thẻ gồm: các màn hình làm việc của vai trò (Quản lý mở được hết) + thiết lập Quản lý đặt cho vai trò đó.
    public static readonly MucCha ChucNangNhanVien = new("chuc-nang-nhan-vien", "Chức năng nhân viên", "users",
    [
        new("LeTan", "Lễ tân", "ChucNangNhanVien", "Index", "LeTan", ThamSo: "vaiTro"),
        new("PhucVu", "Phục vụ", "ChucNangNhanVien", "Index", "PhucVu", ThamSo: "vaiTro"),
        new("Bep", "Bếp / Bar", "ChucNangNhanVien", "Index", "Bep", ThamSo: "vaiTro"),
        new("ChayBan", "Chạy bàn", "ChucNangNhanVien", "Index", "ChayBan", ThamSo: "vaiTro"),
        new("ThuNgan", "Thu ngân", "ChucNangNhanVien", "Index", "ThuNgan", ThamSo: "vaiTro"),
    ], ["ChucNangNhanVien"]);

    // ----- Màn hình làm việc của từng vai trò nhân viên -----
    // Đúng các nhóm trước đây nằm ở menu trái (Lễ tân / Phục vụ / Bếp / Thu ngân), nay Quản lý mở tại
    // Danh mục › Chức năng nhân viên › [vai trò]. Màn hình và luồng làm việc của nhân viên giữ nguyên.
    public static readonly IReadOnlyDictionary<string, MucCon[]> ManHinhTheoVaiTro = new Dictionary<string, MucCon[]>
    {
        ["LeTan"] = [new("so-dat-cho", "Sổ đặt chỗ", "LeTan", "Index")],
        ["PhucVu"] =
        [
            new("order", "Danh sách Order", "PhucVu", "Index"),
            new("so-do", "Sơ đồ bàn", "PhucVu", "SoDo"),
            new("tra-mon", "Trả món", "PhucVu", "TraMon"),
        ],
        ["Bep"] = [new("che-bien", "Danh sách chế biến", "Bep", "Index")],
        ["ChayBan"] = [new("man-hinh", "Màn hình chạy bàn (TV)", "ChayBan", "Index")],
        ["ThuNgan"] =
        [
            new("so-do", "Sơ đồ", "ThuNgan", "SoDo"),
            new("order", "Danh sách Order", "ThuNgan", "Index"),
            new("hoa-don", "Hóa đơn", "ThuNgan", "HoaDons"),
            new("tien-coc", "Tiền cọc đặt chỗ", "ThuNgan", "TienCoc"),
            new("ca", "Mở / đóng ca", "ThuNgan", "CaLamViec"),
        ],
    };
}
