using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.HeThong;
using QuanLyNhaHangMVC.Util.MuaHang;

namespace QuanLyNhaHangMVC.Util.KhoHang;

// Mục 3 – Kho (kiểu CUKCUK): hằng số loại phiếu / loại chứng từ, dữ liệu danh mục cho popup, danh sách phiếu theo thẻ,
// kiểm tra tồn khi xuất / chuyển kho và giá xuất bình quân. Dùng cho KhoController và xuất kho bán hàng tự động.
public static class PhieuKhoUtil
{
    // PhieuKho.Loai
    public const string Nhap = "Nhập", Xuat = "Xuất", Chuyen = "Chuyển";

    // PhieuKho.LoaiChungTu
    public const string XuatKhoBanHang = "Xuất kho bán hàng";
    public const string HuyNguyenVatLieu = "Hủy nguyên vật liệu";
    public const string ChuyenKho = "Chuyển kho";
    public const string NhapKhoHuyHoaDon = "Nhập kho do hủy hóa đơn";
    // Phiếu tự sinh khi bấm Xử lý ở biên bản kiểm kê (Nguon = NguonKiemKe, NguonId = Id biên bản).
    public const string XuatKhoKiemKe = "Xuất kho kiểm kê";
    public const string NhapKhoKiemKe = "Nhập kho kiểm kê";

    // PhieuKho.Nguon của phiếu lập ở trang Kho / tự sinh khi bán hàng / khi hủy hóa đơn.
    public const string NguonKho = "Kho";
    public const string NguonBanHangTuDong = "Bán hàng tự động";
    public const string NguonHuyHoaDon = "Hủy hóa đơn";
    // Phiếu lập ở trang phiếu kho cũ (trước Mục 3): phiếu xuất vẫn sửa / xóa được ở trang Kho, phiếu nhập chỉ xóa được.
    public const string NguonThuCong = "Thủ công";
    public const string NguonKiemKe = "Kiểm kê";

    public static bool CoTheSua(PhieuKho p) => p.Nguon is NguonKho or NguonBanHangTuDong || (p.Nguon == NguonThuCong && p.Loai == Xuat);
    // Phiếu xử lý kiểm kê: chỉ xem + xóa (xóa xong biên bản kiểm kê về "Chưa xử lý", sửa lại rồi Xử lý lại).
    public static bool CoTheXoa(PhieuKho p) => CoTheSua(p) || (p.Nguon == NguonThuCong && p.Loai == Nhap) || p.Nguon == NguonKiemKe;

    // Hai loại phiếu xuất được lập tay ở thẻ Xuất kho (Yên chỉ lấy 2 loại; chuyển kho có thẻ riêng).
    public static readonly string[] LoaiXuatChonDuoc = [XuatKhoBanHang, HuyNguyenVatLieu];

    // Lý do hủy nguyên vật liệu (ảnh CUKCUK).
    public static readonly string[] LyDoHuy =
        ["Nguyên vật liệu hỏng do để lâu", "Nguyên vật liệu hết hạn sử dụng", "Nguyên vật liệu hỏng do bảo quản chưa tốt", "Khác"];

    // Đối tượng nhận của phiếu xuất.
    public const string DtNhanVien = "NhanVien", DtNhaCungCap = "NhaCungCap", DtKhachHang = "KhachHang";

    public const string ThuMucTep = "kho";

    // Tên loại chứng từ hiển thị ở lưới. Phiếu cũ (chưa có LoaiChungTu) suy ra từ Loai + Nguon.
    // hinhThucNhapHang: hình thức của phiếu nhập hàng nguồn (Ghi nợ / Thanh toán ngay) để ghi "Phiếu nhập hàng - Ghi nợ NCC".
    public static string TenLoaiChungTu(PhieuKho p, string? hinhThucNhapHang = null, string? quyNhapHang = null)
    {
        if (!string.IsNullOrWhiteSpace(p.LoaiChungTu)) return p.LoaiChungTu!;
        if (p.Nguon == NhapHangUtil.NguonMuaHang)
            return hinhThucNhapHang == PhieuNhapHang.ThanhToanNgay
                ? "Phiếu nhập hàng - " + (quyNhapHang == QuyTienUtil.TienGui ? "Tiền gửi" : "Tiền mặt")
                : "Phiếu nhập hàng - Ghi nợ NCC";
        if (p.Nguon == SoDuKhoUtil.Nguon) return "Tồn kho đầu kỳ";
        return p.Loai switch { Nhap => "Nhập kho khác", Chuyen => ChuyenKho, _ => "Xuất kho khác" };
    }

