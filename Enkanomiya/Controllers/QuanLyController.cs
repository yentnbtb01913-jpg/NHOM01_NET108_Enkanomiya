using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.DAL;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BangDuLieu;
using QuanLyNhaHangMVC.Util.BaoCao;
using System.Globalization;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="QuanLy")]
public class QuanLyController(NhaHangDbContext db):CoSoController
{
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
    // Báo cáo lấy số liệu từ chứng từ đã có. Chọn báo cáo ở menu Báo cáo (bảng lớn); tiền chi chỉ lấy từ Phiếu chi.
    public async Task<IActionResult> BaoCao(string loai = "DoanhThuThoiGian", DateTime? tuNgay = null,
        DateTime? denNgay = null, string? ky = null)
    {
        if (!BaoCaoUtil.HopLe(loai)) loai = "DoanhThuThoiGian";
        // Kỳ giống CUKCUK (Hôm nay … Tháng 1 – Tháng 12, Tùy chọn) – xem KyBaoCaoUtil.
        var khoangNgay = KyBaoCaoUtil.ChuanHoa(ky, tuNgay, denNgay);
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
        ViewBag.BangBaoCao = TaoBang(loai, duLieu, khoangNgay.Tu, khoangNgay.Den);
        ViewBag.TomTat = TomTatBaoCao(loai, duLieu);
        // Kỳ có ngày tương lai (VD Tháng này tính đến cuối tháng): biểu đồ chỉ vẽ tới hôm nay để đường không rơi về 0.
        ViewBag.BieuDo = TaoBieuDo(loai, khoangNgay.Tu, khoangNgay.Den > DateTime.Today && khoangNgay.Tu <= DateTime.Today ? DateTime.Today : khoangNgay.Den);
        return View();
    }

