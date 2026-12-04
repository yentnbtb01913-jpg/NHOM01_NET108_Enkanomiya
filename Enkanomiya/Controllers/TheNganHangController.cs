using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Chức năng nhân viên › Thu ngân › Hình thức thanh toán: Quản lý khai báo các loại thẻ và tài khoản nhận QR/chuyển khoản
// (kèm ảnh mã QR). Màn hình nằm trong ChucNangNhanVien?vaiTro=ThuNgan; controller này chỉ xử lý lưu / ngừng dùng / xóa.
// Thẻ đã có giao dịch chỉ được ngừng dùng (không xóa) để lịch sử đối chiếu tiền gửi luôn đúng.
[Authorize(Policy = "ChiQuanLy")]
public class TheNganHangController(NhaHangDbContext db, IWebHostEnvironment moiTruong) : CoSoController
{
    private IActionResult VeTrang(int? chon = null) =>
        RedirectToAction("Index", "ChucNangNhanVien", chon is int c ? (object)new { vaiTro = "ThuNgan", chon = c } : new { vaiTro = "ThuNgan" });

    // Đường dẫn cũ Danh mục › Thẻ & tài khoản ngân hàng chuyển sang Chức năng nhân viên › Thu ngân.
    public IActionResult Index() => VeTrang();

