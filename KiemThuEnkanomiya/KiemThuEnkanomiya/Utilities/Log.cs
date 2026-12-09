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
                MocThoiGian = batDau.ToString("yyyyMMdd_HHmmss");
                var goc = "NhatKy_" + MocThoiGian;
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

    /// <summary>Mốc thời gian của lượt chạy (yyyyMMdd_HHmmss), dùng chung cho tên file nhật ký và báo cáo.</summary>
    public static string MocThoiGian { get; private set; } = DateTime.Now.ToString("yyyyMMdd_HHmmss");

    /// <summary>Đường dẫn file nhật ký của lượt chạy hiện tại (null nếu không tạo được file).</summary>
    public static string? DuongDanFile { get { lock (Khoa) return duongDanFile; } }

    public static void Info(string thongDiep)  => Ghi("INFO", thongDiep);
    public static void Error(string thongDiep) => Ghi("ERROR", thongDiep);

    /// <summary>Ghi một BƯỚC thao tác của ca (hiện thành dòng "Bước" trong quá trình chạy của báo cáo).</summary>
    public static void Buoc(string thongDiep) => Ghi("BUOC", thongDiep);

    private static void Ghi(string mucDo, string thongDiep)
    {
        var ten = TenCaHienTai();
        var dong = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz}] [{mucDo}]{(ten is null ? "" : " [" + ten + "]")} {thongDiep}";
        lock (Khoa)
        {
            TestContext.Progress.WriteLine(dong);
            if (duongDanFile is not null)
            {
                try { File.AppendAllText(duongDanFile, dong + Environment.NewLine); }
                catch (IOException) { /* file đang bị mở khóa ghi: bỏ qua, console vẫn có log */ }
            }
        }
        // Đưa cùng dòng vào "quá trình chạy" của ca đang chạy (báo cáo HTML / Excel / PDF đối chiếu được với file log).
        var loai = mucDo switch
        {
            "ERROR" => "LỖI",
            "BUOC" => "BƯỚC",
            _ when thongDiep.StartsWith("[SQL]") => "SQL",
            _ when thongDiep.StartsWith("[SO SÁNH]") => "SO SÁNH",
            _ => "INFO"
        };
        ReportRun.GhiQuaTrinh(loai, thongDiep);
    }

    // Tên ca đang chạy (để mỗi dòng log biết thuộc ca nào khi các class chạy song song); null nếu ngoài ca test.
    private static string? TenCaHienTai()
    {
        try
        {
            var t = TestContext.CurrentContext.Test;
            return t.Method is null ? null : t.Name;
        }
        catch { return null; }
    }
}
