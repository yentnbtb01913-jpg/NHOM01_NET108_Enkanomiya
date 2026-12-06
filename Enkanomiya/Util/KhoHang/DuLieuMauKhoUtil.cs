using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.MuaHang;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Dữ liệu mẫu Mục 2 – 3 (chỉ khi chạy --khoi-tao, một lần): 3 kho, nhóm NVL, nhà cung cấp, nguyên vật liệu có đơn vị chuyển đổi,
// định lượng cho mọi món mẫu, phiếu nhập hàng (ghi nợ / tiền mặt) kèm phiếu nhập kho, một phiếu trả nợ, phiếu chuyển kho,
// phiếu hủy nguyên vật liệu và phiếu xuất kho bán hàng cho các hóa đơn mẫu cũ (7 ngày gần nhất để lại cho "Chọn món đã bán").
// Không ghi đè dữ liệu đã có: mã nào đã tồn tại thì dùng lại; đã chạy rồi (cờ MAU.Kho) thì bỏ qua.
public static class DuLieuMauKhoUtil
{
    private const string CoDaChay = "MAU.Kho";

    private sealed record NvlMau(string Ma, string Ten, string DonVi, string Nhom, string Kho, string? DonViLon, decimal TyLe, int Han, string DonViHan, decimal GiaLon, decimal SoLuongNhapLon);

    // Giá và số lượng nhập theo đơn vị lớn (Kg, Lít, Gói...) – số lượng đủ cho ~30 ngày hóa đơn mẫu.
    // Kho = kho ngầm định khi xuất; đồ khô nhập về Kho tổng rồi chuyển kho sang Kho bếp.
    private static readonly NvlMau[] DsNvl =
    [
        new("CAHOI", "Cá hồi Na Uy phi lê", "Gram", "Hải sản", "KHOBEP", "Kg", 1000, 3, "Ngày", 520000, 25),
        new("CANGU", "Cá ngừ đại dương", "Gram", "Hải sản", "KHOBEP", "Kg", 1000, 3, "Ngày", 380000, 15),
        new("BACHTUOC", "Bạch tuộc tươi", "Gram", "Hải sản", "KHOBEP", "Kg", 1000, 2, "Ngày", 210000, 15),
        new("TRUNGCA", "Trứng cá hồi Ikura", "Gram", "Hải sản", "KHOBEP", "Kg", 1000, 10, "Ngày", 1800000, 5),
        new("TOMSU", "Tôm sú", "Gram", "Hải sản", "KHOBEP", "Kg", 1000, 2, "Ngày", 320000, 12),
        new("DUIGA", "Đùi gà góc tư", "Gram", "Thịt", "KHOBEP", "Kg", 1000, 3, "Ngày", 75000, 25),
        new("GAONHAT", "Gạo Nhật Japonica", "Gram", "Đồ khô", "KHOBEP", "Kg", 1000, 12, "Tháng", 42000, 120),
        new("RONGBIEN", "Rong biển cuộn sushi", "Lá", "Đồ khô", "KHOBEP", "Gói", 50, 12, "Tháng", 95000, 20),
        new("BOTBANHXEO", "Bột bánh xèo Nhật", "Gram", "Đồ khô", "KHOBEP", "Kg", 1000, 6, "Tháng", 48000, 20),
        new("DUACAI", "Dưa cải muối", "Gram", "Rau củ", "KHOBEP", "Kg", 1000, 15, "Ngày", 35000, 20),
        new("KHOAITAY", "Khoai tây", "Gram", "Rau củ", "KHOBEP", "Kg", 1000, 20, "Ngày", 28000, 30),
        new("DAUAN", "Dầu ăn", "Ml", "Gia vị", "KHOBEP", "Lít", 1000, 12, "Tháng", 52000, 30),
        new("GIAMNHAT", "Giấm gạo Nhật", "Ml", "Gia vị", "KHOBEP", "Lít", 1000, 12, "Tháng", 85000, 15),
        new("NUOCTUONG", "Nước tương Kikkoman", "Ml", "Gia vị", "KHOBEP", "Lít", 1000, 12, "Tháng", 120000, 12),
        new("CHANHDAY", "Chanh dây", "Quả", "Rau củ", "KHOBAR", "Kg", 12, 10, "Ngày", 45000, 20),
        new("DUONG", "Đường cát trắng", "Gram", "Gia vị", "KHOBAR", "Kg", 1000, 12, "Tháng", 24000, 15),
        new("DAVIEN", "Đá viên", "Gram", "Đồ uống", "KHOBAR", "Kg", 1000, 1, "Ngày", 3000, 150),
    ];

