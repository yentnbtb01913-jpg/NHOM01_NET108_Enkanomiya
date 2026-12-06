using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;
using QuanLyNhaHangMVC.Util.MuaHang;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Kho › Tổng hợp tồn kho (báo cáo nhập – xuất – tồn theo kỳ, kiểu CUKCUK) + Chi tiết nhập – xuất – tồn của một nguyên vật liệu.
// Mọi số liệu tính lại từ chứng từ kho (PhieuKhos + ChiTietPhieuKhos), không dùng số lưu sẵn:
//   - Tồn đầu kỳ = nhập − xuất của các chứng từ trước ngày "Từ".
//   - Nhập / Xuất trong kỳ = chứng từ từ đầu ngày "Từ" đến hết ngày "Đến".  Tồn cuối kỳ = Tồn đầu + Nhập − Xuất.
//   - Giá trị mỗi dòng = số lượng × đơn giá ghi trên chứng từ (nhập: giá nhập; xuất / chuyển: giá bình quân lúc cất).
// Phiếu chuyển kho (Yên chốt 05/12):
//   - Lọc một kho: luôn tính – kho chuyển đi ghi Xuất, kho nhận ghi Nhập.
//   - "Tất cả kho": mặc định KHÔNG tính (hàng chỉ đổi chỗ trong nhà hàng, tính vào làm đội cột Nhập / Xuất);
//     tích "Tính cả chuyển kho" thì một dòng chuyển vừa ghi Nhập vừa ghi Xuất cùng số lượng (tồn không đổi).
public static class TongHopTonKhoUtil
{
    public const int SoNgayToiDa = 366;

    // Một dòng phát sinh đã quy theo kho đang lọc: số lượng / giá trị nhập và xuất (một trong hai có thể bằng 0).
    public sealed record PhatSinh(int PhieuKhoId, int NguyenVatLieuId, DateTime Ngay, decimal SlNhap, decimal GtNhap, decimal SlXuat, decimal GtXuat,
        int? KhoId, int? KhoNhapId, string Loai, string? GhiChuDong, int ThuTu);

    public sealed record DongTongHop(int NvlId, string Ma, string Ten, string Nhom, string DonVi, decimal TonToiThieu,
        decimal SlDau, decimal GtDau, decimal SlNhap, decimal GtNhap, decimal SlXuat, decimal GtXuat)
    {
        public decimal SlCuoi => SlDau + SlNhap - SlXuat;
        public decimal GtCuoi => GtDau + GtNhap - GtXuat;
    }

    public static DateTime DauNgay(DateTime d) => d.Date;
    public static DateTime HetNgay(DateTime d) => d.Date.AddDays(1).AddTicks(-1);
    private static decimal Gt(decimal sl, decimal dg) => Math.Round(sl * dg, 2);

    // Lấy mọi dòng chứng từ đến hết ngày "Đến" rồi quy theo kho đang lọc (khoId null = tất cả kho).
    public static async Task<List<PhatSinh>> LayPhatSinhAsync(NhaHangDbContext db, DateTime denNgay, int? khoId, bool tinhChuyen, int? nvlId = null)
    {
        var het = HetNgay(denNgay);
        var q = db.ChiTietPhieuKhos.AsNoTracking().Where(x => x.PhieuKho.Ngay <= het);
        if (nvlId is int n) q = q.Where(x => x.NguyenVatLieuId == n);
        if (khoId is int k) q = q.Where(x => x.KhoId == k || x.KhoNhapId == k);
        var dong = await q.Select(x => new
        {
            x.PhieuKhoId, x.NguyenVatLieuId, x.PhieuKho.Ngay, x.PhieuKho.Loai, x.SoLuong, x.DonGia, x.KhoId, x.KhoNhapId, x.GhiChu, x.ThuTu, x.Id
        }).ToListAsync();

        var kq = new List<PhatSinh>(dong.Count);
        foreach (var x in dong.OrderBy(x => x.Ngay).ThenBy(x => x.PhieuKhoId).ThenBy(x => x.ThuTu).ThenBy(x => x.Id))
        {
            decimal slN = 0, slX = 0;
            if (x.Loai == PhieuKhoUtil.Nhap) slN = x.SoLuong;
            else if (x.Loai == PhieuKhoUtil.Chuyen)
            {
                if (khoId is int kl) { if (x.KhoId == kl) slX = x.SoLuong; if (x.KhoNhapId == kl) slN = x.SoLuong; }
                else if (tinhChuyen) { slN = x.SoLuong; slX = x.SoLuong; }
            }
            else slX = x.SoLuong;
            if (slN == 0 && slX == 0) continue;
            kq.Add(new PhatSinh(x.PhieuKhoId, x.NguyenVatLieuId, x.Ngay, slN, Gt(slN, x.DonGia), slX, Gt(slX, x.DonGia),
                x.KhoId, x.KhoNhapId, x.Loai, x.GhiChu, x.ThuTu));
        }
        return kq;
    }

