using System.Data;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;

namespace QuanLyNhaHangMVC.Util;

// Tiện ích thực thi nhiều bước dữ liệu trong một giao dịch SQL Server.
// Không nuốt ngoại lệ: nếu một bước lỗi, không được báo lưu thành công.
public static class DbUtil
{
    // Giao dịch SERIALIZABLE giúp hai lần duyệt đồng thời không tạo hai bộ món.
    public static async Task<T> ChayGiaoDichAsync<T>(
        NhaHangDbContext db, Func<Task<T>> thaoTac, CancellationToken huy = default)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
        try
        {
            var ketQua = await thaoTac();
            await giaoDich.CommitAsync(huy);
            return ketQua;
        }
        catch
        {
            await giaoDich.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