    // Xuất đúng số liệu theo báo cáo và khoảng ngày trên máy chủ, không dựa vào bảng HTML của trình duyệt.
    [HttpGet]
    public async Task<IActionResult> XuatBaoCaoExcel(string loai = "DoanhThuThoiGian", DateTime? tuNgay = null,
        DateTime? denNgay = null, string? ky = null)
    {
        if (!BaoCaoUtil.HopLe(loai)) return BadRequest("Loại báo cáo không hợp lệ.");
        var khoangNgay = KyBaoCaoUtil.ChuanHoa(ky, tuNgay, denNgay);
        if (khoangNgay.Den < khoangNgay.Tu) return BadRequest("Khoảng ngày không hợp lệ.");

        var bang = TaoBang(loai, await LayDuLieuBaoCaoAsync(khoangNgay.Tu, khoangNgay.Den), khoangNgay.Tu, khoangNgay.Den);
        var tep = ExcelUtil.TaoBang("BaoCao", bang.CacCot.Select(x => x.TieuDe).ToArray(),
            bang.CacDong.Select(x => x.GiaTri.ToArray()));
        return File(tep, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Enkanomiya_{loai}_{khoangNgay.Tu:yyyyMMdd}_{khoangNgay.Den:yyyyMMdd}.xlsx");
    }

    // ===================== TỔNG HỢP BÁO CÁO =====================
    // Một trang gộp mọi báo cáo theo cùng một kỳ: chỉ số chính + phần đầu của từng báo cáo (xem chi tiết ở báo cáo riêng).
    public async Task<IActionResult> TongHopBaoCao(DateTime? tuNgay = null, DateTime? denNgay = null, string? ky = "ThangNay")
    {
        var khoangNgay = ChuanHoaKhoangNgay(tuNgay, denNgay, ky);
        if (khoangNgay.Den < khoangNgay.Tu)
        {
            this.BaoLoi("Khoảng ngày không hợp lệ.");
            return RedirectToAction(nameof(TongHopBaoCao));
        }
        var duLieu = await LayDuLieuBaoCaoAsync(khoangNgay.Tu, khoangNgay.Den);
        ViewBag.Ky = khoangNgay.Ky;
        ViewBag.TuNgay = khoangNgay.Tu;
        ViewBag.DenNgay = khoangNgay.Den;
        ViewBag.ChiSo = ChiSoTongHop(duLieu);
        ViewBag.CacBang = BaoCaoUtil.CacBaoCao.Select(x => (x, TaoBang(x.Ma, duLieu, khoangNgay.Tu, khoangNgay.Den), TomTatBaoCao(x.Ma, duLieu))).ToList();
        return View();
    }

    // Excel nhiều trang: trang "Tổng hợp" (chỉ số chính) + mỗi báo cáo một trang.
    [HttpGet]
    public async Task<IActionResult> XuatTongHopExcel(DateTime? tuNgay = null, DateTime? denNgay = null, string? ky = "ThangNay")
    {
        var khoangNgay = ChuanHoaKhoangNgay(tuNgay, denNgay, ky);
        if (khoangNgay.Den < khoangNgay.Tu) return BadRequest("Khoảng ngày không hợp lệ.");
        var duLieu = await LayDuLieuBaoCaoAsync(khoangNgay.Tu, khoangNgay.Den);
        var cacTrang = new List<(string, string[], IEnumerable<string[]>)>
        {
            ("Tổng hợp", ["Chỉ số", "Giá trị"],
                new[] { new[] { "Kỳ báo cáo", $"{khoangNgay.Tu:dd/MM/yyyy} - {khoangNgay.Den:dd/MM/yyyy}" } }
                    .Concat(ChiSoTongHop(duLieu).Select(x => new[] { x.Ten, x.GiaTri })))
        };
        foreach (var bc in BaoCaoUtil.CacBaoCao)
        {
            var bang = TaoBang(bc.Ma, duLieu, khoangNgay.Tu, khoangNgay.Den);
            cacTrang.Add((bc.Ten, bang.CacCot.Select(x => x.TieuDe).ToArray(), bang.CacDong.Select(x => x.GiaTri.ToArray())));
        }
        return File(ExcelUtil.TaoNhieuBang(cacTrang), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Enkanomiya_TongHopBaoCao_{khoangNgay.Tu:yyyyMMdd}_{khoangNgay.Den:yyyyMMdd}.xlsx");
    }

    public sealed record ChiSoBaoCao(string Ten, string GiaTri, string? Phu = null, string? Mau = null);

    private static List<ChiSoBaoCao> ChiSoTongHop(DuLieuBaoCao d)
    {
        var hoaDon = d.HoaDons.Where(x => x.TrangThai == "Đã thanh toán").ToList();
        var doanhThu = hoaDon.Sum(x => x.PhaiThu);
        var thuKhac = d.PhieuQuy.Where(x => x.Loai == "Thu").Sum(x => x.SoTien);
        var chi = d.PhieuQuy.Where(x => x.Loai == "Chi").Sum(x => x.SoTien);
        var soKhach = d.DonHangs.Where(x => x.TrangThai != "Đã hủy").Sum(x => x.SoNguoi);
        return
        [
            new("Doanh thu", Tien(doanhThu) + " đ", $"{hoaDon.Count:N0} hóa đơn đã thanh toán", "xanh"),
            new("Lượt khách", soKhach.ToString("N0"), hoaDon.Count == 0 ? null : $"Bình quân {Tien(Math.Round(doanhThu / Math.Max(1, hoaDon.Count)))} đ / hóa đơn"),
            new("Tổng thu", Tien(doanhThu + thuKhac) + " đ", $"Hóa đơn {Tien(doanhThu)} + thu khác {Tien(thuKhac)}"),
            new("Tổng chi (phiếu chi)", Tien(chi) + " đ", $"{d.PhieuQuy.Count(x => x.Loai == "Chi"):N0} phiếu chi", "cam"),
            new("Chênh lệch thu - chi", Tien(doanhThu + thuKhac - chi) + " đ", "Không phải lợi nhuận theo giá vốn", doanhThu + thuKhac - chi < 0 ? "do" : "xanh"),
        ];
    }

    // Ô tóm tắt trên đầu báo cáo (Chi phí theo mục: mỗi mục một ô, bấm để lọc bảng).
    private static List<ChiSoBaoCao> TomTatBaoCao(string loai, DuLieuBaoCao d)
    {
        if (loai != "ChiPhiTheoMuc") return [];
        var dong = DongChiPhi(d);
        var tong = dong.Sum(x => x.SoTien);
        return dong.GroupBy(x => x.Muc).OrderByDescending(x => x.Sum(y => y.SoTien))
            .Select(g => new ChiSoBaoCao(g.Key, Tien(g.Sum(x => x.SoTien)) + " đ",
                $"{g.Select(x => x.PhieuId).Distinct().Count():N0} phiếu · {(tong == 0 ? 0 : g.Sum(x => x.SoTien) * 100 / tong):0.#}%"))
            .ToList();
    }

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
        var cas = await db.CaLamViecs.AsNoTracking().Include(x => x.NhanVien)
            .Where(x => x.MoLuc >= tu && x.MoLuc < denSau).OrderBy(x => x.MoLuc).ToListAsync();
        var idCa = cas.Select(x => x.Id).ToList();
        return new DuLieuBaoCao(
            await db.HoaDons.Include(x => x.DonHang).ThenInclude(x => x.BanAn)
                .Where(x => x.LapLuc >= tu && x.LapLuc < denSau).OrderBy(x => x.LapLuc).ToListAsync(),
            await db.ChiTietDons.Include(x => x.MonAn).Include(x => x.DonHang)
                .Where(x => x.DonHang.TaoLuc >= tu && x.DonHang.TaoLuc < denSau).ToListAsync(),
            await db.DonHangs.Where(x => x.TaoLuc >= tu && x.TaoLuc < denSau).ToListAsync(),
            await db.ThuTiens.Where(x => x.TaoLuc >= tu && x.TaoLuc < denSau).ToListAsync(),
            // Phiếu thu / phiếu chi (Quỹ tiền) — nguồn duy nhất của thu khác và tiền chi.
            await db.GiaoDichQuys.AsNoTracking().Include(x => x.ChiTiets)
                .Where(x => x.Ngay >= tu && x.Ngay < denSau).OrderBy(x => x.Ngay).ThenBy(x => x.Id).ToListAsync(),
            await db.MucThuChis.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Ten),
            cas,
            idCa.Count == 0 ? [] : await db.ThuTiens.AsNoTracking().Where(x => x.CaLamViecId != null && idCa.Contains(x.CaLamViecId.Value)).ToListAsync());
    }

