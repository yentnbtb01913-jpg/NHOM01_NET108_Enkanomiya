using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.DoiTac;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Dữ liệu mẫu toàn hệ thống (Đợt 4, Yên chốt 04/12): chỉ chạy ở chế độ demo (--khoi-tao), một lần (cờ MAU.HeThong),
// sau dữ liệu mẫu cơ sở (KhoiTaoDuLieu) và dữ liệu mẫu Kho (DuLieuMauKhoUtil).
// Nguyên tắc: chỉ đổ vào bảng còn trống — mỗi phần tự kiểm tra loại dữ liệu của mình chưa có (ngoài vài dòng mẫu cơ sở)
// thì mới thêm; đã có dữ liệu do người dùng nhập thì bỏ qua phần đó, không sửa / xóa dòng nào.
// Không thêm dữ liệu làm đổi luồng đang chạy: giá theo khung giờ (đổi giá khi order), tài khoản ngân hàng QR
// (đổi popup thu tiền của Thu ngân), đặt chỗ "Đã nhận bàn" (phải đi kèm order), nhật ký / mã OTP / tệp đính kèm.
public static class DuLieuMauHeThongUtil
{
    private const string CoDaChay = "MAU.HeThong";

    // Ba khách hàng của dữ liệu mẫu cơ sở (KhoiTaoDuLieu): bảng chỉ có các khách này thì coi như chưa có khách thật.
    private static readonly string[] DienThoaiKhachCoSo = ["0985746259", "0905123456", "0986237458"];

    private sealed record KhachMau(string Ten, string DienThoai, string? Email, string GioiTinh, DateTime? NgaySinh,
        string? NgheNghiep, string? CongTy, string? MaSoThue, string? DiaChi, string? Nhom, string? GhiChu);

    private static readonly KhachMau[] DsKhach =
    [
        new("Nguyễn Thị Thu Hà", "0912345670", "thuha.nguyen@gmail.com", "Nữ", new DateTime(1990, 3, 12), "Nhân viên văn phòng", null, null, "Phường Tam Hiệp, Đồng Nai", "KQ", "Thích bàn gần cửa sổ"),
        new("Trần Minh Khôi", "0938112233", "khoi.tran@outlook.com", "Nam", new DateTime(1985, 7, 25), "Doanh nhân", "Công ty TNHH Minh Khôi", "3603456789", "Phường Biên Hòa, Đồng Nai", "DN", "Hay đặt tiệc tiếp khách cuối tháng"),
        new("Lê Hoàng Phúc", "0977445566", null, "Nam", new DateTime(1998, 11, 2), "Sinh viên", null, null, "Phường Trấn Biên, Đồng Nai", null, null),
        new("Phạm Ngọc Anh", "0909887766", "ngocanh.pham@yahoo.com", "Nữ", new DateTime(1993, 1, 18), "Công chức", null, null, "Phường Long Bình, Đồng Nai", "KQ", "Không ăn hành"),
        new("Võ Thanh Tùng", "0866123987", null, "Nam", null, "Kinh doanh tự do", null, null, null, null, null),
        new("Đặng Thị Mỹ Linh", "0352468135", "mylinh.dang@gmail.com", "Nữ", new DateTime(1996, 9, 9), "Nhân viên văn phòng", "Ngân hàng Á Châu - CN Đồng Nai", null, "Phường Tam Hiệp, Đồng Nai", "DN", null),
        new("Huỳnh Gia Bảo", "0783579246", null, "Nam", new DateTime(2001, 4, 30), "Sinh viên", null, null, null, null, "Khách đặt qua website"),
        new("Bùi Thị Kim Oanh", "0913579864", "kimoanh.bui@gmail.com", "Nữ", new DateTime(1979, 12, 5), "Doanh nhân", "Hộ kinh doanh Kim Oanh", "3601234567", "Xã Dầu Giây, Đồng Nai", "KQ", "Khách quen, thích sushi cá hồi"),
        new("Ngô Quốc Việt", "0397531864", null, "Nam", new DateTime(1988, 6, 14), "Khác", null, null, null, null, null),
    ];

