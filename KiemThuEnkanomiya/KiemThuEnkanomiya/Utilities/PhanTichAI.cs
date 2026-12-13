using System.Text;
using System.Text.Json;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>Kết quả AI cho một ca: 3 cột cuối sheet TestCases.</summary>
public sealed record KetQuaAI(string PhanTich, string KhacPhuc, string DoiChieuLog);

/// <summary>
/// AI luồng 1: cuối lượt chạy, gửi từng nhóm ca (kịch bản workflow, kết quả mong đợi / thực tế, lỗi, quá trình chạy)
/// cho Gemini để điền 3 cột: Phân tích – đánh giá, Hướng khắc phục, Đối chiếu log.
/// Chưa có khóa Gemini (KhoaTrongCode hoặc GEMINI_API_KEY), hoặc đặt TEST_AI=off, thì bỏ qua: 3 cột để trống, kết quả test KHÔNG bị ảnh hưởng.
/// </summary>
public static class PhanTichAI
{
    private const int SoCaMoiLan = 6;
    private static readonly Dictionary<string, KetQuaAI> KetQua = new();

    /// <summary>Một dòng tóm tắt cho sheet TongQuan / nhật ký (đã chạy model nào, bao nhiêu ca).</summary>
    public static string TrangThai { get; private set; } = "Chưa chạy";

    public static KetQuaAI? Lay(string fullName) => KetQua.TryGetValue(fullName, out var k) ? k : null;

    public static void ChayChoLuotChay(IReadOnlyList<TestRunRow> cacCa)
    {
        KetQua.Clear();
        if (string.Equals(Environment.GetEnvironmentVariable("TEST_AI"), "off", StringComparison.OrdinalIgnoreCase))
        {
            TrangThai = "Đã tắt (TEST_AI=off) – 3 cột AI để trống";
            Log.Info("[AI] " + TrangThai);
            return;
        }
        using var ai = GeminiClient.TaoTuBienMoiTruong(120);
        if (ai is null)
        {
            TrangThai = $"Chưa có khóa Gemini (KhoaTrongCode trong GeminiClient.cs hoặc biến môi trường {GeminiClient.BienKhoa}) – 3 cột AI để trống";
            Log.Info("[AI] " + TrangThai);
            return;
        }

        if (GeminiClient.DangDungKhoaTrongCode)
            Log.Info("[AI] ⚠ Đang dùng khóa dán trong GeminiClient.cs – nhớ xóa khóa trước khi commit.");
        Log.Info($"[AI] Gemini {ai.Model}: phân tích {cacCa.Count} ca, mỗi lần {SoCaMoiLan} ca.");
        int xong = 0, loi = 0;
        foreach (var nhom in cacCa.Chunk(SoCaMoiLan))
        {
            try
            {
                var traLoi = ai.Hoi(TaoCauHoi(nhom), traVeJson: true);
                var ds = DocTraLoi(traLoi);
                for (var i = 0; i < nhom.Length; i++)
                {
                    var muc = ds.FirstOrDefault(x => x.Stt == i + 1);
                    if (muc is null) { loi++; continue; }
                    KetQua[nhom[i].FullName] = new KetQuaAI(muc.PhanTich, muc.KhacPhuc, muc.DoiChieuLog);
                    xong++;
                }
            }
            catch (Exception ex)
            {
                // Lỗi AI (hết hạn mức, mất mạng…) chỉ ghi chú vào cột, không làm hỏng báo cáo.
                loi += nhom.Length;
                var ghiChu = "AI lỗi: " + GeminiClient.RutGon(ex.Message, 160);
                foreach (var ca in nhom) KetQua[ca.FullName] = new KetQuaAI(ghiChu, "", "");
                Log.Error("[AI] " + ghiChu);
            }
        }
        TrangThai = $"Gemini {ai.Model}: đã phân tích {xong}/{cacCa.Count} ca" + (loi > 0 ? $", {loi} ca lỗi" : "");
        Log.Info("[AI] " + TrangThai);
    }

    private sealed class MucTraLoi
    {
        public int Stt { get; set; }
        public string PhanTich { get; set; } = "";
        public string KhacPhuc { get; set; } = "";
        public string DoiChieuLog { get; set; } = "";
    }