    private sealed record DongChiPhiBaoCao(int PhieuId, DateTime Ngay, string SoChungTu, string Muc, string DienGiai, string Quy, string DoiTuong, decimal SoTien);

    // Mỗi dòng chi tiết của phiếu chi thành một dòng báo cáo; phiếu không có chi tiết lấy nội dung phiếu.
    private static List<DongChiPhiBaoCao> DongChiPhi(DuLieuBaoCao d)
    {
        var kq = new List<DongChiPhiBaoCao>();
        foreach (var p in d.PhieuQuy.Where(x => x.Loai == "Chi"))
        {
            var so = p.SoChungTu ?? $"PC{p.Id:00000}";
            if (p.ChiTiets.Count == 0)
            {
                kq.Add(new(p.Id, p.Ngay, so, "Chưa phân mục", p.NoiDung, p.Quy, p.DoiTuong ?? "", p.SoTien));
                continue;
            }
            foreach (var ct in p.ChiTiets)
            {
                var muc = ct.MucThuChiId is int id && d.MucThuChi.TryGetValue(id, out var ten) ? ten
                    : string.IsNullOrWhiteSpace(ct.MucThuChi) ? "Chưa phân mục" : ct.MucThuChi!.Trim();
                kq.Add(new(p.Id, p.Ngay, so, muc, string.IsNullOrWhiteSpace(ct.DienGiai) ? p.NoiDung : ct.DienGiai, p.Quy, p.DoiTuong ?? "", ct.SoTien));
            }
        }
        return kq;
    }

