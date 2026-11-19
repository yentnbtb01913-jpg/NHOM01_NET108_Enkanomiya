using Microsoft.AspNetCore.Mvc;

namespace QuanLyNhaHangMVC.Util;

// Các thông báo tập trung để mọi Controller hiển thị kết quả nhất quán.
public static class ThongBaoUtil
{
    // Gọi sau thao tác thành công đã được lưu xuống cơ sở dữ liệu.
    public static void ThanhCong(this Controller controller, string noiDung)
    {
        controller.TempData["ThongBao"] = noiDung;
    }

    // Gọi khi dữ liệu không hợp lệ hoặc thao tác bị từ chối.
    public static void BaoLoi(this Controller controller, string noiDung)
    {
        controller.TempData["Loi"] = noiDung;
    }
}