    // Định lượng mỗi suất (ĐVT chính) theo tên món mẫu.
    private static readonly Dictionary<string, (string Ma, decimal SoLuong)[]> DinhLuong = new()
    {
        ["Sushi cá hồi"] = [("CAHOI", 120), ("GAONHAT", 150), ("RONGBIEN", 2), ("GIAMNHAT", 15), ("NUOCTUONG", 10)],
        ["Sushi cá ngừ"] = [("CANGU", 120), ("GAONHAT", 150), ("RONGBIEN", 2), ("GIAMNHAT", 15), ("NUOCTUONG", 10)],
        ["Bánh xèo nhật"] = [("BOTBANHXEO", 120), ("TOMSU", 80), ("DAUAN", 20)],
        ["Dưa muối tổng hợp"] = [("DUACAI", 150), ("GIAMNHAT", 10)],
        ["Cơm gà Nhật bản"] = [("DUIGA", 200), ("GAONHAT", 200), ("NUOCTUONG", 20), ("DAUAN", 15)],
        ["Bạch tuộc ngâm dấm"] = [("BACHTUOC", 150), ("GIAMNHAT", 30)],
        ["Sushi bạch tuộc"] = [("BACHTUOC", 100), ("GAONHAT", 150), ("RONGBIEN", 2), ("GIAMNHAT", 15)],
        ["Sushi cuốn cá hồi"] = [("CAHOI", 80), ("GAONHAT", 120), ("RONGBIEN", 1), ("GIAMNHAT", 10)],
        ["Cơm sushi trứng cá hồi"] = [("TRUNGCA", 50), ("GAONHAT", 180), ("RONGBIEN", 1), ("GIAMNHAT", 15)],
        ["Chanh dây"] = [("CHANHDAY", 2), ("DUONG", 30), ("DAVIEN", 150)],
        ["Khoai tây chiên"] = [("KHOAITAY", 200), ("DAUAN", 50)],
    };