    // Lab 6 – Bài 2: "Doanh thu theo thời gian", "Doanh thu theo món ăn" và "Thức uống bán chạy" lấy số liệu từ 2 stored procedure (ThongKeDAL).
    // CSDL chưa có thủ tục (nâng cấp cấu trúc lỗi) thì dùng cách tính cũ trên dữ liệu đã nạp để báo cáo không bị gián đoạn.
    private BangDuLieuCauHinh TaoBang(string loai, DuLieuBaoCao duLieu, DateTime tu, DateTime den)
    {
        try
        {
            if (loai == "DoanhThuThoiGian")
            {
                var ds = ThongKeDAL.LayDoanhThuTheoNgay(tu, den);
                return new BangDuLieuCauHinh
                {
                    Id = "bang-bao-cao", CacCot = [Cot("Ngày"), Cot("Số hóa đơn", "phai"), Cot("Doanh thu", "phai")],
                    CacDong = ds.Select(x => Dong(x.Ngay.ToString("dd/MM/yyyy"), x.SoHoaDon.ToString("N0"), Tien(x.DoanhThu))).ToList(),
                    ChuThich = $"Tổng: {ds.Sum(x => x.SoHoaDon):N0} hóa đơn đã thanh toán, doanh thu {Tien(ds.Sum(x => x.DoanhThu))} đ."
                };
            }
            if (loai == "DoanhThuMatHang")
            {
                var ds = ThongKeDAL.LayMonBanChay(tu, den, null);
                var nhom = ds.Select(x => x.Nhom).Where(x => x.Length > 0).Distinct().OrderBy(x => x).ToArray();
                return new BangDuLieuCauHinh
                {
                    Id = "bang-bao-cao",
                    CacCot = [Cot("Hạng", "phai"), Cot("Mã món"), Cot("Tên món"), Cot("Nhóm thực đơn", "trai", nhom), Cot("Số lượng", "phai"), Cot("Doanh thu", "phai")],
                    CacDong = ds.Select((x, i) => Dong((i + 1).ToString(), x.MaMon, x.Ten, x.Nhom, x.TongSoLuong.ToString("N0"), Tien(x.DoanhThu))).ToList(),
                    ChuThich = "Sắp xếp theo số lượng bán giảm dần: món bán chạy nhất ở trên cùng."
                };
            }
            if (loai == "ThucUongBanChay")
            {
                // Đề: "5 thức uống bán chạy" – cùng thủ tục, chỉ lấy món loại Đồ uống.
                var ds = ThongKeDAL.LayMonBanChay(tu, den, null, LoaiDoUong);
                return new BangDuLieuCauHinh
                {
                    Id = "bang-bao-cao",
                    CacCot = [Cot("Hạng", "phai"), Cot("Mã món"), Cot("Tên thức uống"), Cot("ĐVT"), Cot("Số lượng", "phai"), Cot("Doanh thu", "phai")],
                    CacDong = ds.Select((x, i) => Dong((i + 1).ToString(), x.MaMon, x.Ten, x.DonVi, x.TongSoLuong.ToString("N0"), Tien(x.DoanhThu))).ToList(),
                    ChuThich = "Chỉ tính món loại Đồ uống, sắp xếp theo số lượng bán giảm dần: 5 dòng đầu là Top 5 thức uống bán chạy."
                };
            }
        }
        catch (Exception loi) when (loi is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetService<ILogger<QuanLyController>>()?.LogWarning(loi, "Không gọi được stored procedure thống kê, dùng cách tính cũ.");
        }
        return TaoBangBaoCao(loai, duLieu);
    }

