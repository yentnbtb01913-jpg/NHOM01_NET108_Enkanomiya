using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BangDuLieu;
using System.Globalization;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="QuanLy")]
public class QuanLyController(NhaHangDbContext db):CoSoController
{
    private static readonly string[] CacLoaiBaoCao =
    [
        "DoanhThuThoiGian", "DoanhThuMatHang", "DoanhThuKhuVuc",
        "SoLuongKhach", "ThuTheoPhuongThuc", "ThuChiThoiGian"
    ];

    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    // Trang Tổng quan: số liệu ban đầu được nhúng sẵn vào trang, các khối tự tải lại qua DuLieuTongQuan.
    public async Task<IActionResult> Index()
    {
        var bayGio = DateTime.Now;
        ViewBag.DuLieuTongQuan = new
        {
            hoatDong = await DuLieuHoatDongAsync(bayGio),
            doanhThu = await DuLieuDoanhThuAsync("ThangNay", bayGio),
            thuChi = await DuLieuThuChiAsync("ThangNay", bayGio),
            bieuDo = await DuLieuBieuDoAsync("ThangNay", bayGio)
        };
        return View();
    }

    // Tải lại một khối của trang Tổng quan (nút làm mới hoặc đổi kỳ). khoi: hoat-dong | doanh-thu | thu-chi | bieu-do.
    [HttpGet]
    public async Task<IActionResult> DuLieuTongQuan(string khoi, string? ky)
    {
        var bayGio = DateTime.Now;
        var kyChuan = TongQuanUtil.ChuanHoaKy(ky);
        object? duLieu = khoi switch
        {
            "hoat-dong" => await DuLieuHoatDongAsync(bayGio),
            "doanh-thu" => await DuLieuDoanhThuAsync(kyChuan, bayGio),
            "thu-chi" => await DuLieuThuChiAsync(kyChuan, bayGio),
            "bieu-do" => await DuLieuBieuDoAsync(kyChuan, bayGio),
            _ => null
        };
        return duLieu == null ? BadRequest(new { thongBao = "Khối dữ liệu không hợp lệ." }) : Json(duLieu);
    }

    private async Task<object> DuLieuHoatDongAsync(DateTime bayGio)
    {
        var x = await TongQuanUtil.LayHoatDongAsync(db, bayGio);
        return new
        {
            luc = x.Luc.ToString("dd/MM/yyyy - HH:mm"), ngay = x.Luc.ToString("yyyy-MM-dd"),
            doanhThuUocTinh = x.DoanhThuUocTinh, doanhThuDaThanhToan = x.DoanhThuDaThanhToan, doanhThuDangPhucVu = x.DoanhThuDangPhucVu,
            tienThu = x.TienThu, thuBanHang = x.ThuBanHang, thuDatCoc = x.ThuDatCoc,
            soDonDaThanhToan = x.SoDonDaThanhToan, soDonDangPhucVu = x.SoDonDangPhucVu, soDonHuy = x.SoDonHuy, tienDonHuy = x.TienDonHuy,
            soKhach = x.SoKhach, khachDaPhucVuXong = x.KhachDaPhucVuXong, khachDangPhucVu = x.KhachDangPhucVu,
            khachDangNgoi = x.KhachDangNgoi, tongSoCho = x.TongSoCho, congSuat = x.CongSuat
        };
    }

