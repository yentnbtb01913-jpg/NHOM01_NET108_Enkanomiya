using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.KhoHang;

namespace QuanLyNhaHangMVC.Util.MuaHang;

// Mục 2 – Mua hàng › Nhập hàng: dữ liệu danh mục cho popup, danh sách phiếu theo kỳ, kiểm tra tồn kho khi sửa/xóa,
// tài liệu đính kèm (ảnh / PDF hóa đơn). Phiếu nhập hàng và phiếu nhập kho tự sinh dùng chung một số phiếu (NK...).
public static class NhapHangUtil
{
    public const string NguonMuaHang = "Mua hàng";
    // GiaoDichQuy.LoaiPhieu của phiếu chi tự sinh khi nhập hàng thanh toán ngay (chỉ sửa / xóa từ Mua hàng).
    public const string LoaiPhieuChiMuaHang = "Mua hàng";
    public const int SoTepToiDa = 5;
    public const long DungLuongTepToiDa = 5 * 1024 * 1024;

    // ===================== DANH MỤC CHO POPUP =====================
    public static async Task<object> LayDanhMucAsync(NhaHangDbContext db, int nhanVienId)
    {
        var chuyenDoi = (await db.DonViChuyenDoiNguyenLieus.AsNoTracking().ToListAsync()).ToLookup(x => x.NguyenVatLieuId);
        var nhomNvl = await db.NhomNguyenVatLieus.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        // Mã vạch: nguyên vật liệu đồng bộ từ Thực đơn (đồ uống đóng chai, mặt hàng khác) dùng mã vạch của món → quét mã ở kiểm kê / nhập hàng.
        var maVachMon = await db.MonAns.AsNoTracking().Where(x => x.MaVach != null).ToDictionaryAsync(x => x.Id, x => x.MaVach!);
        var nvl = (await db.NguyenVatLieux.AsNoTracking().OrderBy(x => x.Ma).ToListAsync()).Select(n => new
        {
            id = n.Id, ma = n.Ma, ten = n.Ten, donVi = n.DonVi, tinhChat = n.TinhChat, ngung = n.NgungTheoDoi,
            maVach = n.MonAnId is int monId ? maVachMon.GetValueOrDefault(monId) : null,
            nhom = n.NhomNguyenVatLieuId is int g ? nhomNvl.GetValueOrDefault(g) ?? "" : "",
            khoId = n.KhoNgamDinhId, hanSuDung = n.HanSuDung, donViHan = n.DonViHanSuDung,
            chuyenDoi = chuyenDoi[n.Id].OrderBy(x => x.ThuTu).Select(x => new { donVi = x.DonVi, tyLe = x.TyLe, phepTinh = x.PhepTinh })
        });
        // Công nợ hiện tại của từng nhà cung cấp và phần đã quá hạn nợ (để cảnh báo khi lập phiếu ghi nợ).
        var phieuNo = (await CongNoNhaCungCapUtil.LayPhieuNoAsync(db)).ToLookup(x => x.NhaCungCapId);
        var ncc = (await db.NhaCungCaps.AsNoTracking().OrderBy(x => x.Ma).ToListAsync()).Select(n => new
        {
            id = n.Id, ma = n.Ma, ten = n.Ten, ngung = n.NgungTheoDoi, laCaNhan = n.LaCaNhan, diaChi = n.DiaChi ?? "",
            soNoToiDa = n.SoNoToiDa, hanNo = n.HanNo, conNo = phieuNo[n.Id].Sum(x => x.ConNo),
            quaHan = n.HanNo > 0 ? phieuNo[n.Id].Where(x => x.Ngay.Date.AddDays(n.HanNo) < DateTime.Today).Sum(x => x.ConNo) : 0m
        });
        var kho = await db.Khos.AsNoTracking().OrderBy(x => x.Ma).Select(x => new { id = x.Id, ma = x.Ma, ten = x.Ten, ngung = x.NgungTheoDoi }).ToListAsync();
        var nhanVien = await db.NhanViens.AsNoTracking().OrderBy(x => x.MaNhanVien)
            .Select(x => new { id = x.Id, ma = x.MaNhanVien ?? "", ten = x.HoTen, dangLam = x.DangLamViec }).ToListAsync();
        var taiKhoan = (await db.TheNganHangs.AsNoTracking().Where(x => x.Loai == TheNganHang.LoaiQr).OrderBy(x => x.ThuTu).ToListAsync())
            .Select(t => new { id = t.Id, ten = TheNganHangUtil.TenHienThi(t, t.Loai), dangDung = t.DangDung });
        return new { nvl, ncc, kho, nhanVien, taiKhoan, toi = nhanVienId, khoMacDinh = await KhoUtil.LayKhoMacDinhAsync(db) };
    }