    // Lab 6 – Bài 3: dữ liệu biểu đồ cho các báo cáo thống kê (vẽ bằng wwwroot/util/bieu-do/bieu-do.js, không dùng thư viện ngoài).
    private object? TaoBieuDo(string loai, DateTime tu, DateTime den)
    {
        try
        {
            if (loai == "ThucUongBanChay")
            {
                var top5 = ThongKeDAL.LayMonBanChay(tu, den, 5, LoaiDoUong);
                return new
                {
                    kieu = "cot", tieuDe = "Top 5 thức uống bán chạy", phuDe = $"theo số lượng · {tu:dd/MM/yyyy} – {den:dd/MM/yyyy}", donVi = "ly",
                    diem = top5.Select(x => new { nhan = x.Ten, giaTri = x.TongSoLuong, chu = $"{x.TongSoLuong:N0} {x.DonVi} · {Tien(x.DoanhThu)} đ" })
                };
            }
            if (loai == "DoanhThuMatHang")
            {
                var top5 = ThongKeDAL.LayMonBanChay(tu, den, 5);
                return new
                {
                    kieu = "cot", tieuDe = "Top 5 món bán chạy", phuDe = $"theo số lượng · {tu:dd/MM/yyyy} – {den:dd/MM/yyyy}", donVi = "phần",
                    diem = top5.Select(x => new { nhan = x.Ten, giaTri = x.TongSoLuong, chu = $"{x.TongSoLuong:N0} {x.DonVi} · {Tien(x.DoanhThu)} đ" })
                };
            }
            if (loai == "DoanhThuThoiGian")
            {
                var theoNgay = ThongKeDAL.LayDoanhThuTheoNgay(tu, den).ToDictionary(x => x.Ngay.Date);
                // Kỳ ngắn (≤ 62 ngày): vẽ đủ từng ngày, ngày không bán được ghi 0 để thấy rõ ngày trống.
                var cacNgay = (den - tu).TotalDays <= 62
                    ? Enumerable.Range(0, (den - tu).Days + 1).Select(i => tu.Date.AddDays(i)).ToList()
                    : theoNgay.Keys.OrderBy(x => x).ToList();
                return new
                {
                    kieu = "duong", tieuDe = "Doanh thu theo ngày", phuDe = $"hóa đơn đã thanh toán · {tu:dd/MM/yyyy} – {den:dd/MM/yyyy}", donVi = "đ",
                    diem = cacNgay.Select(n => theoNgay.TryGetValue(n, out var d)
                        ? new { nhan = n.ToString("dd/MM"), giaTri = d.DoanhThu, chu = $"{n:dd/MM/yyyy}: {Tien(d.DoanhThu)} đ · {d.SoHoaDon} hóa đơn" }
                        : new { nhan = n.ToString("dd/MM"), giaTri = 0m, chu = $"{n:dd/MM/yyyy}: chưa có hóa đơn" })
                };
            }
        }
        catch (Exception loi) when (loi is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetService<ILogger<QuanLyController>>()?.LogWarning(loi, "Không lấy được dữ liệu biểu đồ thống kê.");
        }
        return null;
    }

