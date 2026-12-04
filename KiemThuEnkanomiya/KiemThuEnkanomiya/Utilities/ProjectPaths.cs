namespace KiemThuEnkanomiya.Utilities;

/// <summary>Xác định thư mục gốc KiemThuEnkanomiya (nơi có file .slnx và thư mục KiemThuEnkanomiya/).</summary>
public static class ProjectPaths
{
    private static readonly Lazy<string> Goc = new(TimGoc, isThreadSafe: true);

    /// <summary>
    /// Đi ngược từ bin/Debug/net8.0 lên tới thư mục có *.slnx + KiemThuEnkanomiya/.
    /// Thư mục gốc = nơi chứa file .slnx của bộ kiểm thử.
    /// </summary>
    public static string LabRoot() => Goc.Value;

    private static string TimGoc()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            if (Directory.Exists(Path.Combine(d.FullName, "KiemThuEnkanomiya")) &&
                d.GetFiles("*.slnx").Length > 0)
                return d.FullName;
        }
        // Không tìm thấy (ví dụ chỉ copy thư mục bin): ghi kết quả cạnh file dll.
        return AppContext.BaseDirectory;
    }

    /// <summary>Tạo (nếu chưa có) thư mục kết quả screenshots/ hoặc TestReport/ trong gốc KiemThuEnkanomiya.</summary>
    public static string EnsureOutputDirectory(string tenThuMuc)
    {
        if (tenThuMuc != "screenshots" && tenThuMuc != "TestReport")
            throw new ArgumentException("Thư mục kết quả không hợp lệ.", nameof(tenThuMuc));

        var path = Path.Combine(LabRoot(), tenThuMuc);
        // Phòng trường hợp có FILE rỗng trùng tên thư mục (giải nén lỗi): chỉ xóa file RỖNG.
        if (File.Exists(path))
        {
            if (new FileInfo(path).Length == 0) File.Delete(path);
            else throw new IOException($"Đang có một FILE tên '{path}', không thể tạo thư mục.");
        }
        Directory.CreateDirectory(path);
        return path;
    }
}
