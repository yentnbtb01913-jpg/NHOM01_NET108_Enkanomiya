using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QuanLyNhaHangMVC.Services.Ai;

// Gợi ý mô tả món bằng Gemini. Chỉ gửi tên, loại, nhóm, đơn vị, tên ngôn ngữ khác của món; không gửi ảnh.
// Khóa API chỉ đọc tại máy chủ (biến môi trường GEMINI_API_KEY, sau đó Gemini:ApiKey), không bao giờ gửi xuống trình duyệt.
// Kết quả chỉ là gợi ý: dịch vụ không ghi CSDL, Quản lý đọc lại rồi tự bấm Cất.
public sealed class MoTaMonAiService(HttpClient http, IConfiguration cauHinh, ILogger<MoTaMonAiService> nhatKy) : IMoTaMonAiService
{
    private const string DiaChiApi = "https://generativelanguage.googleapis.com";
    public const int DoDaiToiDa = 420;

    // Chống bấm liên tục làm tốn hạn mức: mỗi người cách nhau tối thiểu 3 giây, tối đa 30 lần trong 1 giờ.
    private static readonly TimeSpan KhoangCachToiThieu = TimeSpan.FromSeconds(3);
    private const int SoLanToiDaMoiGio = 30;
    private static readonly Dictionary<int, Queue<DateTime>> LichSuGoi = [];
    private static readonly object KhoaLichSu = new();

    // Bật / tắt AI ở appsettings.json (AI:Bat). Vẫn đọc khóa cũ NhanDienAi:Bat để cấu hình máy cũ không bị tắt ngầm.
    public bool DaCauHinh() =>
        (cauHinh.GetValue<bool?>("AI:Bat") ?? cauHinh.GetValue<bool>("NhanDienAi:Bat")) && LayKhoaApi().Length > 0;

    private string LayKhoaApi()
    {
        var khoa = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        return string.IsNullOrWhiteSpace(khoa) ? cauHinh["Gemini:ApiKey"]?.Trim() ?? "" : khoa.Trim();
    }

    // Tên mô hình từ cấu hình (chấp nhận cả "gemini-..." lẫn "models/gemini-..."), mặc định gemini-2.5-flash.
    private string LayTenMoHinh()
    {
        var moHinh = cauHinh["Gemini:Model"]?.Trim();
        if (string.IsNullOrWhiteSpace(moHinh)) moHinh = "models/gemini-2.5-flash";
        return moHinh.StartsWith("models/", StringComparison.OrdinalIgnoreCase) ? moHinh : "models/" + moHinh;
    }

