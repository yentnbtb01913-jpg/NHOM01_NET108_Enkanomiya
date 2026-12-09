using System.Diagnostics;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Utilities;
using NUnit.Framework.Interfaces;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// TC_SQL: kiểm tra dữ liệu nền trong SQL Server trước khi chạy các luồng giao diện.
/// Không mở trình duyệt (chỉ truy vấn database) nên không kế thừa BaseTest, tự ghi kết quả vào báo cáo.
/// </summary>
[Category("SqlServer")]
public class SqlServerTests
{
    private Stopwatch dongHo = new();

    [SetUp]
    public void BatDau()
    {
        dongHo = Stopwatch.StartNew();
        ReportRun.BatDauCa();
        ReportRun.GanWorkflow("DL", "DL-T");
        Log.Info($"BẮT ĐẦU: {TestContext.CurrentContext.Test.Name}");
    }

    [TearDown]
    public void KetThuc()
    {
        dongHo.Stop();
        var ketQua = TestContext.CurrentContext.Result;
        var ten = TestContext.CurrentContext.Test.Name;
        if (ketQua.Outcome.Status == TestStatus.Failed) Log.Error($"RỚT: {ten}: {ketQua.Message}");
        else Log.Info($"OK ({ketQua.Outcome.Status}): {ten} — {dongHo.Elapsed.TotalSeconds:0.0}s");
        ReportRun.Record(dongHo.Elapsed.TotalSeconds, null);
    }

    private static IEnumerable<TestCaseData> CacTaiKhoan()
    {
        var i = 1;
        foreach (var tk in DuLieuTest.Doc<List<TaiKhoan>>("users.json"))
            yield return new TestCaseData(tk)
                .SetName($"SQL_{++i:00}_TaiKhoan_{tk.TenDangNhap}")
                .SetDescription($"users.json '{tk.TenDangNhap}' có trong NhanViens, đang làm việc, có vai trò {tk.VaiTro}");
    }

    [Test]
    public void SQL_01_KetNoi_DuLieuNen()
    {
        var tt = VongDoiLuotChay.CoSoDuLieuDangDung ?? CoSoDuLieu.KiemTraKetNoi();
        ReportRun.GhiKiemChung($"{tt.MayChu} / {tt.Database} (SQL Server {tt.PhienBan})");
        ReportRun.GhiKiemChung($"{tt.SoNhanVien} nhân viên đang làm, {tt.SoMon} món, {tt.SoBan} bàn, {tt.SoDonHang} order");
        Assert.Multiple(() =>
        {
            Assert.That(tt.Database, Does.Contain("KiemThu").IgnoreCase, "Phải chạy trên database kiểm thử.");
            Assert.That(tt.SoNhanVien, Is.GreaterThanOrEqualTo(6), "Cần ít nhất 6 tài khoản demo (6 vai trò).");
            Assert.That(tt.SoMon, Is.GreaterThan(0), "Database chưa có món nào.");
            Assert.That(tt.SoBan, Is.GreaterThan(0), "Database chưa có bàn nào.");
        });
    }

    [TestCaseSource(nameof(CacTaiKhoan))]
    public void SQL_TaiKhoanTheoVaiTro(TaiKhoan tk)
    {
        var sql = DuLieuTest.KiemChungTaiKhoan(tk);
        ReportRun.GhiKiemChung($"NhanViens #{sql.Id} '{sql.TenDangNhap}' ({sql.HoTen}): vai trò [{string.Join(", ", sql.VaiTro)}]");
        Assert.That(sql.VaiTro, Does.Contain(tk.VaiTro));
    }

    [Test]
    public void SQL_08_CoMonVaBanDeLapOrder()
    {
        var monBanDuoc = CoSoDuLieu.GiaTri<int>("Số món đang bán, chưa báo hết",
            "SELECT COUNT(*) FROM dbo.MonAns WHERE DangBan = 1 AND NgungBan = 0 AND HetMon = 0");
        var banTrong = CoSoDuLieu.GiaTri<int>("Số bàn chưa có order đang mở",
            """
            SELECT COUNT(*) FROM dbo.BanAns b
            WHERE NOT EXISTS (SELECT 1 FROM dbo.DonHangs d
                              WHERE d.BanAnId = b.Id AND d.TrangThai IN (N'Đang phục vụ', N'Chờ thanh toán'))
            """);
        ReportRun.GhiKiemChung($"MonAns: {monBanDuoc} món bán được; BanAns: {banTrong} bàn trống");
        Assert.Multiple(() =>
        {
            Assert.That(monBanDuoc, Is.GreaterThan(0), "Không còn món nào bán được: ca lập order sẽ rớt.");
            Assert.That(banTrong, Is.GreaterThan(0), "Không còn bàn trống: ca lập order sẽ rớt. Hãy thanh toán / hủy bớt order cũ.");
        });
    }
}
