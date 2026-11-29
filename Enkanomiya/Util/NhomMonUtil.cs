using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích dùng chung cho danh mục Nhóm món.
// Món ăn lưu tên nhóm ở MonAn.Nhom; bảng NhomMons là danh mục gốc để Quản lý thêm/sửa/xóa
// và để màn hình gọi món hiện cột nhóm. Hai nơi được giữ khớp nhau bằng các hàm bên dưới.
public static class NhomMonUtil
{
    public const string TienToMa = "NHOM";
    private static readonly CultureInfo TiengViet = CultureInfo.GetCultureInfo("vi-VN");

    // Lấy các tên nhóm đang dùng trong thực đơn mà danh mục chưa có rồi thêm vào danh mục.
    // Nhờ vậy món thêm từ Excel, AI nhận diện hay bản cũ của dữ liệu vẫn có nhóm tương ứng.
    // Chỉ xét món đang kinh doanh: món đã xóa (xóa mềm) không làm nhóm đã xóa xuất hiện lại.
    // Lỗi (ví dụ CSDL chưa có bảng) không được làm hỏng màn hình đang mở.
    public static async Task DongBoTuThucDonAsync(NhaHangDbContext db)
    {
        var dsThem = new List<NhomMon>();
        try
        {
            var dsTenTrongMon = await db.MonAns.Where(x => x.DangBan && x.Nhom != null && x.Nhom != "")
                .Select(x => x.Nhom).Distinct().ToListAsync();
            var dsNhom = await db.NhomMons.Select(x => new { x.MaNhom, x.TenNhom, x.ThuTu }).ToListAsync();
            var daCo = new HashSet<string>(dsNhom.Select(x => x.TenNhom), StringComparer.OrdinalIgnoreCase);
            var dsMa = new HashSet<string>(dsNhom.Select(x => x.MaNhom), StringComparer.OrdinalIgnoreCase);
            var thuTu = dsNhom.Count == 0 ? 1 : dsNhom.Max(x => x.ThuTu) + 1;

            var dsTenMoi = dsTenTrongMon.Select(x => KiemTraUtil.ChuanHoa(x, 60)).Where(x => x.Length > 0 && !daCo.Contains(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.Create(TiengViet, true));
            foreach (var ten in dsTenMoi)
            {
                var ma = MaTiepTheo(dsMa);
                dsMa.Add(ma);
                dsThem.Add(new NhomMon { MaNhom = ma, TenNhom = ten, ThuTu = thuTu++, GhiChu = "Tự thêm từ thực đơn đang có." });
            }
            if (dsThem.Count == 0) return;
            db.NhomMons.AddRange(dsThem);
            await db.SaveChangesAsync();
        }
        catch (Exception)
        {
            // Hai màn hình cùng đồng bộ một lúc (trùng tên/mã) hoặc CSDL chưa sẵn sàng:
            // bỏ các dòng vừa thêm, lần mở sau sẽ đồng bộ lại.
            foreach (var nhom in dsThem) db.NhomMons.Remove(nhom);
        }
    }

    // Danh sách tên nhóm theo thứ tự hiển thị (dùng cho ô chọn nhóm của popup món và màn hình gọi món).
    public static async Task<List<string>> LayDanhSachTenAsync(NhaHangDbContext db)
    {
        try
        {
            return await db.NhomMons.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.TenNhom)
                .Select(x => x.TenNhom).ToListAsync();
        }
        catch (Exception)
        {
            return [];
        }
    }

    // Mã nhóm kế tiếp dạng NHOM001, NHOM002... không trùng mã đã có.
    public static string MaTiepTheo(IEnumerable<string> dsMaDaCo)
    {
        var tap = new HashSet<string>(dsMaDaCo, StringComparer.OrdinalIgnoreCase);
        var lonNhat = tap.Select(x => Regex.Match(x, "^" + TienToMa + @"(\d+)$", RegexOptions.IgnoreCase))
            .Where(x => x.Success && int.TryParse(x.Groups[1].Value, out _))
            .Select(x => int.Parse(x.Groups[1].Value)).DefaultIfEmpty(0).Max();
        var so = lonNhat + 1;
        while (tap.Contains(TienToMa + so.ToString("000"))) so++;
        return TienToMa + so.ToString("000");
    }

    // Mã nhóm: chữ không dấu, số, gạch ngang hoặc gạch dưới; lưu dạng chữ in hoa.
    public static string ChuanHoaMa(string? ma) => KiemTraUtil.ChuanHoa(ma, 20).ToUpperInvariant();
    public static bool MaHopLe(string ma) => Regex.IsMatch(ma, @"^[A-Z0-9_-]{1,20}$");

    // Đổi tên nhóm trong toàn bộ món thuộc nhóm (kể cả món đã xóa mềm) để lịch sử khớp tên mới.
    // Không tự lưu: nơi gọi lưu cùng lúc với nhóm trong một giao dịch.
    public static async Task<int> DoiTenTrongMonAsync(NhaHangDbContext db, string tenCu, string tenMoi)
    {
        var dsMon = await db.MonAns.Where(x => x.Nhom == tenCu).ToListAsync();
        foreach (var mon in dsMon) mon.Nhom = tenMoi;
        return dsMon.Count;
    }
}
