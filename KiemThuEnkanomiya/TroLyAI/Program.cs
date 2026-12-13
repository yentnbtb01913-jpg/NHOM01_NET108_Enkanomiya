using System.Globalization;
using System.Text;
using System.Text.Json;
using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;
using OpenQA.Selenium;

namespace TroLyAI;

/// <summary>
/// AI luồng 2 – Trợ lý kiểm thử tương tác (console).
/// Chạy workflow Phục vụ → Thu ngân trên web Enkanomiya và DỪNG ở 3 điểm để hỏi người kiểm thử:
///   ⏸1 (W08-T) Khách có gọi thêm món mới không?
///   ⏸2 (W10-T) Tiếp tục thanh toán hay thu hồi yêu cầu thanh toán?
///   ⏸3 (W14-T) Bạn có muốn thanh toán không?
/// Ở mỗi điểm dừng có thể gõ "?" để hỏi Gemini nên chọn gì. Cuối lượt, Gemini tóm tắt và đánh giá nhật ký.
/// Khóa API lấy từ KhoaTrongCode (GeminiClient.cs) hoặc biến môi trường GEMINI_API_KEY. Không có khóa thì vẫn chạy, chỉ bỏ phần AI.
/// </summary>
internal static class Program
{
    private const int SoLanThuHoiToiDa = 2;
    private static readonly CultureInfo SoKhongDau = CultureInfo.InvariantCulture;

    private static GeminiClient? ai;
    private static int soBuocDat, soBuocKhongDat;

    private static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var thuMuc = Path.Combine(TimThuMucGoc(), "TestReport");
        Directory.CreateDirectory(thuMuc);
        Log.MoFile(Path.Combine(thuMuc, $"TroLyAI_{DateTime.Now:yyyyMMdd_HHmmss}.log"));

        Console.WriteLine("==================================================================");
        Console.WriteLine(" TRỢ LÝ AI KIỂM THỬ – ENKANOMIYA (luồng 2: Phục vụ → Thu ngân)");
        Console.WriteLine(" Ở mỗi điểm dừng ⏸: gõ câu trả lời rồi Enter. Gõ ? để hỏi AI gợi ý.");
        Console.WriteLine("==================================================================");

        TestConfig cfg;
        try { cfg = ConfigReader.Load(); }
        catch (Exception ex) { Log.Error("Cấu hình lỗi: " + ex.Message); Log.DongFile(); return 2; }
        Log.Info($"Web kiểm thử: {cfg.BaseUrl} – trình duyệt {cfg.Browser}");

        ai = GeminiClient.TaoTuBienMoiTruong();
        Log.Info(ai is null
            ? $"Chưa có khóa Gemini (KhoaTrongCode trong GeminiClient.cs hoặc biến môi trường {GeminiClient.BienKhoa}): chạy không có AI (bỏ gợi ý và phần tóm tắt)."
            : $"Đã bật AI: Gemini {ai.Model}.");
        if (GeminiClient.DangDungKhoaTrongCode)
            Log.Error("⚠ Đang dùng khóa dán trong GeminiClient.cs – nhớ xóa khóa trước khi commit.");

        var taiKhoan = DocTaiKhoan();
        IWebDriver? driver = null;
        var loiLon = false;
        try
        {
            driver = DriverFactory.Create(cfg);
            ChayWorkflow(driver, taiKhoan);
        }
        catch (Exception ex)
        {
            loiLon = true;
            Log.Error("Dừng giữa chừng: " + GeminiClient.RutGon(ex.Message, 400));
        }
        finally
        {
            try { driver?.Quit(); } catch { /* trình duyệt đã đóng */ }
        }

