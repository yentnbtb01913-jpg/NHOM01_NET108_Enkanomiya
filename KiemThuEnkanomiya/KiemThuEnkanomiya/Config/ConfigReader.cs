using Microsoft.Extensions.Configuration;

namespace KiemThuEnkanomiya.Config;

public static class ConfigReader
{
    // Lazy: đọc file 1 lần cho cả lượt chạy, an toàn khi nhiều luồng gọi cùng lúc (chạy song song).
    private static readonly Lazy<TestConfig> Cache = new(DocVaKiemTra, isThreadSafe: true);

    public static TestConfig Load() => Cache.Value;

    private static TestConfig DocVaKiemTra()
    {
        // AppContext.BaseDirectory = bin/Debug/net8.0/ — luôn đúng dù chạy bằng
        // Test Explorer, dotnet test hay GitHub Actions.
        var cfg = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(Path.Combine("Config", "appsettings.json"), optional: false)
            // Ghi đè từ dòng lệnh / CI mà không sửa file:  TEST_Browser=firefox dotnet test
            .AddEnvironmentVariables("TEST_")
            .Build()
            .Get<TestConfig>()
            ?? throw new InvalidDataException(
                "Không đọc được Config/appsettings.json — kiểm tra CopyToOutputDirectory.");

        Validate(cfg);
        return cfg;
    }

    /// <summary>Kiểm tra cấu hình trước khi tạo trình duyệt, báo lỗi rõ ràng.</summary>
    public static void Validate(TestConfig cfg)
    {
        if (!Uri.TryCreate(cfg.BaseUrl, UriKind.Absolute, out _))
            throw new InvalidDataException($"BaseUrl không hợp lệ: '{cfg.BaseUrl}'.");
        if (string.IsNullOrWhiteSpace(cfg.Browser))
            throw new InvalidDataException("Browser trong appsettings.json không được rỗng.");
        if (cfg.TimeoutSeconds is < 1 or > 120)
            throw new InvalidDataException("TimeoutSeconds phải trong khoảng 1–120.");
        if (cfg.EffectTimeoutSeconds is < 1 or > 60)
            throw new InvalidDataException("EffectTimeoutSeconds phải trong khoảng 1–60.");
        if (cfg.WindowWidth < 640 || cfg.WindowHeight < 480)
            throw new InvalidDataException("WindowWidth/WindowHeight quá nhỏ.");
        if (string.IsNullOrWhiteSpace(cfg.SqlServer))
            throw new InvalidDataException("Chưa khai báo SqlServer (chuỗi kết nối) trong Config/appsettings.json.");
        string tenDb;
        try { tenDb = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(cfg.SqlServer).InitialCatalog; }
        catch (Exception ex) { throw new InvalidDataException("Chuỗi kết nối SqlServer không hợp lệ: " + ex.Message); }
        if (!cfg.ChoPhepDatabaseThat && !tenDb.Contains("KiemThu", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(
                $"Database '{tenDb}' không phải database kiểm thử. Bộ test sẽ tạo order, ghi lịch sử nên chỉ chạy trên " +
                "database có chữ 'KiemThu' (VD Enkanomiya_KiemThu). Muốn chạy trên database khác thì đặt ChoPhepDatabaseThat = true.");
    }
}
