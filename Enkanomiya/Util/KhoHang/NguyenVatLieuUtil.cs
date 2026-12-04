using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Nghiệp vụ dùng chung của Danh mục › Nguyên vật liệu: tính chất, quy đổi đơn vị, giá vốn,
// đồng bộ từ Thực đơn và khởi tạo dữ liệu kho lần đầu.
public static class NguyenVatLieuUtil
{
    public const string NguyenVatLieu = "Nguyên vật liệu", DoUongDongChai = "Đồ uống đóng chai",
        MatHangKhac = "Mặt hàng khác", BanThanhPham = "Bán thành phẩm";

    // Người dùng tự chọn được 3 tính chất (như popup CUKCUK); "Bán thành phẩm" chỉ đến từ Thực đơn.
    public static readonly string[] TinhChatChonDuoc = [NguyenVatLieu, DoUongDongChai, MatHangKhac];
    public static readonly string[] TatCaTinhChat = [NguyenVatLieu, DoUongDongChai, BanThanhPham, MatHangKhac];
    public static readonly string[] DonViHanSuDung = ["Ngày", "Tháng", "Năm"];
    public static readonly string[] DonViTinhMacDinh = ["Gram", "Kg", "Ml", "Lít", "Cái", "Chai", "Lon", "Thùng", "Hộp", "Gói", "Bó", "Quả", "Két"];

    public const string MaKhoMacDinh = "KHO01";
    private const string KhoaDaChuyenDoiDonVi = "KHO.DaChuyenDoiDonVi";
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");

    // Quy số lượng theo đơn vị bất kỳ về ĐVT chính. "*": 1 DonVi = TyLe × ĐVT chính; "/": 1 DonVi = ĐVT chính ÷ TyLe.
    public static decimal VeDonViChinh(decimal soLuong, string? donVi, string donViChinh, IEnumerable<DonViChuyenDoiNguyenLieu> chuyenDoi)
    {
        if (string.IsNullOrWhiteSpace(donVi) || string.Equals(donVi.Trim(), donViChinh.Trim(), StringComparison.OrdinalIgnoreCase)) return soLuong;
        var cd = chuyenDoi.FirstOrDefault(x => string.Equals(x.DonVi.Trim(), donVi.Trim(), StringComparison.OrdinalIgnoreCase));
        if (cd == null || cd.TyLe <= 0) throw new ArgumentException($"Đơn vị \"{donVi}\" chưa được khai báo chuyển đổi.");
        return cd.PhepTinh == "/" ? soLuong / cd.TyLe : soLuong * cd.TyLe;
    }

    // Mô tả hiển thị như CUKCUK: "1 Kg = 1.000 * Gram".
    public static string MoTa(string donVi, decimal tyLe, string phepTinh, string donViChinh)
    {
        var so = tyLe.ToString("#,##0.######", Vn);
        return phepTinh == "/" ? $"1 {donVi} = {donViChinh} / {so}" : $"1 {donVi} = {so} * {donViChinh}";
    }

    // Tính chất của nguyên vật liệu sinh ra từ món; null = món không cần đồng bộ.
    public static string? TinhChatTuMon(MonAn m) =>
        m.LaBanThanhPham ? BanThanhPham
        : m.LoaiMon == "Đồ uống" && m.LoaiDoUong == "Đóng chai" ? DoUongDongChai
        : m.LoaiMon == "Khác" ? MatHangKhac
        : null;

