using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Util.KhoHang;

namespace QuanLyNhaHangMVC.Services.KhoHang;

// Mục 3 – Dịch vụ nền xuất kho bán hàng tự động: mỗi phút một lần,
// - "Xuất kho ngay sau khi thu tiền": xuất bù hóa đơn chưa xuất được (ví dụ lỗi lúc thu tiền).
// - "Xuất kho tại thời điểm cụ thể": đến mốc giờ thì gom các hóa đơn đã thu tiền thành một phiếu xuất kho;
//   web tắt lúc qua mốc thì lần khởi động sau chạy bù mốc gần nhất.
// Thiết lập tắt thì dịch vụ không làm gì. Lỗi một lượt chỉ ghi log, lượt sau chạy lại.
public sealed class XuatKhoTuDongService(IServiceScopeFactory phamVi, ILogger<XuatKhoTuDongService> nhatKy) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken huy)
    {
        // Chờ web khởi động xong (nâng cấp cấu trúc CSDL chạy trước).
        try { await Task.Delay(TimeSpan.FromSeconds(20), huy); } catch (TaskCanceledException) { return; }
        using var nhip = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = phamVi.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<NhaHangDbContext>();
                await XuatKhoBanHangUtil.ChayTuDongAsync(db, DateTime.Now);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                nhatKy.LogWarning(ex, "Xuất kho tự động lỗi, sẽ chạy lại ở lượt sau.");
            }
        } while (await nhip.WaitForNextTickAsync(huy).ConfigureAwait(false));
    }
}
