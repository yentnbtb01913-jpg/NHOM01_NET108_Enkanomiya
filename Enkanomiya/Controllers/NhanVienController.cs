using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Services;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.DiaChi;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục › Nhân viên (kiểu lưới Danh mục › Thực đơn): hồ sơ, địa chỉ 2 cấp, giấy tờ, tài khoản và phân quyền.
// Chỉ Quản lý. Nhân viên đã phát sinh dữ liệu không xóa được, chỉ chuyển Ngừng làm việc (không đăng nhập, không được chọn trên phiếu mới).
[Authorize(Policy = "ChiQuanLy")]
public class NhanVienController(NhaHangDbContext db) : CoSoController
{
    private IActionResult VeTrang(int? chon = null) => RedirectToAction(nameof(Index), chon is int c ? (object)new { chon = c } : null);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await NhanVienUtil.GanMaThieuAsync(db);
        ViewBag.PhanQuyen = await db.NhanVienVaiTros.AsNoTracking().ToListAsync();
        ViewBag.MaGoiY = await NhanVienUtil.MaTiepTheoAsync(db);
        ViewBag.NhanVienDangNhap = NhanVienId;
        return View(await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync());
    }

    // Thêm (id = 0) hoặc sửa. Lỗi thì mở lại popup với dữ liệu vừa nhập (không giữ mật khẩu).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? maNhanVien, string? hoTen, string? gioiTinh, string? ngaySinh, string? dienThoai, string? email,
        int? diaChiMaTinh, int? diaChiMaXa, string? diaChiDuongPho, string? soCccd, string? ngayCapCccd, string? noiCapCccd,
        string? tenDangNhap, string? matKhau, string[]? vaiTros, bool dangLamViec, bool luuVaThem)
    {
        var ma = KiemTraUtil.ChuanHoa(maNhanVien, 20).ToUpperInvariant();
        var ten = KiemTraUtil.ChuanHoa(hoTen, 100);
        var gt = NhanVienUtil.CacGioiTinh.Contains(gioiTinh) ? gioiTinh : null;
        var dt = KiemTraUtil.ChuanHoa(dienThoai, 30);
        var mail = KiemTraUtil.ChuanHoa(email, 100);
        var cccd = KiemTraUtil.ChuanHoa(soCccd, 20).Replace(" ", "");
        var noiCap = KiemTraUtil.ChuanHoa(noiCapCccd, 150);
        var tk = KiemTraUtil.ChuanHoa(tenDangNhap, 60);
        var dsVaiTro = (vaiTros ?? []).Distinct().ToArray();
        DateTime? DocNgay(string? s) => DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        var sinh = DocNgay(ngaySinh);
        var ngayCap = DocNgay(ngayCapCccd);

        IActionResult TraLoi(string loi, string the)
        {
            this.BaoLoi(loi);
            TempData["MoLaiNhanVien"] = JsonSerializer.Serialize(new
            {
                id, maNhanVien = ma, hoTen = ten, gioiTinh = gt ?? "", ngaySinh = ngaySinh ?? "", dienThoai = dt, email = mail,
                maTinh = diaChiMaTinh, maXa = diaChiMaXa, duongPho = diaChiDuongPho ?? "", soCccd = cccd, ngayCapCccd = ngayCapCccd ?? "", noiCapCccd = noiCap,
                tenDangNhap = tk, vaiTros = dsVaiTro, dangLamViec, the
            });
            return id > 0 ? VeTrang(id) : VeTrang();
        }

        if (ma.Length == 0) return TraLoi("Mã nhân viên là bắt buộc.", "chung");
        if (!NhanVienUtil.MaHopLe(ma)) return TraLoi("Mã nhân viên chỉ gồm chữ không dấu, chữ số và dấu . _ - (tối đa 20 ký tự).", "chung");
        if (await db.NhanViens.AnyAsync(x => x.MaNhanVien == ma && x.Id != id)) return TraLoi($"Mã nhân viên \"{ma}\" đã tồn tại.", "chung");
        if (ten.Length == 0) return TraLoi("Họ và tên là bắt buộc.", "chung");
        if (!string.IsNullOrEmpty(ngaySinh) && sinh == null) return TraLoi("Ngày sinh không hợp lệ.", "chung");
        if (sinh is DateTime s1 && (s1 > DateTime.Today.AddYears(-15) || s1 < DateTime.Today.AddYears(-100)))
            return TraLoi("Ngày sinh không hợp lệ: nhân viên phải từ đủ 15 tuổi.", "chung");
        if (!KiemTraUtil.DienThoaiHopLe(dt)) return TraLoi("Số điện thoại không hợp lệ.", "lien-he");
        if (mail.Length > 0 && !KiemTraUtil.EmailHopLe(mail)) return TraLoi("Email không hợp lệ.", "lien-he");
        // Lab 5: email dùng để nhận OTP / mật khẩu khi quên mật khẩu nên không được trùng giữa hai nhân viên.
        if (mail.Length > 0 && (await db.NhanViens.Where(x => x.Id != id && x.Email != null).Select(x => x.Email!).ToListAsync())
                .Any(x => string.Equals(x.Trim(), mail, StringComparison.OrdinalIgnoreCase)))
            return TraLoi("Email này đã dùng cho nhân viên khác (email dùng để nhận mã khi quên mật khẩu).", "lien-he");
        var (diaChi, loiDiaChi) = await DiaChiUtil.ChuanHoaAsync(db, diaChiMaTinh, diaChiMaXa, diaChiDuongPho, false,
            id > 0 ? await db.NhanViens.Where(x => x.Id == id).Select(x => x.MaXa).FirstOrDefaultAsync() : null);
        if (loiDiaChi != null) return TraLoi(loiDiaChi, "lien-he");
        if (cccd.Length > 0 && !Regex.IsMatch(cccd, @"^(\d{9}|\d{12})$")) return TraLoi("Số CCCD gồm 12 chữ số (CMND cũ 9 chữ số).", "giay-to");
        if (!string.IsNullOrEmpty(ngayCapCccd) && ngayCap == null) return TraLoi("Ngày cấp không hợp lệ.", "giay-to");
        if (ngayCap is DateTime nc && (nc > DateTime.Today || (sinh is DateTime s2 && nc <= s2))) return TraLoi("Ngày cấp phải sau ngày sinh và không sau hôm nay.", "giay-to");
        if (cccd.Length > 0 && await db.NhanViens.AnyAsync(x => x.SoCccd == cccd && x.Id != id)) return TraLoi("Số CCCD này đã có ở nhân viên khác.", "giay-to");
        if (tk.Length == 0) return TraLoi("Tên đăng nhập là bắt buộc.", "tai-khoan");
        if (!Regex.IsMatch(tk, @"^[A-Za-z0-9._@-]{3,60}$")) return TraLoi("Tên đăng nhập gồm 3–60 ký tự: chữ không dấu, chữ số và . _ @ -.", "tai-khoan");
        if (await db.NhanViens.AnyAsync(x => x.TenDangNhap == tk && x.Id != id)) return TraLoi($"Tên đăng nhập \"{tk}\" đã được sử dụng.", "tai-khoan");
        if (id == 0 && (matKhau?.Length ?? 0) < 10) return TraLoi("Mật khẩu tối thiểu 10 ký tự.", "tai-khoan");
        if (id > 0 && !string.IsNullOrEmpty(matKhau) && matKhau.Length < 10) return TraLoi("Mật khẩu mới tối thiểu 10 ký tự (để trống nếu giữ mật khẩu cũ).", "tai-khoan");
        if (dsVaiTro.Length == 0) return TraLoi("Chọn ít nhất một vai trò.", "tai-khoan");
        if (dsVaiTro.Any(x => !NhanVienUtil.CacVaiTro.Any(v => v.Ma == x))) return TraLoi("Danh sách vai trò có giá trị không hợp lệ.", "tai-khoan");

        NhanVien? nv = null;
        if (id > 0)
        {
            nv = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == id);
            if (nv == null) { this.BaoLoi("Không tìm thấy nhân viên. Hãy bấm Nạp để tải lại."); return VeTrang(); }
            if (nv.Id == NhanVienId && !dsVaiTro.Contains("QuanLy")) return TraLoi("Không được bỏ quyền Quản lý của tài khoản đang đăng nhập.", "tai-khoan");
            if (nv.Id == NhanVienId && !dangLamViec) return TraLoi("Không được chuyển tài khoản đang đăng nhập sang Ngừng làm việc.", "tai-khoan");
        }
        var laMoi = nv == null;
        // Ảnh chụp trước khi sửa để ghi Nhật ký tài khoản (đổi vai trò, mật khẩu, trạng thái, thông tin).
        var vaiTroCu = laMoi ? [] : await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv!.Id).Select(x => x.VaiTro).ToListAsync();
        if (!laMoi && vaiTroCu.Count == 0) vaiTroCu.Add(nv!.VaiTro);
        var truoc = laMoi ? null : new { nv!.MaNhanVien, nv.HoTen, nv.GioiTinh, nv.NgaySinh, nv.DienThoai, nv.Email, nv.DiaChi, nv.SoCccd, nv.NgayCapCccd, nv.NoiCapCccd, nv.TenDangNhap, nv.DangLamViec };
        nv ??= new NhanVien();
        nv.MaNhanVien = ma; nv.HoTen = ten; nv.GioiTinh = gt; nv.NgaySinh = sinh;
        nv.DienThoai = dt.Length == 0 ? null : dt; nv.Email = mail.Length == 0 ? null : mail;
        nv.MaTinh = diaChi!.MaTinh; nv.TenTinh = diaChi.TenTinh; nv.MaXa = diaChi.MaXa; nv.TenXa = diaChi.TenXa; nv.DuongPho = diaChi.DuongPho; nv.DiaChi = diaChi.DayDu;
        nv.SoCccd = cccd.Length == 0 ? null : cccd; nv.NgayCapCccd = ngayCap; nv.NoiCapCccd = noiCap.Length == 0 ? null : noiCap;
        nv.TenDangNhap = tk; nv.DangLamViec = dangLamViec; nv.CapNhatLuc = DateTime.Now;
        nv.VaiTro = dsVaiTro.Contains("QuanLy") ? "QuanLy" : dsVaiTro[0];
        if (!string.IsNullOrEmpty(matKhau)) nv.MatKhauHash = MatKhauService.TaoHash(matKhau);

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        if (laMoi) db.NhanViens.Add(nv);
        await db.SaveChangesAsync();
        db.NhanVienVaiTros.RemoveRange(await db.NhanVienVaiTros.Where(x => x.NhanVienId == nv.Id).ToListAsync());
        foreach (var v in dsVaiTro) db.NhanVienVaiTros.Add(new NhanVienVaiTro { NhanVienId = nv.Id, VaiTro = v });
        string Vt(IEnumerable<string> ds) => string.Join(", ", ds.Distinct().Select(NhanVienUtil.TenVaiTro));
        if (laMoi) NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, NhatKyTaiKhoan.TaoTaiKhoan, nv, NhanVienId, $"Mã {ma}, vai trò: {Vt(dsVaiTro)}");
        else
        {
            var doi = new List<string>();
            if (truoc!.MaNhanVien != nv.MaNhanVien) doi.Add($"Mã NV {truoc.MaNhanVien} → {nv.MaNhanVien}");
            if (truoc.HoTen != nv.HoTen) doi.Add($"Họ tên {truoc.HoTen} → {nv.HoTen}");
            if (truoc.GioiTinh != nv.GioiTinh) doi.Add("Giới tính");
            if (truoc.NgaySinh != nv.NgaySinh) doi.Add("Ngày sinh");
            if (truoc.DienThoai != nv.DienThoai) doi.Add("Điện thoại");
            if (truoc.Email != nv.Email) doi.Add("Email");
            if (truoc.DiaChi != nv.DiaChi) doi.Add("Địa chỉ");
            if (truoc.SoCccd != nv.SoCccd || truoc.NgayCapCccd != nv.NgayCapCccd || truoc.NoiCapCccd != nv.NoiCapCccd) doi.Add("Giấy tờ");
            if (truoc.TenDangNhap != nv.TenDangNhap) doi.Add($"Tên đăng nhập {truoc.TenDangNhap} → {nv.TenDangNhap}");
            if (doi.Count > 0) NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, NhatKyTaiKhoan.SuaThongTin, nv, NhanVienId, string.Join("; ", doi));
            if (!vaiTroCu.OrderBy(x => x).SequenceEqual(dsVaiTro.OrderBy(x => x)))
                NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, NhatKyTaiKhoan.DoiVaiTro, nv, NhanVienId, $"{Vt(vaiTroCu)} → {Vt(dsVaiTro)}");
            if (!string.IsNullOrEmpty(matKhau)) NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, NhatKyTaiKhoan.DoiMatKhau, nv, NhanVienId, "Quản lý đặt lại mật khẩu");
            if (truoc.DangLamViec != nv.DangLamViec)
                NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, nv.DangLamViec ? NhatKyTaiKhoan.LamViecLai : NhatKyTaiKhoan.NgungLamViec, nv, NhanVienId, null);
        }
        KhoUtil.GhiNhatKy(db, NhanVienId, "NhanVien", $"{(laMoi ? "Thêm" : "Sửa")} nhân viên {ma} - {ten} ({string.Join(", ", dsVaiTro.Select(NhanVienUtil.TenVaiTro))})"
            + (!laMoi && !string.IsNullOrEmpty(matKhau) ? ", đặt lại mật khẩu" : ""));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong($"Đã lưu nhân viên {ma} - {ten}.");
        if (luuVaThem) TempData["MoLaiThemNhanVien"] = true;
        return VeTrang(nv.Id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThai(int id)
    {
        var nv = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == id);
        if (nv == null) { this.BaoLoi("Không tìm thấy nhân viên. Hãy bấm Nạp để tải lại."); return VeTrang(); }
        if (nv.Id == NhanVienId) { this.BaoLoi("Không được ngừng tài khoản đang đăng nhập."); return VeTrang(id); }
        nv.DangLamViec = !nv.DangLamViec; nv.CapNhatLuc = DateTime.Now;
        NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, nv.DangLamViec ? NhatKyTaiKhoan.LamViecLai : NhatKyTaiKhoan.NgungLamViec, nv, NhanVienId, null);
        KhoUtil.GhiNhatKy(db, NhanVienId, "NhanVien", $"{(nv.DangLamViec ? "Cho làm việc lại" : "Ngừng làm việc")} nhân viên {nv.MaNhanVien} - {nv.HoTen}");
        await db.SaveChangesAsync();
        this.ThanhCong(nv.DangLamViec ? $"{nv.HoTen} đã làm việc trở lại." : $"Đã chuyển {nv.HoTen} sang Ngừng làm việc: không đăng nhập được, không được chọn trên phiếu mới.");
        return VeTrang(id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var nv = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == id);
        if (nv == null) { this.BaoLoi("Không tìm thấy nhân viên. Hãy bấm Nạp để tải lại."); return VeTrang(); }
        if (nv.Id == NhanVienId) { this.BaoLoi("Không được xóa tài khoản đang đăng nhập."); return VeTrang(id); }
        var lyDo = await NhanVienUtil.LyDoKhongXoaAsync(db, id);
        if (lyDo != null) { this.BaoLoi($"Không xóa được {nv.HoTen} vì {lyDo}. Hãy dùng Ngừng làm việc."); return VeTrang(id); }
        db.NhanVienVaiTros.RemoveRange(await db.NhanVienVaiTros.Where(x => x.NhanVienId == id).ToListAsync());
        NhatKyTaiKhoanUtil.GhiSuKien(db, HttpContext, NhatKyTaiKhoan.XoaTaiKhoan, nv, NhanVienId, $"Mã {nv.MaNhanVien}");
        db.NhanViens.Remove(nv);
        try
        {
            KhoUtil.GhiNhatKy(db, NhanVienId, "NhanVien", $"Xóa nhân viên {nv.MaNhanVien} - {nv.HoTen}");
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            this.BaoLoi($"Không xóa được {nv.HoTen} vì đã có dữ liệu liên quan. Hãy dùng Ngừng làm việc.");
            return VeTrang(id);
        }
        this.ThanhCong($"Đã xóa nhân viên {nv.MaNhanVien} - {nv.HoTen}.");
        return VeTrang();
    }

    // Xuất danh sách ra Excel (số giấy tờ được che, chỉ hiện 4 số cuối).
    [HttpGet]
    public async Task<IActionResult> XuatExcel()
    {
        var quyen = (await db.NhanVienVaiTros.AsNoTracking().ToListAsync()).ToLookup(x => x.NhanVienId, x => x.VaiTro);
        var ds = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien).ToListAsync();
        var dong = ds.Select(x => new[]
        {
            x.MaNhanVien ?? "", x.HoTen, x.GioiTinh ?? "", x.NgaySinh?.ToString("dd/MM/yyyy") ?? "", x.DienThoai ?? "", x.Email ?? "", x.DiaChi ?? "",
            string.Join(", ", quyen[x.Id].DefaultIfEmpty(x.VaiTro).Distinct().Select(NhanVienUtil.TenVaiTro)), x.TenDangNhap,
            NhanVienUtil.CheSo(x.SoCccd), x.DangLamViec ? "Đang làm việc" : "Ngừng làm việc"
        });
        var tep = ExcelUtil.TaoBang("Nhân viên", ["Mã NV", "Họ tên", "Giới tính", "Ngày sinh", "Điện thoại", "Email", "Địa chỉ", "Vai trò", "Tên đăng nhập", "Số CCCD", "Trạng thái"], dong);
        return File(tep, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"NhanVien_{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