    public static async Task KhoiTaoAsync(NhaHangDbContext db)
    {
        if (await db.ThietLapHeThongs.AnyAsync(x => x.Ma == CoDaChay)) return;
        var quanLy = await db.NhanViens.Where(x => x.VaiTro == "QuanLy").OrderBy(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync();
        if (quanLy == 0) return;
        await SoChungTuUtil.DamBaoAsync(db);

        // ----- Kho, nhóm NVL, nhà cung cấp -----
        var kho = await db.Khos.ToDictionaryAsync(x => x.Ma);
        foreach (var (ma, ten) in new[] { (NguyenVatLieuUtil.MaKhoMacDinh, "Kho tổng"), ("KHOBEP", "Kho bếp"), ("KHOBAR", "Kho bar") })
            if (!kho.ContainsKey(ma)) { var k = new Kho { Ma = ma, Ten = ten, GhiChu = "Dữ liệu mẫu" }; db.Khos.Add(k); kho[ma] = k; }
        var nhom = await db.NhomNguyenVatLieus.ToDictionaryAsync(x => x.Ten);
        var soNhom = nhom.Count;
        foreach (var ten in DsNvl.Select(x => x.Nhom).Distinct())
            if (!nhom.ContainsKey(ten)) { var n = new NhomNguyenVatLieu { Ma = $"NHOM{++soNhom:00}", Ten = ten }; db.NhomNguyenVatLieus.Add(n); nhom[ten] = n; }
        var nccMau = new[]
        {
            ("Công ty TNHH Hải sản Biển Đông", false, "45 Trần Hưng Đạo, Phường Biên Hòa, Đồng Nai", 30000000m, 30),
            ("Chợ đầu mối nông sản Dầu Giây", false, "Quốc lộ 1A, Xã Dầu Giây, Đồng Nai", 10000000m, 15),
            ("Đại lý gạo và đồ khô Phúc Lộc", true, "12 Phạm Văn Thuận, Phường Tam Hiệp, Đồng Nai", 0m, 0),
        };
        var dsNcc = new List<NhaCungCap>();
        foreach (var (ten, caNhan, diaChi, noToiDa, hanNo) in nccMau)
        {
            var n = await db.NhaCungCaps.FirstOrDefaultAsync(x => x.Ten == ten);
            if (n == null)
            {
                n = new NhaCungCap { Ma = await DoiTac.NhaCungCapUtil.MaTiepTheoAsync(db), Ten = ten, LaCaNhan = caNhan, DiaChi = diaChi, SoNoToiDa = noToiDa, HanNo = hanNo, DienThoai = "0251" + (3800000 + dsNcc.Count * 1111) };
                db.NhaCungCaps.Add(n);
                await db.SaveChangesAsync();
            }
            dsNcc.Add(n);
        }
        await db.SaveChangesAsync();

        // ----- Nguyên vật liệu + đơn vị chuyển đổi -----
        var nvl = await db.NguyenVatLieux.ToDictionaryAsync(x => x.Ma);
        foreach (var m in DsNvl.Where(x => !nvl.ContainsKey(x.Ma)))
        {
            var n = new NguyenVatLieu
            {
                Ma = m.Ma, Ten = m.Ten, DonVi = m.DonVi, TinhChat = NguyenVatLieuUtil.NguyenVatLieu, NhomNguyenVatLieuId = nhom[m.Nhom].Id,
                KhoNgamDinhId = kho[m.Kho].Id, HanSuDung = m.Han, DonViHanSuDung = m.DonViHan, TonToiThieu = m.DonViLon != null ? m.TyLe * 2 : 0
            };
            db.NguyenVatLieux.Add(n);
            await db.SaveChangesAsync();
            if (m.DonViLon != null) db.DonViChuyenDoiNguyenLieus.Add(new DonViChuyenDoiNguyenLieu { NguyenVatLieuId = n.Id, DonVi = m.DonViLon, TyLe = m.TyLe, PhepTinh = "*", ThuTu = 1 });
            nvl[m.Ma] = n;
        }
        // Mặt hàng khác đồng bộ từ Thực đơn (Khăn lạnh): để ở Kho bar.
        foreach (var n in await db.NguyenVatLieux.Where(x => x.MonAnId != null && x.KhoNgamDinhId == null).ToListAsync()) n.KhoNgamDinhId = kho["KHOBAR"].Id;
        await db.SaveChangesAsync();
        await NguyenVatLieuUtil.ThemDonViThieuAsync(db, DsNvl.Select(x => x.DonVi).Concat(DsNvl.Where(x => x.DonViLon != null).Select(x => x.DonViLon!)).ToList());
        await db.SaveChangesAsync();

        // ----- Định lượng món (chỉ món chưa có định lượng) -----
        var mon = await db.MonAns.ToListAsync();
        var coDinhLuong = (await db.DinhLuongMons.Select(x => x.MonAnId).Distinct().ToListAsync()).ToHashSet();
        foreach (var m in mon)
        {
            if (m.LoaiMon == "Đồ uống" && string.IsNullOrEmpty(m.LoaiDoUong)) m.LoaiDoUong = "Pha chế";
            if (coDinhLuong.Contains(m.Id) || !DinhLuong.TryGetValue(m.Ten, out var dsDl)) continue;
            foreach (var (ma, sl) in dsDl) db.DinhLuongMons.Add(new DinhLuongMon { MonAnId = m.Id, NguyenVatLieuId = nvl[ma].Id, SoLuong = sl, DonViNhap = nvl[ma].DonVi, SoLuongNhap = sl });
        }
        await db.SaveChangesAsync();

        var homNay = DateTime.Today;
        // ----- Phiếu nhập hàng 31 ngày trước (trước mọi hóa đơn mẫu): hải sản ghi nợ Biển Đông, rau củ ghi nợ Dầu Giây, đồ khô trả tiền mặt -----
        var nhomNcc = new[]
        {
            (Ncc: dsNcc[0], HinhThuc: PhieuNhapHang.GhiNo, DsMa: new[] { "CAHOI", "CANGU", "BACHTUOC", "TRUNGCA", "TOMSU", "DUIGA" }, Ngay: homNay.AddDays(-31).AddHours(8)),
            (Ncc: dsNcc[1], HinhThuc: PhieuNhapHang.GhiNo, DsMa: new[] { "DUACAI", "KHOAITAY", "CHANHDAY", "DAVIEN" }, Ngay: homNay.AddDays(-31).AddHours(9)),
            (Ncc: dsNcc[2], HinhThuc: PhieuNhapHang.ThanhToanNgay, DsMa: new[] { "GAONHAT", "RONGBIEN", "BOTBANHXEO", "DAUAN", "GIAMNHAT", "NUOCTUONG", "DUONG" }, Ngay: homNay.AddDays(-31).AddHours(10)),
        };
        var mucChi = await MucThuChiUtil.DamBaoChiMuaHangAsync(db);
        var tenMucChi = (await db.MucThuChis.FirstAsync(x => x.Id == mucChi)).Ten;
        var phieuNhapDau = new List<PhieuNhapHang>();
        foreach (var p in nhomNcc)
        {
            var so = await SoChungTuUtil.SoTiepTheoAsync(db, SoChungTuUtil.PhieuNhapKho);
            var dong = p.DsMa.Select((ma, i) =>
            {
                var m = DsNvl.First(x => x.Ma == ma);
                return new ChiTietPhieuNhapHang
                {
                    NguyenVatLieuId = nvl[ma].Id, DonVi = m.DonViLon ?? m.DonVi, KhoId = kho[m.Nhom == "Đồ khô" ? NguyenVatLieuUtil.MaKhoMacDinh : m.Kho].Id, SoLuong = m.SoLuongNhapLon, DonGia = m.GiaLon,
                    ThanhTien = m.SoLuongNhapLon * m.GiaLon, HanSuDung = NhapHangUtil.HanSuDungGoiY(p.Ngay, m.Han, m.DonViHan), ThuTu = i + 1
                };
            }).ToList();
            var tong = dong.Sum(x => x.ThanhTien);
            var pn = new PhieuNhapHang
            {
                SoPhieu = so, Ngay = p.Ngay, NhaCungCapId = p.Ncc.Id, HinhThuc = p.HinhThuc, Quy = p.HinhThuc == PhieuNhapHang.ThanhToanNgay ? QuyTienUtil.TienMat : null,
                DienGiai = $"Nhập hàng đầu tháng của {p.Ncc.Ten} (dữ liệu mẫu)", NguoiGiao = "Nhân viên giao hàng", NhanVienMuaHangId = quanLy,
                TongTien = tong, NhanVienId = quanLy, TaoLuc = p.Ngay, ChiTiets = dong
            };
            db.PhieuNhapHangs.Add(pn);
            await db.SaveChangesAsync();
            var pk = new PhieuKho
            {
                SoPhieu = so, Loai = PhieuKhoUtil.Nhap, Ngay = p.Ngay, Nguon = NhapHangUtil.NguonMuaHang, NguonId = pn.Id, LyDo = "Mua hàng", NhaCungCapId = p.Ncc.Id,
                NhanVienId = quanLy, GhiChu = pn.DienGiai!,
                ChiTiets = dong.Select(d =>
                {
                    var m = DsNvl.First(x => nvl[x.Ma].Id == d.NguyenVatLieuId);
                    var heSo = m.DonViLon != null ? m.TyLe : 1;
                    return new ChiTietPhieuKho
                    {
                        NguyenVatLieuId = d.NguyenVatLieuId, KhoId = d.KhoId, SoLuong = d.SoLuong * heSo, DonGia = Math.Round(d.ThanhTien / (d.SoLuong * heSo), 2),
                        DonViNhap = d.DonVi, SoLuongNhap = d.SoLuong, HanSuDung = d.HanSuDung, ThuTu = d.ThuTu
                    };
                }).ToList()
            };
            db.PhieuKhos.Add(pk);
            await db.SaveChangesAsync();
            pn.PhieuKhoId = pk.Id;
            await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuNhapKho, so);
            if (p.HinhThuc == PhieuNhapHang.ThanhToanNgay)
            {
                var soChi = await QuyTienUtil.SoChungTuTiepTheoAsync(db, QuyTienUtil.TienMat, "Chi");
                var g = new GiaoDichQuy
                {
                    Loai = "Chi", Quy = QuyTienUtil.TienMat, Ngay = p.Ngay, SoChungTu = soChi, DoiTuong = p.Ncc.Ten, NoiDung = $"Chi mua hàng theo phiếu nhập {so}",
                    SoTien = tong, LoaiPhieu = NhapHangUtil.LoaiPhieuChiMuaHang, NguoiLapId = quanLy, NhanVienThucHienId = quanLy, DiaChi = p.Ncc.DiaChi, CapNhatLuc = p.Ngay,
                    ChiTiets = [new ChiTietGiaoDichQuy { DienGiai = $"Chi mua hàng theo phiếu nhập {so}", SoTien = tong, MucThuChi = tenMucChi, MucThuChiId = mucChi }]
                };
                db.GiaoDichQuys.Add(g);
                await db.SaveChangesAsync();
                pn.GiaoDichQuyId = g.Id;
                await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuChiTienMat, soChi);
            }
            await db.SaveChangesAsync();
            phieuNhapDau.Add(pn);
        }

