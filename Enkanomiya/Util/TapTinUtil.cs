using Microsoft.AspNetCore.Http;

namespace QuanLyNhaHangMVC.Util;

// Tải ảnh nội bộ và đổi tên bằng chuỗi ngẫu nhiên để tránh ghi đè file.
public static class TapTinUtil
{
    private const int GioiHanDungLuong = 3 * 1024 * 1024;
    private static readonly HashSet<string> DinhDang = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };

    // Kiểm tra phần mở rộng và byte đầu ảnh trước khi lưu trong wwwroot/images/mon.
    public static Task<string> LuuAnhMonAsync(IFormFile file, string thuMucWwwroot) => LuuAnhAsync(file, thuMucWwwroot, "mon");

    // Lưu ảnh vào wwwroot/images/{thuMucCon} (ví dụ "mon", "qr") sau khi kiểm tra đuôi file và byte đầu.
    public static async Task<string> LuuAnhAsync(IFormFile file, string thuMucWwwroot, string thuMucCon)
    {
        if (file.Length <= 0 || file.Length > GioiHanDungLuong)
            throw new ArgumentException("Ảnh phải nhỏ hơn 3 MB.");

        var duoi = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!DinhDang.Contains(duoi)) throw new ArgumentException("Chỉ nhận PNG, JPG hoặc WEBP.");

        // Sao chép vào MemoryStream để luôn có thể đọc lại từ byte đầu.
        await using var luong = new MemoryStream();
        await file.CopyToAsync(luong);
        luong.Position = 0;
        var dauFile = new byte[12];
        var docDuoc = await luong.ReadAsync(dauFile);
        var laPng = docDuoc >= 8 && dauFile.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var laJpg = docDuoc >= 3 && dauFile[0] == 255 && dauFile[1] == 216 && dauFile[2] == 255;
        var laWebp = docDuoc >= 12 && System.Text.Encoding.ASCII.GetString(dauFile.AsSpan(0, 4)) == "RIFF"
            && System.Text.Encoding.ASCII.GetString(dauFile.AsSpan(8, 4)) == "WEBP";
        if (!((duoi == ".png" && laPng) || ((duoi == ".jpg" || duoi == ".jpeg") && laJpg) || (duoi == ".webp" && laWebp)))
            throw new ArgumentException("Nội dung file không đúng định dạng ảnh.");

        var tenFile = Guid.NewGuid().ToString("N") + duoi;
        var thuMucAnh = Path.Combine(thuMucWwwroot, "images", thuMucCon);
        Directory.CreateDirectory(thuMucAnh);
        luong.Position = 0;
        await using var dich = File.Create(Path.Combine(thuMucAnh, tenFile));
        await luong.CopyToAsync(dich);
        return $"/images/{thuMucCon}/" + tenFile;
    }

    // MonAn.Anh có 2 dạng: tên file của ảnh mẫu (nằm trong wwwroot/images/mon-an)
    // hoặc đường dẫn "/images/mon/..." do LuuAnhMonAsync trả về khi Quản lý tải ảnh lên.
    // Hàm này đổi cả 2 dạng thành đường dẫn web để mọi màn hình hiển thị cùng một cách.
    public static string? DuongDanAnhMon(string? anh)
    {
        if (string.IsNullOrWhiteSpace(anh)) return null;
        var giaTri = anh.Trim().Replace('\\', '/');
        // Chỉ nhận đường dẫn trong thư mục ảnh của hệ thống, không cho "..".
        if (giaTri.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) && !giaTri.Contains(".."))
            return giaTri;
        return "/images/mon-an/" + Path.GetFileName(giaTri);
    }

    // Đường dẫn file thật trên ổ đĩa của ảnh món, dùng để kiểm tra ảnh còn tồn tại trước khi hiển thị.
    public static string? DuongDanFileAnhMon(string? anh, string thuMucWwwroot)
    {
        var duongDan = DuongDanAnhMon(anh);
        return duongDan == null ? null
            : Path.Combine(thuMucWwwroot, duongDan.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    }
}
