using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Thiết lập hệ thống › Quy tắc đánh số chứng từ: tiền tố + độ dài phần số + số tiếp theo.
// Số gợi ý = tiền tố + max(số tiếp theo, số lớn nhất đã dùng cùng tiền tố + 1) nên không bao giờ trùng số đã có.
public static class SoChungTuUtil
{
    public const string PhieuThuTienMat = "PT";
    public const string PhieuChiTienMat = "PC";
    public const string ThuTienGui = "BC";
    public const string ChiTienGui = "UNC";
    // Mục 2: phiếu nhập hàng và phiếu nhập kho tự sinh dùng chung một số (NK...).
    public const string PhieuNhapKho = "NK";
    // Mục 3: phiếu xuất kho (xuất kho bán hàng, hủy nguyên vật liệu) và phiếu chuyển kho.
    public const string PhieuXuatKho = "XK";
    public const string PhieuChuyenKho = "CK";
    public const string PhieuKiemKeKho = "KKK";

    public static readonly (string Loai, string Ten, string TienTo)[] MacDinh =
    [
        (PhieuThuTienMat, "Phiếu thu tiền mặt", "PT"),
        (PhieuChiTienMat, "Phiếu chi tiền mặt", "PC"),
        (ThuTienGui, "Thu tiền gửi (báo có)", "BC"),
        (ChiTienGui, "Chi tiền gửi (ủy nhiệm chi)", "UNC"),
        (PhieuNhapKho, "Phiếu nhập kho (nhập hàng)", "NK"),
        (PhieuXuatKho, "Phiếu xuất kho", "XK"),
        (PhieuChuyenKho, "Phiếu chuyển kho", "CK"),
        (PhieuKiemKeKho, "Phiếu kiểm kê kho", "KKK"),
    ];

    // Tiền tố hệ thống dùng cho chứng từ tự sinh (thu/hoàn cọc, hóa đơn) - không cho đặt trùng.
    public static readonly string[] TienToDanhRieng = ["PTK", "PCK", "NTTK", "HD"];

    public static string LoaiCua(string quy, string loai) =>
        quy == QuyTienUtil.TienGui ? (loai == "Thu" ? ThuTienGui : ChiTienGui) : (loai == "Thu" ? PhieuThuTienMat : PhieuChiTienMat);

    public static bool TienToHopLe(string s) => Regex.IsMatch(s, @"^[A-Z0-9]{1,10}$");

    public static async Task<List<QuyTacSoChungTu>> DamBaoAsync(NhaHangDbContext db)
    {
        var ds = await db.QuyTacSoChungTus.ToListAsync();
        var them = false;
        foreach (var (loai, ten, tienTo) in MacDinh.Where(m => ds.All(x => x.LoaiChungTu != m.Loai)))
        {
            var q = new QuyTacSoChungTu { LoaiChungTu = loai, TenLoai = ten, TienTo = tienTo, DoDaiSo = 6, SoTiepTheo = 1 };
            db.QuyTacSoChungTus.Add(q); ds.Add(q); them = true;
        }
        if (them) await db.SaveChangesAsync();
        return ds.OrderBy(x => Array.FindIndex(MacDinh, m => m.Loai == x.LoaiChungTu)).ToList();
    }

    private static async Task<int> SoLonNhatDaDungAsync(NhaHangDbContext db, string tienTo)
    {
        var dsSo = await db.GiaoDichQuys.AsNoTracking().Where(x => x.SoChungTu != null && x.SoChungTu.StartsWith(tienTo)).Select(x => x.SoChungTu!).ToListAsync();
        // Số phiếu kho / phiếu nhập hàng cũng tính (tiền tố NK dùng chung cho Mua hàng và Kho).
        dsSo.AddRange(await db.PhieuNhapHangs.AsNoTracking().Where(x => x.SoPhieu.StartsWith(tienTo)).Select(x => x.SoPhieu).ToListAsync());
        dsSo.AddRange(await db.PhieuKhos.AsNoTracking().Where(x => x.SoPhieu.StartsWith(tienTo)).Select(x => x.SoPhieu).ToListAsync());
        return dsSo.Select(x => int.TryParse(x[tienTo.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
    }

    public static string Ghep(QuyTacSoChungTu q, long so) => q.TienTo + so.ToString(new string('0', Math.Clamp(q.DoDaiSo, 1, 10)));

    public static async Task<string> SoTiepTheoAsync(NhaHangDbContext db, string loaiChungTu)
    {
        var q = (await DamBaoAsync(db)).First(x => x.LoaiChungTu == loaiChungTu);
        var so = Math.Max(q.SoTiepTheo, await SoLonNhatDaDungAsync(db, q.TienTo) + 1);
        return Ghep(q, so);
    }

    // Sau khi lưu chứng từ mới: số đã dùng đúng quy tắc thì tăng "số tiếp theo".
    public static async Task GhiNhanDaDungAsync(NhaHangDbContext db, string loaiChungTu, string soChungTu)
    {
        var q = await db.QuyTacSoChungTus.FirstOrDefaultAsync(x => x.LoaiChungTu == loaiChungTu);
        if (q == null || !soChungTu.StartsWith(q.TienTo) || !int.TryParse(soChungTu[q.TienTo.Length..], out var n)) return;
        if (n + 1 > q.SoTiepTheo) { q.SoTiepTheo = n + 1; q.CapNhatLuc = DateTime.Now; }
    }
}