    // Loại món của thức uống (MonAn.LoaiMon) – báo cáo "Thức uống bán chạy".
    private const string LoaiDoUong = "Đồ uống";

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
        else if (loai == "ThucUongBanChay")
        {
            // Cách tính dự phòng (CSDL chưa có thủ tục): như món ăn nhưng chỉ món loại Đồ uống, xếp theo số lượng.
            cot.AddRange([Cot("Hạng", "phai"), Cot("Mã món"), Cot("Tên thức uống"), Cot("ĐVT"), Cot("Số lượng", "phai"), Cot("Doanh thu", "phai")]);
            var hang = 0;
            foreach (var nhom in chiTietDaThanhToan.Where(x => x.MonAn.LoaiMon == LoaiDoUong)
                .GroupBy(x => new { x.MonAnId, x.MonAn.MaMon, x.MonAn.Ten, x.MonAn.DonVi })
                .OrderByDescending(x => x.Sum(y => y.SoLuongTinhTien)).ThenByDescending(x => x.Sum(y => y.ThanhTien)))
                dong.Add(Dong((++hang).ToString(), nhom.Key.MaMon ?? $"MON{nhom.Key.MonAnId:000}", nhom.Key.Ten, nhom.Key.DonVi,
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
        else if (loai == "ChiPhiTheoMuc")
        {
            var dsDong = DongChiPhi(duLieu);
            cot.AddRange([Cot("Ngày"), Cot("Số chứng từ"), Cot("Mục chi", "trai", dsDong.Select(x => x.Muc).Distinct().OrderBy(x => x).ToArray()),
                Cot("Diễn giải"), Cot("Quỹ", "trai", dsDong.Select(x => x.Quy).Distinct().OrderBy(x => x).ToArray()), Cot("Đối tượng"), Cot("Số tiền", "phai")]);
            foreach (var x in dsDong.OrderByDescending(x => x.Ngay).ThenByDescending(x => x.PhieuId))
                dong.Add(Dong(x.Ngay.ToString("dd/MM/yyyy"), x.SoChungTu, x.Muc, x.DienGiai, x.Quy, x.DoiTuong, Tien(x.SoTien)));
            chuThich = $"Tổng chi: {Tien(dsDong.Sum(x => x.SoTien))} đ. Lấy từ Phiếu chi (Quỹ tiền); mục chi khai báo ở Thiết lập hệ thống › Mục thu/chi.";
        }
        else if (loai == "CaThuNgan")
        {
            cot.AddRange([Cot("Ca"), Cot("Thu ngân"), Cot("Mở lúc"), Cot("Đóng lúc"), Cot("Tiền đầu ca", "phai"), Cot("Tiền mặt phát sinh", "phai"),
                Cot("Tiền theo sổ", "phai"), Cot("Tiền thực kiểm", "phai"), Cot("Chênh lệch", "phai"), Cot("Thu chuyển khoản / thẻ", "phai"), Cot("Số giao dịch", "phai")]);
            foreach (var ca in duLieu.Cas.OrderByDescending(x => x.MoLuc))
            {
                // Cùng công thức với Biên bản bàn giao ca của Thu ngân.
                var gd = duLieu.ThuTienCa.Where(x => x.CaLamViecId == ca.Id).ToList();
                var tienMat = gd.Where(x => x.PhuongThuc == "Tiền mặt").Sum(x => x.SoTien);
                var theoSo = ca.TienDauCa + tienMat;
                var dong_ = ca.DongLuc != null;
                dong.Add(Dong(ca.TenCa, ca.NhanVien?.HoTen ?? "", ca.MoLuc.ToString("dd/MM/yyyy HH:mm"), dong_ ? ca.DongLuc!.Value.ToString("dd/MM/yyyy HH:mm") : "Đang mở",
                    Tien(ca.TienDauCa), Tien(tienMat), Tien(theoSo), dong_ ? Tien(ca.TienThucDem) : "", dong_ ? Tien(ca.TienThucDem - theoSo) : "",
                    Tien(gd.Where(x => x.PhuongThuc != "Tiền mặt").Sum(x => x.SoTien)), gd.Count.ToString("N0")));
            }
            chuThich = "Tiền theo sổ = tiền đầu ca + tiền mặt phát sinh; chênh lệch = tiền thực kiểm − tiền theo sổ (chỉ tính khi đã đóng ca).";
        }
        else
        {
            cot.AddRange([Cot("Ngày"), Cot("Thu từ hóa đơn", "phai"), Cot("Thu khác (phiếu thu)", "phai"), Cot("Tổng thu", "phai"), Cot("Chi (phiếu chi)", "phai"), Cot("Chênh lệch thu - chi", "phai")]);
            var ngay = hoaDonDaThanhToan.Select(x => x.LapLuc.Date).Concat(duLieu.PhieuQuy.Select(x => x.Ngay.Date)).Distinct().OrderBy(x => x);
            foreach (var giaTriNgay in ngay)
            {
                var thu = hoaDonDaThanhToan.Where(x => x.LapLuc.Date == giaTriNgay).Sum(x => x.PhaiThu);
                var thuKhac = duLieu.PhieuQuy.Where(x => x.Loai == "Thu" && x.Ngay.Date == giaTriNgay).Sum(x => x.SoTien);
                var chi = duLieu.PhieuQuy.Where(x => x.Loai == "Chi" && x.Ngay.Date == giaTriNgay).Sum(x => x.SoTien);
                dong.Add(Dong(giaTriNgay.ToString("dd/MM/yyyy"), Tien(thu), Tien(thuKhac), Tien(thu + thuKhac), Tien(chi), Tien(thu + thuKhac - chi)));
            }
            chuThich = "Tiền chi lấy từ Phiếu chi (Quỹ tiền). Chênh lệch thu - chi không phải lợi nhuận theo giá vốn.";
        }

        return new BangDuLieuCauHinh { Id = "bang-bao-cao", CacCot = cot, CacDong = dong, ChuThich = chuThich };
    }

    private static BangDuLieuCot Cot(string tieuDe, string canh = "trai", IReadOnlyList<string>? luaChonLoc = null) =>
        new() { TieuDe = tieuDe, Canh = canh, LuaChonLoc = luaChonLoc ?? [] };

    private static BangDuLieuDong Dong(params string[] giaTri) => new() { GiaTri = giaTri };

    private static string Tien(decimal giaTri) => giaTri.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

    private sealed record DuLieuBaoCao(List<HoaDon> HoaDons, List<ChiTietDon> ChiTiets,
        List<DonHang> DonHangs, List<ThuTien> ThuTiens, List<GiaoDichQuy> PhieuQuy,
        Dictionary<int, string> MucThuChi, List<CaLamViec> Cas, List<ThuTien> ThuTienCa);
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
        // Ô "Đơn vị tính" của popup món: đơn vị trong Danh mục kho (đang theo dõi) + đơn vị các món đang dùng.
        var dvtDanhMuc = await db.DonViTinhs.AsNoTracking().Where(x => !x.NgungTheoDoi).Select(x => x.Ten).ToListAsync();
        var dvtMon = await db.MonAns.AsNoTracking().Select(x => x.DonVi).Distinct().ToListAsync();
        ViewBag.DsDonViMon = dvtDanhMuc.Concat(dvtMon).Select(x => x.Trim()).Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.Create(new CultureInfo("vi-VN"), true)).ToList();
        return View(new List<MonAn>());
    }

