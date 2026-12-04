using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Controllers;

// Thiết lập hệ thống › Nhật ký tài khoản (gộp nhật ký truy cập): danh sách nhân viên chia theo vai trò kèm thống kê đăng nhập;
// bấm tên nhân viên mở popup chi tiết: lịch sử truy cập (phiên, thiết bị, IP, thời lượng), đăng nhập sai, thay đổi tài khoản, thao tác.
[Authorize(Policy = "ChiQuanLy")]
public class NhatKyTaiKhoanController(NhaHangDbContext db) : CoSoController
{
    private static (DateTime Tu, DateTime DenSau) Khoang(DateTime? tu, DateTime? den)
    {
        var d = (den ?? DateTime.Today).Date;
        var t = (tu ?? d.AddDays(-29)).Date;
        if (t > d) (t, d) = (d, t);
        return (t, d.AddDays(1));
    }

    private static string Ngay(DateTime? x) => x?.ToString("dd/MM/yyyy HH:mm:ss") ?? "";
    private static string ThoiLuong(TimeSpan t) =>
        t.TotalMinutes < 1 ? "dưới 1 phút" : t.TotalHours < 1 ? $"{(int)t.TotalMinutes} phút" : $"{(int)t.TotalHours} giờ {t.Minutes:00} phút";

    [HttpGet]
    public IActionResult Index() => View();

