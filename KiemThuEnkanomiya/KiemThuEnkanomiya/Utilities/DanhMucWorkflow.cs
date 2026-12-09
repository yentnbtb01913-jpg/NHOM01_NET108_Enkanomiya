using System.Text.Json;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>Một luồng của workflow: Thuận (…-T) hoặc Nghịch (…-N1, -N2…).</summary>
public sealed class LuongWorkflow
{
    public string Ma { get; set; } = "";
    public string Loai { get; set; } = "";
    public string DieuKien { get; set; } = "";
    public string ThongBao { get; set; } = "";
    public string HanhDong { get; set; } = "";
    public string TestCase { get; set; } = "";
}

/// <summary>Một workflow trong Config/Workflow.json (sinh từ KichBanWorkflow.md).</summary>
public sealed class Workflow
{
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string UseCase { get; set; } = "";
    public List<LuongWorkflow> Luong { get; set; } = new();
}

/// <summary>Đọc danh mục workflow cho phần "Kịch bản test của workflow" trong báo cáo.</summary>
public static class DanhMucWorkflow
{
    private static readonly Lazy<List<Workflow>> DuLieu = new(Doc, isThreadSafe: true);

    public static IReadOnlyList<Workflow> TatCa => DuLieu.Value;

    public static Workflow? Tim(string ma) => DuLieu.Value.FirstOrDefault(x => x.Ma == ma);

    /// <summary>"Thuận" / "Nghịch" theo mã luồng (W03-T, W03-N1…).</summary>
    public static string LoaiLuong(string maLuong) =>
        string.IsNullOrEmpty(maLuong) ? "" : maLuong.EndsWith("-T", StringComparison.OrdinalIgnoreCase) ? "Thuận" : "Nghịch";

    private static List<Workflow> Doc()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Config", "Workflow.json");
            return File.Exists(path)
                ? JsonSerializer.Deserialize<List<Workflow>>(File.ReadAllText(path)) ?? new()
                : new();
        }
        catch (Exception ex)
        {
            Log.Error("Không đọc được Config/Workflow.json: " + ex.Message);
            return new();
        }
    }
}