    private static List<MucTraLoi> DocTraLoi(string traLoi)
    {
        var json = GeminiClient.BoKhungMa(traLoi);
        var tuyChon = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        // Model có thể trả về mảng, hoặc object bọc mảng trong một khóa bất kỳ.
        using var doc = JsonDocument.Parse(json);
        var mang = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement
            : doc.RootElement.EnumerateObject().Select(p => p.Value).FirstOrDefault(v => v.ValueKind == JsonValueKind.Array);
        if (mang.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Gemini không trả về danh sách JSON như yêu cầu.");
        return JsonSerializer.Deserialize<List<MucTraLoi>>(mang.GetRawText(), tuyChon) ?? new();
    }

    private static string TaoCauHoi(IReadOnlyList<TestRunRow> nhom)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là kiểm thử viên của website Enkanomiya (hệ thống order và quản lý nhà hàng, ASP.NET Core MVC + SQL Server).");
        sb.AppendLine("Dưới đây là kết quả các ca test tự động (Selenium + NUnit) của một lượt chạy. Với MỖI ca, viết bằng tiếng Việt, câu ngắn, dễ hiểu:");
        sb.AppendLine("- phanTich: 2–3 câu đánh giá ca này đạt/không đạt vì sao, dựa trên kết quả mong đợi và thực tế (cả thông báo lẫn hành động).");
        sb.AppendLine("- khacPhuc: nếu Fail hoặc Bỏ qua thì chỉ ra chỗ nên kiểm tra/sửa (web, dữ liệu test hay script test); nếu Pass thì ghi \"Không cần khắc phục\" và gợi ý 1 ca nên test thêm.");
        sb.AppendLine("- doiChieuLog: đối chiếu các dòng quá trình chạy (BƯỚC, SQL, SO SÁNH, LỖI) với kết quả: log có khớp không, dòng nào cho thấy nguyên nhân.");
        sb.AppendLine("Chỉ dựa vào dữ liệu được cung cấp, không bịa chức năng. Trả về DUY NHẤT một mảng JSON dạng:");
        sb.AppendLine("[{\"stt\":1,\"phanTich\":\"...\",\"khacPhuc\":\"...\",\"doiChieuLog\":\"...\"}]");
        sb.AppendLine();
        for (var i = 0; i < nhom.Count; i++)
        {
            var ca = nhom[i];
            sb.AppendLine($"### Ca stt {i + 1}: {ca.TestName}");
            sb.AppendLine($"Trạng thái NUnit: {ca.Outcome}; thời gian {ca.DurationSeconds:0.0} giây");
            if (!string.IsNullOrEmpty(ca.WorkflowMa))
            {
                var wf = DanhMucWorkflow.Tim(ca.WorkflowMa);
                var luong = wf?.Luong.FirstOrDefault(l => l.Ma == ca.Luong);
                sb.AppendLine($"Workflow {ca.WorkflowMa} {wf?.Ten} – luồng {ca.Luong} ({DanhMucWorkflow.LoaiLuong(ca.Luong)}), use case {ca.UseCase}");
                if (luong is not null)
                    sb.AppendLine($"Kịch bản: điều kiện \"{luong.DieuKien}\"; mong đợi thông báo \"{luong.ThongBao}\"; hành động \"{luong.HanhDong}\"");
            }
            foreach (var ss in ca.SoSanh)
                sb.AppendLine($"So sánh: mong đợi [{ss.MongDoiThongBao} | {ss.MongDoiHanhDong}] – thực tế [{ss.ThucTeThongBao} | {ss.ThucTeHanhDong}] => {(ss.Khop ? "khớp" : "KHÔNG khớp")}");
            if (ca.KiemChung.Count > 0) sb.AppendLine("Kiểm chứng SQL: " + string.Join("; ", ca.KiemChung));
            if (!string.IsNullOrWhiteSpace(ca.Error)) sb.AppendLine("Lỗi NUnit: " + GeminiClient.RutGon(ca.Error, 600));
            var qt = ca.QuaTrinh.TakeLast(30).ToList();
            if (qt.Count > 0)
            {
                sb.AppendLine("Quá trình chạy:");
                foreach (var b in qt) sb.AppendLine($"  [{b.Luc:HH:mm:ss}] {b.Loai}: {GeminiClient.RutGon(b.NoiDung, 220)}");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }
}