        // ----- Trả nợ một phần cho Biển Đông (15 ngày trước) -----
        {
            var no = phieuNhapDau[0];
            var traNo = Math.Round(no.TongTien * 0.4m / 1000, 0) * 1000;
            var soChi = await QuyTienUtil.SoChungTuTiepTheoAsync(db, QuyTienUtil.TienMat, "Chi");
            var g = new GiaoDichQuy
            {
                Loai = "Chi", Quy = QuyTienUtil.TienMat, Ngay = homNay.AddDays(-15).AddHours(15), SoChungTu = soChi, DoiTuong = dsNcc[0].Ten,
                NoiDung = $"Trả nợ cho {dsNcc[0].Ten}", SoTien = traNo, LoaiPhieu = CongNoNhaCungCapUtil.LoaiPhieuTraNo, NguoiLapId = quanLy, NhanVienThucHienId = quanLy,
                DiaChi = dsNcc[0].DiaChi, CapNhatLuc = homNay.AddDays(-15),
                ChiTiets = [new ChiTietGiaoDichQuy { DienGiai = $"Trả nợ cho {dsNcc[0].Ten}", SoTien = traNo, MucThuChi = tenMucChi, MucThuChiId = mucChi }]
            };
            db.GiaoDichQuys.Add(g);
            await db.SaveChangesAsync();
            db.PhanBoTraNoNhaCungCaps.Add(new PhanBoTraNoNhaCungCap { GiaoDichQuyId = g.Id, PhieuNhapHangId = no.Id, SoTien = traNo });
            await SoChungTuUtil.GhiNhanDaDungAsync(db, SoChungTuUtil.PhieuChiTienMat, soChi);
            await db.SaveChangesAsync();
        }

