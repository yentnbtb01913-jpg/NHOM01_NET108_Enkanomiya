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
}
