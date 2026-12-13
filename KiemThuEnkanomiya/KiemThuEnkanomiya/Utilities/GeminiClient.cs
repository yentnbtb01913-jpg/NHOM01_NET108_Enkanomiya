using System.Text;
using System.Text.Json;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>
/// Gọi Gemini API (REST generateContent) bằng HttpClient, không dùng thư viện ngoài.
/// Khóa API lấy từ hằng số KhoaTrongCode bên dưới; để trống thì lấy từ biến môi trường GEMINI_API_KEY.
/// Đổi model bằng biến môi trường GEMINI_MODEL (mặc định gemini-3.8-flash).
/// Dùng chung cho luồng 1 (PhanTichAI – điền 3 cột AI) và luồng 2 (console TroLyAI).
/// </summary>
public sealed class GeminiClient : IDisposable
{
    // =====================================================================================
    // ⚠⚠⚠  DÁN KHÓA GEMINI VÀO GIỮA HAI DẤU NGOẶC KÉP DƯỚI ĐÂY ĐỂ CHẠY THỬ TRÊN MÁY.
    // ⚠⚠⚠  PHẢI XÓA KHÓA (để lại "") TRƯỚC KHI git add / git commit / git push.
    //        Khóa lên GitHub thì người khác dùng ké được và Google sẽ tự khóa nó.
    //        Kiểm tra trước khi commit:  Select-String -Path <đường dẫn file này> -Pattern 'KhoaTrongCode = ""'
    //        (phải thấy 1 dòng kết quả; không thấy nghĩa là khóa vẫn còn trong file).
    // =====================================================================================
    private const string KhoaTrongCode = "";

    public const string BienKhoa = "GEMINI_API_KEY";
    public const string BienModel = "GEMINI_MODEL";
    public const string ModelMacDinh = "gemini-3.8-flash";
    private const string DiaChi = "https://generativelanguage.googleapis.com/v1beta/models/";

    private readonly HttpClient http;
    private readonly string khoa;

    public string Model { get; }

    /// <summary>true khi đang dùng khóa dán trong code (để nhắc xóa trước khi commit).</summary>
    public static bool DangDungKhoaTrongCode => !string.IsNullOrWhiteSpace(KhoaTrongCode);

    private GeminiClient(string khoa, string model, TimeSpan thoiGianCho)
    {
        this.khoa = khoa;
        Model = model;
        http = new HttpClient { Timeout = thoiGianCho };
    }

    /// <summary>
    /// Tạo client từ khóa ghi trong code (KhoaTrongCode) hoặc biến môi trường GEMINI_API_KEY;
    /// trả về null nếu cả hai đều trống (AI tắt, test vẫn chạy bình thường).
    /// </summary>
    public static GeminiClient? TaoTuBienMoiTruong(int giayCho = 60)
    {
        var khoa = string.IsNullOrWhiteSpace(KhoaTrongCode) ? Environment.GetEnvironmentVariable(BienKhoa) : KhoaTrongCode;
        if (string.IsNullOrWhiteSpace(khoa)) return null;
        var model = Environment.GetEnvironmentVariable(BienModel);
        return new GeminiClient(khoa.Trim(), string.IsNullOrWhiteSpace(model) ? ModelMacDinh : model.Trim(), TimeSpan.FromSeconds(giayCho));
    }

    /// <summary>Gửi một câu hỏi, trả về chữ Gemini trả lời. traVeJson = true thì yêu cầu Gemini trả đúng JSON.</summary>
    public string Hoi(string cauHoi, bool traVeJson = false) => HoiAsync(cauHoi, traVeJson).GetAwaiter().GetResult();

    public async Task<string> HoiAsync(string cauHoi, bool traVeJson = false, CancellationToken ct = default)
    {
        var than = new Dictionary<string, object>
        {
            ["contents"] = new[] { new { role = "user", parts = new[] { new { text = cauHoi } } } }
        };
        // Model mới đã bỏ temperature/top_p/top_k nên không gửi các tham số đó.
        if (traVeJson) than["generationConfig"] = new { responseMimeType = "application/json" };
        var noiDung = JsonSerializer.Serialize(than);

        for (var lan = 1; ; lan++)
        {
            using var yeuCau = new HttpRequestMessage(HttpMethod.Post, DiaChi + Uri.EscapeDataString(Model) + ":generateContent");
            yeuCau.Headers.Add("x-goog-api-key", khoa);   // khóa đi trong header, không nằm trên đường dẫn
            yeuCau.Content = new StringContent(noiDung, Encoding.UTF8, "application/json");
            using var phanHoi = await http.SendAsync(yeuCau, ct);
            var chu = await phanHoi.Content.ReadAsStringAsync(ct);
            var ma = (int)phanHoi.StatusCode;
            // 429 (vượt hạn mức) hoặc 5xx: chờ rồi thử lại tối đa 3 lần.
            if ((ma == 429 || ma >= 500) && lan < 3)
            {
                await Task.Delay(TimeSpan.FromSeconds(8 * lan), ct);
                continue;
            }
            if (!phanHoi.IsSuccessStatusCode)
                throw new InvalidOperationException($"Gemini trả về HTTP {ma}: {RutGon(DocLoi(chu), 220)}");
            return DocChu(chu);
        }
    }

    /// <summary>Lấy phần chữ trong candidates[0].content.parts[*].text.</summary>
    private static string DocChu(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var goc = doc.RootElement;
        if (goc.TryGetProperty("candidates", out var dsUngVien) && dsUngVien.GetArrayLength() > 0
            && dsUngVien[0].TryGetProperty("content", out var noiDung) && noiDung.TryGetProperty("parts", out var cacPhan))
        {
            var sb = new StringBuilder();
            foreach (var phan in cacPhan.EnumerateArray())
                if (phan.TryGetProperty("text", out var t)) sb.Append(t.GetString());
            if (sb.Length > 0) return sb.ToString().Trim();
        }
        var lyDo = goc.TryGetProperty("promptFeedback", out var ph) && ph.TryGetProperty("blockReason", out var br) ? br.GetString() : null;
        throw new InvalidOperationException("Gemini không trả lời" + (lyDo is null ? "." : $" (bị chặn: {lyDo})."));
    }

    private static string DocLoi(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var loi) && loi.TryGetProperty("message", out var tn))
                return tn.GetString() ?? json;
        }
        catch (JsonException) { /* không phải JSON: trả nguyên văn */ }
        return json;
    }

    public static string RutGon(string? s, int toiDa)
    {
        s = (s ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        return s.Length <= toiDa ? s : s[..toiDa] + "…";
    }

    /// <summary>Bỏ khung ```json … ``` nếu model vẫn bọc JSON trong khối mã.</summary>
    public static string BoKhungMa(string s)
    {
        s = s.Trim();
        if (!s.StartsWith("```")) return s;
        var dau = s.IndexOf('\n');
        var cuoi = s.LastIndexOf("```", StringComparison.Ordinal);
        return dau > 0 && cuoi > dau ? s[(dau + 1)..cuoi].Trim() : s.Trim('`');
    }

    public void Dispose() => http.Dispose();
}