        // ----- Chuyển kho: chia gạo, rong biển, bột từ Kho tổng sang Kho bếp (30 ngày trước) -----
        var gia = await PhieuKhoUtil.GiaXuatBinhQuanAsync(db, nvl.Values.Select(x => x.Id), homNay);
        async Task<PhieuKho> LapPhieuAsync(PhieuKho p, string loaiSo)
        {
            p.SoPhieu = await SoChungTuUtil.SoTiepTheoAsync(db, loaiSo);
            foreach (var d in p.ChiTiets) { d.DonGia = gia.GetValueOrDefault(d.NguyenVatLieuId); d.DonViNhap ??= nvl.Values.First(x => x.Id == d.NguyenVatLieuId).DonVi; d.SoLuongNhap ??= d.SoLuong; }
            db.PhieuKhos.Add(p);
            await db.SaveChangesAsync();
            await SoChungTuUtil.GhiNhanDaDungAsync(db, loaiSo, p.SoPhieu);
            await db.SaveChangesAsync();
            return p;
        }
        var nvTen = await db.NhanViens.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync();
        await LapPhieuAsync(new PhieuKho
        {
            Loai = PhieuKhoUtil.Chuyen, LoaiChungTu = PhieuKhoUtil.ChuyenKho, LyDo = PhieuKhoUtil.ChuyenKho, Nguon = PhieuKhoUtil.NguonKho, Ngay = homNay.AddDays(-30).AddHours(9),
            NhanVienId = quanLy, NguoiVanChuyenId = nvTen.FirstOrDefault(), GhiChu = "Chia hàng khô từ Kho tổng cho Kho bếp (dữ liệu mẫu)",
            ChiTiets =
            [
                new() { NguyenVatLieuId = nvl["GAONHAT"].Id, KhoId = kho["KHO01"].Id, KhoNhapId = kho["KHOBEP"].Id, SoLuong = 100000, DonViNhap = "Kg", SoLuongNhap = 100, ThuTu = 1 },
                new() { NguyenVatLieuId = nvl["RONGBIEN"].Id, KhoId = kho["KHO01"].Id, KhoNhapId = kho["KHOBEP"].Id, SoLuong = 750, DonViNhap = "Gói", SoLuongNhap = 15, ThuTu = 2 },
                new() { NguyenVatLieuId = nvl["BOTBANHXEO"].Id, KhoId = kho["KHO01"].Id, KhoNhapId = kho["KHOBEP"].Id, SoLuong = 15000, DonViNhap = "Kg", SoLuongNhap = 15, ThuTu = 3 },
            ]
        }, SoChungTuUtil.PhieuChuyenKho);

