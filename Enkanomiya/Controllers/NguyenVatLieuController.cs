using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.Excel;
using QuanLyNhaHangMVC.Util.KhoHang;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục › Nguyên vật liệu kiểu CUKCUK: lưới lọc theo cột, popup Thêm/Sửa có đơn vị chuyển đổi nhiều dòng,
// nhập khẩu Excel 3 bước (Chọn tệp → Kiểm tra dữ liệu → Kết quả) và xuất khẩu.
[Authorize(Roles = "QuanLy")]
public class NguyenVatLieuController(NhaHangDbContext db) : CoSoController
{
    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private string NguoiDungHienTai => User.Identity?.Name ?? NhanVienId.ToString();

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ds = await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        var cd = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var phatSinh = (await db.ChiTietPhieuKhos.Select(x => x.NguyenVatLieuId).Distinct().ToListAsync())
            .Concat(await db.DinhLuongMons.Select(x => x.NguyenVatLieuId).Distinct().ToListAsync()).ToHashSet();
        ViewBag.ChuyenDoi = cd;
        ViewBag.PhatSinh = phatSinh;
        ViewBag.Nhom = await db.NhomNguyenVatLieus.OrderBy(x => x.Ten).ToListAsync();
        ViewBag.Kho = await db.Khos.OrderBy(x => x.Ma).ToListAsync();
        ViewBag.DonVi = await db.DonViTinhs.OrderBy(x => x.Ten).ToListAsync();
        ViewBag.NhaCungCap = await db.NhaCungCaps.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        ViewBag.NccCuaNvl = (await db.NguyenVatLieuNhaCungCaps.AsNoTracking().OrderBy(x => x.ThuTu).ToListAsync()).ToLookup(x => x.NguyenVatLieuId, x => x.NhaCungCapId);
        ViewBag.MaGoiY = MaGoiY(ds.Select(x => x.Ma));
        return View(ds);
    }

    private static string MaGoiY(IEnumerable<string> dsMa)
    {
        var lonNhat = dsMa.Select(m => Regex.Match(m, @"^NVL(\d+)$", RegexOptions.IgnoreCase))
            .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max();
        return $"NVL{lonNhat + 1:000}";
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? ma, string? ten, string? tinhChat, int? nhomNguyenVatLieuId, string? donVi,
        int? khoNgamDinhId, int hanSuDung, string? donViHanSuDung, decimal tonToiThieu, string? ghiChu, bool ngungTheoDoi,
        string[]? cdDonVi, decimal[]? cdTyLe, string[]? cdPhepTinh, bool luuVaThem, int[]? nccId = null)
    {
        ma = KiemTraUtil.ChuanHoa(ma, 60).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten, 150);
        donVi = KiemTraUtil.ChuanHoa(donVi, 30);
        ghiChu = KiemTraUtil.ChuanHoa(ghiChu, 500);
        tinhChat = KiemTraUtil.ChuanHoa(tinhChat, 30);
        donViHanSuDung = NguyenVatLieuUtil.DonViHanSuDung.Contains(donViHanSuDung) ? donViHanSuDung! : "Ngày";
        var dsDv = (cdDonVi ?? []).Select(x => KiemTraUtil.ChuanHoa(x, 30)).ToArray();
        var dsTl = cdTyLe ?? [];
        var dsPt = (cdPhepTinh ?? []).Select(x => x == "/" ? "/" : "*").ToArray();

        var nvl = id == 0 ? new NguyenVatLieu() : await db.NguyenVatLieux.FindAsync(id);
        if (nvl == null) return NotFound();
        var dongBo = nvl.MonAnId != null;
        // Nguyên vật liệu đồng bộ từ Thực đơn: mã, tên, đơn vị tính, tính chất do món quyết định.
        if (dongBo) { ma = nvl.Ma; ten = nvl.Ten; donVi = nvl.DonVi; tinhChat = nvl.TinhChat; }

        string? loi = null;
        if (ma.Length == 0) loi = "Mã nguyên vật liệu là bắt buộc.";
        else if (ma.Length > 50 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi = "Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 50 ký tự).";
        else if (await db.NguyenVatLieux.AnyAsync(x => x.Ma == ma && x.Id != id)) loi = $"Mã nguyên vật liệu \"{ma}\" đã tồn tại.";
        else if (ten.Length == 0) loi = "Tên nguyên vật liệu là bắt buộc.";
        else if (!dongBo && !NguyenVatLieuUtil.TinhChatChonDuoc.Contains(tinhChat)) loi = "Tính chất không hợp lệ.";
        else if (donVi.Length == 0) loi = "Đơn vị tính là bắt buộc.";
        else if (nhomNguyenVatLieuId is int nhomId && !await db.NhomNguyenVatLieus.AnyAsync(x => x.Id == nhomId)) loi = "Nhóm nguyên vật liệu không tồn tại.";
        else if (khoNgamDinhId is int khoId && !await db.Khos.AnyAsync(x => x.Id == khoId)) loi = "Kho ngầm định không tồn tại.";
        else if (hanSuDung < 0 || hanSuDung > 100000) loi = "Hạn sử dụng không hợp lệ.";
        else if (tonToiThieu < 0) loi = "Số lượng tồn tối thiểu không được âm.";
        else if (dsDv.Length != dsTl.Length || dsDv.Length != dsPt.Length) loi = "Lưới đơn vị chuyển đổi không hợp lệ.";
        else
        {
            var daCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < dsDv.Length && loi == null; i++)
            {
                if (dsDv[i].Length == 0) loi = $"Dòng {i + 1} của Đơn vị chuyển đổi: chưa chọn đơn vị.";
                else if (string.Equals(dsDv[i], donVi, StringComparison.OrdinalIgnoreCase)) loi = $"Đơn vị chuyển đổi {dsDv[i]} trùng ĐVT chính.";
                else if (!daCo.Add(dsDv[i])) loi = $"Đơn vị chuyển đổi {dsDv[i]} bị lặp.";
                else if (dsTl[i] <= 0) loi = $"Tỷ lệ chuyển đổi của {dsDv[i]} phải lớn hơn 0.";
            }
        }
        if (loi == null && id != 0 && !string.Equals(nvl.DonVi, donVi, StringComparison.OrdinalIgnoreCase)
            && (await db.ChiTietPhieuKhos.AnyAsync(x => x.NguyenVatLieuId == id) || await db.DinhLuongMons.AnyAsync(x => x.NguyenVatLieuId == id)))
            loi = $"Nguyên vật liệu đã phát sinh phiếu kho hoặc định lượng theo {nvl.DonVi}, không đổi được ĐVT chính.";
        if (loi != null)
        {
            this.BaoLoi(loi);
            TempData["MoLaiNguyenVatLieu"] = JsonSerializer.Serialize(new
            {
                id, ma, ten, tinhChat, nhomId = nhomNguyenVatLieuId, donVi, khoId = khoNgamDinhId, hanSuDung, donViHanSuDung, tonToiThieu, ghiChu, ngungTheoDoi,
                dongBo, chuyenDoi = dsDv.Select((x, i) => new { donVi = x, tyLe = i < dsTl.Length ? dsTl[i] : 1, phepTinh = i < dsPt.Length ? dsPt[i] : "*" }),
                ncc = (nccId ?? []).Where(x => x > 0)
            });
            return RedirectToAction(nameof(Index));
        }

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        nvl.Ma = ma; nvl.Ten = ten; nvl.DonVi = donVi; nvl.TinhChat = tinhChat;
        nvl.NhomNguyenVatLieuId = nhomNguyenVatLieuId; nvl.KhoNgamDinhId = khoNgamDinhId;
        nvl.HanSuDung = hanSuDung; nvl.DonViHanSuDung = donViHanSuDung; nvl.TonToiThieu = tonToiThieu;
        nvl.GhiChu = ghiChu.Length == 0 ? null : ghiChu; nvl.NgungTheoDoi = ngungTheoDoi;
        if (id == 0) db.NguyenVatLieux.Add(nvl);
        await db.SaveChangesAsync();

        // Đơn vị chuyển đổi: thay bằng lưới mới. Định lượng đang dùng đơn vị nào thì giữ số lượng theo đơn vị đó và quy đổi lại.
        var cdCu = await db.DonViChuyenDoiNguyenLieus.Where(x => x.NguyenVatLieuId == nvl.Id).ToListAsync();
        db.DonViChuyenDoiNguyenLieus.RemoveRange(cdCu);
        var cdMoi = dsDv.Select((x, i) => new DonViChuyenDoiNguyenLieu { NguyenVatLieuId = nvl.Id, DonVi = x, TyLe = dsTl[i], PhepTinh = dsPt[i], ThuTu = i + 1 }).ToList();
        db.DonViChuyenDoiNguyenLieus.AddRange(cdMoi);
        foreach (var dl in await db.DinhLuongMons.Where(x => x.NguyenVatLieuId == nvl.Id && x.DonViNhap != null).ToListAsync())
        {
            if (string.Equals(dl.DonViNhap, nvl.DonVi, StringComparison.OrdinalIgnoreCase)) continue;
            if (!cdMoi.Any(x => string.Equals(x.DonVi, dl.DonViNhap, StringComparison.OrdinalIgnoreCase))) { dl.DonViNhap = null; dl.SoLuongNhap = null; continue; }
            if (dl.SoLuongNhap is decimal sl) dl.SoLuong = NguyenVatLieuUtil.VeDonViChinh(sl, dl.DonViNhap, nvl.DonVi, cdMoi);
        }
        await NguyenVatLieuUtil.ThemDonViThieuAsync(db, dsDv.Append(donVi));
        // Thẻ Nhà cung cấp: nguyên vật liệu thường mua của những nhà cung cấp nào.
        await QuanLyNhaHangMVC.Util.DoiTac.NhaCungCapUtil.GanChoNguyenVatLieuAsync(db, nvl.Id, (nccId ?? []).Where(x => x > 0));
        KhoUtil.GhiNhatKy(db, NhanVienId, "NguyenLieu", (id == 0 ? "Thêm " : "Sửa ") + ma + " - " + ten);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong($"Đã lưu nguyên vật liệu {ma} - {ten}.");
        if (luuVaThem) TempData["MoLaiThemNguyenVatLieu"] = true;
        return RedirectToAction(nameof(Index), new { chon = nvl.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var nvl = await db.NguyenVatLieux.FindAsync(id);
        if (nvl == null) return NotFound();
        if (nvl.MonAnId != null)
            this.BaoLoi($"{nvl.Ten} đồng bộ từ Thực đơn, không xóa tại đây. Đổi loại hoặc xóa món tại Thực đơn.");
        else if (await db.ChiTietPhieuKhos.AnyAsync(x => x.NguyenVatLieuId == id) || await db.DinhLuongMons.AnyAsync(x => x.NguyenVatLieuId == id)
            || await db.ChiTietKiemKeKhos.AnyAsync(x => x.NguyenVatLieuId == id))
            this.BaoLoi($"{nvl.Ten} đã phát sinh phiếu kho, kiểm kê hoặc định lượng món, không xóa được. Có thể chọn Ngừng theo dõi.");
        else
        {
            db.DonViChuyenDoiNguyenLieus.RemoveRange(await db.DonViChuyenDoiNguyenLieus.Where(x => x.NguyenVatLieuId == id).ToListAsync());
            db.NguyenVatLieuNhaCungCaps.RemoveRange(await db.NguyenVatLieuNhaCungCaps.Where(x => x.NguyenVatLieuId == id).ToListAsync());
            db.NguyenVatLieux.Remove(nvl);
            KhoUtil.GhiNhatKy(db, NhanVienId, "NguyenLieu", "Xóa " + nvl.Ma + " - " + nvl.Ten);
            await db.SaveChangesAsync();
            this.ThanhCong($"Đã xóa nguyên vật liệu {nvl.Ma} - {nvl.Ten}.");
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- Excel ----------

    [HttpGet]
    public async Task<IActionResult> MauExcel() =>
        File(ExcelNguyenVatLieuUtil.TaoFile(await ExcelNguyenVatLieuUtil.LayDanhSachAsync(db)), LoaiXlsx, "Enkanomiya_MauNhapKhauNguyenVatLieu.xlsx");

    [HttpGet]
    public async Task<IActionResult> XuatKhau()
    {
        var dong = await ExcelNguyenVatLieuUtil.TaoDongXuatAsync(db);
        var tieuDe = $"DANH MỤC NGUYÊN VẬT LIỆU – XUẤT NGÀY {DateTime.Now:dd/MM/yyyy HH:mm} (sửa rồi nhập khẩu lại để cập nhật)";
        return File(ExcelNguyenVatLieuUtil.TaoFile(await ExcelNguyenVatLieuUtil.LayDanhSachAsync(db), dong, tieuDe), LoaiXlsx,
            $"Enkanomiya_NguyenVatLieu_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    private static object DongChoTrinhDuyet(ExcelNguyenVatLieuUtil.KeHoach kh) => kh.Dong.Select(d => new
    {
        soDong = d.SoDong, loai = d.Loai, tinhTrang = d.TinhTrang,
        giaTri = ExcelNguyenVatLieuUtil.CacCot.Select(c => d.GiaTri.GetValueOrDefault(c.Ma) ?? "")
    });

    // Bước 2: đọc file, kiểm tra từng dòng, trả bảng có cột Tình trạng. Chưa lưu gì.
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> KiemTraNhap(IFormFile? tepExcel, string? khiTrung)
    {
        try
        {
            var so = await DocExcelUtil.DocAsync(tepExcel);
            var dong = ExcelNguyenVatLieuUtil.Doc(so);
            if (dong.Count == 0) return Json(new { thanhCong = false, thongBao = "File chưa có dòng dữ liệu nào bên dưới dòng tiêu đề." });
            var kh = await ExcelNguyenVatLieuUtil.LapKeHoachAsync(db, dong, khiTrung);
            var token = ExcelNguyenVatLieuUtil.LuuTam(NguoiDungHienTai, Path.GetFileName(tepExcel!.FileName), dong);
            return Json(new
            {
                thanhCong = true, token, tong = kh.Dong.Count, soHopLe = kh.SoHopLe, soLoi = kh.SoLoi,
                cot = ExcelNguyenVatLieuUtil.CacCot.Select(c => c.TieuDe), dong = DongChoTrinhDuyet(kh)
            });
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
        var tam = ExcelNguyenVatLieuUtil.LayTam(token, NguoiDungHienTai);
        if (tam == null) return Json(new { thanhCong = false, hetHan = true, thongBao = "Phiên nhập khẩu đã hết hạn. Vui lòng chọn lại file." });
        if (tam.Value.DaLuu) return Json(new { thanhCong = false, thongBao = "Dữ liệu của file này đã được nhập. Vui lòng chọn file khác nếu cần nhập tiếp." });
        var (_, _, kh) = await ExcelNguyenVatLieuUtil.LuuAsync(db, tam.Value.Dong, khiTrung, NhanVienId);
        var file = ExcelNguyenVatLieuUtil.TaoFile(await ExcelNguyenVatLieuUtil.LayDanhSachAsync(db), ExcelNguyenVatLieuUtil.TaoDongKetQua(kh),
            $"KẾT QUẢ NHẬP KHẨU NGUYÊN VẬT LIỆU – {DateTime.Now:dd/MM/yyyy HH:mm} (dòng lỗi: sửa theo cột Tình trạng rồi nhập lại)");
        ExcelNguyenVatLieuUtil.DanhDauDaLuu(token!, file);
        var soThanhCong = kh.Dong.Count(x => x.Loai == "hop-le");
        var soBoQua = kh.Dong.Count(x => x.Loai == "bo-qua");
        var soLoi = kh.Dong.Count(x => x.Loai == "loi");
        this.ThanhCong($"Nhập khẩu nguyên vật liệu: {soThanhCong} dòng thành công, {soLoi + soBoQua} dòng không nhập.");
        return Json(new { thanhCong = true, soThanhCong, soBoQua, soLoi });
    }

    [HttpGet]
    public IActionResult TaiKetQuaNhap(string? token)
    {
        var tam = ExcelNguyenVatLieuUtil.LayTam(token, NguoiDungHienTai);
        if (tam?.FileKetQua is not { } file) { this.BaoLoi("Phiên nhập khẩu đã hết hạn, không còn tệp kết quả."); return RedirectToAction(nameof(Index)); }
        return File(file, LoaiXlsx, $"Enkanomiya_KetQuaNhapKhauNVL_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    // Dữ liệu cho lưới Định lượng nguyên vật liệu trong popup món (Thực đơn).
    [HttpGet]
    public async Task<IActionResult> DuLieuDinhLuong() => Json(await NguyenVatLieuUtil.DuLieuDinhLuongAsync(db));
}