    // Danh sách nhân viên + thống kê trong kỳ; đăng nhập sai với tên không tồn tại.
    [HttpGet]
    public async Task<IActionResult> DuLieu(DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, denSau) = Khoang(tuNgay, denNgay);
        var bayGio = DateTime.Now;
        var dsNv = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync();
        var quyen = (await db.NhanVienVaiTros.AsNoTracking().ToListAsync()).ToLookup(x => x.NhanVienId, x => x.VaiTro);
        var nhatKy = await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.ThoiGian >= tu && x.ThoiGian < denSau).ToListAsync();
        // Lần đăng nhập gần nhất (mọi thời gian) để biết tài khoản lâu không dùng.
        var cuoi = (await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.SuKien == NhatKyTaiKhoan.DangNhap && x.NhanVienId != null).ToListAsync())
            .GroupBy(x => x.NhanVienId!.Value).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.ThoiGian).First());
        var theoNv = nhatKy.Where(x => x.NhanVienId != null).ToLookup(x => x.NhanVienId!.Value);
        var dong = dsNv.Select(n =>
        {
            var ds = theoNv[n.Id].ToList();
            var phien = ds.Where(x => x.SuKien == NhatKyTaiKhoan.DangNhap).ToList();
            var tong = phien.Aggregate(TimeSpan.Zero, (s, p) => s + NhatKyTaiKhoanUtil.TrangThaiPhien(p, bayGio).ThoiLuong);
            var gan = cuoi.GetValueOrDefault(n.Id);
            var dangHoatDong = cuoi.TryGetValue(n.Id, out var g2) && NhatKyTaiKhoanUtil.TrangThaiPhien(g2, bayGio).TrangThai == "Đang hoạt động";
            var vaiTro = quyen[n.Id].DefaultIfEmpty(n.VaiTro).Distinct().ToList();
            return new
            {
                id = n.Id, ma = n.MaNhanVien ?? "", ten = n.HoTen, tenDangNhap = n.TenDangNhap, dienThoai = n.DienThoai ?? "",
                vaiTro, tenVaiTro = string.Join(", ", vaiTro.Select(NhanVienUtil.TenVaiTro)), dangLamViec = n.DangLamViec,
                lanCuoi = gan == null ? "" : Ngay(gan.ThoiGian), lanCuoiSo = gan?.ThoiGian,
                thietBiCuoi = gan == null ? "" : $"{gan.ThietBi} · {gan.TrinhDuyet}",
                soDangNhap = phien.Count, soSai = ds.Count(x => x.SuKien == NhatKyTaiKhoan.DangNhapSai),
                soThayDoi = ds.Count(x => x.SuKien is not (NhatKyTaiKhoan.DangNhap or NhatKyTaiKhoan.DangNhapSai)),
                thoiGianSuDung = phien.Count == 0 ? "" : ThoiLuong(tong), giayDung = (long)tong.TotalSeconds, dangHoatDong
            };
        }).ToList();
        var la = nhatKy.Where(x => x.NhanVienId == null && x.SuKien == NhatKyTaiKhoan.DangNhapSai).OrderByDescending(x => x.ThoiGian)
            .Select(x => new { thoiGian = Ngay(x.ThoiGian), tenDangNhap = x.TenDangNhap, ip = x.DiaChiIp ?? "", thietBi = $"{x.ThietBi} · {x.TrinhDuyet} · {x.HeDieuHanh}", lyDo = x.ChiTiet ?? "" })
            .ToList();
        return Json(new { tu = tu.ToString("yyyy-MM-dd"), den = denSau.AddDays(-1).ToString("yyyy-MM-dd"), nhanVien = dong, khongXacDinh = la });
    }

    // Chi tiết một nhân viên trong kỳ (popup khi bấm tên).
    [HttpGet]
    public async Task<IActionResult> ChiTiet(int id, DateTime? tuNgay, DateTime? denNgay)
    {
        var nv = await db.NhanViens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (nv == null) return NotFound(new { thongBao = "Không tìm thấy nhân viên. Hãy bấm Nạp để tải lại." });
        var (tu, denSau) = Khoang(tuNgay, denNgay);
        var bayGio = DateTime.Now;
        var vaiTro = await db.NhanVienVaiTros.AsNoTracking().Where(x => x.NhanVienId == id).Select(x => x.VaiTro).ToListAsync();
        if (vaiTro.Count == 0) vaiTro.Add(nv.VaiTro);
        var ds = await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.NhanVienId == id && x.ThoiGian >= tu && x.ThoiGian < denSau)
            .OrderByDescending(x => x.ThoiGian).ToListAsync();
        var tenNguoi = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        var phien = ds.Where(x => x.SuKien == NhatKyTaiKhoan.DangNhap).Select(p =>
        {
            var (tt, den, tl) = NhatKyTaiKhoanUtil.TrangThaiPhien(p, bayGio);
            return new
            {
                batDau = Ngay(p.ThoiGian), ketThuc = tt == "Đang hoạt động" ? "" : Ngay(den), hoatDongCuoi = Ngay(p.HoatDongCuoi ?? p.ThoiGian),
                thoiLuong = ThoiLuong(tl), giay = (long)tl.TotalSeconds, trangThai = tt, ghiNho = p.GhiNhoDangNhap,
                ip = p.DiaChiIp ?? "", thietBi = p.ThietBi ?? "", trinhDuyet = p.TrinhDuyet ?? "", heDieuHanh = p.HeDieuHanh ?? "",
                userAgent = p.UserAgent ?? "", vaiTro = p.ChiTiet ?? ""
            };
        }).ToList();
        var sai = ds.Where(x => x.SuKien == NhatKyTaiKhoan.DangNhapSai).Select(x => new
        {
            thoiGian = Ngay(x.ThoiGian), lyDo = x.ChiTiet ?? "", ip = x.DiaChiIp ?? "", thietBi = x.ThietBi ?? "", trinhDuyet = x.TrinhDuyet ?? "", heDieuHanh = x.HeDieuHanh ?? ""
        }).ToList();
        var thayDoi = ds.Where(x => x.SuKien is not (NhatKyTaiKhoan.DangNhap or NhatKyTaiKhoan.DangNhapSai)).Select(x => new
        {
            thoiGian = Ngay(x.ThoiGian), suKien = NhatKyTaiKhoanUtil.TenSuKien(x.SuKien), maSuKien = x.SuKien, chiTiet = x.ChiTiet ?? "",
            nguoiThucHien = x.NguoiThucHienId is int n ? tenNguoi.GetValueOrDefault(n, $"#{n}") : "", ip = x.DiaChiIp ?? "", thietBi = $"{x.ThietBi} · {x.TrinhDuyet}"
        }).ToList();
        var thaoTac = await db.NhatKyThaoTacs.AsNoTracking()
            .Where(x => x.NhanVienId == id && x.ThoiGian >= tu && x.ThoiGian < denSau && x.ChucNang != "DangNhap" && x.ChucNang != "DangXuat")
            .OrderByDescending(x => x.ThoiGian).Take(300).Select(x => new { thoiGian = x.ThoiGian, chucNang = x.ChucNang, noiDung = x.NoiDung }).ToListAsync();
        var tong = phien.Sum(x => x.giay);
        var thietBiDung = ds.Where(x => x.SuKien == NhatKyTaiKhoan.DangNhap).GroupBy(x => $"{x.ThietBi} · {x.TrinhDuyet} · {x.HeDieuHanh}")
            .Select(g => new { ten = g.Key, soLan = g.Count(), lanCuoi = Ngay(g.Max(x => x.ThoiGian)) }).OrderByDescending(x => x.soLan).ToList();
        return Json(new
        {
            thongTin = new
            {
                id = nv.Id, ma = nv.MaNhanVien ?? "", ten = nv.HoTen, tenDangNhap = nv.TenDangNhap, gioiTinh = nv.GioiTinh ?? "",
                ngaySinh = nv.NgaySinh?.ToString("dd/MM/yyyy") ?? "", dienThoai = nv.DienThoai ?? "", email = nv.Email ?? "", diaChi = nv.DiaChi ?? "",
                vaiTro = string.Join(", ", vaiTro.Distinct().Select(NhanVienUtil.TenVaiTro)), dangLamViec = nv.DangLamViec,
                capNhatLuc = Ngay(nv.CapNhatLuc)
            },
            tongHop = new
            {
                soDangNhap = phien.Count, soSai = sai.Count, soThayDoi = thayDoi.Count, soThaoTac = thaoTac.Count,
                thoiGianSuDung = phien.Count == 0 ? "0 phút" : ThoiLuong(TimeSpan.FromSeconds(tong)),
                trungBinhPhien = phien.Count == 0 ? "" : ThoiLuong(TimeSpan.FromSeconds(tong / phien.Count)),
                lanCuoi = phien.FirstOrDefault()?.batDau ?? "", dangHoatDong = phien.Any(x => x.trangThai == "Đang hoạt động"),
                soIp = phien.Select(x => x.ip).Where(x => x.Length > 0).Distinct().Count()
            },
            thietBi = thietBiDung,
            phien, sai, thayDoi,
            thaoTac = thaoTac.Select(x => new { thoiGian = Ngay(x.thoiGian), x.chucNang, x.noiDung }),
            tu = tu.ToString("dd/MM/yyyy"), den = denSau.AddDays(-1).ToString("dd/MM/yyyy")
        });
    }

    // Xuất danh sách (theo kỳ) ra Excel.
    [HttpGet]
    public async Task<IActionResult> XuatExcel(DateTime? tuNgay, DateTime? denNgay)
    {
        var (tu, denSau) = Khoang(tuNgay, denNgay);
        var bayGio = DateTime.Now;
        var dsNv = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync();
        var quyen = (await db.NhanVienVaiTros.AsNoTracking().ToListAsync()).ToLookup(x => x.NhanVienId, x => x.VaiTro);
        var nhatKy = (await db.NhatKyTaiKhoans.AsNoTracking().Where(x => x.ThoiGian >= tu && x.ThoiGian < denSau && x.NhanVienId != null).ToListAsync())
            .ToLookup(x => x.NhanVienId!.Value);
        var dong = dsNv.Select(n =>
        {
            var ds = nhatKy[n.Id].ToList();
            var phien = ds.Where(x => x.SuKien == NhatKyTaiKhoan.DangNhap).OrderByDescending(x => x.ThoiGian).ToList();
            var tong = phien.Aggregate(TimeSpan.Zero, (s, p) => s + NhatKyTaiKhoanUtil.TrangThaiPhien(p, bayGio).ThoiLuong);
            return new[]
            {
                n.MaNhanVien ?? "", n.HoTen, n.TenDangNhap, string.Join(", ", quyen[n.Id].DefaultIfEmpty(n.VaiTro).Distinct().Select(NhanVienUtil.TenVaiTro)),
                n.DangLamViec ? "Đang làm việc" : "Ngừng làm việc", phien.Count.ToString(CultureInfo.InvariantCulture),
                ds.Count(x => x.SuKien == NhatKyTaiKhoan.DangNhapSai).ToString(CultureInfo.InvariantCulture), phien.Count == 0 ? "" : ThoiLuong(tong),
                phien.FirstOrDefault() is { } p ? Ngay(p.ThoiGian) : "", phien.FirstOrDefault() is { } q ? $"{q.ThietBi} · {q.TrinhDuyet} · {q.HeDieuHanh} · {q.DiaChiIp}" : ""
            };
        });
        var tep = ExcelUtil.TaoBang("Nhật ký tài khoản",
            ["Mã NV", "Họ tên", "Tên đăng nhập", "Vai trò", "Trạng thái", "Số lần đăng nhập", "Đăng nhập sai", "Thời gian sử dụng", "Đăng nhập gần nhất", "Thiết bị gần nhất"], dong);
        return File(tep, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"NhatKyTaiKhoan_{tu:yyyyMMdd}_{denSau.AddDays(-1):yyyyMMdd}.xlsx");
    }
}
