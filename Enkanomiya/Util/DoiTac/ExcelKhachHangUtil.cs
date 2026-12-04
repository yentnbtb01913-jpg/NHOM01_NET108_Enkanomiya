using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util.Excel;
using static QuanLyNhaHangMVC.Util.Excel.ExcelDanhMucUtil;

namespace QuanLyNhaHangMVC.Util.DoiTac;

// Excel Danh mục › Khách hàng (file mẫu, xuất khẩu, kiểm tra từng dòng, lưu dòng hợp lệ). Không có cột thẻ thành viên.
public static class ExcelKhachHangUtil
{
    public static readonly MauExcel Mau = new("Khách hàng", "2E75B6",
        "MẪU NHẬP KHẨU KHÁCH HÀNG – ENKANOMIYA (cột có dấu (*) là bắt buộc; chọn ô để xem hướng dẫn)", "khách hàng",
    [
        new("MA", "Mã khách hàng", true, 17, "Mã khách hàng (*)|Không được trùng, VD KH000001. Gõ mã đầu rồi kéo xuống để Excel tự tăng. Mã đã có: cập nhật theo chế độ chọn khi nhập.", ["ma khach hang", "ma kh", "ma"], DoDai: 30),
        new("TEN", "Tên khách hàng", true, 28, "Tên khách hàng (*)|Họ tên khách hàng, tối đa 100 ký tự.", ["ten khach hang", "ten kh", "ho ten", "ten"], DoDai: 100),
        new("NHOM", "Nhóm khách hàng", false, 20, "Nhóm khách hàng|Chọn nhóm có sẵn (VD Khách VIP). Gõ tên nhóm mới thì hệ thống tự tạo nhóm khi nhập.", ["nhom khach hang", "nhom kh", "nhom"], DanhSach: "DS_NhomKH", ChanDs: false),
        new("CCCD", "Số CCCD", false, 16, "Số CCCD|Số căn cước công dân 9 hoặc 12 chữ số.", ["so cccd", "cccd", "so cmnd", "cmnd", "cmnd cccd", "so cmnd cccd"], DoDai: 20),
        new("HOCHIEU", "Số hộ chiếu", false, 15, "Số hộ chiếu|Dành cho khách nước ngoài.", ["so ho chieu", "ho chieu"], DoDai: 20),
        new("DIENTHOAI", "ĐT di động", true, 15, "ĐT di động (*)|8 đến 15 chữ số, không trùng khách khác (Lễ tân, Thu ngân tìm khách theo số này). Khách đã có trong hệ thống được để trống.", ["dt di dong", "dien thoai di dong", "dien thoai", "so dien thoai", "sdt", "di dong"], DoDai: 20),
        new("NGAYSINH", "Ngày sinh", false, 14, "Ngày sinh|Định dạng ngày/tháng/năm, VD 25/12/1995.", ["ngay sinh"], Kieu: "ngay"),
        new("GIOITINH", "Giới tính", false, 11, "Giới tính|Chọn Nam, Nữ hoặc Khác.", ["gioi tinh"], DanhSach: "DS_GioiTinh"),
        new("NGHENGHIEP", "Nghề nghiệp", false, 22, "Nghề nghiệp|Chọn trong danh sách hoặc gõ nghề nghiệp khác.", ["nghe nghiep"], DanhSach: "DS_NgheNghiep", ChanDs: false),
        new("CONGTY", "Tên công ty", false, 26, "Tên công ty|Công ty của khách (dùng khi xuất hóa đơn công ty).", ["ten cong ty", "cong ty", "don vi"], DoDai: 200),
        new("MST", "Mã số thuế", false, 15, "Mã số thuế|Mã số thuế của công ty, 10 hoặc 13 chữ số (có thể có dấu -).", ["ma so thue", "mst"], DoDai: 20),
        new("QHNS", "Mã số ĐVCQHVNS", false, 17, "Mã số ĐVCQHVNS|Mã số đơn vị có quan hệ với ngân sách (đơn vị nhà nước), 7 chữ số.", ["ma so dvcqhvns", "ma dvcqhvns", "dvcqhvns", "ma so don vi co quan he voi ngan sach", "msdvcqhvns"], DoDai: 20),
        new("EMAIL", "Email", false, 26, "Email|Địa chỉ email hợp lệ, VD ten@gmail.com.", ["email", "thu dien tu"], DoDai: 100),
        new("DIACHI", "Địa chỉ", false, 34, "Địa chỉ|Tối đa 255 ký tự.", ["dia chi"], DoDai: 255),
        new("GHICHU", "Ghi chú", false, 30, "Ghi chú|Tối đa 500 ký tự.", ["ghi chu", "dien giai"], DoDai: 500),
    ]);