    private async Task<object> DuLieuDoanhThuAsync(string ky, DateTime bayGio)
    {
        var x = await TongQuanUtil.LayTongQuanDoanhThuAsync(db, ky, bayGio);
        object ChiSo(decimal hienTai, decimal truoc) => new { giaTri = hienTai, kyTruoc = truoc, phanTram = TongQuanUtil.PhanTramThayDoi(hienTai, truoc) };
        return new
        {
            ky = x.Ky, tenKy = x.TenKy, moTaKyTruoc = x.MoTaKyTruoc,
            doanhThu = ChiSo(x.HienTai.DoanhThu, x.KyTruoc.DoanhThu),
            hoaDon = ChiSo(x.HienTai.SoHoaDon, x.KyTruoc.SoHoaDon),
            soKhach = ChiSo(x.HienTai.SoKhach, x.KyTruoc.SoKhach),
            chiPhi = ChiSo(x.HienTai.ChiPhi, x.KyTruoc.ChiPhi),
            trungBinhHoaDon = x.HienTai.TrungBinhHoaDon, trungBinhKhach = x.HienTai.TrungBinhKhach,
            duong = x.DuongDoanhThu.Select(d => new { nhan = d.Nhan, giaTri = d.GiaTri })
        };
    }

    private async Task<object> DuLieuThuChiAsync(string ky, DateTime bayGio)
    {
        var cot = await TongQuanUtil.LayThuChiAsync(db, ky, bayGio);
        return new
        {
            ky = TongQuanUtil.ChuanHoaKy(ky),
            tongDoanhThu = cot.Sum(c => c.DoanhThu), tongChiPhi = cot.Sum(c => c.ChiPhi), tongLoiNhuan = cot.Sum(c => c.LoiNhuan),
            cot = cot.Select(c => new { nhan = c.Nhan, doanhThu = c.DoanhThu, chiPhi = c.ChiPhi, loiNhuan = c.LoiNhuan })
        };
    }

    private async Task<object> DuLieuBieuDoAsync(string ky, DateTime bayGio)
    {
        var (doanhThu, matHang) = await TongQuanUtil.LayBieuDoAsync(db, ky, bayGio);
        return new
        {
            ky = TongQuanUtil.ChuanHoaKy(ky),
            doanhThu = doanhThu.Select(d => new { nhan = d.Nhan, giaTri = d.GiaTri }),
            matHang = matHang.Select(d => new { nhan = d.Nhan, giaTri = d.GiaTri })
        };
    }
    // Báo cáo lấy số liệu từ chứng từ đã có; không có báo cáo kho trong phạm vi hệ thống này.
    public async Task<IActionResult> BaoCao(string loai = "DoanhThuThoiGian", DateTime? tuNgay = null,
        DateTime? denNgay = null, string? ky = "ThangNay")
    {
        if (!CacLoaiBaoCao.Contains(loai, StringComparer.Ordinal)) loai = "DoanhThuThoiGian";
        var khoangNgay = ChuanHoaKhoangNgay(tuNgay, denNgay, ky);
        if (khoangNgay.Den < khoangNgay.Tu)
        {
            this.BaoLoi("Khoảng ngày không hợp lệ.");
            return RedirectToAction(nameof(BaoCao), new { loai });
        }

        var duLieu = await LayDuLieuBaoCaoAsync(khoangNgay.Tu, khoangNgay.Den);
        ViewBag.Loai = loai;
        ViewBag.Ky = khoangNgay.Ky;
        ViewBag.TuNgay = khoangNgay.Tu;
        ViewBag.DenNgay = khoangNgay.Den;
        ViewBag.BangBaoCao = TaoBangBaoCao(loai, duLieu);
        return View();
    }

