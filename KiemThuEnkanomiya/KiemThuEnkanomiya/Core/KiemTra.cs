using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Core;

/// <summary>
/// So sánh KẾT QUẢ MONG ĐỢI với KẾT QUẢ THỰC TẾ theo 2 phần, đúng yêu cầu báo cáo:
///  1. Thông báo trên màn hình (toast, chữ lỗi dưới ô, nhắc nhở của trình duyệt…)
///  2. Hành động của hệ thống (chuyển trang / ở lại trang / lưu / không lưu…)
/// Ca chỉ Pass khi CẢ HAI khớp. VD mong đợi "Số điện thoại không hợp lệ" mà thực tế báo lỗi email → Fail;
/// đúng thông báo nhưng trang lại chuyển đi (mong đợi ở lại) → Fail.
/// Cả 4 giá trị được ghi vào báo cáo HTML / Excel / PDF, kể cả khi Fail.
/// </summary>
public static class KiemTra
{
    /// <summary>Ghi và kiểm tra cả thông báo lẫn hành động (dùng Assert.Multiple để báo đủ cả 2 chỗ sai).</summary>
    public static void ThongBaoVaHanhDong(string mongDoiThongBao, string mongDoiHanhDong,
        string? thucTeThongBao, string thucTeHanhDong)
    {
        var ss = new SoSanhKetQua(mongDoiThongBao, mongDoiHanhDong, thucTeThongBao ?? "", thucTeHanhDong);
        ReportRun.GhiSoSanh(ss);
        Log.Info($"[SO SÁNH] Thông báo: mong đợi \"{ss.MongDoiThongBao}\" | thực tế \"{ss.ThucTeThongBao}\" → {(ss.ThongBaoKhop ? "khớp" : "KHÔNG khớp")}");
        Log.Info($"[SO SÁNH] Hành động: mong đợi \"{ss.MongDoiHanhDong}\" | thực tế \"{ss.ThucTeHanhDong}\" → {(ss.HanhDongKhop ? "khớp" : "KHÔNG khớp")}");
        Assert.Multiple(() =>
        {
            Assert.That(ss.ThucTeThongBao, Is.EqualTo(ss.MongDoiThongBao).Using<string?>(SoChuoi), "Thông báo trên màn hình không đúng.");
            Assert.That(ss.ThucTeHanhDong, Is.EqualTo(ss.MongDoiHanhDong).Using<string?>(SoChuoi), "Hành động của hệ thống không đúng.");
        });
    }

    // So sánh bỏ qua khoảng trắng thừa (chữ trên giao diện hay xuống dòng / thừa dấu cách).
    private static bool SoChuoi(string? a, string? b) =>
        string.Join(' ', (a ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) ==
        string.Join(' ', (b ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>Câu mô tả hành động thống nhất, để mong đợi và thực tế so được với nhau.</summary>
public static class HanhDong
{
    public static string OLai(string duongDan) => $"Ở lại trang {DuongDanGon(duongDan)}";
    public static string ChuyenToi(string duongDan) => $"Chuyển tới {DuongDanGon(duongDan)}";

    /// <summary>
    /// Mô tả hành động thực tế từ đường dẫn trước và sau thao tác: cùng trang → "Ở lại trang …", khác → "Chuyển tới …".
    /// </summary>
    public static string TuDuongDan(string truoc, string sau) =>
        string.Equals(DuongDanGon(truoc), DuongDanGon(sau), StringComparison.OrdinalIgnoreCase) ? OLai(sau) : ChuyenToi(sau);

    /// <summary>
    /// Như trên nhưng coi trang con là cùng trang mong đợi: mong đợi "/ThuNgan" mà web mở "/ThuNgan/CaLamViec"
    /// vẫn tính là "Chuyển tới /ThuNgan" (web có thể tự chuyển tiếp trong cùng khu vực của vai trò).
    /// </summary>
    public static string TuDuongDan(string truoc, string sau, string trangMongDoi)
    {
        var gon = DuongDanGon(sau);
        var mongDoi = DuongDanGon(trangMongDoi);
        if (gon.Equals(mongDoi, StringComparison.OrdinalIgnoreCase) ||
            gon.StartsWith(mongDoi + "/", StringComparison.OrdinalIgnoreCase))
            sau = mongDoi;
        return TuDuongDan(truoc, sau);
    }

    /// <summary>Bỏ phần query (?ReturnUrl=…) và dấu / cuối để so sánh.</summary>
    public static string DuongDanGon(string duongDan)
    {
        var p = (duongDan ?? "").Split('?')[0].TrimEnd('/');
        return p.Length == 0 ? "/" : p;
    }
}
