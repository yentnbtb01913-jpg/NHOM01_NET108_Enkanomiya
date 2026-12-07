using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.DoiTac;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.KhoHang;
using QuanLyNhaHangMVC.Util.MuaHang;

namespace QuanLyNhaHangMVC.Controllers;

// Mục 2 – Mua hàng (kiểu CUKCUK): tab Nhập hàng (Trả nợ làm ở đợt sau).
// Một phiếu nhập hàng = phiếu nhập kho tự sinh (cùng số NK...) + phiếu chi tự sinh khi Thanh toán ngay.
// Sửa phiếu nhập cập nhật luôn phiếu kho / phiếu chi; xóa phiếu nhập xóa luôn chúng. Chỉ Quản lý.
[Authorize(Roles = "QuanLy")]
public class MuaHangController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public async Task<IActionResult> Index()
    {
        await SoChungTuUtil.DamBaoAsync(db);
        await MucThuChiUtil.DamBaoChiMuaHangAsync(db);
        await TheNganHangUtil.DamBaoMacDinhAsync(db);
        await NhanVienUtil.GanMaThieuAsync(db);
        ViewBag.DanhMuc = await NhapHangUtil.LayDanhMucAsync(db, NhanVienId);
        ViewBag.NhomNcc = await db.NhomNhaCungCaps.AsNoTracking().OrderBy(x => x.Ten).Select(x => new { id = x.Id, ma = x.Ma, ten = x.Ten, ngung = x.NgungTheoDoi }).ToListAsync();
        ViewBag.MaGoiYNcc = await NhaCungCapUtil.MaTiepTheoAsync(db);
        return View();
    }

    private static (DateTime Tu, DateTime Den) KhoangNgay(DateTime? tuNgay, DateTime? denNgay)
    {
        var tu = (tuNgay ?? DateTime.Today).Date;
        var den = (denNgay ?? tu).Date;
        return den < tu ? (den, tu) : (tu, den);
    }

    [HttpGet]
    public async Task<IActionResult> DuLieu(DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        return Json(new { dong = await NhapHangUtil.LayPhieuAsync(db, tu, den) });
    }

    // Danh mục mới nhất (sau khi thêm nhà cung cấp, đổi danh mục ở tab khác...).
    [HttpGet]
    public async Task<IActionResult> DanhMuc() => Json(await NhapHangUtil.LayDanhMucAsync(db, NhanVienId));

    // Số phiếu nhập (NK...) và số phiếu chi / ủy nhiệm chi gợi ý theo Quy tắc đánh số.
    [HttpGet]
    public async Task<IActionResult> SoMoi(string? quy) => Json(new
    {
        soPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuNhapKho),
        soChi = await QuyTienUtil.SoChungTuTiepTheoAsync(db, QuyTienUtil.TenQuy(quy), "Chi")
    });

    // ===================== LƯU =====================
    public sealed class DongGui
    {
        public int NvlId { get; set; } public string? DonVi { get; set; } public int KhoId { get; set; }
        public decimal SoLuong { get; set; } public decimal DonGia { get; set; } public decimal ThanhTien { get; set; }
        public DateTime? HanSuDung { get; set; } public string? GhiChu { get; set; }
    }
    public sealed class PhieuChiGui { public string? So { get; set; } public string? NguoiNhan { get; set; } public string? LyDo { get; set; } }
    public sealed class PhieuGui
    {
        public int Id { get; set; } public DateTime Ngay { get; set; } public string? SoPhieu { get; set; } public int? NccId { get; set; }
        public string? NguoiGiao { get; set; } public string? DienGiai { get; set; } public int? NvMuaHangId { get; set; } public string? ThamChieu { get; set; }
        public string? HinhThuc { get; set; } public string? Quy { get; set; } public int? TheId { get; set; }
        public bool NhanKemHoaDon { get; set; } public string? KyHieuHoaDon { get; set; } public string? SoHoaDon { get; set; } public DateTime? NgayHoaDon { get; set; }
        public PhieuChiGui? PhieuChi { get; set; }
        public List<DongGui> Dong { get; set; } = [];
        public List<int> TepXoa { get; set; } = [];
    }

    private IActionResult Loi(string thongBao) => BadRequest(new { thongBao });

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<IActionResult> Luu([FromForm] string duLieu, [FromForm] List<IFormFile>? tep)
    {
        PhieuGui? p;
        try { p = JsonSerializer.Deserialize<PhieuGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return Loi("Dữ liệu phiếu nhập không hợp lệ.");
        tep ??= [];

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        PhieuNhapHang? phieu = null;
        if (p.Id > 0)
        {
            phieu = await db.PhieuNhapHangs.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == p.Id);
            if (phieu == null) return NotFound(new { thongBao = "Không tìm thấy phiếu nhập. Hãy bấm Lấy dữ liệu để tải lại." });
        }
        var laMoi = phieu == null;
        var daTra = laMoi ? 0 : await db.PhanBoTraNoNhaCungCaps.Where(x => x.PhieuNhapHangId == phieu!.Id).SumAsync(x => x.SoTien);

        // --- Chứng từ ---
        if (p.Ngay == default || p.Ngay.Date > DateTime.Today || p.Ngay.Year < 2000) return Loi("Ngày nhập không hợp lệ (không được ở tương lai).");
        var soPhieu = KiemTraUtil.ChuanHoa(p.SoPhieu, 30).ToUpperInvariant();
        if (soPhieu.Length == 0) return Loi("Số phiếu nhập là bắt buộc.");
        if (!Regex.IsMatch(soPhieu, @"^[A-Z0-9_./-]{1,20}$")) return Loi("Số phiếu nhập chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).");
        if (await db.PhieuNhapHangs.AnyAsync(x => x.SoPhieu == soPhieu && x.Id != p.Id)) return Loi($"Số phiếu nhập {soPhieu} đã tồn tại.");
        if (await db.PhieuKhos.AnyAsync(x => x.SoPhieu == soPhieu && x.Id != (phieu != null ? phieu.PhieuKhoId ?? 0 : 0))) return Loi($"Số phiếu {soPhieu} đã dùng cho một phiếu kho khác.");

        // --- Hình thức + nhà cung cấp ---
        var thanhToanNgay = p.HinhThuc == PhieuNhapHang.ThanhToanNgay;
        if (!thanhToanNgay && p.HinhThuc != PhieuNhapHang.GhiNo) return Loi("Hình thức thanh toán không hợp lệ.");
        NhaCungCap? ncc = null;
        if (p.NccId is int nccId)
        {
            ncc = await db.NhaCungCaps.AsNoTracking().FirstOrDefaultAsync(x => x.Id == nccId);
            if (ncc == null) return Loi("Nhà cung cấp không tồn tại.");
            if (ncc.NgungTheoDoi && phieu?.NhaCungCapId != nccId) return Loi($"Nhà cung cấp {ncc.Ma} - {ncc.Ten} đã ngừng theo dõi.");
        }
        if (!thanhToanNgay && ncc == null) return Loi("Phiếu chưa thanh toán (ghi nợ) cần chọn Nhà cung cấp.");
        if (daTra > 0)
        {
            if (thanhToanNgay) return Loi($"Phiếu đã trả nợ {CongNoNhaCungCapUtil.Tien(daTra)}, không đổi sang Thanh toán ngay được.");
            if (ncc?.Id != phieu!.NhaCungCapId) return Loi($"Phiếu đã trả nợ {CongNoNhaCungCapUtil.Tien(daTra)}, không đổi nhà cung cấp được.");
        }

        // --- Nhân viên mua hàng ---
        var idNvMua = p.NvMuaHangId ?? NhanVienId;
        var nvMua = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == idNvMua);
        if (nvMua == null) return Loi("Nhân viên mua hàng không tồn tại.");
        if (!nvMua.DangLamViec && phieu?.NhanVienMuaHangId != idNvMua) return Loi($"{nvMua.HoTen} đã ngừng làm việc.");

        // --- Hóa đơn ---
        var kyHieu = KiemTraUtil.ChuanHoa(p.KyHieuHoaDon, 20).ToUpperInvariant();
        var soHd = KiemTraUtil.ChuanHoa(p.SoHoaDon, 20);
        if (p.NhanKemHoaDon)
        {
            if (soHd.Length == 0) return Loi("Nhận kèm hóa đơn: Số hóa đơn là bắt buộc.");
            if (p.NgayHoaDon is not DateTime nhd || nhd.Date > DateTime.Today || nhd.Year < 2000) return Loi("Nhận kèm hóa đơn: Ngày hóa đơn không hợp lệ (không được ở tương lai).");
        }

        // --- Chi tiết ---
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var dsKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var nvlCu = phieu?.ChiTiets.Select(x => x.NguyenVatLieuId).ToHashSet() ?? [];
        var khoCu = phieu?.ChiTiets.Select(x => x.KhoId).ToHashSet() ?? [];
        if (p.Dong.Count == 0) return Loi("Phiếu nhập cần ít nhất một dòng hàng.");
        if (p.Dong.Count > 500) return Loi("Phiếu nhập tối đa 500 dòng.");
        var dsDong = new List<ChiTietPhieuNhapHang>();
        var dongKho = new List<ChiTietPhieuKho>();
        for (var i = 0; i < p.Dong.Count; i++)
        {
            var d = p.Dong[i];
            var so = $"Dòng {i + 1}";
            if (!dsNvl.TryGetValue(d.NvlId, out var nvl)) return Loi($"{so}: nguyên vật liệu không tồn tại.");
            if (nvl.NgungTheoDoi && !nvlCu.Contains(nvl.Id)) return Loi($"{so}: {nvl.Ten} đã ngừng theo dõi.");
            if (!dsKho.TryGetValue(d.KhoId, out var kho)) return Loi($"{so}: chọn kho nhập cho {nvl.Ten}.");
            if (kho.NgungTheoDoi && !khoCu.Contains(kho.Id)) return Loi($"{so}: kho {kho.Ten} đã ngừng theo dõi.");
            var donVi = KiemTraUtil.ChuanHoa(d.DonVi, 30);
            if (donVi.Length == 0) donVi = nvl.DonVi;
            if (d.SoLuong <= 0 || d.SoLuong > 1_000_000_000m) return Loi($"{so}: số lượng {nvl.Ten} phải lớn hơn 0.");
            if (d.DonGia < 0 || d.DonGia > 100_000_000_000m) return Loi($"{so}: đơn giá {nvl.Ten} không hợp lệ.");
            var thanhTien = Math.Round(d.ThanhTien, 0, MidpointRounding.AwayFromZero);
            // Thành tiền nhập tay (tính ngược đơn giá) được chấp nhận khi lệch tích SL × Đơn giá không quá phần làm tròn.
            if (thanhTien < 0 || Math.Abs(thanhTien - d.SoLuong * d.DonGia) > Math.Max(1m, d.SoLuong * 0.01m))
                return Loi($"{so}: thành tiền {nvl.Ten} không khớp số lượng × đơn giá.");
            decimal slChinh;
            try { slChinh = NguyenVatLieuUtil.VeDonViChinh(d.SoLuong, donVi, nvl.DonVi, chuyenDoi[nvl.Id]); }
            catch (ArgumentException ex) { return Loi($"{so}: {ex.Message}"); }
            if (slChinh <= 0) return Loi($"{so}: số lượng quy đổi về {nvl.DonVi} phải lớn hơn 0.");
            var hsd = d.HanSuDung?.Date;
            if (hsd is DateTime h && h < p.Ngay.Date) return Loi($"{so}: hạn sử dụng {nvl.Ten} không được trước ngày nhập.");
            dsDong.Add(new ChiTietPhieuNhapHang
            {
                NguyenVatLieuId = nvl.Id, DonVi = donVi, KhoId = kho.Id, SoLuong = d.SoLuong, DonGia = Math.Round(d.DonGia, 2),
                ThanhTien = thanhTien, HanSuDung = hsd, GhiChu = KiemTraUtil.ChuanHoa(d.GhiChu, 250) is { Length: > 0 } gc ? gc : null, ThuTu = i + 1
            });
            dongKho.Add(new ChiTietPhieuKho { NguyenVatLieuId = nvl.Id, KhoId = kho.Id, SoLuong = slChinh, DonGia = Math.Round(thanhTien / slChinh, 2) });
        }
        var tong = dsDong.Sum(x => x.ThanhTien);
        if (tong > 100_000_000_000m) return Loi("Tổng tiền phiếu nhập quá lớn.");
        if (thanhToanNgay && tong <= 0) return Loi("Thanh toán ngay cần tổng tiền lớn hơn 0.");
        if (daTra > tong) return Loi($"Phiếu đã trả nợ {CongNoNhaCungCapUtil.Tien(daTra)} nên tổng tiền không được nhỏ hơn số đã trả.");

        // --- Phiếu chi (thanh toán ngay) ---
        var quy = QuyTienUtil.TenQuy(p.Quy == "TienGui" || p.Quy == QuyTienUtil.TienGui ? "TienGui" : "TienMat");
        GiaoDichQuy? chiCu = phieu?.GiaoDichQuyId is int gid ? await db.GiaoDichQuys.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == gid) : null;
        string soChi = "", nguoiNhan = "", lyDoChi = "";
        if (thanhToanNgay)
        {
            soChi = KiemTraUtil.ChuanHoa(p.PhieuChi?.So, 20).ToUpperInvariant();
            if (soChi.Length == 0) return Loi($"Số {(quy == QuyTienUtil.TienGui ? "ủy nhiệm chi" : "phiếu chi")} là bắt buộc.");
            if (!Regex.IsMatch(soChi, @"^[A-Z0-9_./-]{1,20}$")) return Loi("Số phiếu chi chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).");
            if (SoChungTuUtil.TienToDanhRieng.Any(t => soChi.StartsWith(t) && soChi.Length > t.Length && char.IsDigit(soChi[t.Length])))
                return Loi("Số phiếu chi dùng tiền tố dành cho chứng từ hệ thống tự sinh (PTK, PCK, NTTK, HD).");
            if (await db.GiaoDichQuys.AnyAsync(x => x.SoChungTu == soChi && x.Id != (chiCu != null ? chiCu.Id : 0))) return Loi($"Số chứng từ {soChi} đã tồn tại ở Quỹ tiền.");
            nguoiNhan = KiemTraUtil.ChuanHoa(p.PhieuChi?.NguoiNhan, 120);
            lyDoChi = KiemTraUtil.ChuanHoa(p.PhieuChi?.LyDo, 250);
            if (lyDoChi.Length == 0) return Loi("Lý do chi là bắt buộc.");
            if (quy == QuyTienUtil.TienGui
                && (p.TheId is not int theId || !await db.TheNganHangs.AnyAsync(x => x.Id == theId && x.Loai == TheNganHang.LoaiQr && (x.DangDung || x.Id == (chiCu != null ? chiCu.TheNganHangId ?? 0 : 0)))))
                return Loi("Chi bằng tiền gửi cần chọn tài khoản ngân hàng (khai báo tại Danh mục › Chức năng nhân viên › Thu ngân).");
        }

        // --- Tồn kho khi sửa (không làm âm tồn phần đã xuất dùng) ---
        PhieuKho? pk = phieu?.PhieuKhoId is int pkId ? await db.PhieuKhos.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == pkId) : null;
        if (pk != null)
        {
            var loiTon = await NhapHangUtil.KiemTraTonKhiGiamAsync(db, NhapHangUtil.GomTheoKho(pk.ChiTiets), NhapHangUtil.GomTheoKho(dongKho));
            if (loiTon != null) return Loi(loiTon);
        }

        // --- Tài liệu đính kèm ---
        var tepCu = laMoi ? [] : await db.TepPhieuNhapHangs.Where(x => x.PhieuNhapHangId == phieu!.Id).ToListAsync();
        var tepBo = tepCu.Where(x => p.TepXoa.Contains(x.Id)).ToList();
        if (tepCu.Count - tepBo.Count + tep.Count > NhapHangUtil.SoTepToiDa) return Loi($"Tối đa {NhapHangUtil.SoTepToiDa} tài liệu đính kèm cho một phiếu.");
        var tepMoi = new List<TepPhieuNhapHang>();
        try
        {
            foreach (var f in tep)
            {
                var (tenLuu, kichThuoc) = await NhapHangUtil.LuuTepAsync(f, moiTruong.ContentRootPath);
                tepMoi.Add(new TepPhieuNhapHang { TenGoc = KiemTraUtil.ChuanHoa(Path.GetFileName(f.FileName), 200), DuongDan = tenLuu, KichThuoc = kichThuoc });
            }
        }
        catch (ArgumentException ex)
        {
            foreach (var t in tepMoi) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan);
            return Loi(ex.Message);
        }

        // ===================== GHI =====================
        var moTaCu = laMoi ? "" : $" (trước: {phieu!.Ngay:dd/MM/yyyy}, {CongNoNhaCungCapUtil.Tien(phieu.TongTien)}, {phieu.HinhThuc})";
        var ngay = p.Ngay.Date + (!laMoi && phieu!.Ngay.Date == p.Ngay.Date ? phieu.Ngay.TimeOfDay : p.Ngay.Date == DateTime.Today ? DateTime.Now.TimeOfDay : new TimeSpan(23, 59, 0));
        // Dòng con: phiếu mới gắn vào phiếu trước khi Add; phiếu cũ thêm qua DbSet kèm khóa ngoại.
        if (phieu == null) phieu = new PhieuNhapHang { NhanVienId = NhanVienId, TaoLuc = DateTime.Now, ChiTiets = dsDong };
        else { db.ChiTietPhieuNhapHangs.RemoveRange(phieu.ChiTiets); phieu.ChiTiets = []; phieu.CapNhatLuc = DateTime.Now; }
        string? R(string s) => s.Length == 0 ? null : s;
        phieu.SoPhieu = soPhieu; phieu.Ngay = ngay; phieu.NhaCungCapId = ncc?.Id; phieu.HinhThuc = thanhToanNgay ? PhieuNhapHang.ThanhToanNgay : PhieuNhapHang.GhiNo;
        phieu.Quy = thanhToanNgay ? quy : null; phieu.TheNganHangId = thanhToanNgay && quy == QuyTienUtil.TienGui ? p.TheId : null;
        phieu.DienGiai = R(KiemTraUtil.ChuanHoa(p.DienGiai, 500)); phieu.NguoiGiao = R(KiemTraUtil.ChuanHoa(p.NguoiGiao, 100));
        phieu.ThamChieu = R(KiemTraUtil.ChuanHoa(p.ThamChieu, 100)); phieu.NhanVienMuaHangId = nvMua.Id;
        phieu.NhanKemHoaDon = p.NhanKemHoaDon; phieu.KyHieuHoaDon = p.NhanKemHoaDon ? R(kyHieu) : null;
        phieu.SoHoaDon = p.NhanKemHoaDon ? R(soHd) : null; phieu.NgayHoaDon = p.NhanKemHoaDon ? p.NgayHoaDon?.Date : null;
        phieu.TongTien = tong;
        if (laMoi) db.PhieuNhapHangs.Add(phieu);
        else foreach (var d in dsDong) { d.PhieuNhapHangId = phieu.Id; db.ChiTietPhieuNhapHangs.Add(d); }
        await db.SaveChangesAsync();

        // Phiếu nhập kho tự sinh: cùng số phiếu, số lượng theo ĐVT chính, kho theo từng dòng.
        var pkMoi = pk == null;
        if (pk == null) pk = new PhieuKho { Loai = "Nhập", Nguon = NhapHangUtil.NguonMuaHang, NhanVienId = NhanVienId, ChiTiets = dongKho };
        else { db.ChiTietPhieuKhos.RemoveRange(pk.ChiTiets); pk.ChiTiets = []; }
        pk.SoPhieu = soPhieu; pk.Ngay = ngay; pk.NguonId = phieu.Id; pk.LyDo = "Mua hàng"; pk.NhaCungCapId = ncc?.Id;
        pk.GhiChu = KiemTraUtil.ChuanHoa(phieu.DienGiai ?? $"Nhập hàng theo phiếu {soPhieu}" + (ncc != null ? $" của {ncc.Ten}" : ""), 500);
        if (pkMoi) db.PhieuKhos.Add(pk);
        else foreach (var d in dongKho) { d.PhieuKhoId = pk.Id; db.ChiTietPhieuKhos.Add(d); }
        await db.SaveChangesAsync();
        phieu.PhieuKhoId = pk.Id;

        // Phiếu chi tự sinh (Thanh toán ngay); đổi sang Chưa thanh toán thì xóa phiếu chi cũ.
        string? daXoaChi = null;
        if (thanhToanNgay)
        {
            var mucId = await MucThuChiUtil.DamBaoChiMuaHangAsync(db);
            var tenMuc = (await db.MucThuChis.AsNoTracking().FirstAsync(x => x.Id == mucId)).Ten;
            if (chiCu != null && chiCu.Quy != quy) { phieu.GiaoDichQuyId = null; db.ChiTietGiaoDichQuys.RemoveRange(chiCu.ChiTiets); db.GiaoDichQuys.Remove(chiCu); daXoaChi = chiCu.SoChungTu; chiCu = null; }
            var g = chiCu ?? new GiaoDichQuy { NguoiLapId = NhanVienId, Loai = "Chi" };
            if (chiCu != null) { db.ChiTietGiaoDichQuys.RemoveRange(g.ChiTiets); g.ChiTiets = []; }
            g.Quy = quy; g.Ngay = ngay; g.SoChungTu = soChi; g.DoiTuong = R(nguoiNhan.Length > 0 ? nguoiNhan : ncc?.Ten ?? ""); g.NoiDung = lyDoChi;
            g.TheNganHangId = quy == QuyTienUtil.TienGui ? p.TheId : null; g.CapNhatLuc = DateTime.Now; g.LoaiPhieu = NhapHangUtil.LoaiPhieuChiMuaHang;
            g.NhanVienThucHienId = NhanVienId; g.DiaChi = ncc?.DiaChi;
            g.SoTien = tong;
            var ct = new ChiTietGiaoDichQuy { DienGiai = KiemTraUtil.ChuanHoa(lyDoChi, 250), SoTien = tong, MucThuChi = tenMuc, MucThuChiId = mucId };
            if (g.Id == 0) { g.ChiTiets = [ct]; db.GiaoDichQuys.Add(g); }
            else { ct.GiaoDichQuyId = g.Id; db.ChiTietGiaoDichQuys.Add(ct); }
            await db.SaveChangesAsync();
            phieu.GiaoDichQuyId = g.Id;
            await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.LoaiCua(quy, "Chi"), soChi);
        }
        else if (chiCu != null)
        {
            daXoaChi = chiCu.SoChungTu;
            phieu.GiaoDichQuyId = null;
            db.ChiTietGiaoDichQuys.RemoveRange(chiCu.ChiTiets);
            db.GiaoDichQuys.Remove(chiCu);
        }
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuNhapKho, soPhieu);

        // Tài liệu đính kèm
        foreach (var t in tepBo) db.TepPhieuNhapHangs.Remove(t);
        foreach (var t in tepMoi) { t.PhieuNhapHangId = phieu.Id; db.TepPhieuNhapHangs.Add(t); }

        var moTa = $"phiếu nhập hàng {soPhieu}: {CongNoNhaCungCapUtil.Tien(tong)}, {phieu.HinhThuc.ToLower()}" + (ncc != null ? $", nhà cung cấp {ncc.Ma} - {ncc.Ten}" : "")
            + (thanhToanNgay ? $", phiếu chi {soChi}" : "") + (daXoaChi != null && !thanhToanNgay ? $", xóa phiếu chi {daXoaChi}" : "");
        KhoUtil.GhiNhatKy(db, NhanVienId, "MuaHang", KiemTraUtil.ChuanHoa(laMoi ? $"Thêm {moTa}" : $"Sửa {moTa}{moTaCu}", 300));
        try
        {
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        catch
        {
            foreach (var t in tepMoi) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan);
            throw;
        }
        foreach (var t in tepBo) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan);
        return Json(new { id = phieu.Id, thongBao = $"Đã lưu phiếu nhập hàng {soPhieu}" + (thanhToanNgay ? $" và phiếu chi {soChi}." : ".") });
    }

    // ===================== XÓA =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var phieu = await db.PhieuNhapHangs.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (phieu == null) return NotFound(new { thongBao = "Không tìm thấy phiếu nhập cần xóa." });
        var daTra = await db.PhanBoTraNoNhaCungCaps.Where(x => x.PhieuNhapHangId == id).SumAsync(x => x.SoTien);
        if (daTra > 0) return Loi($"Phiếu {phieu.SoPhieu} đã trả nợ {CongNoNhaCungCapUtil.Tien(daTra)}, không xóa được. Hãy xóa phiếu trả nợ trước.");
        var pk = phieu.PhieuKhoId is int pkId ? await db.PhieuKhos.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == pkId) : null;
        if (pk != null)
        {
            var loiTon = await NhapHangUtil.KiemTraTonKhiGiamAsync(db, NhapHangUtil.GomTheoKho(pk.ChiTiets), []);
            if (loiTon != null) return Loi(loiTon.Replace("Không giảm được số lượng nhập", "Không xóa được phiếu nhập"));
            db.ChiTietPhieuKhos.RemoveRange(pk.ChiTiets);
            db.PhieuKhos.Remove(pk);
        }
        var chi = phieu.GiaoDichQuyId is int gid ? await db.GiaoDichQuys.Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == gid) : null;
        if (chi != null) { db.ChiTietGiaoDichQuys.RemoveRange(chi.ChiTiets); db.GiaoDichQuys.Remove(chi); }
        var dsTep = await db.TepPhieuNhapHangs.Where(x => x.PhieuNhapHangId == id).ToListAsync();
        db.TepPhieuNhapHangs.RemoveRange(dsTep);
        db.ChiTietPhieuNhapHangs.RemoveRange(phieu.ChiTiets);
        db.PhieuNhapHangs.Remove(phieu);
        KhoUtil.GhiNhatKy(db, NhanVienId, "MuaHang", KiemTraUtil.ChuanHoa($"Xóa phiếu nhập hàng {phieu.SoPhieu} ({phieu.Ngay:dd/MM/yyyy}, {CongNoNhaCungCapUtil.Tien(phieu.TongTien)})"
            + (pk != null ? $", phiếu nhập kho {pk.SoPhieu}" : "") + (chi != null ? $", phiếu chi {chi.SoChungTu}" : "") + (dsTep.Count > 0 ? $", {dsTep.Count} tài liệu" : ""), 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        foreach (var t in dsTep) NhapHangUtil.XoaTep(moiTruong.ContentRootPath, t.DuongDan);
        return Json(new { thongBao = $"Đã xóa phiếu nhập hàng {phieu.SoPhieu}" + (chi != null ? $" và phiếu chi {chi.SoChungTu}." : ".") });
    }

    // ===================== TRẢ NỢ =====================
    // Thẻ Trả nợ: nhà cung cấp đang nợ → popup chọn phiếu nhập trả → phiếu chi tiền (loại Trả nợ NCC) → Cất.
    public async Task<IActionResult> TraNo()
    {
        await SoChungTuUtil.DamBaoAsync(db);
        await MucThuChiUtil.DamBaoChiMuaHangAsync(db);
        await TheNganHangUtil.DamBaoMacDinhAsync(db);
        await NhanVienUtil.GanMaThieuAsync(db);
        ViewBag.DanhMuc = await NhapHangUtil.LayDanhMucAsync(db, NhanVienId);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> DuLieuTraNo() => Json(new
    {
        dong = (await CongNoNhaCungCapUtil.LayNhaCungCapDangNoAsync(db))
            .Select(x => new { id = x.NhaCungCapId, ma = x.Ma, ten = x.Ten, conNo = x.ConNo, soPhieu = x.SoPhieuConNo })
    });

    // Phiếu nhập còn nợ của một nhà cung cấp, có ngày ≤ ngày trả (phiếu cũ trước).
    [HttpGet]
    public async Task<IActionResult> PhieuNo(int nccId, DateTime? ngay)
    {
        var den = (ngay ?? DateTime.Today).Date;
        var ds = (await CongNoNhaCungCapUtil.LayPhieuNoAsync(db, nccId)).Where(x => x.Ngay.Date <= den);
        return Json(new { dong = ds.Select(x => new { id = x.PhieuNhapHangId, so = x.SoPhieu, ngay = x.Ngay, phaiTra = x.TongTien, chuaTra = x.ConNo }) });
    }

    public sealed class DongTraNoGui { public int PhieuId { get; set; } public decimal SoTien { get; set; } }
    public sealed class TraNoGui
    {
        public int NccId { get; set; } public string? Quy { get; set; } public int? TheId { get; set; } public DateTime Ngay { get; set; }
        public string? SoChi { get; set; } public string? NguoiNhan { get; set; } public string? LyDo { get; set; } public int? NhanVienChiId { get; set; }
        public List<DongTraNoGui> PhanBo { get; set; } = [];
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuTraNo([FromForm] string duLieu)
    {
        TraNoGui? p;
        try { p = JsonSerializer.Deserialize<TraNoGui>(duLieu ?? "", new JsonSerializerOptions { PropertyNameCaseInsensitive = true }); }
        catch (JsonException) { p = null; }
        if (p == null) return Loi("Dữ liệu trả nợ không hợp lệ.");
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var ncc = await db.NhaCungCaps.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.NccId);
        if (ncc == null) return Loi("Nhà cung cấp không tồn tại.");
        if (p.Ngay == default || p.Ngay.Date > DateTime.Today || p.Ngay.Year < 2000) return Loi("Ngày trả tiền không hợp lệ (không được ở tương lai).");
        var quy = QuyTienUtil.TenQuy(p.Quy == "TienGui" || p.Quy == QuyTienUtil.TienGui ? "TienGui" : "TienMat");
        var tenPhieu = quy == QuyTienUtil.TienGui ? "ủy nhiệm chi" : "phiếu chi";

        // Phần trả từng phiếu: đúng nhà cung cấp, phiếu ghi nợ có ngày ≤ ngày trả, không vượt số còn nợ lúc cất.
        var dong = p.PhanBo.Where(x => x.SoTien != 0).ToList();
        if (dong.Count == 0) return Loi("Chọn ít nhất một phiếu nhập và nhập số trả.");
        if (dong.Select(x => x.PhieuId).Distinct().Count() != dong.Count) return Loi("Một phiếu nhập bị chọn trả hai lần.");
        var phieuNo = (await CongNoNhaCungCapUtil.LayPhieuNoAsync(db, ncc.Id)).ToDictionary(x => x.PhieuNhapHangId);
        foreach (var d in dong)
        {
            if (!phieuNo.TryGetValue(d.PhieuId, out var pn)) return Loi("Có phiếu nhập không còn nợ hoặc không thuộc nhà cung cấp này. Hãy bấm Lấy dữ liệu để tải lại.");
            if (pn.Ngay.Date > p.Ngay.Date) return Loi($"Phiếu {pn.SoPhieu} lập ngày {pn.Ngay:dd/MM/yyyy}, sau ngày trả tiền.");
            if (d.SoTien < 0 || d.SoTien != Math.Round(d.SoTien)) return Loi($"Số trả phiếu {pn.SoPhieu} phải là số nguyên lớn hơn 0.");
            if (d.SoTien > pn.ConNo) return Loi($"Số trả phiếu {pn.SoPhieu} ({CongNoNhaCungCapUtil.Tien(d.SoTien)}) vượt số chưa trả {CongNoNhaCungCapUtil.Tien(pn.ConNo)}. Hãy bấm Lấy dữ liệu để tải lại.");
        }
        var tong = dong.Sum(x => x.SoTien);

        // Phiếu chi
        var soChi = KiemTraUtil.ChuanHoa(p.SoChi, 20).ToUpperInvariant();
        if (soChi.Length == 0) return Loi($"Số {tenPhieu} là bắt buộc.");
        if (!Regex.IsMatch(soChi, @"^[A-Z0-9_./-]{1,20}$")) return Loi("Số phiếu chi chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).");
        if (SoChungTuUtil.TienToDanhRieng.Any(t => soChi.StartsWith(t) && soChi.Length > t.Length && char.IsDigit(soChi[t.Length])))
            return Loi("Số phiếu chi dùng tiền tố dành cho chứng từ hệ thống tự sinh (PTK, PCK, NTTK, HD).");
        if (await db.GiaoDichQuys.AnyAsync(x => x.SoChungTu == soChi)) return Loi($"Số chứng từ {soChi} đã tồn tại ở Quỹ tiền.");
        var lyDo = KiemTraUtil.ChuanHoa(p.LyDo, 250);
        if (lyDo.Length == 0) return Loi("Lý do chi là bắt buộc.");
        var nguoiNhan = KiemTraUtil.ChuanHoa(p.NguoiNhan, 120);
        var nv = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == (p.NhanVienChiId ?? NhanVienId));
        if (nv == null) return Loi("Nhân viên chi không tồn tại.");
        if (!nv.DangLamViec) return Loi($"{nv.HoTen} đã ngừng làm việc, không ghi làm nhân viên chi.");
        if (quy == QuyTienUtil.TienGui
            && (p.TheId is not int theId || !await db.TheNganHangs.AnyAsync(x => x.Id == theId && x.Loai == TheNganHang.LoaiQr && x.DangDung)))
            return Loi("Trả bằng tiền gửi cần chọn tài khoản ngân hàng (khai báo tại Danh mục › Chức năng nhân viên › Thu ngân).");

        var mucId = await MucThuChiUtil.DamBaoChiMuaHangAsync(db);
        var tenMuc = (await db.MucThuChis.AsNoTracking().FirstAsync(x => x.Id == mucId)).Ten;
        var ngay = p.Ngay.Date + (p.Ngay.Date == DateTime.Today ? DateTime.Now.TimeOfDay : new TimeSpan(23, 59, 0));
        var g = new GiaoDichQuy
        {
            Loai = "Chi", Quy = quy, Ngay = ngay, SoChungTu = soChi, DoiTuong = nguoiNhan.Length > 0 ? nguoiNhan : ncc.Ten, NoiDung = lyDo,
            TheNganHangId = quy == QuyTienUtil.TienGui ? p.TheId : null, LoaiPhieu = CongNoNhaCungCapUtil.LoaiPhieuTraNo,
            NguoiLapId = NhanVienId, NhanVienThucHienId = nv.Id, DiaChi = ncc.DiaChi, CapNhatLuc = DateTime.Now, SoTien = tong,
            ChiTiets = [new ChiTietGiaoDichQuy { DienGiai = lyDo, SoTien = tong, MucThuChi = tenMuc, MucThuChiId = mucId }]
        };
        db.GiaoDichQuys.Add(g);
        await db.SaveChangesAsync();
        foreach (var d in dong) db.PhanBoTraNoNhaCungCaps.Add(new PhanBoTraNoNhaCungCap { GiaoDichQuyId = g.Id, PhieuNhapHangId = d.PhieuId, SoTien = d.SoTien });
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.LoaiCua(quy, "Chi"), soChi);
        KhoUtil.GhiNhatKy(db, NhanVienId, "MuaHang", KiemTraUtil.ChuanHoa($"Trả nợ {ncc.Ma} - {ncc.Ten}: {tenPhieu} {soChi} {CongNoNhaCungCapUtil.Tien(tong)} cho "
            + string.Join(", ", dong.Select(d => $"{phieuNo[d.PhieuId].SoPhieu} {CongNoNhaCungCapUtil.Tien(d.SoTien)}")), 300));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return Json(new { id = g.Id, thongBao = $"Đã lưu {tenPhieu} {soChi} trả nợ {ncc.Ten}: {CongNoNhaCungCapUtil.Tien(tong)}." });
    }

    // ===================== TÀI LIỆU, IN, XUẤT KHẨU =====================
    [HttpGet]
    public async Task<IActionResult> Tep(int id)
    {
        var t = await db.TepPhieuNhapHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();
        var duongDan = Path.Combine(NhapHangUtil.ThuMucTep(moiTruong.ContentRootPath), Path.GetFileName(t.DuongDan));
        if (!System.IO.File.Exists(duongDan)) return NotFound();
        Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(t.TenGoc)}";
        return PhysicalFile(duongDan, NhapHangUtil.LoaiNoiDung(t.DuongDan));
    }

    [HttpGet]
    public async Task<IActionResult> In(int id)
    {
        var phieu = await db.PhieuNhapHangs.AsNoTracking().Include(x => x.ChiTiets).FirstOrDefaultAsync(x => x.Id == id);
        if (phieu == null) return NotFound();
        phieu.NhaCungCap = phieu.NhaCungCapId is int nccId ? await db.NhaCungCaps.AsNoTracking().FirstOrDefaultAsync(x => x.Id == nccId) : null;
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        foreach (var c in phieu.ChiTiets) c.NguyenVatLieu = dsNvl[c.NguyenVatLieuId];
        ViewBag.Kho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        ViewBag.NhanVien = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        ViewBag.NhaHang = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        return View(phieu);
    }

    [HttpGet]
    public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, den) = KhoangNgay(tuNgay, denNgay);
        var ds = await db.PhieuNhapHangs.AsNoTracking().Include(x => x.ChiTiets)
            .Where(x => x.Ngay >= tu && x.Ngay < den.AddDays(1)).OrderBy(x => x.Ngay).ThenBy(x => x.Id).ToListAsync();
        var dsNcc = await db.NhaCungCaps.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        foreach (var x in ds)
        {
            x.NhaCungCap = x.NhaCungCapId is int n ? dsNcc.GetValueOrDefault(n) : null;
            foreach (var c in x.ChiTiets) c.NguyenVatLieu = dsNvl[c.NguyenVatLieuId];
        }
        var kho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var tep = ExcelUtil.TaoNhieuBang(
        [
            ("Phiếu nhập hàng", ["Ngày nhập", "Số phiếu nhập", "Mã NCC", "Nhà cung cấp", "Hình thức", "Tổng tiền thanh toán", "Diễn giải"],
                ds.Select(x => new[] { x.Ngay.ToString("dd/MM/yyyy"), x.SoPhieu, x.NhaCungCap?.Ma ?? "", x.NhaCungCap?.Ten ?? "", x.HinhThuc, x.TongTien.ToString("0"), x.DienGiai ?? "" })),
            ("Chi tiết", ["Số phiếu nhập", "Mã NVL", "Tên NVL", "Kho", "ĐVT", "Số lượng", "Đơn giá", "Thành tiền", "Hạn sử dụng", "Ghi chú"],
                ds.SelectMany(x => x.ChiTiets.OrderBy(c => c.ThuTu).Select(c => new[]
                {
                    x.SoPhieu, c.NguyenVatLieu.Ma, c.NguyenVatLieu.Ten, kho.GetValueOrDefault(c.KhoId, ""), c.DonVi, c.SoLuong.ToString("0.###"),
                    c.DonGia.ToString("0.##"), c.ThanhTien.ToString("0"), c.HanSuDung?.ToString("dd/MM/yyyy") ?? "", c.GhiChu ?? ""
                })))
        ]);
        return File(tep, LoaiXlsx, $"NhapHang_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
    }
}
