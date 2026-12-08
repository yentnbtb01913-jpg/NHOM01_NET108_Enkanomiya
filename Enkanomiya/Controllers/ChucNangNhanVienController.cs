using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BanHang;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Controllers;

// Danh mục › Chức năng nhân viên: một trang, mỗi vai trò là một thẻ ngang (CayMucUtil.ChucNangNhanVien).
// Mỗi thẻ có các màn hình làm việc của vai trò (Quản lý mở được hết) và quy định riêng Quản lý đặt cho vai trò:
// Lễ tân › Quy định giữ bàn; Phục vụ › Thời gian cho phép hủy món; Thu ngân › Hình thức thanh toán, Thiết lập thu tiền;
// vai trò khác chưa có thiết lập riêng.
[Authorize(Roles = "QuanLy")]
public class ChucNangNhanVienController(NhaHangDbContext db) : CoSoController
{
    // Mã vai trò và tên hiển thị, đọc từ cây mục (một chỗ khai báo) theo đúng thứ tự thẻ.
    public static readonly (string Ma, string Ten)[] DsVaiTro =
        CayMucUtil.ChucNangNhanVien.Con.Select(c => (c.The!, c.Ten)).ToArray();

    public async Task<IActionResult> Index(string? vaiTro)
    {
        var vt = DsVaiTro.FirstOrDefault(x => x.Ma == vaiTro);
        if (vt.Ma == null) vt = DsVaiTro[0];
        var trang = new ChucNangNhanVienTrang { VaiTro = vt.Ma, TenVaiTro = vt.Ten };
        if (vt.Ma == "LeTan")
        {
            await QuyDinhGiuBanUtil.BaoDamMacDinhAsync(db);
            // Quy định mặc định luôn ở đầu, sau đó các quy định theo khung giờ.
            trang.DsQuyDinhGiuBan = await db.QuyDinhGiuBans.AsNoTracking().Include(x => x.CacKhungGio)
                .OrderByDescending(x => x.LaMacDinh).ThenBy(x => x.Ten).ToListAsync();
        }
        else if (vt.Ma == "PhucVu")
        {
            trang.PhutHuyMon = await HuyMonUtil.LayPhutAsync(db);
            trang.PhutHuyMonCapNhatLuc = await db.ThietLapHeThongs.AsNoTracking().Where(x => x.Ma == HuyMonUtil.KhoaPhutHuyMon)
                .Select(x => (DateTime?)x.CapNhatLuc).FirstOrDefaultAsync();
        }
        else if (vt.Ma == "ThuNgan")
        {
            await TheNganHangUtil.DamBaoMacDinhAsync(db);
            var dsThe = await db.TheNganHangs.AsNoTracking().OrderBy(x => x.ThuTu).ThenBy(x => x.Ten).ToListAsync();
            var soGiaoDich = (await db.ThuTiens.AsNoTracking().Where(x => x.TheNganHangId != null).Select(x => x.TheNganHangId!.Value).ToListAsync())
                .GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
            trang.DsThe = dsThe.Select(x => new DongTheNganHang(x.Id, x.Ma, x.Ten, x.Loai, x.NganHang, x.SoTaiKhoan, x.ChuTaiKhoan,
                x.ThuTu, x.DangDung, x.GhiChu, x.AnhQr, soGiaoDich.GetValueOrDefault(x.Id))).ToList();
            trang.MaTheGoiY = TheNganHangUtil.MaTiepTheo(dsThe.Select(x => x.Ma));
            trang.ThuTuTheGoiY = dsThe.Count == 0 ? 1 : dsThe.Max(x => x.ThuTu) + 1;
            trang.CauHinhThuNgan = await TheNganHangUtil.LayCauHinhAsync(db);
            trang.DsCa = await CaLamViecUtil.LayAsync(db);
        }
        return View(trang);
    }

