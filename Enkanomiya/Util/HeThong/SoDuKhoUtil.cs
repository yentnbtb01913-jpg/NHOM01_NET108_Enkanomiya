using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Tồn kho đầu kỳ lưu thành đúng một phiếu nhập kho đặc biệt, để tồn kho, báo cáo nhập - xuất - tồn dùng chung một cách tính.
public static class SoDuKhoUtil
{
    public const string Nguon = "Số dư đầu kỳ";
    public const string SoPhieu = "SDDK000001";

    public static async Task<PhieuKho?> LayPhieuAsync(NhaHangDbContext db, bool chiDoc)
    {
        var q = db.PhieuKhos.Include(x => x.ChiTiets).Where(x => x.Nguon == Nguon);
        if (chiDoc) q = q.AsNoTracking();
        return await q.OrderBy(x => x.Id).FirstOrDefaultAsync();
    }
}
