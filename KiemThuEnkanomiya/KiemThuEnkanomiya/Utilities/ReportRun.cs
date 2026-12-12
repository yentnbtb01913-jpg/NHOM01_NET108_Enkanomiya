using KiemThuEnkanomiya.Core;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>Một dòng trong quá trình chạy của ca: giờ, loại (BƯỚC / INFO / SQL / LỖI / ẢNH), nội dung.</summary>
public sealed record BuocChay(DateTimeOffset Luc, string Loai, string NoiDung);

/// <summary>Một ảnh chụp trong lúc ca chạy (giữa các bước hoặc lúc kết thúc).</summary>
public sealed record AnhChup(DateTimeOffset Luc, string DuongDan, string MoTa);

/// <summary>
/// Kết quả mong đợi / thực tế theo 2 phần: THÔNG BÁO trên màn hình và HÀNH ĐỘNG của hệ thống
/// (chuyển trang, ở lại, lưu / không lưu…). Ca chỉ Pass khi cả hai phần đều khớp.
/// </summary>
public sealed record SoSanhKetQua(
    string MongDoiThongBao, string MongDoiHanhDong,
    string ThucTeThongBao, string ThucTeHanhDong)
{
    public bool ThongBaoKhop => ChuanHoa(MongDoiThongBao) == ChuanHoa(ThucTeThongBao);
    public bool HanhDongKhop => ChuanHoa(MongDoiHanhDong) == ChuanHoa(ThucTeHanhDong);
    public bool Khop => ThongBaoKhop && HanhDongKhop;
    /// <summary>
    /// Chuẩn hóa trước khi so: bỏ khoảng trắng thừa và dấu phân cách hàng nghìn
    /// ("150.000đ" = "150,000đ" = "150000đ", vì máy chủ định dạng số theo ngôn ngữ của Windows).
    /// </summary>
    public static string ChuanHoa(string? s)
    {
        var gon = string.Join(' ', (s ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return System.Text.RegularExpressions.Regex.Replace(gon, @"(?<=\d)[.,](?=\d{3}(?!\d))", "");
    }
}

/// <summary>Một dòng kết quả của ca, ghi sau khi NUnit chạy xong ca đó.</summary>
public sealed record TestRunRow(
    string FullName,
    string TestName,
    string TestClass,
    string Outcome,
    string Error,
    string Screenshot,
    double DurationSeconds,
    DateTimeOffset CompletedAt,
    string KiemChungSql = "")
{
    public DateTimeOffset BatDau { get; init; }
    public string WorkflowMa { get; init; } = "";
    public string Luong { get; init; } = "";
    public string UseCase { get; init; } = "";
    public IReadOnlyList<SoSanhKetQua> SoSanh { get; init; } = Array.Empty<SoSanhKetQua>();
    public IReadOnlyList<BuocChay> QuaTrinh { get; init; } = Array.Empty<BuocChay>();
    public IReadOnlyList<AnhChup> Anh { get; init; } = Array.Empty<AnhChup>();
    public IReadOnlyList<string> KiemChung { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Gom dữ liệu của từng ca trong lúc chạy (quá trình, ảnh, so sánh KQ, kiểm chứng SQL, workflow)
/// rồi ghi kết quả thật từ NUnit khi ca kết thúc. Khóa theo NUnit FullName nên an toàn khi chạy song song.
/// </summary>
public static class ReportRun
{
    private sealed class DuLieuCa
    {
        public DateTimeOffset BatDau = DateTimeOffset.Now;
        public string WorkflowMa = "", Luong = "", UseCase = "";
        public readonly List<SoSanhKetQua> SoSanh = new();
        public readonly List<BuocChay> QuaTrinh = new();
        public readonly List<AnhChup> Anh = new();
        public readonly List<string> KiemChung = new();
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<string, TestRunRow> Results = new();
    private static readonly Dictionary<string, DuLieuCa> DangChay = new();
    public static DateTimeOffset StartedAt { get; private set; } = DateTimeOffset.Now;

    public static void Start()
    {
        lock (Gate)
        {
            Results.Clear();
            DangChay.Clear();
            StartedAt = DateTimeOffset.Now;
        }
    }

    private static string TenCa() => TestContext.CurrentContext.Test.FullName;

    /// <summary>
    /// Gọi ở [SetUp] của mỗi ca: bắt đầu ghi quá trình, đọc thuộc tính [Workflow] của hàm test (nếu có).
    /// </summary>
    public static void BatDauCa()
    {
        var ca = new DuLieuCa();
        try
        {
            var wf = TestContext.CurrentContext.Test.Method?.GetCustomAttributes<WorkflowAttribute>(true).FirstOrDefault();
            if (wf is not null) { ca.WorkflowMa = wf.Ma; ca.Luong = wf.Luong; ca.UseCase = wf.UseCase; }
        }
        catch { /* không đọc được thuộc tính: để trống, ca vẫn chạy */ }
        lock (Gate) DangChay[TenCa()] = ca;
    }

    /// <summary>Thực hiện việc gì đó trên dữ liệu của ca đang chạy (bỏ qua nếu đang ở ngoài ca test).</summary>
    private static void VoiCaHienTai(Action<DuLieuCa> lam)
    {
        string ten;
        try { ten = TenCa(); } catch { return; }
        lock (Gate)
            if (DangChay.TryGetValue(ten, out var ca)) lam(ca);
    }

    /// <summary>Gắn ca vào workflow + luồng (dùng khi một hàm test chạy nhiều bộ dữ liệu thuộc các luồng khác nhau).</summary>
    public static void GanWorkflow(string ma, string luong, string? useCase = null) =>
        VoiCaHienTai(ca =>
        {
            ca.WorkflowMa = ma;
            ca.Luong = luong;
            if (useCase is not null) ca.UseCase = useCase;
        });

    /// <summary>Ghi một dòng vào quá trình chạy của ca (Log gọi tự động cho mọi dòng nhật ký trong ca).</summary>
    public static void GhiQuaTrinh(string loai, string noiDung) =>
        VoiCaHienTai(ca => ca.QuaTrinh.Add(new BuocChay(DateTimeOffset.Now, loai, noiDung)));

    /// <summary>Ghi ảnh chụp trong lúc chạy.</summary>
    public static void GhiAnh(string duongDan, string moTa) =>
        VoiCaHienTai(ca =>
        {
            ca.Anh.Add(new AnhChup(DateTimeOffset.Now, duongDan, moTa));
            ca.QuaTrinh.Add(new BuocChay(DateTimeOffset.Now, "ẢNH", moTa + " → " + Path.GetFileName(duongDan)));
        });

    /// <summary>Ghi so sánh KQ mong đợi / thực tế (thông báo + hành động) của ca.</summary>
    public static void GhiSoSanh(SoSanhKetQua ss) => VoiCaHienTai(ca => ca.SoSanh.Add(ss));

    /// <summary>
    /// Ghi một dòng kiểm chứng SQL cho ca đang chạy, VD "DonHangs #15: Đang phục vụ, Bàn 3".
    /// Dòng này hiện trong báo cáo và lưu vào bảng KiemThu_KetQuaCa.
    /// </summary>
    public static void GhiKiemChung(string noiDung)
    {
        VoiCaHienTai(ca => ca.KiemChung.Add(noiDung));
        Log.Info("[SQL] Kiểm chứng: " + noiDung);
    }

    public static void Record(double seconds, string? screenshot, string? overrideOutcome = null,
        string? overrideError = null)
    {
        var current = TestContext.CurrentContext;
        string fullName = current.Test.FullName;
        string outcome = overrideOutcome ?? current.Result.Outcome.Status.ToString();
        string message = overrideError ?? current.Result.Message ?? "";
        lock (Gate)
        {
            DangChay.TryGetValue(fullName, out var ca);
            ca ??= new DuLieuCa { BatDau = DateTimeOffset.Now.AddSeconds(-seconds) };
            var row = new TestRunRow(
                fullName, current.Test.Name, current.Test.ClassName ?? "", outcome,
                message, screenshot ?? "", Math.Max(0, seconds), DateTimeOffset.Now,
                string.Join(Environment.NewLine, ca.KiemChung))
            {
                BatDau = ca.BatDau,
                WorkflowMa = ca.WorkflowMa,
                Luong = ca.Luong,
                UseCase = ca.UseCase,
                SoSanh = ca.SoSanh.ToList(),
                QuaTrinh = ca.QuaTrinh.ToList(),
                Anh = ca.Anh.ToList(),
                KiemChung = ca.KiemChung.ToList()
            };
            // Lỗi SetUp đã ghi trước không được bị lần TearDown ghi đè thành Passed.
            if (Results.TryGetValue(fullName, out var previous) &&
                previous.Outcome == "Failed" && row.Outcome != "Failed")
                row = previous;
            Results[fullName] = row;
        }
    }

    public static IReadOnlyList<TestRunRow> Completed()
    {
        lock (Gate) return Results.Values.OrderBy(x => x.BatDau).ThenBy(x => x.TestName).ToList();
    }
}
