namespace KiemThuEnkanomiya.Config;

/// <summary>Ánh xạ với appsettings.json. Tên thuộc tính PHẢI khớp tên khóa JSON.</summary>
public sealed class TestConfig
{
    public string BaseUrl              { get; set; } = "";
    public string Browser              { get; set; } = "chrome";
    public int    TimeoutSeconds       { get; set; } = 15;
    public int    EffectTimeoutSeconds { get; set; } = 5;
    public bool   Headless             { get; set; } = true;
    public int    WindowWidth          { get; set; } = 1920;
    public int    WindowHeight         { get; set; } = 1080;

    /// <summary>Chuỗi kết nối SQL Server của database KIỂM THỬ (đổi bằng biến môi trường TEST_SqlServer).</summary>
    public string SqlServer            { get; set; } = "";

    /// <summary>Lưu lịch sử mỗi lượt chạy vào 2 bảng KiemThu_LuotChay, KiemThu_KetQuaCa.</summary>
    public bool   LuuLichSuVaoSql      { get; set; } = true;

    /// <summary>Mặc định chỉ cho chạy trên database có chữ "KiemThu" trong tên, tránh ghi nhầm vào dữ liệu thật.</summary>
    public bool   ChoPhepDatabaseThat  { get; set; } = false;
}
