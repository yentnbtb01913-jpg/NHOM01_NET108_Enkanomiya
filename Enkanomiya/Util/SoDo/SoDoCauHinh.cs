namespace QuanLyNhaHangMVC.Util.SoDo;

// Cấu hình khi nhúng sơ đồ dùng chung vào một trang.
// CheDo: "quan-ly" (thêm/sửa/xóa, kéo thả), "le-tan", "phuc-vu", "thu-ngan", "xem", "popup" (Lễ tân chọn bàn).
public class SoDoCauHinh
{
    public string Id { get; set; } = "so-do";
    public string CheDo { get; set; } = "xem";
}