    // Chặn tên mô hình và phiên bản API ngoài phạm vi cho phép trước khi ghép URL.
    private string LayDuongDan()
    {
        var moHinh = LayTenMoHinh();
        if (!Regex.IsMatch(moHinh, @"^models/[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Tên mô hình Gemini trong cấu hình không hợp lệ.");
        var phienBan = cauHinh["AI:ApiVersion"]?.Trim() ?? "v1beta";
        if (phienBan is not ("v1" or "v1beta"))
            throw new InvalidOperationException("Phiên bản Gemini API phải là v1 hoặc v1beta.");
        return $"{DiaChiApi}/{phienBan}/{moHinh}:generateContent";
    }

    public async Task<string> TaoMoTaMonAsync(YeuCauMoTaMon yeuCau, int nguoiDungId, CancellationToken huy)
    {
        if (!DaCauHinh())
            throw new InvalidOperationException("AI chưa được bật hoặc chưa cấu hình khóa Gemini (GEMINI_API_KEY).");
        var ten = Gon(yeuCau.Ten);
        var loai = Gon(yeuCau.LoaiMon);
        var nhom = Gon(yeuCau.Nhom);
        var donVi = Gon(yeuCau.DonVi);
        var tenKhac = Gon(yeuCau.TenNgonNguKhac);
        if (ten.Length == 0) throw new ArgumentException("Hãy nhập tên món trước khi tạo mô tả.");
        if (ten.Length > 120 || loai.Length > 30 || nhom.Length > 60 || donVi.Length > 30 || tenKhac.Length > 120)
            throw new ArgumentException("Thông tin món để tạo mô tả quá dài.");
        GhiNhanLanGoi(nguoiDungId);

        // Câu lệnh chỉ dùng thông tin đã cho, cấm bịa thành phần / dinh dưỡng / xuất xứ / giá / khuyến mãi.
        var thongTin = new StringBuilder($"Tên món: {ten}. Loại: {(loai.Length > 0 ? loai : "Món ăn")}. ");
        thongTin.Append($"Nhóm thực đơn: {(nhom.Length > 0 ? nhom : "chưa phân nhóm")}. ");
        if (donVi.Length > 0) thongTin.Append($"Đơn vị bán: {donVi}. ");
        if (tenKhac.Length > 0) thongTin.Append($"Tên ngôn ngữ khác: {tenKhac}. ");
        var cauLenh = "Bạn viết mô tả món cho thực đơn của nhà hàng Enkanomiya, hiển thị cho nhân viên và trên website khách hàng. " +
            $"Viết bằng tiếng Việt, 1 đến 2 câu, tối đa {DoDaiToiDa} ký tự, giọng văn mời gọi nhưng mộc mạc, không phóng đại. " +
            "Chỉ dựa vào thông tin dưới đây; không bịa thành phần, nguyên liệu, dinh dưỡng, công dụng sức khỏe, xuất xứ, giá, khuyến mãi hay cam kết. " +
            "Trả về đúng đoạn mô tả bằng văn bản thuần: không tiêu đề, không markdown, không dấu ngoặc kép bao quanh. " + thongTin;

        var (nhietDo, suyNghi) = LayThongSo();
        var noiDungYeuCau = new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = cauLenh } } } },
            generationConfig = new
            {
                temperature = nhietDo,
                maxOutputTokens = 512,
                thinkingConfig = suyNghi.HasValue ? new { thinkingBudget = suyNghi.Value } : null
            }
        };
        using var yeuCauHttp = new HttpRequestMessage(HttpMethod.Post, LayDuongDan());
        yeuCauHttp.Headers.TryAddWithoutValidation("x-goog-api-key", LayKhoaApi());
        yeuCauHttp.Content = new StringContent(JsonSerializer.Serialize(noiDungYeuCau,
            new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }),
            Encoding.UTF8, "application/json");

        HttpResponseMessage traLoi;
        try { traLoi = await http.SendAsync(yeuCauHttp, HttpCompletionOption.ResponseHeadersRead, huy); }
        catch (TaskCanceledException) when (!huy.IsCancellationRequested)
        {
            throw new InvalidOperationException("Gemini phản hồi quá lâu. Hãy thử lại sau ít phút.");
        }
        catch (HttpRequestException ex)
        {
            nhatKy.LogWarning(ex, "Không kết nối được Gemini API khi tạo mô tả món");
            throw new InvalidOperationException("Không kết nối được Gemini. Kiểm tra mạng của máy chủ rồi thử lại.");
        }
        using (traLoi)
        {
            if (!traLoi.IsSuccessStatusCode)
            {
                nhatKy.LogWarning("Gemini API tạo mô tả trả HTTP {MaTrangThai}", (int)traLoi.StatusCode);
                throw new InvalidOperationException(traLoi.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => "Gemini đang quá tải hoặc đã hết hạn mức. Hãy thử lại sau.",
                    HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                        => "Khóa Gemini không hợp lệ hoặc chưa được cấp quyền cho mô hình đang cấu hình.",
                    _ => "Gemini chưa thể tạo mô tả lúc này. Hãy thử lại sau."
                });
            }
            try { return LamSach(DocVanBan(await traLoi.Content.ReadAsStringAsync(huy))); }
            catch (JsonException) { throw new InvalidOperationException("Gemini trả về dữ liệu không đọc được. Hãy thử lại."); }
        }
    }

    // Nhiệt độ lấy từ cấu hình nhưng không quá 0,4 để mô tả bám sát thông tin; Gemini 2.5 tắt chế độ "suy nghĩ" (ThinkingBudget 0) cho nhanh.
    private (double NhietDo, int? SuyNghi) LayThongSo()
    {
        var nhietDo = cauHinh.GetValue<double?>("AI:Temperature") ?? 0.2;
        if (double.IsNaN(nhietDo) || nhietDo < 0 || nhietDo > 2)
            throw new InvalidOperationException("AI:Temperature phải nằm trong khoảng 0 đến 2.");
        int? suyNghi = cauHinh.GetValue<int?>("AI:ThinkingBudget") ?? 0;
        if (suyNghi is < 0 or > 512) suyNghi = 0;
        if (!LayTenMoHinh().StartsWith("models/gemini-2.5-", StringComparison.OrdinalIgnoreCase)) suyNghi = null;
        return (Math.Min(nhietDo, 0.4), suyNghi);
    }

    // Mỗi người: cách nhau ≥ 3 giây và ≤ 30 lần / giờ (đếm cả lần bị lỗi, vì vẫn tốn hạn mức).
    private static void GhiNhanLanGoi(int nguoiDungId)
    {
        var bayGio = DateTime.UtcNow;
        lock (KhoaLichSu)
        {
            if (!LichSuGoi.TryGetValue(nguoiDungId, out var ds)) LichSuGoi[nguoiDungId] = ds = new Queue<DateTime>();
            while (ds.Count > 0 && bayGio - ds.Peek() > TimeSpan.FromHours(1)) ds.Dequeue();
            if (ds.Count > 0 && bayGio - ds.Last() < KhoangCachToiThieu)
                throw new ArgumentException("Bạn vừa tạo mô tả. Hãy đợi vài giây rồi bấm lại.");
            if (ds.Count >= SoLanToiDaMoiGio)
                throw new ArgumentException($"Đã tạo mô tả {SoLanToiDaMoiGio} lần trong 1 giờ. Hãy thử lại sau.");
            ds.Enqueue(bayGio);
        }
    }

    // Đọc chữ trong candidates[0].content.parts[*].text; câu trả lời bị cắt giữa chừng thì báo thử lại.
    private static string DocVanBan(string duLieu)
    {
        using var taiLieu = JsonDocument.Parse(duLieu);
        var goc = taiLieu.RootElement;
        if (!goc.TryGetProperty("candidates", out var ds) || ds.ValueKind != JsonValueKind.Array || ds.GetArrayLength() == 0)
            throw new InvalidOperationException("Gemini không trả về mô tả (có thể nội dung bị bộ lọc an toàn chặn).");
        var ungVien = ds[0];
        if (ungVien.TryGetProperty("finishReason", out var lyDo) && lyDo.ValueKind == JsonValueKind.String && lyDo.GetString() is not "STOP")
            throw new InvalidOperationException("Gemini chưa trả về mô tả hoàn chỉnh. Hãy thử lại.");
        if (!ungVien.TryGetProperty("content", out var noiDung) || !noiDung.TryGetProperty("parts", out var cacPhan))
            throw new InvalidOperationException("Gemini trả về dữ liệu không đúng định dạng.");
        var vanBan = new StringBuilder();
        foreach (var phan in cacPhan.EnumerateArray())
            if (phan.TryGetProperty("text", out var chu) && chu.ValueKind == JsonValueKind.String)
                vanBan.Append(chu.GetString());
        return vanBan.ToString();
    }

    // Làm sạch kết quả: bỏ ký hiệu markdown, nhãn "Mô tả:", ngoặc kép bao quanh, gộp khoảng trắng / xuống dòng;
    // dài quá thì cắt ở cuối câu gần nhất (không có thì cắt ở khoảng trắng và thêm "…").
    public static string LamSach(string vanBan)
    {
        var s = Regex.Replace(vanBan ?? "", @"[*_#`>]+", "");
        s = Regex.Replace(s, @"\s+", " ").Trim();
        s = Regex.Replace(s, @"^(mô tả|mo ta|description)\s*:\s*", "", RegexOptions.IgnoreCase);
        s = s.Trim('"', '“', '”', '\'', ' ');
        if (s.Length == 0) throw new InvalidOperationException("Gemini không tạo được mô tả. Hãy thử lại.");
        if (s.Length <= DoDaiToiDa) return s;
        var cat = s[..DoDaiToiDa];
        var cuoiCau = cat.LastIndexOfAny(['.', '!', '?']);
        if (cuoiCau >= DoDaiToiDa / 2) return cat[..(cuoiCau + 1)];
        var khoangTrang = cat.LastIndexOf(' ');
        return (khoangTrang > 0 ? cat[..khoangTrang] : cat[..(DoDaiToiDa - 1)]).TrimEnd(',', ';', ' ') + "…";
    }

    private static string Gon(string? s) => Regex.Replace(s ?? "", @"\s+", " ").Trim();
}