    // Xuất đúng số liệu theo báo cáo và khoảng ngày trên máy chủ, không dựa vào bảng HTML của trình duyệt.
    [HttpGet]
    public async Task<IActionResult> XuatBaoCaoExcel(string loai = "DoanhThuThoiGian", DateTime? tuNgay = null,
        DateTime? denNgay = null, string? ky = "ThangNay")
    {
        if (!CacLoaiBaoCao.Contains(loai, StringComparer.Ordinal)) return BadRequest("Loại báo cáo không hợp lệ.");
        var khoangNgay = ChuanHoaKhoangNgay(tuNgay, denNgay, ky);
        if (khoangNgay.Den < khoangNgay.Tu) return BadRequest("Khoảng ngày không hợp lệ.");

        var bang = TaoBangBaoCao(loai, await LayDuLieuBaoCaoAsync(khoangNgay.Tu, khoangNgay.Den));
        var tep = ExcelUtil.TaoBang("BaoCao", bang.CacCot.Select(x => x.TieuDe).ToArray(),
            bang.CacDong.Select(x => x.GiaTri.ToArray()));
        return File(tep, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Enkanomiya_{loai}_{khoangNgay.Tu:yyyyMMdd}_{khoangNgay.Den:yyyyMMdd}.xlsx");
    }

    // Mẫu chỉ phục vụ nhập chi phí. Doanh thu và hóa đơn luôn phải được sinh từ luồng bán hàng.
    [HttpGet]
    public IActionResult TaiMauNhapExcelBaoCao() => File(ExcelUtil.TaoMauChiPhi(),
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Enkanomiya_MauNhapChiPhi.xlsx");

    // Nhập tất cả dòng chi phí trong một giao dịch để bảng báo cáo không bị thêm dở dang.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NhapExcelBaoCao(IFormFile tepExcel, string loai = "ThuChiThoiGian",
        DateTime? tuNgay = null, DateTime? denNgay = null, string? ky = "TuChon")
    {
        List<ExcelUtil.DongChiPhi> cacDong;
        try { cacDong = await ExcelUtil.DocChiPhiAsync(tepExcel); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException)
        {
            this.BaoLoi(ex.Message);
            return ChuyenVeBaoCao(loai, tuNgay, denNgay, ky);
        }

        if (cacDong.Count == 0)
        {
            this.BaoLoi("File không có dòng chi phí để nhập.");
            return ChuyenVeBaoCao(loai, tuNgay, denNgay, ky);
        }

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        foreach (var dong in cacDong)
            db.ChiPhis.Add(new ChiPhi { Ngay = dong.Ngay, Ten = dong.NoiDung[..Math.Min(dong.NoiDung.Length, 120)], SoTien = dong.SoTien });
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        this.ThanhCong($"Đã nhập {cacDong.Count} khoản chi phí từ Excel.");
        return ChuyenVeBaoCao("ThuChiThoiGian", tuNgay, denNgay, ky);
    }

    private RedirectToActionResult ChuyenVeBaoCao(string loai, DateTime? tuNgay, DateTime? denNgay, string? ky) =>
        RedirectToAction(nameof(BaoCao), new { loai, tuNgay, denNgay, ky });

    private static (DateTime Tu, DateTime Den, string Ky) ChuanHoaKhoangNgay(DateTime? tuNgay, DateTime? denNgay, string? ky)
    {
        if (ky == "ThangNay")
        {
            var homNay = DateTime.Today;
            return (new DateTime(homNay.Year, homNay.Month, 1), homNay, "ThangNay");
        }
        return (tuNgay?.Date ?? DateTime.Today.AddDays(-30), denNgay?.Date ?? DateTime.Today, "TuChon");
    }

    private async Task<DuLieuBaoCao> LayDuLieuBaoCaoAsync(DateTime tu, DateTime den)
    {
        var denSau = den.AddDays(1);
        return new DuLieuBaoCao(
            await db.HoaDons.Include(x => x.DonHang).ThenInclude(x => x.BanAn)
                .Where(x => x.LapLuc >= tu && x.LapLuc < denSau).OrderBy(x => x.LapLuc).ToListAsync(),
            await db.ChiTietDons.Include(x => x.MonAn).Include(x => x.DonHang)
                .Where(x => x.DonHang.TaoLuc >= tu && x.DonHang.TaoLuc < denSau).ToListAsync(),
            await db.DonHangs.Where(x => x.TaoLuc >= tu && x.TaoLuc < denSau).ToListAsync(),
            await db.ThuTiens.Where(x => x.TaoLuc >= tu && x.TaoLuc < denSau).ToListAsync(),
            await db.ChiPhis.Where(x => x.Ngay >= tu && x.Ngay < denSau).ToListAsync());
    }

    private static BangDuLieuCauHinh TaoBangBaoCao(string loai, DuLieuBaoCao duLieu)
    {
        var hoaDonDaThanhToan = duLieu.HoaDons.Where(x => x.TrangThai == "Đã thanh toán").ToList();
        var chiTietDaThanhToan = duLieu.ChiTiets.Where(x => x.DonHang.TrangThai == "Đã thanh toán" && x.TrangThai != "Đã hủy").ToList();
        var donKhongHuy = duLieu.DonHangs.Where(x => x.TrangThai != "Đã hủy").ToList();
        var cot = new List<BangDuLieuCot>();
        var dong = new List<BangDuLieuDong>();
        string? chuThich = null;

        if (loai == "DoanhThuThoiGian")
        {
            cot.AddRange([Cot("Ngày"), Cot("Số hóa đơn", "phai"), Cot("Doanh thu", "phai")]);
            foreach (var nhom in hoaDonDaThanhToan.GroupBy(x => x.LapLuc.Date).OrderBy(x => x.Key))
                dong.Add(Dong(nhom.Key.ToString("dd/MM/yyyy"), nhom.Count().ToString("N0"), Tien(nhom.Sum(x => x.PhaiThu))));
        }
        else if (loai == "DoanhThuMatHang")
        {
            var nhomThucDon = chiTietDaThanhToan.Select(x => x.MonAn.Nhom).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x).ToArray();
            cot.AddRange([Cot("Mã món"), Cot("Tên món"), Cot("Nhóm thực đơn", "trai", nhomThucDon), Cot("Số lượng", "phai"), Cot("Doanh thu", "phai")]);
            foreach (var nhom in chiTietDaThanhToan.GroupBy(x => new { x.MonAnId, x.MonAn.MaMon, x.MonAn.Ten, x.MonAn.Nhom }).OrderByDescending(x => x.Sum(y => y.ThanhTien)))
                dong.Add(Dong(nhom.Key.MaMon ?? $"MON{nhom.Key.MonAnId:000}", nhom.Key.Ten, nhom.Key.Nhom,
                    nhom.Sum(x => x.SoLuongTinhTien).ToString("N0"), Tien(nhom.Sum(x => x.ThanhTien))));
        }
        else if (loai == "DoanhThuKhuVuc")
        {
            var khuVuc = hoaDonDaThanhToan.Select(x => x.DonHang.BanAn?.KhuVuc ?? "Mang về").Distinct().OrderBy(x => x).ToArray();
            cot.AddRange([Cot("Khu vực", "trai", khuVuc), Cot("Số hóa đơn", "phai"), Cot("Số khách", "phai"), Cot("Giảm giá", "phai"), Cot("Phí dịch vụ", "phai"), Cot("Tổng phải thu", "phai")]);
            foreach (var nhom in hoaDonDaThanhToan.GroupBy(x => x.DonHang.BanAn?.KhuVuc ?? "Mang về").OrderBy(x => x.Key))
                dong.Add(Dong(nhom.Key, nhom.Count().ToString("N0"), nhom.Sum(x => x.DonHang.SoNguoi).ToString("N0"),
                    Tien(nhom.Sum(x => x.GiamGia)), Tien(nhom.Sum(x => x.PhiDichVu)), Tien(nhom.Sum(x => x.PhaiThu))));
            chuThich = "Báo cáo không hiển thị thuế theo phạm vi nghiệp vụ đã chốt.";
        }
        else if (loai == "SoLuongKhach")
        {
            cot.AddRange([Cot("Ngày"), Cot("Số Order", "phai"), Cot("Số khách", "phai"), Cot("Bình quân khách / Order", "phai")]);
            foreach (var nhom in donKhongHuy.GroupBy(x => x.TaoLuc.Date).OrderBy(x => x.Key))
                dong.Add(Dong(nhom.Key.ToString("dd/MM/yyyy"), nhom.Count().ToString("N0"), nhom.Sum(x => x.SoNguoi).ToString("N0"),
                    (nhom.Average(x => x.SoNguoi)).ToString("N2", CultureInfo.GetCultureInfo("vi-VN"))));
        }
        else if (loai == "ThuTheoPhuongThuc")
        {
            var phuongThuc = duLieu.ThuTiens.Select(x => x.PhuongThuc).Distinct().OrderBy(x => x).ToArray();
            cot.AddRange([Cot("Phương thức", "trai", phuongThuc), Cot("Loại thu", "trai", duLieu.ThuTiens.Select(x => x.Loai).Distinct().OrderBy(x => x).ToArray()), Cot("Số giao dịch", "phai"), Cot("Số tiền", "phai")]);
            foreach (var nhom in duLieu.ThuTiens.GroupBy(x => new { x.PhuongThuc, x.Loai }).OrderBy(x => x.Key.PhuongThuc))
                dong.Add(Dong(nhom.Key.PhuongThuc, nhom.Key.Loai, nhom.Count().ToString("N0"), Tien(nhom.Sum(x => x.SoTien))));
        }
        else
        {
            cot.AddRange([Cot("Ngày"), Cot("Thu từ hóa đơn", "phai"), Cot("Chi phí", "phai"), Cot("Chênh lệch thu - chi", "phai")]);
            var ngay = hoaDonDaThanhToan.Select(x => x.LapLuc.Date).Concat(duLieu.ChiPhis.Select(x => x.Ngay.Date)).Distinct().OrderBy(x => x);
            foreach (var giaTriNgay in ngay)
            {
                var thu = hoaDonDaThanhToan.Where(x => x.LapLuc.Date == giaTriNgay).Sum(x => x.PhaiThu);
                var chi = duLieu.ChiPhis.Where(x => x.Ngay.Date == giaTriNgay).Sum(x => x.SoTien);
                dong.Add(Dong(giaTriNgay.ToString("dd/MM/yyyy"), Tien(thu), Tien(chi), Tien(thu - chi)));
            }
            chuThich = "Chênh lệch thu - chi chỉ phản ánh các khoản chi đã ghi nhận; không phải lợi nhuận theo giá vốn.";
        }

        return new BangDuLieuCauHinh { Id = "bang-bao-cao", CacCot = cot, CacDong = dong, ChuThich = chuThich };
    }

