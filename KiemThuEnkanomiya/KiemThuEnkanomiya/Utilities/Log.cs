namespace KiemThuEnkanomiya.Utilities;

/// <summary>
/// Ghi log có dấu thời gian và mức độ (Bài 6). Mỗi dòng in ra TestContext.Progress
/// và ghi vào TestReport/NhatKy_yyyyMMdd_HHmmss.log (năm tháng ngày _ giờ phút giây) — mỗi lượt chạy một file, không ghi đè.
/// Có khóa (lock) vì các class test chạy song song cùng ghi một file.
/// </summary>
public static class Log
{
    private static readonly object Khoa = new();
    private static string? duongDanFile;

    public static void Begin(DateTimeOffset batDau)
    {
        lock (Khoa)
        {
            try
            {
                var thuMuc = ProjectPaths.EnsureOutputDirectory("TestReport");
                var goc = "NhatKy_" + batDau.ToString("yyyyMMdd_HHmmss");
                var path = Path.Combine(thuMuc, goc + ".log");
                for (var i = 1; File.Exists(path); i++)
                    path = Path.Combine(thuMuc, $"{goc}_{i}.log");
                duongDanFile = path;
                File.AppendAllText(path, $"[INFO] Bắt đầu lượt chạy: {batDau:O}{Environment.NewLine}");
            }
            catch (Exception ex)
            {
                // Không ghi được file thì vẫn còn log trên console, không làm hỏng lượt chạy.
                duongDanFile = null;
                TestContext.Progress.WriteLine("Không tạo được file nhật ký: " + ex.Message);
            }
        }
    }

    /// <summary>Đường dẫn file nhật ký của lượt chạy hiện tại (null nếu không tạo được file).</summary>
    public static string? DuongDanFile { get { lock (Khoa) return duongDanFile; } }

    public static void Info(string thongDiep)  => Ghi("INFO", thongDiep);
    public static void Error(string thongDiep) => Ghi("ERROR", thongDiep);

    private static void Ghi(string mucDo, string thongDiep)
    {
        var dong = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] [{mucDo}] {thongDiep}";
        lock (Khoa)
        {
            TestContext.Progress.WriteLine(dong);
            if (duongDanFile is null) return;
            try { File.AppendAllText(duongDanFile, dong + Environment.NewLine); }
            catch (IOException) { /* file đang bị mở khóa ghi: bỏ qua, console vẫn có log */ }
        }
    }
}