        Log.Info($"Kết thúc: {soBuocDat} bước đạt, {soBuocKhongDat} bước không đạt{(loiLon ? ", có lỗi làm dừng workflow" : "")}.");
        TomTatBangAI();
        Log.Info("Nhật ký: " + Log.DuongDanFile);
        Log.DongFile();
        ai?.Dispose();
        return loiLon || soBuocKhongDat > 0 ? 1 : 0;
    }

    // ======================================================================
    private static void ChayWorkflow(IWebDriver driver, Dictionary<string, (string Ten, string MatKhau)> tk)
    {
        // ---- Phục vụ lập order và gửi bếp
        DangNhap(driver, tk, "PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Log.Buoc($"Phục vụ lập order {tenBan}, món {tenMon}, bấm Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        Log.Buoc($"Order #{donId} đã tạo. Web báo: \"{order.ThongBaoMayChu()}\"");

        var daChon = new List<int>();
        for (var lan = 1; ; lan++)
        {
            // ⏸1 – W08-T
            if (HoiCoKhong("⏸ [W08] Khách có gọi thêm món mới không?"))
            {
                var (monId, ten, hoi) = order.BamThemMon(daChon);
                daChon.Add(monId);
                Log.Buoc($"Phục vụ thêm món {ten}. Hỏi: \"{hoi}\"");
                order.DongYVaChoTaiTrang();
                SoSanh("Thêm món", "Đã thêm món vào Order.", order.ThongBaoMayChu());
                Log.Buoc($"Phục vụ bấm Gửi bếp/bar. Hỏi: \"{order.BamGuiBepOrderDangMo()}\"");
                order.DongYVaChoTaiTrang();
                SoSanh("Gửi bếp", "Đã gửi 1 món đến Bếp/Bar.", order.ThongBaoMayChu());
            }

            Log.Buoc($"Phục vụ yêu cầu thanh toán order #{donId}. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
            order.DongYVaChoTaiTrang();
            Log.Buoc($"Web báo: \"{order.ThongBaoMayChu()}\"");
            KiemTra("Order chuyển sang Chờ thanh toán (có nút Hủy yêu cầu)", order.CoNutHuyYeuCau());

            // ⏸2 – W10-T
            if (lan > SoLanThuHoiToiDa)
            {
                Log.Info($"Đã thu hồi {SoLanThuHoiToiDa} lần, chuyển sang bước thu tiền.");
                break;
            }
            var chon = Hoi("⏸ [W10] Tiếp tục thanh toán (t) hay thu hồi yêu cầu vì khách gọi thêm (h)?", new[] { "t", "h" }, "t");
            if (chon == "t") break;

            Log.Buoc($"Phục vụ bấm Hủy yêu cầu. Hỏi: \"{order.BamHuyYeuCauThanhToan()}\"");
            order.DongYVaChoTaiTrang();
            SoSanh("Thu hồi yêu cầu", "Đã thu hồi yêu cầu thanh toán, Order trở lại đang phục vụ.", order.ThongBaoMayChu());
            KiemTra("Order trở lại Đang phục vụ (không còn nút Hủy yêu cầu)", !order.CoNutHuyYeuCau());
        }

        // ---- Thu ngân: mở ca nếu cần, tính tiền
        order.XoaPhienDangNhap();
        DangNhap(driver, tk, "ThuNgan");
        var thuNgan = new ThuNganPage(driver).MoCaLamViec();
        if (thuNgan.ChuaMoCa())
        {
            Log.Buoc("Thu ngân chưa có ca, bấm MỞ CA");
            thuNgan.MoCa();
            SoSanh("Mở ca", "Đã mở ca làm việc.", thuNgan.ThongBaoMayChu());
        }
        thuNgan.MoTinhTien(donId);
        var loiMo = thuNgan.BamThuTien();
        if (loiMo.Length > 0)
        {
            KiemTra($"Mở popup Thu tiền (web báo: \"{loiMo}\")", false);
            return;
        }
        var canThu = thuNgan.SoCanThu();
        Log.Buoc($"Popup Thu tiền mở. Cần thu {canThu.ToString("N0", SoKhongDau)}đ");

        // ⏸3 – W14-T
        if (!HoiCoKhong($"⏸ [W14] Cần thu {canThu.ToString("N0", SoKhongDau)}đ. Bạn có muốn thanh toán không?"))
        {
            Log.Info($"Không thanh toán: order #{donId} vẫn Chờ thanh toán trong danh sách của Thu ngân.");
            return;
        }
        var goiY = Math.Ceiling((canThu + 1) / 100_000m) * 100_000m;
        var khachDua = HoiSoTien($"Khách đưa bao nhiêu? (Enter = {goiY.ToString("N0", SoKhongDau)})", goiY);
        thuNgan.NhapTienKhachDua(khachDua);
        var loi = thuNgan.LoiTrongPopup();
        if (khachDua < canThu)
        {
            // Nhánh nghịch: khách đưa thiếu, ĐÓNG phải bị chặn.
            SoSanh("Khách đưa thiếu", $"Còn thiếu {(canThu - khachDua).ToString("N0", SoKhongDau)}đ.", loi);
            var hoiThieu = thuNgan.BamDong();
            KiemTra("Không cho đóng hóa đơn khi khách đưa thiếu", hoiThieu is null);
            if (hoiThieu is not null) thuNgan.DongYVaChoTaiTrang();
            Log.Info($"Order #{donId} vẫn Chờ thanh toán (khách chưa trả đủ).");
            return;
        }
        KiemTra("Popup không báo lỗi khi khách đưa đủ", loi.Length == 0);
        var hoiDong = thuNgan.BamDong();
        if (hoiDong is null)
        {
            KiemTra("Bấm ĐÓNG có hộp xác nhận", false);
            return;
        }
        Log.Buoc($"Thu ngân bấm ĐÓNG. Hỏi: \"{hoiDong}\"");
        thuNgan.DongYVaChoTaiTrang();
        var tb = thuNgan.ThongBaoMayChu();
        var tbChuan = ChuanHoaSo(tb);
        KiemTra($"Thu tiền thành công. Web báo: \"{tb}\"",
            tbChuan.StartsWith($"Đã thu {canThu:0}đ", StringComparison.Ordinal) && tbChuan.Contains($"Trả lại khách {khachDua - canThu:0}đ"));
    }

    // ======================================================================
    private static void DangNhap(IWebDriver driver, Dictionary<string, (string Ten, string MatKhau)> tk, string vaiTro)
    {
        if (!tk.TryGetValue(vaiTro, out var t)) throw new InvalidOperationException($"Data/users.json không có tài khoản vai trò {vaiTro}.");
        new DangNhapPage(driver).DangNhapThanhCong(t.Ten, t.MatKhau);
        Log.Buoc($"Đăng nhập '{t.Ten}' ({vaiTro})");
    }

    private static Dictionary<string, (string, string)> DocTaiKhoan()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "users.json"));
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateArray().ToDictionary(
            x => x.GetProperty("VaiTro").GetString()!,
            x => (x.GetProperty("TenDangNhap").GetString()!, x.GetProperty("MatKhau").GetString()!));
    }

    private static void SoSanh(string viec, string mongDoi, string thucTe)
    {
        var dat = string.Equals(ChuanHoaSo(mongDoi), ChuanHoaSo(thucTe), StringComparison.Ordinal);
        Log.KetQua(dat, $"{viec}: mong đợi \"{mongDoi}\" – thực tế \"{thucTe}\"");
        if (dat) soBuocDat++; else soBuocKhongDat++;
    }

    /// <summary>Bỏ dấu phân cách hàng nghìn (5.000 hay 5,000 đều thành 5000) trước khi so sánh câu thông báo.</summary>
    private static string ChuanHoaSo(string s) =>
        System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"(?<=\d)[.,](?=\d{3}(\D|$))", "");

    private static void KiemTra(string noiDung, bool dat)
    {
        Log.KetQua(dat, noiDung);
        if (dat) soBuocDat++; else soBuocKhongDat++;
    }

    // ---------------- Điểm dừng hỏi người kiểm thử ----------------
    private static bool HoiCoKhong(string cauHoi) => Hoi(cauHoi + " (c/k)", new[] { "c", "k" }, "k") == "c";

    private static string Hoi(string cauHoi, string[] hopLe, string macDinh)
    {
        while (true)
        {
            Log.Hoi(cauHoi);
            Console.Write("> ");
            var traLoi = Console.ReadLine();
            if (traLoi is null)
            {
                // Không còn đầu vào (chạy tự động bằng pipe): dùng lựa chọn mặc định.
                Log.TraLoi($"{macDinh} (mặc định, không có người trả lời)");
                return macDinh;
            }
            traLoi = traLoi.Trim().ToLowerInvariant();
            if (traLoi == "?") { GoiYTuAI(cauHoi); continue; }
            if (hopLe.Contains(traLoi)) { Log.TraLoi(traLoi); return traLoi; }
            Console.WriteLine($"   Chỉ nhận: {string.Join(" / ", hopLe)} (hoặc ? để hỏi AI)");
        }
    }

    private static decimal HoiSoTien(string cauHoi, decimal macDinh)
    {
        while (true)
        {
            Log.Hoi(cauHoi);
            Console.Write("> ");
            var traLoi = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(traLoi)) { Log.TraLoi(macDinh.ToString("N0", SoKhongDau)); return macDinh; }
            var so = new string(traLoi.Where(char.IsDigit).ToArray());
            if (so.Length > 0 && decimal.TryParse(so, NumberStyles.None, SoKhongDau, out var tien))
            {
                Log.TraLoi(tien.ToString("N0", SoKhongDau));
                return tien;
            }
            Console.WriteLine("   Nhập số tiền, ví dụ 200000.");
        }
    }

    // ---------------- Phần AI ----------------
    private static void GoiYTuAI(string cauHoi)
    {
        if (ai is null) { Console.WriteLine("   (Chưa có khóa Gemini nên không hỏi được AI.)"); return; }
        var sb = new StringBuilder();
        sb.AppendLine("Bạn là kiểm thử viên hướng dẫn người mới test website quản lý nhà hàng Enkanomiya.");
        sb.AppendLine("Workflow đang chạy: Phục vụ lập order, gửi bếp, yêu cầu thanh toán; Thu ngân thu tiền và đóng hóa đơn.");
        sb.AppendLine("Nhật ký đến lúc này:");
        foreach (var d in Log.TatCa.TakeLast(25)) sb.AppendLine(d);
        sb.AppendLine($"Câu hỏi đang chờ người kiểm thử trả lời: {cauHoi}");
        sb.AppendLine("Trả lời bằng tiếng Việt, tối đa 3 câu: nên chọn gì để kiểm thử thêm được nhánh nào (thuận/nghịch), và chọn như vậy thì kỳ vọng web phản hồi ra sao.");
        try { Log.AI(ai.Hoi(sb.ToString())); }
        catch (Exception ex) { Log.Error("AI lỗi: " + GeminiClient.RutGon(ex.Message, 200)); }
    }

    private static void TomTatBangAI()
    {
        if (ai is null || Log.TatCa.Count == 0) return;
        var sb = new StringBuilder();
        sb.AppendLine("Đây là nhật ký một lượt kiểm thử tương tác website Enkanomiya (Phục vụ → Thu ngân), có các điểm người kiểm thử tự chọn nhánh.");
        sb.AppendLine("Viết bằng tiếng Việt, ngắn gọn, 3 mục có tiêu đề: 1) Tóm tắt nhánh đã đi; 2) Đánh giá: bước nào đạt/không đạt và vì sao;");
        sb.AppendLine("3) Gợi ý: nhánh nào chưa được thử, nên chạy lại với lựa chọn nào. Chỉ dựa vào nhật ký, không bịa thêm.");
        sb.AppendLine("Nhật ký:");
        foreach (var d in Log.TatCa) sb.AppendLine(d);
        try
        {
            Log.Info("Đang nhờ Gemini tóm tắt lượt chạy…");
            Log.AI(Environment.NewLine + ai.Hoi(sb.ToString()));
        }
        catch (Exception ex) { Log.Error("AI lỗi: " + GeminiClient.RutGon(ex.Message, 200)); }
    }

    /// <summary>Thư mục gốc bộ kiểm thử (nơi có file .slnx), để ghi nhật ký vào TestReport/ chung với báo cáo NUnit.</summary>
    private static string TimThuMucGoc()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (d.GetFiles("*.slnx").Length > 0 && Directory.Exists(Path.Combine(d.FullName, "KiemThuEnkanomiya")))
                return d.FullName;
        return AppContext.BaseDirectory;
    }
}
