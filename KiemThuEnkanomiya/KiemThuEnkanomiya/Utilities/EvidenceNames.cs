using System.Text.Json;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>Một quy tắc trong Config/EvidenceNames.json: ca nào thuộc phần nào, tên ảnh bắt đầu bằng gì.</summary>
public sealed class EvidenceRule
{
    public string Match        { get; set; } = "";
    public string FileName     { get; set; } = "";
    public string Part         { get; set; } = "";
    public string Steps        { get; set; } = "";
    public string Expected     { get; set; } = "";
    public string Precondition { get; set; } = "";
}

/// <summary>Đọc EvidenceNames.json (chỉ là mô tả cho báo cáo; kết quả Passed/Failed luôn lấy từ NUnit).</summary>
public static class EvidenceNames
{
    private static readonly Lazy<EvidenceRule[]> QuyTac = new(Doc, isThreadSafe: true);

    public static EvidenceRule? Tim(string fullName, string testName) =>
        QuyTac.Value.FirstOrDefault(x =>
            fullName.Contains(x.Match, StringComparison.OrdinalIgnoreCase) ||
            testName.Contains(x.Match, StringComparison.OrdinalIgnoreCase));

    private static EvidenceRule[] Doc()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Config", "EvidenceNames.json");
        if (!File.Exists(path)) return Array.Empty<EvidenceRule>();
        return JsonSerializer.Deserialize<EvidenceRule[]>(File.ReadAllText(path)) ?? Array.Empty<EvidenceRule>();
    }
}
