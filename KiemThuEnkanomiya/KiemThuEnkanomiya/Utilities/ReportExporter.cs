using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using KiemThuEnkanomiya.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KiemThuEnkanomiya.Utilities;

/// <summary>Dữ liệu một ca đã chuẩn hóa để in ra báo cáo (dùng chung cho HTML, Excel, PDF).</summary>
internal sealed class CaBaoCao
{
    public required TestRunRow Run { get; init; }
    public int Stt { get; init; }
    public string MaCa { get; init; } = "";
    public string Phan { get; init; } = "";
    public string DieuKienTruoc { get; init; } = "";
    public List<string> CacBuoc { get; init; } = new();
    public string MongDoiThongBao { get; init; } = "";
    public string MongDoiHanhDong { get; init; } = "";
    public string ThucTeThongBao { get; init; } = "";
    public string ThucTeHanhDong { get; init; } = "";
    public bool? ThongBaoKhop { get; init; }
    public bool? HanhDongKhop { get; init; }
    public string WorkflowMa { get; init; } = "";
    public string TenWorkflow { get; init; } = "";
    public string Luong { get; init; } = "";
    public string LoaiLuong { get; init; } = "";
    public string UseCase { get; init; } = "";

    public bool Dat => Run.Outcome == "Passed";
    public bool Rot => Run.Outcome == "Failed";
    public string TrangThai => Dat ? "Pass" : Rot ? "Fail" : "Bỏ qua";
    public string MongDoiTongHop => GhepKetQua(MongDoiThongBao, MongDoiHanhDong);
    public string ThucTeTongHop => GhepKetQua(ThucTeThongBao, ThucTeHanhDong);

    /// <summary>Thông báo rỗng được ghi rõ là "(không có thông báo)" để người đọc không tưởng là thiếu dữ liệu.</summary>
    public static string HienThongBao(string s) => string.IsNullOrWhiteSpace(s) ? "(không có thông báo)" : s;

    private static string GhepKetQua(string thongBao, string hanhDong) =>
        string.IsNullOrWhiteSpace(hanhDong) ? thongBao : $"Thông báo: {HienThongBao(thongBao)}\nHành động: {hanhDong}";
}

/// <summary>
/// Xuất báo cáo cho MỖI lượt chạy: TestReport_yyyyMMdd_HHmmss.html / .xlsx / .pdf (cùng mốc giờ với file NhatKy_*.log).
/// Nội dung: tổng quan (biểu đồ tròn, dòng thời gian, theo phần, Thuận / Nghịch), bảng kết quả với
/// KQ mong đợi / thực tế tách THÔNG BÁO và HÀNH ĐỘNG, quá trình chạy từng ca, ảnh nhúng, kiểm chứng SQL,
/// "Kịch bản test của workflow" và nhật ký đầy đủ.
/// Trạng thái Pass / Fail luôn lấy từ NUnit. Mỗi định dạng xuất riêng: một định dạng lỗi không làm mất định dạng khác.
/// </summary>
public static class ReportExporter
{
    private const string NguoiLam = "Nhóm 01 - NET108  |  Dự án tốt nghiệp Enkanomiya";
    private const string MauXanh = "#1F7A3A", MauDo = "#B42318", MauVang = "#B7791F", MauChinh = "#17314F", MauPhu = "#087E8B";

    public static void Write(IReadOnlyList<TestRunRow> runs, DateTimeOffset started)
    {
        string directory;
        try { directory = ProjectPaths.EnsureOutputDirectory("TestReport"); }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine("LỖI TẠO THƯ MỤC TestReport: " + ex.Message);
            return;
        }

        var cases = ChuanBi(runs);
        var ketThuc = DateTimeOffset.Now;
        var goc = "TestReport_" + Log.MocThoiGian;
        for (var i = 1; File.Exists(Path.Combine(directory, goc + ".html")); i++) goc = $"TestReport_{Log.MocThoiGian}_{i}";

