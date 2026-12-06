using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using DongDanhMuc = QuanLyNhaHangMVC.Controllers.DanhMucKhoController.DongDanhMuc;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Danh sách kho dùng chung cho Danh mục › Kho và Thiết lập hệ thống › Kho (cùng một lưới, cùng dữ liệu).
public static class DanhMucKhoUtil
{
    // Mỗi dòng: mã, tên, ghi chú, số nguyên vật liệu nhận kho làm kho ngầm định, có phải kho mặc định không.
    public static async Task<List<DongDanhMuc>> LayDsKhoAsync(NhaHangDbContext db)
    {
        var dem = (await db.NguyenVatLieux.AsNoTracking().Where(x => x.KhoNgamDinhId != null).Select(x => x.KhoNgamDinhId!.Value).ToListAsync())
            .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var macDinh = await KhoUtil.LayKhoMacDinhAsync(db);
        return (await db.Khos.AsNoTracking().ToListAsync()).OrderBy(x => x.Ma)
            .Select(x => new DongDanhMuc(x.Id, x.Ma, x.Ten, x.GhiChu, x.NgungTheoDoi, dem.GetValueOrDefault(x.Id), x.Id == macDinh)).ToList();
    }

    // Mã gợi ý tiếp theo theo tiền tố (KHO01, KHO02...).
    public static string MaGoiY(IEnumerable<string> dsMa, string tienTo)
    {
        var lonNhat = dsMa.Select(m => Regex.Match(m, "^" + tienTo + @"(\d+)$", RegexOptions.IgnoreCase))
            .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max();
        return $"{tienTo}{lonNhat + 1:00}";
    }

    public static async Task<string> MaKhoGoiYAsync(NhaHangDbContext db) => MaGoiY(await db.Khos.AsNoTracking().Select(x => x.Ma).ToListAsync(), "KHO");
}
