using Microsoft.AspNetCore.Html;
using System.Text.Encodings.Web;

namespace QuanLyNhaHangMVC.Util;

// Vẽ icon đơn sắc từ bộ sprite wwwroot/util/bieu-tuong/bieu-tuong.svg (Lucide, giấy phép ISC).
// Icon dùng màu chữ hiện tại (currentColor) nên tự đổi màu theo nút/menu chứa nó.
// Cách dùng trong view: @BieuTuongUtil.Ve("house")  hoặc  @BieuTuongUtil.Ve("plus", "nho")
public static class BieuTuongUtil
{
    // Đổi số phiên bản khi cập nhật sprite để trình duyệt tải lại file mới.
    public const string DuongDanSprite = "/util/bieu-tuong/bieu-tuong.svg?v=10";

    public static IHtmlContent Ve(string ten, string? lopThem = null)
    {
        var tenMaHoa = HtmlEncoder.Default.Encode(ten);
        var lop = string.IsNullOrWhiteSpace(lopThem) ? "bt" : "bt " + HtmlEncoder.Default.Encode(lopThem);
        return new HtmlString($"<svg class=\"{lop}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"{DuongDanSprite}#{tenMaHoa}\"></use></svg>");
    }
}