        XuatMot("HTML",  Path.Combine(directory, goc + ".html"), p => WriteHtml(cases, started, ketThuc, p), directory);
        XuatMot("Excel", Path.Combine(directory, goc + ".xlsx"), p => WriteExcel(cases, started, ketThuc, p), directory);
        XuatMot("PDF",   Path.Combine(directory, goc + ".pdf"),  p => WritePdf(cases, started, ketThuc, p), directory);
    }

    // ============================ Chuẩn bị dữ liệu ============================

    private static List<CaBaoCao> ChuanBi(IReadOnlyList<TestRunRow> runs)
    {
        var ds = new List<CaBaoCao>();
        var stt = 0;
        foreach (var r in runs.OrderBy(x => x.BatDau).ThenBy(x => x.TestName))
        {
            var rule = EvidenceNames.Tim(r.FullName, r.TestName);
            var buoc = r.QuaTrinh.Where(x => x.Loai == "BƯỚC").Select(x => x.NoiDung).ToList();
            if (buoc.Count == 0 && !string.IsNullOrWhiteSpace(rule?.Steps)) buoc.Add(rule!.Steps);

            string mdTB, mdHD, ttTB, ttHD;
            bool? tbKhop = null, hdKhop = null;
            if (r.SoSanh.Count > 0)
            {
                mdTB = string.Join("\n", r.SoSanh.Select(x => x.MongDoiThongBao));
                mdHD = string.Join("\n", r.SoSanh.Select(x => x.MongDoiHanhDong));
                ttTB = string.Join("\n", r.SoSanh.Select(x => x.ThucTeThongBao));
                ttHD = string.Join("\n", r.SoSanh.Select(x => x.ThucTeHanhDong));
                tbKhop = r.SoSanh.All(x => x.ThongBaoKhop);
                hdKhop = r.SoSanh.All(x => x.HanhDongKhop);
            }
            else
            {
                // Ca chưa so sánh theo 2 phần (VD kiểm tra dữ liệu SQL): mong đợi lấy từ EvidenceNames.json.
                mdTB = rule?.Expected ?? "Xem Assert trong ca NUnit";
                mdHD = "";
                ttTB = r.Outcome == "Passed" ? "Đúng như mong đợi (NUnit Passed)"
                     : string.IsNullOrWhiteSpace(r.Error) ? r.Outcome : DongDau(r.Error);
                ttHD = "";
            }

            var wf = DanhMucWorkflow.Tim(r.WorkflowMa);
            ds.Add(new CaBaoCao
            {
                Run = r,
                Stt = ++stt,
                MaCa = (rule?.FileName ?? "TC") + "_" + Regex.Replace(r.TestName, @"[^a-zA-Z0-9_-]", "_"),
                Phan = rule?.Part ?? "Chưa phân loại",
                DieuKienTruoc = rule?.Precondition ?? "Cấu hình đọc từ Config/appsettings.json",
                CacBuoc = buoc,
                MongDoiThongBao = mdTB, MongDoiHanhDong = mdHD,
                ThucTeThongBao = ttTB, ThucTeHanhDong = ttHD,
                ThongBaoKhop = tbKhop, HanhDongKhop = hdKhop,
                WorkflowMa = r.WorkflowMa,
                TenWorkflow = wf?.Ten ?? "",
                Luong = r.Luong,
                LoaiLuong = DanhMucWorkflow.LoaiLuong(r.Luong),
                UseCase = string.IsNullOrEmpty(r.UseCase) ? wf?.UseCase ?? "" : r.UseCase
            });
        }
        return ds;
    }

    private static string DongDau(string s) => (s ?? "").Split('\n')[0].Trim();

    private static void XuatMot(string loai, string path, Action<string> ghi, string directory)
    {
        try
        {
            ghi(path);
            TestContext.Progress.WriteLine($"[TESTREPORT] {path}");
            Log.Info($"Đã xuất báo cáo {loai}: {Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            if (File.Exists(path)) { try { File.Delete(path); } catch { /* bỏ qua */ } }
            TestContext.Progress.WriteLine($"LỖI XUẤT {loai}: {ex.Message}");
            try
            {
                File.AppendAllText(Path.Combine(directory, "LoiXuatBaoCao.txt"),
                    $"[{DateTimeOffset.Now:O}] {loai}: {ex}{Environment.NewLine}");
            }
            catch { /* ổ đĩa không ghi được: lỗi vẫn hiện trên Progress */ }
        }
    }

    private static string MoiTruong() =>
        string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            ? "GitHub Actions (CI)" : "Máy cá nhân " + Environment.MachineName;

    private static string TrinhDuyet()
    {
        try { var c = Config.ConfigReader.Load(); return $"{c.Browser}{(c.Headless ? " (ẩn)" : "")} · {c.BaseUrl}"; }
        catch { return "?"; }
    }

    private static string ThongTinSql()
    {
        var t = VongDoiLuotChay.CoSoDuLieuDangDung;
        return t is null ? "Chưa kết nối" : $"{t.MayChu} / {t.Database} (SQL Server {t.PhienBan})";
    }

    private static string NhatKyGoc()
    {
        try { return Log.DuongDanFile is { } p && File.Exists(p) ? File.ReadAllText(p) : ""; }
        catch { return ""; }
    }

    private static string AnhCuoi(CaBaoCao c) =>
        c.Run.Anh.LastOrDefault(a => File.Exists(a.DuongDan))?.DuongDan
        ?? (File.Exists(c.Run.Screenshot) ? c.Run.Screenshot : "");

    /// <summary>Thống kê luồng workflow: mỗi luồng có những ca nào, đạt / rớt bao nhiêu.</summary>
    private static List<(Workflow Wf, LuongWorkflow Luong, List<CaBaoCao> Ca)> ThongKeLuong(List<CaBaoCao> cases) =>
        DanhMucWorkflow.TatCa
            .SelectMany(w => w.Luong.Select(l => (w, l, cases.Where(c => c.Luong == l.Ma).ToList())))
            .ToList();

    // ============================ SVG (dùng cho HTML và PDF) ============================

    private static string SvgTron(int dat, int rot, int boQua, int kichThuoc = 220)
    {
        var tong = Math.Max(1, dat + rot + boQua);
        double r = 70, chuVi = 2 * Math.PI * r, batDau = 0;
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 220 220\" width=\"{kichThuoc}\" height=\"{kichThuoc}\">");
        sb.Append("<circle cx=\"110\" cy=\"110\" r=\"70\" fill=\"none\" stroke=\"#E5E9EF\" stroke-width=\"34\"/>");
        foreach (var (so, mau) in new[] { (dat, MauXanh), (rot, MauDo), (boQua, MauVang) })
        {
            if (so == 0) continue;
            var dai = chuVi * so / tong;
            sb.Append(CultureInfo.InvariantCulture,
                $"<circle cx=\"110\" cy=\"110\" r=\"70\" fill=\"none\" stroke=\"{mau}\" stroke-width=\"34\" " +
                $"stroke-dasharray=\"{dai:0.##} {chuVi - dai:0.##}\" stroke-dashoffset=\"{-batDau:0.##}\" transform=\"rotate(-90 110 110)\"/>");
            batDau += dai;
        }
        var tiLe = 100.0 * dat / tong;
        sb.Append(CultureInfo.InvariantCulture,
            $"<text x=\"110\" y=\"106\" text-anchor=\"middle\" font-family=\"Arial\" font-size=\"30\" font-weight=\"bold\" fill=\"{MauChinh}\">{tiLe:0.#}%</text>");
        sb.Append("<text x=\"110\" y=\"130\" text-anchor=\"middle\" font-family=\"Arial\" font-size=\"13\" fill=\"#5B6B7C\">ca đạt</text></svg>");
        return sb.ToString();
    }

    /// <summary>
    /// Vẽ dòng thời gian chạy. Trục thời gian luôn tính trên toàn bộ lượt chạy;
    /// batDau / soDong chọn một đoạn ca để vẽ (PDF chia nhiều đoạn để mỗi hình không cao quá một trang).
    /// </summary>
    private static string SvgDongThoiGian(List<CaBaoCao> cases, int rong = 1100, int batDau = 0, int soDong = int.MaxValue)
    {
        if (cases.Count == 0 || batDau >= cases.Count) return "";
        var t0 = cases.Min(c => c.Run.BatDau);
        var t1 = cases.Max(c => c.Run.CompletedAt);
        var tongGiay = Math.Max(1, (t1 - t0).TotalSeconds);
        var doan = cases.Skip(batDau).Take(soDong).ToList();
        const int nhan = 300, dong = 18, tren = 28;
        var vung = rong - nhan - 20;
        var cao = tren + doan.Count * dong + 10;
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {rong} {cao}\" width=\"100%\" font-family=\"Arial\" font-size=\"11\">");
        for (var k = 0; k <= 5; k++)
        {
            var x = nhan + vung * k / 5.0;
            var giay = tongGiay * k / 5.0;
            sb.Append(CultureInfo.InvariantCulture,
                $"<rect x=\"{x - 0.5:0.#}\" y=\"{tren - 6}\" width=\"1\" height=\"{cao - tren + 6}\" fill=\"#E2E8F0\"/>" +
                $"<text x=\"{x:0.#}\" y=\"{tren - 10}\" text-anchor=\"middle\" fill=\"#64748B\">{t0.AddSeconds(giay):HH:mm:ss}</text>");
        }
        for (var i = 0; i < doan.Count; i++)
        {
            var c = doan[i];
            var y = tren + i * dong;
            var x = nhan + vung * (c.Run.BatDau - t0).TotalSeconds / tongGiay;
            var w = Math.Max(3, vung * c.Run.DurationSeconds / tongGiay);
            var mau = c.Dat ? MauXanh : c.Rot ? MauDo : MauVang;
            var ten = c.Run.TestName.Length > 46 ? c.Run.TestName[..45] + "…" : c.Run.TestName;
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{nhan - 8}\" y=\"{y + 12}\" text-anchor=\"end\" fill=\"#1E293B\">{E(ten)}</text>" +
                $"<rect x=\"{x:0.#}\" y=\"{y + 3}\" width=\"{w:0.#}\" height=\"12\" rx=\"3\" fill=\"{mau}\"><title>{E(c.Run.TestName)}: {c.Run.DurationSeconds:0.0}s ({c.TrangThai})</title></rect>");
        }
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static string E(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");

    // ============================ HTML ============================

    private static string AnhBase64(string path)
    {
        try
        {
            var loai = path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpeg";
            return $"data:image/{loai};base64,{Convert.ToBase64String(File.ReadAllBytes(path))}";
        }
        catch { return ""; }
    }

    private static void WriteHtml(List<CaBaoCao> cases, DateTimeOffset started, DateTimeOffset ketThuc, string path)
    {
        int dat = cases.Count(c => c.Dat), rot = cases.Count(c => c.Rot), boQua = cases.Count - dat - rot;
        var sb = new StringBuilder();
        sb.Append("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.Append("<title>Báo cáo kiểm thử Enkanomiya – ").Append(E(Log.MocThoiGian)).Append("</title><style>").Append(CssHtml).Append("</style></head><body>");

        // ---- Đầu trang
        sb.Append("<header class=\"dau\"><div><h1>Báo cáo kiểm thử tự động – Enkanomiya</h1><p>").Append(E(NguoiLam)).Append("</p></div>");
        sb.Append("<div class=\"tt\"><span>Bắt đầu: <b>").Append(E(started.ToString("dd/MM/yyyy HH:mm:ss"))).Append("</b></span>");
        sb.Append("<span>Kết thúc: <b>").Append(E(ketThuc.ToString("dd/MM/yyyy HH:mm:ss"))).Append("</b></span>");
        sb.Append("<span>Môi trường: <b>").Append(E(MoiTruong())).Append("</b></span>");
        sb.Append("<span>Trình duyệt: <b>").Append(E(TrinhDuyet())).Append("</b></span>");
        sb.Append("<span>SQL Server: <b>").Append(E(ThongTinSql())).Append("</b></span>");
        sb.Append("<span>Nhật ký: <b>").Append(E(Path.GetFileName(Log.DuongDanFile ?? ""))).Append("</b></span></div></header>");
        sb.Append("<nav><a href=\"#tong-quan\">Tổng quan</a><a href=\"#ket-qua\">Kết quả chi tiết</a><a href=\"#workflow\">Kịch bản test của workflow</a><a href=\"#nhat-ky\">Nhật ký</a></nav><main>");

        // ---- Tổng quan
        var tongGiay = cases.Count == 0 ? 0 : (cases.Max(c => c.Run.CompletedAt) - cases.Min(c => c.Run.BatDau)).TotalSeconds;
        sb.Append("<section id=\"tong-quan\"><h2>Tổng quan</h2><div class=\"o-so\">");
        foreach (var (ten, so, lop) in new[] { ("Tổng số ca", cases.Count.ToString(), ""), ("Pass", dat.ToString(), "xanh"), ("Fail", rot.ToString(), "do"), ("Bỏ qua", boQua.ToString(), "vang"),
                                               ("Luồng Thuận", cases.Count(c => c.LoaiLuong == "Thuận").ToString(), ""), ("Luồng Nghịch", cases.Count(c => c.LoaiLuong == "Nghịch").ToString(), ""),
                                               ("Thời gian chạy", tongGiay.ToString("0.0", CultureInfo.InvariantCulture) + " s", "") })
            sb.Append("<div class=\"o ").Append(lop).Append("\"><span>").Append(E(ten)).Append("</span><strong>").Append(E(so)).Append("</strong></div>");
        sb.Append("</div><div class=\"hang-bieu-do\"><div class=\"the bieu-do-tron\"><h3>Tỷ lệ Pass / Fail</h3>").Append(SvgTron(dat, rot, boQua));
        sb.Append("<ul class=\"chu-giai\"><li><i style=\"background:").Append(MauXanh).Append("\"></i>Pass ").Append(dat).Append("</li><li><i style=\"background:").Append(MauDo).Append("\"></i>Fail ").Append(rot)
          .Append("</li><li><i style=\"background:").Append(MauVang).Append("\"></i>Bỏ qua ").Append(boQua).Append("</li></ul></div>");
        sb.Append("<div class=\"the\"><h3>Kết quả theo phần</h3><table class=\"gon\"><thead><tr><th>Phần</th><th>Số ca</th><th>Pass</th><th>Fail</th><th></th></tr></thead><tbody>");
        foreach (var g in cases.GroupBy(c => c.Phan).OrderBy(g => g.Key))
        {
            int gd = g.Count(c => c.Dat), gr = g.Count(c => c.Rot);
            sb.Append("<tr><td>").Append(E(g.Key)).Append("</td><td>").Append(g.Count()).Append("</td><td class=\"xanh\">").Append(gd).Append("</td><td class=\"do\">").Append(gr)
              .Append("</td><td><div class=\"thanh\"><b style=\"width:").Append((100.0 * gd / g.Count()).ToString("0.#", CultureInfo.InvariantCulture)).Append("%\"></b></div></td></tr>");
        }
        sb.Append("</tbody></table></div></div>");
        sb.Append("<div class=\"the\"><h3>Dòng thời gian chạy (mỗi thanh là một ca, rê chuột để xem thời gian)</h3>").Append(SvgDongThoiGian(cases)).Append("</div></section>");

        // ---- Kết quả chi tiết
        sb.Append("<section id=\"ket-qua\"><h2>Kết quả chi tiết</h2>");
        sb.Append("<div class=\"loc\"><button data-loc=\"tat-ca\" class=\"chon\">Tất cả</button><button data-loc=\"Pass\">Pass</button><button data-loc=\"Fail\">Fail</button><button data-loc=\"Bỏ qua\">Bỏ qua</button>");
        sb.Append("<button data-loc=\"Thuận\">Luồng Thuận</button><button data-loc=\"Nghịch\">Luồng Nghịch</button><input id=\"tim\" placeholder=\"Tìm mã ca, tên ca, workflow…\"></div>");
        sb.Append("<p class=\"ghi-chu\">Ca chỉ <b>Pass</b> khi cả <b>thông báo</b> và <b>hành động</b> thực tế khớp kết quả mong đợi. Bấm vào một dòng để xem quá trình chạy, ảnh chụp, kiểm chứng SQL.</p>");
        sb.Append("<table class=\"ket-qua\"><thead><tr><th>STT</th><th>Mã ca</th><th>Workflow / Luồng</th><th>Tên ca</th><th colspan=\"2\">Kết quả mong đợi</th><th colspan=\"2\">Kết quả thực tế</th><th>Pass / Fail</th><th>Giây</th></tr>");
        sb.Append("<tr class=\"phu\"><th></th><th></th><th></th><th></th><th>Thông báo</th><th>Hành động</th><th>Thông báo</th><th>Hành động</th><th></th><th></th></tr></thead><tbody>");
        foreach (var c in cases)
        {
            var lop = c.Dat ? "dat" : c.Rot ? "rot" : "bo-qua";
            sb.Append("<tr class=\"dong ").Append(lop).Append("\" data-trang-thai=\"").Append(E(c.TrangThai)).Append("\" data-luong=\"").Append(E(c.LoaiLuong))
              .Append("\" id=\"ca-").Append(c.Stt).Append("\" data-tim=\"").Append(E((c.MaCa + " " + c.Run.TestName + " " + c.Luong + " " + c.TenWorkflow).ToLowerInvariant())).Append("\">");
            sb.Append("<td>").Append(c.Stt).Append("</td><td class=\"ma\">").Append(E(c.MaCa)).Append("</td><td>");
            if (!string.IsNullOrEmpty(c.Luong))
                sb.Append("<span class=\"nhan ").Append(c.LoaiLuong == "Thuận" ? "thuan" : "nghich").Append("\">").Append(E(c.Luong)).Append("</span><br><small>").Append(E(c.TenWorkflow)).Append("</small>");
            sb.Append("</td><td>").Append(E(c.Run.TestName)).Append("</td>");
            sb.Append("<td>").Append(E(CaBaoCao.HienThongBao(c.MongDoiThongBao))).Append("</td><td>").Append(E(c.MongDoiHanhDong)).Append("</td>");
            sb.Append("<td class=\"").Append(c.ThongBaoKhop == false ? "lech" : "").Append("\">").Append(DauKhop(c.ThongBaoKhop)).Append(E(CaBaoCao.HienThongBao(c.ThucTeThongBao))).Append("</td>");
            sb.Append("<td class=\"").Append(c.HanhDongKhop == false ? "lech" : "").Append("\">").Append(DauKhop(c.HanhDongKhop)).Append(E(c.ThucTeHanhDong)).Append("</td>");
            sb.Append("<td><span class=\"tt-ca ").Append(lop).Append("\">").Append(E(c.TrangThai)).Append("</span></td><td>")
              .Append(c.Run.DurationSeconds.ToString("0.0", CultureInfo.InvariantCulture)).Append("</td></tr>");

            // Dòng chi tiết (ẩn, bấm vào dòng trên để mở)
            sb.Append("<tr class=\"chi-tiet\" hidden><td colspan=\"10\"><div class=\"luoi-ct\"><div>");
            sb.Append("<p><b>Use case:</b> ").Append(E(c.UseCase)).Append(" &nbsp; <b>Phần:</b> ").Append(E(c.Phan)).Append("</p>");
            sb.Append("<p><b>Điều kiện trước:</b> ").Append(E(c.DieuKienTruoc)).Append("</p>");
            sb.Append("<p><b>NUnit:</b> <code>").Append(E(c.Run.FullName)).Append("</code></p>");
            if (c.Run.KiemChung.Count > 0)
            {
                sb.Append("<h4>Kiểm chứng SQL Server</h4><ul class=\"sql\">");
                foreach (var k in c.Run.KiemChung) sb.Append("<li>").Append(E(k)).Append("</li>");
                sb.Append("</ul>");
            }
            if (!string.IsNullOrWhiteSpace(c.Run.Error))
                sb.Append("<h4>Thông báo lỗi (NUnit)</h4><pre class=\"loi\">").Append(E(c.Run.Error)).Append("</pre>");
            var ai = PhanTichAI.Lay(c.Run.FullName);
            if (ai is not null)
            {
                sb.Append("<h4>Phân tích AI (Gemini)</h4><ul class=\"ai\">");
                if (ai.PhanTich.Length > 0) sb.Append("<li><b>Đánh giá:</b> ").Append(E(ai.PhanTich)).Append("</li>");
                if (ai.KhacPhuc.Length > 0) sb.Append("<li><b>Khắc phục:</b> ").Append(E(ai.KhacPhuc)).Append("</li>");
                if (ai.DoiChieuLog.Length > 0) sb.Append("<li><b>Đối chiếu log:</b> ").Append(E(ai.DoiChieuLog)).Append("</li>");
                sb.Append("</ul>");
            }
            sb.Append("<h4>Quá trình chạy</h4><table class=\"qt\"><tbody>");
            foreach (var b in c.Run.QuaTrinh)
                sb.Append("<tr class=\"qt-").Append(E(LopQuaTrinh(b.Loai))).Append("\"><td>").Append(b.Luc.ToString("HH:mm:ss.fff")).Append("</td><td>").Append(E(b.Loai))
                  .Append("</td><td>").Append(E(b.NoiDung)).Append("</td></tr>");
            sb.Append("</tbody></table></div><div class=\"anh\">");
            foreach (var a in c.Run.Anh.Where(a => File.Exists(a.DuongDan)))
            {
                var du = AnhBase64(a.DuongDan);
                if (du.Length == 0) continue;
                sb.Append("<figure><img loading=\"lazy\" src=\"").Append(du).Append("\" alt=\"").Append(E(a.MoTa)).Append("\"><figcaption>")
                  .Append(a.Luc.ToString("HH:mm:ss")).Append(" – ").Append(E(a.MoTa)).Append("</figcaption></figure>");
            }
            sb.Append("</div></div></td></tr>");
        }
        sb.Append("</tbody></table></section>");

        // ---- Kịch bản test của workflow
        var thongKe = ThongKeLuong(cases);
        var coCa = thongKe.Count(x => x.Ca.Count > 0);
        sb.Append("<section id=\"workflow\"><h2>Kịch bản test của workflow</h2>");
        sb.Append("<p class=\"ghi-chu\">Mỗi workflow có luồng <b>Thuận</b> (người dùng làm đúng) và các luồng <b>Nghịch</b> (hệ thống phải chặn), chạy song song trong cùng lượt test. ")
          .Append("Nguồn: <code>KichBanWorkflow.md</code> / <code>Config/Workflow.json</code>. Đã có ca tự động cho <b>").Append(coCa).Append("/").Append(thongKe.Count).Append("</b> luồng.</p>");
        foreach (var wf in DanhMucWorkflow.TatCa)
        {
            var dongWf = thongKe.Where(x => x.Wf.Ma == wf.Ma).ToList();
            var caWf = dongWf.SelectMany(x => x.Ca).ToList();
            sb.Append("<details class=\"wf\"").Append(caWf.Count > 0 ? " open" : "").Append("><summary><b>").Append(E(wf.Ma)).Append("</b> ").Append(E(wf.Ten))
              .Append(" <small>").Append(E(wf.UseCase)).Append("</small><span class=\"dem\">");
            sb.Append(caWf.Count == 0 ? "Chưa có ca tự động" : $"{caWf.Count(c => c.Dat)}/{caWf.Count} ca Pass");
            sb.Append("</span></summary><table class=\"gon\"><thead><tr><th>Luồng</th><th>Loại</th><th>Tình huống</th><th>Thông báo mong đợi</th><th>Hành động mong đợi</th><th>Test case</th><th>Ca tự động</th><th>Kết quả</th></tr></thead><tbody>");
            foreach (var (_, l, ca) in dongWf)
            {
                sb.Append("<tr><td><b>").Append(E(l.Ma)).Append("</b></td><td><span class=\"nhan ").Append(l.Loai == "Thuận" ? "thuan" : "nghich").Append("\">").Append(E(l.Loai)).Append("</span></td><td>")
                  .Append(E(l.DieuKien)).Append("</td><td>").Append(E(l.ThongBao)).Append("</td><td>").Append(E(l.HanhDong)).Append("</td><td>").Append(E(l.TestCase)).Append("</td><td>");
                foreach (var c in ca) sb.Append("<a href=\"#ca-").Append(c.Stt).Append("\">").Append(E(c.Run.TestName)).Append("</a><br>");
                sb.Append("</td><td>");
                if (ca.Count == 0) sb.Append("<span class=\"mo\">Chưa có ca tự động</span>");
                else sb.Append("<span class=\"tt-ca ").Append(ca.All(x => x.Dat) ? "dat" : ca.Any(x => x.Rot) ? "rot" : "bo-qua").Append("\">")
                       .Append(ca.Count(x => x.Dat)).Append("/").Append(ca.Count).Append(" Pass</span>");
                sb.Append("</td></tr>");
            }
            sb.Append("</tbody></table></details>");
        }
        sb.Append("</section>");

        // ---- Nhật ký
        sb.Append("<section id=\"nhat-ky\"><h2>Nhật ký lượt chạy (").Append(E(Path.GetFileName(Log.DuongDanFile ?? ""))).Append(")</h2><pre class=\"log\">")
          .Append(E(NhatKyGoc())).Append("</pre></section></main>");
        sb.Append("<div id=\"phong-to\" hidden><img alt=\"\"></div><script>").Append(JsHtml).Append("</script></body></html>");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    private static string DauKhop(bool? khop) => khop switch { true => "<b class=\"dau-ok\">✓</b> ", false => "<b class=\"dau-sai\">✗</b> ", _ => "" };

    /// <summary>PDF dùng chữ thay cho ký hiệu ✓ / ✗ vì font Arial không có hai ký hiệu này.</summary>
    private static string DauKhopPdf(bool? khop) => khop switch { true => "[Khớp] ", false => "[LỆCH] ", _ => "" };

    private static string LopQuaTrinh(string loai) => loai switch
    {
        "BƯỚC" => "buoc", "SQL" => "sql", "LỖI" => "loi", "SO SÁNH" => "ss", "ẢNH" => "anh", _ => "info"
    };

    private const string CssHtml = """
        *{box-sizing:border-box}body{margin:0;font-family:"Segoe UI",Arial,sans-serif;color:#18283E;background:#F4F6F9;font-size:14px}
        .dau{background:#17314F;color:#fff;padding:22px 32px;display:flex;flex-wrap:wrap;gap:18px;justify-content:space-between}
        .dau h1{margin:0 0 4px;font-size:26px}.dau p{margin:0;color:#C9D6E5}.tt{display:grid;grid-template-columns:repeat(2,minmax(240px,auto));gap:4px 26px;font-size:13px;color:#C9D6E5}.tt b{color:#fff}
        nav{position:sticky;top:0;z-index:5;background:#fff;border-bottom:1px solid #DDE3EA;padding:0 32px;display:flex;gap:4px}
        nav a{padding:12px 16px;color:#17314F;text-decoration:none;font-weight:600}nav a:hover{background:#EEF3F8}
        main{padding:18px 32px 60px}section{margin-bottom:34px}h2{color:#17314F;border-left:5px solid #087E8B;padding-left:10px}
        .o-so{display:flex;flex-wrap:wrap;gap:12px}.o{background:#fff;border:1px solid #DDE3EA;border-radius:10px;padding:12px 20px;min-width:130px}
        .o span{color:#64748B;font-size:12px}.o strong{display:block;font-size:26px}.o.xanh strong{color:#1F7A3A}.o.do strong{color:#B42318}.o.vang strong{color:#B7791F}
        .hang-bieu-do{display:grid;grid-template-columns:300px 1fr;gap:16px;margin:16px 0}.the{background:#fff;border:1px solid #DDE3EA;border-radius:10px;padding:14px 18px;margin-bottom:16px}
        .the h3{margin:0 0 10px;font-size:15px;color:#334155}.bieu-do-tron{text-align:center}.chu-giai{list-style:none;padding:0;display:flex;justify-content:center;gap:14px}
        .chu-giai i{display:inline-block;width:12px;height:12px;border-radius:3px;margin-right:5px;vertical-align:-1px}
        table{border-collapse:collapse;width:100%;background:#fff}th,td{border:1px solid #E2E8F0;padding:7px 9px;text-align:left;vertical-align:top}
        th{background:#EEF3F8;color:#17314F}td.xanh{color:#1F7A3A;font-weight:600}td.do{color:#B42318;font-weight:600}
        .thanh{background:#F6D5D2;height:10px;border-radius:5px;min-width:120px}.thanh b{display:block;height:10px;border-radius:5px;background:#1F7A3A}
        .loc{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:8px}.loc button{border:1px solid #C7D2DE;background:#fff;border-radius:16px;padding:5px 14px;cursor:pointer}
        .loc button.chon{background:#17314F;color:#fff;border-color:#17314F}.loc input{flex:1;min-width:220px;border:1px solid #C7D2DE;border-radius:16px;padding:5px 14px}
        .ghi-chu{color:#475569}.ket-qua tr.phu th{font-weight:500;font-size:12px}
        .ket-qua tr.dong{cursor:pointer}.ket-qua tr.dong:hover{filter:brightness(.97)}tr.dat td{background:#F1FAF3}tr.rot td{background:#FDECEA}tr.bo-qua td{background:#FDF6E7}
        td.ma{font-family:Consolas,monospace;font-size:12px}td.lech{outline:2px solid #B42318;outline-offset:-2px}
        .dau-ok{color:#1F7A3A}.dau-sai{color:#B42318}.tt-ca{font-weight:700;padding:2px 10px;border-radius:12px;color:#fff;white-space:nowrap}
        .tt-ca.dat{background:#1F7A3A}.tt-ca.rot{background:#B42318}.tt-ca.bo-qua{background:#B7791F}
        .nhan{font-size:12px;font-weight:700;padding:1px 8px;border-radius:10px;white-space:nowrap}.nhan.thuan{background:#DCF2E3;color:#1F7A3A}.nhan.nghich{background:#FBE3E1;color:#B42318}
        .chi-tiet>td{background:#fff!important;padding:14px}.luoi-ct{display:grid;grid-template-columns:minmax(380px,1fr) minmax(300px,1fr);gap:18px}
        .luoi-ct h4{margin:12px 0 6px;color:#17314F}.luoi-ct p{margin:4px 0}code{font-size:12px;background:#F1F5F9;padding:1px 4px;border-radius:4px}
        ul.sql{margin:0;padding-left:18px;color:#0E5E68}ul.ai{margin:0;padding-left:18px;color:#5B21B6}pre.loi{white-space:pre-wrap;background:#FDECEA;color:#7A1C14;padding:8px;border-radius:6px;font-size:12px;max-height:260px;overflow:auto}
        table.qt td{font-size:12px;padding:3px 6px;border:none;border-bottom:1px solid #EEF2F6}table.qt td:first-child{font-family:Consolas,monospace;color:#64748B;white-space:nowrap}
        table.qt td:nth-child(2){font-weight:700;white-space:nowrap}.qt-buoc td:nth-child(2){color:#17314F}.qt-sql td:nth-child(2){color:#0E7490}.qt-loi td{color:#B42318}.qt-ss td:nth-child(2){color:#7C3AED}.qt-anh td:nth-child(2){color:#B7791F}
        .anh{display:flex;flex-direction:column;gap:10px}.anh figure{margin:0;border:1px solid #DDE3EA;border-radius:8px;overflow:hidden}
        .anh img{width:100%;display:block;cursor:zoom-in}.anh figcaption{font-size:12px;color:#475569;padding:4px 8px;background:#F8FAFC}
        details.wf{background:#fff;border:1px solid #DDE3EA;border-radius:10px;margin-bottom:10px}details.wf summary{padding:10px 14px;cursor:pointer;font-size:15px}
        details.wf summary small{color:#64748B;margin-left:6px}details.wf .dem{float:right;color:#334155;font-size:13px}details.wf table{border-top:1px solid #DDE3EA}
        table.gon td,table.gon th{font-size:13px}.mo{color:#94A3B8;font-style:italic}
        pre.log{background:#0F172A;color:#E2E8F0;padding:14px;border-radius:8px;font-size:12px;max-height:520px;overflow:auto;white-space:pre-wrap}
        #phong-to{position:fixed;inset:0;background:rgba(15,23,42,.85);display:flex;align-items:center;justify-content:center;z-index:20;cursor:zoom-out}
        #phong-to img{max-width:95vw;max-height:95vh;box-shadow:0 10px 40px #000}#phong-to[hidden]{display:none}
        @media print{nav,.loc{display:none}.chi-tiet{display:table-row!important}}
        """;

    private const string JsHtml = """
        document.querySelectorAll('tr.dong').forEach(tr => tr.addEventListener('click', () => {
          const ct = tr.nextElementSibling; ct.hidden = !ct.hidden; }));
        let loc = 'tat-ca';
        function apDung() {
          const tu = document.getElementById('tim').value.trim().toLowerCase();
          document.querySelectorAll('tr.dong').forEach(tr => {
            const hop = (loc === 'tat-ca' || tr.dataset.trangThai === loc || tr.dataset.luong === loc) && (!tu || tr.dataset.tim.includes(tu));
            tr.hidden = !hop; if (!hop) tr.nextElementSibling.hidden = true; });
        }
        document.querySelectorAll('.loc button').forEach(b => b.addEventListener('click', () => {
          document.querySelectorAll('.loc button').forEach(x => x.classList.remove('chon')); b.classList.add('chon'); loc = b.dataset.loc; apDung(); }));
        document.getElementById('tim').addEventListener('input', apDung);
        const hop = document.getElementById('phong-to');
        document.querySelectorAll('.anh img').forEach(img => img.addEventListener('click', e => {
          e.stopPropagation(); hop.querySelector('img').src = img.src; hop.hidden = false; }));
        hop.addEventListener('click', () => hop.hidden = true);
        if (location.hash.startsWith('#ca-')) { const tr = document.querySelector(location.hash); if (tr) tr.nextElementSibling.hidden = false; }
        window.addEventListener('hashchange', () => { const tr = document.querySelector(location.hash); if (tr && tr.classList.contains('dong')) tr.nextElementSibling.hidden = false; });
        """;

    // ============================ EXCEL ============================

    private static void WriteExcel(List<CaBaoCao> cases, DateTimeOffset started, DateTimeOffset ketThuc, string path)
    {
        using var book = new XLWorkbook();
        var tongQuan = book.Worksheets.Add("TongQuan");
        var detail   = book.Worksheets.Add("TestCases");
        var wfSheet  = book.Worksheets.Add("KichBanWorkflow");
        var qtSheet  = book.Worksheets.Add("QuaTrinhChay");
        var logSheet = book.Worksheets.Add("NhatKy");

        // ---- TestCases: đủ cột như ASM02 + cột workflow, so sánh 2 phần, SQL, ảnh, AI
        string[] headers = {
            "STT", "Mã Test Case", "Phần", "Tên ca kiểm thử", "Điều kiện trước", "Các bước kiểm thử",
            "Kết quả mong đợi", "Kết quả thực tế", "Trạng thái", "Thời gian (giây)",
            "Thời điểm hoàn thành", "Ảnh PNG", "Thông báo lỗi", "NUnit FullName",
            "Workflow", "Luồng", "Thuận / Nghịch", "Use case",
            "KQ mong đợi – Thông báo", "KQ mong đợi – Hành động", "KQ thực tế – Thông báo", "KQ thực tế – Hành động",
            "Kiểm chứng SQL Server", "Ảnh lúc chạy",
            "Phân tích – đánh giá (AI)", "Hướng khắc phục (AI)", "Đối chiếu log (AI)"
        };
        TieuDeSheet(detail, $"TEST CASE & KẾT QUẢ – ENKANOMIYA – LƯỢT CHẠY {Log.MocThoiGian}", headers.Length);
        for (int j = 0; j < headers.Length; j++) detail.Cell(4, j + 1).Value = headers[j];
        DinhDangDauBang(detail.Range(4, 1, 4, headers.Length));
        detail.Range(4, 25, 4, 27).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#6D28D9"));
        detail.Row(4).Height = 36;
        for (int i = 0; i < cases.Count; i++)
        {
            var c = cases[i]; int row = i + 5;
            var anhPng = c.Run.Screenshot;
            var ai = PhanTichAI.Lay(c.Run.FullName);   // 3 cột AI luồng 1 (null nếu AI tắt)
            object[] values = {
                c.Stt, c.MaCa, c.Phan, c.Run.TestName, c.DieuKienTruoc,
                string.Join("\n", c.CacBuoc.Select((b, k) => $"{k + 1}. {b}")),
                c.MongDoiTongHop, c.ThucTeTongHop, c.TrangThai,
                Math.Round(c.Run.DurationSeconds, 3), c.Run.CompletedAt.ToString("dd/MM/yyyy HH:mm:ss"),
                string.IsNullOrWhiteSpace(anhPng) ? "Không có ảnh" : Path.GetFileName(anhPng),
                c.Run.Error, c.Run.FullName,
                c.WorkflowMa, c.Luong, c.LoaiLuong, c.UseCase,
                CaBaoCao.HienThongBao(c.MongDoiThongBao), c.MongDoiHanhDong, CaBaoCao.HienThongBao(c.ThucTeThongBao), c.ThucTeHanhDong,
                string.Join("\n", c.Run.KiemChung), "",
                ai?.PhanTich ?? "", ai?.KhacPhuc ?? "", ai?.DoiChieuLog ?? ""
            };
            for (int j = 0; j < values.Length; j++)
            {
                var o = detail.Cell(row, j + 1);
                if (values[j] is int n) o.Value = n;
                else if (values[j] is double d) o.Value = d;
                else o.Value = Convert.ToString(values[j], CultureInfo.InvariantCulture) ?? "";
            }
            if (!string.IsNullOrWhiteSpace(anhPng))
                detail.Cell(row, 12).SetHyperlink(new XLHyperlink("../screenshots/" + Path.GetFileName(anhPng)));
            var mauNen = c.Dat ? "#E7F6EA" : c.Rot ? "#FCE4E1" : "#FBF1DC";
            detail.Cell(row, 9).Style.Fill.SetBackgroundColor(XLColor.FromHtml(mauNen));
            detail.Cell(row, 9).Style.Font.SetBold().Font.SetFontColor(XLColor.FromHtml(c.Dat ? MauXanh : c.Rot ? MauDo : MauVang));
            if (c.ThongBaoKhop == false) detail.Cell(row, 21).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FCE4E1"));
            if (c.HanhDongKhop == false) detail.Cell(row, 22).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FCE4E1"));
            if (i % 2 == 1) detail.Range(row, 1, row, 8).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#F6F9FB"));
            detail.Row(row).Height = 96;
            var anh = AnhCuoi(c);
            if (anh.Length > 0)
            {
                try { detail.AddPicture(anh).MoveTo(detail.Cell(row, 24), 3, 3).WithSize(200, 120); }
                catch { /* ảnh lỗi: vẫn còn tên file ở cột Ảnh PNG */ }
            }
        }
        var cuoi = Math.Max(5, cases.Count + 4);
        var vung = detail.Range(5, 1, cuoi, headers.Length);
        vung.Style.Alignment.WrapText = true;
        vung.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        vung.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        vung.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        vung.Style.Border.InsideBorderColor = XLColor.FromHtml("#D5DDE6");
        if (cases.Count > 0) detail.Range(4, 1, cases.Count + 4, headers.Length).SetAutoFilter();
        detail.SheetView.FreezeRows(4);
        double[] rong = { 6, 30, 16, 40, 34, 46, 46, 46, 11, 11, 20, 34, 42, 50, 10, 10, 11, 14, 34, 28, 34, 28, 42, 30, 36, 36, 36 };
        for (int j = 0; j < rong.Length; j++) detail.Column(j + 1).Width = rong[j];

        // ---- TongQuan
        int dat = cases.Count(c => c.Dat), rot = cases.Count(c => c.Rot);
        TieuDeSheet(tongQuan, "TỔNG HỢP KẾT QUẢ KIỂM THỬ – ENKANOMIYA", 6);
        var thongTin = new (string, object)[]
        {
            ("Nhóm", "Nhóm 01 - NET108"), ("Đối tượng test", "Website nội bộ Enkanomiya (localhost)"),
            ("Bắt đầu", started.ToString("dd/MM/yyyy HH:mm:ss")), ("Kết thúc", ketThuc.ToString("dd/MM/yyyy HH:mm:ss")),
            ("Môi trường", MoiTruong()), ("Trình duyệt", TrinhDuyet()), ("SQL Server", ThongTinSql()),
            ("File nhật ký", Path.GetFileName(Log.DuongDanFile ?? "")),
            ("Tổng số ca", cases.Count), ("Pass", dat), ("Fail", rot), ("Bỏ qua", cases.Count - dat - rot),
            ("Tỷ lệ Pass", cases.Count == 0 ? 0 : Math.Round(100.0 * dat / cases.Count, 1)),
            ("Ca luồng Thuận", cases.Count(c => c.LoaiLuong == "Thuận")), ("Ca luồng Nghịch", cases.Count(c => c.LoaiLuong == "Nghịch")),
            ("Phân tích AI", PhanTichAI.TrangThai)
        };
        for (int i = 0; i < thongTin.Length; i++)
        {
            tongQuan.Cell(3 + i, 1).Value = thongTin[i].Item1;
            var o = tongQuan.Cell(3 + i, 2);
            if (thongTin[i].Item2 is int n) o.Value = n; else if (thongTin[i].Item2 is double d) o.Value = d; else o.Value = thongTin[i].Item2.ToString();
        }
        tongQuan.Range(3, 1, 2 + thongTin.Length, 1).Style.Font.SetBold();
        tongQuan.Range(11, 1, 17, 2).Style.Fill.SetBackgroundColor(XLColor.FromHtml("#E8F1F6"));
        var dongPhan = 4 + thongTin.Length;
        string[] dauPhan = { "Phần", "Số ca", "Pass", "Fail", "Bỏ qua", "Tỷ lệ Pass (%)" };
        for (int j = 0; j < dauPhan.Length; j++) tongQuan.Cell(dongPhan, j + 1).Value = dauPhan[j];
        DinhDangDauBang(tongQuan.Range(dongPhan, 1, dongPhan, dauPhan.Length));
        var r2 = dongPhan + 1;
        foreach (var g in cases.GroupBy(c => c.Phan).OrderBy(g => g.Key))
        {
            tongQuan.Cell(r2, 1).Value = g.Key;
            tongQuan.Cell(r2, 2).Value = g.Count();
            tongQuan.Cell(r2, 3).Value = g.Count(c => c.Dat);
            tongQuan.Cell(r2, 4).Value = g.Count(c => c.Rot);
            tongQuan.Cell(r2, 5).Value = g.Count(c => !c.Dat && !c.Rot);
            tongQuan.Cell(r2, 6).FormulaA1 = $"IF(B{r2}=0,0,ROUND(C{r2}/B{r2}*100,1))";
            r2++;
        }
        tongQuan.Column(1).Width = 30; tongQuan.Column(2).Width = 60;
        for (var j = 3; j <= 6; j++) tongQuan.Column(j).Width = 14;

        // ---- KichBanWorkflow
        string[] dauWf = { "Workflow", "Tên workflow", "Use case", "Luồng", "Thuận / Nghịch", "Tình huống", "Thông báo mong đợi", "Hành động mong đợi", "Test case (Excel kế hoạch)", "Ca tự động", "Số ca", "Pass", "Kết quả" };
        TieuDeSheet(wfSheet, "KỊCH BẢN TEST CỦA WORKFLOW (THUẬN / NGHỊCH)", dauWf.Length);
        for (int j = 0; j < dauWf.Length; j++) wfSheet.Cell(4, j + 1).Value = dauWf[j];
        DinhDangDauBang(wfSheet.Range(4, 1, 4, dauWf.Length));
        var r3 = 5;
        foreach (var (wf, l, ca) in ThongKeLuong(cases))
        {
            object[] v = { wf.Ma, wf.Ten, wf.UseCase, l.Ma, l.Loai, l.DieuKien, l.ThongBao, l.HanhDong, l.TestCase,
                           string.Join("\n", ca.Select(x => x.Run.TestName)), ca.Count, ca.Count(x => x.Dat),
                           ca.Count == 0 ? "Chưa có ca tự động" : ca.All(x => x.Dat) ? "Pass" : ca.Any(x => x.Rot) ? "Fail" : "Bỏ qua" };
            for (int j = 0; j < v.Length; j++)
            {
                if (v[j] is int n) wfSheet.Cell(r3, j + 1).Value = n; else wfSheet.Cell(r3, j + 1).Value = Convert.ToString(v[j]) ?? "";
            }
            wfSheet.Cell(r3, 5).Style.Font.SetFontColor(XLColor.FromHtml(l.Loai == "Thuận" ? MauXanh : MauDo)).Font.SetBold();
            var kq = wfSheet.Cell(r3, 13);
            if (ca.Count > 0) kq.Style.Fill.SetBackgroundColor(XLColor.FromHtml(ca.All(x => x.Dat) ? "#E7F6EA" : "#FCE4E1"));
            else kq.Style.Font.SetFontColor(XLColor.FromHtml("#94A3B8")).Font.SetItalic();
            r3++;
        }
        var vungWf = wfSheet.Range(5, 1, Math.Max(5, r3 - 1), dauWf.Length);
        vungWf.Style.Alignment.WrapText = true;
        vungWf.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        vungWf.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        vungWf.Style.Border.InsideBorderColor = XLColor.FromHtml("#D5DDE6");
        if (r3 > 5) wfSheet.Range(4, 1, r3 - 1, dauWf.Length).SetAutoFilter();
        wfSheet.SheetView.FreezeRows(4);
        double[] rongWf = { 10, 36, 20, 10, 12, 40, 44, 34, 18, 36, 8, 8, 18 };
        for (int j = 0; j < rongWf.Length; j++) wfSheet.Column(j + 1).Width = rongWf[j];

        // ---- QuaTrinhChay
        string[] dauQt = { "STT ca", "Mã Test Case", "Giờ", "Loại", "Nội dung" };
        TieuDeSheet(qtSheet, "QUÁ TRÌNH CHẠY TỪNG CA (BƯỚC, SQL, SO SÁNH, ẢNH, LỖI)", dauQt.Length);
        for (int j = 0; j < dauQt.Length; j++) qtSheet.Cell(4, j + 1).Value = dauQt[j];
        DinhDangDauBang(qtSheet.Range(4, 1, 4, dauQt.Length));
        var r4 = 5;
        foreach (var c in cases)
            foreach (var b in c.Run.QuaTrinh)
            {
                qtSheet.Cell(r4, 1).Value = c.Stt;
                qtSheet.Cell(r4, 2).Value = c.MaCa;
                qtSheet.Cell(r4, 3).Value = b.Luc.ToString("HH:mm:ss.fff");
                qtSheet.Cell(r4, 4).Value = b.Loai;
                qtSheet.Cell(r4, 5).Value = b.NoiDung;
                if (b.Loai == "LỖI") qtSheet.Range(r4, 1, r4, 5).Style.Font.SetFontColor(XLColor.FromHtml(MauDo));
                r4++;
            }
        if (r4 > 5) qtSheet.Range(4, 1, r4 - 1, dauQt.Length).SetAutoFilter();
        qtSheet.SheetView.FreezeRows(4);
        qtSheet.Column(1).Width = 8; qtSheet.Column(2).Width = 34; qtSheet.Column(3).Width = 14; qtSheet.Column(4).Width = 10; qtSheet.Column(5).Width = 120;

        // ---- NhatKy
        TieuDeSheet(logSheet, "NHẬT KÝ LƯỢT CHẠY – " + Path.GetFileName(Log.DuongDanFile ?? ""), 1);
        var dongLog = NhatKyGoc().Split('\n');
        for (int i = 0; i < dongLog.Length; i++) logSheet.Cell(3 + i, 1).Value = dongLog[i].TrimEnd('\r');
        logSheet.Column(1).Width = 200;

        book.SaveAs(path);
    }

    private static void TieuDeSheet(IXLWorksheet ws, string tieuDe, int soCot)
    {
        var r = ws.Range(1, 1, 1, Math.Max(1, soCot));
        r.Merge();
        ws.Cell(1, 1).Value = tieuDe;
        r.Style.Fill.SetBackgroundColor(XLColor.FromHtml(MauChinh));
        r.Style.Font.SetFontColor(XLColor.White).Font.SetBold().Font.SetFontSize(15).Font.SetFontName("Arial");
        ws.Row(1).Height = 30;
        ws.Cell(2, 1).Value = NguoiLam + "  |  " + MoiTruong();
        ws.Cell(2, 1).Style.Font.SetFontColor(XLColor.FromHtml("#526274"));
        ws.Style.Font.FontName = "Arial";
    }

    private static void DinhDangDauBang(IXLRange r)
    {
        r.Style.Fill.SetBackgroundColor(XLColor.FromHtml(MauPhu));
        r.Style.Font.SetFontColor(XLColor.White).Font.SetBold();
        r.Style.Alignment.WrapText = true;
        r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    }

    // ============================ PDF ============================

    private const int SoCaMoiDoanThoiGian = 40;

    private static void WritePdf(List<CaBaoCao> cases, DateTimeOffset started, DateTimeOffset ketThuc, string path)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        int dat = cases.Count(c => c.Dat), rot = cases.Count(c => c.Rot), boQua = cases.Count - dat - rot;
        var thongKe = ThongKeLuong(cases);
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(s => s.FontFamily("Arial").FontSize(8.5f));
                page.Header().PaddingBottom(6).Row(h =>
                {
                    h.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Báo cáo kiểm thử tự động – Enkanomiya").FontSize(16).Bold().FontColor(MauChinh);
                        c.Item().Text($"{NguoiLam}  |  Lượt chạy {Log.MocThoiGian}").FontSize(8).FontColor("#526274");
                    });
                });
                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    // ---- Tổng quan
                    col.Item().Row(row =>
                    {
                        row.ConstantItem(150).Svg(SvgTron(dat, rot, boQua));
                        row.ConstantItem(10);
                        row.RelativeItem().Column(b =>
                        {
                            b.Spacing(2);
                            foreach (var (k, v) in new[]
                            {
                                ("Bắt đầu – kết thúc", $"{started:dd/MM/yyyy HH:mm:ss} – {ketThuc:HH:mm:ss}"),
                                ("Môi trường", MoiTruong()), ("Trình duyệt", TrinhDuyet()), ("SQL Server", ThongTinSql()),
                                ("Nhật ký", Path.GetFileName(Log.DuongDanFile ?? "")),
                                ("Số ca", $"{cases.Count}  (Pass {dat} · Fail {rot} · Bỏ qua {boQua})"),
                                ("Luồng", $"Thuận {cases.Count(c => c.LoaiLuong == "Thuận")} ca · Nghịch {cases.Count(c => c.LoaiLuong == "Nghịch")} ca"),
                                ("Workflow có ca tự động", $"{thongKe.Count(x => x.Ca.Count > 0)}/{thongKe.Count} luồng")
                            })
                                b.Item().Text(t => { t.Span(k + ": ").Bold(); t.Span(v); });
                        });
                    });
                    col.Item().Text("Kết quả theo phần").Bold().FontSize(10).FontColor(MauChinh);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(3); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); });
                        foreach (var h in new[] { "Phần", "Số ca", "Pass", "Fail", "Bỏ qua" })
                            t.Cell().Background(MauPhu).Padding(3).Text(h).FontColor(Colors.White).Bold();
                        foreach (var g in cases.GroupBy(c => c.Phan).OrderBy(g => g.Key))
                        {
                            t.Cell().BorderBottom(0.5f).BorderColor("#D5DDE6").Padding(3).Text(g.Key);
                            t.Cell().BorderBottom(0.5f).BorderColor("#D5DDE6").Padding(3).Text(g.Count().ToString());
                            t.Cell().BorderBottom(0.5f).BorderColor("#D5DDE6").Padding(3).Text(g.Count(c => c.Dat).ToString()).FontColor(MauXanh);
                            t.Cell().BorderBottom(0.5f).BorderColor("#D5DDE6").Padding(3).Text(g.Count(c => c.Rot).ToString()).FontColor(MauDo);
                            t.Cell().BorderBottom(0.5f).BorderColor("#D5DDE6").Padding(3).Text(g.Count(c => !c.Dat && !c.Rot).ToString());
                        }
                    });
                    col.Item().Text("Dòng thời gian chạy").Bold().FontSize(10).FontColor(MauChinh);
                    // Mỗi đoạn tối đa 40 ca: một hình SVG quá cao (hơn một trang A4) làm QuestPDF báo lỗi bố cục.
                    for (var tu = 0; tu < cases.Count; tu += SoCaMoiDoanThoiGian)
                        col.Item().Svg(SvgDongThoiGian(cases, 1100, tu, SoCaMoiDoanThoiGian));

                    // ---- Từng ca
                    col.Item().PageBreak();
                    col.Item().Text("Kết quả chi tiết từng ca").Bold().FontSize(12).FontColor(MauChinh);
                    foreach (var c in cases)
                    {
                        var mau = c.Dat ? MauXanh : c.Rot ? MauDo : MauVang;
                        col.Item().Border(0.6f).BorderColor("#CBD5E1").Column(ca =>
                        {
                            ca.Item().Background(c.Dat ? "#E7F6EA" : c.Rot ? "#FCE4E1" : "#FBF1DC").Padding(5).Row(r =>
                            {
                                r.RelativeItem().Text(t =>
                                {
                                    t.Span($"{c.Stt}. {c.MaCa}").Bold();
                                    if (!string.IsNullOrEmpty(c.Luong)) t.Span($"   [{c.Luong} – {c.LoaiLuong}] {c.TenWorkflow}").FontColor("#334155");
                                });
                                r.ConstantItem(60).AlignRight().Text(c.TrangThai).Bold().FontColor(mau);
                                r.ConstantItem(44).AlignRight().Text($"{c.Run.DurationSeconds:0.0}s");
                            });
                            ca.Item().Padding(5).Column(nd =>
                            {
                                nd.Spacing(3);
                                nd.Item().Table(t =>
                                {
                                    t.ColumnsDefinition(cd => { cd.ConstantColumn(78); cd.RelativeColumn(); cd.RelativeColumn(); });
                                    t.Cell().Text(""); t.Cell().Text("Thông báo").Bold(); t.Cell().Text("Hành động").Bold();
                                    t.Cell().Text("Mong đợi").Bold();
                                    t.Cell().Text(CaBaoCao.HienThongBao(c.MongDoiThongBao)); t.Cell().Text(c.MongDoiHanhDong);
                                    t.Cell().Text("Thực tế").Bold();
                                    t.Cell().Text(DauKhopPdf(c.ThongBaoKhop) + CaBaoCao.HienThongBao(c.ThucTeThongBao))
                                        .FontColor(c.ThongBaoKhop == false ? MauDo : "#18283E");
                                    t.Cell().Text(DauKhopPdf(c.HanhDongKhop) + c.ThucTeHanhDong)
                                        .FontColor(c.HanhDongKhop == false ? MauDo : "#18283E");
                                });
                                if (c.CacBuoc.Count > 0)
                                    nd.Item().Text(t => { t.Span("Các bước: ").Bold(); t.Span(string.Join("  →  ", c.CacBuoc)); });
                                if (c.Run.KiemChung.Count > 0)
                                    nd.Item().Text(t => { t.Span("Kiểm chứng SQL: ").Bold().FontColor("#0E7490"); t.Span(string.Join("; ", c.Run.KiemChung)); });
                                if (!string.IsNullOrWhiteSpace(c.Run.Error))
                                    nd.Item().Text("Lỗi: " + DongDau(c.Run.Error)).FontColor(MauDo);
                                var ai = PhanTichAI.Lay(c.Run.FullName);
                                if (ai is not null && ai.PhanTich.Length > 0)
                                    nd.Item().Text(t => { t.Span("AI: ").Bold().FontColor("#6D28D9"); t.Span(ai.PhanTich + (ai.KhacPhuc.Length > 0 ? " Khắc phục: " + ai.KhacPhuc : "")); });
                                var anh = c.Run.Anh.Where(a => File.Exists(a.DuongDan)).ToList();
                                if (anh.Count > 0)
                                    nd.Item().Row(r =>
                                    {
                                        r.Spacing(5);
                                        foreach (var a in anh.TakeLast(3))
                                            r.RelativeItem().Column(o =>
                                            {
                                                o.Item().Image(a.DuongDan).FitWidth();
                                                o.Item().Text($"{a.Luc:HH:mm:ss} – {a.MoTa}").FontSize(6.5f).FontColor("#475569");
                                            });
                                        for (var k = anh.Count; k < 3; k++) r.RelativeItem();
                                    });
                            });
                        });
                    }

                    // ---- Kịch bản workflow
                    col.Item().PageBreak();
                    col.Item().Text("Kịch bản test của workflow (Thuận / Nghịch)").Bold().FontSize(12).FontColor(MauChinh);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.ConstantColumn(46); c.ConstantColumn(40); c.RelativeColumn(3); c.RelativeColumn(3); c.RelativeColumn(2); c.ConstantColumn(62); });
                        foreach (var h in new[] { "Luồng", "Loại", "Tình huống", "Thông báo mong đợi", "Hành động mong đợi", "Kết quả" })
                            t.Cell().Background(MauPhu).Padding(3).Text(h).FontColor(Colors.White).Bold();
                        string? wfTruoc = null;
                        foreach (var (wf, l, ca) in thongKe)
                        {
                            if (wf.Ma != wfTruoc)
                            {
                                t.Cell().ColumnSpan(6).Background("#EEF3F8").Padding(3).Text($"{wf.Ma} – {wf.Ten}   ({wf.UseCase})").Bold().FontColor(MauChinh);
                                wfTruoc = wf.Ma;
                            }
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(l.Ma);
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(l.Loai).FontColor(l.Loai == "Thuận" ? MauXanh : MauDo);
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(l.DieuKien);
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(l.ThongBao);
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(l.HanhDong);
                            t.Cell().BorderBottom(0.4f).BorderColor("#D5DDE6").Padding(2).Text(
                                    ca.Count == 0 ? "Chưa có ca" : $"{ca.Count(x => x.Dat)}/{ca.Count} Pass")
                                .FontColor(ca.Count == 0 ? "#94A3B8" : ca.All(x => x.Dat) ? MauXanh : MauDo);
                        }
                    });
                });
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Trang "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                });
            });
        }).GeneratePdf(path);
    }
}
