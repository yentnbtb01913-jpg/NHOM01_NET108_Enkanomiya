using Microsoft.AspNetCore.Mvc;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.Excel;
using static QuanLyNhaHangMVC.Util.Excel.ExcelDanhMucUtil;

namespace QuanLyNhaHangMVC.Controllers;

// Các action Excel giống nhau của danh mục "một dòng = một bản ghi" (Khách hàng, Nhà cung cấp):
// tải file mẫu, xuất khẩu, nhập khẩu 3 bước (Kiểm tra dữ liệu → Thực hiện → tải file kết quả).
public abstract class CoSoDanhMucExcelController : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private string NguoiDungHienTai => User.Identity?.Name ?? NhanVienId.ToString();

    protected abstract ExcelDanhMucUtil.MauExcel Mau { get; }
    protected abstract string TenTep { get; }          // VD KhachHang → Enkanomiya_KhachHang_....xlsx
    protected abstract string TieuDeDanhMuc { get; }   // VD KHÁCH HÀNG
    protected abstract Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync();
    protected abstract Task<List<DongGhi>> TaoDongXuatAsync();
    protected abstract Task<KeHoach> LapKeHoachAsync(List<DongDoc> dong, string? khiTrung);
    protected abstract Task<KeHoach> LuuNhapAsync(List<DongDoc> dong, string? khiTrung);

    [HttpGet]
    public async Task<IActionResult> MauExcel() =>
        File(TaoFile(Mau, await LayDanhSachAsync()), LoaiXlsx, $"Enkanomiya_MauNhapKhau{TenTep}.xlsx");

    [HttpGet]
    public async Task<IActionResult> XuatKhau() =>
        File(TaoFile(Mau, await LayDanhSachAsync(), await TaoDongXuatAsync(),
            $"DANH MỤC {TieuDeDanhMuc} – XUẤT NGÀY {DateTime.Now:dd/MM/yyyy HH:mm} (sửa rồi nhập khẩu lại để cập nhật)"),
            LoaiXlsx, $"Enkanomiya_{TenTep}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");

    // Bước 2: đọc file, kiểm tra từng dòng, trả bảng có cột Tình trạng. Chưa lưu gì.
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> KiemTraNhap(IFormFile? tepExcel, string? khiTrung)
    {
        try
        {
            var dong = Doc(await DocExcelUtil.DocAsync(tepExcel), Mau);
            if (dong.Count == 0) return Json(new { thanhCong = false, thongBao = "File chưa có dòng dữ liệu nào bên dưới dòng tiêu đề." });
            var kh = await LapKeHoachAsync(dong, khiTrung);
            var token = LuuTam(TenTep, NguoiDungHienTai, dong);
            return Json(new { thanhCong = true, token, bang = ChoTrinhDuyet(kh, Mau) });
        }
        catch (ArgumentException ex) { return Json(new { thanhCong = false, thongBao = ex.Message }); }
        catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException or System.Xml.XmlException or OverflowException)
        {
            return Json(new { thanhCong = false, thongBao = "Không đọc được file: file có thể bị hỏng hoặc không đúng định dạng Excel. Vui lòng mở file bằng Excel, lưu lại rồi thử lại." });
        }
    }

    // Bước 3: kiểm tra lại với dữ liệu mới nhất rồi lưu các dòng hợp lệ (nhập một phần như CUKCUK).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThucHienNhap(string? token, string? khiTrung)
    {
        var tam = LayTam(TenTep, token, NguoiDungHienTai);
        if (tam == null) return Json(new { thanhCong = false, hetHan = true, thongBao = "Phiên nhập khẩu đã hết hạn. Vui lòng chọn lại file." });
        if (tam.Value.DaLuu) return Json(new { thanhCong = false, thongBao = "Dữ liệu của file này đã được nhập. Vui lòng chọn file khác nếu cần nhập tiếp." });
        var kh = await LuuNhapAsync(tam.Value.Dong, khiTrung);
        var file = TaoFile(Mau, await LayDanhSachAsync(), TaoDongKetQua(kh, Mau),
            $"KẾT QUẢ NHẬP KHẨU {TieuDeDanhMuc} – {DateTime.Now:dd/MM/yyyy HH:mm} (dòng lỗi: sửa theo cột Tình trạng rồi nhập lại)");
        DanhDauDaLuu(token!, file);
        var soThanhCong = kh.Dong.Count(x => x.Loai == "hop-le");
        var soBoQua = kh.Dong.Count(x => x.Loai == "bo-qua");
        var soLoi = kh.Dong.Count(x => x.Loai == "loi");
        this.ThanhCong($"Nhập khẩu {Mau.TenDoiTuong}: {soThanhCong} dòng thành công, {soLoi + soBoQua} dòng không nhập.");
        return Json(new { thanhCong = true, soThanhCong, soBoQua, soLoi });
    }

    [HttpGet]
    public IActionResult TaiKetQuaNhap(string? token)
    {
        var tam = LayTam(TenTep, token, NguoiDungHienTai);
        if (tam?.FileKetQua is not { } file) { this.BaoLoi("Phiên nhập khẩu đã hết hạn, không còn tệp kết quả."); return RedirectToAction("Index"); }
        return File(file, LoaiXlsx, $"Enkanomiya_KetQuaNhapKhau{TenTep}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}
