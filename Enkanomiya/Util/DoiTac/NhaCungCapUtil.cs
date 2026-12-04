using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.DoiTac;

// Nghiệp vụ dùng chung của Danh mục › Nhà cung cấp: mã NCC000xxx, kiểm tra dữ liệu, nguyên vật liệu mua của nhà cung cấp.
public static class NhaCungCapUtil
{
    public const string TienToMa = "NCC";
    public const string ToChuc = "Tổ chức", CaNhan = "Cá nhân";
    public static readonly string[] XungHo = ["Anh", "Chị", "Ông", "Bà", "Cô", "Chú"];

    public static string TenLoai(bool laCaNhan) => laCaNhan ? CaNhan : ToChuc;

    public static string MaGoiY(IEnumerable<string> dsMa)
    {
        var lonNhat = dsMa.Select(m => Regex.Match(m ?? "", "^" + TienToMa + @"(\d+)$", RegexOptions.IgnoreCase))
            .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max();
        return $"{TienToMa}{lonNhat + 1:D6}";
    }

    public static async Task<string> MaTiepTheoAsync(NhaHangDbContext db) => MaGoiY(await db.NhaCungCaps.Select(x => x.Ma).ToListAsync());

    // Kiểm tra các trường tự do (dùng chung cho popup và Excel). Trả danh sách lỗi.
    public static List<string> KiemTraTruong(bool laCaNhan, string? dienThoai, string? fax, string? email, string? mstCccd, decimal soNoToiDa, int hanNo,
        string? soTaiKhoan, string? diDongLienHe, string? emailLienHe, DateTime? ngayCap = null)
    {
        var loi = new List<string>();
        var sdt = new Regex(@"^\+?[\d\s.\-()]{8,20}$");
        if (!string.IsNullOrEmpty(dienThoai) && !sdt.IsMatch(dienThoai)) loi.Add("Điện thoại không hợp lệ.");
        if (!string.IsNullOrEmpty(fax) && !sdt.IsMatch(fax)) loi.Add("Fax không hợp lệ.");
        if (!string.IsNullOrEmpty(email) && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) loi.Add("Email không hợp lệ.");
        if (!string.IsNullOrEmpty(mstCccd))
        {
            if (laCaNhan && !Regex.IsMatch(mstCccd, @"^\d{12}$")) loi.Add("Số CCCD gồm 12 chữ số.");
            if (!laCaNhan && !Regex.IsMatch(mstCccd, @"^(\d{10}(-?\d{3})?|\d{12})$")) loi.Add("MST/CCCD: mã số thuế 10 hoặc 13 chữ số, hoặc CCCD 12 chữ số.");
        }
        if (soNoToiDa < 0) loi.Add("Số nợ tối đa không được âm.");
        if (laCaNhan && ngayCap is DateTime nc && (nc.Date > DateTime.Today || nc.Year < 1900)) loi.Add("Ngày cấp CCCD không hợp lệ (không được sau hôm nay).");
        if (hanNo < 0 || hanNo > 3650) loi.Add("Hạn nợ từ 0 đến 3650 ngày.");
        if (!string.IsNullOrEmpty(soTaiKhoan) && !Regex.IsMatch(soTaiKhoan, @"^[0-9A-Za-z\-. ]{4,30}$")) loi.Add("Số tài khoản không hợp lệ.");
        if (!string.IsNullOrEmpty(diDongLienHe) && !sdt.IsMatch(diDongLienHe)) loi.Add("ĐT di động người liên hệ không hợp lệ.");
        if (!string.IsNullOrEmpty(emailLienHe) && !Regex.IsMatch(emailLienHe, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) loi.Add("Email người liên hệ không hợp lệ.");
        return loi;
    }

    // Số nguyên vật liệu gắn với từng nhà cung cấp (thẻ Nhà cung cấp trong popup nguyên vật liệu).
    public static async Task<Dictionary<int, int>> DemNguyenVatLieuAsync(NhaHangDbContext db) =>
        (await db.NguyenVatLieuNhaCungCaps.Select(x => x.NhaCungCapId).ToListAsync()).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

    // Thay danh sách nhà cung cấp của một nguyên vật liệu (giữ thứ tự chọn, bỏ trùng, bỏ mã không tồn tại).
    public static async Task GanChoNguyenVatLieuAsync(NhaHangDbContext db, int nguyenVatLieuId, IEnumerable<int> dsNccId)
    {
        var hopLe = (await db.NhaCungCaps.Select(x => x.Id).ToListAsync()).ToHashSet();
        var moi = dsNccId.Where(hopLe.Contains).Distinct().ToList();
        var cu = await db.NguyenVatLieuNhaCungCaps.Where(x => x.NguyenVatLieuId == nguyenVatLieuId).ToListAsync();
        db.NguyenVatLieuNhaCungCaps.RemoveRange(cu.Where(x => !moi.Contains(x.NhaCungCapId)));
        for (var i = 0; i < moi.Count; i++)
        {
            var co = cu.FirstOrDefault(x => x.NhaCungCapId == moi[i]);
            if (co != null) co.ThuTu = i + 1;
            else db.NguyenVatLieuNhaCungCaps.Add(new NguyenVatLieuNhaCungCap { NguyenVatLieuId = nguyenVatLieuId, NhaCungCapId = moi[i], ThuTu = i + 1 });
        }
    }
}