    public static async Task KhoiTaoAsync(NhaHangDbContext db)
    {
        var quanLy = await db.NhanViens.Where(x => x.VaiTro == "QuanLy").OrderBy(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync();
        if (quanLy == 0) return;
        // Kiểm kê kho làm sau Đợt 4: tự kiểm tra bảng trống, không phụ thuộc cờ MAU.HeThong.
        await KiemKeKhoAsync(db, quanLy);
        if (await db.ThietLapHeThongs.AnyAsync(x => x.Ma == CoDaChay)) return;

        await KhachHangAsync(db);
        await DatChoAsync(db);
        await KhuyenMaiAsync(db);
        await NhomNhaCungCapAsync(db);
        await NguyenVatLieuNhaCungCapAsync(db);
        await QuyTienMatAsync(db, quanLy);

        db.ThietLapHeThongs.Add(new ThietLapHeThong { Ma = CoDaChay, GiaTri = "true", CapNhatLuc = DateTime.Now });
        await db.SaveChangesAsync();
    }

    // ----- Kiểm kê kho: một biên bản Kho bếp 3 ngày trước, đã xử lý (sinh phiếu xuất / nhập kiểm kê). Chỉ khi bảng kiểm kê trống. -----
    private static async Task KiemKeKhoAsync(NhaHangDbContext db, int quanLy)
    {
        if (await db.KiemKeKhos.AnyAsync()) return;
        var kho = await db.Khos.FirstOrDefaultAsync(x => x.Ma == "KHOBEP");
        if (kho == null) return;
        var denNgay = DateTime.Today.AddDays(-3);
        var theoSo = await KhoHang.KiemKeKhoUtil.LayTheoSoAsync(db, kho.Id, denNgay);
        var nvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Ma, x => x.Id);
        // Mã NVL mẫu (DuLieuMauKhoUtil) + số kiểm kê so với sổ: thiếu, khớp, thừa.
        var mau = new (string Ma, Func<decimal, decimal> KiemKe, string? NguyenNhan)[]
        {
            ("CAHOI", ts => Math.Max(0, Math.Round(ts * 0.95m, 0)), "Hao hụt khi sơ chế, cắt lát"),
            ("TOMSU", ts => ts, null),
            ("KHOAITAY", ts => Math.Round(ts + 500m, 0), "Nhập dư chưa ghi sổ"),
            ("DUACAI", ts => ts, null),
        };
        var dong = mau.Where(m => nvl.ContainsKey(m.Ma) && theoSo.GetValueOrDefault(nvl[m.Ma]).Ton > 0).ToList();
        if (dong.Count == 0) return;
        await SoChungTuUtil.DamBaoAsync(db);
        var so = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuKiemKeKho);
        var nhanVien = await db.NhanViens.AsNoTracking().Where(x => x.DangLamViec).ToListAsync();
        var bb = new KiemKeKho
        {
            SoPhieu = so, KhoId = kho.Id, DenNgay = denNgay, Ngay = denNgay.AddHours(21).AddMinutes(30), NguoiLapId = quanLy,
            MucDich = "Kiểm kê định kỳ cuối tuần Kho bếp", KetLuan = "Cá hồi hao hụt khi sơ chế; khoai tây thừa do nhập dư. Đã xử lý chênh lệch.",
            ChiTiets = dong.Select((m, i) =>
            {
                var ts = theoSo[nvl[m.Ma]];
                return new ChiTietKiemKeKho { NguyenVatLieuId = nvl[m.Ma], TheoSo = ts.Ton, KiemKe = m.KiemKe(ts.Ton), DonGia = ts.DonGia, NguyenNhan = m.NguyenNhan, ThuTu = i + 1 };
            }).ToList(),
            ThanhViens = nhanVien.Where(x => x.VaiTro is "QuanLy" or "Bep").Take(3)
                .Select((x, i) => new ThanhVienKiemKeKho { NhanVienId = x.Id, HoTen = x.HoTen, ChucDanh = x.VaiTro == "QuanLy" ? "Quản lý" : "Bếp", DaiDien = x.VaiTro == "QuanLy" ? "Ban quản lý" : "Bộ phận bếp", ThuTu = i + 1 }).ToList(),
        };
        db.KiemKeKhos.Add(bb);
        await db.SaveChangesAsync();
        await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuKiemKeKho, so);
        await KhoHang.KiemKeKhoUtil.SinhPhieuXuLyAsync(db, bb, quanLy);
        await db.SaveChangesAsync();
    }

    // ----- Nhóm khách hàng + khách hàng -----
    // Chỉ thêm khi bảng khách hàng chỉ có ba khách mẫu cơ sở (hoặc trống); nhóm chỉ thêm khi mới có nhóm hệ thống VIP.
    private static async Task KhachHangAsync(NhaHangDbContext db)
    {
        var dsDienThoai = await db.KhachHangs.Select(x => x.DienThoai).ToListAsync();
        if (dsDienThoai.Any(x => !DienThoaiKhachCoSo.Contains(x))) return;

        var nhom = (await db.NhomKhachHangs.ToListAsync()).ToDictionary(x => x.Ma, StringComparer.OrdinalIgnoreCase);
        if (nhom.Keys.All(x => string.Equals(x, KhachHangUtil.MaNhomVip, StringComparison.OrdinalIgnoreCase)))
        {
            foreach (var (ma, ten, ghiChu) in new[] { ("KQ", "Khách quen", "Khách đến thường xuyên"), ("DN", "Khách doanh nghiệp", "Khách đặt tiệc, cần xuất thông tin công ty") })
            { var n = new NhomKhachHang { Ma = ma, Ten = ten, GhiChu = ghiChu }; db.NhomKhachHangs.Add(n); nhom[ma] = n; }
            await db.SaveChangesAsync();
        }

        // Cất từng khách rồi mới lấy mã tiếp theo để mã liền nhau (KH000004, KH000005...).
        foreach (var k in DsKhach)
        {
            db.KhachHangs.Add(new KhachHang
            {
                Ma = await KhachHangUtil.MaTiepTheoAsync(db), Ten = k.Ten, DienThoai = k.DienThoai, Email = k.Email, GioiTinh = k.GioiTinh,
                NgaySinh = k.NgaySinh, NgheNghiep = k.NgheNghiep, TenCongTy = k.CongTy, MaSoThue = k.MaSoThue, DiaChi = k.DiaChi,
                NhomKhachHangId = k.Nhom != null && nhom.TryGetValue(k.Nhom, out var n) ? n.Id : null, GhiChu = k.GhiChu,
            });
            await db.SaveChangesAsync();
        }
    }

    // ----- Đặt chỗ (Lễ tân › Sổ đặt chỗ) -----
    // Chỉ thêm khi chưa có đặt chỗ nào ngoài đặt chỗ mẫu cơ sở ("Gần cửa sổ").
    // Đặt chỗ sắp tới để "Chờ xếp bàn" (không giữ bàn nào); đặt chỗ đã qua để "Đã hủy" – không tạo order, không thu cọc.
    private static async Task DatChoAsync(NhaHangDbContext db)
    {
        if (await db.DatChos.AnyAsync(x => x.YeuCau != "Gần cửa sổ")) return;
        var khach = (await db.KhachHangs.Where(x => x.DienThoai != null).Select(x => new { x.DienThoai, x.Id }).ToListAsync())
            .GroupBy(x => x.DienThoai!).ToDictionary(g => g.Key, g => g.First().Id);
        var mon = (await db.MonAns.Where(x => x.DangBan).Select(x => new { x.Ten, x.Id }).ToListAsync())
            .GroupBy(x => x.Ten).ToDictionary(g => g.Key, g => g.First().Id);
        int? K(string dt) => khach.TryGetValue(dt, out var id) ? id : null;
        var homNay = DateTime.Today;

        var tiec = new DatCho
        {
            KhachHangId = K("0938112233"), GioDen = homNay.AddDays(2).AddHours(18).AddMinutes(30), SoNguoi = 10, TrangThai = "Chờ xếp bàn",
            YeuCau = "Tiệc tiếp khách công ty, xin khu riêng", NguonDat = "Lễ tân", MonDatTruoc = "", ChiTietMon = [],
        };
        foreach (var (ten, sl) in new[] { ("Sushi cá hồi", 3), ("Bánh xèo nhật", 2), ("Cơm gà Nhật bản", 4) })
            if (mon.TryGetValue(ten, out var idMon)) tiec.ChiTietMon.Add(new ChiTietDatCho { MonAnId = idMon, SoLuong = sl });
        tiec.MonDatTruoc = string.Join(", ", new[] { ("Sushi cá hồi", 3), ("Bánh xèo nhật", 2), ("Cơm gà Nhật bản", 4) }
            .Where(x => mon.ContainsKey(x.Item1)).Select(x => $"{x.Item1} × {x.Item2}"));

        db.DatChos.AddRange(
            new DatCho { KhachHangId = K("0912345670"), GioDen = homNay.AddDays(1).AddHours(18).AddMinutes(30), SoNguoi = 6, TrangThai = "Chờ xếp bàn",
                YeuCau = "Sinh nhật, xin bàn yên tĩnh", NguonDat = "Web", MonDatTruoc = "" },
            new DatCho { KhachHangId = K("0909887766"), GioDen = homNay.AddDays(1).AddHours(19), SoNguoi = 2, TrangThai = "Chờ xếp bàn",
                YeuCau = "Không ăn hành", NguonDat = "Lễ tân", MonDatTruoc = "" },
            tiec,
            new DatCho { KhachHangId = K("0783579246"), GioDen = homNay.AddDays(3).AddHours(12), SoNguoi = 4, TrangThai = "Chờ xếp bàn",
                YeuCau = "", NguonDat = "Web", MonDatTruoc = "" },
            new DatCho { KhachHangId = K("0866123987"), GioDen = homNay.AddDays(-2).AddHours(19), SoNguoi = 3, TrangThai = "Đã hủy",
                YeuCau = "", NguonDat = "Lễ tân", MonDatTruoc = "", LyDoHuy = "Khách báo bận, hẹn dịp khác" });
        await db.SaveChangesAsync();
    }

    // ----- Khuyến mại: chỉ thêm khi mới có chương trình mẫu cơ sở. Chương trình thêm để "Tạm dừng" để không đổi luồng thu tiền. -----
    private static async Task KhuyenMaiAsync(NhaHangDbContext db)
    {
        if (await db.KhuyenMais.CountAsync() > 1) return;
        var homNay = DateTime.Today;
        var ma = await QuanLyNhaHangMVC.Util.BanHang.KhuyenMaiUtil.MaTiepTheoAsync(db);
        var so = int.Parse(ma[QuanLyNhaHangMVC.Util.BanHang.KhuyenMaiUtil.TienToMa.Length..]);
        db.KhuyenMais.AddRange(
            new KhuyenMai { Ma = $"KM{so:D6}", Ten = "Khai trương chi nhánh – giảm 15%", TyLe = 15, DangApDung = false,
                TuNgay = homNay.AddDays(-40), DenNgay = homNay.AddDays(-33), GhiChu = "Chương trình đã kết thúc (dữ liệu mẫu)." },
            new KhuyenMai { Ma = $"KM{so + 1:D6}", Ten = "Sinh nhật khách hàng – giảm 20%", TyLe = 20, DangApDung = false,
                GhiChu = "Bật khi khách đến đúng tuần sinh nhật (dữ liệu mẫu)." });
        await db.SaveChangesAsync();
    }

    // ----- Nhóm nhà cung cấp: chỉ khi bảng trống; gán nhóm cho NCC mẫu chưa có nhóm. -----
    private static async Task NhomNhaCungCapAsync(NhaHangDbContext db)
    {
        if (await db.NhomNhaCungCaps.AnyAsync()) return;
        var dsNhom = new[] { ("NNCC001", "Hải sản tươi sống"), ("NNCC002", "Nông sản, rau củ"), ("NNCC003", "Đồ khô, gia vị") }
            .Select(x => new NhomNhaCungCap { Ma = x.Item1, Ten = x.Item2 }).ToList();
        db.NhomNhaCungCaps.AddRange(dsNhom);
        await db.SaveChangesAsync();
        var theoTen = new Dictionary<string, NhomNhaCungCap>
        {
            ["Công ty TNHH Hải sản Biển Đông"] = dsNhom[0],
            ["Chợ đầu mối nông sản Dầu Giây"] = dsNhom[1],
            ["Đại lý gạo và đồ khô Phúc Lộc"] = dsNhom[2],
        };
        foreach (var n in await db.NhaCungCaps.Where(x => x.NhomNhaCungCapId == null).ToListAsync())
            if (theoTen.TryGetValue(n.Ten, out var nhom)) n.NhomNhaCungCapId = nhom.Id;
        await db.SaveChangesAsync();
    }

    // ----- Nhà cung cấp của nguyên vật liệu (thẻ NCC trong popup NVL): chỉ khi bảng trống. -----
    // Lấy đúng theo phiếu nhập hàng đã có: NVL nhập từ NCC nào thì gắn NCC đó.
    private static async Task NguyenVatLieuNhaCungCapAsync(NhaHangDbContext db)
    {
        if (await db.NguyenVatLieuNhaCungCaps.AnyAsync()) return;
        var phieu = (await db.PhieuNhapHangs.AsNoTracking().Where(x => x.NhaCungCapId != null).Select(x => new { x.Id, x.NhaCungCapId }).ToListAsync())
            .ToDictionary(x => x.Id, x => x.NhaCungCapId!.Value);
        var dong = await db.ChiTietPhieuNhapHangs.AsNoTracking().Select(x => new { x.PhieuNhapHangId, x.NguyenVatLieuId }).ToListAsync();
        var cap = dong.Where(x => phieu.ContainsKey(x.PhieuNhapHangId))
            .Select(x => (Nvl: x.NguyenVatLieuId, Ncc: phieu[x.PhieuNhapHangId])).Distinct().ToList();
        foreach (var g in cap.GroupBy(x => x.Nvl))
        {
            var thuTu = 0;
            foreach (var c in g) db.NguyenVatLieuNhaCungCaps.Add(new NguyenVatLieuNhaCungCap { NguyenVatLieuId = c.Nvl, NhaCungCapId = c.Ncc, ThuTu = ++thuTu });
        }
        await db.SaveChangesAsync();
    }

    // ----- Quỹ tiền mặt: số dư ban đầu + phiếu thu / chi thường ngày (điện, nước, internet, mặt bằng, dụng cụ...) -----
    // Số dư ban đầu chỉ khi chưa nhập; phiếu thu/chi chỉ khi quỹ tiền mặt chưa có phiếu "Khác" nào (phiếu thường do người dùng lập).
    private static async Task QuyTienMatAsync(NhaHangDbContext db, int quanLy)
    {
        if (!await db.SoDuBanDaus.AnyAsync(x => x.Loai == SoDuBanDau.TienMat))
        {
            db.SoDuBanDaus.Add(new SoDuBanDau { Loai = SoDuBanDau.TienMat, SoTien = 30_000_000m, CapNhatLuc = DateTime.Now, NguoiCapNhatId = quanLy });
            await db.SaveChangesAsync();
        }
        if (await db.GiaoDichQuys.AnyAsync(x => x.Quy == QuyTienUtil.TienMat && (x.LoaiPhieu == null || x.LoaiPhieu == "Khác"))) return;

        await SoChungTuUtil.DamBaoAsync(db);
        var muc = await db.MucThuChis.ToDictionaryAsync(x => x.Ma);
        var homNay = DateTime.Today;
        var dsPhieu = new (int NgayTruoc, int Gio, string Loai, string MaMuc, string DoiTuong, string LyDo, decimal SoTien)[]
        {
            (28, 9, "Chi", "CMDV.TTCH", "Bà Lê Thị Hạnh (chủ nhà)", "Tiền thuê mặt bằng tháng này", 15_000_000m),
            (25, 10, "Chi", "CMSTS.CCDC", "Cửa hàng dụng cụ bếp Tân Mai", "Mua dao, thớt, khay inox cho bếp", 1_250_000m),
            (20, 15, "Thu", "TK", "Vựa ve chai Hưng Phát", "Thanh lý thùng carton, vỏ chai", 350_000m),
            (12, 9, "Chi", "CMDV.TD", "Điện lực Đồng Nai", "Tiền điện tháng trước", 3_850_000m),
            (11, 9, "Chi", "CMDV.TN", "Công ty Cấp nước Đồng Nai", "Tiền nước tháng trước", 920_000m),
            (8, 14, "Chi", "CMDV.TI", "VNPT Đồng Nai", "Cước internet tháng này", 450_000m),
            (5, 16, "Chi", "CK", "Thợ điện lạnh Quang Huy", "Sửa máy lạnh khu T2", 600_000m),
            (3, 21, "Thu", "TK", "Khách bàn 5", "Khách bồi thường ly vỡ", 120_000m),
        };
        foreach (var p in dsPhieu)
        {
            if (!muc.TryGetValue(p.MaMuc, out var m)) m = muc.GetValueOrDefault(p.Loai == "Thu" ? MucThuChiUtil.MaThuKhac : MucThuChiUtil.MaChiKhac);
            if (m == null) continue;
            var loaiCt = SoChungTuUtil.LoaiCua(QuyTienUtil.TienMat, p.Loai);
            var so = await SoChungTuUtil.SoTiepTheoAsync(db, loaiCt);
            db.GiaoDichQuys.Add(new GiaoDichQuy
            {
                Quy = QuyTienUtil.TienMat, Loai = p.Loai, Ngay = homNay.AddDays(-p.NgayTruoc).AddHours(p.Gio), SoChungTu = so, DoiTuong = p.DoiTuong,
                NoiDung = p.LyDo, SoTien = p.SoTien, LoaiPhieu = "Khác", NguoiLapId = quanLy, NhanVienThucHienId = quanLy, CapNhatLuc = DateTime.Now,
                ChiTiets = [new ChiTietGiaoDichQuy { DienGiai = p.LyDo, SoTien = p.SoTien, MucThuChi = m.Ten, MucThuChiId = m.Id }],
            });
            await SoChungTuUtil.GhiNhanDaDungAsync(db, loaiCt, so);
            await db.SaveChangesAsync();
        }
    }
}