    // Trả đúng một trang thực đơn sau khi đã lọc tại máy chủ; không tải toàn bộ món xuống trình duyệt.
    [HttpGet]
    public async Task<IActionResult> DuLieuThucDon(int trang = 1, string? maMon = null, string? ten = null,
        string? loaiMon = null, string? nhom = null, string? donVi = null, string? gia = null,
        string? khuCheBien = null, string? dinhLuong = null, string? ngungBan = "Không", string? maVach = null, CancellationToken huy = default)
    {
        const int kichThuocTrang = 100;
        var truyVan = db.MonAns.AsNoTracking().Where(x => x.DangBan);
        // Lọc Ngừng bán như CUKCUK: mặc định chỉ hiện món đang bán.
        if (ngungBan == "Không") truyVan = truyVan.Where(x => !x.NgungBan);
        else if (ngungBan == "Có") truyVan = truyVan.Where(x => x.NgungBan);

        var maMonDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(maMon);
        var tenDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(ten);
        var nhomDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(nhom);
        var donViDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(donVi);
        if (!string.IsNullOrEmpty(maMonDaChuanHoa)) truyVan = truyVan.Where(x => (x.MaMon ?? "").Contains(maMonDaChuanHoa));
        if (!string.IsNullOrEmpty(tenDaChuanHoa)) truyVan = truyVan.Where(x => x.Ten.Contains(tenDaChuanHoa));
        if (!string.IsNullOrEmpty(nhomDaChuanHoa)) truyVan = truyVan.Where(x => x.Nhom.Contains(nhomDaChuanHoa));
        if (!string.IsNullOrEmpty(donViDaChuanHoa)) truyVan = truyVan.Where(x => x.DonVi.Contains(donViDaChuanHoa));
        var maVachDaChuanHoa = TimKiemUtil.ChuanHoaTuKhoa(maVach);
        if (!string.IsNullOrEmpty(maVachDaChuanHoa)) truyVan = truyVan.Where(x => (x.MaVach ?? "").Contains(maVachDaChuanHoa));

        var loaiHopLe = new[] { "Món ăn", "Đồ uống", "Combo", "Khác" };
        if (loaiHopLe.Contains(loaiMon)) truyVan = truyVan.Where(x => x.LoaiMon == loaiMon);
        if (khuCheBien is "Bếp" or "Bar") truyVan = truyVan.Where(x => x.KhuCheBien == khuCheBien);
        // Định lượng NVL như CUKCUK: Đã thiết lập / Chưa thiết lập (chỉ món ăn và đồ uống pha chế mới cần định lượng).
        if (dinhLuong is "Đã thiết lập" or "Công thức") truyVan = truyVan.Where(x => db.DinhLuongMons.Any(d => d.MonAnId == x.Id));
        if (dinhLuong == "Chưa thiết lập") truyVan = truyVan.Where(x => (x.LoaiMon == "Món ăn" || (x.LoaiMon == "Đồ uống" && x.LoaiDoUong == "Pha chế"))
            && !db.DinhLuongMons.Any(d => d.MonAnId == x.Id));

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
                x.LaMonDacTrung, x.ThayDoiTheoThoiGia, x.KhongHienThiTrenThucDon, x.Anh, x.NgungBan,
                coDinhLuong = db.DinhLuongMons.Any(d => d.MonAnId == x.Id),
                canDinhLuong = x.LoaiMon == "Món ăn" || (x.LoaiMon == "Đồ uống" && x.LoaiDoUong == "Pha chế")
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
    // Đường dẫn cũ: Danh mục › Khách hàng chuyển sang màn hình mới kiểu CUKCUK (KhachHangController).
    public IActionResult KhachHang(string? tim) => RedirectToAction("Index", "KhachHang");
    [HttpPost,ValidateAntiForgeryToken]
    // Lưu thông tin khách hàng sau kiểm tra dữ liệu.
    public async Task<IActionResult> LuuKhach(int id,string ten,string? sdt,string? diaChi,bool vip)
    {
        if(string.IsNullOrWhiteSpace(ten))return BadRequest();
        var k=id==0?new KhachHang():await db.KhachHangs.FindAsync(id);
        if(k==null)return NotFound();
        k.Ten=ten;k.DienThoai=sdt;k.DiaChi=diaChi;k.VIP=vip;
        // Khách VIP thuộc nhóm Khách VIP (mã VIP); khách mới tự nhận mã KH000xxx.
        if(vip)k.NhomKhachHangId=await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.LayIdNhomVipAsync(db);
        else if(k.NhomKhachHangId!=null&&k.NhomKhachHangId==await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.LayIdNhomVipAsync(db))k.NhomKhachHangId=null;
        await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.GanMaNeuThieuAsync(db,k);
        if(id==0)db.KhachHangs.Add(k);
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã lưu thông tin khách hàng.";return RedirectToAction("KhachHang");
    }
    // Hiển thị danh mục và phân quyền nhân viên.
    // Đường dẫn cũ: Danh mục › Nhân viên chuyển sang màn hình mới kiểu lưới Thực đơn (NhanVienController).
    public IActionResult NhanVien(string? tim) => RedirectToAction("Index", "NhanVien");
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
    // Trang cũ chuyển sang Quản lý bán hàng › Khuyến mại mới (KhuyenMaiController, giao diện như Danh mục › Thực đơn).
    public IActionResult KhuyenMai()=>RedirectToAction("Index","KhuyenMai");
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
