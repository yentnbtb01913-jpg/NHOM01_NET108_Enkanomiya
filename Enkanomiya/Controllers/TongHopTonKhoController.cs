using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Util.KhoHang;

namespace QuanLyNhaHangMVC.Controllers;

// Kho › Tổng hợp tồn kho (thẻ "ton-kho" của trang Kho, bản gọn) và Báo cáo › Tổng hợp nhập – xuất – tồn kho (trang BaoCao, giống CUKCUK).
// Nhập – xuất – tồn theo kỳ, kho, nhóm NVL, đơn vị tính + Chi tiết nhập – xuất – tồn của một nguyên vật liệu; In, Xuất khẩu Excel. Chỉ Quản lý.
// tinhChuyen chỉ có tác dụng khi "Tất cả kho" (khoId trống) – xem TongHopTonKhoUtil.
[Authorize(Roles = "QuanLy")]
public class TongHopTonKhoController(NhaHangDbContext db) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private IActionResult Loi(string thongBao) => BadRequest(new { thongBao });

    // Lọc thêm theo Nhóm NVL / Đơn vị tính (tên; trống = tất cả) – dùng ở Báo cáo › Tổng hợp nhập – xuất – tồn kho.
    private static List<TongHopTonKhoUtil.DongTongHop> LocThem(List<TongHopTonKhoUtil.DongTongHop> ds, string? nhom, string? donVi) => ds
        .Where(x => string.IsNullOrWhiteSpace(nhom) || string.Equals(x.Nhom, nhom.Trim(), StringComparison.OrdinalIgnoreCase))
        .Where(x => string.IsNullOrWhiteSpace(donVi) || string.Equals(x.DonVi?.Trim(), donVi.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    private static string MoTaThem(string? nhom, string? donVi) =>
        (string.IsNullOrWhiteSpace(nhom) ? "" : $" · Nhóm NVL: {nhom.Trim()}") + (string.IsNullOrWhiteSpace(donVi) ? "" : $" · ĐVT: {donVi.Trim()}");

    // ===================== BÁO CÁO › TỔNG HỢP NHẬP – XUẤT – TỒN KHO (giống CUKCUK) =====================
    // Trang dùng khung báo cáo chung (Chọn báo cáo: Kỳ, Từ – Đến, Kho, Nhóm NVL, Đơn vị tính). Số liệu tải bằng JS từ DuLieu.
    [HttpGet]
    public async Task<IActionResult> BaoCao(string? ky, DateTime? tuNgay, DateTime? denNgay, int? khoId, string? nhom, string? donVi)
    {
        var (tu, den, kyChuan) = QuanLyNhaHangMVC.Util.BaoCao.KyBaoCaoUtil.ChuanHoa(ky, tuNgay, denNgay);
        ViewBag.Ky = kyChuan; ViewBag.TuNgay = tu; ViewBag.DenNgay = den;
        ViewBag.KhoId = khoId; ViewBag.Nhom = nhom?.Trim() ?? ""; ViewBag.DonVi = donVi?.Trim() ?? "";
        ViewBag.DsKho = await db.Khos.AsNoTracking().OrderBy(x => x.Ma).Select(x => new { x.Id, x.Ten }).ToListAsync();
        ViewBag.DsNhom = await db.NhomNguyenVatLieus.AsNoTracking().OrderBy(x => x.Ten).Select(x => x.Ten).ToListAsync();
        ViewBag.DsDonVi = (await db.DonViTinhs.AsNoTracking().Select(x => x.Ten).ToListAsync()).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToList();
        return View();
    }

    // Kiểm tra kỳ + kho; trả về tên kho để ghi phụ đề.
    private async Task<(string? Loi, DateTime Tu, DateTime Den, string TenKho)> KiemTraAsync(DateTime? tuNgay, DateTime? denNgay, int? khoId)
    {
        if (tuNgay == null || denNgay == null) return ("Vui lòng chọn Từ ngày và Đến ngày.", default, default, "");
        var tu = tuNgay.Value.Date; var den = denNgay.Value.Date;
        if (tu > den) return ("Từ ngày không được sau Đến ngày.", tu, den, "");
        if ((den - tu).TotalDays > TongHopTonKhoUtil.SoNgayToiDa) return ($"Chỉ xem tối đa {TongHopTonKhoUtil.SoNgayToiDa} ngày mỗi lần.", tu, den, "");
        if (khoId is not int k) return (null, tu, den, "Tất cả kho");
        var ten = await db.Khos.AsNoTracking().Where(x => x.Id == k).Select(x => x.Ten).FirstOrDefaultAsync();
        return ten == null ? ("Kho không tồn tại hoặc đã bị xóa.", tu, den, "") : (null, tu, den, ten);
    }

    [HttpGet]
    public async Task<IActionResult> DuLieu(DateTime? tuNgay, DateTime? denNgay, int? khoId, bool tinhChuyen = false, string? nhom = null, string? donVi = null)
    {
        var (loi, tu, den, tenKho) = await KiemTraAsync(tuNgay, denNgay, khoId);
        if (loi != null) return Loi(loi);
        var ds = LocThem(await TongHopTonKhoUtil.TinhAsync(db, tu, den, khoId, tinhChuyen), nhom, donVi);
        return Json(new { dong = ds.Select(TongHopTonKhoUtil.VeJson), moTa = TongHopTonKhoUtil.MoTaLoc(tu, den, tenKho, khoId == null, tinhChuyen) + MoTaThem(nhom, donVi) });
    }

    [HttpGet]
    public async Task<IActionResult> ChiTiet(int nvlId, DateTime? tuNgay, DateTime? denNgay, int? khoId, bool tinhChuyen = false)
    {
        var (loi, tu, den, tenKho) = await KiemTraAsync(tuNgay, denNgay, khoId);
        if (loi != null) return Loi(loi);
        var ct = await TongHopTonKhoUtil.ChiTietAsync(db, nvlId, tu, den, khoId, tinhChuyen);
        if (ct == null) return Loi("Nguyên vật liệu không tồn tại hoặc đã bị xóa.");
        return Json(new
        {
            nvl = new { id = ct.Nvl.Id, ma = ct.Nvl.Ma, ten = ct.Nvl.Ten, donVi = ct.Nvl.DonVi, nhom = ct.Nhom },
            kho = tenKho, moTa = TongHopTonKhoUtil.MoTaLoc(tu, den, tenKho, khoId == null, tinhChuyen),
            dong = ct.Dong.Select(TongHopTonKhoUtil.VeJson)
        });
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay, int? khoId, bool tinhChuyen = false, string? nhom = null, string? donVi = null)
    {
        var (loi, tu, den, tenKho) = await KiemTraAsync(tuNgay, denNgay, khoId);
        if (loi != null) return Loi(loi);
        var ds = LocThem(await TongHopTonKhoUtil.TinhAsync(db, tu, den, khoId, tinhChuyen), nhom, donVi);
        var tep = TongHopTonKhoUtil.TaoExcel(ds, TongHopTonKhoUtil.MoTaLoc(tu, den, tenKho, khoId == null, tinhChuyen) + MoTaThem(nhom, donVi));
        var maKho = khoId is int k ? await db.Khos.Where(x => x.Id == k).Select(x => x.Ma).FirstAsync() : "TatCaKho";
        return File(tep, LoaiXlsx, $"TongHopTonKho_{maKho}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcelChiTiet(int nvlId, DateTime? tuNgay, DateTime? denNgay, int? khoId, bool tinhChuyen = false)
    {
        var (loi, tu, den, tenKho) = await KiemTraAsync(tuNgay, denNgay, khoId);
        if (loi != null) return Loi(loi);
        var ct = await TongHopTonKhoUtil.ChiTietAsync(db, nvlId, tu, den, khoId, tinhChuyen);
        if (ct == null) return Loi("Nguyên vật liệu không tồn tại hoặc đã bị xóa.");
        var tep = TongHopTonKhoUtil.TaoExcelChiTiet(ct, TongHopTonKhoUtil.MoTaLoc(tu, den, tenKho, khoId == null, tinhChuyen));
        return File(tep, LoaiXlsx, $"ChiTietNhapXuatTon_{ct.Nvl.Ma}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }

    // Bản in A4 ngang (tab mới). Lỗi điều kiện lọc thì báo bằng trang chữ đơn giản.
    [HttpGet]
    public async Task<IActionResult> In(DateTime? tuNgay, DateTime? denNgay, int? khoId, bool tinhChuyen = false, string? nhom = null, string? donVi = null)
    {
        var (loi, tu, den, tenKho) = await KiemTraAsync(tuNgay, denNgay, khoId);
        if (loi != null) return Content(loi);
        ViewBag.MoTa = TongHopTonKhoUtil.MoTaLoc(tu, den, tenKho, khoId == null, tinhChuyen) + MoTaThem(nhom, donVi);
        ViewBag.NhaHang = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        ViewBag.NguoiLap = await db.NhanViens.AsNoTracking().Where(x => x.Id == NhanVienId).Select(x => x.HoTen).FirstOrDefaultAsync() ?? "";
        return View("~/Views/Kho/InTonKho.cshtml", LocThem(await TongHopTonKhoUtil.TinhAsync(db, tu, den, khoId, tinhChuyen), nhom, donVi));
    }
}
