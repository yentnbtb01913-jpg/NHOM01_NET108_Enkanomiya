using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Services.Ai;

// Giao diện chung cho dịch vụ AI; có thể thay nhà cung cấp mà không thay Controller.
public interface INhanDienThucDonService
{
    Task<KetQuaNhanDienAi> NhanDienAsync(byte[] anh, string loaiAnh, CancellationToken huy);
    Task<string> TaoMoTaMonAsync(string ten, string loaiMon, string? nhom, CancellationToken huy);
    string LayTenMoHinh();
    bool DaCauHinh();
}
