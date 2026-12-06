using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;
using QuanLyNhaHangMVC.Util.HeThong;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Kho › Kiểm kê kho (kiểu CUKCUK).
// Luồng: Thêm (chọn kho + kiểm kê đến ngày) → lập biên bản: "Theo sổ" = tồn của kho đến hết ngày đó, người kiểm nhập "Kiểm kê"
// → Cất → bấm Xử lý: thiếu sinh phiếu "Xuất kho kiểm kê", thừa sinh "Nhập kho kiểm kê" (Nguon = "Kiểm kê", NguonId = biên bản).
// Đã xử lý thì không sửa / xóa biên bản; muốn sửa phải xóa phiếu xử lý ở thẻ Xuất kho / Nhập kho trước → biên bản về "Chưa xử lý".
public static class KiemKeKhoUtil
{
    public const string ChuaXuLy = "Chưa xử lý", DaXuLy = "Đã xử lý", KhongChenhLech = "Không có chênh lệch";
    public const string HuongXuat = "Xuất kho", HuongNhap = "Nhập kho";

    // Hướng xử lý của một dòng theo chênh lệch (Kiểm kê − Theo sổ): thiếu → Xuất kho, thừa → Nhập kho, bằng → trống.
    public static string HuongXuLy(decimal theoSo, decimal kiemKe) => kiemKe < theoSo ? HuongXuat : kiemKe > theoSo ? HuongNhap : "";

    // Thời điểm "đến hết ngày" của Kiểm kê đến ngày.
    public static DateTime HetNgay(DateTime ngay) => ngay.Date.AddDays(1).AddTicks(-1);

    // Theo sổ của mọi NVL ở một kho đến hết ngày + đơn giá bình quân tại thời điểm đó (tính giá trị).
    public static async Task<Dictionary<int, (decimal Ton, decimal DonGia)>> LayTheoSoAsync(NhaHangDbContext db, int khoId, DateTime denNgay)
    {
        var luc = HetNgay(denNgay);
        var ton = await KhoUtil.LayTonTheoKhoAsync(db, khoId, luc);
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().Select(x => x.Id).ToListAsync();
        var gia = await PhieuKhoUtil.GiaXuatBinhQuanAsync(db, dsNvl, luc);
        return dsNvl.ToDictionary(id => id, id => (ton.GetValueOrDefault((id, khoId)), gia.GetValueOrDefault(id)));
    }

    // Phiếu xử lý còn tồn tại của từng biên bản (Id biên bản → danh sách phiếu kho).
    public static async Task<ILookup<int, PhieuKho>> LayPhieuXuLyAsync(NhaHangDbContext db, IEnumerable<int> dsBienBan)
    {
        var ids = dsBienBan.ToList();
        var ds = await db.PhieuKhos.AsNoTracking().Where(x => x.Nguon == PhieuKhoUtil.NguonKiemKe && x.NguonId != null && ids.Contains(x.NguonId!.Value))
            .OrderBy(x => x.Id).ToListAsync();
        return ds.ToLookup(x => x.NguonId!.Value);
    }

    public static string TrangThai(KiemKeKho k, IEnumerable<PhieuKho> phieuXuLy) =>
        phieuXuLy.Any() ? DaXuLy : k.ChiTiets.Any(c => c.KiemKe != c.TheoSo) ? ChuaXuLy : KhongChenhLech;

    // Câu chặn sửa / xóa biên bản đã xử lý (Yên yêu cầu: phải xóa phiếu xử lý trước, có thông báo rõ phiếu nào ở thẻ nào).
    public static string CauDaXuLy(KiemKeKho k, IEnumerable<PhieuKho> phieu, string viec) =>
        $"Phiếu kiểm kê {k.SoPhieu} đã xử lý. Hãy xóa {string.Join(" và ", phieu.Select(p => $"phiếu {(p.Loai == PhieuKhoUtil.Nhap ? "nhập" : "xuất")} kho {p.SoPhieu} (Kho › {(p.Loai == PhieuKhoUtil.Nhap ? "Nhập kho" : "Xuất kho")})"))} trước rồi mới {viec} được.";