    // Giá vốn theo ĐVT chính: bình quân các dòng phiếu nhập có đơn giá; chưa nhập lần nào thì dùng giá cũ đã lưu.
    public static async Task<Dictionary<int, decimal>> LayGiaVonAsync(NhaHangDbContext db)
    {
        var nhap = await db.ChiTietPhieuKhos.AsNoTracking()
            .Where(x => x.PhieuKho.Loai == "Nhập" && x.SoLuong > 0 && x.DonGia > 0)
            .Select(x => new { x.NguyenVatLieuId, x.SoLuong, x.DonGia }).ToListAsync();
        var ketQua = nhap.GroupBy(x => x.NguyenVatLieuId)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(x => x.SoLuong * x.DonGia) / g.Sum(x => x.SoLuong), 2));
        foreach (var n in await db.NguyenVatLieux.AsNoTracking().Where(x => x.GiaDonVi > 0).Select(x => new { x.Id, x.GiaDonVi }).ToListAsync())
            ketQua.TryAdd(n.Id, n.GiaDonVi);
        return ketQua;
    }

    // Dữ liệu cho lưới Định lượng của popup món: nguyên vật liệu đang theo dõi, đơn vị chọn được, giá vốn.
    public static async Task<object> DuLieuDinhLuongAsync(NhaHangDbContext db)
    {
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ten).ToListAsync();
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var giaVon = await LayGiaVonAsync(db);
        return dsNvl.Select(n => new
        {
            id = n.Id, ma = n.Ma, ten = n.Ten, donVi = n.DonVi, tinhChat = n.TinhChat,
            giaVon = giaVon.GetValueOrDefault(n.Id),
            chuyenDoi = chuyenDoi[n.Id].OrderBy(x => x.ThuTu).Select(x => new { donVi = x.DonVi, tyLe = x.TyLe, phepTinh = x.PhepTinh })
        });
    }

    // Đơn vị tính có thể chưa có trong danh mục (gõ mới, nhập Excel, dữ liệu cũ): tự thêm để lần sau chọn được.
    public static async Task ThemDonViThieuAsync(NhaHangDbContext db, IEnumerable<string?> cacDonVi)
    {
        var daCo = (await db.DonViTinhs.Select(x => x.Ten).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var dv in cacDonVi.Select(x => KiemTraUtil.ChuanHoa(x, 30)).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
            if (daCo.Add(dv)) db.DonViTinhs.Add(new DonViTinh { Ten = dv });
    }

    // Đồng bộ một món sang nguyên vật liệu: Đồ uống đóng chai, Mặt hàng khác, Bán thành phẩm (giống CUKCUK).
    // Không lưu; người gọi tự SaveChanges.
    public static async Task DongBoMonAsync(NhaHangDbContext db, MonAn mon, bool themDonVi = true)
    {
        var tinhChat = TinhChatTuMon(mon);
        var nvl = await db.NguyenVatLieux.FirstOrDefaultAsync(x => x.MonAnId == mon.Id);
        if (tinhChat == null)
        {
            // Món đổi sang loại không cần đồng bộ: giữ nguyên vật liệu (có thể đã phát sinh kho), bỏ liên kết.
            if (nvl != null) { nvl.MonAnId = null; nvl.TinhChat = NguyenVatLieu; }
            return;
        }
        var ma = KiemTraUtil.ChuanHoa(string.IsNullOrWhiteSpace(mon.MaMon) ? $"MON{mon.Id:000}" : mon.MaMon, 50).ToUpperInvariant();
        if (nvl == null)
        {
            var trungMa = await db.NguyenVatLieux.FirstOrDefaultAsync(x => x.Ma == ma);
            if (trungMa != null && trungMa.MonAnId == null && string.Equals(trungMa.Ten.Trim(), mon.Ten.Trim(), StringComparison.OrdinalIgnoreCase))
                nvl = trungMa;
            else
            {
                if (trungMa != null)
                {
                    var goc = ma.Length > 46 ? ma[..46] : ma;
                    for (var i = 1; await db.NguyenVatLieux.AnyAsync(x => x.Ma == ma); i++) ma = $"{goc}_{i}";
                }
                nvl = new NguyenVatLieu { Ma = ma };
                db.NguyenVatLieux.Add(nvl);
            }
        }
        else if (nvl.Ma != ma && !await db.NguyenVatLieux.AnyAsync(x => x.Ma == ma && x.Id != nvl.Id)) nvl.Ma = ma;
        nvl.MonAnId = mon.Id;
        nvl.Ten = KiemTraUtil.ChuanHoa(mon.Ten, 150);
        nvl.DonVi = KiemTraUtil.ChuanHoa(string.IsNullOrWhiteSpace(mon.DonVi) ? "Cái" : mon.DonVi, 30);
        nvl.TinhChat = tinhChat;
        nvl.NgungTheoDoi = !mon.DangBan;
        if (themDonVi) await ThemDonViThieuAsync(db, [nvl.DonVi]);
    }

    // Đồng bộ toàn bộ món cần có nguyên vật liệu tương ứng (và bỏ liên kết món đã đổi loại).
    public static async Task DongBoTatCaAsync(NhaHangDbContext db)
    {
        var canDongBo = await db.MonAns.Where(x => x.LaBanThanhPham || x.LoaiMon == "Khác" || (x.LoaiMon == "Đồ uống" && x.LoaiDoUong == "Đóng chai")).ToListAsync();
        var idCan = canDongBo.Select(x => x.Id).ToHashSet();
        var monDaLienKet = await db.NguyenVatLieux.Where(x => x.MonAnId != null).Select(x => x.MonAnId!.Value).ToListAsync();
        foreach (var mon in canDongBo) await DongBoMonAsync(db, mon, false);
        foreach (var mon in await db.MonAns.Where(x => monDaLienKet.Contains(x.Id)).ToListAsync())
            if (!idCan.Contains(mon.Id)) await DongBoMonAsync(db, mon, false);
        await ThemDonViThieuAsync(db, canDongBo.Select(x => string.IsNullOrWhiteSpace(x.DonVi) ? "Cái" : x.DonVi));
        await db.SaveChangesAsync();
    }

    // Chạy mỗi lần khởi động (idempotent): kho mặc định, đơn vị tính, chuyển đơn vị quy đổi cũ sang lưới mới, đồng bộ Thực đơn.
    public static async Task KhoiTaoAsync(NhaHangDbContext db)
    {
        if (!await db.Khos.AnyAsync())
            db.Khos.Add(new Models.Kho { Ma = MaKhoMacDinh, Ten = "Kho tổng", GhiChu = "Kho mặc định do hệ thống tạo" });
        if (!await db.DonViTinhs.AnyAsync())
            foreach (var dv in DonViTinhMacDinh) db.DonViTinhs.Add(new DonViTinh { Ten = dv });
        await db.SaveChangesAsync();

        if (!await db.ThietLapHeThongs.AnyAsync(x => x.Ma == KhoaDaChuyenDoiDonVi))
        {
            // Cách ghi cũ: "1 [ĐVT chính] = tỷ lệ [đơn vị quy đổi]" → đổi về ĐVT chính là phép chia.
            var coChuyenDoi = (await db.DonViChuyenDoiNguyenLieus.Select(x => x.NguyenVatLieuId).ToListAsync()).ToHashSet();
            foreach (var n in await db.NguyenVatLieux.Where(x => x.DonViQuyDoi != null && x.DonViQuyDoi != "").ToListAsync())
            {
                if (coChuyenDoi.Contains(n.Id) || string.Equals(n.DonViQuyDoi!.Trim(), n.DonVi.Trim(), StringComparison.OrdinalIgnoreCase) || n.TyLeQuyDoi <= 0) continue;
                db.DonViChuyenDoiNguyenLieus.Add(new DonViChuyenDoiNguyenLieu { NguyenVatLieuId = n.Id, DonVi = n.DonViQuyDoi.Trim(), TyLe = n.TyLeQuyDoi, PhepTinh = "/", ThuTu = 1 });
            }
            db.ThietLapHeThongs.Add(new ThietLapHeThong { Ma = KhoaDaChuyenDoiDonVi, GiaTri = "true", CapNhatLuc = DateTime.Now });
            await db.SaveChangesAsync();
        }

        await DongBoTatCaAsync(db);

        // Mục 2: nhiều kho – dòng phiếu kho cũ (chưa có kho) gán kho ngầm định của nguyên vật liệu, không có thì kho mặc định.
        var dongChuaCoKho = await db.ChiTietPhieuKhos.Where(x => x.KhoId == null).ToListAsync();
        if (dongChuaCoKho.Count > 0)
        {
            var kho = await KhoUtil.LayKhoNgamDinhAsync(db, dongChuaCoKho.Select(x => x.NguyenVatLieuId));
            foreach (var d in dongChuaCoKho) d.KhoId = kho.GetValueOrDefault(d.NguyenVatLieuId);
            await db.SaveChangesAsync();
        }

        var donViDangDung = await db.NguyenVatLieux.Select(x => x.DonVi).ToListAsync();
        donViDangDung.AddRange(await db.DonViChuyenDoiNguyenLieus.Select(x => x.DonVi).ToListAsync());
        await ThemDonViThieuAsync(db, donViDangDung);
        await db.SaveChangesAsync();
    }
}