    // Phiếu chỉ xem ở trang Kho (sửa / xóa ở nơi lập ra nó).
    public static string? NoiSua(PhieuKho p) => p.Nguon switch
    {
        NhapHangUtil.NguonMuaHang => "Mua hàng › Nhập hàng",
        SoDuKhoUtil.Nguon => "Thiết lập hệ thống › Nhập số dư ban đầu",
        NguonHuyHoaDon => "Quản lý bán hàng › Hóa đơn (phiếu tự sinh khi hủy hóa đơn)",
        NguonThuCong => "trang Kho (phiếu nhập thủ công cũ chỉ xóa được, không sửa)",
        NguonKiemKe => "Kho › Kiểm kê kho (phiếu tự sinh khi xử lý kiểm kê: xóa phiếu này rồi sửa biên bản và Xử lý lại)",
        _ => "nơi lập phiếu"
    };

    // ===================== DANH MỤC CHO POPUP =====================
    public static async Task<object> LayDanhMucAsync(NhaHangDbContext db, int nhanVienId)
    {
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var nhomNvl = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var ton = await KhoUtil.LayTonTheoKhoAsync(db);
        var giaVon = await NguyenVatLieuUtil.LayGiaVonAsync(db);
        // Mã vạch: nguyên vật liệu đồng bộ từ Thực đơn (đồ uống đóng chai, mặt hàng khác) dùng mã vạch của món → quét mã ở kiểm kê / nhập hàng.
        var maVachMon = await db.MonAns.AsNoTracking().Where(x => x.MaVach != null).ToDictionaryAsync(x => x.Id, x => x.MaVach!);
        var nvl = (await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync()).Select(n => new
        {
            id = n.Id, ma = n.Ma, ten = n.Ten, donVi = n.DonVi, tinhChat = n.TinhChat, ngung = n.NgungTheoDoi,
            maVach = n.MonAnId is int monId ? maVachMon.GetValueOrDefault(monId) : null,
            nhom = n.NhomNguyenVatLieuId is int g ? nhomNvl.GetValueOrDefault(g) ?? "" : "",
            khoId = n.KhoNgamDinhId, giaVon = giaVon.GetValueOrDefault(n.Id),
            chuyenDoi = chuyenDoi[n.Id].OrderBy(x => x.ThuTu).Select(x => new { donVi = x.DonVi, tyLe = x.TyLe, phepTinh = x.PhepTinh }),
            // Tồn hiện tại theo từng kho (ĐVT chính) để hiện gợi ý trong lưới.
            ton = ton.Where(x => x.Key.NguyenVatLieuId == n.Id).ToDictionary(x => x.Key.KhoId.ToString(), x => x.Value)
        });
        var kho = await db.Khos.AsNoTracking().OrderBy(x => x.Ma).Select(x => new { id = x.Id, ma = x.Ma, ten = x.Ten, ngung = x.NgungTheoDoi }).ToListAsync();
        var nhanVien = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien)
            .Select(x => new { id = x.Id, ma = x.MaNhanVien ?? "", ten = x.HoTen, dangLam = x.DangLamViec, diaChi = x.DiaChi ?? "" }).ToListAsync();
        // Đối tượng nhận: nhân viên, nhà cung cấp, khách hàng (ô chọn dạng bảng có cột Loại).
        var doiTuong = nhanVien.Where(x => x.dangLam).Select(x => new { loai = DtNhanVien, tenLoai = "Nhân viên", id = x.id, ma = x.ma, ten = x.ten, diaChi = x.diaChi })
            .Concat((await db.NhaCungCaps.AsNoTracking().Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ma).ToListAsync())
                .Select(x => new { loai = DtNhaCungCap, tenLoai = "Nhà cung cấp", id = x.Id, ma = x.Ma, ten = x.Ten, diaChi = x.DiaChi ?? "" }))
            .Concat((await db.KhachHangs.AsNoTracking().OrderBy(x => x.Ma).ToListAsync())
                .Select(x => new { loai = DtKhachHang, tenLoai = "Khách hàng", id = x.Id, ma = x.Ma ?? ("KH" + x.Id), ten = x.Ten, diaChi = x.DiaChi ?? "" }))
            .ToList();
        var thietLap = await ThietLapUtil.LayAsync(db);
        return new
        {
            nvl, kho, nhanVien, doiTuong, toi = nhanVienId, khoMacDinh = await KhoUtil.LayKhoMacDinhAsync(db),
            canhBaoQuaTon = ThietLapUtil.Bat(thietLap, XuatKhoBanHangUtil.CanhBaoQuaTon),
            lyDoHuy = LyDoHuy, loaiXuat = LoaiXuatChonDuoc
        };
    }

    // ===================== DANH SÁCH PHIẾU THEO THẺ =====================
    // the: "nhap" (phiếu Loai Nhập), "xuat" (Loai Xuất), "chuyen" (Loai Chuyển).
    public static async Task<List<object>> LayPhieuAsync(NhaHangDbContext db, string the, DateTime tu, DateTime den)
    {
        var loai = the switch { "xuat" => Xuat, "chuyen" => Chuyen, _ => Nhap };
        var dsPhieu = await db.PhieuKhos.AsNoTracking().Include(x => x.ChiTiets)
            .Where(x => x.Loai == loai && x.Ngay >= tu.Date && x.Ngay < den.Date.AddDays(1))
            .OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id).ToListAsync();
        var tenNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten, x.DonVi));
        var tenKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var nv = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        var ncc = await db.NhaCungCaps.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ten, x.DiaChi));
        var ids = dsPhieu.Select(x => x.Id).ToList();
        var idsNhapHang = dsPhieu.Where(x => x.Nguon == NhapHangUtil.NguonMuaHang && x.NguonId != null).Select(x => x.NguonId!.Value).ToList();
        var nhapHang = await db.PhieuNhapHangs.AsNoTracking().Where(x => idsNhapHang.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => (x.HinhThuc, x.Quy));
        var tep = (await db.TepPhieuKhos.AsNoTracking().Where(x => ids.Contains(x.PhieuKhoId)).OrderBy(x => x.Id).ToListAsync()).ToLookup(x => x.PhieuKhoId);
        var soMonBan = (await db.XuatKhoHoaDons.AsNoTracking().Where(x => x.PhieuKhoId != null && ids.Contains(x.PhieuKhoId!.Value)).ToListAsync())
            .ToLookup(x => x.PhieuKhoId!.Value);
        return dsPhieu.Select(p =>
        {
            var nh = p.Nguon == NhapHangUtil.NguonMuaHang && p.NguonId is int nid && nhapHang.TryGetValue(nid, out var x) ? x : default;
            var nccPhieu = p.NhaCungCapId is int n ? ncc.GetValueOrDefault(n) : default;
            var doiTuong = p.DoiTuong ?? nccPhieu.Ten ?? "";
            return (object)new
            {
                id = p.Id, so = p.SoPhieu, ngay = p.Ngay, loai = p.Loai, nguon = p.Nguon, nguonId = p.NguonId,
                loaiChungTu = TenLoaiChungTu(p, nh.HinhThuc, nh.Quy), loaiChungTuGoc = p.LoaiChungTu ?? "",
                lyDo = p.LyDo ?? "", dienGiai = p.GhiChu, doiTuong, doiTuongLoai = p.DoiTuongLoai ?? "", doiTuongId = p.DoiTuongId,
                diaChi = p.DiaChi ?? nccPhieu.DiaChi ?? "", thamChieu = p.ThamChieu ?? "", nguoiVanChuyenId = p.NguoiVanChuyenId,
                nguoiVanChuyen = p.NguoiVanChuyenId is int vc ? nv.GetValueOrDefault(vc, "") : "",
                nguoiLap = nv.GetValueOrDefault(p.NhanVienId, ""),
                chiXem = !CoTheSua(p), coTheXoa = CoTheXoa(p), noiSua = NoiSua(p),
                tuDong = p.Nguon == NguonBanHangTuDong, soDongMon = soMonBan[p.Id].Count(),
                tongTien = Math.Round(p.ChiTiets.Sum(c => c.SoLuong * c.DonGia), 0),
                tep = tep[p.Id].Select(t => new { id = t.Id, ten = t.TenGoc, kichThuoc = t.KichThuoc }),
                chiTiet = p.ChiTiets.OrderBy(c => c.ThuTu).ThenBy(c => c.Id).Select(c =>
                {
                    var t = tenNvl.GetValueOrDefault(c.NguyenVatLieuId);
                    return new
                    {
                        nvlId = c.NguyenVatLieuId, ma = t.Ma ?? "", ten = t.Ten ?? "", donViChinh = t.DonVi ?? "",
                        donVi = c.DonViNhap ?? t.DonVi ?? "", soLuong = c.SoLuongNhap ?? c.SoLuong, soLuongChinh = c.SoLuong,
                        khoId = c.KhoId, kho = c.KhoId is int k ? tenKho.GetValueOrDefault(k, "") : "",
                        khoNhapId = c.KhoNhapId, khoNhap = c.KhoNhapId is int kn ? tenKho.GetValueOrDefault(kn, "") : "",
                        // Đơn giá theo đơn vị đã chọn = giá theo ĐVT chính × số lượng chính ÷ số lượng nhập.
                        donGia = c.SoLuongNhap is decimal sln && sln > 0 ? Math.Round(c.DonGia * c.SoLuong / sln, 2) : c.DonGia,
                        thanhTien = Math.Round(c.SoLuong * c.DonGia, 0), hanSuDung = c.HanSuDung, ghiChu = c.GhiChu ?? ""
                    };
                })
            };
        }).ToList();
    }

    // ===================== TỒN KHO =====================
    public sealed record DongThieu(int NvlId, int KhoId, string Ma, string Ten, string DonVi, string Kho, decimal Ton, decimal CanXuat);

    // Các dòng xuất / chuyển (gom theo NVL + kho xuất, ĐVT chính) vượt tồn của kho đó tính đến thời điểm phiếu.
    // boQuaPhieuId: phiếu đang sửa (tồn tính như chưa có phiếu này).
    public static async Task<List<DongThieu>> KiemTraThieuTonAsync(NhaHangDbContext db, Dictionary<(int Nvl, int Kho), decimal> canXuat,
        DateTime luc, int? boQuaPhieuId)
    {
        if (canXuat.Count == 0) return [];
        var ton = await KhoUtil.LayTonTheoKhoAsync(db, null, luc, boQuaPhieuId);
        var ten = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten, x.DonVi));
        var tenKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        return canXuat.Where(x => x.Value > ton.GetValueOrDefault(x.Key))
            .Select(x =>
            {
                var t = ten.GetValueOrDefault(x.Key.Nvl);
                return new DongThieu(x.Key.Nvl, x.Key.Kho, t.Ma ?? "", t.Ten ?? "", t.DonVi ?? "", tenKho.GetValueOrDefault(x.Key.Kho, ""),
                    ton.GetValueOrDefault(x.Key), x.Value);
            }).OrderBy(x => x.Ma).ToList();
    }

    // Câu hỏi khi thiếu tồn (theo đúng câu CUKCUK), liệt kê mọi dòng thiếu trong một popup.
    public static string CauThieuTon(List<DongThieu> ds, string viec)
    {
        var dong = ds.Take(8).Select(x => $"Nguyên vật liệu <{x.Ma} - {x.Ten}> ở kho <{x.Kho}> còn tồn {So(x.Ton)} ({x.DonVi}), cần {So(x.CanXuat)}");
        return string.Join("; ", dong) + (ds.Count > 8 ? $"; … và {ds.Count - 8} dòng khác" : "")
            + $". Không đủ số lượng để {viec}. Bạn có muốn cất chứng từ không?";
    }

    public static string So(decimal v) => v.ToString("#,##0.###", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));

    // ===================== GIÁ XUẤT =====================
    // Đơn giá xuất (theo ĐVT chính) = bình quân gia quyền các dòng nhập có đơn giá tính đến thời điểm xuất (mọi kho).
    // Chưa có nhập nào trước đó thì dùng giá vốn hiện tại của nguyên vật liệu (0 nếu chưa có).
    public static async Task<Dictionary<int, decimal>> GiaXuatBinhQuanAsync(NhaHangDbContext db, IEnumerable<int> dsNvl, DateTime luc)
    {
        var ids = dsNvl.Distinct().ToList();
        var nhap = await db.ChiTietPhieuKhos.AsNoTracking()
            .Where(x => ids.Contains(x.NguyenVatLieuId) && x.PhieuKho.Loai == Nhap && x.PhieuKho.Ngay <= luc && x.SoLuong > 0 && x.DonGia > 0)
            .Select(x => new { x.NguyenVatLieuId, x.SoLuong, x.DonGia }).ToListAsync();
        var kq = nhap.GroupBy(x => x.NguyenVatLieuId)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(x => x.SoLuong * x.DonGia) / g.Sum(x => x.SoLuong), 2));
        if (ids.Any(x => !kq.ContainsKey(x)))
        {
            var giaVon = await NguyenVatLieuUtil.LayGiaVonAsync(db);
            foreach (var id in ids.Where(x => !kq.ContainsKey(x))) kq[id] = giaVon.GetValueOrDefault(id);
        }
        return kq;
    }
}