    public static async Task<Dictionary<string, IEnumerable<string>>> LayDanhSachAsync(NhaHangDbContext db) => new()
    {
        ["DS_NhomKH"] = await db.NhomKhachHangs.Where(x => !x.NgungTheoDoi).OrderBy(x => x.Ten).Select(x => x.Ten).ToListAsync(),
        ["DS_GioiTinh"] = KhachHangUtil.GioiTinh,
        ["DS_NgheNghiep"] = KhachHangUtil.NgheNghiepGoiY,
    };

    public static async Task<List<DongGhi>> TaoDongXuatAsync(NhaHangDbContext db)
    {
        var nhom = await db.NhomKhachHangs.ToDictionaryAsync(x => x.Id, x => x.Ten);
        return (await db.KhachHangs.AsNoTracking().ToListAsync()).OrderBy(KhachHangUtil.HienThiMa).Select(k => new DongGhi
        {
            ["MA"] = KhachHangUtil.HienThiMa(k), ["TEN"] = k.Ten, ["NHOM"] = k.NhomKhachHangId is int ni ? nhom.GetValueOrDefault(ni) : null,
            ["CCCD"] = k.CCCD, ["HOCHIEU"] = k.SoHoChieu, ["DIENTHOAI"] = k.DienThoai, ["NGAYSINH"] = k.NgaySinh, ["GIOITINH"] = k.GioiTinh,
            ["NGHENGHIEP"] = k.NgheNghiep, ["CONGTY"] = k.TenCongTy, ["MST"] = k.MaSoThue, ["QHNS"] = k.MaDonViQhns,
            ["EMAIL"] = k.Email, ["DIACHI"] = k.DiaChi, ["GHICHU"] = k.GhiChu
        }).ToList();
    }

    public static string ChuanHoaDienThoai(string? s) => Regex.Replace(s ?? "", @"[\s.\-()]", "");

    // Kiểm tra một khách hàng (dùng chung cho popup và Excel). Trả danh sách lỗi.
    public static List<string> KiemTraTruong(string? ten, string? dienThoai, string? email, string? cccd, string? mst, string? qhns, DateTime? ngaySinh)
    {
        var loi = new List<string>();
        if (ten is { Length: > 100 }) loi.Add("Tên tối đa 100 ký tự.");
        if (!string.IsNullOrEmpty(dienThoai) && !Regex.IsMatch(dienThoai, @"^\+?\d{8,15}$")) loi.Add("ĐT di động gồm 8 đến 15 chữ số.");
        if (!string.IsNullOrEmpty(email) && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) loi.Add("Email không hợp lệ.");
        if (!string.IsNullOrEmpty(cccd) && !Regex.IsMatch(cccd, @"^(\d{9}|\d{12})$")) loi.Add("Số CCCD gồm 9 hoặc 12 chữ số.");
        if (!string.IsNullOrEmpty(mst) && !Regex.IsMatch(mst, @"^\d{10}(-?\d{3})?$")) loi.Add("Mã số thuế gồm 10 hoặc 13 chữ số.");
        if (!string.IsNullOrEmpty(qhns) && !Regex.IsMatch(qhns, @"^\d{7}$")) loi.Add("Mã số ĐVCQHVNS gồm 7 chữ số.");
        if (ngaySinh is DateTime ns && (ns > DateTime.Today || ns.Year < 1900)) loi.Add("Ngày sinh không hợp lệ.");
        return loi;
    }