    // Chức năng nhân viên › Phục vụ › Thời gian cho phép hủy món sau khi gửi Bếp/Bar.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThietLapPhucVu(string? phutHuyMon)
    {
        if (!int.TryParse((phutHuyMon ?? "").Trim(), out var phut) || phut < HuyMonUtil.PhutToiThieu || phut > HuyMonUtil.PhutToiDa)
        {
            this.BaoLoi($"Thời gian cho phép hủy món phải là số nguyên từ {HuyMonUtil.PhutToiThieu} đến {HuyMonUtil.PhutToiDa} phút.");
            return RedirectToAction(nameof(Index), new { vaiTro = "PhucVu" });
        }
        var doi = await ThietLapUtil.GhiAsync(db, new Dictionary<string, string> { [HuyMonUtil.KhoaPhutHuyMon] = phut.ToString() }, NhanVienId);
        if (doi.Count > 0) KhoUtil.GhiNhatKy(db, NhanVienId, "PhucVu", "Cập nhật thiết lập Phục vụ: " + string.Join("; ", doi));
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu: món đã gửi Bếp/Bar chỉ được hủy trong {phut} phút.");
        return RedirectToAction(nameof(Index), new { vaiTro = "PhucVu" });
    }

    // Chức năng nhân viên › Thu ngân › Thiết lập thu tiền.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuThietLapThuNgan(string? menhGiaNhanh, bool hienGoiYTienMat, int soGoiYTienMat, int soHinhThucHienNgay,
        bool hienChuyenKhoanChung, string? nutMacDinh, bool choBotTienLe, decimal botTienLeToiDa, bool batBuocKiemTraChuyenKhoan,
        decimal phiDichVuPhanTram, decimal thueGtgtPhanTram)
    {
        IActionResult Loi(string thongDiep)
        {
            this.BaoLoi(thongDiep);
            return RedirectToAction(nameof(Index), new { vaiTro = "ThuNgan", tab = "thiet-lap" });
        }
        var menhGia = TheNganHangUtil.DocMenhGia(menhGiaNhanh);
        if (menhGia.Length == 0) return Loi("Hãy nhập ít nhất một mệnh giá nhập nhanh (đơn vị nghìn đồng), ví dụ: 500,200,100,50.");
        if (soGoiYTienMat is < 1 or > 8) return Loi("Số gợi ý tiền mặt phải từ 1 đến 8.");
        if (soHinhThucHienNgay is < 1 or > 12) return Loi("Số hình thức hiện ngay phải từ 1 đến 12.");
        if (nutMacDinh is not ("Đóng" or "In & Đóng")) return Loi("Nút mặc định không hợp lệ.");
        if (botTienLeToiDa < 0 || botTienLeToiDa > 1_000_000) return Loi("Mức bớt tiền lẻ tối đa phải từ 0 đến 1.000.000 đ.");
        if (phiDichVuPhanTram < 0 || phiDichVuPhanTram > 100) return Loi("Phí dịch vụ phải từ 0 đến 100%.");
        if (thueGtgtPhanTram < 0 || thueGtgtPhanTram > 100) return Loi("Thuế GTGT phải từ 0 đến 100%.");

        var ch = await db.CauHinhThuNgans.FirstOrDefaultAsync(x => x.Id == 1);
        var laMoi = ch == null;
        ch ??= new CauHinhThuNgan { Id = 1 };
        ch.MenhGiaNhanh = string.Join(",", menhGia);
        ch.HienGoiYTienMat = hienGoiYTienMat; ch.SoGoiYTienMat = soGoiYTienMat; ch.SoHinhThucHienNgay = soHinhThucHienNgay;
        ch.HienChuyenKhoanChung = hienChuyenKhoanChung; ch.NutMacDinh = nutMacDinh!;
        ch.ChoBotTienLe = choBotTienLe; ch.BotTienLeToiDa = botTienLeToiDa; ch.BatBuocKiemTraChuyenKhoan = batBuocKiemTraChuyenKhoan;
        ch.PhiDichVuPhanTram = Math.Round(phiDichVuPhanTram, 2); ch.ThueGtgtPhanTram = Math.Round(thueGtgtPhanTram, 2);
        ch.CapNhatLuc = DateTime.Now;
        if (laMoi) db.CauHinhThuNgans.Add(ch);
        KhoUtil.GhiNhatKy(db, NhanVienId, "ThuNgan", $"Cập nhật thiết lập thu tiền (phí dịch vụ {ch.PhiDichVuPhanTram}%, thuế GTGT {ch.ThueGtgtPhanTram}%)");
        await db.SaveChangesAsync();
        this.ThanhCong("Đã lưu thiết lập thu tiền.");
        return RedirectToAction(nameof(Index), new { vaiTro = "ThuNgan", tab = "thiet-lap" });
    }

    // Chức năng nhân viên › Thu ngân › Ca làm việc: lưu cả bảng ca (mảng song song theo dòng).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuCaLamViec(string[]? ten, string[]? tu, string[]? den, string[]? dangDung)
    {
        var (ds, loi) = CaLamViecUtil.DocForm(ten, tu, den, dangDung);
        if (loi != null)
        {
            this.BaoLoi(loi);
            return RedirectToAction(nameof(Index), new { vaiTro = "ThuNgan", tab = "ca" });
        }
        if (await CaLamViecUtil.LuuAsync(db, ds, NhanVienId))
        {
            KhoUtil.GhiNhatKy(db, NhanVienId, "ThuNgan", "Cập nhật ca làm việc: " + string.Join(", ", ds.Select(x => $"{x.Ten} {x.Tu}-{x.Den}{(x.DangDung ? "" : " (ngừng dùng)")}")));
            await db.SaveChangesAsync();
        }
        this.ThanhCong("Đã lưu danh sách ca làm việc.");
        return RedirectToAction(nameof(Index), new { vaiTro = "ThuNgan", tab = "ca" });
    }

    // Lưu (thêm/sửa) một quy định giữ bàn. Khung giờ gửi lên dạng mảng song song:
    // khungThu[i] = "T2,T3,...", khungTu[i] = "HH:mm", khungDen[i] = "HH:mm".
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuQuyDinhGiuBan(int? id, string? ten, int phutDungBan, int phutChoBao, int phutGiuToiDa,
        bool dangApDung, string? ghiChu, List<string>? khungThu, List<string>? khungTu, List<string>? khungDen, bool luuVaThem)
    {
        ten = KiemTraUtil.ChuanHoa(ten, 80);
        ghiChu = KiemTraUtil.ChuanHoa(ghiChu, 250);
        khungThu ??= []; khungTu ??= []; khungDen ??= [];

        IActionResult TraLoi(string loi)
        {
            // Mở lại popup với đúng dữ liệu vừa nhập để Quản lý sửa tiếp.
            this.BaoLoi(loi);
            TempData["MoLaiQuyDinhGiuBan"] = JsonSerializer.Serialize(new
            {
                id = id ?? 0, ten, phutDungBan, phutChoBao, phutGiuToiDa, dangApDung, ghiChu,
                khung = khungThu.Select((t, i) => new { thu = t, tu = i < khungTu.Count ? khungTu[i] : "", den = i < khungDen.Count ? khungDen[i] : "" })
            });
            return RedirectToAction(nameof(Index), new { vaiTro = "LeTan" });
        }

        if (ten.Length == 0) return TraLoi("Tên quy định là bắt buộc.");
        var loiPhut = QuyDinhGiuBanUtil.KiemTraSoPhut(phutDungBan, phutChoBao, phutGiuToiDa);
        if (loiPhut != null) return TraLoi(loiPhut);
        if (khungThu.Count != khungTu.Count || khungThu.Count != khungDen.Count) return TraLoi("Dữ liệu khung giờ không hợp lệ.");

        QuyDinhGiuBan? qd = null;
        if (id is > 0)
        {
            qd = await db.QuyDinhGiuBans.Include(x => x.CacKhungGio).FirstOrDefaultAsync(x => x.Id == id);
            if (qd == null) return TraLoi("Không tìm thấy quy định cần sửa. Hãy bấm Nạp để tải lại danh sách.");
        }
        if (await db.QuyDinhGiuBans.AnyAsync(x => x.Ten == ten && x.Id != (id ?? 0)))
            return TraLoi($"Đã có quy định tên \"{ten}\". Hãy đặt tên khác.");

        // Đọc và kiểm tra từng dòng khung giờ.
        var laMacDinh = qd?.LaMacDinh == true;
        var dsKhung = new List<KhungGioGiuBan>();
        for (var i = 0; i < khungThu.Count; i++)
        {
            var thu = QuyDinhGiuBanUtil.GhepThu((khungThu[i] ?? "").Split(','));
            if (thu.Length == 0) return TraLoi($"Khung giờ dòng {i + 1}: hãy chọn ít nhất một thứ trong tuần.");
            if (!TimeOnly.TryParse(khungTu[i], out var tu) || !TimeOnly.TryParse(khungDen[i], out var den))
                return TraLoi($"Khung giờ dòng {i + 1}: hãy nhập đủ giờ bắt đầu và giờ kết thúc.");
            if (tu >= den) return TraLoi($"Khung giờ dòng {i + 1}: giờ bắt đầu phải trước giờ kết thúc (khung qua nửa đêm thì tách thành 2 dòng).");
            dsKhung.Add(new KhungGioGiuBan { CacThu = thu, TuGio = tu, DenGio = den });
        }
        if (laMacDinh && dsKhung.Count > 0) return TraLoi("Quy định mặc định áp dụng cho mọi giờ còn lại nên không có khung giờ.");
        if (!laMacDinh && dsKhung.Count == 0) return TraLoi("Hãy thêm ít nhất một dòng khung giờ áp dụng (tab Khung giờ áp dụng › Thêm dòng).");

        // Không cho khung giờ trùng nhau, kể cả giữa các dòng của cùng quy định.
        for (var i = 0; i < dsKhung.Count; i++)
            for (var j = i + 1; j < dsKhung.Count; j++)
                if (QuyDinhGiuBanUtil.KhungTrungNhau(dsKhung[i], dsKhung[j]))
                    return TraLoi($"Khung giờ dòng {i + 1} và dòng {j + 1} bị trùng nhau ({QuyDinhGiuBanUtil.MoTaKhung(dsKhung[j])}).");
        if (!laMacDinh && dangApDung)
        {
            var dsKhac = await db.QuyDinhGiuBans.AsNoTracking().Include(x => x.CacKhungGio)
                .Where(x => !x.LaMacDinh && x.DangApDung && x.Id != (id ?? 0)).ToListAsync();
            for (var i = 0; i < dsKhung.Count; i++)
                foreach (var khac in dsKhac)
                    foreach (var k in khac.CacKhungGio)
                        if (QuyDinhGiuBanUtil.KhungTrungNhau(dsKhung[i], k))
                            return TraLoi($"Khung giờ dòng {i + 1} trùng với quy định \"{khac.Ten}\" ({QuyDinhGiuBanUtil.MoTaKhung(k)}). Mỗi giờ hẹn chỉ được thuộc một quy định.");
        }

        var laMoi = qd == null;
        qd ??= new QuyDinhGiuBan();
        qd.Ten = ten;
        qd.PhutDungBan = phutDungBan;
        qd.PhutChoBao = phutChoBao;
        qd.PhutGiuToiDa = phutGiuToiDa;
        // Quy định mặc định luôn đang áp dụng.
        qd.DangApDung = laMacDinh || dangApDung;
        qd.GhiChu = ghiChu.Length == 0 ? null : ghiChu;
        qd.CapNhatLuc = DateTime.Now;
        if (laMoi) db.QuyDinhGiuBans.Add(qd);
        else db.KhungGioGiuBans.RemoveRange(qd.CacKhungGio);
        qd.CacKhungGio = dsKhung;
        KhoUtil.GhiNhatKy(db, NhanVienId, "LeTan", (laMoi ? "Thêm" : "Sửa") + $" quy định giữ bàn \"{ten}\" ({phutDungBan}/{phutChoBao}/{phutGiuToiDa} phút)");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã lưu quy định giữ bàn \"{ten}\".");
        if (luuVaThem) TempData["MoLaiThemQuyDinhGiuBan"] = true;
        return RedirectToAction(nameof(Index), new { vaiTro = "LeTan", chon = qd.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaQuyDinhGiuBan(int id)
    {
        var qd = await db.QuyDinhGiuBans.FindAsync(id);
        if (qd == null) { this.BaoLoi("Không tìm thấy quy định cần xóa."); return RedirectToAction(nameof(Index), new { vaiTro = "LeTan" }); }
        if (qd.LaMacDinh)
        {
            this.BaoLoi("Không xóa được quy định mặc định. Bạn chỉ có thể sửa số phút của quy định này.");
            return RedirectToAction(nameof(Index), new { vaiTro = "LeTan" });
        }
        db.QuyDinhGiuBans.Remove(qd);
        KhoUtil.GhiNhatKy(db, NhanVienId, "LeTan", $"Xóa quy định giữ bàn \"{qd.Ten}\"");
        await db.SaveChangesAsync();
        this.ThanhCong($"Đã xóa quy định giữ bàn \"{qd.Ten}\". Các giờ hẹn thuộc khung giờ này sẽ dùng quy định mặc định.");
        return RedirectToAction(nameof(Index), new { vaiTro = "LeTan" });
    }
}
