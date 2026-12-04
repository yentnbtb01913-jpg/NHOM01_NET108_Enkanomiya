using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.DiaChi;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Controllers;

// Quỹ tiền (một mục trên menu, giống CUKCUK): chọn quỹ Tiền mặt / Tiền gửi, mỗi quỹ có các tab
// Thu, chi tiền · (Đối chiếu - chỉ tiền gửi, ở TienGuiController) · Sổ chi tiết. Chỉ Quản lý.
[Authorize(Roles = "QuanLy")]
public class QuyTienController(NhaHangDbContext db) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public async Task<IActionResult> Index(string? quy, string? tab)
    {
        var tenQuy = QuyTienUtil.TenQuy(quy);
        ViewBag.Quy = tenQuy;
        ViewBag.Tab = tab == "so-chi-tiet" ? "so-chi-tiet" : "thu-chi";
        await TheNganHangUtil.DamBaoMacDinhAsync(db);
        ViewBag.DsThe = await db.TheNganHangs.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync();
        ViewBag.DsDoiTuong = (await db.KhachHangs.AsNoTracking().Select(x => x.Ten).ToListAsync())
            .Concat(await db.NhanViens.AsNoTracking().Select(x => x.HoTen).ToListAsync()).Distinct().OrderBy(x => x).Take(500).ToList();
        // Phiếu chi kiểu CUKCUK: danh sách nhân viên (đối tượng, nhân viên chi), mục thu/chi theo danh mục, người đang đăng nhập.
        await NhanVienUtil.GanMaThieuAsync(db);
        await MucThuChiUtil.NapSanAsync(db);
        ViewBag.DsNhanVien = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync();
        ViewBag.DsMuc = await db.MucThuChis.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        ViewBag.Toi = NhanVienId;
        ViewBag.LaQuanLy = User.IsInRole("QuanLy");
        return View();
    }

    private static (DateTime Tu, DateTime Den) KhoangNgay(DateTime? tuNgay, DateTime? denNgay)
    {
        var tu = (tuNgay ?? DateTime.Today).Date;
        var den = (denNgay ?? tu).Date;
        return den < tu ? (den, tu) : (tu, den);
    }

    [HttpGet]
    public async Task<IActionResult> DuLieu(string? quy, DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var ds = await QuyTienUtil.LayPhieuAsync(db, QuyTienUtil.TenQuy(quy), tu, den);
        return Json(new
        {
            dong = ds.Select(x => new
            {
                khoa = x.Khoa, ngay = x.Ngay, soChungTu = x.SoChungTu, loaiChungTu = x.LoaiChungTu, loai = x.Loai, soTien = x.SoTien,
                doiTuong = x.DoiTuong, lyDo = x.LyDo, nguoiLap = x.NguoiLap, taiKhoan = x.TaiKhoan, theId = x.TheId, tuDong = x.TuDong,
                loaiPhieu = x.Them?.LoaiPhieu, doiTuongNhanVienId = x.Them?.DoiTuongNhanVienId, maTinh = x.Them?.MaTinh, maXa = x.Them?.MaXa,
                tenXa = x.Them?.TenXa, duongPho = x.Them?.DuongPho, diaChi = x.Them?.DiaChi, nhanVienThucHienId = x.Them?.NhanVienThucHienId, nhanVienThucHien = x.Them?.NhanVienThucHien,
                traNoCho = x.Them?.TraNoCho, diaChiTuDo = x.Them?.MaTinh == null ? x.Them?.DiaChi : null,
                chiTiet = x.ChiTiet.Select(c => new { dienGiai = c.DienGiai, soTien = c.SoTien, mucThuChi = c.MucThuChi, mucId = c.MucId })
            })
        });
    }

    [HttpGet]
    public async Task<IActionResult> SoChiTiet(string? quy, DateTime? tuNgay, DateTime? denNgay, string? the)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var s = await QuyTienUtil.LaySoChiTietAsync(db, QuyTienUtil.TenQuy(quy), tu, den, the);
        return Json(new
        {
            dauKy = s.DauKy, tongThu = s.TongThu, tongChi = s.TongChi, cuoiKy = s.CuoiKy,
            dong = s.Dong.Select(x => new { ngay = x.Ngay, soChungTu = x.SoChungTu, dienGiai = x.DienGiai, doiTuong = x.DoiTuong, taiKhoan = x.TaiKhoan, thu = x.Thu, chi = x.Chi, ton = x.Ton, khoa = x.Khoa })
        });
    }

    [HttpGet]
    public async Task<IActionResult> SoMoi(string? quy, string? loai) =>
        Json(new { so = await QuyTienUtil.SoChungTuTiepTheoAsync(db, QuyTienUtil.TenQuy(quy), loai == "Chi" ? "Chi" : "Thu") });

    public sealed class DongGui { public string? DienGiai { get; set; } public decimal SoTien { get; set; } public string? MucThuChi { get; set; } public int? MucThuChiId { get; set; } }
    public sealed class PhieuGui
    {
        public int Id { get; set; } public string? Quy { get; set; } public string? Loai { get; set; } public DateTime Ngay { get; set; }
        public string? SoChungTu { get; set; } public string? DoiTuong { get; set; } public string? LyDo { get; set; } public int? TheNganHangId { get; set; }
        public string? LoaiPhieu { get; set; } public int? DoiTuongNhanVienId { get; set; } public int? NhanVienThucHienId { get; set; }
        public int? DiaChiMaTinh { get; set; } public int? DiaChiMaXa { get; set; } public string? DiaChiDuongPho { get; set; }
        public List<DongGui> Dong { get; set; } = [];
    }
    public static readonly string[] CacLoaiPhieu = ["Khác"];

    // Thêm / sửa phiếu thu, chi (JSON). Phiếu tự sinh từ thu cọc của Thu ngân không sửa ở đây.
    // Thêm / sửa phiếu thu, chi (JSON). Phiếu tự sinh từ thu cọc của Thu ngân không sửa ở đây.
    // Phiếu chi: đối tượng là nhân viên; nhân viên chi mặc định là người đang đăng nhập — Quản lý được chọn nhân viên khác đang làm việc,
    // các vai trò khác chỉ ghi chính mình. Người lập lưu riêng (không sửa). Ngày chứng từ không ở tương lai. Mọi lần sửa ghi nhật ký kèm giá trị cũ.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu([FromForm] string duLieu)
    {
        PhieuGui? p;
        try { p = JsonSerializer.Deserialize<PhieuGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return BadRequest(new { thongBao = "Dữ liệu phiếu không hợp lệ." });
        var quy = QuyTienUtil.TenQuy(p.Quy);
        if (p.Loai is not ("Thu" or "Chi")) return BadRequest(new { thongBao = "Loại phiếu không hợp lệ." });
        var laChi = p.Loai == "Chi";
        var tenPhieu = laChi ? "phiếu chi" : "phiếu thu";
        if (p.Ngay == default || p.Ngay.Date > DateTime.Today || p.Ngay.Year < 2000) return BadRequest(new { thongBao = $"Ngày {(laChi ? "chi" : "thu")} tiền không hợp lệ (không được ở tương lai)." });
        var loaiPhieu = CacLoaiPhieu.Contains(p.LoaiPhieu) ? p.LoaiPhieu! : "Khác";
        var soCt = KiemTraUtil.ChuanHoa(p.SoChungTu, 20).ToUpperInvariant();
        if (soCt.Length == 0) return BadRequest(new { thongBao = $"Số {tenPhieu} là bắt buộc." });
        if (!System.Text.RegularExpressions.Regex.IsMatch(soCt, @"^[A-Z0-9_./-]{1,20}$")) return BadRequest(new { thongBao = "Số chứng từ chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự)." });
        if (SoChungTuUtil.TienToDanhRieng.Any(t => soCt.StartsWith(t) && soCt.Length > t.Length && char.IsDigit(soCt[t.Length])))
            return BadRequest(new { thongBao = "Tiền tố này dành cho chứng từ hệ thống tự sinh (PTK, PCK, NTTK, HD). Hãy dùng số khác." });
        var lyDo = KiemTraUtil.ChuanHoa(p.LyDo, 250);
        if (lyDo.Length == 0) return BadRequest(new { thongBao = $"Lý do {(laChi ? "chi" : "thu")} là bắt buộc." });

        GiaoDichQuy? g = null;
        if (p.Id > 0)
        {
            g = await db.GiaoDichQuys.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == p.Id);
            if (g == null) return NotFound(new { thongBao = "Không tìm thấy phiếu. Hãy bấm Lấy dữ liệu để tải lại." });
            if (g.Loai != p.Loai || g.Quy != quy) return BadRequest(new { thongBao = "Không đổi được loại phiếu hoặc quỹ của phiếu đã lập." });
            if (g.LoaiPhieu == Util.MuaHang.NhapHangUtil.LoaiPhieuChiMuaHang) return BadRequest(new { thongBao = "Phiếu chi này sinh từ phiếu nhập hàng. Hãy sửa tại Mua hàng › Nhập hàng." });
            if (g.LoaiPhieu == Util.MuaHang.CongNoNhaCungCapUtil.LoaiPhieuTraNo) return await LuuThongTinTraNoAsync(g, p, soCt, lyDo);
        }

        // Đối tượng: phiếu chi bắt buộc chọn nhân viên; phiếu thu nhập tự do (khách hàng, nhân viên...).
        var doiTuong = KiemTraUtil.ChuanHoa(p.DoiTuong, 120);
        NhanVien? nvDoiTuong = null;
        if (p.DoiTuongNhanVienId is int idDt)
        {
            nvDoiTuong = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idDt);
            if (nvDoiTuong == null) return BadRequest(new { thongBao = "Đối tượng (nhân viên) không tồn tại." });
            if (!nvDoiTuong.DangLamViec && g?.DoiTuongNhanVienId != idDt) return BadRequest(new { thongBao = $"{nvDoiTuong.HoTen} đã ngừng làm việc, không chọn làm đối tượng trên phiếu mới." });
            doiTuong = nvDoiTuong.HoTen;
        }
        else if (laChi) return BadRequest(new { thongBao = "Phiếu chi cần chọn Đối tượng (nhân viên nhận tiền)." });

        // Nhân viên chi/thu: mặc định chính mình; chỉ Quản lý được ghi người khác (đang làm việc).
        var idThucHien = p.NhanVienThucHienId ?? NhanVienId;
        if (idThucHien != NhanVienId && !User.IsInRole("QuanLy"))
            return BadRequest(new { thongBao = $"Chỉ Quản lý được ghi nhân viên {(laChi ? "chi" : "thu")} là người khác. Bạn chỉ ghi được chính mình." });
        var nvThucHien = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idThucHien);
        if (nvThucHien == null) return BadRequest(new { thongBao = $"Nhân viên {(laChi ? "chi" : "thu")} không tồn tại." });
        if (!nvThucHien.DangLamViec && g?.NhanVienThucHienId != idThucHien) return BadRequest(new { thongBao = $"{nvThucHien.HoTen} đã ngừng làm việc, không ghi làm nhân viên {(laChi ? "chi" : "thu")}." });

        var (diaChi, loiDiaChi) = await DiaChiUtil.ChuanHoaAsync(db, p.DiaChiMaTinh, p.DiaChiMaXa, p.DiaChiDuongPho, false, g?.MaXa);
        if (loiDiaChi != null) return BadRequest(new { thongBao = loiDiaChi });

        // Chi tiết: diễn giải, số tiền > 0, mục thu/chi theo danh mục (đúng loại Thu/Chi, đang dùng).
        var dsMuc = await db.MucThuChis.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var mucCu = g?.ChiTiets.Where(x => x.MucThuChiId != null).Select(x => x.MucThuChiId!.Value).ToHashSet() ?? [];
        var macDinh = dsMuc.Values.FirstOrDefault(x => x.Ma == (laChi ? MucThuChiUtil.MaChiKhac : MucThuChiUtil.MaThuKhac));
        var dong = p.Dong.Select(x => new { DienGiai = KiemTraUtil.ChuanHoa(x.DienGiai, 250), x.SoTien, x.MucThuChiId })
            .Where(x => x.DienGiai.Length > 0 || x.SoTien != 0).ToList();
        if (dong.Count == 0) return BadRequest(new { thongBao = "Phiếu cần ít nhất một dòng chi tiết (diễn giải và số tiền)." });
        var dsChiTiet = new List<ChiTietGiaoDichQuy>();
        for (var i = 0; i < dong.Count; i++)
        {
            if (dong[i].DienGiai.Length == 0) return BadRequest(new { thongBao = $"Dòng {i + 1}: diễn giải là bắt buộc." });
            if (dong[i].SoTien <= 0 || dong[i].SoTien > 100_000_000_000m || dong[i].SoTien != Math.Round(dong[i].SoTien)) return BadRequest(new { thongBao = $"Dòng {i + 1}: số tiền phải là số nguyên lớn hơn 0." });
            var m = dong[i].MucThuChiId is int idM ? dsMuc.GetValueOrDefault(idM) : macDinh;
            if (m == null) return BadRequest(new { thongBao = $"Dòng {i + 1}: mục {(laChi ? "chi" : "thu")} không tồn tại." });
            if (m.Loai != p.Loai) return BadRequest(new { thongBao = $"Dòng {i + 1}: \"{m.Ten}\" là mục {m.Loai.ToLower()}, không dùng cho {tenPhieu}." });
            if (!m.DangDung && !mucCu.Contains(m.Id)) return BadRequest(new { thongBao = $"Dòng {i + 1}: mục \"{m.Ten}\" đã ngừng dùng." });
            dsChiTiet.Add(new ChiTietGiaoDichQuy { DienGiai = dong[i].DienGiai, SoTien = dong[i].SoTien, MucThuChi = m.Ten, MucThuChiId = m.Id });
        }
        if (quy == QuyTienUtil.TienGui)
        {
            if (p.TheNganHangId is not int theId || !await db.TheNganHangs.AnyAsync(x => x.Id == theId && x.Loai == TheNganHang.LoaiQr))
                return BadRequest(new { thongBao = "Phiếu tiền gửi cần chọn tài khoản ngân hàng (khai báo tại Danh mục › Chức năng nhân viên › Thu ngân)." });
        }
        if (await db.GiaoDichQuys.AnyAsync(x => x.SoChungTu == soCt && x.Id != p.Id)) return BadRequest(new { thongBao = $"Số chứng từ {soCt} đã tồn tại." });

        var laMoi = g == null;
        var cu = laMoi ? null : $"{g!.SoChungTu} {g.Ngay:dd/MM/yyyy} {g.SoTien:N0}đ, đối tượng {g.DoiTuong}, lý do \"{g.NoiDung}\"";
        if (g != null) { db.ChiTietGiaoDichQuys.RemoveRange(g.ChiTiets); g.ChiTiets = []; }
        g ??= new GiaoDichQuy { NguoiLapId = NhanVienId };
        // Ngày chứng từ: giữ giờ cũ nếu không đổi ngày, ngày mới lấy giờ hiện tại (để sổ chi tiết xếp đúng thứ tự lập).
        var ngay = p.Ngay.Date + (!laMoi && g.Ngay.Date == p.Ngay.Date ? g.Ngay.TimeOfDay : p.Ngay.Date == DateTime.Today ? DateTime.Now.TimeOfDay : new TimeSpan(23, 59, 0));
        g.Quy = quy; g.Loai = p.Loai; g.Ngay = ngay; g.SoChungTu = soCt; g.DoiTuong = doiTuong.Length == 0 ? null : doiTuong;
        g.NoiDung = lyDo; g.TheNganHangId = quy == QuyTienUtil.TienGui ? p.TheNganHangId : null; g.CapNhatLuc = DateTime.Now;
        g.LoaiPhieu = loaiPhieu; g.DoiTuongNhanVienId = nvDoiTuong?.Id; g.NhanVienThucHienId = nvThucHien.Id;
        g.MaTinh = diaChi!.MaTinh; g.TenTinh = diaChi.TenTinh; g.MaXa = diaChi.MaXa; g.TenXa = diaChi.TenXa; g.DuongPho = diaChi.DuongPho; g.DiaChi = diaChi.DayDu;
        g.ChiTiets = dsChiTiet;
        g.SoTien = g.ChiTiets.Sum(x => x.SoTien);
        if (laMoi) db.GiaoDichQuys.Add(g);
        else foreach (var ct in dsChiTiet) { ct.GiaoDichQuyId = g.Id; db.ChiTietGiaoDichQuys.Add(ct); }
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.LoaiCua(quy, p.Loai), soCt);
        var moTa = $"{tenPhieu} {quy.ToLower()} {soCt}: {g.SoTien:N0}đ, đối tượng {g.DoiTuong}, nhân viên {(laChi ? "chi" : "thu")} {nvThucHien.HoTen}";
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", KiemTraUtil.ChuanHoa(laMoi ? $"Thêm {moTa}" : $"Sửa {moTa} (trước: {cu})", 300));
        await db.SaveChangesAsync();
        return Json(new { id = g.Id, khoa = "q" + g.Id, thongBao = $"Đã lưu {tenPhieu} {soCt}." });
    }

    // Phiếu chi trả nợ NCC: chỉ sửa thông tin chung (số, ngày, người nhận, lý do, nhân viên chi); số tiền, mục chi, tài khoản
    // và phần trả cho từng phiếu nhập giữ nguyên — muốn đổi số tiền thì xóa rồi trả nợ lại ở Mua hàng › Trả nợ.
    private async Task<IActionResult> LuuThongTinTraNoAsync(GiaoDichQuy g, PhieuGui p, string soCt, string lyDo)
    {
        var idThucHien = p.NhanVienThucHienId ?? NhanVienId;
        if (idThucHien != NhanVienId && !User.IsInRole("QuanLy"))
            return BadRequest(new { thongBao = "Chỉ Quản lý được ghi nhân viên chi là người khác. Bạn chỉ ghi được chính mình." });
        var nv = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idThucHien);
        if (nv == null) return BadRequest(new { thongBao = "Nhân viên chi không tồn tại." });
        if (!nv.DangLamViec && g.NhanVienThucHienId != idThucHien) return BadRequest(new { thongBao = $"{nv.HoTen} đã ngừng làm việc, không ghi làm nhân viên chi." });
        var idsPhieu = await db.PhanBoTraNoNhaCungCaps.Where(x => x.GiaoDichQuyId == g.Id).Select(x => x.PhieuNhapHangId).ToListAsync();
        var ngayNoMoiNhat = idsPhieu.Count == 0 ? (DateTime?)null : await db.PhieuNhapHangs.Where(x => idsPhieu.Contains(x.Id)).MaxAsync(x => x.Ngay);
        if (ngayNoMoiNhat is DateTime nn && p.Ngay.Date < nn.Date) return BadRequest(new { thongBao = $"Ngày chi không được trước ngày của phiếu nhập được trả ({nn:dd/MM/yyyy})." });
        if (await db.GiaoDichQuys.AnyAsync(x => x.SoChungTu == soCt && x.Id != g.Id)) return BadRequest(new { thongBao = $"Số chứng từ {soCt} đã tồn tại." });
        // Địa chỉ: nhập theo tỉnh/xã thì chuẩn hóa; để trống thì giữ địa chỉ cũ (địa chỉ nhà cung cấp ghi lúc trả nợ).
        if (p.DiaChiMaTinh != null || p.DiaChiMaXa != null || !string.IsNullOrWhiteSpace(p.DiaChiDuongPho))
        {
            var (diaChi, loiDiaChi) = await DiaChiUtil.ChuanHoaAsync(db, p.DiaChiMaTinh, p.DiaChiMaXa, p.DiaChiDuongPho, false, g.MaXa);
            if (loiDiaChi != null) return BadRequest(new { thongBao = loiDiaChi });
            g.MaTinh = diaChi!.MaTinh; g.TenTinh = diaChi.TenTinh; g.MaXa = diaChi.MaXa; g.TenXa = diaChi.TenXa; g.DuongPho = diaChi.DuongPho; g.DiaChi = diaChi.DayDu;
        }
        var cu = $"{g.SoChungTu} {g.Ngay:dd/MM/yyyy}, người nhận {g.DoiTuong}, lý do \"{g.NoiDung}\"";
        g.Ngay = p.Ngay.Date + (g.Ngay.Date == p.Ngay.Date ? g.Ngay.TimeOfDay : p.Ngay.Date == DateTime.Today ? DateTime.Now.TimeOfDay : new TimeSpan(23, 59, 0));
        g.SoChungTu = soCt; g.NoiDung = lyDo; g.NhanVienThucHienId = nv.Id; g.CapNhatLuc = DateTime.Now;
        var nguoiNhan = KiemTraUtil.ChuanHoa(p.DoiTuong, 120);
        g.DoiTuong = nguoiNhan.Length == 0 ? g.DoiTuong : nguoiNhan;
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.LoaiCua(g.Quy, "Chi"), soCt);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", KiemTraUtil.ChuanHoa($"Sửa phiếu chi trả nợ NCC {soCt}: {g.SoTien:N0}đ, người nhận {g.DoiTuong} (trước: {cu})", 300));
        await db.SaveChangesAsync();
        return Json(new { id = g.Id, khoa = "q" + g.Id, thongBao = $"Đã lưu phiếu chi {soCt}." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var g = await db.GiaoDichQuys.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (g == null) return NotFound(new { thongBao = "Không tìm thấy phiếu cần xóa." });
        if (g.LoaiPhieu == Util.MuaHang.NhapHangUtil.LoaiPhieuChiMuaHang) return BadRequest(new { thongBao = "Phiếu chi này sinh từ phiếu nhập hàng. Hãy xóa tại Mua hàng › Nhập hàng." });
        var so = QuyTienUtil.SoChungTu(g);
        // Phiếu chi trả nợ NCC: bỏ phần đã trả cho từng phiếu nhập → nợ của các phiếu đó tăng lại.
        var phanBo = await db.PhanBoTraNoNhaCungCaps.Where(x => x.GiaoDichQuyId == id).ToListAsync();
        var traNo = "";
        if (phanBo.Count > 0)
        {
            var ids = phanBo.Select(x => x.PhieuNhapHangId).ToList();
            var soPhieu = await db.PhieuNhapHangs.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.SoPhieu);
            traNo = ", trả nợ " + string.Join(", ", phanBo.Select(x => $"{soPhieu.GetValueOrDefault(x.PhieuNhapHangId)} {Util.MuaHang.CongNoNhaCungCapUtil.Tien(x.SoTien)}"));
            db.PhanBoTraNoNhaCungCaps.RemoveRange(phanBo);
        }
        db.ChiTietGiaoDichQuys.RemoveRange(g.ChiTiets);
        db.GiaoDichQuys.Remove(g);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", KiemTraUtil.ChuanHoa($"Xóa phiếu {so} ({g.Quy.ToLower()}, {g.Ngay:dd/MM/yyyy}, {g.SoTien:N0}đ, đối tượng {g.DoiTuong}, lý do \"{g.NoiDung}\"{traNo})", 300));
        await db.SaveChangesAsync();
        return Json(new { thongBao = $"Đã xóa phiếu {so}." + (phanBo.Count > 0 ? " Nợ của các phiếu nhập liên quan đã được cộng lại." : "") });
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(string? quy, string? tab, DateTime? tuNgay, DateTime? denNgay, string? the)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var tenQuy = QuyTienUtil.TenQuy(quy);
        var tenNhaHang = await db.CauHinhNhaHangs.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Enkanomiya";
        var maQuy = QuyTienUtil.MaQuy(tenQuy);
        if (tab == "so-chi-tiet")
        {
            var s = await QuyTienUtil.LaySoChiTietAsync(db, tenQuy, tu, den, the);
            var tenTk = string.IsNullOrEmpty(the) ? "Tất cả" : the == "0" ? "Chưa gắn tài khoản"
                : int.TryParse(the, out var id) ? await db.TheNganHangs.Where(x => x.Id == id).Select(x => x.Ten).FirstOrDefaultAsync() ?? "Tất cả" : "Tất cả";
            return File(QuyTienUtil.XuatSo(s, tenQuy, tu, den, tenTk, tenNhaHang), LoaiXlsx, $"SoChiTiet{maQuy}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
        }
        var ds = await QuyTienUtil.LayPhieuAsync(db, tenQuy, tu, den);
        return File(QuyTienUtil.XuatPhieu(ds, tenQuy, tu, den, tenNhaHang), LoaiXlsx, $"ThuChi{maQuy}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }
}
