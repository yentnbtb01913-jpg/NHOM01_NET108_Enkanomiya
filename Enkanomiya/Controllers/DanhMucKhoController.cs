using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục đơn giản dùng chung một màn hình: Nhóm nguyên vật liệu, Đơn vị tính, Nhóm khách hàng, Nhóm nhà cung cấp.
// Kho (11/12): danh sách kho chỉ còn ở Thiết lập hệ thống › Kho; Lưu/Xóa kho vẫn dùng controller này rồi quay về thẻ Kho.
[Authorize(Roles = "QuanLy")]
public class DanhMucKhoController(NhaHangDbContext db) : CoSoController
{
    public sealed record CauHinhDanhMuc(string Loai, string TieuDe, string DonVi, bool CoMa, string TienToMa, string Action, string GiaiThich,
        string CotDem = "Số nguyên vật liệu", string DoiTuongDem = "nguyên vật liệu", string NhomMenu = "Nguyên vật liệu");
    public sealed record DongDanhMuc(int Id, string Ma, string Ten, string? GhiChu, bool NgungTheoDoi, int SoNguyenVatLieu, bool MacDinh = false);

    // Lưới kho nằm ở Thiết lập hệ thống › Kho: lưu/xóa kho xong luôn quay về thẻ đó.
    public const string VeThietLap = "thiet-lap";
    private IActionResult VeLai(CauHinhDanhMuc ch, string? veTrang, int? chon = null)
    {
        if (ch.Loai == "kho")
            return RedirectToAction("Index", "ThietLapHeThong", chon is int c ? (object)new { tab = "kho", chon = c } : new { tab = "kho" });
        return chon is int c2 ? RedirectToAction(ch.Action, new { chon = c2 }) : RedirectToAction(ch.Action);
    }

    public static readonly IReadOnlyDictionary<string, CauHinhDanhMuc> CacLoai = new Dictionary<string, CauHinhDanhMuc>
    {
        ["kho"] = new("kho", "Kho", "kho", true, "KHO", nameof(Kho),
            "Nơi cất nguyên vật liệu: Kho tổng, Kho bếp, Kho bar... Mỗi nguyên vật liệu chọn một kho ngầm định để phiếu nhập/xuất tự điền đúng kho."),
        ["nhom"] = new("nhom", "Nhóm nguyên vật liệu", "nhóm", true, "NHOM", nameof(NhomNguyenVatLieu),
            "Gom nguyên vật liệu theo nhóm (Đồ ăn, Rau củ, Gia vị...) để lọc và xem báo cáo kho dễ hơn."),
        ["don-vi"] = new("don-vi", "Đơn vị tính", "đơn vị", false, "", nameof(DonViTinh),
            "Đơn vị dùng cho nguyên vật liệu: ĐVT chính (nên là đơn vị nhỏ nhất, ví dụ Gram) và đơn vị chuyển đổi (Kg, Thùng...)."),
        ["nhom-kh"] = new("nhom-kh", "Nhóm khách hàng", "nhóm khách hàng", true, "NKH", nameof(NhomKhachHang),
            "Phân loại khách hàng (Khách VIP, Khách quen, Khách đoàn...). Nhóm mã VIP là nhóm Khách VIP: Thu ngân hiện nhãn VIP cho khách thuộc nhóm này.",
            "Số khách hàng", "khách hàng", "KH, NCC, Nhân viên"),
        ["nhom-ncc"] = new("nhom-ncc", "Nhóm nhà cung cấp", "nhóm nhà cung cấp", true, "NNCC", nameof(NhomNhaCungCap),
            "Phân loại nhà cung cấp (Rau củ, Thịt cá, Đồ uống...) để lọc và theo dõi mua hàng dễ hơn.",
            "Số nhà cung cấp", "nhà cung cấp", "KH, NCC, Nhân viên"),
    };

    // Mã nhóm Khách VIP: cố định để Thu ngân nhận biết khách VIP.
    public const string MaNhomVip = "VIP";

