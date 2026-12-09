using System.Text.Json;
using OpenQA.Selenium;

namespace KiemThuEnkanomiya.Pages;

/// <summary>
/// Màn hình TV của Chạy bàn (/ChayBan). Màn hình tự chuyển trang theo thời gian nên test đọc
/// đúng nguồn dữ liệu mà màn hình hiển thị: /ChayBan/DanhSach (JSON các món đã xong chờ mang ra).
/// </summary>
public sealed class ChayBanPage : BasePage
{
    public ChayBanPage(IWebDriver driver) : base(driver) { }

    public ChayBanPage Mo()
    {
        MoDuongDan("/ChayBan");
        Tim(By.Id("tv-columns"));
        return this;
    }

    /// <summary>Các món đang chờ mang ra: (mã dòng món, tên món, số phần, bàn, mã order).</summary>
    public List<(int Id, string Ten, int SoLuong, string Ban, string Don)> MonChoMangRa()
    {
        MoDuongDan("/ChayBan/DanhSach");
        var json = Tim(By.TagName("body")).Text;
        using var tl = JsonDocument.Parse(json);
        return tl.RootElement.EnumerateArray().Select(x => (
            x.GetProperty("id").GetInt32(),
            x.GetProperty("ten").GetString() ?? "",
            x.GetProperty("soLuong").GetInt32(),
            x.GetProperty("ban").GetString() ?? "",
            x.GetProperty("don").GetString() ?? "")).ToList();
    }
}