    private static BangDuLieuCot Cot(string tieuDe, string canh = "trai", IReadOnlyList<string>? luaChonLoc = null) =>
        new() { TieuDe = tieuDe, Canh = canh, LuaChonLoc = luaChonLoc ?? [] };

    private static BangDuLieuDong Dong(params string[] giaTri) => new() { GiaTri = giaTri };

    private static string Tien(decimal giaTri) => giaTri.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

    private sealed record DuLieuBaoCao(List<HoaDon> HoaDons, List<ChiTietDon> ChiTiets,
        List<DonHang> DonHangs, List<ThuTien> ThuTiens, List<ChiPhi> ChiPhis);
    // Hiển thị danh sách thực đơn và công cụ quản lý.
    public async Task<IActionResult> ThucDon()
    {
        // Các danh sách này phục vụ biểu mẫu thêm/sửa; lưới chính được lấy theo từng trang ở action bên dưới.
        ViewBag.DsMon = await db.MonAns.Where(x => x.LoaiMon != "Combo")
            .OrderBy(x => x.Ten).ToListAsync();
        ViewBag.DsNguyenLieu = await db.NguyenVatLieux.OrderBy(x => x.Ten).ToListAsync();
        ViewBag.ComboMap = await db.ThanhPhanCombos
            .Select(x => new { x.ComboId, x.MonThanhPhanId, x.SoLuong })
            .ToListAsync();
        // Ô "Nhóm thực đơn" của popup món lấy từ Danh mục › Nhóm món (tự bổ sung nhóm đang có trong thực đơn).
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        ViewBag.DsNhomMon = await NhomMonUtil.LayDanhSachTenAsync(db);
        return View(new List<MonAn>());
    }

