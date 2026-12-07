using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Services;
using QuanLyNhaHangMVC.Services.Ai;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BanHang;
using QuanLyNhaHangMVC.Util.Excel;

namespace QuanLyNhaHangMVC.Controllers;

// Chỉ Quản lý được thay đổi danh mục, vị trí bàn, phân quyền và dữ liệu kho.
[Authorize(Roles = "QuanLy")]
public class QuanLyMoRongController(NhaHangDbContext db, IWebHostEnvironment moiTruong,
    IMoTaMonAiService dichVuAi) : CoSoController
{
    // Trang cũ: chuyển sang Danh mục › Nguyên vật liệu kiểu CUKCUK (NguyenVatLieuController).
    [HttpGet]
    public IActionResult NguyenLieu(string? tim) => RedirectToAction("Index", "NguyenVatLieu");

    // Giữ lại để tham khảo; không còn được gọi.
    private async Task<IActionResult> NguyenLieuCu(string? tim)
    {
        var danhSach = db.NguyenVatLieux.AsQueryable();
        if (!string.IsNullOrWhiteSpace(tim))
            danhSach = danhSach.Where(x => x.Ma.Contains(tim) || x.Ten.Contains(tim));

        var ds = await danhSach.OrderBy(x => x.Ten).ToListAsync();
        var ton = await KhoUtil.LayTonAsync(db);
        foreach (var nguyenLieu in ds)
            nguyenLieu.TonHienTai = ton.GetValueOrDefault(nguyenLieu.Id);

        return View(ds);
    }

    // Thêm hoặc sửa nguyên liệu với mã duy nhất và tỷ lệ đổi đơn vị hợp lệ.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuNguyenLieu(int id, string ma, string ten,
        string donVi, string? donViQuyDoi, decimal tyLeQuyDoi = 1, decimal giaDonVi = 0)
    {
        ma = KiemTraUtil.ChuanHoa(ma, 50).ToUpperInvariant();
        ten = KiemTraUtil.ChuanHoa(ten);
        donVi = KiemTraUtil.ChuanHoa(donVi, 30);
        donViQuyDoi = KiemTraUtil.ChuanHoa(donViQuyDoi, 30);

        if (ma.Length == 0 || ten.Length == 0 || donVi.Length == 0 || tyLeQuyDoi <= 0 || giaDonVi < 0)
        {
            this.BaoLoi("Thông tin nguyên liệu hoặc tỷ lệ quy đổi không hợp lệ.");
            return RedirectToAction(nameof(NguyenLieu));
        }
        if (await db.NguyenVatLieux.AnyAsync(x => x.Ma == ma && x.Id != id))
        {
            this.BaoLoi("Mã nguyên liệu đã tồn tại.");
            return RedirectToAction(nameof(NguyenLieu));
        }

        var nguyenLieu = id == 0 ? new NguyenVatLieu() : await db.NguyenVatLieux.FindAsync(id);
        if (nguyenLieu == null) return NotFound();
        nguyenLieu.Ma = ma;
        nguyenLieu.Ten = ten;
        nguyenLieu.DonVi = donVi;
        nguyenLieu.DonViQuyDoi = string.IsNullOrEmpty(donViQuyDoi) ? null : donViQuyDoi;
        nguyenLieu.TyLeQuyDoi = tyLeQuyDoi;
        nguyenLieu.GiaDonVi = giaDonVi;
        if (id == 0) db.NguyenVatLieux.Add(nguyenLieu);

        KhoUtil.GhiNhatKy(db, NhanVienId, "NguyenLieu", (id == 0 ? "Thêm " : "Sửa ") + ma);
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu nguyên liệu " + ten + ".");
        return RedirectToAction(nameof(NguyenLieu));
    }

    // Xuất Excel mẫu nguyên liệu để nhập nhanh mà không cần phần mềm bên thứ ba.
    [HttpGet]
    public IActionResult XuatMauNguyenLieu()
    {
        return File(ExcelUtil.TaoMauNguyenLieu(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Enkanomiya_MauNguyenLieu.xlsx");
    }

    // Kiểm tra toàn bộ nguyên liệu trước khi nhập; trùng mã hoặc lỗi sẽ hủy toàn đợt.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapNguyenLieuExcel(IFormFile tepExcel)
    {
        List<ExcelUtil.DongNguyenLieu> danhSach;
        try
        {
            danhSach = await ExcelUtil.DocNguyenLieuAsync(tepExcel);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or InvalidOperationException)
        {
            this.BaoLoi(ex.Message);
            return RedirectToAction(nameof(NguyenLieu));
        }
        if (danhSach.Count == 0)
        {
            this.BaoLoi("File Excel không có nguyên liệu để nhập.");
            return RedirectToAction(nameof(NguyenLieu));
        }
        var maDaCo = await db.NguyenVatLieux.Select(x => x.Ma).ToListAsync();
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < danhSach.Count; i++)
        {
            var nl = danhSach[i];
            var ma = KiemTraUtil.ChuanHoa(nl.Ma, 50).ToUpperInvariant();
            if (ma.Length == 0 || string.IsNullOrWhiteSpace(nl.Ten) ||
                string.IsNullOrWhiteSpace(nl.DonVi) || nl.TyLeQuyDoi <= 0 || nl.GiaDonVi < 0 ||
                maDaCo.Contains(ma, StringComparer.OrdinalIgnoreCase) || !maTrongFile.Add(ma))
            {
                this.BaoLoi($"Dòng {i + 2} có trường bắt buộc sai hoặc trùng mã nguyên liệu. Chưa nhập dữ liệu.");
                return RedirectToAction(nameof(NguyenLieu));
            }
        }
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var nl in danhSach)
        {
            db.NguyenVatLieux.Add(new NguyenVatLieu
            {
                Ma = KiemTraUtil.ChuanHoa(nl.Ma, 50).ToUpperInvariant(),
                Ten = KiemTraUtil.ChuanHoa(nl.Ten, 150),
                DonVi = KiemTraUtil.ChuanHoa(nl.DonVi, 30),
                DonViQuyDoi = KiemTraUtil.ChuanHoa(nl.DonViQuyDoi, 30),
                TyLeQuyDoi = nl.TyLeQuyDoi,
                GiaDonVi = nl.GiaDonVi
            });
        }
        KhoUtil.GhiNhatKy(db, NhanVienId, "NguyenLieu", "Nhập Excel: " + danhSach.Count + " nguyên liệu");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã nhập " + danhSach.Count + " nguyên liệu từ file Excel.");
        return RedirectToAction(nameof(NguyenLieu));
    }

    // Trang phiếu kho cũ: chuyển sang trang Kho mới (Mục 3) đúng thẻ Nhập kho / Xuất kho / Tổng hợp tồn kho.
    [HttpGet]
    public IActionResult PhieuKho(string? tim, string? loai) =>
        RedirectToAction("Index", "Kho", new { the = loai == "Xuất" ? "xuat" : loai == "Nhập" ? "nhap" : "ton-kho" });

    // Trả dữ liệu lưới kho theo từng trang; chỉ Quản lý có thể xem lịch sử nội bộ này.
    [HttpGet]
    public async Task<IActionResult> DuLieuPhieuKho(int trang = 1, int kichThuocTrang = 30, string? tim = null, string? loai = null,
        DateTime? tuNgay = null, DateTime? denNgay = null, CancellationToken huy = default)
    {
        if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
            return BadRequest(new { thongBao = "Ngày bắt đầu không được lớn hơn ngày kết thúc." });

        var tuKhoa = TimKiemUtil.ChuanHoaTuKhoa(tim);
        var truyVan = db.PhieuKhos.AsNoTracking()
            .Include(x => x.ChiTiets).ThenInclude(x => x.NguyenVatLieu).AsQueryable();

        if (!string.IsNullOrEmpty(tuKhoa))
            truyVan = truyVan.Where(x => x.SoPhieu.Contains(tuKhoa) || x.GhiChu.Contains(tuKhoa));
        if (loai is "Nhập" or "Xuất")
            truyVan = truyVan.Where(x => x.Loai == loai);
        if (tuNgay.HasValue)
            truyVan = truyVan.Where(x => x.Ngay >= tuNgay.Value.Date);
        if (denNgay.HasValue)
            truyVan = truyVan.Where(x => x.Ngay < denNgay.Value.Date.AddDays(1));

        var ketQua = await PhanTrangUtil.LayTrangAsync(truyVan.OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id),
            trang, kichThuocTrang, huy);
        var duLieu = ketQua.DuLieu.Select(x => new
        {
            x.Id,
            x.SoPhieu,
            x.Loai,
            ngay = x.Ngay.ToString("dd/MM/yyyy HH:mm"),
            x.Nguon,
            x.GhiChu,
            chiTiets = x.ChiTiets.OrderBy(ct => ct.NguyenVatLieu.Ma).Select(ct => new
            {
                ma = ct.NguyenVatLieu.Ma,
                ten = ct.NguyenVatLieu.Ten,
                donVi = ct.NguyenVatLieu.DonVi,
                soLuong = ct.SoLuong,
                donGia = ct.DonGia
            })
        });

        return Json(new { duLieu, ketQua.TongSo, ketQua.Trang, ketQua.KichThuocTrang });
    }

    // Ghi phiếu nhiều nguyên liệu trong một giao dịch. Không cho xuất quá tồn.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuPhieuKho(string loai, string? ghiChu, DateTime ngay,
        int[]? nguyenLieuId, decimal[]? soLuong, decimal[]? donGia)
    {
        if ((loai != "Nhập" && loai != "Xuất") || nguyenLieuId is null || soLuong is null || donGia is null ||
            nguyenLieuId.Length == 0 || nguyenLieuId.Length != soLuong.Length || nguyenLieuId.Length != donGia.Length ||
            soLuong.Any(x => x <= 0) || donGia.Any(x => x < 0) ||
            ngay.Date > DateTime.Today.AddDays(1) || ngay.Year < 2000)
        {
            this.BaoLoi("Phiếu kho không hợp lệ. Kiểm tra số lượng, đơn giá và ngày.");
            return RedirectToAction(nameof(PhieuKho));
        }

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var maNguyenLieu = nguyenLieuId.Distinct().ToList();
        var ton = await KhoUtil.LayTonAsync(db);
        var nguyenLieuHopLe = await db.NguyenVatLieux.CountAsync(x => maNguyenLieu.Contains(x.Id));
        if (maNguyenLieu.Count != nguyenLieuHopLe)
        {
            this.BaoLoi("Phiếu chứa nguyên liệu chưa được khai báo.");
            return RedirectToAction(nameof(PhieuKho));
        }

        var tongTheoNguyenLieu = nguyenLieuId.Select((id, i) => new { id, soLuong = soLuong[i] })
            .GroupBy(x => x.id).ToDictionary(x => x.Key, x => x.Sum(y => y.soLuong));
        if (loai == "Xuất" && tongTheoNguyenLieu.Any(x => x.Value > ton.GetValueOrDefault(x.Key)))
        {
            this.BaoLoi("Không đủ nguyên liệu để xuất. Kiểm tra tồn kho hiện tại.");
            return RedirectToAction(nameof(PhieuKho));
        }

        var phieu = new PhieuKho
        {
            SoPhieu = (loai == "Nhập" ? "NK" : "XK") + DateTime.Now.ToString("yyyyMMddHHmmssfff") + Guid.NewGuid().ToString("N")[..5],
            Loai = loai,
            Ngay = ngay,
            GhiChu = KiemTraUtil.ChuanHoa(ghiChu, 500),
            NhanVienId = NhanVienId,
            Nguon = "Thủ công"
        };
        var khoDong = await KhoUtil.LayKhoNgamDinhAsync(db, nguyenLieuId);
        for (var i = 0; i < nguyenLieuId.Length; i++)
        {
            phieu.ChiTiets.Add(new ChiTietPhieuKho
            {
                NguyenVatLieuId = nguyenLieuId[i],
                SoLuong = soLuong[i],
                DonGia = donGia[i],
                KhoId = khoDong.GetValueOrDefault(nguyenLieuId[i])
            });
        }
        db.PhieuKhos.Add(phieu);
        KhoUtil.GhiNhatKy(db, NhanVienId, "PhieuKho", "Lập phiếu " + loai);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã lập phiếu " + loai.ToLower() + " kho " + phieu.SoPhieu + ".");
        return RedirectToAction(nameof(PhieuKho));
    }

    // Màn hình định lượng hiển thị trong popup được tải qua AJAX.
    [HttpGet]
    public async Task<IActionResult> DinhLuong(int monId)
    {
        var mon = await db.MonAns.FindAsync(monId);
        if (mon == null) return NotFound();
        var dinhLuong = await db.DinhLuongMons.Include(x => x.NguyenVatLieu)
            .Where(x => x.MonAnId == monId).OrderBy(x => x.NguyenVatLieu.Ten).ToListAsync();
        ViewBag.MonAn = mon;
        ViewBag.NguyenVatLieu = await db.NguyenVatLieux.OrderBy(x => x.Ten).ToListAsync();
        return PartialView("_DinhLuong", dinhLuong);
    }

    // Lưu công thức định lượng, không thay đổi các phiếu kho đã phát sinh.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuDinhLuong(int monId, int[]? nguyenLieuId, decimal[]? soLuong)
    {
        var mon = await db.MonAns.FindAsync(monId);
        if (mon == null) return NotFound();
        if (nguyenLieuId is null || soLuong is null || nguyenLieuId.Length != soLuong.Length || soLuong.Any(x => x <= 0) ||
            nguyenLieuId.Distinct().Count() != nguyenLieuId.Length)
        {
            this.BaoLoi("Danh sách định lượng có nguyên liệu trùng hoặc số lượng không hợp lệ.");
            return RedirectToAction("ThucDon", "QuanLy");
        }
        var count = await db.NguyenVatLieux.CountAsync(x => nguyenLieuId.Contains(x.Id));
        if (count != nguyenLieuId.Length)
        {
            this.BaoLoi("Có nguyên liệu không tồn tại trong danh mục.");
            return RedirectToAction("ThucDon", "QuanLy");
        }
        if (mon.LoaiMon == "Đồ uống" && mon.LoaiDoUong == "Đóng chai" && soLuong.Length != 0)
        {
            this.BaoLoi("Đồ uống đóng chai không thiết lập công thức pha chế.");
            return RedirectToAction("ThucDon", "QuanLy");
        }

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        db.DinhLuongMons.RemoveRange(await db.DinhLuongMons.Where(x => x.MonAnId == monId).ToListAsync());
        for (var i = 0; i < nguyenLieuId.Length; i++)
            db.DinhLuongMons.Add(new DinhLuongMon { MonAnId = monId, NguyenVatLieuId = nguyenLieuId[i], SoLuong = soLuong[i] });
        KhoUtil.GhiNhatKy(db, NhanVienId, "DinhLuong", "Cập nhật công thức của món " + mon.Ten);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã lưu công thức của " + mon.Ten + ". Các phiếu xuất cũ giữ nguyên.");
        return RedirectToAction("ThucDon", "QuanLy");
    }

    // Đọc các cấu hình con để form Sửa hiển thị đủ dữ liệu đã lưu.
    [HttpGet]
    public async Task<IActionResult> ChiTietMoRongMon(int monId)
    {
        if (!await db.MonAns.AnyAsync(x => x.Id == monId)) return NotFound();
        var donVi = await db.DonViChuyenDoiMons.Where(x => x.MonAnId == monId)
            .OrderBy(x => x.DonVi).Select(x => new { x.DonVi, x.TyLeQuyDoi }).ToListAsync();
        var soThich = await db.SoThichPhucVuMons.Where(x => x.MonAnId == monId)
            .OrderBy(x => x.Ten).Select(x => new { x.Ten, x.GiaDieuChinh }).ToListAsync();
        var dinhLuong = await db.DinhLuongMons.Where(x => x.MonAnId == monId)
            .OrderBy(x => x.Id).Select(x => new { x.NguyenVatLieuId, x.SoLuong, x.DonViNhap, x.SoLuongNhap }).ToListAsync();
        var khungGio = (await db.GiaTheoKhungGios.Where(x => x.MonAnId == monId)
            .OrderBy(x => x.TuGio).ToListAsync())
            .Select(x => new { x.TenKhungGio, tuGio = x.TuGio.ToString("HH\\:mm"), denGio = x.DenGio.ToString("HH\\:mm"), x.GiaBan });
        return Json(new { donVi, soThich, dinhLuong, khungGio });
    }

    // Gemini chỉ gợi ý mô tả trong popup Thêm/Sửa món. Người Quản lý phải đọc lại và tự bấm Cất.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoMoTaMon(string? ten, string? loaiMon, string? nhom, string? donVi, string? tenNgonNguKhac, CancellationToken huy)
    {
        try
        {
            var moTa = await dichVuAi.TaoMoTaMonAsync(new YeuCauMoTaMon(ten ?? "", loaiMon ?? "", nhom, donVi, tenNgonNguKhac), NhanVienId, huy);
            return Json(new { thanhCong = true, moTa, thongBao = "Đã có mô tả gợi ý. Hãy đọc lại, sửa nếu cần rồi bấm Cất." });
        }
        catch (ArgumentException ex) { return Json(new { thanhCong = false, thongBao = ex.Message }); }
        catch (InvalidOperationException ex) { return Json(new { thanhCong = false, thongBao = ex.Message }); }
    }

    // Popup Thêm/Sửa món: kiểm tra mã món, mã vạch ngay khi gõ để người dùng biết trùng trước khi bấm Cất (không mất dữ liệu đã nhập).
    // Trả về câu báo lỗi của từng ô; null = hợp lệ.
    [HttpGet]
    public async Task<IActionResult> KiemTraMaMon(int id, string? maMon, string? maVach, string? loaiMon, string? loaiDoUong)
    {
        maMon = KiemTraUtil.ChuanHoa(maMon, 50);
        maVach = KiemTraUtil.ChuanHoa(maVach, 50);
        string? loiMaMon = null, loiMaVach = null;
        if (maMon.Length > 0)
        {
            var trung = await db.MonAns.AsNoTracking().Where(x => x.MaMon == maMon && x.Id != id)
                .Select(x => new { x.Ten, x.DangBan }).FirstOrDefaultAsync();
            if (trung != null)
                loiMaMon = $"Mã {maMon} đã dùng cho món \"{trung.Ten}\"" + (trung.DangBan ? "." : " (đã xóa khỏi danh mục bán).");
        }
        if (maVach.Length > 0 && MaMonUtil.ChoNhapMaVach(loaiMon, loaiDoUong))
        {
            if (!MaMonUtil.HopLe(maVach))
                loiMaVach = "Mã vạch phải là EAN-8, UPC-A hoặc EAN-13 (8, 12 hoặc 13 chữ số, đúng số kiểm tra).";
            else
            {
                var trung = await db.MonAns.AsNoTracking().Where(x => x.MaVach == maVach && x.Id != id).Select(x => x.Ten).FirstOrDefaultAsync();
                if (trung != null) loiMaVach = $"Mã vạch này đã dùng cho món \"{trung}\".";
            }
        }
        return Json(new { maMon = loiMaMon, maVach = loiMaVach });
    }

    // Mã món gợi ý khi bấm Thêm (MON + số tiếp theo).
    [HttpGet]
    public async Task<IActionResult> MaMonTiepTheo() => Json(new { ma = await MaMonUtil.MaTiepTheoAsync(db) });

    // Popup Thêm món mở từ Website khách hàng › Trang thực đơn (quayVe=website): lưu xong quay lại trang đó
    // và mở sẵn bước "Đưa món lên web" cho món vừa tạo; còn lại về Danh mục › Thực đơn như trước.
    private IActionResult VeSauLuuMon(int? monId = null) =>
        Request.HasFormContentType && Request.Form["quayVe"] == "website"
            ? RedirectToAction("Index", "WebsiteKhach", new { muc = "thuc-don", chonMon = monId })
            : RedirectToAction("ThucDon", "QuanLy");

    // Lưu popup Thêm/Sửa món cùng các cấu hình trực thuộc trong một giao dịch.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuMon(int id, string ten, string nhom, decimal gia,
        string khuCheBien, string donVi, string loaiMon, string? loaiDoUong, string? loaiCombo,
        string? maMon, string? tenNgonNguKhac, string? maVach, int thuTuHienThi, bool laMonDacTrung,
        bool thayDoiTheoThoiGia, bool khongHienThiTrenThucDon,
        bool xoaAnh, bool luuVaThem, string? moTa, IFormFile? anhMoi,
        int[]? thanhPhanIds, int[]? soLuongThanhPhan, string[]? donViChuyenDoi, decimal[]? tyLeChuyenDoi,
        string[]? soThichPhucVu, decimal[]? giaSoThich, int[]? nguyenLieuId, decimal[]? soLuongDinhLuong,
        string[]? tenKhungGio, TimeOnly[]? tuGio, TimeOnly[]? denGio, decimal[]? giaKhungGio, string[]? donViDinhLuong = null, bool ngungBan = false)
    {
        ten = KiemTraUtil.ChuanHoa(ten, 120);
        nhom = KiemTraUtil.ChuanHoa(nhom, 60);
        donVi = KiemTraUtil.ChuanHoa(donVi, 30);
        maMon = KiemTraUtil.ChuanHoa(maMon, 50);
        maVach = KiemTraUtil.ChuanHoa(maVach, 50);
        if (ten.Length == 0 || nhom.Length == 0 || donVi.Length == 0 || gia < 0 || thuTuHienThi < 0 ||
            !new[] { "Món ăn", "Đồ uống", "Combo", "Khác" }.Contains(loaiMon) || !new[] { "Bếp", "Bar" }.Contains(khuCheBien))
        {
            this.BaoLoi("Thông tin bắt buộc của món không hợp lệ.");
            return VeSauLuuMon();
        }
        if (maMon.Length > 0 && await db.MonAns.AnyAsync(x => x.MaMon == maMon && x.Id != id))
        {
            this.BaoLoi("Mã món đã tồn tại.");
            return VeSauLuuMon();
        }
        // Mã vạch: chỉ Đồ uống đóng chai / Mặt hàng khác được nhập mã in trên bao bì; món khác luôn dùng mã EAN-13 tự sinh (MaMonUtil).
        if (!MaMonUtil.ChoNhapMaVach(loaiMon, loaiDoUong)) maVach = "";
        if (maVach.Length > 0 && !MaMonUtil.HopLe(maVach))
        {
            this.BaoLoi("Mã vạch phải là EAN-8, UPC-A hoặc EAN-13 (8, 12 hoặc 13 chữ số, đúng số kiểm tra).");
            return VeSauLuuMon();
        }
        if (maVach.Length > 0 && await db.MonAns.AnyAsync(x => x.MaVach == maVach && x.Id != id))
        {
            this.BaoLoi("Mã vạch đã tồn tại.");
            return VeSauLuuMon();
        }
        if (loaiMon == "Combo" && loaiCombo != "Cố định" && loaiCombo != "Tùy chọn")
        {
            this.BaoLoi("Vui lòng chọn loại combo cố định hoặc tùy chọn.");
            return VeSauLuuMon();
        }
        if (loaiMon == "Đồ uống" && loaiDoUong != "Pha chế" && loaiDoUong != "Đóng chai")
        {
            this.BaoLoi("Vui lòng chọn đồ uống pha chế hoặc đóng chai.");
            return VeSauLuuMon();
        }

        var dsDonVi = donViChuyenDoi ?? [];
        var dsTyLe = tyLeChuyenDoi ?? [];
        var dsSoThich = soThichPhucVu ?? [];
        var dsGiaSoThich = giaSoThich ?? [];
        var dsNguyenLieu = nguyenLieuId ?? [];
        var dsSoLuong = soLuongDinhLuong ?? [];
        var dsKhung = tenKhungGio ?? [];
        var dsTuGio = tuGio ?? [];
        var dsDenGio = denGio ?? [];
        var dsGiaKhung = giaKhungGio ?? [];
        if (dsDonVi.Length != dsTyLe.Length || dsSoThich.Length != dsGiaSoThich.Length ||
            dsNguyenLieu.Length != dsSoLuong.Length || dsKhung.Length != dsTuGio.Length ||
            dsKhung.Length != dsDenGio.Length || dsKhung.Length != dsGiaKhung.Length ||
            dsTyLe.Any(x => x <= 0) || dsGiaSoThich.Any(x => x < 0) || dsSoLuong.Any(x => x <= 0) || dsGiaKhung.Any(x => x < 0))
        {
            this.BaoLoi("Một dòng cấu hình món không hợp lệ.");
            return VeSauLuuMon();
        }
        var dsDonViSach = dsDonVi.Select(x => KiemTraUtil.ChuanHoa(x, 30)).ToArray();
        var dsSoThichSach = dsSoThich.Select(x => KiemTraUtil.ChuanHoa(x, 120)).ToArray();
        var dsKhungSach = dsKhung.Select(x => KiemTraUtil.ChuanHoa(x, 80)).ToArray();
        if (dsDonViSach.Any(string.IsNullOrWhiteSpace) || dsSoThichSach.Any(string.IsNullOrWhiteSpace) || dsKhungSach.Any(string.IsNullOrWhiteSpace) ||
            dsDonViSach.Distinct(StringComparer.OrdinalIgnoreCase).Count() != dsDonViSach.Length ||
            dsSoThichSach.Distinct(StringComparer.OrdinalIgnoreCase).Count() != dsSoThichSach.Length ||
            dsKhungSach.Distinct(StringComparer.OrdinalIgnoreCase).Count() != dsKhungSach.Length ||
            dsNguyenLieu.Distinct().Count() != dsNguyenLieu.Length || dsTuGio.Zip(dsDenGio).Any(x => x.First >= x.Second))
        {
            this.BaoLoi("Tên cấu hình, thời gian hoặc định lượng đang trùng hay không hợp lệ.");
            return VeSauLuuMon();
        }
        var duocDinhLuong = loaiMon == "Món ăn" || (loaiMon == "Đồ uống" && loaiDoUong == "Pha chế");
        if (!duocDinhLuong && dsNguyenLieu.Length > 0)
        {
            this.BaoLoi("Loại món này không có định lượng nguyên vật liệu.");
            return VeSauLuuMon();
        }
        if (dsNguyenLieu.Length > 0 && await db.NguyenVatLieux.CountAsync(x => dsNguyenLieu.Contains(x.Id)) != dsNguyenLieu.Length)
        {
            this.BaoLoi("Có nguyên liệu không tồn tại trong danh mục.");
            return VeSauLuuMon();
        }
        // Định lượng nhập theo đơn vị người dùng chọn (Gram, Kg...): quy về ĐVT chính của nguyên vật liệu để tính kho, giá vốn.
        var dsDonViDl = donViDinhLuong ?? [];
        var nvlDinhLuong = await db.NguyenVatLieux.Where(x => dsNguyenLieu.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var cdDinhLuong = (await db.DonViChuyenDoiNguyenLieus.Where(x => dsNguyenLieu.Contains(x.NguyenVatLieuId)).ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var dinhLuongMoi = new List<DinhLuongMon>();
        try
        {
            for (var i = 0; i < dsNguyenLieu.Length; i++)
            {
                var nl = nvlDinhLuong[dsNguyenLieu[i]];
                var dvNhap = i < dsDonViDl.Length && !string.IsNullOrWhiteSpace(dsDonViDl[i]) ? KiemTraUtil.ChuanHoa(dsDonViDl[i], 30) : nl.DonVi;
                dinhLuongMoi.Add(new DinhLuongMon
                {
                    NguyenVatLieuId = nl.Id, DonViNhap = dvNhap, SoLuongNhap = dsSoLuong[i],
                    SoLuong = QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.VeDonViChinh(dsSoLuong[i], dvNhap, nl.DonVi, cdDinhLuong[nl.Id])
                });
            }
        }
        catch (ArgumentException ex) { this.BaoLoi("Định lượng nguyên vật liệu: " + ex.Message); return VeSauLuuMon(); }
        if (dinhLuongMoi.Any(x => x.SoLuong <= 0)) { this.BaoLoi("Số lượng định lượng sau quy đổi phải lớn hơn 0."); return VeSauLuuMon(); }
        var dsCombo = thanhPhanIds ?? [];
        var dsSoLuongCombo = soLuongThanhPhan ?? [];
        if (dsCombo.Length != dsSoLuongCombo.Length || dsSoLuongCombo.Any(x => x <= 0) ||
            (loaiMon == "Combo" && (dsCombo.Contains(id) || dsCombo.Distinct().Count() != dsCombo.Length)))
        {
            this.BaoLoi("Danh sách thành phần combo không hợp lệ.");
            return VeSauLuuMon();
        }

        var mon = id == 0 ? new MonAn() : await db.MonAns.FindAsync(id);
        if (mon == null) return NotFound();
        string? anhDuongDan = null;
        if (anhMoi != null)
        {
            try { anhDuongDan = await TapTinUtil.LuuAnhMonAsync(anhMoi, moiTruong.WebRootPath); }
            catch (ArgumentException ex) { this.BaoLoi(ex.Message); return VeSauLuuMon(); }
        }
        mon.Ten = ten; mon.TenNgonNguKhac = KiemTraUtil.ChuanHoa(tenNgonNguKhac, 120);
        mon.MaMon = maMon.Length == 0 ? null : maMon;
        mon.LoaiMon = loaiMon; mon.LoaiDoUong = loaiMon == "Đồ uống" ? loaiDoUong : null; mon.LoaiCombo = loaiMon == "Combo" ? loaiCombo : null;
        // Mã nhập tay (đã kiểm tra ở trên) hoặc giữ mã đang có nếu còn đúng quy tắc của loại món; thiếu thì sinh sau khi có Id.
        mon.MaVach = maVach.Length > 0 ? maVach : MaMonUtil.GiuHoacBo(mon);
        mon.Nhom = nhom; mon.DonVi = donVi; mon.Gia = gia; mon.KhuCheBien = khuCheBien;
        mon.ThuTuHienThi = thuTuHienThi; mon.LaMonDacTrung = laMonDacTrung; mon.ThayDoiTheoThoiGia = thayDoiTheoThoiGia;
        mon.KhongHienThiTrenThucDon = khongHienThiTrenThucDon;
        mon.NgungBan = ngungBan;
        mon.MoTa = KiemTraUtil.ChuanHoa(moTa, 1000);
        if (anhDuongDan != null) mon.Anh = anhDuongDan; else if (xoaAnh) mon.Anh = null;
        if (id == 0) db.MonAns.Add(mon);

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await db.SaveChangesAsync();
        if (string.IsNullOrWhiteSpace(mon.MaVach))
        {
            mon.MaVach = await MaMonUtil.TaoChoMonAsync(db, mon.Id);
            await db.SaveChangesAsync();
        }

        db.DonViChuyenDoiMons.RemoveRange(await db.DonViChuyenDoiMons.Where(x => x.MonAnId == mon.Id).ToListAsync());
        db.SoThichPhucVuMons.RemoveRange(await db.SoThichPhucVuMons.Where(x => x.MonAnId == mon.Id).ToListAsync());
        db.DinhLuongMons.RemoveRange(await db.DinhLuongMons.Where(x => x.MonAnId == mon.Id).ToListAsync());
        db.GiaTheoKhungGios.RemoveRange(await db.GiaTheoKhungGios.Where(x => x.MonAnId == mon.Id).ToListAsync());
        db.ThanhPhanCombos.RemoveRange(await db.ThanhPhanCombos.Where(x => x.ComboId == mon.Id).ToListAsync());
        await db.SaveChangesAsync();

        for (var i = 0; i < dsDonViSach.Length; i++) db.DonViChuyenDoiMons.Add(new DonViChuyenDoiMon { MonAnId = mon.Id, DonVi = dsDonViSach[i], TyLeQuyDoi = dsTyLe[i] });
        for (var i = 0; i < dsSoThichSach.Length; i++) db.SoThichPhucVuMons.Add(new SoThichPhucVuMon { MonAnId = mon.Id, Ten = dsSoThichSach[i], GiaDieuChinh = dsGiaSoThich[i] });
        // Định lượng: lưu số lượng theo ĐVT chính + đơn vị người dùng đã chọn. Giá vốn món tự cập nhật theo giá vốn các NVL thành phần.
        foreach (var dl in dinhLuongMoi) { dl.MonAnId = mon.Id; db.DinhLuongMons.Add(dl); }
        if (dinhLuongMoi.Count > 0)
        {
            var giaVonNvl = await QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.LayGiaVonAsync(db);
            mon.GiaVon = Math.Round(dinhLuongMoi.Sum(x => x.SoLuong * giaVonNvl.GetValueOrDefault(x.NguyenVatLieuId)), 0);
        }
        if (thayDoiTheoThoiGia) for (var i = 0; i < dsKhungSach.Length; i++) db.GiaTheoKhungGios.Add(new GiaTheoKhungGio { MonAnId = mon.Id, TenKhungGio = dsKhungSach[i], TuGio = dsTuGio[i], DenGio = dsDenGio[i], GiaBan = dsGiaKhung[i] });
        if (loaiMon == "Combo" && dsCombo.Length > 0)
        {
            if (dsCombo.Contains(mon.Id) || await db.MonAns.CountAsync(x => dsCombo.Contains(x.Id) && x.LoaiMon != "Combo" && x.DangBan) != dsCombo.Length)
            {
                this.BaoLoi("Combo chỉ được chứa món ăn hoặc đồ uống đang kinh doanh.");
                return VeSauLuuMon();
            }
            for (var i = 0; i < dsCombo.Length; i++) db.ThanhPhanCombos.Add(new ThanhPhanCombo { ComboId = mon.Id, MonThanhPhanId = dsCombo[i], SoLuong = dsSoLuongCombo[i], ChoTuyChon = loaiCombo == "Tùy chọn" });
        }
        // Đồ uống đóng chai / Mặt hàng khác / Bán thành phẩm: tự có nguyên vật liệu tương ứng trong Danh mục › Nguyên vật liệu.
        await QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.DongBoMonAsync(db, mon);
        // Thứ tự món trong nhóm không trùng: món vừa lưu giữ số đã nhập, các món đang giữ số đó trở xuống lùi 1.
        var dsDoiThuTu = await ThuTuUtil.GiaiTrungMonAsync(db, mon.Nhom, [mon]);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", (id == 0 ? "Thêm " : "Sửa ") + ten
            + (dsDoiThuTu.Count > 0 ? $"; dời thứ tự: {ThuTuUtil.MoTa(dsDoiThuTu)}" : ""));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã lưu thông tin món " + ten + "." + (dsDoiThuTu.Count > 0 ? $" Đã dời thứ tự trong nhóm: {ThuTuUtil.MoTa(dsDoiThuTu)}." : ""));
        if (luuVaThem) TempData["MoLaiThem"] = true;
        return VeSauLuuMon(mon.Id);
    }

    // Xem trước khi lưu món: đặt thứ tự này thì những món nào trong nhóm sẽ lùi xuống (để popup xác nhận nói rõ).
    [HttpGet]
    public async Task<IActionResult> XemTruocThuTuMon(int id, string? nhom, int thuTu, string? ten)
    {
        var nhomSach = KiemTraUtil.ChuanHoa(nhom, 60);
        if (nhomSach.Length == 0) return Json(new { dong = Array.Empty<object>(), moTa = "" });
        var doi = await ThuTuUtil.XemTruocMonAsync(db, id, nhomSach, thuTu, KiemTraUtil.ChuanHoa(ten, 120));
        return Json(new { dong = doi.Select(x => new { ten = x.Ten, cu = x.Cu, moi = x.Moi }), moTa = ThuTuUtil.MoTa(doi) });
    }

    // Đánh lại thứ tự món 1, 2, 3... trong từng nhóm (chỉ món đang bán), giữ đúng thứ tự đang hiển thị.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DanhLaiThuTuMon()
    {
        var dsMon = await db.MonAns.Where(x => x.DangBan).ToListAsync();
        var soDoi = 0;
        foreach (var nhom in dsMon.GroupBy(x => x.Nhom))
            soDoi += ThuTuUtil.DanhLai(nhom, x => x.ThuTuHienThi, (x, v) => x.ThuTuHienThi = v, x => x.Ten).Count;
        if (soDoi == 0) { this.ThanhCong("Thứ tự món trong các nhóm đã liên tục 1, 2, 3..., không cần đánh lại."); return RedirectToAction("ThucDon", "QuanLy"); }
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", $"Đánh lại thứ tự món trong nhóm: {soDoi} món");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã đánh lại thứ tự {soDoi} món (1, 2, 3... trong từng nhóm).");
        return RedirectToAction("ThucDon", "QuanLy");
    }

    // Nhân bản món đã chọn để quản lý tạo món tương tự mà không nhập lại toàn bộ thông tin.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhanBanMon(int id)
    {
        var mon = await db.MonAns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.DangBan);
        if (mon == null)
        {
            this.BaoLoi("Không tìm thấy món cần nhân bản.");
            return RedirectToAction("ThucDon", "QuanLy");
        }

        var maGoc = string.IsNullOrWhiteSpace(mon.MaMon) ? "MON" + mon.Id.ToString("000") : mon.MaMon;
        var lan = 1;
        var maSao = maGoc + "-COPY";
        while (await db.MonAns.AnyAsync(x => x.MaMon == maSao))
            maSao = maGoc + "-COPY" + (++lan);

        var banSao = new MonAn
        {
            Ten = mon.Ten + " - Bản sao",
            Nhom = mon.Nhom,
            Gia = mon.Gia,
            DonVi = mon.DonVi,
            Anh = mon.Anh,
            KhuCheBien = mon.KhuCheBien,
            DangBan = true,
            HetMon = false,
            MaMon = maSao,
            TenNgonNguKhac = mon.TenNgonNguKhac,
            // Bản sao đứng ngay sau món gốc; các món phía sau lùi 1 (ThuTuUtil).
            ThuTuHienThi = mon.ThuTuHienThi + 1,
            LoaiMon = mon.LoaiMon,
            LoaiDoUong = mon.LoaiDoUong,
            MoTa = mon.MoTa,
            LoaiCombo = mon.LoaiCombo,
            LaMonDacTrung = mon.LaMonDacTrung,
            GiaVon = mon.GiaVon,
            ThayDoiTheoThoiGia = mon.ThayDoiTheoThoiGia,
            DieuChinhGiaTuDo = mon.DieuChinhGiaTuDo,
            NhomNganhNghe = mon.NhomNganhNghe,
            KhongHienThiTrenThucDon = mon.KhongHienThiTrenThucDon,
            NgungBan = false,
            LaBanThanhPham = mon.LaBanThanhPham
        };

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        db.MonAns.Add(banSao);
        await ThuTuUtil.GiaiTrungMonAsync(db, banSao.Nhom, [banSao]);
        await db.SaveChangesAsync();
        // Bản sao có mã vạch nội bộ riêng (mã vạch không được trùng, kể cả mã in trên bao bì của món gốc).
        banSao.MaVach = await MaMonUtil.TaoChoMonAsync(db, banSao.Id);
        await db.SaveChangesAsync();

        // Sao chép thành phần combo và định lượng để bản sao có thể dùng ngay.
        var thanhPhans = await db.ThanhPhanCombos.AsNoTracking().Where(x => x.ComboId == mon.Id).ToListAsync();
        foreach (var thanhPhan in thanhPhans)
            db.ThanhPhanCombos.Add(new ThanhPhanCombo
            {
                ComboId = banSao.Id,
                MonThanhPhanId = thanhPhan.MonThanhPhanId,
                SoLuong = thanhPhan.SoLuong,
                ChoTuyChon = thanhPhan.ChoTuyChon
            });
        var dinhLuongs = await db.DinhLuongMons.AsNoTracking().Where(x => x.MonAnId == mon.Id).ToListAsync();
        foreach (var dinhLuong in dinhLuongs)
            db.DinhLuongMons.Add(new DinhLuongMon
            {
                MonAnId = banSao.Id,
                NguyenVatLieuId = dinhLuong.NguyenVatLieuId,
                SoLuong = dinhLuong.SoLuong
            });
        var donViChuyenDoi = await db.DonViChuyenDoiMons.AsNoTracking().Where(x => x.MonAnId == mon.Id).ToListAsync();
        foreach (var donVi in donViChuyenDoi)
            db.DonViChuyenDoiMons.Add(new DonViChuyenDoiMon { MonAnId = banSao.Id, DonVi = donVi.DonVi, TyLeQuyDoi = donVi.TyLeQuyDoi });
        var soThichPhucVu = await db.SoThichPhucVuMons.AsNoTracking().Where(x => x.MonAnId == mon.Id).ToListAsync();
        foreach (var soThich in soThichPhucVu)
            db.SoThichPhucVuMons.Add(new SoThichPhucVuMon { MonAnId = banSao.Id, Ten = soThich.Ten, GiaDieuChinh = soThich.GiaDieuChinh });
        var giaKhungGio = await db.GiaTheoKhungGios.AsNoTracking().Where(x => x.MonAnId == mon.Id).ToListAsync();
        foreach (var khungGio in giaKhungGio)
            db.GiaTheoKhungGios.Add(new GiaTheoKhungGio { MonAnId = banSao.Id, TenKhungGio = khungGio.TenKhungGio, TuGio = khungGio.TuGio, DenGio = khungGio.DenGio, GiaBan = khungGio.GiaBan });

        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", "Nhân bản " + mon.Ten + " thành " + banSao.Ten);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã nhân bản món " + mon.Ten + ".");
        return RedirectToAction("ThucDon", "QuanLy");
    }

    // Xóa khỏi danh mục bán theo kiểu mềm để không làm mất chi tiết hóa đơn đã phát sinh.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaMon(int id)
    {
        var mon = await db.MonAns.FirstOrDefaultAsync(x => x.Id == id && x.DangBan);
        if (mon == null)
        {
            this.BaoLoi("Không tìm thấy món cần xóa.");
            return RedirectToAction("ThucDon", "QuanLy");
        }

        mon.DangBan = false;
        mon.HetMon = false;
        // Nguyên vật liệu đồng bộ từ món này chuyển sang Ngừng theo dõi (giữ lại vì có thể đã phát sinh kho).
        await QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.DongBoMonAsync(db, mon);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", "Xóa khỏi danh mục bán: " + mon.Ten);
        await db.SaveChangesAsync();
        this.ThanhCong("Đã xóa món khỏi danh mục bán. Lịch sử đơn hàng vẫn được bảo toàn.");
        return RedirectToAction("ThucDon", "QuanLy");
    }

    private const string LoaiXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    // Tải file mẫu nhập khẩu thực đơn theo bố cục CUKCUK (có định dạng, ô sổ xuống, công thức kiểm tra, ví dụ mẫu).
    [HttpGet]
    public async Task<IActionResult> XuatMauThucDon()
    {
        var danhSach = await NhapThucDonUtil.LayDanhSachMauAsync(db);
        return File(MauThucDonUtil.TaoFile(danhSach), LoaiXlsx, "Enkanomiya_MauNhapKhauThucDon.xlsx");
    }

    // Xuất thực đơn đang kinh doanh theo đúng mẫu nhập khẩu, sửa xong có thể nhập lại để cập nhật.
    [HttpGet]
    public async Task<IActionResult> XuatThucDonExcel()
    {
        var danhSach = await NhapThucDonUtil.LayDanhSachMauAsync(db);
        var dong = await NhapThucDonUtil.TaoDongXuatAsync(db);
        return File(MauThucDonUtil.TaoFile(danhSach, dong), LoaiXlsx, $"Enkanomiya_ThucDon_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    // Bước 1 nhập khẩu: đọc file (.xlsx, .xls, .csv...), kiểm tra và trả bảng xem trước. Chưa lưu gì vào CSDL.
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> XemTruocNhapThucDon(IFormFile? tepExcel, string? khiTrung)
    {
        try
        {
            var soExcel = await DocExcelUtil.DocAsync(tepExcel);
            var duLieu = MauThucDonUtil.Doc(soExcel);
            if (duLieu.Dong.Count == 0)
                return Json(new { thanhCong = false, thongBao = $"Trang \"{duLieu.TenTrang}\" chưa có dòng dữ liệu nào bên dưới dòng tiêu đề." });
            // khiTrung: chế độ chọn ở bước 1 (Cập nhật / Ghi đè / Bỏ qua).
            var keHoach = await NhapThucDonUtil.LapKeHoachAsync(db, duLieu, new NhapThucDonUtil.LuaChonNhap { CheDo = khiTrung });
            keHoach.TenFile = Path.GetFileName(tepExcel!.FileName);
            keHoach.Token = NhapThucDonUtil.LuuTam(NguoiDungHienTai, keHoach.TenFile, duLieu);
            return Json(new { thanhCong = true, keHoach });
        }
        catch (ArgumentException ex) { return Json(new { thanhCong = false, thongBao = ex.Message }); }
        catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException or System.Xml.XmlException or OverflowException)
        {
            return Json(new { thanhCong = false, thongBao = "Không đọc được file: file có thể bị hỏng hoặc không đúng định dạng Excel. Vui lòng mở file bằng Excel, lưu lại rồi thử lại." });
        }
    }

    // Tính lại bảng xem trước khi người dùng đổi lựa chọn loại/nhóm (vẫn chưa lưu).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TinhLaiNhapThucDon(string? token, string? luaChon)
    {
        var tam = NhapThucDonUtil.LayTam(token, NguoiDungHienTai);
        if (tam == null) return Json(new { thanhCong = false, hetHan = true, thongBao = "Phiên xem trước đã hết hạn. Vui lòng chọn lại file." });
        var keHoach = await NhapThucDonUtil.LapKeHoachAsync(db, tam.Value.Doc, DocLuaChon(luaChon));
        keHoach.Token = token!; keHoach.TenFile = tam.Value.TenFile;
        return Json(new { thanhCong = true, keHoach });
    }

    // Bước 2 nhập khẩu: kiểm tra lại với dữ liệu mới nhất rồi lưu các món hợp lệ trong một giao dịch (nhập một phần như CUKCUK).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanNhapThucDon(string? token, string? luaChon)
    {
        var tam = NhapThucDonUtil.LayTam(token, NguoiDungHienTai);
        if (tam == null) return Json(new { thanhCong = false, hetHan = true, thongBao = "Phiên xem trước đã hết hạn. Vui lòng chọn lại file." });
        if (tam.Value.DaLuu) return Json(new { thanhCong = false, thongBao = "Dữ liệu của file này đã được nhập. Vui lòng chọn file khác nếu cần nhập tiếp." });
        var ketQua = await NhapThucDonUtil.LuuAsync(db, tam.Value.Doc, DocLuaChon(luaChon), NhanVienId);
        if (ketQua.ThanhCong)
        {
            // Giữ file các dòng lỗi để người dùng tải ở bước Kết quả (dữ liệu sau khi lưu đã khác lúc xem trước).
            byte[]? fileLoi = null;
            if (ketQua.SoLoi > 0 && ketQua.KeHoach != null)
            {
                var danhSach = await NhapThucDonUtil.LayDanhSachMauAsync(db);
                fileLoi = MauThucDonUtil.TaoFile(danhSach, NhapThucDonUtil.TaoDongLoi(ketQua.KeHoach, tam.Value.Doc), TieuDeFileLoi);
            }
            NhapThucDonUtil.DanhDauDaLuu(token!, fileLoi);
            // Món đóng chai / mặt hàng khác vừa nhập: tạo nguyên vật liệu tương ứng ngay, không chờ khởi động lại.
            await QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.DongBoTatCaAsync(db);
            this.ThanhCong(ketQua.ThongBao);
            return Json(new { thanhCong = true, thongBao = ketQua.ThongBao, soMoi = ketQua.SoMoi, soCapNhat = ketQua.SoCapNhat,
                soBoQua = ketQua.SoBoQua, soLoi = ketQua.SoLoi, soNhomMoi = ketQua.SoNhomMoi, coFileLoi = fileLoi != null });
        }
        if (ketQua.KeHoach != null) { ketQua.KeHoach.Token = token!; ketQua.KeHoach.TenFile = tam.Value.TenFile; }
        return Json(new { thanhCong = false, thongBao = ketQua.ThongBao, keHoach = ketQua.KeHoach });
    }

    private const string TieuDeFileLoi = "CÁC DÒNG NHẬP KHẨU KHÔNG THÀNH CÔNG – sửa theo cột “Nguyên nhân lỗi” rồi nhập lại file này";

    // Tải file các dòng nhập không thành công (đúng mẫu, có cột Nguyên nhân lỗi) để sửa rồi nhập lại.
    [HttpGet]
    public async Task<IActionResult> TaiFileLoiNhapThucDon(string? token, string? luaChon)
    {
        var tam = NhapThucDonUtil.LayTam(token, NguoiDungHienTai);
        if (tam == null) { this.BaoLoi("Phiên nhập khẩu đã hết hạn, không còn file các dòng lỗi."); return RedirectToAction("ThucDon", "QuanLy"); }
        var tenFile = $"Enkanomiya_NhapKhauLoi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        if (tam.Value.FileLoi != null) return File(tam.Value.FileLoi, LoaiXlsx, tenFile);
        var keHoach = await NhapThucDonUtil.LapKeHoachAsync(db, tam.Value.Doc, DocLuaChon(luaChon));
        var dong = NhapThucDonUtil.TaoDongLoi(keHoach, tam.Value.Doc);
        if (dong.Count == 0) { this.ThanhCong("File không có dòng nào lỗi."); return RedirectToAction("ThucDon", "QuanLy"); }
        var danhSach = await NhapThucDonUtil.LayDanhSachMauAsync(db);
        return File(MauThucDonUtil.TaoFile(danhSach, dong, TieuDeFileLoi), LoaiXlsx, tenFile);
    }

    private string NguoiDungHienTai => User.Identity?.Name ?? NhanVienId.ToString();

    private static NhapThucDonUtil.LuaChonNhap DocLuaChon(string? luaChon)
    {
        if (string.IsNullOrWhiteSpace(luaChon)) return new();
        try { return System.Text.Json.JsonSerializer.Deserialize<NhapThucDonUtil.LuaChonNhap>(luaChon, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) ?? new(); }
        catch (System.Text.Json.JsonException) { return new(); }
    }

    // Kiểm tra toàn bộ dòng trước khi nhập; lỗi ở một dòng thì không nhập một phần.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapThucDonExcel(IFormFile tepExcel)
    {
        List<ExcelUtil.DongMon> cacDong;
        try { cacDong = await ExcelUtil.DocFileAsync(tepExcel); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException)
        {
            this.BaoLoi(ex.Message);
            return RedirectToAction("ThucDon", "QuanLy");
        }
        if (cacDong.Count == 0)
        {
            this.BaoLoi("File không có dòng dữ liệu để nhập.");
            return RedirectToAction("ThucDon", "QuanLy");
        }
        var maDaCo = await db.MonAns.Where(x => x.MaMon != null)
            .Select(x => x.MaMon!).ToListAsync();
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < cacDong.Count; i++)
        {
            var m = cacDong[i];
            if (string.IsNullOrWhiteSpace(m.Ten) || string.IsNullOrWhiteSpace(m.MaMon) || m.Gia < 0 ||
                !new[] { "Món ăn", "Đồ uống", "Khác" }.Contains(m.LoaiMon) ||
                !new[] { "Bếp", "Bar" }.Contains(m.KhuCheBien) ||
                maDaCo.Contains(m.MaMon) || !maTrongFile.Add(m.MaMon))
            {
                this.BaoLoi("Dữ liệu sai hoặc trùng mã món ở dòng " + (i + 2) + ". Không nhập bất kỳ dòng nào.");
                return RedirectToAction("ThucDon", "QuanLy");
            }
        }
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var m in cacDong)
            db.MonAns.Add(new MonAn
            {
                Ten = KiemTraUtil.ChuanHoa(m.Ten, 120),
                MaMon = KiemTraUtil.ChuanHoa(m.MaMon, 50),
                Nhom = KiemTraUtil.ChuanHoa(m.Nhom, 60),
                DonVi = KiemTraUtil.ChuanHoa(m.DonVi, 30),
                Gia = m.Gia,
                LoaiMon = m.LoaiMon,
                LoaiDoUong = m.LoaiMon == "Đồ uống" ? m.LoaiDoUong : null,
                KhuCheBien = m.KhuCheBien
            });
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThucDon", "Nhập Excel: " + cacDong.Count + " món");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã nhập " + cacDong.Count + " món từ Excel.");
        return RedirectToAction("ThucDon", "QuanLy");
    }

    // Tra cứu thành phần đã cấu hình của combo để điền lại khi sửa.
    [HttpGet]
    public async Task<IActionResult> ThanhPhanCombo(int comboId)
    {
        var danhSach = await db.ThanhPhanCombos.Where(x => x.ComboId == comboId)
            .Select(x => new { x.MonThanhPhanId, x.SoLuong }).ToListAsync();
        return Json(danhSach);
    }

    // Sơ đồ bàn lưu tọa độ và tên bàn trong database, không chỉ kéo thả tạm thời.
    [HttpGet]
    // Hiển thị sơ đồ bàn theo trạng thái và khu vực.
    public async Task<IActionResult> SoDo(string? khu)
    {
        ViewBag.Khu = string.IsNullOrWhiteSpace(khu) ? "T1" : khu;
        ViewBag.KhuVucs = await db.KhuVucNhaHangs.OrderBy(x => x.Tang).ThenBy(x => x.Ten).ToListAsync();
        // Gồm cả bàn của Order đã ghép khi Order chính còn mở.
        var dangSuDung = await GhepOrderUtil.DonChiemBan(db).Where(x => x.TrangThai == "Đang phục vụ" || x.TrangThai == "Đã ghép")
            .Select(x => x.BanAnId!.Value).Distinct().ToListAsync();
        var daDat = await db.DatChos.Where(x => x.BanAnId != null &&
            x.GioDen >= DateTime.Now.AddHours(-1) && x.GioDen <= DateTime.Now.AddHours(3) &&
            x.TrangThai != "Hủy")
            .Select(x => x.BanAnId!.Value).Distinct().ToListAsync();
        ViewBag.BanDangDung = dangSuDung;
        ViewBag.BanDaDat = daDat;
        return View(await db.BanAns.OrderBy(x => x.Tang).ThenBy(x => x.SoBan).ToListAsync());
    }

    // Thêm khu vực riêng, cho phép thiết lập vị trí bàn sau khi tạo.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuKhuVuc(string ten, int tang)
    {
        ten = KiemTraUtil.ChuanHoa(ten, 30);
        if (ten.Length == 0 || tang < 1 || tang > 50 ||
            await db.KhuVucNhaHangs.AnyAsync(x => x.Ten == ten))
        {
            this.BaoLoi("Tên khu vực không hợp lệ hoặc đã tồn tại.");
            return RedirectToAction(nameof(SoDo));
        }
        db.KhuVucNhaHangs.Add(new KhuVucNhaHang { Ten = ten, Tang = tang });
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDo", "Tạo khu vực " + ten);
        await db.SaveChangesAsync();
        this.ThanhCong("Đã thêm khu vực " + ten + ".");
        return RedirectToAction(nameof(SoDo), new { khu = ten });
    }

    // Tạo/sửa bàn; kiểm tra số bàn duy nhất trong tầng.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuBan(int id, int soBan, int tang, int soCho,
        string khuVuc, string hinhDang = "Vuong")
    {
        if (soBan <= 0 || tang <= 0 || soCho <= 0 || soCho > 30 ||
            !new[] { "Vuong", "Tron", "ChuNhat" }.Contains(hinhDang))
        {
            this.BaoLoi("Số bàn, tầng, sức chứa hoặc hình dạng không hợp lệ.");
            return RedirectToAction(nameof(SoDo));
        }
        if (await db.BanAns.AnyAsync(x => x.Tang == tang && x.SoBan == soBan && x.Id != id))
        {
            this.BaoLoi("Số bàn đã tồn tại trong tầng này.");
            return RedirectToAction(nameof(SoDo));
        }
        var khuVucDaCo = await db.KhuVucNhaHangs
            .SingleOrDefaultAsync(x => x.Ten == khuVuc && x.Tang == tang);
        if (khuVucDaCo == null)
        {
            this.BaoLoi("Khu vực hoặc tầng chưa được khai báo.");
            return RedirectToAction(nameof(SoDo));
        }
        var ban = id == 0 ? new BanAn() : await db.BanAns.FindAsync(id);
        if (ban == null) return NotFound();
        ban.SoBan = soBan;
        ban.Tang = tang;
        ban.SoCho = soCho;
        ban.KhuVuc = KiemTraUtil.ChuanHoa(khuVuc, 30);
        ban.KhuVucId = khuVucDaCo.Id;
        ban.HinhDang = hinhDang;
        if (id == 0) db.BanAns.Add(ban);
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDo", (id == 0 ? "Thêm " : "Sửa ") + "bàn " + soBan);
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu thông tin bàn " + soBan + ".");
        return RedirectToAction(nameof(SoDo), new { khu = ban.KhuVuc });
    }

    // API AJAX cập nhật tọa độ khi Quản lý thả bàn trên sơ đồ.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuViTriBan(int id, double toaDoX, double toaDoY)
    {
        if (double.IsNaN(toaDoX) || double.IsInfinity(toaDoX) ||
            double.IsNaN(toaDoY) || double.IsInfinity(toaDoY) ||
            toaDoX < 0 || toaDoX > 94 || toaDoY < 0 || toaDoY > 90)
            return BadRequest(new { thanhCong = false, thongBao = "Vị trí bàn không hợp lệ." });

        var ban = await db.BanAns.FindAsync(id);
        if (ban == null) return NotFound();
        ban.ToaDoX = toaDoX;
        ban.ToaDoY = toaDoY;
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDo", "Chuyển vị trí bàn " + ban.SoBan);
        await db.SaveChangesAsync();
        return Json(new { thanhCong = true, thongBao = "Đã lưu vị trí bàn " + ban.SoBan + "." });
    }

    // Danh mục nhân viên với nhiều quyền, thông tin liên hệ và trạng thái.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuNhanVien(int id, string tenDangNhap, string hoTen,
        string? dienThoai, string? email, string[] vaiTros, string? matKhau)
    {
        var vaiTroChoPhep = new[] { "LeTan", "PhucVu", "Bep", "ChayBan", "ThuNgan", "QuanLy" };
        vaiTros = (vaiTros ?? Array.Empty<string>()).Distinct().ToArray();
        if (vaiTros.Any(x => !vaiTroChoPhep.Contains(x)))
        {
            this.BaoLoi("Danh sách quyền có vai trò không được hệ thống cho phép.");
            return RedirectToAction("NhanVien", "QuanLy");
        }
        tenDangNhap = KiemTraUtil.ChuanHoa(tenDangNhap, 60);
        hoTen = KiemTraUtil.ChuanHoa(hoTen, 100);
        if (tenDangNhap.Length == 0 || hoTen.Length == 0 || vaiTros.Length == 0 ||
            !KiemTraUtil.DienThoaiHopLe(dienThoai) ||
            (id == 0 && (matKhau?.Length ?? 0) < 10) ||
            (!string.IsNullOrEmpty(matKhau) && matKhau.Length < 10))
        {
            this.BaoLoi("Thông tin nhân viên, quyền hoặc mật khẩu chưa hợp lệ.");
            return RedirectToAction("NhanVien", "QuanLy");
        }
        if (await db.NhanViens.AnyAsync(x => x.TenDangNhap == tenDangNhap && x.Id != id))
        {
            this.BaoLoi("Tên đăng nhập đã được sử dụng.");
            return RedirectToAction("NhanVien", "QuanLy");
        }

        var nv = id == 0 ? new NhanVien() : await db.NhanViens.FindAsync(id);
        if (nv == null) return NotFound();
        if (nv.Id == NhanVienId && !vaiTros.Contains("QuanLy"))
        {
            this.BaoLoi("Không được bỏ quyền Quản lý của tài khoản đang đăng nhập.");
            return RedirectToAction("NhanVien", "QuanLy");
        }
        nv.TenDangNhap = tenDangNhap;
        nv.HoTen = hoTen;
        nv.DienThoai = KiemTraUtil.ChuanHoa(dienThoai, 30);
        nv.Email = KiemTraUtil.ChuanHoa(email, 100);
        nv.VaiTro = vaiTros.Contains("QuanLy") ? "QuanLy" : vaiTros[0];
        if (!string.IsNullOrEmpty(matKhau)) nv.MatKhauHash = MatKhauService.TaoHash(matKhau);
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        if (id == 0) db.NhanViens.Add(nv);
        await db.SaveChangesAsync();
        db.NhanVienVaiTros.RemoveRange(await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id).ToListAsync());
        foreach (var role in vaiTros) db.NhanVienVaiTros.Add(new NhanVienVaiTro { NhanVienId = nv.Id, VaiTro = role });
        KhoUtil.GhiNhatKy(db, NhanVienId, "NhanVien", "Cập nhật quyền nhân viên " + nv.TenDangNhap);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong("Đã lưu nhân viên và phân quyền.");
        return RedirectToAction("NhanVien", "QuanLy");
    }

    // Cấu hình thông tin công khai cho một nhà hàng duy nhất.
    // Đã gộp vào Thiết lập hệ thống › Thiết lập chung › Thông tin chung (khối "Hiển thị trên website khách hàng").
    [HttpGet]
    public IActionResult CauHinh() => RedirectToAction("Index", "ThietLapHeThong", new { tab = "thong-tin-chung" });

    // Lưu cấu hình khi người quản lý đã xác nhận, không mở rộng sang kê khai thuế.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuCauHinh(string ten, string? diaChi,
        string? dienThoai, string? email, string? gioMo, string? gioDong,
        string? gioiThieu)
    {
        ten = KiemTraUtil.ChuanHoa(ten, 120);
        if (ten.Length == 0 || !KiemTraUtil.DienThoaiHopLe(dienThoai))
        {
            this.BaoLoi("Tên nhà hàng hoặc số điện thoại không hợp lệ.");
            return RedirectToAction(nameof(CauHinh));
        }
        var ch = await db.CauHinhNhaHangs.FindAsync(1);
        if (ch == null) { ch = new CauHinhNhaHang { Id = 1 }; db.CauHinhNhaHangs.Add(ch); }
        ch.Ten = ten;
        ch.DiaChi = KiemTraUtil.ChuanHoa(diaChi, 250);
        ch.DienThoai = KiemTraUtil.ChuanHoa(dienThoai, 25);
        ch.Email = KiemTraUtil.ChuanHoa(email, 150);
        ch.GioMo = KiemTraUtil.ChuanHoa(gioMo, 10);
        ch.GioDong = KiemTraUtil.ChuanHoa(gioDong, 10);
        ch.GioiThieu = KiemTraUtil.ChuanHoa(gioiThieu, 2000);
        KhoUtil.GhiNhatKy(db, NhanVienId, "CauHinh", "Cập nhật thông tin nhà hàng");
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu cấu hình nhà hàng.");
        return RedirectToAction(nameof(CauHinh));
    }

    // Nhật ký phân trang giới hạn giúp tra cứu thao tác quản trị.
    [HttpGet]
    public async Task<IActionResult> NhatKy(string? tim)
    {
        var danhSach = db.NhatKyThaoTacs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(tim))
            danhSach = danhSach.Where(x => x.ChucNang.Contains(tim) || x.NoiDung.Contains(tim));
        return View(await danhSach.OrderByDescending(x => x.ThoiGian).Take(300).ToListAsync());
    }
}
