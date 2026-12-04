using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;
using static QuanLyNhaHangMVC.Util.Excel.ExcelDanhMucUtil;

namespace QuanLyNhaHangMVC.Util.DoiTac;

// Excel Danh mục › Nhà cung cấp (Tổ chức / Cá nhân, nhóm Người liên hệ riêng).
public static class ExcelNhaCungCapUtil
{
    private const string NhomLienHe = "Người liên hệ (chỉ dùng cho Tổ chức)";

    public static readonly MauExcel Mau = new("Nhà cung cấp", "C55A11",
        "MẪU NHẬP KHẨU NHÀ CUNG CẤP – ENKANOMIYA (cột có dấu (*) là bắt buộc; chọn ô để xem hướng dẫn)", "nhà cung cấp",
    [
        new("LOAI", "Loại", false, 12, "Loại|Chọn Tổ chức hoặc Cá nhân. Bỏ trống = Tổ chức.", ["loai", "loai nha cung cap", "to chuc ca nhan"], DanhSach: "DS_Loai"),
        new("MA", "Mã nhà cung cấp", true, 17, "Mã nhà cung cấp (*)|Không được trùng, VD NCC000001. Gõ mã đầu rồi kéo xuống để Excel tự tăng.", ["ma nha cung cap", "ma ncc", "ma"], DoDai: 30),
        new("TEN", "Tên nhà cung cấp", true, 32, "Tên nhà cung cấp (*)|Tên công ty / cửa hàng / người bán, tối đa 200 ký tự.", ["ten nha cung cap", "ten ncc", "ten"], DoDai: 200),
        new("NHOM", "Nhóm nhà cung cấp", false, 20, "Nhóm nhà cung cấp|Chọn nhóm có sẵn. Gõ tên nhóm mới thì hệ thống tự tạo nhóm khi nhập.", ["nhom nha cung cap", "nhom ncc", "nhom"], DanhSach: "DS_NhomNCC", ChanDs: false),
        new("DIACHI", "Địa chỉ", false, 34, "Địa chỉ|Tối đa 255 ký tự.", ["dia chi"], DoDai: 255),
        new("MST", "MST/CCCD", false, 16, "MST/CCCD|Tổ chức: mã số thuế 10 hoặc 13 chữ số (hoặc CCCD 12 số). Cá nhân: số CCCD 12 chữ số.", ["mst cccd", "ma so thue", "mst", "cccd", "so cccd"], DoDai: 20),
        new("NGAYCAP", "Ngày cấp", false, 13, "Ngày cấp|Chỉ dùng cho Cá nhân: ngày cấp CCCD, định dạng ngày/tháng/năm, VD 25/12/2021.", ["ngay cap"], Kieu: "ngay"),
        new("NOICAP", "Nơi cấp", false, 24, "Nơi cấp|Chỉ dùng cho Cá nhân: nơi cấp CCCD, VD Cục Cảnh sát QLHC về TTXH.", ["noi cap"], DoDai: 100),
        new("DIENTHOAI", "Điện thoại", false, 15, "Điện thoại|Số điện thoại của nhà cung cấp.", ["dien thoai", "so dien thoai", "sdt"], DoDai: 20),
        new("FAX", "Fax", false, 14, "Fax|Chỉ dùng cho Tổ chức.", ["fax"], DoDai: 20),
        new("EMAIL", "Email", false, 26, "Email|Email của nhà cung cấp cá nhân hoặc email chung của tổ chức.", ["email"], DoDai: 100),
        new("SONO", "Số nợ tối đa", false, 16, "Số nợ tối đa|Số tiền được nợ nhà cung cấp tối đa (đồng). Bỏ trống = 0 (không giới hạn).", ["so no toi da", "no toi da"], Kieu: "so"),
        new("HANNO", "Hạn nợ (ngày)", false, 13, "Hạn nợ (ngày)|Số ngày được nợ kể từ ngày mua hàng. Bỏ trống = 0.", ["han no ngay", "han no", "so ngay no"], Kieu: "nguyen"),
        new("STK", "Số tài khoản", false, 18, "Số tài khoản|Số tài khoản ngân hàng để chuyển khoản trả nợ.", ["so tai khoan", "tai khoan"], DoDai: 30),
        new("NGANHANG", "Ngân hàng", false, 26, "Ngân hàng|Tên ngân hàng và chi nhánh, VD Vietcombank - CN Đồng Nai.", ["ngan hang", "ten ngan hang"], DoDai: 150),
        new("GHICHU", "Ghi chú", false, 26, "Ghi chú|Tối đa 500 ký tự.", ["ghi chu", "dien giai"], DoDai: 500),
        new("NGUNG", "Ngừng theo dõi", false, 14, "Ngừng theo dõi|Chọn Có nếu không còn mua của nhà cung cấp này. Bỏ trống = Không.", ["ngung theo doi"], DanhSach: "\"Có,Không\""),
        new("LH_XUNGHO", "Xưng hô", false, 10, "Xưng hô|Anh, Chị, Ông, Bà... Tổ chức: xưng hô của người liên hệ. Cá nhân: xưng hô của chính nhà cung cấp.", ["xung ho"], DanhSach: "DS_XungHo", ChanDs: false, Nhom: NhomLienHe),
        new("LH_TEN", "Họ và tên", false, 24, "Họ và tên|Họ tên người liên hệ của tổ chức.", ["ho va ten", "ho ten", "nguoi lien he", "ten nguoi lien he"], DoDai: 100, Nhom: NhomLienHe),
        new("LH_CHUCDANH", "Chức danh", false, 18, "Chức danh|VD Nhân viên kinh doanh, Kế toán.", ["chuc danh", "chuc vu"], DoDai: 100, Nhom: NhomLienHe),
        new("LH_DIACHI", "Địa chỉ liên hệ", false, 30, "Địa chỉ liên hệ|Địa chỉ của người liên hệ.", ["dia chi lien he", "dia chi"], DoDai: 255, Nhom: NhomLienHe),
        new("LH_DIDONG", "ĐT di động liên hệ", false, 17, "ĐT di động liên hệ|Số di động của người liên hệ.", ["dt di dong lien he", "dt di dong", "di dong"], DoDai: 20, Nhom: NhomLienHe),
        new("LH_EMAIL", "Email liên hệ", false, 24, "Email liên hệ|Email của người liên hệ.", ["email lien he", "email"], DoDai: 100, Nhom: NhomLienHe),
    ]);

