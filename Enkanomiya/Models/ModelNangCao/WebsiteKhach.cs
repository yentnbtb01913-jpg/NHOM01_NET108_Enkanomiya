namespace QuanLyNhaHangMVC.Models;

// Thiết lập hệ thống › Thiết lập chung › Website khách hàng (WebsiteKhachController).
public class WebsiteKhachTrang
{
    public string Muc { get; set; } = "chung";   // "chung" (thông tin hiển thị + chân trang) | "thuc-don"
    public CauHinhNhaHang CauHinh { get; set; } = new();
    public Dictionary<string, string> ThietLap { get; set; } = [];
    public List<WebsiteNhomDong> Nhom { get; set; } = [];
    public int? ChonMon { get; set; }
}

// Một nhóm món trên trang chỉnh thực đơn website, kèm các món đang bán của nhóm.
public class WebsiteNhomDong
{
    public NhomMon Nhom { get; set; } = new();
    public string? AnhBia { get; set; }            // đường dẫn ảnh bìa còn tồn tại (null = dùng ảnh mặc định)
    public List<WebsiteMonDong> Mon { get; set; } = [];
    public int SoDangHien => Mon.Count(x => x.DangHien);
}

public class WebsiteMonDong
{
    public MonAn Mon { get; set; } = new();
    public string? Anh { get; set; }               // đường dẫn ảnh còn tồn tại
    public bool LaCombo { get; set; }
    public bool DangHien => Mon.HienTrenWeb && !Mon.HetMon;
}