    // Trả đúng một trang thực đơn sau khi đã lọc tại máy chủ; không tải toàn bộ món xuống trình duyệt.
    [HttpGet]
    public async Task<IActionResult> DuLieuThucDon(int trang = 1, string? maMon = null, string? ten = null,
        string? loaiMon = null, string? nhom = null, string? donVi = null, string? gia = null,
        string? khuCheBien = null, string? dinhLuong = null, CancellationToken huy = default)
    {
        const int kichThuocTrang = 100;
        var truyVan = db.MonAns.AsNoTracking().Where(x => x.DangBan);

        var maMonDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(maMon);
        var tenDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(ten);
        var nhomDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(nhom);
        var donViDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(donVi);
        if (!string.IsNullOrEmpty(maMonDaChuanHoa)) truyVan = truyVan.Where(x => (x.MaMon ?? "").Contains(maMonDaChuanHoa));
        if (!string.IsNullOrEmpty(tenDaChuanHoa)) truyVan = truyVan.Where(x => x.Ten.Contains(tenDaChuanHoa));
        if (!string.IsNullOrEmpty(nhomDaChuanHoa)) truyVan = truyVan.Where(x => x.Nhom.Contains(nhomDaChuanHoa));
        if (!string.IsNullOrEmpty(donViDaChuanHoa)) truyVan = truyVan.Where(x => x.DonVi.Contains(donViDaChuanHoa));

        var loaiHopLe = new[] { "Món ăn", "Đồ uống", "Combo", "Khác" };
        if (loaiHopLe.Contains(loaiMon)) truyVan = truyVan.Where(x => x.LoaiMon == loaiMon);
        if (khuCheBien is "Bếp" or "Bar") truyVan = truyVan.Where(x => x.KhuCheBien == khuCheBien);
        if (dinhLuong == "Công thức") truyVan = truyVan.Where(x => db.DinhLuongMons.Any(d => d.MonAnId == x.Id));

        if (!string.IsNullOrWhiteSpace(gia))
        {
            if (!ThuDocDieuKienGia(gia, out var toanTu, out var giaTri))
            {
                return BadRequest(new { thongBao = "Giá bán cần có dạng 75000, <= 75000 hoặc >= 75000." });
            }

            truyVan = toanTu switch
            {
                "<" => truyVan.Where(x => x.Gia < giaTri),
                "<=" => truyVan.Where(x => x.Gia <= giaTri),
                ">" => truyVan.Where(x => x.Gia > giaTri),
                ">=" => truyVan.Where(x => x.Gia >= giaTri),
                _ => truyVan.Where(x => x.Gia == giaTri)
            };
        }

        var ketQua = await PhanTrangUtil.LayTrangAsync(
            truyVan.OrderBy(x => x.Nhom).ThenBy(x => x.Ten).ThenBy(x => x.Id), trang, kichThuocTrang, huy);

        return Json(new
        {
            duLieu = ketQua.DuLieu.Select(x => new
            {
                x.Id, x.Ten, x.MaMon, x.TenNgonNguKhac, x.MaVach, x.Nhom, x.Gia, x.DonVi,
                x.KhuCheBien, x.LoaiMon, x.LoaiDoUong, x.LoaiCombo, x.MoTa, x.ThuTuHienThi,
                x.LaMonDacTrung, x.ThayDoiTheoThoiGia, x.KhongHienThiTrenThucDon, x.Anh,
                coDinhLuong = db.DinhLuongMons.Any(d => d.MonAnId == x.Id)
            }),
            ketQua.TongSo,
            ketQua.Trang,
            ketQua.KichThuocTrang
        });
    }