    // Bảng tổng hợp: mỗi nguyên vật liệu có phát sinh (đầu kỳ, trong kỳ hoặc cuối kỳ khác 0) một dòng, xếp theo mã.
    public static async Task<List<DongTongHop>> TinhAsync(NhaHangDbContext db, DateTime tuNgay, DateTime denNgay, int? khoId, bool tinhChuyen)
    {
        var dau = DauNgay(tuNgay);
        var ps = await LayPhatSinhAsync(db, denNgay, khoId, tinhChuyen);
        var nvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id);
        var nhom = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        return ps.GroupBy(x => x.NguyenVatLieuId).Where(g => nvl.ContainsKey(g.Key)).Select(g =>
        {
            var n = nvl[g.Key];
            var truoc = g.Where(x => x.Ngay < dau).ToList();
            var trong = g.Where(x => x.Ngay >= dau).ToList();
            return new DongTongHop(n.Id, n.Ma, n.Ten, n.NhomNguyenVatLieuId is int ni ? nhom.GetValueOrDefault(ni, "") : "", n.DonVi, n.TonToiThieu,
                truoc.Sum(x => x.SlNhap - x.SlXuat), truoc.Sum(x => x.GtNhap - x.GtXuat),
                trong.Sum(x => x.SlNhap), trong.Sum(x => x.GtNhap), trong.Sum(x => x.SlXuat), trong.Sum(x => x.GtXuat));
        })
        .Where(d => d.SlDau != 0 || d.GtDau != 0 || d.SlNhap != 0 || d.SlXuat != 0 || d.SlCuoi != 0)
        .OrderBy(d => d.Ma).ToList();
    }

    public static object VeJson(DongTongHop d) => new
    {
        nvlId = d.NvlId, ma = d.Ma, ten = d.Ten, nhom = d.Nhom, donVi = d.DonVi, toiThieu = d.TonToiThieu,
        slDau = d.SlDau, gtDau = Math.Round(d.GtDau, 0), slNhap = d.SlNhap, gtNhap = Math.Round(d.GtNhap, 0),
        slXuat = d.SlXuat, gtXuat = Math.Round(d.GtXuat, 0), slCuoi = d.SlCuoi, gtCuoi = Math.Round(d.GtCuoi, 0)
    };

    // ===================== CHI TIẾT NHẬP – XUẤT – TỒN =====================
    public sealed record DongChiTiet(int? PhieuId, string LoaiChungTu, DateTime? Ngay, string SoChungTu, string DienGiai, string DonVi,
        decimal SlNhap, decimal GtNhap, decimal SlXuat, decimal GtXuat, decimal SlTon, decimal GtTon, string GhiChu, bool LaDauKy);

    public sealed record KetQuaChiTiet(NguyenVatLieu Nvl, string Nhom, List<DongChiTiet> Dong);

    // Dòng đầu: tồn đầu kỳ; mỗi dòng sau là một chứng từ trong kỳ (cùng phiếu có nhiều dòng cùng NVL thì gộp), tồn cộng dồn.
    public static async Task<KetQuaChiTiet?> ChiTietAsync(NhaHangDbContext db, int nvlId, DateTime tuNgay, DateTime denNgay, int? khoId, bool tinhChuyen)
    {
        var n = await db.NguyenVatLieux.AsNoTracking().FirstOrDefaultAsync(x => x.Id == nvlId);
        if (n == null) return null;
        var nhom = n.NhomNguyenVatLieuId is int ni ? await db.NhomNguyenVatLieus.Where(x => x.Id == ni).Select(x => x.Ten).FirstOrDefaultAsync() ?? "" : "";
        var dau = DauNgay(tuNgay);
        var ps = await LayPhatSinhAsync(db, denNgay, khoId, tinhChuyen, nvlId);
        var truoc = ps.Where(x => x.Ngay < dau).ToList();
        decimal slTon = truoc.Sum(x => x.SlNhap - x.SlXuat), gtTon = truoc.Sum(x => x.GtNhap - x.GtXuat);
        var dong = new List<DongChiTiet>
        {
            new(null, "Tồn đầu kỳ", null, "", $"Số tồn trước ngày {dau:dd/MM/yyyy}", n.DonVi, 0, 0, 0, 0, slTon, gtTon, "", true)
        };

        var trong = ps.Where(x => x.Ngay >= dau).ToList();
        var idsPhieu = trong.Select(x => x.PhieuKhoId).Distinct().ToList();
        var phieu = await db.PhieuKhos.AsNoTracking().Where(x => idsPhieu.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var idsNhapHang = phieu.Values.Where(x => x.Nguon == NhapHangUtil.NguonMuaHang && x.NguonId != null).Select(x => x.NguonId!.Value).ToList();
        var nhapHang = await db.PhieuNhapHangs.AsNoTracking().Where(x => idsNhapHang.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => (x.HinhThuc, x.Quy));
        var tenKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        string Kho(int? id) => id is int k ? tenKho.GetValueOrDefault(k, "") : "";

        foreach (var g in trong.GroupBy(x => x.PhieuKhoId))
        {
            if (!phieu.TryGetValue(g.Key, out var p)) continue;
            var nh = p.Nguon == NhapHangUtil.NguonMuaHang && p.NguonId is int nid && nhapHang.TryGetValue(nid, out var v) ? v : default;
            var dau1 = g.First();
            decimal slN = g.Sum(x => x.SlNhap), gtN = g.Sum(x => x.GtNhap), slX = g.Sum(x => x.SlXuat), gtX = g.Sum(x => x.GtXuat);
            slTon += slN - slX; gtTon += gtN - gtX;
            var dienGiai = !string.IsNullOrWhiteSpace(p.GhiChu) ? p.GhiChu : p.LyDo ?? p.DoiTuong ?? "";
            // Ghi chú: phiếu chuyển ghi đường đi; "Tất cả kho" ghi kho của dòng; kèm ghi chú dòng (nếu có).
            var ghiChu = new List<string>();
            if (p.Loai == PhieuKhoUtil.Chuyen) ghiChu.Add($"{Kho(dau1.KhoId)} → {Kho(dau1.KhoNhapId)}");
            else if (khoId == null && dau1.KhoId != null) ghiChu.Add(Kho(dau1.KhoId));
            ghiChu.AddRange(g.Select(x => x.GhiChuDong).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()!);
            dong.Add(new DongChiTiet(p.Id, PhieuKhoUtil.TenLoaiChungTu(p, nh.HinhThuc, nh.Quy), p.Ngay, p.SoPhieu, dienGiai, n.DonVi,
                slN, gtN, slX, gtX, slTon, gtTon, string.Join(" · ", ghiChu.Where(x => !string.IsNullOrWhiteSpace(x))), false));
        }
        return new KetQuaChiTiet(n, nhom, dong);
    }

    public static object VeJson(DongChiTiet d) => new
    {
        phieuId = d.PhieuId, loaiChungTu = d.LoaiChungTu, ngay = d.Ngay, so = d.SoChungTu, dienGiai = d.DienGiai, donVi = d.DonVi,
        slNhap = d.SlNhap, gtNhap = Math.Round(d.GtNhap, 0), slXuat = d.SlXuat, gtXuat = Math.Round(d.GtXuat, 0),
        slTon = d.SlTon, gtTon = Math.Round(d.GtTon, 0), ghiChu = d.GhiChu, dauKy = d.LaDauKy
    };

    // Dòng phụ đề dùng chung cho báo cáo, bản in và Excel.
    public static string MoTaLoc(DateTime tu, DateTime den, string tenKho, bool tatCaKho, bool tinhChuyen) =>
        $"Kho: {tenKho} · Từ ngày {tu:dd/MM/yyyy} đến ngày {den:dd/MM/yyyy}"
        + (tatCaKho ? (tinhChuyen ? " · Có tính chuyển kho" : " · Không tính chuyển kho") : "");

    // ===================== EXCEL =====================
    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true, Co: 11), "DDEBF7", true, "center", "center", true);
    private static readonly KieuO KieuChu1 = new(ChuThuong, null, true, "left", "center", false);
    private static readonly KieuO KieuSl = new(ChuThuong, null, true, "right", "center", false, "#,##0.###;[Red]-#,##0.###;0");
    private static readonly KieuO KieuGt = new(ChuThuong, null, true, "right", "center", false, "#,##0;[Red]-#,##0;0");
    private static readonly KieuO KieuSlDam = new(new KieuChu(Dam: true, Co: 11), "F2F2F2", true, "right", "center", false, "#,##0.###;[Red]-#,##0.###;0");
    private static readonly KieuO KieuGtDam = new(new KieuChu(Dam: true, Co: 11), "F2F2F2", true, "right", "center", false, "#,##0;[Red]-#,##0;0");
    private static readonly KieuO KieuChuDam = new(new KieuChu(Dam: true, Co: 11), "F2F2F2", true, "left", "center", false);

    private static void TieuDe(TrangGhi t, string ten, string moTa)
    {
        t.Ghi(1, 1, ten, new KieuO(new KieuChu(Dam: true, Co: 14, Mau: "1F4E79")));
        t.Ghi(2, 1, moTa, new KieuO(new KieuChu(Nghieng: true, Co: 10, Mau: "595959")));
        t.ChieuCaoDong(1, 24);
    }

    // Tiêu đề 2 tầng: cột đơn gộp dọc, nhóm (Tồn đầu kỳ / Nhập / Xuất / Tồn cuối kỳ) gộp ngang trên "Số lượng | Giá trị".
    private static void HaiTang(TrangGhi t, int dong, IReadOnlyList<(string Ten, double Rong)> don, IReadOnlyList<string> nhom, (string Ten, double Rong)[] sau)
    {
        var c = 1;
        foreach (var (ten, rong) in don) { t.Ghi(dong, c, ten, KieuTieuDe); t.Ghi(dong + 1, c, "", KieuTieuDe); t.Gop(dong, c, dong + 1, c); t.DoRongCot(c, rong); c++; }
        foreach (var ten in nhom)
        {
            t.Ghi(dong, c, ten, KieuTieuDe); t.Ghi(dong, c + 1, "", KieuTieuDe); t.Gop(dong, c, dong, c + 1);
            t.Ghi(dong + 1, c, "Số lượng", KieuTieuDe); t.Ghi(dong + 1, c + 1, "Giá trị", KieuTieuDe);
            t.DoRongCot(c, 14); t.DoRongCot(c + 1, 16); c += 2;
        }
        foreach (var (ten, rong) in sau) { t.Ghi(dong, c, ten, KieuTieuDe); t.Ghi(dong + 1, c, "", KieuTieuDe); t.Gop(dong, c, dong + 1, c); t.DoRongCot(c, rong); c++; }
        t.ChieuCaoDong(dong, 22); t.ChieuCaoDong(dong + 1, 22);
        t.CoDinh(dong + 1, don.Count);
    }

    public static byte[] TaoExcel(List<DongTongHop> ds, string moTa)
    {
        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang("Tổng hợp tồn kho", mauTab: "1F4E79");
        TieuDe(t, "TỔNG HỢP TỒN KHO", moTa);
        HaiTang(t, 4, [("STT", 6), ("Mã NVL", 14), ("Tên nguyên vật liệu", 32), ("Nhóm NVL", 18), ("ĐVT", 9)],
            ["Tồn đầu kỳ", "Nhập kho", "Xuất kho", "Tồn cuối kỳ"], []);
        var d = 6;
        var stt = 0;
        foreach (var x in ds)
        {
            t.GhiSo(d, 1, ++stt, new KieuO(ChuThuong, null, true, "center", "center", false));
            t.Ghi(d, 2, x.Ma, KieuChu1); t.Ghi(d, 3, x.Ten, KieuChu1); t.Ghi(d, 4, x.Nhom, KieuChu1); t.Ghi(d, 5, x.DonVi, KieuChu1);
            var gt = new[] { (x.SlDau, x.GtDau), (x.SlNhap, x.GtNhap), (x.SlXuat, x.GtXuat), (x.SlCuoi, x.GtCuoi) };
            for (var i = 0; i < gt.Length; i++) { t.GhiSo(d, 6 + i * 2, (double)gt[i].Item1, KieuSl); t.GhiSo(d, 7 + i * 2, (double)Math.Round(gt[i].Item2, 0), KieuGt); }
            d++;
        }
        t.Ghi(d, 1, $"Cộng ({ds.Count} nguyên vật liệu)", KieuChuDam);
        for (var c = 2; c <= 5; c++) t.Ghi(d, c, "", KieuChuDam);
        t.Gop(d, 1, d, 5);
        // Số lượng các NVL khác đơn vị tính không cộng được với nhau → dòng Cộng chỉ cộng giá trị (như CUKCUK).
        for (var i = 0; i < 4; i++)
        {
            t.Ghi(d, 6 + i * 2, "", KieuSlDam);
            if (ds.Count > 0) t.GhiCongThuc(d, 7 + i * 2, $"SUM({TrangGhi.TenCot(7 + i * 2)}6:{TrangGhi.TenCot(7 + i * 2)}{d - 1})", KieuGtDam);
            else t.GhiSo(d, 7 + i * 2, 0, KieuGtDam);
        }
        return so.Xuat();
    }

    public static byte[] TaoExcelChiTiet(KetQuaChiTiet ct, string moTa)
    {
        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang("Chi tiết nhập xuất tồn", mauTab: "1F4E79");
        TieuDe(t, $"CHI TIẾT NHẬP – XUẤT – TỒN: {ct.Nvl.Ma} – {ct.Nvl.Ten}", moTa + $" · ĐVT: {ct.Nvl.DonVi}" + (ct.Nhom != "" ? $" · Nhóm: {ct.Nhom}" : ""));
        HaiTang(t, 4, [("Loại chứng từ", 28), ("Ngày", 12), ("Số chứng từ", 14), ("Diễn giải", 36), ("ĐVT", 9)],
            ["Nhập", "Xuất", "Tồn"], [("Ghi chú", 30)]);
        var d = 6;
        var kieuNgay = new KieuO(ChuThuong, null, true, "center", "center", false);
        foreach (var x in ct.Dong)
        {
            var kChu = x.LaDauKy ? KieuChuDam : KieuChu1;
            t.Ghi(d, 1, x.LoaiChungTu, kChu); t.Ghi(d, 2, x.Ngay?.ToString("dd/MM/yyyy") ?? "", x.LaDauKy ? KieuChuDam : kieuNgay);
            t.Ghi(d, 3, x.SoChungTu, kChu); t.Ghi(d, 4, x.DienGiai, kChu); t.Ghi(d, 5, x.DonVi, kChu);
            var ks = x.LaDauKy ? KieuSlDam : KieuSl; var kg = x.LaDauKy ? KieuGtDam : KieuGt;
            if (x.LaDauKy) { for (var c = 6; c <= 9; c++) t.Ghi(d, c, "", ks); }
            else { t.GhiSo(d, 6, (double)x.SlNhap, ks); t.GhiSo(d, 7, (double)Math.Round(x.GtNhap, 0), kg); t.GhiSo(d, 8, (double)x.SlXuat, ks); t.GhiSo(d, 9, (double)Math.Round(x.GtXuat, 0), kg); }
            t.GhiSo(d, 10, (double)x.SlTon, ks); t.GhiSo(d, 11, (double)Math.Round(x.GtTon, 0), kg);
            t.Ghi(d, 12, x.GhiChu, kChu);
            d++;
        }
        var ps = ct.Dong.Where(x => !x.LaDauKy).ToList();
        var cuoi = ct.Dong[^1];
        t.Ghi(d, 1, "Cộng", KieuChuDam);
        for (var c = 2; c <= 5; c++) t.Ghi(d, c, "", KieuChuDam);
        t.Gop(d, 1, d, 5);
        t.GhiSo(d, 6, (double)ps.Sum(x => x.SlNhap), KieuSlDam); t.GhiSo(d, 7, (double)Math.Round(ps.Sum(x => x.GtNhap), 0), KieuGtDam);
        t.GhiSo(d, 8, (double)ps.Sum(x => x.SlXuat), KieuSlDam); t.GhiSo(d, 9, (double)Math.Round(ps.Sum(x => x.GtXuat), 0), KieuGtDam);
        t.GhiSo(d, 10, (double)cuoi.SlTon, KieuSlDam); t.GhiSo(d, 11, (double)Math.Round(cuoi.GtTon, 0), KieuGtDam);
        t.Ghi(d, 12, "", KieuChuDam);
        return so.Xuat();
    }
}
