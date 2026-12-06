using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.Excel;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.KhoHang;
using QuanLyNhaHangMVC.Util.MuaHang;

namespace QuanLyNhaHangMVC.Controllers;

// Kho › Kiểm kê kho (thẻ "kiem-ke" của trang Kho, giao diện ở Views/Kho + wwwroot/js/kiem-ke-kho.js).
// Thêm → chọn kho + kiểm kê đến ngày → biên bản (Theo sổ tự lấy, Kiểm kê nhập) → Cất → Xử lý sinh phiếu xuất / nhập kiểm kê.
// Biên bản đã xử lý không sửa / xóa được; phải xóa phiếu xử lý ở thẻ Xuất kho / Nhập kho trước (KhoController.Xoa).
[Authorize(Roles = "QuanLy")]
public class KiemKeKhoController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private IActionResult Loi(string thongBao) => BadRequest(new { thongBao });

    [HttpGet]
    public async Task<IActionResult> DuLieu(DateTime? tuNgay, DateTime? denNgay)
    {
        if (tuNgay == null || denNgay == null || denNgay < tuNgay) return Loi("Khoảng ngày không hợp lệ.");
        if ((denNgay.Value - tuNgay.Value).TotalDays > 366 * 3) return Loi("Khoảng ngày tối đa 3 năm.");
        return Json(new { dong = await KiemKeKhoUtil.LayDanhSachAsync(db, tuNgay.Value, denNgay.Value) });
    }

    [HttpGet]
    public async Task<IActionResult> Mot(int id) => await KiemKeKhoUtil.LayMotAsync(db, id) is { } r ? Json(r) : NotFound(new { thongBao = "Không tìm thấy biên bản kiểm kê." });

    [HttpGet]
    public async Task<IActionResult> SoMoi() => Json(new { soPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuKiemKeKho) });

    // Theo sổ (ĐVT chính) + đơn giá bình quân của mọi NVL tại kho đến hết ngày kiểm kê – để lưới tự điền khi chọn NVL.
    [HttpGet]
    public async Task<IActionResult> TheoSo(int khoId, DateTime? denNgay)
    {
        if (denNgay == null || !await db.Khos.AnyAsync(x => x.Id == khoId)) return Loi("Chọn kho và ngày kiểm kê.");
        var ts = await KiemKeKhoUtil.LayTheoSoAsync(db, khoId, denNgay.Value);
        return Json(ts.Select(x => new { nvlId = x.Key, ton = x.Value.Ton, donGia = x.Value.DonGia }));
    }

    public sealed class DongGui { public int NvlId { get; set; } public decimal? KiemKe { get; set; } public string? NguyenNhan { get; set; } }
    public sealed class ThanhVienGui { public int? NhanVienId { get; set; } public string? HoTen { get; set; } public string? ChucDanh { get; set; } public string? DaiDien { get; set; } }
    public sealed class BienBanGui
    {
        public int Id { get; set; } public int KhoId { get; set; } public DateTime DenNgay { get; set; } public DateTime Ngay { get; set; }
        public string? SoPhieu { get; set; } public string? MucDich { get; set; } public string? KetLuan { get; set; }
        public List<DongGui> Dong { get; set; } = [];
        public List<ThanhVienGui> ThanhVien { get; set; } = [];
        public List<int> TepXoa { get; set; } = [];
    }

    // Cất biên bản (thêm / sửa). Theo sổ và đơn giá máy chủ tính lại tại thời điểm cất, không tin số gửi lên.
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<IActionResult> Luu([FromForm] string duLieu, [FromForm] List<IFormFile>? tep)
    {
        BienBanGui? p;
        try { p = JsonSerializer.Deserialize<BienBanGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return Loi("Dữ liệu biên bản kiểm kê không hợp lệ.");
        tep ??= [];

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        KiemKeKho? bb = null;
        if (p.Id > 0)
        {
            bb = await db.KiemKeKhos.Include(x => x.ChiTiets).Include(x => x.ThanhViens).FirstOrDefaultAsync(x => x.Id == p.Id);
            if (bb == null) return NotFound(new { thongBao = "Không tìm thấy biên bản kiểm kê. Hãy bấm Lấy dữ liệu để tải lại." });
            var phieuXl = (await KiemKeKhoUtil.LayPhieuXuLyAsync(db, [bb.Id]))[bb.Id].ToList();
            if (phieuXl.Count > 0) return Loi(KiemKeKhoUtil.CauDaXuLy(bb, phieuXl, "sửa"));
            // Kho và ngày kiểm kê đến chọn lúc Thêm, không đổi khi sửa (như CUKCUK).
            p.KhoId = bb.KhoId; p.DenNgay = bb.DenNgay;
        }
        var laMoi = bb == null;

        // --- Kho, ngày ---
        var kho = await db.Khos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.KhoId);
        if (kho == null) return Loi("Chọn kho kiểm kê.");
        if (laMoi && kho.NgungTheoDoi) return Loi($"Kho {kho.Ten} đã ngừng theo dõi.");
        if (p.DenNgay == default || p.DenNgay.Year < 2000 || p.DenNgay.Date > DateTime.Today) return Loi("Kiểm kê đến ngày không hợp lệ (không được ở tương lai).");
        if (p.Ngay == default || p.Ngay > DateTime.Now.AddMinutes(5)) return Loi("Ngày giờ kiểm kê không hợp lệ (không được ở tương lai).");
        if (p.Ngay.Date < p.DenNgay.Date) return Loi($"Ngày kiểm kê phải từ ngày {p.DenNgay:dd/MM/yyyy} (Kiểm kê đến ngày) trở đi.");

        // --- Số phiếu ---
        var soPhieu = KiemTraUtil.ChuanHoa(p.SoPhieu, 50).ToUpperInvariant();
        if (soPhieu.Length == 0) return Loi("Số phiếu kiểm kê là bắt buộc.");
        if (soPhieu != bb?.SoPhieu && !Regex.IsMatch(soPhieu, @"^[A-Z0-9_./-]{1,20}$")) return Loi("Số phiếu chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).");
        if (await db.KiemKeKhos.AnyAsync(x => x.SoPhieu == soPhieu && x.Id != p.Id)) return Loi($"Số phiếu kiểm kê {soPhieu} đã tồn tại.");

        // --- Dòng NVL ---
        var dong = p.Dong.Where(x => x.NvlId > 0).ToList();
        if (dong.Count == 0) return Loi("Chọn ít nhất một nguyên vật liệu kiểm kê.");
        if (dong.Count > 1000) return Loi("Tối đa 1.000 dòng nguyên vật liệu một biên bản.");
        var nvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var trung = dong.GroupBy(x => x.NvlId).FirstOrDefault(g => g.Count() > 1);
        if (trung != null) return Loi($"Nguyên vật liệu {nvl.GetValueOrDefault(trung.Key)?.Ten ?? "#" + trung.Key} bị lặp trong biên bản.");
        var theoSo = await KiemKeKhoUtil.LayTheoSoAsync(db, kho.Id, p.DenNgay);
        var dsDong = new List<ChiTietKiemKeKho>();
        for (var i = 0; i < dong.Count; i++)
        {
            var d = dong[i];
            if (!nvl.TryGetValue(d.NvlId, out var n)) return Loi($"Dòng {i + 1}: nguyên vật liệu không còn tồn tại.");
            if (d.KiemKe is not decimal kk) return Loi($"Dòng {i + 1} ({n.Ma}): nhập số lượng Kiểm kê (đếm thực tế, có thể là 0).");
            if (kk < 0 || kk > 999_999_999) return Loi($"Dòng {i + 1} ({n.Ma}): số lượng Kiểm kê phải từ 0 trở lên.");
            var ts = theoSo.GetValueOrDefault(n.Id);
            dsDong.Add(new ChiTietKiemKeKho
            {
                NguyenVatLieuId = n.Id, TheoSo = ts.Ton, KiemKe = Math.Round(kk, 6), DonGia = ts.DonGia, ThuTu = i + 1,
                NguyenNhan = string.IsNullOrWhiteSpace(d.NguyenNhan) ? null : KiemTraUtil.ChuanHoa(d.NguyenNhan, 250),
            });
        }

        // --- Thành viên tham gia ---
        var nhanVien = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        var dsTv = new List<ThanhVienKiemKeKho>();
        foreach (var t in p.ThanhVien)
        {
            var hoTen = KiemTraUtil.ChuanHoa(t.HoTen, 100);
            if (t.NhanVienId is int nvId && nhanVien.TryGetValue(nvId, out var ten) && hoTen.Length == 0) hoTen = ten;
            if (hoTen.Length == 0) continue;
            dsTv.Add(new ThanhVienKiemKeKho
            {
                NhanVienId = t.NhanVienId is int id && nhanVien.ContainsKey(id) ? id : null, HoTen = hoTen, ThuTu = dsTv.Count + 1,
                ChucDanh = string.IsNullOrWhiteSpace(t.ChucDanh) ? null : KiemTraUtil.ChuanHoa(t.ChucDanh, 100),
                DaiDien = string.IsNullOrWhiteSpace(t.DaiDien) ? null : KiemTraUtil.ChuanHoa(t.DaiDien, 150),
            });
        }
        if (dsTv.Count > 50) return Loi("Tối đa 50 thành viên tham gia.");

        // --- Tài liệu đính kèm ---
        var tepCu = laMoi ? [] : await db.TepKiemKeKhos.Where(x => x.KiemKeKhoId == bb!.Id).ToListAsync();
        var tepBo = tepCu.Where(x => p.TepXoa.Contains(x.Id)).ToList();
        if (tepCu.Count - tepBo.Count + tep.Count > NhapHangUtil.SoTepToiDa) return Loi($"Tối đa {NhapHangUtil.SoTepToiDa} tài liệu đính kèm cho một biên bản.");
        var tepMoi = new List<TepKiemKeKho>();
        try
        {
            foreach (var f in tep)
            {
                var (tenLuu, kichThuoc) = await NhapHangUtil.LuuTepAsync(f, moiTruong.ContentRootPath, PhieuKhoUtil.ThuMucTep);
                tepMoi.Add(new TepKiemKeKho { TenGoc = KiemTraUtil.ChuanHoa(Path.GetFileName(f.FileName), 200), DuongDan = tenLuu, KichThuoc = kichThuoc });
            }
        }
        catch (ArgumentException ex)
        {
            foreach (var t in tepMoi) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
            return Loi(ex.Message);
        }

        // ===================== GHI =====================
        if (bb == null) bb = new KiemKeKho { KhoId = kho.Id, DenNgay = p.DenNgay.Date, NguoiLapId = NhanVienId, ChiTiets = dsDong, ThanhViens = dsTv };
        else
        {
            db.ChiTietKiemKeKhos.RemoveRange(bb.ChiTiets); db.ThanhVienKiemKeKhos.RemoveRange(bb.ThanhViens);
            bb.ChiTiets = []; bb.ThanhViens = []; bb.CapNhatLuc = DateTime.Now;
        }
        bb.SoPhieu = soPhieu; bb.Ngay = p.Ngay;
        bb.MucDich = string.IsNullOrWhiteSpace(p.MucDich) ? null : KiemTraUtil.ChuanHoa(p.MucDich, 255);
        bb.KetLuan = string.IsNullOrWhiteSpace(p.KetLuan) ? null : KiemTraUtil.ChuanHoa(p.KetLuan, 1000);
        if (laMoi) db.KiemKeKhos.Add(bb);
        else
        {
            foreach (var d in dsDong) { d.KiemKeKhoId = bb.Id; db.ChiTietKiemKeKhos.Add(d); }
            foreach (var t in dsTv) { t.KiemKeKhoId = bb.Id; db.ThanhVienKiemKeKhos.Add(t); }
        }
        await db.SaveChangesAsync();
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuKiemKeKho, soPhieu);
        foreach (var t in tepBo) db.TepKiemKeKhos.Remove(t);
        foreach (var t in tepMoi) { t.KiemKeKhoId = bb.Id; db.TepKiemKeKhos.Add(t); }
        var soLech = dsDong.Count(x => x.KiemKe != x.TheoSo);
        KhoUtil.GhiNhatKy(db, NhanVienId, "KiemKeKho", KiemTraUtil.ChuanHoa(
            $"{(laMoi ? "Thêm" : "Sửa")} biên bản kiểm kê {soPhieu} – kho {kho.Ten}, đến ngày {p.DenNgay:dd/MM/yyyy}, {dsDong.Count} NVL, {soLech} dòng chênh lệch", 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        foreach (var t in tepBo) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
        return Json(new
        {
            id = bb.Id,
            thongBao = $"Đã cất biên bản kiểm kê {soPhieu}." + (soLech > 0 ? $" Có {soLech} dòng chênh lệch – bấm Xử lý để sinh phiếu xuất / nhập kho." : " Không có chênh lệch.")
        });
    }

    // Xử lý chênh lệch: sinh phiếu "Xuất kho kiểm kê" (dòng thiếu) và / hoặc "Nhập kho kiểm kê" (dòng thừa).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XuLy(int id)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var bb = await db.KiemKeKhos.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (bb == null) return NotFound(new { thongBao = "Không tìm thấy biên bản kiểm kê." });
        var phieuCu = (await KiemKeKhoUtil.LayPhieuXuLyAsync(db, [bb.Id]))[bb.Id].ToList();
        if (phieuCu.Count > 0) return Loi($"Phiếu kiểm kê {bb.SoPhieu} đã xử lý (phiếu {string.Join(", ", phieuCu.Select(x => x.SoPhieu))}).");
        if (!bb.ChiTiets.Any(x => x.KiemKe != x.TheoSo)) return Loi($"Phiếu kiểm kê {bb.SoPhieu} không có chênh lệch, không cần xử lý.");
        var dsPhieu = await KiemKeKhoUtil.SinhPhieuXuLyAsync(db, bb, NhanVienId);
        await db.SaveChangesAsync();
        var moTa = string.Join(" và ", dsPhieu.Select(p => $"phiếu {(p.Loai == PhieuKhoUtil.Nhap ? "nhập" : "xuất")} {p.SoPhieu}"));
        KhoUtil.GhiNhatKy(db, NhanVienId, "KiemKeKho", KiemTraUtil.ChuanHoa($"Xử lý biên bản kiểm kê {bb.SoPhieu}: sinh {moTa}", 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return Json(new
        {
            thongBao = $"Đã sinh thành công {moTa} xử lý chênh lệch theo bảng kiểm kê {bb.SoPhieu}.",
            phieu = dsPhieu.Select(p => new { id = p.Id, so = p.SoPhieu, loai = p.Loai })
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var bb = await db.KiemKeKhos.Include(x => x.ChiTiets).Include(x => x.ThanhViens).FirstOrDefaultAsync(x => x.Id == id);
        if (bb == null) return NotFound(new { thongBao = "Không tìm thấy biên bản kiểm kê cần xóa." });
        var phieuXl = (await KiemKeKhoUtil.LayPhieuXuLyAsync(db, [bb.Id]))[bb.Id].ToList();
        if (phieuXl.Count > 0) return Loi(KiemKeKhoUtil.CauDaXuLy(bb, phieuXl, "xóa"));
        var dsTep = await db.TepKiemKeKhos.Where(x => x.KiemKeKhoId == bb.Id).ToListAsync();
        db.TepKiemKeKhos.RemoveRange(dsTep);
        db.ChiTietKiemKeKhos.RemoveRange(bb.ChiTiets);
        db.ThanhVienKiemKeKhos.RemoveRange(bb.ThanhViens);
        db.KiemKeKhos.Remove(bb);
        KhoUtil.GhiNhatKy(db, NhanVienId, "KiemKeKho", KiemTraUtil.ChuanHoa($"Xóa biên bản kiểm kê {bb.SoPhieu} ({bb.Ngay:dd/MM/yyyy}, {bb.ChiTiets.Count} NVL)", 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        foreach (var t in dsTep) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
        return Json(new { thongBao = $"Đã xóa biên bản kiểm kê {bb.SoPhieu}." });
    }

    // ===================== TÀI LIỆU, IN, EXCEL =====================
    [HttpGet]
    public async Task<IActionResult> Tep(int id)
    {
        var t = await db.TepKiemKeKhos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();
        var duongDan = Path.Combine(NhapHangUtil.ThuMucTep(moiTruong.ContentRootPath, PhieuKhoUtil.ThuMucTep), Path.GetFileName(t.DuongDan));
        if (!System.IO.File.Exists(duongDan)) return NotFound();
        Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(t.TenGoc)}";
        return PhysicalFile(duongDan, NhapHangUtil.LoaiNoiDung(t.DuongDan));
    }

    // Mẫu in A4: Biên bản kiểm kê kho.
    [HttpGet]
    public async Task<IActionResult> In(int id)
    {
        var bb = await db.KiemKeKhos.AsNoTracking().Include(x => x.ChiTiets).Include(x => x.ThanhViens).FirstOrDefaultAsync(x => x.Id == id);
        if (bb == null) return NotFound();
        ViewBag.Nvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        ViewBag.Nhom = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        ViewBag.Kho = await db.Khos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == bb.KhoId);
        ViewBag.NguoiLap = await db.NhanViens.AsNoTracking().Where(x => x.Id == bb.NguoiLapId).Select(x => x.HoTen).FirstOrDefaultAsync() ?? "";
        ViewBag.PhieuXuLy = (await KiemKeKhoUtil.LayPhieuXuLyAsync(db, [bb.Id]))[bb.Id].ToList();
        ViewBag.NhaHang = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        return View("~/Views/Kho/InKiemKe.cshtml", bb);
    }

    // Xuất khẩu NVL kiểm kê: id > 0 → biên bản đã có (kèm số kiểm kê); ngược lại theo kho + ngày (danh sách NVL để đi đếm).
    [HttpGet]
    public async Task<IActionResult> XuatExcel(int? id, int? khoId, DateTime? denNgay)
    {
        KiemKeKho? bb = null;
        if (id is int i && i > 0)
        {
            bb = await db.KiemKeKhos.AsNoTracking().Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == i);
            if (bb == null) return NotFound();
            khoId = bb.KhoId; denNgay = bb.DenNgay;
        }
        if (khoId == null || denNgay == null || !await db.Khos.AnyAsync(x => x.Id == khoId)) return Loi("Chọn kho và ngày kiểm kê.");
        var maKho = await db.Khos.Where(x => x.Id == khoId).Select(x => x.Ma).FirstAsync();
        var ten = bb != null ? $"KiemKeKho_{bb.SoPhieu}.xlsx" : $"NVL_KiemKe_{maKho}_{denNgay:yyyyMMdd}.xlsx";
        return File(await KiemKeKhoUtil.TaoExcelAsync(db, khoId.Value, denNgay.Value, bb), LoaiXlsx, ten);
    }

    // Nhập khẩu: đọc file đã điền số kiểm kê thành các dòng cho lưới (chưa lưu).
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> NhapKhau(IFormFile? tepExcel)
    {
        SoExcel so;
        try { so = await DocExcelUtil.DocAsync(tepExcel, 3000); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or IOException) { return Loi(ex.Message); }
        var (dsDoc, loi) = KiemKeKhoUtil.Doc(so);
        var theoMa = (await db.NguyenVatLieux.AsNoTracking().ToListAsync()).GroupBy(x => x.Ma.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
        var dong = new List<object>();
        var daCo = new HashSet<int>();
        foreach (var d in dsDoc)
        {
            if (!theoMa.TryGetValue(d.Ma.Trim().ToUpperInvariant(), out var n)) { loi.Add($"Dòng {d.Dong}: không có nguyên vật liệu mã \"{d.Ma}\"."); continue; }
            if (!daCo.Add(n.Id)) { loi.Add($"Dòng {d.Dong}: {n.Ma} bị lặp, chỉ lấy dòng đầu."); continue; }
            dong.Add(new { nvlId = n.Id, kiemKe = d.KiemKe, nguyenNhan = d.NguyenNhan ?? "" });
        }
        return Json(new { dong, loi });
    }
}