    // Đọc toán tử tùy chọn ở đầu ô lọc giá; chấp nhận định dạng tiền Việt Nam và dạng số thông thường.
    private static bool ThuDocDieuKienGia(string giaNguon, out string toanTu, out decimal giaTri)
    {
        var giaDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(giaNguon).Replace(".", "").Replace(" ", "");
        toanTu = "=";
        foreach (var giaTriToanTu in new[] { ">=", "<=", ">", "<" })
        {
            if (!giaDaChuanHoa.StartsWith(giaTriToanTu, StringComparison.Ordinal)) continue;
            toanTu = giaTriToanTu;
            giaDaChuanHoa = giaDaChuanHoa[giaTriToanTu.Length..];
            break;
        }

        return decimal.TryParse(giaDaChuanHoa, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out giaTri)
            || decimal.TryParse(giaDaChuanHoa, NumberStyles.Number, CultureInfo.InvariantCulture, out giaTri);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Lưu món ăn hoặc đồ uống từ biểu mẫu quản lý.
    public async Task<IActionResult> LuuMon(int id,string ten,string nhom,decimal gia,string khuCheBien,string donVi)
    {
        if(string.IsNullOrWhiteSpace(ten)||gia<0||!new[]{"Bếp","Bar"}.Contains(khuCheBien))return BadRequest();
        var m=id==0?new MonAn():await db.MonAns.FindAsync(id);if(m==null)return NotFound();
        m.Ten=ten.Trim();m.Nhom=nhom;m.Gia=gia;m.KhuCheBien=khuCheBien;m.DonVi=donVi;
        if(id==0)db.MonAns.Add(m);await db.SaveChangesAsync();TempData["ThongBao"]="Đã lưu món.";return RedirectToAction("ThucDon");
    }
    // Tra cứu và quản lý danh sách khách hàng.
    public async Task<IActionResult> KhachHang(string? tim)
    {
        var q=db.KhachHangs.AsQueryable();
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.Ten.Contains(tim)||(x.DienThoai??"").Contains(tim));
        return View(await q.OrderBy(x=>x.Ten).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Lưu thông tin khách hàng sau kiểm tra dữ liệu.
    public async Task<IActionResult> LuuKhach(int id,string ten,string? sdt,string? diaChi,bool vip)
    {
        if(string.IsNullOrWhiteSpace(ten))return BadRequest();
        var k=id==0?new KhachHang():await db.KhachHangs.FindAsync(id);
        if(k==null)return NotFound();
        k.Ten=ten;k.DienThoai=sdt;k.DiaChi=diaChi;k.VIP=vip;if(id==0)db.KhachHangs.Add(k);
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã lưu thông tin khách hàng.";return RedirectToAction("KhachHang");
    }
    // Hiển thị danh mục và phân quyền nhân viên.
    public async Task<IActionResult> NhanVien(string? tim)
    {
        var q=db.NhanViens.AsQueryable();if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.HoTen.Contains(tim)||x.TenDangNhap.Contains(tim));
        ViewBag.PhanQuyen = await db.NhanVienVaiTros.ToListAsync();
        return View(await q.OrderBy(x => x.VaiTro).ThenBy(x => x.HoTen).ToListAsync());
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Tạo nhân viên và tài khoản sử dụng hệ thống.
    public async Task<IActionResult> ThemNhanVien(string tenDangNhap,string hoTen,string vaiTro,string matKhau)
    {
        if(string.IsNullOrWhiteSpace(hoTen)||string.IsNullOrWhiteSpace(tenDangNhap)||matKhau.Length<10 || !new[]
        {
            "LeTan","PhucVu","Bep","ChayBan","ThuNgan","QuanLy"
        }
        .Contains(vaiTro))return BadRequest();
        if(await db.NhanViens.AnyAsync(x=>x.TenDangNhap==tenDangNhap))return BadRequest("Trùng tên đăng nhập.");
        db.NhanViens.Add(new NhanVien
        {
            TenDangNhap=tenDangNhap,HoTen=hoTen,VaiTro=vaiTro,MatKhauHash=QuanLyNhaHangMVC.Services.MatKhauService.TaoHash(matKhau)
        }
        );
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã thêm tài khoản nhân viên.";return RedirectToAction("NhanVien");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Khóa hoặc mở tài khoản nhân viên có kiểm tra quyền.
    public async Task<IActionResult> TrangThaiNhanVien(int id)
    {
        var n=await db.NhanViens.FindAsync(id);
        if(n==null)return NotFound();
        if(n.Id==NhanVienId)return BadRequest("Không được khóa tài khoản đang dùng.");
        n.DangLamViec=!n.DangLamViec;
        await db.SaveChangesAsync();
        TempData["ThongBao"]=n.DangLamViec?"Đã mở tài khoản nhân viên.":"Đã khóa tài khoản nhân viên.";
        return RedirectToAction("NhanVien");
    }
    // Hiển thị và lọc chương trình khuyến mãi.
    public async Task<IActionResult> KhuyenMai()=>View(await db.KhuyenMais.OrderBy(x=>x.Ten).ToListAsync());
    [HttpPost,ValidateAntiForgeryToken]
    // Lưu cấu hình khuyến mãi theo quy tắc nghiệp vụ.
    public async Task<IActionResult> LuuKhuyenMai(int id,string ten,decimal tyLe)
    {
        if(string.IsNullOrWhiteSpace(ten)||tyLe<0||tyLe>100)return BadRequest();
        var m=id==0?new KhuyenMai():await db.KhuyenMais.FindAsync(id);
        if(m==null)return NotFound();
        m.Ten=ten;m.TyLe=tyLe;if(id==0)db.KhuyenMais.Add(m);await db.SaveChangesAsync();TempData["ThongBao"]="Đã lưu chương trình khuyến mãi.";return RedirectToAction("KhuyenMai");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Bật hoặc tắt áp dụng chương trình khuyến mãi.
    public async Task<IActionResult> DoiKhuyenMai(int id)
    {
        var x=await db.KhuyenMais.FindAsync(id);
        if(x==null)return NotFound();
        x.DangApDung=!x.DangApDung;
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã cập nhật áp dụng khuyến mãi.";
        return RedirectToAction("KhuyenMai");
    }
    // Hiển thị danh sách các khoản chi phí hoạt động.
    public async Task<IActionResult> ChiPhi()=>View(await db.ChiPhis.OrderByDescending(x=>x.Ngay).ToListAsync());
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận khoản chi phí hợp lệ.
    public async Task<IActionResult> ThemChiPhi(string ten,decimal soTien,DateTime ngay)
    {
        if(string.IsNullOrWhiteSpace(ten)||soTien<=0)return BadRequest();
        db.ChiPhis.Add(new ChiPhi
        {
            Ten=ten,SoTien=soTien,Ngay=ngay
        }
        );
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã ghi nhận chi phí.";
        return RedirectToAction("ChiPhi");
    }
    // Hiển thị và đối chiếu các giao dịch quỹ tiền.
    // Trang cũ chuyển sang Quỹ tiền mới (một mục, giống CUKCUK). Dữ liệu thu chi cũ giữ nguyên.
    public IActionResult QuyTien()=>RedirectToAction("Index","QuyTien");
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận giao dịch thu hoặc chi quỹ tiền.
    public async Task<IActionResult> ThemGiaoDich(string loai,string quy,string noiDung,decimal soTien)
    {
        if(!new[]
        {
            "Thu","Chi"
        }
        .Contains(loai)||!new[]
        {
            "Tiền mặt","Tiền gửi"
        }
        .Contains(quy)||string.IsNullOrWhiteSpace(noiDung)||soTien<=0)return BadRequest();
        db.GiaoDichQuys.Add(new GiaoDichQuy
        {
            Loai=loai,Quy=quy,NoiDung=noiDung,SoTien=soTien
        }
        );
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã ghi nhận giao dịch quỹ.";
        return RedirectToAction("Index","QuyTien",new{quy=quy=="Tiền gửi"?"TienGui":"TienMat"});
    }
}
