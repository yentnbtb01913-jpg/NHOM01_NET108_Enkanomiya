using System.Text;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>
/// Thay cho Log của bộ test NUnit (Log đó ghi qua TestContext của NUnit, không dùng được trong console).
/// Page Object gọi Log.Info / Log.Error như cũ; ở đây ghi ra màn hình và file nhật ký của Trợ lý AI.
/// </summary>
public static class Log
{
    private static readonly object Khoa = new();
    private static StreamWriter? file;

    public static string? DuongDanFile { get; private set; }

    public static void MoFile(string duongDan)
    {
        DuongDanFile = duongDan;
        file = new StreamWriter(duongDan, append: false, new UTF8Encoding(true)) { AutoFlush = true };
    }

    public static void DongFile() { lock (Khoa) { file?.Dispose(); file = null; } }

    public static void Info(string thongDiep)  => Ghi("INFO", thongDiep, ConsoleColor.Gray);
    public static void Error(string thongDiep) => Ghi("ERROR", thongDiep, ConsoleColor.Red);
    public static void Buoc(string thongDiep)  => Ghi("BUOC", thongDiep, ConsoleColor.Cyan);
    public static void Hoi(string thongDiep)   => Ghi("HOI", thongDiep, ConsoleColor.Yellow);
    public static void TraLoi(string thongDiep) => Ghi("TRA LOI", thongDiep, ConsoleColor.Yellow);
    public static void KetQua(bool dat, string thongDiep) => Ghi(dat ? "DAT" : "KHONG DAT", thongDiep, dat ? ConsoleColor.Green : ConsoleColor.Red);
    public static void AI(string thongDiep)    => Ghi("AI", thongDiep, ConsoleColor.Magenta);

    /// <summary>Toàn bộ nhật ký của lượt chạy (gửi cho Gemini khi tóm tắt).</summary>
    public static List<string> TatCa { get; } = new();

    private static void Ghi(string loai, string thongDiep, ConsoleColor mau)
    {
        var dong = $"[{DateTime.Now:HH:mm:ss}] [{loai}] {thongDiep}";
        lock (Khoa)
        {
            TatCa.Add(dong);
            var cu = Console.ForegroundColor;
            Console.ForegroundColor = mau;
            Console.WriteLine(dong);
            Console.ForegroundColor = cu;
            file?.WriteLine(dong);
        }
    }
}