    // ===================== DANH SÁCH =====================
    public static async Task<List<object>> LayDanhSachAsync(NhaHangDbContext db, DateTime tu, DateTime den)
    {
        var ds = await db.KiemKeKhos.AsNoTracking().Include(x => x.ChiTiets).Include(x => x.ThanhViens)
            .Where(x => x.Ngay >= tu.Date && x.Ngay < den.Date.AddDays(1))
            .OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id).ToListAsync();
        return await DongAsync(db, ds);
    }

    public static async Task<object?> LayMotAsync(NhaHangDbContext db, int id)
    {
        var k = await db.KiemKeKhos.AsNoTracking().Include(x => x.ChiTiets).Include(x => x.ThanhViens).FirstOrDefaultAsync(x => x.Id == id);
        return k == null ? null : (await DongAsync(db, [k]))[0];
    }

    private static async Task<List<object>> DongAsync(NhaHangDbContext db, List<KiemKeKho> ds)
    {
        var ids = ds.Select(x => x.Id).ToList();
        var phieu = await LayPhieuXuLyAsync(db, ids);
        var nvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten, x.DonVi, x.NhomNguyenVatLieuId));
        var nhom = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var kho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten));
        var nv = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        var tep = (await db.TepKiemKeKhos.AsNoTracking().Where(x => ids.Contains(x.KiemKeKhoId)).OrderBy(x => x.Id).ToListAsync()).ToLookup(x => x.KiemKeKhoId);
        return ds.Select(k =>
        {
            var px = phieu[k.Id].ToList();
            var tt = TrangThai(k, px);
            var kh = kho.GetValueOrDefault(k.KhoId);
            return (object)new
            {
                id = k.Id, so = k.SoPhieu, ngay = k.Ngay, denNgay = k.DenNgay, khoId = k.KhoId, kho = kh.Ten ?? "", maKho = kh.Ma ?? "",
                mucDich = k.MucDich ?? "", ketLuan = k.KetLuan ?? "", trangThai = tt, daXuLy = tt == DaXuLy,
                nguoiLap = nv.GetValueOrDefault(k.NguoiLapId, ""),
                // Tham chiếu: các phiếu xử lý đã sinh (bấm để mở ở thẻ Xuất kho / Nhập kho).
                phieuXuLy = px.Select(p => new { id = p.Id, so = p.SoPhieu, loai = p.Loai, ngay = p.Ngay }),
                tep = tep[k.Id].Select(t => new { id = t.Id, ten = t.TenGoc, kichThuoc = t.KichThuoc }),
                thanhVien = k.ThanhViens.OrderBy(t => t.ThuTu).ThenBy(t => t.Id)
                    .Select(t => new { nhanVienId = t.NhanVienId, hoTen = t.HoTen, chucDanh = t.ChucDanh ?? "", daiDien = t.DaiDien ?? "" }),
                chiTiet = k.ChiTiets.OrderBy(c => c.ThuTu).ThenBy(c => c.Id).Select(c =>
                {
                    var n = nvl.GetValueOrDefault(c.NguyenVatLieuId);
                    return new
                    {
                        nvlId = c.NguyenVatLieuId, ma = n.Ma ?? "", ten = n.Ten ?? "", donVi = n.DonVi ?? "",
                        nhom = n.NhomNguyenVatLieuId is int g ? nhom.GetValueOrDefault(g, "") : "",
                        theoSo = c.TheoSo, kiemKe = c.KiemKe, chenhLech = c.KiemKe - c.TheoSo, donGia = c.DonGia,
                        giaTriTheoSo = Math.Round(c.TheoSo * c.DonGia, 0), giaTriKiemKe = Math.Round(c.KiemKe * c.DonGia, 0),
                        giaTriChenhLech = Math.Round(c.KiemKe * c.DonGia, 0) - Math.Round(c.TheoSo * c.DonGia, 0),
                        nguyenNhan = c.NguyenNhan ?? "", xuLy = HuongXuLy(c.TheoSo, c.KiemKe)
                    };
                })
            };
        }).ToList();
    }

    // ===================== XỬ LÝ CHÊNH LỆCH =====================
    // Sinh phiếu xuất (dòng thiếu) và / hoặc phiếu nhập (dòng thừa) theo ngày giờ kiểm kê, tại kho kiểm kê.
    // Đơn giá = bình quân gia quyền tại thời điểm kiểm kê (cùng cách tính giá xuất). Trả về các phiếu đã tạo (chưa SaveChanges cuối).
    public static async Task<List<PhieuKho>> SinhPhieuXuLyAsync(NhaHangDbContext db, KiemKeKho k, int nhanVienId)
    {
        var lech = k.ChiTiets.Where(c => c.KiemKe != c.TheoSo).OrderBy(c => c.ThuTu).ThenBy(c => c.Id).ToList();
        var gia = await PhieuKhoUtil.GiaXuatBinhQuanAsync(db, lech.Select(c => c.NguyenVatLieuId), k.Ngay);
        var kq = new List<PhieuKho>();
        foreach (var (loai, loaiCt, maSo, dong) in new[]
        {
            (PhieuKhoUtil.Xuat, PhieuKhoUtil.XuatKhoKiemKe, SoChungTuUtil.PhieuXuatKho, lech.Where(c => c.KiemKe < c.TheoSo).ToList()),
            (PhieuKhoUtil.Nhap, PhieuKhoUtil.NhapKhoKiemKe, SoChungTuUtil.PhieuNhapKho, lech.Where(c => c.KiemKe > c.TheoSo).ToList()),
        })
        {
            if (dong.Count == 0) continue;
            var so = await SoChungTuUtil.SoTiepTheoAsync(db, maSo);
            var p = new PhieuKho
            {
                SoPhieu = so, Loai = loai, Ngay = k.Ngay, Nguon = PhieuKhoUtil.NguonKiemKe, NguonId = k.Id, NhanVienId = nhanVienId,
                LoaiChungTu = loaiCt, ThamChieu = k.SoPhieu, CapNhatLuc = DateTime.Now,
                GhiChu = $"Xử lý chênh lệch theo biên bản kiểm kê {k.SoPhieu}",
                LyDo = loai == PhieuKhoUtil.Xuat ? "Thiếu so với sổ sách khi kiểm kê" : "Thừa so với sổ sách khi kiểm kê",
            };
            var thuTu = 0;
            foreach (var c in dong)
                p.ChiTiets.Add(new ChiTietPhieuKho
                {
                    NguyenVatLieuId = c.NguyenVatLieuId, SoLuong = Math.Abs(c.KiemKe - c.TheoSo), DonGia = gia.GetValueOrDefault(c.NguyenVatLieuId, c.DonGia),
                    KhoId = k.KhoId, ThuTu = ++thuTu, GhiChu = string.IsNullOrWhiteSpace(c.NguyenNhan) ? null : KiemTraUtil.ChuanHoa(c.NguyenNhan, 250),
                });
            db.PhieuKhos.Add(p);
            await SoChungTuUtil.GhiNhanDaDungAsync(db, maSo, so);
            kq.Add(p);
        }
        return kq;
    }

    // ===================== EXCEL: XUẤT KHẨU NVL KIỂM KÊ / NHẬP KHẨU =====================
    // File cho người đi đếm: mọi NVL đang theo dõi có tồn ở kho hoặc nhận kho này làm kho ngầm định (và các dòng đã có trong biên bản),
    // cột Theo sổ điền sẵn, cột Kiểm kê + Nguyên nhân để nhập. Biên bản có sẵn số kiểm kê thì điền luôn (nút Xuất khẩu của biên bản).
    private const int DongTieuDe = 4, DongDuLieu = 5;
    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true, Co: 11), "CCC0DA", true, "center", "center", true);

    public static async Task<byte[]> TaoExcelAsync(NhaHangDbContext db, int khoId, DateTime denNgay, KiemKeKho? bienBan)
    {
        var kho = await db.Khos.AsNoTracking().FirstAsync(x => x.Id == khoId);
        var theoSo = bienBan == null ? await LayTheoSoAsync(db, khoId, denNgay) : null;
        var nvl = await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync();
        var nhom = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var dong = bienBan != null
            ? bienBan.ChiTiets.OrderBy(c => c.ThuTu).ThenBy(c => c.Id).Select(c => (Nvl: nvl.First(x => x.Id == c.NguyenVatLieuId), c.TheoSo, KiemKe: (decimal?)c.KiemKe, c.NguyenNhan)).ToList()
            : nvl.Where(x => !x.NgungTheoDoi && (theoSo![x.Id].Ton != 0 || x.KhoNgamDinhId == khoId))
                .Select(x => (Nvl: x, TheoSo: theoSo![x.Id].Ton, KiemKe: (decimal?)null, NguyenNhan: (string?)null)).ToList();

        var so = new SoGhi(ChuThuong);
        var t = so.ThemTrang("Kiểm kê kho", mauTab: "7030A0");
        t.Ghi(1, 1, bienBan != null ? $"BIÊN BẢN KIỂM KÊ KHO {bienBan.SoPhieu}" : "DANH SÁCH NGUYÊN VẬT LIỆU KIỂM KÊ", new KieuO(new KieuChu(Dam: true, Co: 13, Mau: "1F4E79")));
        t.Ghi(2, 1, $"Kho: {kho.Ten} ({kho.Ma}) – Kiểm kê đến ngày {denNgay:dd/MM/yyyy}. Nhập số đếm thực tế vào cột Kiểm kê rồi bấm Nhập khẩu trong biên bản kiểm kê.",
            new KieuO(new KieuChu(Nghieng: true, Co: 10, Mau: "595959")));
        t.ChieuCaoDong(1, 22);
        var cot = new (string TieuDe, double Rong, string GoiY)[]
        {
            ("Mã NVL", 16, "Mã NVL|Mã nguyên vật liệu, hệ thống đối chiếu theo cột này. Không sửa."),
            ("Tên nguyên vật liệu", 32, "Tên NVL|Chỉ để đối chiếu."),
            ("Nhóm NVL", 18, "Nhóm NVL|Chỉ để đối chiếu."),
            ("ĐVT", 10, "ĐVT|Đơn vị tính chính. Số Theo sổ và Kiểm kê đều theo đơn vị này."),
            ("Theo sổ", 14, "Theo sổ|Tồn trên hệ thống tính đến hết ngày kiểm kê. Không sửa."),
            ("Kiểm kê", 14, "Kiểm kê|Số lượng đếm thực tế (số ≥ 0, theo ĐVT chính). Bỏ trống = không đưa dòng này vào biên bản."),
            ("Nguyên nhân", 30, "Nguyên nhân|Lý do chênh lệch (nếu có), tối đa 250 ký tự."),
        };
        for (var i = 0; i < cot.Length; i++)
        {
            t.Ghi(DongTieuDe, i + 1, cot[i].TieuDe, KieuTieuDe);
            t.DoRongCot(i + 1, cot[i].Rong);
            t.GoiYO($"{TrangGhi.TenCot(i + 1)}{DongTieuDe}", cot[i].GoiY);
        }
        t.ChieuCaoDong(DongTieuDe, 30);
        t.CoDinh(DongTieuDe, 2);
        var kieuChu = new KieuO(ChuThuong, null, true, "left", "center", false);
        var kieuSo = new KieuO(ChuThuong, null, true, "right", "center", false, "#,##0.###");
        var kieuNhap = new KieuO(ChuThuong, "FFF2CC", true, "right", "center", false, "#,##0.###");
        var kieuNhapChu = new KieuO(ChuThuong, "FFF2CC", true, "left", "center", false);
        var d = DongDuLieu;
        foreach (var x in dong)
        {
            t.Ghi(d, 1, x.Nvl.Ma, kieuChu); t.Ghi(d, 2, x.Nvl.Ten, kieuChu);
            t.Ghi(d, 3, x.Nvl.NhomNguyenVatLieuId is int g ? nhom.GetValueOrDefault(g, "") : "", kieuChu);
            t.Ghi(d, 4, x.Nvl.DonVi, kieuChu);
            t.GhiSo(d, 5, (double)x.TheoSo, kieuSo);
            if (x.KiemKe is decimal kk) t.GhiSo(d, 6, (double)kk, kieuNhap); else t.KieuVung(d, 6, d, 6, kieuNhap);
            if (!string.IsNullOrEmpty(x.NguyenNhan)) t.Ghi(d, 7, x.NguyenNhan!, kieuNhapChu); else t.KieuVung(d, 7, d, 7, kieuNhapChu);
            t.ChieuCaoDong(d, 20);
            d++;
        }
        if (d > DongDuLieu)
        {
            t.RangBuocSo($"F{DongDuLieu}:F{d - 1}", 0, null, false, "Kiểm kê phải là số lớn hơn hoặc bằng 0.", cot[5].GoiY);
            t.RangBuocDoDai($"G{DongDuLieu}:G{d - 1}", 250, "Nguyên nhân tối đa 250 ký tự.", cot[6].GoiY);
        }
        return so.Xuat();
    }

    public sealed record DongDoc(int Dong, string Ma, decimal KiemKe, string? NguyenNhan);

    // Đọc file Xuất khẩu NVL kiểm kê đã điền: lấy Mã NVL + Kiểm kê (+ Nguyên nhân). Dòng bỏ trống Kiểm kê thì bỏ qua.
    public static (List<DongDoc> Dong, List<string> Loi) Doc(SoExcel so)
    {
        var kq = new List<DongDoc>();
        var loi = new List<string>();
        foreach (var trang in so.Trang.Where(x => !x.An))
        {
            foreach (var (dong, hang) in trang.Dong.Where(x => x.Key < 40))
            {
                var cotCuaMa = new Dictionary<string, int>();
                foreach (var (c, o) in hang)
                {
                    var ten = MauThucDonUtil.ChuanHoaTen(o.Chu).Replace("(*)", "").Trim();
                    var ma = ten switch
                    {
                        "ma nvl" or "ma" or "ma nguyen vat lieu" => "MA",
                        "kiem ke" or "so luong kiem ke" or "thuc te" => "KK",
                        "nguyen nhan" => "NN",
                        _ => null
                    };
                    if (ma != null) cotCuaMa.TryAdd(ma, c);
                }
                if (!cotCuaMa.ContainsKey("MA") || !cotCuaMa.ContainsKey("KK")) continue;
                foreach (var (d, h) in trang.Dong.Where(x => x.Key > dong))
                {
                    string Lay(string ma) => cotCuaMa.TryGetValue(ma, out var c) && h.TryGetValue(c, out var o)
                        ? (o.So is double s && !o.LaNgay ? s.ToString("0.##########", CultureInfo.InvariantCulture) : o.Chu).Trim() : "";
                    var maNvl = Lay("MA");
                    var kkChu = Lay("KK");
                    if (maNvl.Length == 0 || kkChu.Length == 0) continue;
                    var soDong = d + 1;
                    if (!decimal.TryParse(kkChu.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var kk) || kk < 0)
                    { loi.Add($"Dòng {soDong}: số kiểm kê của {maNvl} phải là số lớn hơn hoặc bằng 0."); continue; }
                    kq.Add(new DongDoc(soDong, maNvl, kk, Lay("NN") is { Length: > 0 } nn ? nn : null));
                    if (kq.Count >= 1000) return (kq, loi);
                }
                return (kq, loi);
            }
        }
        loi.Add("Không tìm thấy dòng tiêu đề (cần có cột Mã NVL và Kiểm kê). Hãy dùng file Xuất khẩu NVL kiểm kê.");
        return (kq, loi);
    }
}
