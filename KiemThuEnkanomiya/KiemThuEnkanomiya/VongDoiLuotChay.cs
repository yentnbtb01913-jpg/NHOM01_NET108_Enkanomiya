using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya;

/// <summary>
/// SetUpFixture ở namespace gốc: áp dụng cho mọi test trong KiemThuEnkanomiya.Tests.
/// Đầu lượt chạy: mở file nhật ký, KIỂM TRA web Enkanomiya đã bật chưa và SQL Server kết nối được chưa.
/// Cuối lượt chạy: xuất TestReport (HTML/Excel/PDF) và lưu lịch sử chạy vào SQL Server.
/// </summary>
[SetUpFixture]
public sealed class VongDoiLuotChay
{
    /// <summary>Thông tin database đọc được lúc bắt đầu (máy chủ, tên database, số bản ghi nền).</summary>
    public static ThongTinCoSoDuLieu? CoSoDuLieuDangDung { get; private set; }

    [OneTimeSetUp]
    public void BatDauLuotChay()
    {
        ReportRun.Start();
        Log.Begin(ReportRun.StartedAt);

        // Web chưa bật thì dừng ngay với thông báo dễ hiểu, không để 30 ca cùng chờ hết giờ rồi rớt.
        var cfg = ConfigReader.Load();
        var trangDangNhap = cfg.BaseUrl.TrimEnd('/') + "/TaiKhoan/DangNhap";
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            using var phanHoi = http.GetAsync(trangDangNhap).GetAwaiter().GetResult();
            if (!phanHoi.IsSuccessStatusCode)
                throw new InvalidOperationException($"HTTP {(int)phanHoi.StatusCode}");
            Log.Info($"Web Enkanomiya đang chạy: {trangDangNhap}");
        }
        catch (Exception ex)
        {
            var thongBao = $"CHƯA BẬT WEB ENKANOMIYA tại {cfg.BaseUrl} ({ex.Message}). " +
                           "Hãy chạy dự án (dotnet run hoặc F5 trong Visual Studio) rồi chạy test lại.";
            Log.Error(thongBao);
            Assert.Fail(thongBao);
        }

        // Dữ liệu test lấy từ SQL Server: không kết nối được thì dừng ngay, báo rõ chuỗi kết nối đang dùng.
        try
        {
            CoSoDuLieuDangDung = CoSoDuLieu.KiemTraKetNoi();
        }
        catch (Exception ex)
        {
            var thongBao = $"CHƯA KẾT NỐI ĐƯỢC SQL SERVER (database {CoSoDuLieu.TenDatabase(cfg.SqlServer)}): {ex.Message}. " +
                           "Kiểm tra SQL Server đang chạy, tên máy chủ trong SqlServer (Config/appsettings.json) " +
                           "và đã chạy ChayWebKiemThu.ps1 ít nhất 1 lần để tạo database.";
            Log.Error(thongBao);
            Assert.Fail(thongBao);
        }
    }

    [OneTimeTearDown]
    public void KetThucLuotChay()
    {
        var ketQua = ReportRun.Completed();
        if (ketQua.Count == 0)
        {
            TestContext.Progress.WriteLine("Không có ca nào hoàn thành: không tạo báo cáo giả.");
            return;
        }

        // AI luồng 1: Gemini điền 3 cột Phân tích – Khắc phục – Đối chiếu log. Lỗi AI không ảnh hưởng báo cáo.
        try
        {
            PhanTichAI.ChayChoLuotChay(ketQua);
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine("LỖI PHÂN TÍCH AI: " + ex.Message);
        }

        // Lỗi xuất báo cáo KHÔNG được làm đổi kết quả các ca test đã chạy.
        try
        {
            ReportExporter.Write(ketQua, ReportRun.StartedAt);
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine("LỖI XUẤT TESTREPORT: " + ex.Message);
        }

        if (ConfigReader.Load().LuuLichSuVaoSql)
            LichSuChaySql.Ghi(ketQua, ReportRun.StartedAt, Log.DuongDanFile);
    }
}