    public static async Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync(NhaHangDbContext db) => new()
    {
        ["DS_Loai"] = new[] { NhaCungCapUtil.ToChuc, NhaCungCapUtil.CaNhan },
        ["DS_NhomNCC"] = await db.NhomNhaCungCaps.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ten).Select(x => x.Ten).ToListAsync(),
        ["DS_XungHo"] = NhaCungCapUtil.XungHo,
    };

    public static async Task<List<DongGhi>> TaoDongXuatAsync(NhaHangDbContext db)
    {
        var nhom = await db.NhomNhaCungCaps.ToDictionaryAsync(x => x.Id, x => x.Ten);
        return (await db.NhaCungCaps.AsNoTracking().OrderBy(x => x.Ma).ToListAsync()).Select(n => new DongGhi
        {
            ["LOAI"] = NhaCungCapUtil.TenLoai(n.LaCaNhan), ["MA"] = n.Ma, ["TEN"] = n.Ten, ["NHOM"] = n.NhomNhaCungCapId is int ni ? nhom.GetValueOrDefault(ni) : null,
            ["DIACHI"] = n.DiaChi, ["MST"] = n.MaSoThue, ["NGAYCAP"] = n.NgayCap, ["NOICAP"] = n.NoiCap, ["DIENTHOAI"] = n.DienThoai, ["FAX"] = n.Fax, ["EMAIL"] = n.Email,
            ["SONO"] = n.SoNoToiDa, ["HANNO"] = n.HanNo, ["STK"] = n.SoTaiKhoan, ["NGANHANG"] = n.NganHang, ["GHICHU"] = n.GhiChu,
            ["NGUNG"] = n.NgungTheoDoi ? "Có" : "Không",
            ["LH_XUNGHO"] = n.XungHo, ["LH_TEN"] = n.NguoiLienHe, ["LH_CHUCDANH"] = n.ChucDanh, ["LH_DIACHI"] = n.DiaChiLienHe,
            ["LH_DIDONG"] = n.DiDongLienHe, ["LH_EMAIL"] = n.EmailLienHe
        }).ToList();
    }

    private sealed record DongHopLe(DongKeHoach Dong, string Ma, bool LaCaNhan, NhaCungCap? Cu);

    public static async Task<KeHoach> LapKeHoachAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo) => (await LapAsync(db, dsDong, cheDo)).KeHoach;

    private static async Task<(KeHoach KeHoach, List<DongHopLe> HopLe)> LapAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo)
    {
        var kh = new KeHoach();
        var hopLe = new List<DongHopLe>();
        var theoMa = (await db.NhaCungCaps.ToListAsync()).ToDictionary(x => x.Ma, StringComparer.OrdinalIgnoreCase);
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var che = GopDanhSachUtil.ChuanHoa(cheDo);
        foreach (var d in dsDong)
        {
            var dk = new DongKeHoach { SoDong = d.SoDong, GiaTri = d.GiaTri };
            kh.Dong.Add(dk);
            string G(string cot) => (d.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            var loi = new List<string>();
            var ma = KiemTraUtil.ChuanHoa(G("MA"), 40).ToUpperInvariant();
            var cu = ma.Length > 0 ? theoMa.GetValueOrDefault(ma) : null;
            if (ma.Length == 0) loi.Add("Mã nhà cung cấp không được để trống.");
            else if (ma.Length > 30 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi.Add("Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).");
            else if (!maTrongFile.Add(ma)) loi.Add($"Mã {ma} bị lặp trong file.");
            if (G("TEN").Length == 0 && cu == null) loi.Add("Tên nhà cung cấp không được để trống.");
            var loai = Khop([NhaCungCapUtil.ToChuc, NhaCungCapUtil.CaNhan], G("LOAI"));
            if (G("LOAI").Length > 0 && loai == null) loi.Add("Loại chỉ nhận Tổ chức hoặc Cá nhân.");
            var laCaNhan = loai != null ? loai == NhaCungCapUtil.CaNhan : cu?.LaCaNhan ?? false;
            var soNo = DocSo(G("SONO"));
            if (G("SONO").Length > 0 && soNo == null) loi.Add("Số nợ tối đa phải là số.");
            var hanNo = DocSo(G("HANNO"));
            if (G("HANNO").Length > 0 && (hanNo == null || hanNo != Math.Floor(hanNo.Value))) loi.Add("Hạn nợ phải là số ngày (số nguyên).");
            if (G("NGUNG").Length > 0 && DocCoKhong(G("NGUNG")) == null) loi.Add("Ngừng theo dõi chỉ nhận Có hoặc Không.");
            var ngayCap = DocNgay(G("NGAYCAP"));
            if (G("NGAYCAP").Length > 0 && ngayCap == null) loi.Add("Ngày cấp không đúng định dạng ngày/tháng/năm.");
            loi.AddRange(NhaCungCapUtil.KiemTraTruong(laCaNhan, G("DIENTHOAI"), G("FAX"), G("EMAIL"), G("MST").Replace(" ", ""), soNo ?? 0,
                hanNo is decimal hn && hn <= int.MaxValue ? (int)hn : 0, G("STK"), G("LH_DIDONG"), G("LH_EMAIL"), ngayCap));
            foreach (var c in Mau.Cot.Where(c => c.DoDai > 0 && c.Ma != "MA"))
                if (G(c.Ma).Length > c.DoDai) loi.Add($"{c.TieuDe} tối đa {c.DoDai} ký tự.");
            if (loi.Count > 0) { dk.Loai = "loi"; dk.TinhTrang = string.Join(" ", loi.Distinct()); continue; }
            if (cu != null && che == GopDanhSachUtil.BoQua)
            { dk.Loai = "bo-qua"; dk.TinhTrang = "Hợp lệ – đã có mã này, bỏ qua (không thay đổi)."; continue; }
            var coLienHe = Mau.Cot.Where(c => c.Ma.StartsWith("LH_") && c.Ma != "LH_XUNGHO").Any(c => G(c.Ma).Length > 0) || G("FAX").Length > 0;
            var coGiayTo = G("NGAYCAP").Length > 0 || G("NOICAP").Length > 0;
            dk.TinhTrang = (cu == null ? "Hợp lệ – thêm mới." : che == GopDanhSachUtil.GhiDe
                ? "Hợp lệ – ghi đè nhà cung cấp đã có (ô trống trong file sẽ xóa thông tin cũ)." : "Hợp lệ – cập nhật nhà cung cấp đã có.")
                + (laCaNhan && coLienHe ? " Cá nhân không có Fax, người liên hệ: các cột này được bỏ qua." : "")
                + (!laCaNhan && coGiayTo ? " Tổ chức không có Ngày cấp, Nơi cấp: các cột này được bỏ qua." : "");
            hopLe.Add(new DongHopLe(dk, ma, laCaNhan, cu));
        }
        return (kh, hopLe);
    }

    public static async Task<KeHoach> LuuAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo, int nhanVienId)
    {
        var (kh, hopLe) = await LapAsync(db, dsDong, cheDo);
        var ghiDe = GopDanhSachUtil.ChuanHoa(cheDo) == GopDanhSachUtil.GhiDe;
        var nhomCu = await db.NhomNhaCungCaps.ToListAsync();
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var h in hopLe)
        {
            string G(string cot) => (h.Dong.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            string? Gt(string cot, int dai, string? cuGt) { var v = KiemTraUtil.ChuanHoa(G(cot), dai); return v.Length > 0 ? v : ghiDe ? null : cuGt; }
            var n = h.Cu;
            var moi = n == null;
            if (moi) { n = new NhaCungCap { Ma = h.Ma }; db.NhaCungCaps.Add(n); }
            n!.LaCaNhan = h.LaCaNhan;
            if (G("TEN").Length > 0) n.Ten = KiemTraUtil.ChuanHoa(G("TEN"), 200);
            n.DiaChi = Gt("DIACHI", 255, n.DiaChi); n.MaSoThue = Gt("MST", 20, n.MaSoThue)?.Replace(" ", "");
            n.DienThoai = Gt("DIENTHOAI", 20, n.DienThoai); n.Email = Gt("EMAIL", 100, n.Email);
            n.SoNoToiDa = DocSo(G("SONO")) ?? (ghiDe ? 0 : n.SoNoToiDa);
            n.HanNo = DocSo(G("HANNO")) is decimal hn ? (int)hn : ghiDe ? 0 : n.HanNo;
            n.SoTaiKhoan = Gt("STK", 30, n.SoTaiKhoan); n.NganHang = Gt("NGANHANG", 150, n.NganHang); n.GhiChu = Gt("GHICHU", 500, n.GhiChu);
            n.NgungTheoDoi = DocCoKhong(G("NGUNG")) ?? (!ghiDe && n.NgungTheoDoi);
            if (n.LaCaNhan)
            {
                // Cá nhân: không có Fax và người liên hệ; có xưng hô, ngày cấp, nơi cấp CCCD (như CUKCUK).
                n.Fax = null; n.NguoiLienHe = n.ChucDanh = n.DiaChiLienHe = n.DiDongLienHe = n.EmailLienHe = null;
                n.XungHo = Gt("LH_XUNGHO", 20, n.XungHo);
                n.NgayCap = DocNgay(G("NGAYCAP")) ?? (ghiDe ? null : n.NgayCap); n.NoiCap = Gt("NOICAP", 100, n.NoiCap);
            }
            else
            {
                n.NgayCap = null; n.NoiCap = null;
                n.Fax = Gt("FAX", 20, n.Fax); n.XungHo = Gt("LH_XUNGHO", 20, n.XungHo); n.NguoiLienHe = Gt("LH_TEN", 100, n.NguoiLienHe);
                n.ChucDanh = Gt("LH_CHUCDANH", 100, n.ChucDanh); n.DiaChiLienHe = Gt("LH_DIACHI", 255, n.DiaChiLienHe);
                n.DiDongLienHe = Gt("LH_DIDONG", 20, n.DiDongLienHe); n.EmailLienHe = Gt("LH_EMAIL", 100, n.EmailLienHe);
            }
            var tenNhom = G("NHOM");
            if (tenNhom.Length > 0)
            {
                var nh = nhomCu.FirstOrDefault(x => string.Equals(x.Ten.Trim(), tenNhom, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Ma, tenNhom, StringComparison.OrdinalIgnoreCase));
                if (nh == null)
                {
                    var so = nhomCu.Count + 1;
                    while (nhomCu.Any(x => x.Ma == $"NNCC{so:00}")) so++;
                    nh = new NhomNhaCungCap { Ma = $"NNCC{so:00}", Ten = KiemTraUtil.ChuanHoa(tenNhom, 100) };
                    db.NhomNhaCungCaps.Add(nh);
                    await db.SaveChangesAsync();
                    nhomCu.Add(nh);
                }
                n.NhomNhaCungCapId = nh.Id;
            }
            else if (ghiDe) n.NhomNhaCungCapId = null;
            await db.SaveChangesAsync();
            h.Dong.TinhTrang = moi ? "Nhập khẩu thành công – thêm mới." : "Nhập khẩu thành công – đã cập nhật.";
        }
        KhoUtil.GhiNhatKy(db, nhanVienId, "DanhMucDoiTac", $"Nhập khẩu Excel: {hopLe.Count} nhà cung cấp");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return kh;
    }
}
