using KiemThuEnkanomiya.Config;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya;

/// <summary>
/// SetUpFixture ở namespace gốc: áp dụng cho mọi test trong KiemThuEnkanomiya.Tests.
/// Đầu lượt chạy: mở file nhật ký và KIỂM TRA web Enkanomiya đã bật chưa.
/// Cuối lượt chạy: xuất TestReport (HTML/Excel/PDF).
/// </summary>
[SetUpFixture]
public sealed class VongDoiLuotChay
{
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

        // Lỗi xuất báo cáo KHÔNG được làm đổi kết quả các ca test đã chạy.
        try
        {
            ReportExporter.Write(ketQua, ReportRun.StartedAt);
        }
        catch (Exception ex)
        {
            TestContext.Progress.WriteLine("LỖI XUẤT TESTREPORT: " + ex.Message);
        }
    }
}
