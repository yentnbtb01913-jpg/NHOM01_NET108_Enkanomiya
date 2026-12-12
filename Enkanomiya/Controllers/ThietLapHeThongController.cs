using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.DiaChi;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.KhoHang;
using QuanLyNhaHangMVC.Util.ThuDienTu;

namespace QuanLyNhaHangMVC.Controllers;

// Thiết lập hệ thống › Thiết lập chung (giống CUKCUK): Thông tin chung | Mua hàng/Bán hàng | Kho | Quy tắc đánh số chứng từ | Mục thu/chi.
// Chỉ Quản lý. Mọi thao tác lưu đều qua popup xác nhận và ghi nhật ký.
[Authorize(Policy = "ChiQuanLy")]
public class ThietLapHeThongController(NhaHangDbContext db, IHttpClientFactory httpFactory, IConfiguration cauHinh, IDataProtectionProvider baoVe) : CoSoController
{
    public static readonly string[] CacTab = ["thong-tin-chung", "mua-ban-hang", "kho", "danh-so", "muc-thu-chi"];

    private IActionResult VeTrang(string tab, int? chon = null) =>
        RedirectToAction(nameof(Index), chon is int c ? (object)new { tab, chon = c } : new { tab });

    [HttpGet]
    public async Task<IActionResult> Index(string? tab)
    {
        var m = new ThietLapHeThongTrang { Tab = CacTab.Contains(tab) ? tab! : CacTab[0] };
        if (m.Tab == "muc-thu-chi")
        {
            m.DsMuc = await db.MucThuChis.AsNoTracking().OrderBy(x => x.Loai == MucThuChi.Chi ? 0 : 1).ThenBy(x => x.Ma).ToListAsync();
            var dung = await db.ChiTietGiaoDichQuys.AsNoTracking().Select(x => new { x.MucThuChiId, x.MucThuChi }).ToListAsync();
            foreach (var muc in m.DsMuc)
                m.SoLanDungMuc[muc.Id] = dung.Count(x => x.MucThuChiId == muc.Id || (x.MucThuChiId == null && x.MucThuChi == muc.Ten));
        }
        if (m.Tab == "danh-so")
        {
            m.DsQuyTac = await SoChungTuUtil.DamBaoAsync(db);
            var dsSo = await db.GiaoDichQuys.AsNoTracking().Where(x => x.SoChungTu != null).Select(x => x.SoChungTu!).ToListAsync();
            foreach (var q in m.DsQuyTac)
                m.SoDaDung[q.LoaiChungTu] = dsSo.Where(x => x.StartsWith(q.TienTo)).Select(x => int.TryParse(x[q.TienTo.Length..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        }
        m.ThietLap = await ThietLapUtil.LayAsync(db);
        if (m.Tab == "kho")
        {
            // Danh sách kho chỉ còn ở thẻ này (lưới dùng chung DanhMucKho); lưu/xóa xong quay về thẻ này.
            m.DsKho = await DanhMucKhoUtil.LayDsKhoAsync(db);
            m.KhoMacDinhId = await KhoUtil.LayKhoMacDinhAsync(db);
            ViewBag.CauHinh = DanhMucKhoController.CacLoai["kho"];
            ViewBag.MaGoiY = await DanhMucKhoUtil.MaKhoGoiYAsync(db);
            ViewBag.VeTrang = DanhMucKhoController.VeThietLap;
        }
        if (m.Tab == "thong-tin-chung")
        {
            m.CauHinh = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1) ?? new CauHinhNhaHang();
            m.SoTinh = await db.TinhThanhs.CountAsync(x => x.DangDung);
            m.SoPhuongXa = await db.PhuongXas.CountAsync(x => x.DangDung);
            m.DiaChiCapNhatLuc = await db.TinhThanhs.MaxAsync(x => (DateTime?)x.CapNhatLuc);
            m.CauHinhEmail = await EmailUtil.LayCauHinhAsync(db);
        }
        return View(m);
    }

    // ===================== MỤC THU/CHI =====================
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuMucThuChi(int id, string? ma, string? ten, string? loai, string? dienGiai, bool dangDung, bool luuVaThem)
    {
        var maSach = KiemTraUtil.ChuanHoa(ma, 30).ToUpperInvariant();
        var tenSach = KiemTraUtil.ChuanHoa(ten, 100);
        var loaiSach = loai is MucThuChi.Thu or MucThuChi.Chi ? loai : "";
        var dgSach = KiemTraUtil.ChuanHoa(dienGiai, 250);
        IActionResult TraLoi(string loi)
        {
            this.BaoLoi(loi);
            TempData["MoLaiMucThuChi"] = JsonSerializer.Serialize(new { id, ma = maSach, ten = tenSach, loai = loaiSach, dienGiai = dgSach, dangDung });
            return VeTrang("muc-thu-chi", id > 0 ? id : null);
        }
        if (maSach.Length == 0) return TraLoi("Mã mục thu/chi là bắt buộc.");
        if (!MucThuChiUtil.MaHopLe(maSach)) return TraLoi("Mã chỉ gồm chữ không dấu, chữ số và dấu . _ - (tối đa 30 ký tự).");
        if (tenSach.Length == 0) return TraLoi("Tên mục thu/chi là bắt buộc.");
        if (loaiSach.Length == 0) return TraLoi("Vui lòng chọn loại: Thu hoặc Chi.");
        if (await db.MucThuChis.AnyAsync(x => x.Ma == maSach && x.Id != id)) return TraLoi($"Mã \"{maSach}\" đã tồn tại.");
        if (await db.MucThuChis.AnyAsync(x => x.Loai == loaiSach && x.Ten == tenSach && x.Id != id)) return TraLoi($"Đã có mục {loaiSach.ToLower()} tên \"{tenSach}\".");

        MucThuChi? muc = null;
        if (id > 0)
        {
            muc = await db.MucThuChis.FirstOrDefaultAsync(x => x.Id == id);
            if (muc == null) { this.BaoLoi("Không tìm thấy mục thu/chi. Hãy bấm Nạp để tải lại."); return VeTrang("muc-thu-chi"); }
            var laMacDinh = muc.Ma is MucThuChiUtil.MaChiKhac or MucThuChiUtil.MaThuKhac;
            if (laMacDinh && (maSach != muc.Ma || loaiSach != muc.Loai || !dangDung))
                return TraLoi($"\"{muc.Ten}\" là mục mặc định của hệ thống: không đổi mã, loại và không ngừng dùng (chỉ sửa tên, diễn giải).");
            if (loaiSach != muc.Loai && await MucThuChiUtil.DaDungAsync(db, muc))
                return TraLoi($"\"{muc.Ten}\" đã dùng trên phiếu nên không đổi loại Thu/Chi được.");
        }
        var laMoi = muc == null;
        muc ??= new MucThuChi();
        var tenCu = muc.Ten;
        muc.Ma = maSach; muc.Ten = tenSach; muc.Loai = loaiSach; muc.DienGiai = dgSach.Length == 0 ? null : dgSach; muc.DangDung = dangDung; muc.CapNhatLuc = DateTime.Now;
        if (laMoi) db.MucThuChis.Add(muc);
        // Đổi tên: các dòng phiếu cũ (chỉ lưu tên) gắn vào mã danh mục để không mất liên kết.
        if (!laMoi && tenCu != tenSach)
            foreach (var d in await db.ChiTietGiaoDichQuys.Where(x => x.MucThuChiId == null && x.MucThuChi == tenCu).ToListAsync()) d.MucThuChiId = muc.Id;
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", $"{(laMoi ? "Thêm" : "Sửa")} mục {loaiSach.ToLower()} {maSach} - {tenSach}");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu mục {loaiSach.ToLower()} \"{tenSach}\".");
        if (luuVaThem) TempData["MoLaiThemMucThuChi"] = true;
        return VeTrang("muc-thu-chi", muc.Id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiMucThuChi(int id)
    {
        var muc = await db.MucThuChis.FirstOrDefaultAsync(x => x.Id == id);
        if (muc == null) { this.BaoLoi("Không tìm thấy mục thu/chi. Hãy bấm Nạp để tải lại."); return VeTrang("muc-thu-chi"); }
        if (muc.Ma is MucThuChiUtil.MaChiKhac or MucThuChiUtil.MaThuKhac && muc.DangDung)
        { this.BaoLoi($"\"{muc.Ten}\" là mục mặc định của hệ thống nên không ngừng dùng được."); return VeTrang("muc-thu-chi", id); }
        muc.DangDung = !muc.DangDung; muc.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", $"{(muc.DangDung ? "Dùng lại" : "Ngừng dùng")} mục {muc.Ma} - {muc.Ten}");
        await db.SaveChangesAsync();
        this.ThanhCong(muc.DangDung ? $"Đã dùng lại \"{muc.Ten}\"." : $"Đã ngừng dùng \"{muc.Ten}\". Phiếu cũ vẫn giữ mục này.");
        return VeTrang("muc-thu-chi", id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaMucThuChi(int id)
    {
        var muc = await db.MucThuChis.FirstOrDefaultAsync(x => x.Id == id);
        if (muc == null) { this.BaoLoi("Không tìm thấy mục thu/chi. Hãy bấm Nạp để tải lại."); return VeTrang("muc-thu-chi"); }
        if (muc.Ma is MucThuChiUtil.MaChiKhac or MucThuChiUtil.MaThuKhac)
        { this.BaoLoi($"\"{muc.Ten}\" là mục mặc định của hệ thống nên không xóa được."); return VeTrang("muc-thu-chi", id); }
        if (await MucThuChiUtil.DaDungAsync(db, muc))
        { this.BaoLoi($"Không xóa được \"{muc.Ten}\" vì đã dùng trên phiếu thu/chi. Hãy dùng Ngừng dùng."); return VeTrang("muc-thu-chi", id); }
        db.MucThuChis.Remove(muc);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", $"Xóa mục {muc.Loai.ToLower()} {muc.Ma} - {muc.Ten}");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa mục \"{muc.Ten}\".");
        return VeTrang("muc-thu-chi");
    }

    // ===================== THÔNG TIN CHUNG =====================
    // Tên, số điện thoại, địa chỉ (lưu cả vào thông tin nhà hàng để website khách và hóa đơn dùng) và phong cách ẩm thực.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThongTinChung(string? ten, string? dienThoai, int? diaChiMaTinh, int? diaChiMaXa, string? diaChiDuongPho)
    {
        var tenSach = KiemTraUtil.ChuanHoa(ten, 120);
        if (tenSach.Length == 0) { this.BaoLoi("Tên nhà hàng là bắt buộc."); return VeTrang("thong-tin-chung"); }
        if (!KiemTraUtil.DienThoaiHopLe(dienThoai)) { this.BaoLoi("Số điện thoại không hợp lệ."); return VeTrang("thong-tin-chung"); }
        var (diaChi, loi) = await DiaChiUtil.ChuanHoaAsync(db, diaChiMaTinh, diaChiMaXa, diaChiDuongPho, true,
            int.TryParse((await ThietLapUtil.LayAsync(db)).GetValueOrDefault("TTC.MaXa"), out var xaCu) ? xaCu : null);
        if (loi != null) { this.BaoLoi(loi); return VeTrang("thong-tin-chung"); }
        var (giaTri, loiTl) = ThietLapUtil.DocForm(Request.Form, "ttc");
        if (loiTl != null) { this.BaoLoi(loiTl); return VeTrang("thong-tin-chung"); }
        giaTri["TTC.MaTinh"] = diaChi!.MaTinh?.ToString() ?? ""; giaTri["TTC.MaXa"] = diaChi.MaXa?.ToString() ?? ""; giaTri["TTC.DuongPho"] = diaChi.DuongPho ?? "";
        var ch = await db.CauHinhNhaHangs.FindAsync(1);
        if (ch == null) { ch = new CauHinhNhaHang { Id = 1 }; db.CauHinhNhaHangs.Add(ch); }
        var doi = new List<string>();
        if (ch.Ten != tenSach) doi.Add($"Tên nhà hàng: {ch.Ten} → {tenSach}");
        if (ch.DienThoai != KiemTraUtil.ChuanHoa(dienThoai, 25)) doi.Add("Số điện thoại");
        if (ch.DiaChi != diaChi.DayDu) doi.Add($"Địa chỉ: {diaChi.DayDu}");
        ch.Ten = tenSach; ch.DienThoai = KiemTraUtil.ChuanHoa(dienThoai, 25); ch.DiaChi = KiemTraUtil.ChuanHoa(diaChi.DayDu, 250);
        doi.AddRange(await ThietLapUtil.GhiAsync(db, giaTri, NhanVienId));
        if (doi.Count > 0) KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa("Sửa thông tin chung: " + string.Join("; ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong(doi.Count > 0 ? "Đã lưu thông tin chung." : "Thông tin chung không có thay đổi.");
        return VeTrang("thong-tin-chung");
    }

    // ===================== LAB 5 – EMAIL GỬI THÔNG BÁO (SMTP) =====================
    // Máy chủ SMTP, cổng, TLS, email gửi, tên hiển thị, mật khẩu ứng dụng (mã hóa trước khi lưu; để trống = giữ mật khẩu cũ).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuEmail(string? mayChu, int cong, bool tls, string? diaChi, string? tenHienThi, string? matKhauUngDung, bool xoaMatKhau)
    {
        var may = KiemTraUtil.ChuanHoa(mayChu, 100).ToLowerInvariant();
        var mail = KiemTraUtil.ChuanHoa(diaChi, 100);
        var ten = KiemTraUtil.ChuanHoa(tenHienThi, 100);
        if (!System.Text.RegularExpressions.Regex.IsMatch(may, @"^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$"))
        { this.BaoLoi("Máy chủ SMTP không hợp lệ (VD smtp.gmail.com)."); return VeTrang("thong-tin-chung"); }
        if (cong is < 1 or > 65535) { this.BaoLoi("Cổng phải từ 1 đến 65535 (Gmail: 587)."); return VeTrang("thong-tin-chung"); }
        if (mail.Length == 0 || !KiemTraUtil.EmailHopLe(mail)) { this.BaoLoi("Email gửi không hợp lệ."); return VeTrang("thong-tin-chung"); }
        if (ten.Length == 0) ten = "Enkanomiya";
        var matKhau = (matKhauUngDung ?? "").Replace(" ", "");
        if (matKhau.Length > 100) { this.BaoLoi("Mật khẩu ứng dụng quá dài."); return VeTrang("thong-tin-chung"); }
        var cu = await EmailUtil.LayCauHinhAsync(db);
        if (!cu.CoMatKhau && matKhau.Length == 0 && !xoaMatKhau) { this.BaoLoi("Hãy nhập mật khẩu ứng dụng của email gửi."); return VeTrang("thong-tin-chung"); }
        var doi = await EmailUtil.LuuCauHinhAsync(db, baoVe, NhanVienId, may, cong, tls, mail, ten, matKhau, xoaMatKhau);
        if (doi.Count > 0) KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa("Sửa email gửi thông báo: " + string.Join("; ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong(doi.Count > 0 ? "Đã lưu cấu hình email gửi. Bấm Gửi thử để kiểm tra." : "Cấu hình email không có thay đổi.");
        return VeTrang("thong-tin-chung");
    }

    // Gửi thư thử để Quản lý kiểm tra cấu hình SMTP ngay.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GuiThuEmail(string? den)
    {
        var mail = KiemTraUtil.ChuanHoa(den, 100);
        if (mail.Length == 0 || !KiemTraUtil.EmailHopLe(mail)) { this.BaoLoi("Hãy nhập email nhận thư thử hợp lệ."); return VeTrang("thong-tin-chung"); }
        var tenNhaHang = (await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync())?.Ten ?? "Nhà hàng Enkanomiya";
        var loi = await EmailUtil.GuiAsync(db, baoVe, mail, $"[{tenNhaHang}] Thư gửi thử cấu hình email", EmailUtil.ThuGuiThu(tenNhaHang, User.Identity?.Name ?? ""));
        if (loi != null) this.BaoLoi(loi); else this.ThanhCong($"Đã gửi thư thử tới {mail}. Hãy kiểm tra hộp thư (cả mục Thư rác).");
        return VeTrang("thong-tin-chung");
    }

    // Thông tin hiển thị trên website khách hàng (email, giờ mở/đóng cửa, giới thiệu) — form nằm ở thẻ Website khách hàng.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuWebsite(string? email, string? gioMo, string? gioDong, string? gioiThieu)
    {
        if (!KiemTraUtil.EmailHopLe(email)) { this.BaoLoi("Email không hợp lệ."); return RedirectToAction("Index", "WebsiteKhach"); }
        bool LaGio(string? g) => TimeOnly.TryParseExact(g, "HH:mm", out _);
        if (!LaGio(gioMo) || !LaGio(gioDong)) { this.BaoLoi("Giờ mở cửa / đóng cửa không hợp lệ (HH:mm)."); return RedirectToAction("Index", "WebsiteKhach"); }
        var ch = await db.CauHinhNhaHangs.FindAsync(1);
        if (ch == null) { ch = new CauHinhNhaHang { Id = 1 }; db.CauHinhNhaHangs.Add(ch); }
        ch.Email = KiemTraUtil.ChuanHoa(email, 150); ch.GioMo = gioMo!; ch.GioDong = gioDong!; ch.GioiThieu = KiemTraUtil.ChuanHoa(gioiThieu, 2000);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", "Sửa thông tin hiển thị trên website khách hàng");
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu thông tin hiển thị trên website.");
        return RedirectToAction("Index", "WebsiteKhach");
    }

    // Lưu một khối thiết lập dạng khóa – giá trị: mhtk (mô hình triển khai), mh (mua hàng), bh (bán hàng: chung, ghi order, tính tiền/thu tiền).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThietLap(string? khoi)
    {
        var (tab, cacKhoi, ten) = khoi switch
        {
            "mhtk" => ("thong-tin-chung", new[] { "mhtk" }, "Mô hình triển khai"),
            "mh" => ("mua-ban-hang", new[] { "mh" }, "Mua hàng"),
            "bh" => ("mua-ban-hang", new[] { "bh-chung", "bh-order", "bh-tien", "bh-tien-ht" }, "Bán hàng"),
            "kho" => ("kho", new[] { "kho" }, "Kho"),
            _ => ("", Array.Empty<string>(), "")
        };
        if (cacKhoi.Length == 0) { this.BaoLoi("Khối thiết lập không hợp lệ."); return VeTrang("thong-tin-chung"); }
        var (giaTri, loi) = ThietLapUtil.DocForm(Request.Form, cacKhoi);
        if (loi != null) { this.BaoLoi(loi); return VeTrang(tab); }
        Kho? khoMoi = null;
        if (khoi == "kho")
        {
            // Xuất kho tự động: theo mốc giờ cần ít nhất một mốc; bật lại hoặc đổi cách xuất thì chỉ áp dụng cho hóa đơn thu tiền từ lúc này.
            // Kho mặc định: phải là kho đang theo dõi.
            if (int.TryParse(giaTri[KhoUtil.KhoaKhoMacDinh], out var khoMacDinhId))
            {
                khoMoi = await db.Khos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == khoMacDinhId);
                if (khoMoi == null || khoMoi.NgungTheoDoi) { this.BaoLoi("Kho mặc định: chọn một kho đang theo dõi."); return VeTrang(tab); }
            }
            var batMoi = giaTri[XuatKhoBanHangUtil.TuDongXuat] == "true";
            if (batMoi && giaTri[XuatKhoBanHangUtil.CachXuat] == XuatKhoBanHangUtil.CachTheoMoc && giaTri[XuatKhoBanHangUtil.MocGio].Length == 0)
            { this.BaoLoi("Xuất kho tại thời điểm cụ thể trong ngày: chọn ít nhất một mốc giờ."); return VeTrang(tab); }
            var cu = await ThietLapUtil.LayAsync(db);
            if (batMoi && (!ThietLapUtil.Bat(cu, XuatKhoBanHangUtil.TuDongXuat) || cu.GetValueOrDefault(XuatKhoBanHangUtil.CachXuat) != giaTri[XuatKhoBanHangUtil.CachXuat]))
            {
                await ThietLapUtil.GhiAsync(db, new Dictionary<string, string>
                {
                    [XuatKhoBanHangUtil.BatTuLuc] = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
                    [XuatKhoBanHangUtil.MocDaChay] = ""
                }, NhanVienId);
            }
        }
        var khoCuId = khoi == "kho" ? await KhoUtil.LayKhoMacDinhAsync(db) : null;
        var doi = await ThietLapUtil.GhiAsync(db, giaTri, NhanVienId);
        if (khoi == "kho")
        {
            // Nhật ký ghi tên kho thay cho Id; chọn lại đúng kho đang mặc định thì không tính là thay đổi.
            doi.RemoveAll(x => x.StartsWith("Kho mặc định:"));
            if (khoMoi != null && khoMoi.Id != khoCuId)
            {
                var tenCu = khoCuId is int kc ? await db.Khos.AsNoTracking().Where(x => x.Id == kc).Select(x => x.Ma + " - " + x.Ten).FirstOrDefaultAsync() : null;
                doi.Add($"Kho mặc định: {tenCu ?? "(chưa có)"} → {khoMoi.Ma} - {khoMoi.Ten}");
            }
        }
        if (doi.Count == 0) { this.ThanhCong($"{ten}: không có thay đổi."); return VeTrang(tab); }
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa($"Sửa thiết lập {ten}: " + string.Join("; ", doi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu thiết lập {ten} ({doi.Count} thay đổi).");
        return VeTrang(tab);
    }

    // ===================== KHO MẶC ĐỊNH =====================
    // Nút "Đặt làm kho mặc định" trên lưới thẻ Kho: chọn một dòng rồi bấm (có hỏi xác nhận). Ô Kho mặc định ở khối bên dưới đọc cùng thiết lập nên tự đổi theo.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatKhoMacDinh(int id)
    {
        var k = await db.Khos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (k == null) { this.BaoLoi("Không tìm thấy kho đã chọn."); return VeTrang("kho"); }
        if (k.NgungTheoDoi) { this.BaoLoi($"Kho {k.Ten} đang Ngừng theo dõi, không đặt làm kho mặc định được."); return VeTrang("kho", id); }
        var khoCuId = await KhoUtil.LayKhoMacDinhAsync(db);
        if (khoCuId == id) { this.BaoLoi("Kho này đang là kho mặc định."); return VeTrang("kho", id); }
        await ThietLapUtil.GhiAsync(db, new Dictionary<string, string> { [KhoUtil.KhoaKhoMacDinh] = id.ToString() }, NhanVienId);
        var tenCu = khoCuId is int kc ? await db.Khos.AsNoTracking().Where(x => x.Id == kc).Select(x => x.Ma + " - " + x.Ten).FirstOrDefaultAsync() : null;
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa($"Sửa thiết lập Kho: Kho mặc định: {tenCu ?? "(chưa có)"} → {k.Ma} - {k.Ten}", 300));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã đặt {k.Ma} - {k.Ten} làm kho mặc định.");
        return VeTrang("kho", id);
    }

    // ===================== QUY TẮC ĐÁNH SỐ CHỨNG TỪ =====================
    // Lưu cả bảng một lần. Số tiếp theo nhỏ hơn số đã dùng vẫn được lưu nhưng khi lập phiếu hệ thống tự lấy số lớn hơn (không trùng).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuQuyTacSo(string[]? loai, string[]? tienTo, int[]? doDaiSo, long[]? soTiepTheo)
    {
        var ds = await SoChungTuUtil.DamBaoAsync(db);
        if (loai == null || tienTo == null || doDaiSo == null || soTiepTheo == null || loai.Length != tienTo.Length || loai.Length != doDaiSo.Length || loai.Length != soTiepTheo.Length)
        { this.BaoLoi("Dữ liệu quy tắc đánh số không hợp lệ."); return VeTrang("danh-so"); }
        var moi = new List<(QuyTacSoChungTu Q, string TienTo, int DoDai, long So)>();
        for (var i = 0; i < loai.Length; i++)
        {
            var q = ds.FirstOrDefault(x => x.LoaiChungTu == loai[i]);
            if (q == null) continue;
            var tt = KiemTraUtil.ChuanHoa(tienTo[i], 10).ToUpperInvariant();
            if (!SoChungTuUtil.TienToHopLe(tt)) { this.BaoLoi($"{q.TenLoai}: tiền tố gồm 1–10 chữ cái không dấu hoặc chữ số."); return VeTrang("danh-so"); }
            if (SoChungTuUtil.TienToDanhRieng.Contains(tt)) { this.BaoLoi($"{q.TenLoai}: tiền tố {tt} dành cho chứng từ hệ thống tự sinh."); return VeTrang("danh-so"); }
            if (doDaiSo[i] is < 3 or > 10) { this.BaoLoi($"{q.TenLoai}: độ dài phần số từ 3 đến 10."); return VeTrang("danh-so"); }
            if (soTiepTheo[i] < 1 || soTiepTheo[i] >= (long)Math.Pow(10, doDaiSo[i]) || soTiepTheo[i] > int.MaxValue)
            { this.BaoLoi($"{q.TenLoai}: số tiếp theo phải từ 1 và vừa với {doDaiSo[i]} chữ số."); return VeTrang("danh-so"); }
            moi.Add((q, tt, doDaiSo[i], soTiepTheo[i]));
        }
        var trung = moi.GroupBy(x => x.TienTo).FirstOrDefault(x => x.Count() > 1);
        if (trung != null) { this.BaoLoi($"Tiền tố {trung.Key} bị trùng giữa các loại chứng từ."); return VeTrang("danh-so"); }
        var thayDoi = new List<string>();
        foreach (var (q, tt, dd, so) in moi)
        {
            if (q.TienTo == tt && q.DoDaiSo == dd && q.SoTiepTheo == so) continue;
            thayDoi.Add($"{q.TenLoai}: {q.TienTo}/{q.DoDaiSo}/{q.SoTiepTheo} → {tt}/{dd}/{so}");
            q.TienTo = tt; q.DoDaiSo = dd; q.SoTiepTheo = (int)so; q.CapNhatLuc = DateTime.Now;
        }
        if (thayDoi.Count == 0) { this.ThanhCong("Quy tắc đánh số không có thay đổi."); return VeTrang("danh-so"); }
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", KiemTraUtil.ChuanHoa("Sửa quy tắc đánh số chứng từ: " + string.Join("; ", thayDoi), 300));
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu quy tắc đánh số chứng từ.");
        return VeTrang("danh-so");
    }

    // ===================== ĐỊA CHỈ HÀNH CHÍNH =====================
    // Đồng bộ với provinces.open-api.vn v2 (máy chủ gọi). Lỗi mạng thì giữ nguyên dữ liệu đang có.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DongBoDiaChi(CancellationToken huy)
    {
        var http = httpFactory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(60);
        var kq = await DiaChiUtil.DongBoAsync(db, http, cauHinh["DiaChi:DuongDanApi"], huy);
        if (kq.ThanhCong)
        {
            KhoUtil.GhiNhatKy(db, NhanVienId, "ThietLap", kq.ThongBao);
            await db.SaveChangesAsync();
            this.ThanhCong(kq.ThongBao);
        }
        else this.BaoLoi(kq.ThongBao);
        return VeTrang("thong-tin-chung");
    }
}