    // Thêm (id = 0) hoặc sửa (id > 0) từ popup. Lỗi thì mở lại popup với đúng dữ liệu vừa nhập.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(int id, string? ma, string? ten, string? loai, string? nganHang, string? soTaiKhoan,
        string? chuTaiKhoan, int thuTu, bool dangDung, string? ghiChu, bool luuVaThem, IFormFile? anhQr, bool xoaAnhQr)
    {
        var maSach = TheNganHangUtil.ChuanHoaMa(ma);
        var tenSach = KiemTraUtil.ChuanHoa(ten, 80);
        var loaiSach = TheNganHangUtil.CacLoai.Contains(loai) ? loai! : "";
        var nganHangSach = KiemTraUtil.ChuanHoa(nganHang, 100);
        var soTkSach = KiemTraUtil.ChuanHoa(soTaiKhoan, 30).Replace(" ", "");
        var chuTkSach = KiemTraUtil.ChuanHoa(chuTaiKhoan, 100);
        var ghiChuSach = KiemTraUtil.ChuanHoa(ghiChu, 250);

        IActionResult TraLoi(string loi)
        {
            this.BaoLoi(loi);
            TempData["MoLaiTheNganHang"] = JsonSerializer.Serialize(new
            {
                id, ma = maSach, ten = tenSach, loai = loaiSach, nganHang = nganHangSach, soTaiKhoan = soTkSach,
                chuTaiKhoan = chuTkSach, thuTu, dangDung, ghiChu = ghiChuSach
            });
            return id > 0 ? VeTrang(id) : VeTrang();
        }

        if (maSach.Length == 0) return TraLoi("Mã là bắt buộc.");
        if (!TheNganHangUtil.MaHopLe(maSach)) return TraLoi("Mã chỉ gồm chữ không dấu, chữ số, dấu gạch ngang hoặc gạch dưới (tối đa 20 ký tự).");
        if (tenSach.Length == 0) return TraLoi("Tên hiển thị là bắt buộc.");
        if (loaiSach.Length == 0) return TraLoi("Vui lòng chọn loại: Thẻ hoặc QR/Chuyển khoản.");
        if (loaiSach == TheNganHang.LoaiQr && (nganHangSach.Length == 0 || soTkSach.Length == 0))
            return TraLoi("Tài khoản nhận QR/chuyển khoản cần có Ngân hàng và Số tài khoản.");
        if (soTkSach.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(soTkSach, @"^[0-9A-Za-z-]{4,30}$"))
            return TraLoi("Số tài khoản chỉ gồm chữ số (có thể có chữ cái, dấu -), từ 4 đến 30 ký tự.");
        if (thuTu < 0 || thuTu > 9999) return TraLoi("Thứ tự hiển thị là số nguyên từ 0 đến 9999.");

        TheNganHang? the = null;
        if (id > 0)
        {
            the = await db.TheNganHangs.FirstOrDefaultAsync(x => x.Id == id);
            if (the == null) return TraLoi("Không tìm thấy thẻ/tài khoản cần sửa. Hãy bấm Nạp để tải lại danh sách.");
        }
        if (await db.TheNganHangs.AnyAsync(x => x.Ma.ToUpper() == maSach && x.Id != id)) return TraLoi($"Mã \"{maSach}\" đã tồn tại. Hãy nhập mã khác.");
        var tenThuong = tenSach.ToLower();
        if (await db.TheNganHangs.AnyAsync(x => x.Ten.ToLower() == tenThuong && x.Id != id)) return TraLoi($"Đã có thẻ/tài khoản tên \"{tenSach}\". Hãy đặt tên khác.");

        var laMoi = the == null;
        the ??= new TheNganHang();
        the.Ma = maSach; the.Ten = tenSach; the.Loai = loaiSach;
        the.NganHang = nganHangSach.Length == 0 ? null : nganHangSach;
        the.SoTaiKhoan = soTkSach.Length == 0 ? null : soTkSach;
        the.ChuTaiKhoan = chuTkSach.Length == 0 ? null : chuTkSach;
        the.ThuTu = thuTu; the.DangDung = dangDung;
        the.GhiChu = ghiChuSach.Length == 0 ? null : ghiChuSach;
        // Ảnh mã QR: tải ảnh mới thay ảnh cũ, hoặc xóa ảnh. Thẻ (không phải QR) không giữ ảnh.
        if (anhQr != null && anhQr.Length > 0)
        {
            if (loaiSach != TheNganHang.LoaiQr) return TraLoi("Chỉ tài khoản loại QR/Chuyển khoản mới có ảnh mã QR.");
            try { the.AnhQr = await TapTinUtil.LuuAnhAsync(anhQr, moiTruong.WebRootPath, "qr"); }
            catch (ArgumentException ex) { return TraLoi("Ảnh mã QR: " + ex.Message); }
        }
        else if (xoaAnhQr || loaiSach != TheNganHang.LoaiQr) the.AnhQr = null;
        the.CapNhatLuc = DateTime.Now;
        if (laMoi) db.TheNganHangs.Add(the);
        // Thứ tự không trùng: dòng vừa lưu giữ số đã nhập, các dòng đang giữ số đó trở xuống lùi 1.
        var dsDoi = await ThuTuUtil.GiaiTrungTheAsync(db, the);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", (laMoi ? "Thêm" : "Sửa") + $" thẻ/tài khoản ngân hàng \"{tenSach}\" ({maSach})"
            + (dsDoi.Count > 0 ? $"; dời thứ tự: {ThuTuUtil.MoTa(dsDoi)}" : ""));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu \"{tenSach}\"." + (dsDoi.Count > 0 ? $" Đã dời thứ tự: {ThuTuUtil.MoTa(dsDoi)}." : ""));
        if (luuVaThem) TempData["MoLaiThemTheNganHang"] = true;
        return VeTrang(the.Id);
    }

    // Đánh lại thứ tự 1, 2, 3... theo đúng thứ tự đang hiển thị.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DanhLaiThuTu()
    {
        var doi = ThuTuUtil.DanhLai(await db.TheNganHangs.ToListAsync(), x => x.ThuTu, (x, v) => { x.ThuTu = v; x.CapNhatLuc = DateTime.Now; }, x => x.Ten);
        if (doi.Count == 0) { this.ThanhCong("Thứ tự đã liên tục 1, 2, 3..., không cần đánh lại."); return VeTrang(); }
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"Đánh lại thứ tự thẻ/tài khoản: {doi.Count} dòng");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã đánh lại thứ tự {doi.Count} thẻ/tài khoản.");
        return VeTrang();
    }

    // Ngừng dùng / dùng lại: thẻ ngừng dùng không hiện khi Thu ngân thu tiền, giao dịch cũ vẫn giữ nguyên.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThai(int id)
    {
        var the = await db.TheNganHangs.FirstOrDefaultAsync(x => x.Id == id);
        if (the == null) { this.BaoLoi("Không tìm thấy thẻ/tài khoản. Hãy bấm Nạp để tải lại danh sách."); return VeTrang(); }
        the.DangDung = !the.DangDung;
        the.CapNhatLuc = DateTime.Now;
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", (the.DangDung ? "Dùng lại" : "Ngừng dùng") + $" thẻ/tài khoản \"{the.Ten}\" ({the.Ma})");
        await db.SaveChangesAsync();
        this.ThanhCong(the.DangDung ? $"Đã dùng lại \"{the.Ten}\"." : $"Đã ngừng dùng \"{the.Ten}\". Giao dịch cũ vẫn được giữ để đối chiếu.");
        return VeTrang(id);
    }

    // Xóa: chỉ khi chưa có giao dịch nào dùng thẻ/tài khoản này.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var the = await db.TheNganHangs.FirstOrDefaultAsync(x => x.Id == id);
        if (the == null) { this.BaoLoi("Không tìm thấy thẻ/tài khoản. Hãy bấm Nạp để tải lại danh sách."); return VeTrang(); }
        var soGiaoDich = await db.ThuTiens.CountAsync(x => x.TheNganHangId == id);
        if (soGiaoDich > 0)
        {
            this.BaoLoi($"Không xóa được \"{the.Ten}\" vì đã có {soGiaoDich} giao dịch. Hãy dùng Ngừng dùng để ẩn khỏi màn hình thu tiền.");
            return VeTrang(id);
        }
        // Tài khoản đã nhập số dư ban đầu thì không xóa (sổ tiền gửi đang dùng số dư đó).
        var soDu = await db.SoDuBanDaus.Where(x => x.TheNganHangId == id).ToListAsync();
        if (soDu.Any(x => x.SoTien != 0))
        {
            this.BaoLoi($"Không xóa được \"{the.Ten}\" vì đã có số dư ban đầu {soDu.Sum(x => x.SoTien).ToString("#,##0", new System.Globalization.CultureInfo("vi-VN"))} đ. Hãy về 0 ở Thiết lập hệ thống › Nhập số dư ban đầu, hoặc dùng Ngừng dùng.");
            return VeTrang(id);
        }
        db.SoDuBanDaus.RemoveRange(soDu);
        db.TheNganHangs.Remove(the);
        KhoUtil.GhiNhatKy(db, NhanVienId, "QuyTien", $"Xóa thẻ/tài khoản ngân hàng \"{the.Ten}\" ({the.Ma})");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa \"{the.Ten}\".");
        return VeTrang();
    }
}