    // Đường dẫn cũ Danh mục › Kho: chuyển sang Thiết lập hệ thống › Kho (giữ ?chon).
    [HttpGet] public IActionResult Kho(int? chon) =>
        RedirectToAction("Index", "ThietLapHeThong", chon is int c ? (object)new { tab = "kho", chon = c } : new { tab = "kho" });
    [HttpGet] public Task<IActionResult> NhomNguyenVatLieu() => Trang("nhom");
    [HttpGet] public Task<IActionResult> DonViTinh() => Trang("don-vi");
    [HttpGet] public Task<IActionResult> NhomKhachHang() => Trang("nhom-kh");
    [HttpGet] public Task<IActionResult> NhomNhaCungCap() => Trang("nhom-ncc");

    // Danh mục có Mã + Tên dùng chung các hàm dưới (đọc vào bộ nhớ vì danh mục nhỏ).
    private static List<DongDanhMuc> TaoDong<T>(IEnumerable<T> ds, Dictionary<int, int> dem) where T : IDanhMucMaTen
        => ds.OrderBy(x => x.Ma).Select(x => new DongDanhMuc(x.Id, x.Ma, x.Ten, x.GhiChu, x.NgungTheoDoi, dem.GetValueOrDefault(x.Id))).ToList();

    private static Dictionary<int, int> Dem(IEnumerable<int> ds) => ds.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());

    private async Task<List<IDanhMucMaTen>> LayMaTenAsync(string loai) => loai switch
    {
        "kho" => (await db.Khos.ToListAsync()).Cast<IDanhMucMaTen>().ToList(),
        "nhom" => (await db.NhomNguyenVatLieus.ToListAsync()).Cast<IDanhMucMaTen>().ToList(),
        "nhom-kh" => (await db.NhomKhachHangs.ToListAsync()).Cast<IDanhMucMaTen>().ToList(),
        "nhom-ncc" => (await db.NhomNhaCungCaps.ToListAsync()).Cast<IDanhMucMaTen>().ToList(),
        _ => new()
    };

    private async Task<IDanhMucMaTen?> TimMaTenAsync(string loai, int id) => loai switch
    {
        "kho" => await db.Khos.FindAsync(id),
        "nhom" => await db.NhomNguyenVatLieus.FindAsync(id),
        "nhom-kh" => await db.NhomKhachHangs.FindAsync(id),
        "nhom-ncc" => await db.NhomNhaCungCaps.FindAsync(id),
        _ => null
    };

    private IDanhMucMaTen TaoMoiMaTen(string loai)
    {
        IDanhMucMaTen moi = loai switch
        {
            "kho" => new Models.Kho(),
            "nhom" => new Models.NhomNguyenVatLieu(),
            "nhom-kh" => new Models.NhomKhachHang(),
            _ => new Models.NhomNhaCungCap()
        };
        db.Add((object)moi);
        return moi;
    }

    // Số đối tượng đang dùng danh mục (để chặn xóa).
    private async Task<int> DemDangDungAsync(string loai, int id) => loai switch
    {
        "kho" => await db.NguyenVatLieux.CountAsync(x => x.KhoNgamDinhId == id),
        "nhom" => await db.NguyenVatLieux.CountAsync(x => x.NhomNguyenVatLieuId == id),
        "nhom-kh" => await db.KhachHangs.CountAsync(x => x.NhomKhachHangId == id),
        "nhom-ncc" => await db.NhaCungCaps.CountAsync(x => x.NhomNhaCungCapId == id),
        _ => 0
    };

    private async Task<IActionResult> Trang(string loai)
    {
        var ch = CacLoai[loai];
        ViewBag.CauHinh = ch;
        ViewBag.MaGoiY = ch.CoMa ? await MaGoiYAsync(loai) : "";
        return View("Index", await LayDongAsync(loai));
    }

    private async Task<List<DongDanhMuc>> LayDongAsync(string loai)
    {
        switch (loai)
        {
            case "kho":
                return await QuanLyNhaHangMVC.Util.KhoHang.DanhMucKhoUtil.LayDsKhoAsync(db);
            case "nhom":
                return TaoDong(await db.NhomNguyenVatLieus.ToListAsync(), Dem(await db.NguyenVatLieux.Where(x => x.NhomNguyenVatLieuId != null).Select(x => x.NhomNguyenVatLieuId!.Value).ToListAsync()));
            case "nhom-kh":
                return TaoDong(await db.NhomKhachHangs.ToListAsync(), Dem(await db.KhachHangs.Where(x => x.NhomKhachHangId != null).Select(x => x.NhomKhachHangId!.Value).ToListAsync()));
            case "nhom-ncc":
                return TaoDong(await db.NhomNhaCungCaps.ToListAsync(), Dem(await db.NhaCungCaps.Where(x => x.NhomNhaCungCapId != null).Select(x => x.NhomNhaCungCapId!.Value).ToListAsync()));
            default:
            {
                var dangDung = await DemDonViDangDungAsync();
                return (await db.DonViTinhs.ToListAsync()).OrderBy(x => x.Ten, StringComparer.Create(new System.Globalization.CultureInfo("vi-VN"), true))
                    .Select(x => new DongDanhMuc(x.Id, "", x.Ten, x.GhiChu, x.NgungTheoDoi, dangDung.GetValueOrDefault(x.Ten.Trim()))).ToList();
            }
        }
    }

    // Số nguyên vật liệu dùng đơn vị (làm ĐVT chính hoặc đơn vị chuyển đổi).
    private async Task<Dictionary<string, int>> DemDonViDangDungAsync()
    {
        var chinh = await db.NguyenVatLieux.Select(x => new { x.Id, x.DonVi }).ToListAsync();
        var phu = await db.DonViChuyenDoiNguyenLieus.Select(x => new { Id = x.NguyenVatLieuId, x.DonVi }).ToListAsync();
        return chinh.Concat(phu).GroupBy(x => x.DonVi.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Id).Distinct().Count(), StringComparer.OrdinalIgnoreCase);
    }

    private async Task<string> MaGoiYAsync(string loai)
    {
        return QuanLyNhaHangMVC.Util.KhoHang.DanhMucKhoUtil.MaGoiY((await LayMaTenAsync(loai)).Select(x => x.Ma), CacLoai[loai].TienToMa);
    }

    // Kiểm tra chung cho Lưu và Thêm nhanh; trả về thông báo lỗi hoặc null.
    private async Task<string?> KiemTraAsync(string loai, int id, string ma, string ten)
    {
        var ch = CacLoai[loai];
        if (ch.CoMa)
        {
            if (ma.Length == 0) return "Mã " + ch.DonVi + " là bắt buộc.";
            if (!Regex.IsMatch(ma, @"^[A-Za-z0-9._-]{1,20}$")) return "Mã chỉ gồm chữ không dấu, chữ số và . _ - (tối đa 20 ký tự).";
            var trungMa = (await LayMaTenAsync(loai)).Any(x => string.Equals(x.Ma, ma, StringComparison.OrdinalIgnoreCase) && x.Id != id);
            if (trungMa) return $"Mã \"{ma}\" đã tồn tại.";
        }
        if (ten.Length == 0) return "Tên " + ch.DonVi + " là bắt buộc.";
        if (loai == "don-vi" && (await db.DonViTinhs.Where(x => x.Id != id).Select(x => x.Ten).ToListAsync()).Any(x => string.Equals(x.Trim(), ten, StringComparison.OrdinalIgnoreCase)))
            return $"Đơn vị \"{ten}\" đã có trong danh mục.";
        return null;
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(string loai, int id, string? ma, string? ten, string? ghiChu, bool ngungTheoDoi, bool luuVaThem, string? veTrang, bool macDinh = false)
    {
        if (!CacLoai.TryGetValue(loai ?? "", out var ch)) return NotFound();
        ma = KiemTraUtil.ChuanHoa(ma, 20).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, loai == "don-vi" ? 30 : 100);
        ghiChu = KiemTraUtil.ChuanHoa(ghiChu, 255);
        var loi = await KiemTraAsync(loai!, id, ma, ten);
        if (loi != null)
        {
            this.BaoLoi(loi);
            TempData["MoLaiDanhMuc"] = JsonSerializer.Serialize(new { id, ma, ten, ghiChu, ngungTheoDoi, macDinh });
            return VeLai(ch, veTrang);
        }
        int idLuu;
        var datMacDinh = false;
        switch (loai)
        {
            case "kho":
            {
                var k = id == 0 ? new Models.Kho() : await db.Khos.FindAsync(id);
                if (k == null) return NotFound();
                if (ngungTheoDoi && !k.NgungTheoDoi && !await db.Khos.AnyAsync(x => x.Id != id && !x.NgungTheoDoi))
                { this.BaoLoi("Phải còn ít nhất một kho đang theo dõi."); return VeLai(ch, veTrang); }
                if (ngungTheoDoi && id != 0 && await KhoUtil.LayKhoMacDinhAsync(db) == id)
                { this.BaoLoi($"Kho {k.Ten} đang là kho mặc định. Hãy đặt kho khác làm kho mặc định trước (chọn kho, bấm Đặt làm kho mặc định) rồi mới ngừng theo dõi."); return VeLai(ch, veTrang); }
                if (macDinh && ngungTheoDoi)
                {
                    this.BaoLoi("Kho mặc định không được Ngừng theo dõi. Bỏ một trong hai ô tick.");
                    TempData["MoLaiDanhMuc"] = JsonSerializer.Serialize(new { id, ma, ten, ghiChu, ngungTheoDoi, macDinh });
                    return VeLai(ch, veTrang);
                }
                k.Ma = ma; k.Ten = ten; k.GhiChu = ghiChu.Length == 0 ? null : ghiChu; k.NgungTheoDoi = ngungTheoDoi;
                if (id == 0) db.Khos.Add(k);
                await db.SaveChangesAsync(); idLuu = k.Id;
                // Tick "Kho mặc định" trong popup: đặt kho vừa lưu làm kho mặc định (kho cũ tự bỏ).
                var khoCuId = await KhoUtil.LayKhoMacDinhAsync(db);
                if (macDinh && khoCuId != k.Id)
                {
                    await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.GhiAsync(db, new Dictionary<string, string> { [KhoUtil.KhoaKhoMacDinh] = k.Id.ToString() }, NhanVienId);
                    var tenCu = khoCuId is int kc ? await db.Khos.AsNoTracking().Where(x => x.Id == kc).Select(x => x.Ma + " - " + x.Ten).FirstOrDefaultAsync() : null;
                    KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa($"Sửa thiết lập Kho: Kho mặc định: {tenCu ?? "(chưa có)"} → {k.Ma} - {k.Ten}", 300));
                    datMacDinh = true;
                }
                break;
            }
            case "nhom":
            case "nhom-kh":
            case "nhom-ncc":
            {
                var n = id == 0 ? TaoMoiMaTen(loai!) : await TimMaTenAsync(loai!, id);
                if (n == null) return NotFound();
                if (loai == "nhom-kh" && id != 0 && string.Equals(n.Ma, MaNhomVip, StringComparison.OrdinalIgnoreCase) && !string.Equals(ma, MaNhomVip, StringComparison.OrdinalIgnoreCase))
                {
                    this.BaoLoi("Không đổi được mã nhóm VIP: Thu ngân dựa vào mã này để nhận biết khách VIP.");
                    TempData["MoLaiDanhMuc"] = JsonSerializer.Serialize(new { id, ma, ten, ghiChu, ngungTheoDoi, macDinh });
                    return VeLai(ch, veTrang);
                }
                n.Ma = ma; n.Ten = ten; n.GhiChu = ghiChu.Length == 0 ? null : ghiChu; n.NgungTheoDoi = ngungTheoDoi;
                await db.SaveChangesAsync(); idLuu = n.Id;
                if (loai == "nhom-kh") await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.DongBoVipAsync(db);
                break;
            }
            default:
            {
                var d = id == 0 ? new Models.DonViTinh() : await db.DonViTinhs.FindAsync(id);
                if (d == null) return NotFound();
                var tenCu = d.Ten;
                if (id != 0 && !string.Equals(tenCu, ten, StringComparison.Ordinal)
                    && await db.NguyenVatLieux.AnyAsync(x => x.MonAnId != null && x.DonVi == tenCu))
                {
                    // Nguyên vật liệu đồng bộ từ Thực đơn lấy đơn vị của món: đổi tên tại đây sẽ bị món ghi đè lại.
                    this.BaoLoi($"Đơn vị {tenCu} đang là đơn vị của món đồng bộ từ Thực đơn (đồ uống đóng chai, mặt hàng khác). Đổi đơn vị tại Thực đơn.");
                    TempData["MoLaiDanhMuc"] = JsonSerializer.Serialize(new { id, ma, ten, ghiChu, ngungTheoDoi, macDinh });
                    return VeLai(ch, veTrang);
                }
                d.Ten = ten; d.GhiChu = ghiChu.Length == 0 ? null : ghiChu; d.NgungTheoDoi = ngungTheoDoi;
                if (id == 0) db.DonViTinhs.Add(d);
                else if (!string.Equals(tenCu, ten, StringComparison.Ordinal))
                {
                    // Đổi tên đơn vị: cập nhật luôn nguyên vật liệu, đơn vị chuyển đổi và định lượng đang dùng tên cũ.
                    foreach (var n in await db.NguyenVatLieux.Where(x => x.DonVi == tenCu).ToListAsync()) n.DonVi = ten;
                    foreach (var c in await db.DonViChuyenDoiNguyenLieus.Where(x => x.DonVi == tenCu).ToListAsync()) c.DonVi = ten;
                    foreach (var dl in await db.DinhLuongMons.Where(x => x.DonViNhap == tenCu).ToListAsync()) dl.DonViNhap = ten;
                }
                await db.SaveChangesAsync(); idLuu = d.Id; break;
            }
        }
        KhoUtil.GhiNhatKy(db, NhanVienId, ch.NhomMenu == "Nguyên vật liệu" ? "DanhMucKho" : "DanhMucDoiTac", (id == 0 ? "Thêm " : "Sửa ") + ch.DonVi + " " + (ch.CoMa ? ma + " - " : "") + ten);
        await db.SaveChangesAsync();
        this.ThanhCong(datMacDinh ? $"Đã lưu {ch.DonVi} {ten} và đặt làm kho mặc định." : $"Đã lưu {ch.DonVi} {ten}.");
        if (luuVaThem) TempData["MoLaiThemDanhMuc"] = true;
        return VeLai(ch, veTrang, idLuu);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(string loai, int id, string? veTrang)
    {
        if (!CacLoai.TryGetValue(loai ?? "", out var ch)) return NotFound();
        string ten;
        switch (loai)
        {
            case "kho":
            {
                var k = await db.Khos.FindAsync(id);
                if (k == null) return NotFound();
                if (await KhoUtil.LayKhoMacDinhAsync(db) == id)
                { this.BaoLoi($"Kho {k.Ten} đang là kho mặc định, không xóa được. Hãy đặt kho khác làm kho mặc định trước (chọn kho, bấm Đặt làm kho mặc định)."); return VeLai(ch, veTrang); }
                if (await db.NguyenVatLieux.AnyAsync(x => x.KhoNgamDinhId == id))
                { this.BaoLoi($"Kho {k.Ten} đang là kho ngầm định của nguyên vật liệu, không xóa được. Có thể chọn Ngừng theo dõi."); return VeLai(ch, veTrang); }
                if (!await db.Khos.AnyAsync(x => x.Id != id))
                { this.BaoLoi("Phải còn ít nhất một kho."); return VeLai(ch, veTrang); }
                // Mục 2: kho đã có phiếu kho / phiếu nhập hàng thì giữ lại để không mất lịch sử tồn kho.
                if (await db.ChiTietPhieuKhos.AnyAsync(x => x.KhoId == id || x.KhoNhapId == id) || await db.ChiTietPhieuNhapHangs.AnyAsync(x => x.KhoId == id)
                    || await db.KiemKeKhos.AnyAsync(x => x.KhoId == id))
                { this.BaoLoi($"Kho {k.Ten} đã phát sinh chứng từ nhập/xuất, không xóa được. Có thể chọn Ngừng theo dõi."); return VeLai(ch, veTrang); }
                ten = k.Ten; db.Khos.Remove(k); break;
            }
            case "nhom":
            case "nhom-kh":
            case "nhom-ncc":
            {
                var n = await TimMaTenAsync(loai!, id);
                if (n == null) return NotFound();
                if (loai == "nhom-kh" && string.Equals(n.Ma, MaNhomVip, StringComparison.OrdinalIgnoreCase))
                { this.BaoLoi("Nhóm Khách VIP là nhóm hệ thống, không xóa được. Có thể chọn Ngừng theo dõi."); return VeLai(ch, veTrang); }
                if (await DemDangDungAsync(loai!, id) > 0)
                { this.BaoLoi($"Nhóm {n.Ten} đang có {ch.DoiTuongDem}, không xóa được. Có thể chọn Ngừng theo dõi."); return VeLai(ch, veTrang); }
                ten = n.Ten; db.Remove((object)n); break;
            }
            default:
            {
                var d = await db.DonViTinhs.FindAsync(id);
                if (d == null) return NotFound();
                if ((await DemDonViDangDungAsync()).GetValueOrDefault(d.Ten.Trim()) > 0)
                { this.BaoLoi($"Đơn vị {d.Ten} đang được nguyên vật liệu sử dụng, không xóa được. Có thể chọn Ngừng theo dõi."); return VeLai(ch, veTrang); }
                ten = d.Ten; db.DonViTinhs.Remove(d); break;
            }
        }
        KhoUtil.GhiNhatKy(db, NhanVienId, ch.NhomMenu == "Nguyên vật liệu" ? "DanhMucKho" : "DanhMucDoiTac", "Xóa " + ch.DonVi + " " + ten);
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa {ch.DonVi} {ten}.");
        return VeLai(ch, veTrang);
    }

    // Nút (+) trong popup nguyên vật liệu, khách hàng, nhà cung cấp: thêm nhanh danh mục mà không rời popup.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNhanh(string loai, string? ma, string? ten)
    {
        if (!CacLoai.TryGetValue(loai ?? "", out var ch)) return Json(new { thanhCong = false, thongBao = "Danh mục không hợp lệ." });
        ma = KiemTraUtil.ChuanHoa(ma, 20).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, loai == "don-vi" ? 30 : 100);
        var loi = await KiemTraAsync(loai!, 0, ma, ten);
        if (loi != null) return Json(new { thanhCong = false, thongBao = loi });
        int id;
        if (loai == "kho") { var k = new Models.Kho { Ma = ma, Ten = ten }; db.Khos.Add(k); await db.SaveChangesAsync(); id = k.Id; }
        else if (loai != "don-vi") { var n = TaoMoiMaTen(loai!); n.Ma = ma; n.Ten = ten; await db.SaveChangesAsync(); id = n.Id; }
        else { var d = new Models.DonViTinh { Ten = ten }; db.DonViTinhs.Add(d); await db.SaveChangesAsync(); id = d.Id; }
        KhoUtil.GhiNhatKy(db, NhanVienId, "DanhMucKho", "Thêm nhanh " + ch.DonVi + " " + ten);
        await db.SaveChangesAsync();
        return Json(new { thanhCong = true, id, ma, ten, maGoiYTiep = ch.CoMa ? await MaGoiYAsync(loai!) : "" });
    }
}
