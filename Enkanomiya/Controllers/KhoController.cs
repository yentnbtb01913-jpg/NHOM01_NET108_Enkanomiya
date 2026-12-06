using System.Data;
using System.Globalization;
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

// Mục 3 – Kho (kiểu CUKCUK): một trang, các mục con là thẻ (Nhập kho · Xuất kho · Chuyển kho · Kiểm kê kho · Tổng hợp tồn kho ·
// Tổng hợp xuất kho bán hàng); mỗi thẻ tự tải dữ liệu khi bấm. Phiếu xuất kho (Xuất kho bán hàng – có "Chọn món đã bán",
// Hủy nguyên vật liệu) và phiếu chuyển kho lập ở đây; phiếu nhập kho đến từ Mua hàng / Số dư ban đầu / hủy hóa đơn (chỉ xem). Chỉ Quản lý.
[Authorize(Roles = "QuanLy")]
public class KhoController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public static readonly string[] CacThe = ["nhap", "xuat", "chuyen", "kiem-ke", "ton-kho", "xuat-ban-hang"];

    public async Task<IActionResult> Index(string? the)
    {
        await SoChungTuUtil.DamBaoAsync(db);
        await NhanVienUtil.GanMaThieuAsync(db);
        ViewBag.The = the is "xuat" or "chuyen" or "kiem-ke" or "ton-kho" ? the : "nhap";
        ViewBag.DanhMuc = await PhieuKhoUtil.LayDanhMucAsync(db, NhanVienId);
        return View();
    }

    private static (DateTime Tu, DateTime Den) KhoangNgay(DateTime? tuNgay, DateTime? denNgay)
    {
        var tu = (tuNgay ?? DateTime.Today).Date;
        var den = (denNgay ?? tu).Date;
        return den < tu ? (den, tu) : (tu, den);
    }

    private IActionResult Loi(string thongBao) => BadRequest(new { thongBao });

    [HttpGet]
    public async Task<IActionResult> DuLieu(string? the, DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        if ((den - tu).TotalDays > 366) return Loi("Chỉ xem tối đa 366 ngày mỗi lần.");
        return Json(new { dong = await PhieuKhoUtil.LayPhieuAsync(db, the is "xuat" or "chuyen" ? the : "nhap", tu, den) });
    }

    [HttpGet]
    public async Task<IActionResult> DanhMuc() => Json(await PhieuKhoUtil.LayDanhMucAsync(db, NhanVienId));

    // Số phiếu gợi ý theo Quy tắc đánh số: XK... (phiếu xuất kho) hoặc CK... (phiếu chuyển kho).
    [HttpGet]
    public async Task<IActionResult> SoMoi(string? loai) => Json(new
    {
        soPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, loai == PhieuKhoUtil.Chuyen ? SoChungTuUtil.PhieuChuyenKho : SoChungTuUtil.PhieuXuatKho)
    });

    // ===================== CHỌN MÓN ĐÃ BÁN =====================
    // Bước 1: các món đã bán (hóa đơn đã thanh toán, chưa xuất kho) gom theo ngày + món.
    [HttpGet]
    public async Task<IActionResult> MonDaBan(DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        if ((den - tu).TotalDays > 366) return Loi("Chỉ lấy tối đa 366 ngày mỗi lần.");
        var dong = await XuatKhoBanHangUtil.LayDongChuaXuatAsync(db, tu, den);
        var idsMon = dong.Select(d => d.MonAnId).Distinct().ToList();
        var mon = await db.MonAns.AsNoTracking().Where(x => idsMon.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var ds = dong.GroupBy(x => (Ngay: x.NgayBan.Date, x.MonAnId))
            .Select(g => new
            {
                khoa = $"{g.Key.Ngay:yyyy-MM-dd}|{g.Key.MonAnId}", ngay = g.Key.Ngay, monId = g.Key.MonAnId,
                ten = mon.GetValueOrDefault(g.Key.MonAnId)?.Ten ?? "", donVi = mon.GetValueOrDefault(g.Key.MonAnId)?.DonVi ?? "",
                soLuong = g.Sum(x => x.SoLuong), soHoaDon = g.Select(x => x.HoaDonId).Distinct().Count()
            }).OrderBy(x => x.ngay).ThenBy(x => x.ten).ToList();
        return Json(new { dong = ds });
    }

    public sealed class TinhNvlGui { public DateTime TuNgay { get; set; } public DateTime DenNgay { get; set; } public List<string> Khoa { get; set; } = []; }

    // Bước 2: tính nguyên vật liệu theo định lượng × số lượng các món đã chọn; trả kèm các dòng món để đánh dấu đã xuất khi cất.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TinhNvl([FromForm] string duLieu)
    {
        TinhNvlGui? g;
        try { g = JsonSerializer.Deserialize<TinhNvlGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { g = null; }
        if (g == null || g.Khoa.Count == 0) return Loi("Hãy chọn ít nhất một món đã bán.");
        var (tu, den) = KhoangNgay(g.TuNgay, g.DenNgay);
        var khoa = g.Khoa.ToHashSet();
        var dong = (await XuatKhoBanHangUtil.LayDongChuaXuatAsync(db, tu, den))
            .Where(x => khoa.Contains($"{x.NgayBan.Date:yyyy-MM-dd}|{x.MonAnId}")).ToList();
        var nvlTheoDong = await XuatKhoBanHangUtil.TinhNvlTheoDongAsync(db, dong.Select(x => (x.ChiTietDonId, x.MonAnId, (decimal)x.SoLuong)));
        var tong = nvlTheoDong.Values.SelectMany(x => x).GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.Sum(y => y.Value));
        var idsNvl = tong.Keys.ToList();
        var nvl = await db.NguyenVatLieux.AsNoTracking().Where(x => idsNvl.Contains(x.Id)).ToListAsync();
        return Json(new
        {
            dong = nvl.OrderBy(x => x.Ma).Select(x => new { nvlId = x.Id, ma = x.Ma, ten = x.Ten, donVi = x.DonVi, soLuong = Math.Round(tong[x.Id], 6) }),
            chiTietDonIds = dong.Where(x => nvlTheoDong.ContainsKey(x.ChiTietDonId)).Select(x => x.ChiTietDonId),
            soMonKhongDinhLuong = dong.Where(x => !nvlTheoDong.ContainsKey(x.ChiTietDonId)).Select(x => x.MonAnId).Distinct().Count()
        });
    }

    // ===================== LƯU PHIẾU XUẤT / CHUYỂN KHO =====================
    public sealed class DongGui
    {
        public int NvlId { get; set; } public int? KhoId { get; set; } public int? KhoNhapId { get; set; } public string? DonVi { get; set; }
        public decimal SoLuong { get; set; } public DateTime? HanSuDung { get; set; } public string? GhiChu { get; set; }
    }
    public sealed class PhieuGui
    {
        public int Id { get; set; } public string? Loai { get; set; } public string? LoaiChungTu { get; set; } public string? LyDo { get; set; }
        public DateTime Ngay { get; set; } public string? SoPhieu { get; set; }
        public string? DoiTuongLoai { get; set; } public int? DoiTuongId { get; set; } public string? DoiTuong { get; set; } public string? DiaChi { get; set; }
        public string? DienGiai { get; set; } public string? ThamChieu { get; set; } public int? NguoiVanChuyenId { get; set; }
        public List<DongGui> Dong { get; set; } = [];
        public List<int> ChiTietDonIds { get; set; } = [];
        public List<int> TepXoa { get; set; } = [];
        public bool DongYThieuTon { get; set; }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<IActionResult> Luu([FromForm] string duLieu, [FromForm] List<IFormFile>? tep)
    {
        PhieuGui? p;
        try { p = JsonSerializer.Deserialize<PhieuGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return Loi("Dữ liệu phiếu không hợp lệ.");
        tep ??= [];
        var laChuyen = p.Loai == PhieuKhoUtil.Chuyen;
        if (!laChuyen && p.Loai != PhieuKhoUtil.Xuat) return Loi("Loại phiếu không hợp lệ.");
        var tenPhieu = laChuyen ? "phiếu chuyển kho" : "phiếu xuất kho";

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        PhieuKho? phieu = null;
        if (p.Id > 0)
        {
            phieu = await db.PhieuKhos.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == p.Id);
            if (phieu == null) return NotFound(new { thongBao = $"Không tìm thấy {tenPhieu}. Hãy bấm Lấy dữ liệu để tải lại." });
            if (phieu.Loai != p.Loai) return Loi("Không đổi được loại phiếu.");
            if (!PhieuKhoUtil.CoTheSua(phieu)) return Loi($"Phiếu {phieu.SoPhieu} chỉ xem ở đây; sửa tại {PhieuKhoUtil.NoiSua(phieu)}.");
        }
        var laMoi = phieu == null;

        // --- Chứng từ ---
        if (p.Ngay == default || p.Ngay > DateTime.Now.AddMinutes(5) || p.Ngay.Year < 2000) return Loi($"Ngày {(laChuyen ? "chuyển" : "xuất")} không hợp lệ (không được ở tương lai).");
        var soPhieu = KiemTraUtil.ChuanHoa(p.SoPhieu, 50).ToUpperInvariant();
        if (soPhieu.Length == 0) return Loi($"Số {tenPhieu} là bắt buộc.");
        // Phiếu cũ (số dài kiểu XK2026...) giữ nguyên số được; số mới theo định dạng chung.
        if (soPhieu != phieu?.SoPhieu && !Regex.IsMatch(soPhieu, @"^[A-Z0-9_./-]{1,20}$")) return Loi("Số phiếu chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).");
        if (await db.PhieuKhos.AnyAsync(x => x.SoPhieu == soPhieu && x.Id != p.Id)) return Loi($"Số phiếu {soPhieu} đã tồn tại.");
        if (await db.PhieuNhapHangs.AnyAsync(x => x.SoPhieu == soPhieu)) return Loi($"Số phiếu {soPhieu} đã dùng cho một phiếu nhập hàng.");

        // --- Loại chứng từ / lý do ---
        string? loaiCt = null, lyDo = null;
        if (!laChuyen)
        {
            loaiCt = PhieuKhoUtil.LoaiXuatChonDuoc.FirstOrDefault(x => x == p.LoaiChungTu);
            if (loaiCt == null) return Loi("Chọn loại phiếu xuất: Xuất kho bán hàng hoặc Hủy nguyên vật liệu.");
            if (!laMoi && phieu!.LoaiChungTu != loaiCt && phieu.Nguon == PhieuKhoUtil.NguonBanHangTuDong) return Loi("Phiếu xuất kho bán hàng tự động không đổi loại được.");
            if (loaiCt == PhieuKhoUtil.HuyNguyenVatLieu)
            {
                lyDo = PhieuKhoUtil.LyDoHuy.FirstOrDefault(x => x == p.LyDo);
                if (lyDo == null) return Loi("Hủy nguyên vật liệu: chọn lý do hủy.");
            }
        }
        else lyDo = PhieuKhoUtil.ChuyenKho;

        // --- Đối tượng nhận (phiếu xuất) / người vận chuyển (chuyển kho) ---
        string? dtLoai = null, dtTen = null, dtDiaChi = KiemTraUtil.ChuanHoa(p.DiaChi, 255);
        int? dtId = null;
        if (!laChuyen && p.DoiTuongId is int doiId && p.DoiTuongLoai is { Length: > 0 } dl)
        {
            var timDt = dl switch
            {
                PhieuKhoUtil.DtNhanVien => await db.NhanViens.AsNoTracking().Where(x => x.Id == doiId).Select(x => new { Ten = x.HoTen, x.DiaChi }).FirstOrDefaultAsync(),
                PhieuKhoUtil.DtNhaCungCap => await db.NhaCungCaps.AsNoTracking().Where(x => x.Id == doiId).Select(x => new { x.Ten, x.DiaChi }).FirstOrDefaultAsync(),
                PhieuKhoUtil.DtKhachHang => await db.KhachHangs.AsNoTracking().Where(x => x.Id == doiId).Select(x => new { x.Ten, x.DiaChi }).FirstOrDefaultAsync(),
                _ => null
            };
            dtTen = timDt?.Ten;
            var diaChiGoc = timDt?.DiaChi;
            if (dtTen == null) return Loi("Đối tượng nhận không tồn tại. Hãy chọn lại trong danh sách.");
            dtLoai = dl; dtId = doiId;
            if (dtDiaChi.Length == 0) dtDiaChi = diaChiGoc ?? "";
        }
        else if (!laChuyen && KiemTraUtil.ChuanHoa(p.DoiTuong, 200) is { Length: > 0 } tuDo) dtTen = tuDo;
        int? nguoiVanChuyen = null;
        if (laChuyen && p.NguoiVanChuyenId is int vcId)
        {
            var vc = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == vcId);
            if (vc == null) return Loi("Người vận chuyển không tồn tại.");
            if (!vc.DangLamViec && phieu?.NguoiVanChuyenId != vcId) return Loi($"{vc.HoTen} đã ngừng làm việc.");
            nguoiVanChuyen = vc.Id;
        }

        // --- Chi tiết ---
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var dsKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var nvlCu = phieu?.ChiTiets.Select(x => x.NguyenVatLieuId).ToHashSet() ?? [];
        var khoCu = phieu?.ChiTiets.SelectMany(x => new[] { x.KhoId, x.KhoNhapId }).Where(x => x != null).Select(x => x!.Value).ToHashSet() ?? [];
        if (p.Dong.Count == 0) return Loi($"{(laChuyen ? "Phiếu chuyển kho" : "Phiếu xuất kho")} cần ít nhất một dòng nguyên vật liệu.");
        if (p.Dong.Count > 500) return Loi("Phiếu tối đa 500 dòng.");
        var dsDong = new List<ChiTietPhieuKho>();
        for (var i = 0; i < p.Dong.Count; i++)
        {
            var d = p.Dong[i];
            var so = $"Dòng {i + 1}";
            if (!dsNvl.TryGetValue(d.NvlId, out var nvl)) return Loi($"{so}: nguyên vật liệu không tồn tại.");
            if (nvl.NgungTheoDoi && !nvlCu.Contains(nvl.Id)) return Loi($"{so}: {nvl.Ten} đã ngừng theo dõi.");
            if (d.KhoId is not int khoId || !dsKho.TryGetValue(khoId, out var kho)) return Loi($"{so}: chọn {(laChuyen ? "kho xuất" : "kho")} cho {nvl.Ten}.");
            if (kho.NgungTheoDoi && !khoCu.Contains(kho.Id)) return Loi($"{so}: kho {kho.Ten} đã ngừng theo dõi.");
            Kho? khoNhap = null;
            if (laChuyen)
            {
                if (d.KhoNhapId is not int kn || !dsKho.TryGetValue(kn, out khoNhap)) return Loi($"{so}: chọn kho nhập cho {nvl.Ten}.");
                if (khoNhap.NgungTheoDoi && !khoCu.Contains(khoNhap.Id)) return Loi($"{so}: kho {khoNhap.Ten} đã ngừng theo dõi.");
                if (khoNhap.Id == kho.Id) return Loi($"{so}: kho nhập phải khác kho xuất ({kho.Ten}).");
            }
            var donVi = KiemTraUtil.ChuanHoa(d.DonVi, 30);
            if (donVi.Length == 0) donVi = nvl.DonVi;
            if (d.SoLuong <= 0 || d.SoLuong > 1_000_000_000m) return Loi($"{so}: số lượng {nvl.Ten} phải lớn hơn 0.");
            decimal slChinh;
            try { slChinh = NguyenVatLieuUtil.VeDonViChinh(d.SoLuong, donVi, nvl.DonVi, chuyenDoi[nvl.Id]); }
            catch (ArgumentException ex) { return Loi($"{so}: {ex.Message}"); }
            if (slChinh <= 0) return Loi($"{so}: số lượng quy đổi về {nvl.DonVi} phải lớn hơn 0.");
            dsDong.Add(new ChiTietPhieuKho
            {
                NguyenVatLieuId = nvl.Id, KhoId = kho.Id, KhoNhapId = khoNhap?.Id, DonViNhap = donVi, SoLuongNhap = d.SoLuong, SoLuong = Math.Round(slChinh, 6),
                HanSuDung = laChuyen ? d.HanSuDung?.Date : null, GhiChu = KiemTraUtil.ChuanHoa(d.GhiChu, 250) is { Length: > 0 } gc ? gc : null, ThuTu = i + 1
            });
        }
        // Đơn giá xuất = bình quân gia quyền tính đến thời điểm phiếu (theo ĐVT chính).
        var gia = await PhieuKhoUtil.GiaXuatBinhQuanAsync(db, dsDong.Select(x => x.NguyenVatLieuId), p.Ngay);
        foreach (var d in dsDong) d.DonGia = gia.GetValueOrDefault(d.NguyenVatLieuId);

        // --- Tồn kho: thiếu tồn ở kho xuất tại thời điểm phiếu (hỏi Có/Không nếu bật cảnh báo) ---
        var canXuat = dsDong.GroupBy(x => (x.NguyenVatLieuId, x.KhoId!.Value)).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var thieu = await PhieuKhoUtil.KiemTraThieuTonAsync(db, canXuat, p.Ngay, phieu?.Id);
        if (thieu.Count > 0 && !p.DongYThieuTon && await ThietLapUtil.BatAsync(db, XuatKhoBanHangUtil.CanhBaoQuaTon))
            return Json(new { xacNhan = true, thongBao = PhieuKhoUtil.CauThieuTon(thieu, laChuyen ? "chuyển kho" : "xuất kho") });
        // Sửa phiếu chuyển kho: phần đã chuyển đến kho nhập mà đã dùng thì không giảm / đổi được (tồn kho nhập không được âm).
        if (laChuyen && phieu != null)
        {
            var loiTon = await KiemTraGiamKhoNhapAsync(phieu, dsDong);
            if (loiTon != null) return Loi(loiTon);
        }

        // --- Món đã bán gắn với phiếu xuất kho bán hàng (từ "Chọn món đã bán") ---
        var dongMon = new List<ChiTietDon>();
        var ghiNhanCu = new Dictionary<int, XuatKhoHoaDon>();
        var hoaDonCuaDon = new Dictionary<int, int>();
        if (!laChuyen && loaiCt == PhieuKhoUtil.XuatKhoBanHang && p.ChiTietDonIds.Count > 0)
        {
            var ids = p.ChiTietDonIds.Distinct().ToList();
            dongMon = await db.ChiTietDons.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync();
            if (dongMon.Count != ids.Count) return Loi("Có món đã bán không còn tồn tại. Hãy bấm Chọn món đã bán để lấy lại.");
            var idsDon = dongMon.Select(x => x.DonHangId).Distinct().ToList();
            hoaDonCuaDon = await db.HoaDons.AsNoTracking().Where(x => idsDon.Contains(x.DonHangId) && x.TrangThai == "Đã thanh toán")
                .ToDictionaryAsync(x => x.DonHangId, x => x.Id);
            if (dongMon.Any(x => !hoaDonCuaDon.ContainsKey(x.DonHangId))) return Loi("Có món thuộc hóa đơn chưa thanh toán hoặc đã hủy. Hãy bấm Chọn món đã bán để lấy lại.");
            ghiNhanCu = await db.XuatKhoHoaDons.Where(x => ids.Contains(x.ChiTietDonId)).ToDictionaryAsync(x => x.ChiTietDonId);
            var daXuat = ghiNhanCu.Values.Where(x => x.PhieuKhoId != null && x.PhieuKhoId != phieu?.Id).Select(x => x.PhieuKhoId!.Value).Distinct().ToList();
            if (daXuat.Count > 0)
            {
                var soDaXuat = await db.PhieuKhos.AsNoTracking().Where(x => daXuat.Contains(x.Id)).Select(x => x.SoPhieu).ToListAsync();
                return Loi($"Có món đã được xuất kho ở phiếu {string.Join(", ", soDaXuat.Take(3))}. Hãy bấm Chọn món đã bán để lấy lại.");
            }
        }

        // --- Tài liệu đính kèm ---
        var tepCu = laMoi ? [] : await db.TepPhieuKhos.Where(x => x.PhieuKhoId == phieu!.Id).ToListAsync();
        var tepBo = tepCu.Where(x => p.TepXoa.Contains(x.Id)).ToList();
        if (tepCu.Count - tepBo.Count + tep.Count > NhapHangUtil.SoTepToiDa) return Loi($"Tối đa {NhapHangUtil.SoTepToiDa} tài liệu đính kèm cho một phiếu.");
        var tepMoi = new List<TepPhieuKho>();
        try
        {
            foreach (var f in tep)
            {
                var (tenLuu, kichThuoc) = await NhapHangUtil.LuuTepAsync(f, moiTruong.ContentRootPath, PhieuKhoUtil.ThuMucTep);
                tepMoi.Add(new TepPhieuKho { TenGoc = KiemTraUtil.ChuanHoa(Path.GetFileName(f.FileName), 200), DuongDan = tenLuu, KichThuoc = kichThuoc });
            }
        }
        catch (ArgumentException ex)
        {
            foreach (var t in tepMoi) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
            return Loi(ex.Message);
        }

        // ===================== GHI =====================
        string? R(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
        if (phieu == null) phieu = new PhieuKho { Loai = p.Loai!, Nguon = PhieuKhoUtil.NguonKho, NhanVienId = NhanVienId, ChiTiets = dsDong };
        else { db.ChiTietPhieuKhos.RemoveRange(phieu.ChiTiets); phieu.ChiTiets = []; phieu.CapNhatLuc = DateTime.Now; }
        phieu.SoPhieu = soPhieu; phieu.Ngay = p.Ngay; phieu.LoaiChungTu = laChuyen ? PhieuKhoUtil.ChuyenKho : loaiCt; phieu.LyDo = lyDo;
        phieu.DoiTuongLoai = dtLoai; phieu.DoiTuongId = dtId; phieu.DoiTuong = R(dtTen); phieu.DiaChi = laChuyen ? null : R(dtDiaChi);
        phieu.ThamChieu = R(KiemTraUtil.ChuanHoa(p.ThamChieu, 100)); phieu.NguoiVanChuyenId = nguoiVanChuyen;
        phieu.GhiChu = KiemTraUtil.ChuanHoa(p.DienGiai, 500);
        if (laMoi) db.PhieuKhos.Add(phieu);
        else foreach (var d in dsDong) { d.PhieuKhoId = phieu.Id; db.ChiTietPhieuKhos.Add(d); }
        await db.SaveChangesAsync();
        await SoChungTuUtil.GhiNhanDaDungAsync(db, laChuyen ? SoChungTuUtil.PhieuChuyenKho : SoChungTuUtil.PhieuXuatKho, soPhieu);

        if (!laMoi && loaiCt != PhieuKhoUtil.XuatKhoBanHang)
            foreach (var g in await db.XuatKhoHoaDons.Where(x => x.PhieuKhoId == phieu.Id).ToListAsync()) g.PhieuKhoId = null;
        foreach (var m in dongMon)
        {
            if (ghiNhanCu.TryGetValue(m.Id, out var gn)) { gn.PhieuKhoId = phieu.Id; gn.SoLuongMon = m.SoLuongTinhTien; gn.Luc = DateTime.Now; }
            else db.XuatKhoHoaDons.Add(new XuatKhoHoaDon { HoaDonId = hoaDonCuaDon[m.DonHangId], ChiTietDonId = m.Id, PhieuKhoId = phieu.Id, SoLuongMon = m.SoLuongTinhTien, Luc = DateTime.Now });
        }
        foreach (var t in tepBo) db.TepPhieuKhos.Remove(t);
        foreach (var t in tepMoi) { t.PhieuKhoId = phieu.Id; db.TepPhieuKhos.Add(t); }

        var tong = Math.Round(dsDong.Sum(x => x.SoLuong * x.DonGia), 0);
        var moTa = $"{tenPhieu} {soPhieu}" + (laChuyen ? "" : $" ({loaiCt}{(lyDo != null ? " - " + lyDo : "")})") + $": {dsDong.Count} dòng, {CongNoNhaCungCapUtil.Tien(tong)}"
            + (dongMon.Count > 0 ? $", {dongMon.Select(x => x.DonHangId).Distinct().Count()} hóa đơn" : "") + (thieu.Count > 0 ? ", vượt tồn đã xác nhận" : "");
        KhoUtil.GhiNhatKy(db, NhanVienId, laChuyen ? "ChuyenKho" : "XuatKho", KiemTraUtil.ChuanHoa(laMoi ? $"Thêm {moTa}" : $"Sửa {moTa}", 300));
        try
        {
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        catch
        {
            foreach (var t in tepMoi) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
            throw;
        }
        foreach (var t in tepBo) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
        return Json(new { id = phieu.Id, thongBao = $"Đã lưu {tenPhieu} {soPhieu}." });
    }

    // Phiếu chuyển kho bị sửa giảm / xóa: tồn ở kho nhập (sau khi bỏ phần chuyển đến) không được âm.
    private async Task<string?> KiemTraGiamKhoNhapAsync(PhieuKho phieu, List<ChiTietPhieuKho> dongMoi)
    {
        var cu = phieu.ChiTiets.Where(x => x.KhoNhapId != null).GroupBy(x => (x.NguyenVatLieuId, x.KhoNhapId!.Value)).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var moi = dongMoi.Where(x => x.KhoNhapId != null).GroupBy(x => (x.NguyenVatLieuId, x.KhoNhapId!.Value)).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var giam = cu.Keys.Where(k => moi.GetValueOrDefault(k) < cu[k]).ToList();
        if (giam.Count == 0) return null;
        var ton = await KhoUtil.LayTonTheoKhoAsync(db);
        var ten = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ten, x.DonVi));
        var tenKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        // Tồn mới ở kho nhập = tồn hiện tại - phần cũ chuyển đến + phần mới; cộng lại phần cũ đã trừ ở cùng kho nếu kho đó cũng là kho xuất của phiếu.
        var am = giam.Select(k =>
        {
            var traLaiXuat = phieu.ChiTiets.Where(x => x.NguyenVatLieuId == k.Item1 && x.KhoId == k.Item2).Sum(x => x.SoLuong)
                - dongMoi.Where(x => x.NguyenVatLieuId == k.Item1 && x.KhoId == k.Item2).Sum(x => x.SoLuong);
            return (k, tonMoi: ton.GetValueOrDefault(k) - cu[k] + moi.GetValueOrDefault(k) + traLaiXuat);
        }).Where(x => x.tonMoi < 0)
            .Select(x => $"{ten.GetValueOrDefault(x.k.Item1).Ten} ở {tenKho.GetValueOrDefault(x.k.Item2, "kho")} (tồn sẽ là {PhieuKhoUtil.So(x.tonMoi)} {ten.GetValueOrDefault(x.k.Item1).DonVi})").ToList();
        return am.Count == 0 ? null : "Không giảm được số lượng đã chuyển vì hàng đã chuyển đến kho nhập và đã được dùng: " + string.Join(", ", am.Take(5)) + (am.Count > 5 ? "…" : "") + ".";
    }

    // ===================== XÓA =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var phieu = await db.PhieuKhos.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (phieu == null) return NotFound(new { thongBao = "Không tìm thấy phiếu cần xóa." });
        if (!PhieuKhoUtil.CoTheXoa(phieu)) return Loi($"Phiếu {phieu.SoPhieu} không xóa ở đây; xóa tại {PhieuKhoUtil.NoiSua(phieu)}.");
        // Phiếu nhập thủ công cũ: hàng đã xuất dùng thì không xóa được (tồn kho không được âm).
        if (phieu.Loai == PhieuKhoUtil.Nhap)
        {
            var loiTon = await NhapHangUtil.KiemTraTonKhiGiamAsync(db, NhapHangUtil.GomTheoKho(phieu.ChiTiets), []);
            if (loiTon != null) return Loi(loiTon.Replace("Không giảm được số lượng nhập", $"Không xóa được phiếu nhập kho {phieu.SoPhieu}"));
        }
        if (phieu.Loai == PhieuKhoUtil.Chuyen)
        {
            var loiTon = await KiemTraGiamKhoNhapAsync(phieu, []);
            if (loiTon != null) return Loi(loiTon.Replace("Không giảm được số lượng đã chuyển", $"Không xóa được phiếu chuyển kho {phieu.SoPhieu}"));
        }
        // Món đã bán của phiếu xuất kho bán hàng trở lại "chưa xuất" (chọn lại được ở Chọn món đã bán).
        var ghiNhan = await db.XuatKhoHoaDons.Where(x => x.PhieuKhoId == phieu.Id).ToListAsync();
        foreach (var g in ghiNhan) g.PhieuKhoId = null;
        var dsTep = await db.TepPhieuKhos.Where(x => x.PhieuKhoId == phieu.Id).ToListAsync();
        db.TepPhieuKhos.RemoveRange(dsTep);
        db.ChiTietPhieuKhos.RemoveRange(phieu.ChiTiets);
        db.PhieuKhos.Remove(phieu);
        var tenPhieu = phieu.Nguon == PhieuKhoUtil.NguonKiemKe
            ? (phieu.Loai == PhieuKhoUtil.Nhap ? "phiếu nhập kiểm kê" : "phiếu xuất kiểm kê")
            : phieu.Loai switch { PhieuKhoUtil.Chuyen => "phiếu chuyển kho", PhieuKhoUtil.Nhap => "phiếu nhập kho", _ => "phiếu xuất kho" };
        KhoUtil.GhiNhatKy(db, NhanVienId, phieu.Loai == PhieuKhoUtil.Chuyen ? "ChuyenKho" : phieu.Loai == PhieuKhoUtil.Nhap ? "NhapKho" : "XuatKho", KiemTraUtil.ChuanHoa(
            $"Xóa {tenPhieu} {phieu.SoPhieu} ({phieu.Ngay:dd/MM/yyyy}, {phieu.ChiTiets.Count} dòng)" + (ghiNhan.Count > 0 ? $", trả {ghiNhan.Select(x => x.HoaDonId).Distinct().Count()} hóa đơn về chưa xuất kho" : ""), 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        foreach (var t in dsTep) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan, PhieuKhoUtil.ThuMucTep);
        var sauKiemKe = "";
        if (phieu.Nguon == PhieuKhoUtil.NguonKiemKe && phieu.NguonId is int idKk)
        {
            var kk = await db.KiemKeKhos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idKk);
            var conPhieu = await db.PhieuKhos.AsNoTracking().Where(x => x.Nguon == PhieuKhoUtil.NguonKiemKe && x.NguonId == idKk).Select(x => x.SoPhieu).ToListAsync();
            if (kk != null) sauKiemKe = conPhieu.Count == 0
                ? $" Biên bản kiểm kê {kk.SoPhieu} đã về \"Chưa xử lý\": vào Kiểm kê kho để sửa lại rồi bấm Xử lý."
                : $" Biên bản kiểm kê {kk.SoPhieu} còn phiếu {string.Join(", ", conPhieu)}, xóa tiếp rồi mới sửa được.";
        }
        return Json(new { thongBao = $"Đã xóa {tenPhieu} {phieu.SoPhieu}.{sauKiemKe}" });
    }

    // ===================== TÀI LIỆU, IN, XUẤT KHẨU, NHẬP KHẨU =====================
    [HttpGet]
    public async Task<IActionResult> Tep(int id)
    {
        var t = await db.TepPhieuKhos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();
        var duongDan = Path.Combine(NhapHangUtil.ThuMucTep(moiTruong.ContentRootPath, PhieuKhoUtil.ThuMucTep), Path.GetFileName(t.DuongDan));
        if (!System.IO.File.Exists(duongDan)) return NotFound();
        Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(t.TenGoc)}";
        return PhysicalFile(duongDan, NhapHangUtil.LoaiNoiDung(t.DuongDan));
    }

    [HttpGet]
    public async Task<IActionResult> In(int id)
    {
        var phieu = await db.PhieuKhos.AsNoTracking().Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (phieu == null) return NotFound();
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        foreach (var c in phieu.ChiTiets) c.NguyenVatLieu = dsNvl[c.NguyenVatLieuId];
        var nhapHang = phieu.Nguon == NhapHangUtil.NguonMuaHang && phieu.NguonId is int nid ? await db.PhieuNhapHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == nid) : null;
        ViewBag.LoaiChungTu = PhieuKhoUtil.TenLoaiChungTu(phieu, nhapHang?.HinhThuc, nhapHang?.Quy);
        ViewBag.Kho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        ViewBag.NhanVien = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        ViewBag.NhaCungCap = phieu.NhaCungCapId is int n ? await db.NhaCungCaps.AsNoTracking().FirstOrDefaultAsync(x => x.Id == n) : null;
        ViewBag.NhaHang = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        return View(phieu);
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(string? the, DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        the = the is "xuat" or "chuyen" ? the : "nhap";
        var ds = (await PhieuKhoUtil.LayPhieuAsync(db, the, tu, den)).Select(x => JsonSerializer.SerializeToElement(x)).ToList();
        string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.ValueKind switch
        {
            JsonValueKind.Number => v.GetDecimal().ToString("0.###", CultureInfo.InvariantCulture),
            JsonValueKind.Null => "", JsonValueKind.String => v.GetString() ?? "", _ => v.ToString()
        } : "";
        string Ngay(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String && DateTime.TryParse(v.GetString(), out var d) ? d.ToString("dd/MM/yyyy") : "";
        var tenThe = the switch { "xuat" => "Xuất kho", "chuyen" => "Chuyển kho", _ => "Nhập kho" };
        string[] tieuDe = the == "chuyen" ? ["Ngày chuyển", "Số phiếu", "Người vận chuyển", "Tổng tiền", "Diễn giải"]
            : ["Ngày", the == "xuat" ? "Số phiếu xuất" : "Số phiếu nhập", "Tổng tiền", "Diễn giải", the == "xuat" ? "Đối tượng nhận" : "Đối tượng", "Loại chứng từ"];
        var bangPhieu = ds.Select(e => the == "chuyen"
            ? new[] { Ngay(e, "ngay"), S(e, "so"), S(e, "nguoiVanChuyen"), S(e, "tongTien"), S(e, "dienGiai") }
            : new[] { Ngay(e, "ngay"), S(e, "so"), S(e, "tongTien"), S(e, "dienGiai"), S(e, "doiTuong"), S(e, "loaiChungTu") });
        string[] tieuDeCt = the == "chuyen" ? ["Số phiếu", "Mã NVL", "Nguyên vật liệu", "Xuất tại kho", "Nhập tại kho", "ĐVT", "Số lượng", "Đơn giá", "Thành tiền", "Hạn sử dụng", "Ghi chú"]
            : ["Số phiếu", "Mã NVL", "Nguyên vật liệu", "Kho", "ĐVT", "Số lượng", "Đơn giá", the == "xuat" ? "Giá trị xuất" : "Giá trị nhập", "Hạn sử dụng", "Ghi chú"];
        var bangCt = ds.SelectMany(e => e.GetProperty("chiTiet").EnumerateArray().Select(c => the == "chuyen"
            ? new[] { S(e, "so"), S(c, "ma"), S(c, "ten"), S(c, "kho"), S(c, "khoNhap"), S(c, "donVi"), S(c, "soLuong"), S(c, "donGia"), S(c, "thanhTien"), Ngay(c, "hanSuDung"), S(c, "ghiChu") }
            : new[] { S(e, "so"), S(c, "ma"), S(c, "ten"), S(c, "kho"), S(c, "donVi"), S(c, "soLuong"), S(c, "donGia"), S(c, "thanhTien"), Ngay(c, "hanSuDung"), S(c, "ghiChu") }));
        var tepXlsx = ExcelUtil.TaoNhieuBang([(tenThe, tieuDe, bangPhieu), ("Chi tiết", tieuDeCt, bangCt)]);
        var tenTep = the switch { "xuat" => "XuatKho", "chuyen" => "ChuyenKho", _ => "NhapKho" };
        return File(tepXlsx, LoaiXlsx, $"{tenTep}_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }

    // File mẫu nhập khẩu chi tiết phiếu (loai = Xuất | Chuyển).
    [HttpGet]
    public async Task<IActionResult> MauNhapKhau(string? loai)
    {
        var chuyen = loai == PhieuKhoUtil.Chuyen;
        return File(await ExcelPhieuKhoUtil.TaoMauAsync(db, chuyen), LoaiXlsx, chuyen ? "MauNhapKhau_PhieuChuyenKho.xlsx" : "MauNhapKhau_PhieuXuatKho.xlsx");
    }

    // Đọc file nhập khẩu thành các dòng cho lưới popup (đối chiếu mã NVL, kho, ĐVT); chưa lưu gì.
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> NhapKhau(IFormFile? tepExcel, string? loai)
    {
        var chuyen = loai == PhieuKhoUtil.Chuyen;
        SoExcel so;
        try { so = await DocExcelUtil.DocAsync(tepExcel, 2000); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or IOException) { return Loi(ex.Message); }
        var (dsDoc, loi) = ExcelPhieuKhoUtil.Doc(so, chuyen);
        var nvl = await db.NguyenVatLieux.AsNoTracking().ToListAsync();
        var theoMa = nvl.GroupBy(x => x.Ma.Trim().ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var kho = await db.Khos.AsNoTracking().Where(x => !x.NgungTheoDoi).ToListAsync();
        int? TimKho(string? ten) => ten == null ? null : kho.FirstOrDefault(k => string.Equals(k.Ten.Trim(), ten.Trim(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(k.Ma.Trim(), ten.Trim(), StringComparison.OrdinalIgnoreCase))?.Id;
        var khoNgamDinh = await KhoUtil.LayKhoNgamDinhAsync(db, nvl.Select(x => x.Id));
        var dong = new List<object>();
        foreach (var d in dsDoc)
        {
            if (!theoMa.TryGetValue(d.Ma.Trim().ToUpperInvariant(), out var n)) { loi.Add($"Dòng {d.Dong}: không có nguyên vật liệu mã \"{d.Ma}\"."); continue; }
            if (n.NgungTheoDoi) { loi.Add($"Dòng {d.Dong}: {n.Ten} đã ngừng theo dõi."); continue; }
            var donVi = d.DonVi ?? n.DonVi;
            if (!string.Equals(donVi, n.DonVi, StringComparison.OrdinalIgnoreCase) && !chuyenDoi[n.Id].Any(x => string.Equals(x.DonVi, donVi, StringComparison.OrdinalIgnoreCase)))
            { loi.Add($"Dòng {d.Dong}: đơn vị \"{donVi}\" chưa khai báo cho {n.Ten}."); continue; }
            var khoId = TimKho(d.Kho);
            if (d.Kho != null && khoId == null) { loi.Add($"Dòng {d.Dong}: không có kho \"{d.Kho}\"."); continue; }
            khoId ??= chuyen ? null : khoNgamDinh.GetValueOrDefault(n.Id);
            if (khoId == null) { loi.Add($"Dòng {d.Dong}: chọn {(chuyen ? "kho xuất" : "kho")} cho {n.Ma}."); continue; }
            int? khoNhapId = null;
            if (chuyen)
            {
                khoNhapId = TimKho(d.KhoNhap);
                if (khoNhapId == null) { loi.Add($"Dòng {d.Dong}: chọn kho nhập hợp lệ cho {n.Ma}."); continue; }
                if (khoNhapId == khoId) { loi.Add($"Dòng {d.Dong}: kho nhập phải khác kho xuất."); continue; }
            }
            dong.Add(new { nvlId = n.Id, khoId, khoNhapId, donVi, soLuong = d.SoLuong, hanSuDung = d.HanSuDung, ghiChu = d.GhiChu ?? "" });
        }
        return Json(new { dong, loi = loi.Take(20), soLoi = loi.Count });
    }
}