    // ===================== DANH SÁCH PHIẾU =====================
    public static async Task<List<object>> LayPhieuAsync(NhaHangDbContext db, DateTime tu, DateTime den)
    {
        // Tra tên NVL / NCC bằng từ điển (không phụ thuộc nạp điều hướng).
        var tenNvl = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten));
        var tenNcc = await db.NhaCungCaps.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ma, x.Ten));
        var dsPhieu = await db.PhieuNhapHangs.AsNoTracking().Include(x => x.ChiTiets)
            .Where(x => x.Ngay >= tu.Date && x.Ngay < den.Date.AddDays(1)).OrderByDescending(x => x.Ngay).ThenByDescending(x => x.Id).ToListAsync();
        var ids = dsPhieu.Select(x => x.Id).ToList();
        var daTra = (await db.PhanBoTraNoNhaCungCaps.AsNoTracking().Where(x => ids.Contains(x.PhieuNhapHangId)).ToListAsync())
            .GroupBy(x => x.PhieuNhapHangId).ToDictionary(g => g.Key, g => g.Sum(x => x.SoTien));
        var idsChi = dsPhieu.Where(x => x.GiaoDichQuyId != null).Select(x => x.GiaoDichQuyId!.Value).ToList();
        var phieuChi = await db.GiaoDichQuys.AsNoTracking().Where(x => idsChi.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var tep = (await db.TepPhieuNhapHangs.AsNoTracking().Where(x => ids.Contains(x.PhieuNhapHangId)).OrderBy(x => x.Id).ToListAsync()).ToLookup(x => x.PhieuNhapHangId);
        var kho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var nv = await db.NhanViens.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.HoTen);
        return dsPhieu.Select(p =>
        {
            var chi = p.GiaoDichQuyId is int gid ? phieuChi.GetValueOrDefault(gid) : null;
            return (object)new
            {
                id = p.Id, so = p.SoPhieu, ngay = p.Ngay, nccId = p.NhaCungCapId,
                nccMa = p.NhaCungCapId is int n1 ? tenNcc.GetValueOrDefault(n1).Ma ?? "" : "", ncc = p.NhaCungCapId is int n2 ? tenNcc.GetValueOrDefault(n2).Ten ?? "" : "",
                hinhThuc = p.HinhThuc, quy = p.Quy, theId = p.TheNganHangId, tongTien = p.TongTien, dienGiai = p.DienGiai ?? "",
                nguoiGiao = p.NguoiGiao ?? "", thamChieu = p.ThamChieu ?? "", nvMuaHangId = p.NhanVienMuaHangId,
                nvMuaHang = p.NhanVienMuaHangId is int m ? nv.GetValueOrDefault(m, "") : "", nguoiLap = nv.GetValueOrDefault(p.NhanVienId, ""),
                nhanKemHoaDon = p.NhanKemHoaDon, kyHieuHoaDon = p.KyHieuHoaDon ?? "", soHoaDon = p.SoHoaDon ?? "", ngayHoaDon = p.NgayHoaDon,
                daTra = daTra.GetValueOrDefault(p.Id),
                phieuChi = chi == null ? null : new { id = chi.Id, so = chi.SoChungTu ?? "", nguoiNhan = chi.DoiTuong ?? "", lyDo = chi.NoiDung, theId = chi.TheNganHangId },
                tep = tep[p.Id].Select(t => new { id = t.Id, ten = t.TenGoc, kichThuoc = t.KichThuoc }),
                chiTiet = p.ChiTiets.OrderBy(c => c.ThuTu).ThenBy(c => c.Id).Select(c => new
                {
                    nvlId = c.NguyenVatLieuId, ma = tenNvl.GetValueOrDefault(c.NguyenVatLieuId).Ma ?? "", ten = tenNvl.GetValueOrDefault(c.NguyenVatLieuId).Ten ?? "", donVi = c.DonVi, khoId = c.KhoId,
                    kho = kho.GetValueOrDefault(c.KhoId, ""), soLuong = c.SoLuong, donGia = c.DonGia, thanhTien = c.ThanhTien,
                    hanSuDung = c.HanSuDung, ghiChu = c.GhiChu ?? ""
                })
            };
        }).ToList();
    }

    // ===================== TỒN KHO KHI SỬA / XÓA =====================
    // Sửa giảm hoặc xóa phiếu nhập không được làm tồn kho (theo từng kho) bị âm vì phần hàng đó đã xuất dùng.
    // cu / moi: số lượng theo ĐVT chính của phiếu nhập kho trước và sau khi sửa (moi rỗng = xóa).
    public static async Task<string?> KiemTraTonKhiGiamAsync(NhaHangDbContext db,
        Dictionary<(int Nvl, int Kho), decimal> cu, Dictionary<(int Nvl, int Kho), decimal> moi)
    {
        var giam = cu.Keys.Union(moi.Keys).Where(k => moi.GetValueOrDefault(k) < cu.GetValueOrDefault(k)).ToList();
        if (giam.Count == 0) return null;
        var ton = await KhoUtil.LayTonTheoKhoAsync(db);
        var ten = await db.NguyenVatLieux.AsNoTracking().ToDictionaryAsync(x => x.Id, x => (x.Ten, x.DonVi));
        var tenKho = await db.Khos.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten);
        var am = giam.Select(k => (k, tonMoi: ton.GetValueOrDefault(k) - cu.GetValueOrDefault(k) + moi.GetValueOrDefault(k)))
            .Where(x => x.tonMoi < 0)
            .Select(x => $"{ten.GetValueOrDefault(x.k.Nvl).Ten} ở {tenKho.GetValueOrDefault(x.k.Kho, "kho")} (tồn sẽ là {x.tonMoi:0.###} {ten.GetValueOrDefault(x.k.Nvl).DonVi})")
            .ToList();
        return am.Count == 0 ? null
            : "Không giảm được số lượng nhập vì hàng đã xuất dùng: " + string.Join(", ", am.Take(5)) + (am.Count > 5 ? "…" : "") + ".";
    }

    // Số lượng (ĐVT chính) theo nguyên vật liệu + kho của một phiếu nhập kho.
    public static Dictionary<(int Nvl, int Kho), decimal> GomTheoKho(IEnumerable<ChiTietPhieuKho> dong) =>
        dong.Where(x => x.KhoId != null).GroupBy(x => (x.NguyenVatLieuId, x.KhoId!.Value)).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));

    // Hạn sử dụng gợi ý = ngày nhập + hạn sử dụng khai trong danh mục (Ngày / Tháng / Năm). 0 = không có hạn.
    public static DateTime? HanSuDungGoiY(DateTime ngayNhap, int han, string? donVi) => han <= 0 ? null : donVi switch
    {
        "Tháng" => ngayNhap.Date.AddMonths(han),
        "Năm" => ngayNhap.Date.AddYears(han),
        _ => ngayNhap.Date.AddDays(han)
    };

    // ===================== TÀI LIỆU ĐÍNH KÈM =====================
    // Lưu ngoài wwwroot (App_Data/mua-hang) để chỉ người đăng nhập tải qua MuaHang/Tep; nhận JPG, PNG, WEBP, PDF ≤ 5 MB (kiểm tra byte đầu).
    // thuMucCon: "mua-hang" (phiếu nhập hàng) hoặc "kho" (phiếu xuất kho / chuyển kho) – dùng chung cách kiểm tra tệp.
    public static string ThuMucTep(string thuMucGoc, string thuMucCon = "mua-hang") => Path.Combine(thuMucGoc, "App_Data", thuMucCon);

    public static async Task<(string TenLuu, long KichThuoc)> LuuTepAsync(IFormFile tep, string thuMucGoc, string thuMucCon = "mua-hang")
    {
        if (tep.Length <= 0 || tep.Length > DungLuongTepToiDa) throw new ArgumentException($"Tệp \"{tep.FileName}\" phải nhỏ hơn 5 MB.");
        var duoi = Path.GetExtension(tep.FileName).ToLowerInvariant();
        await using var luong = new MemoryStream();
        await tep.CopyToAsync(luong);
        var dau = luong.ToArray().Take(12).ToArray();
        var laPng = dau.Length >= 8 && dau.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var laJpg = dau.Length >= 3 && dau[0] == 255 && dau[1] == 216 && dau[2] == 255;
        var laWebp = dau.Length >= 12 && System.Text.Encoding.ASCII.GetString(dau, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(dau, 8, 4) == "WEBP";
        var laPdf = dau.Length >= 5 && System.Text.Encoding.ASCII.GetString(dau, 0, 5) == "%PDF-";
        var hopLe = (duoi == ".png" && laPng) || (duoi is ".jpg" or ".jpeg" && laJpg) || (duoi == ".webp" && laWebp) || (duoi == ".pdf" && laPdf);
        if (!hopLe) throw new ArgumentException($"Tệp \"{tep.FileName}\" không đúng định dạng. Chỉ nhận ảnh JPG, PNG, WEBP hoặc PDF.");
        var thuMuc = ThuMucTep(thuMucGoc, thuMucCon);
        Directory.CreateDirectory(thuMuc);
        var tenLuu = Guid.NewGuid().ToString("N") + (duoi == ".jpeg" ? ".jpg" : duoi);
        await File.WriteAllBytesAsync(Path.Combine(thuMuc, tenLuu), luong.ToArray());
        return (tenLuu, tep.Length);
    }

    public static void XoaTep(string thuMucGoc, string tenLuu, string thuMucCon = "mua-hang")
    {
        try
        {
            var duongDan = Path.Combine(ThuMucTep(thuMucGoc, thuMucCon), Path.GetFileName(tenLuu));
            if (File.Exists(duongDan)) File.Delete(duongDan);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static string LoaiNoiDung(string tenLuu) => Path.GetExtension(tenLuu).ToLowerInvariant() switch
    {
        ".png" => "image/png", ".webp" => "image/webp", ".pdf" => "application/pdf", _ => "image/jpeg"
    };

    // Dùng cho popup NVL / lưới phiếu: quy số lượng về ĐVT chính (ném ArgumentException nếu đơn vị chưa khai báo).
    public static decimal VeDonViChinh(decimal soLuong, string donVi, NguyenVatLieu n, IEnumerable<DonViChuyenDoiNguyenLieu> chuyenDoi) =>
        NguyenVatLieuUtil.VeDonViChinh(soLuong, donVi, n.DonVi, chuyenDoi);
}