        // ----- Hủy nguyên vật liệu (10 ngày trước) -----
        await LapPhieuAsync(new PhieuKho
        {
            Loai = PhieuKhoUtil.Xuat, LoaiChungTu = PhieuKhoUtil.HuyNguyenVatLieu, LyDo = PhieuKhoUtil.LyDoHuy[0], Nguon = PhieuKhoUtil.NguonKho, Ngay = homNay.AddDays(-10).AddHours(21),
            NhanVienId = quanLy, GhiChu = "Dưa cải muối và chanh dây để lâu bị hỏng, đã kiểm tra và hủy (dữ liệu mẫu)",
            DoiTuongLoai = PhieuKhoUtil.DtNhanVien, DoiTuongId = quanLy, DoiTuong = (await db.NhanViens.FirstAsync(x => x.Id == quanLy)).HoTen,
            ChiTiets =
            [
                new() { NguyenVatLieuId = nvl["DUACAI"].Id, KhoId = kho["KHOBEP"].Id, SoLuong = 1500, DonViNhap = "Kg", SoLuongNhap = 1.5m, ThuTu = 1, GhiChu = "Chua quá mức" },
                new() { NguyenVatLieuId = nvl["CHANHDAY"].Id, KhoId = kho["KHOBAR"].Id, SoLuong = 6, ThuTu = 2, GhiChu = "Quả bị dập" },
            ]
        }, SoChungTuUtil.PhieuXuatKho);

        // ----- Xuất kho bán hàng: mỗi ngày một phiếu cho hóa đơn mẫu cũ hơn 7 ngày (gần đây để lại cho "Chọn món đã bán") -----
        var dsHd = await db.HoaDons.AsNoTracking().Where(x => x.TrangThai == "Đã thanh toán" && x.LapLuc < homNay.AddDays(-7))
            .Select(x => new { x.Id, x.DonHangId, x.LapLuc }).ToListAsync();
        foreach (var ngay in dsHd.GroupBy(x => x.LapLuc.Date).OrderBy(g => g.Key))
        {
            var dongMon = (await XuatKhoBanHangUtil.LayDongChuaXuatAsync(db, ngay.Key, ngay.Key)).ToList();
            var so = await XuatKhoBanHangUtil.LapPhieuChoDongAsync(db, dongMon, ngay.Key.AddHours(23), quanLy, $"Xuất kho bán hàng ngày {ngay.Key:dd/MM/yyyy} (dữ liệu mẫu)");
            if (so == null) continue;
            var pk = await db.PhieuKhos.FirstAsync(x => x.SoPhieu == so);
            pk.Nguon = PhieuKhoUtil.NguonKho;
        }
        db.ThietLapHeThongs.Add(new ThietLapHeThong { Ma = CoDaChay, GiaTri = "true", CapNhatLuc = DateTime.Now, NguoiCapNhatId = quanLy });
        await db.SaveChangesAsync();
    }
}
