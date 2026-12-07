using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Danh mục › Nhân viên: mã NV, vai trò, che số giấy tờ, kiểm tra trước khi xóa.
public static class NhanVienUtil
{
    public static readonly (string Ma, string Ten)[] CacVaiTro =
        [("QuanLy", "Quản lý"), ("ThuNgan", "Thu ngân"), ("LeTan", "Lễ tân"), ("PhucVu", "Phục vụ"), ("Bep", "Bếp/Bar"), ("ChayBan", "Chạy bàn")];
    public static readonly string[] CacGioiTinh = ["Nam", "Nữ", "Khác"];

    public static string TenVaiTro(string ma) => CacVaiTro.FirstOrDefault(x => x.Ma == ma).Ten ?? ma;

    // Mã NV: chữ không dấu viết hoa, chữ số, dấu - _ . (tối đa 20 ký tự).
    public static bool MaHopLe(string ma) => Regex.IsMatch(ma, @"^[A-Z0-9._-]{1,20}$");

    // Mã gợi ý tiếp theo: NV + số lớn nhất đang có + 1 (4 chữ số).
    public static async Task<string> MaTiepTheoAsync(NhaHangDbContext db)
    {
        var cacMa = await db.NhanViens.Where(x => x.MaNhanVien != null && x.MaNhanVien.StartsWith("NV")).Select(x => x.MaNhanVien!).ToListAsync();
        var lon = cacMa.Select(x => int.TryParse(x[2..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        var soId = await db.NhanViens.MaxAsync(x => (int?)x.Id) ?? 0;
        return "NV" + (Math.Max(lon, soId) + 1).ToString("0000");
    }

    // Nhân viên chưa có mã (tạo trước khi có cột, hoặc dữ liệu mẫu) được cấp NV + Id.
    public static async Task GanMaThieuAsync(NhaHangDbContext db)
    {
        var thieu = await db.NhanViens.Where(x => x.MaNhanVien == null || x.MaNhanVien == "").ToListAsync();
        if (thieu.Count == 0) return;
        var daCo = new HashSet<string>(await db.NhanViens.Where(x => x.MaNhanVien != null).Select(x => x.MaNhanVien!).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        foreach (var nv in thieu.OrderBy(x => x.Id))
        {
            var ma = "NV" + nv.Id.ToString("0000");
            for (var n = nv.Id; daCo.Contains(ma); n += 1000) ma = "NV" + (n + 1000).ToString("0000");
            nv.MaNhanVien = ma; daCo.Add(ma);
        }
        await db.SaveChangesAsync();
    }

    // Che số giấy tờ trên lưới: chỉ hiện 4 số cuối.
    public static string CheSo(string? so) => string.IsNullOrEmpty(so) ? "" : so.Length <= 4 ? so : new string('•', so.Length - 4) + so[^4..];

    // Nhân viên đã phát sinh dữ liệu (order, thu tiền, phiếu quỹ, nhật ký...) thì không xóa, chỉ chuyển Ngừng làm việc.
    public static async Task<string?> LyDoKhongXoaAsync(NhaHangDbContext db, int id)
    {
        if (await db.DonHangs.AnyAsync(x => x.NhanVienId == id)) return "đã có order";
        if (await db.CaLamViecs.AnyAsync(x => x.NhanVienId == id)) return "đã có ca làm việc";
        if (await db.DonHangs.AnyAsync(x => x.NguoiYeuCauId == id)) return "đã yêu cầu thanh toán order";
        if (await db.GiaoDichQuys.AnyAsync(x => x.NguoiLapId == id || x.NhanVienThucHienId == id || x.DoiTuongNhanVienId == id)) return "đã có trên phiếu thu/chi";
        if (await db.NhatKyThaoTacs.AnyAsync(x => x.NhanVienId == id)) return "đã có thao tác trong nhật ký";
        // Các chứng từ còn lại có khóa ngoại tới nhân viên (bổ sung 07/12).
        if (await db.PhieuNhapHangs.AnyAsync(x => x.NhanVienId == id || x.NhanVienMuaHangId == id)) return "đã có trên phiếu nhập hàng";
        if (await db.PhieuKhos.AnyAsync(x => x.NhanVienId == id || x.NguoiVanChuyenId == id)) return "đã có trên phiếu kho";
        if (await db.KiemKeKhos.AnyAsync(x => x.NguoiLapId == id)) return "đã lập phiếu kiểm kê";
        if (await db.HoaDons.AnyAsync(x => x.NguoiHuyId == id)) return "đã hủy hóa đơn";
        if (await db.ThuTiens.AnyAsync(x => x.NguoiDoiChieuId == id)) return "đã đối chiếu tiền gửi";
        return null;
    }
}