    private sealed record DongHopLe(DongKeHoach Dong, string Ma, KhachHang? Cu);

    public static async Task<KeHoach> LapKeHoachAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo) => (await LapAsync(db, dsDong, cheDo)).KeHoach;

    private static async Task<(KeHoach KeHoach, List<DongHopLe> HopLe)> LapAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo)
    {
        var kh = new KeHoach();
        var hopLe = new List<DongHopLe>();
        var dsCu = await db.KhachHangs.ToListAsync();
        var theoMa = dsCu.GroupBy(KhachHangUtil.HienThiMa, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var maTrongFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sdtTrongFile = new Dictionary<string, string>();
        foreach (var d in dsDong)
        {
            var dk = new DongKeHoach { SoDong = d.SoDong, GiaTri = d.GiaTri };
            kh.Dong.Add(dk);
            string G(string cot) => (d.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            var loi = new List<string>();
            var ma = KiemTraUtil.ChuanHoa(G("MA"), 40).ToUpperInvariant();
            var cu = ma.Length > 0 ? theoMa.GetValueOrDefault(ma) : null;
            if (ma.Length == 0) loi.Add("Mã khách hàng không được để trống.");
            else if (ma.Length > 30 || !Regex.IsMatch(ma, @"^[A-Z0-9._\-/]+$")) loi.Add("Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).");
            else if (!maTrongFile.Add(ma)) loi.Add($"Mã {ma} bị lặp trong file.");
            if (G("TEN").Length == 0 && cu == null) loi.Add("Tên khách hàng không được để trống.");
            var sdt = ChuanHoaDienThoai(G("DIENTHOAI"));
            if (sdt.Length == 0 && cu == null) loi.Add("ĐT di động không được để trống.");
            var ngay = DocNgay(G("NGAYSINH"));
            if (G("NGAYSINH").Length > 0 && ngay == null) loi.Add("Ngày sinh không đúng định dạng ngày/tháng/năm.");
            if (G("GIOITINH").Length > 0 && Khop(KhachHangUtil.GioiTinh, G("GIOITINH")) == null) loi.Add("Giới tính chỉ nhận Nam, Nữ hoặc Khác.");
            loi.AddRange(KiemTraTruong(G("TEN"), sdt, G("EMAIL"), G("CCCD"), G("MST").Replace(" ", ""), G("QHNS"), ngay));
            foreach (var c in Mau.Cot.Where(c => c.DoDai > 0 && c.Ma is not ("TEN" or "MA")))
                if (G(c.Ma).Length > c.DoDai) loi.Add($"{c.TieuDe} tối đa {c.DoDai} ký tự.");
            if (sdt.Length > 0)
            {
                var trung = dsCu.FirstOrDefault(x => x.DienThoai == sdt && x != cu);
                if (trung != null) loi.Add($"ĐT {sdt} đã dùng cho khách {KhachHangUtil.HienThiMa(trung)} - {trung.Ten}.");
                else if (sdtTrongFile.TryGetValue(sdt, out var maKhac) && maKhac != ma) loi.Add($"ĐT {sdt} bị lặp trong file (mã {maKhac}).");
                else sdtTrongFile[sdt] = ma;
            }
            if (loi.Count > 0) { dk.Loai = "loi"; dk.TinhTrang = string.Join(" ", loi.Distinct()); continue; }
            if (cu != null && GopDanhSachUtil.ChuanHoa(cheDo) == GopDanhSachUtil.BoQua)
            { dk.Loai = "bo-qua"; dk.TinhTrang = "Hợp lệ – đã có mã này, bỏ qua (không thay đổi)."; continue; }
            dk.TinhTrang = cu == null ? "Hợp lệ – thêm mới." : GopDanhSachUtil.ChuanHoa(cheDo) == GopDanhSachUtil.GhiDe
                ? "Hợp lệ – ghi đè khách hàng đã có (ô trống trong file sẽ xóa thông tin cũ)." : "Hợp lệ – cập nhật khách hàng đã có.";
            hopLe.Add(new DongHopLe(dk, ma, cu));
        }
        return (kh, hopLe);
    }

    public static async Task<KeHoach> LuuAsync(NhaHangDbContext db, List<DongDoc> dsDong, string? cheDo, int nhanVienId)
    {
        var (kh, hopLe) = await LapAsync(db, dsDong, cheDo);
        var ghiDe = GopDanhSachUtil.ChuanHoa(cheDo) == GopDanhSachUtil.GhiDe;
        var nhomCu = await db.NhomKhachHangs.ToListAsync();
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var h in hopLe)
        {
            string G(string cot) => (h.Dong.GiaTri.GetValueOrDefault(cot) ?? "").Trim();
            // Cập nhật: ô trống giữ nguyên. Ghi đè: ô trống xóa giá trị cũ (trừ Mã, Tên, ĐT bắt buộc).
            string? Gt(string cot, int dai, string? cuGt) { var v = KiemTraUtil.ChuanHoa(G(cot), dai); return v.Length > 0 ? v : ghiDe ? null : cuGt; }
            var k = h.Cu;
            var moi = k == null;
            if (moi) { k = new KhachHang { Ma = h.Ma }; db.KhachHangs.Add(k); }
            if (G("TEN").Length > 0) k!.Ten = KiemTraUtil.ChuanHoa(G("TEN"), 100);
            var sdt = ChuanHoaDienThoai(G("DIENTHOAI"));
            if (sdt.Length > 0) k!.DienThoai = sdt;
            k!.CCCD = Gt("CCCD", 20, k.CCCD); k.SoHoChieu = Gt("HOCHIEU", 20, k.SoHoChieu);
            k.NgaySinh = DocNgay(G("NGAYSINH")) ?? (ghiDe ? null : k.NgaySinh);
            k.GioiTinh = Khop(KhachHangUtil.GioiTinh, G("GIOITINH")) ?? (ghiDe ? null : k.GioiTinh);
            k.NgheNghiep = Gt("NGHENGHIEP", 100, k.NgheNghiep); k.TenCongTy = Gt("CONGTY", 200, k.TenCongTy);
            k.MaSoThue = Gt("MST", 20, k.MaSoThue)?.Replace(" ", ""); k.MaDonViQhns = Gt("QHNS", 20, k.MaDonViQhns);
            k.Email = Gt("EMAIL", 100, k.Email); k.DiaChi = Gt("DIACHI", 255, k.DiaChi); k.GhiChu = Gt("GHICHU", 500, k.GhiChu);
            var tenNhom = G("NHOM");
            if (tenNhom.Length > 0)
            {
                var nh = nhomCu.FirstOrDefault(x => string.Equals(x.Ten.Trim(), tenNhom, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Ma, tenNhom, StringComparison.OrdinalIgnoreCase));
                if (nh == null)
                {
                    var so = nhomCu.Count + 1;
                    while (nhomCu.Any(x => x.Ma == $"NKH{so:00}")) so++;
                    nh = new NhomKhachHang { Ma = $"NKH{so:00}", Ten = KiemTraUtil.ChuanHoa(tenNhom, 100) };
                    db.NhomKhachHangs.Add(nh);
                    await db.SaveChangesAsync();
                    nhomCu.Add(nh);
                }
                k.NhomKhachHangId = nh.Id;
            }
            else if (ghiDe) k.NhomKhachHangId = null;
            await db.SaveChangesAsync();
            h.Dong.TinhTrang = moi ? "Nhập khẩu thành công – thêm mới." : "Nhập khẩu thành công – đã cập nhật.";
        }
        KhoUtil.GhiNhatKy(db, nhanVienId, "DanhMucDoiTac", $"Nhập khẩu Excel: {hopLe.Count} khách hàng");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        await KhachHangUtil.DongBoVipAsync(db);
        return kh;
    }
}
