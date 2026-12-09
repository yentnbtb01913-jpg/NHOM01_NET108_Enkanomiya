using System.Globalization;
using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W00 – Một lượt khách trọn vẹn (xuyên suốt nhiều vai trò): Khách đặt bàn trên website → Lễ tân xếp bàn, nhận bàn
/// → Phục vụ gọi món, gửi Bếp → Bếp làm xong → Chạy bàn → Phục vụ trả món, yêu cầu thanh toán → Thu ngân thu tiền
/// → doanh thu hôm nay. Kèm 5 luồng Nghịch W00-N1…N5 (KichBanWorkflow.md).
/// Dữ liệu do test tạo có tên khách / yêu cầu bắt đầu bằng [KT] để nhận ra trong database kiểm thử.
/// </summary>
[TestFixture]
[Category("Workflow")]
public class W00Tests : BaseTest
{
    private const string UseCase = "UC03, UC07, UC08, UC09, UC10, UC11, UC12, UC13, UC19";
    private const string EmailKiemThu = "kiemthu@enkanomiya.vn";
    private static readonly CultureInfo SoKhongDau = CultureInfo.InvariantCulture;

    // ===================== W00-T Thuận =====================

    [Test]
    [Workflow("W00", "W00-T", UseCase)]
    [Description("Một lượt khách trọn vẹn: đặt bàn web → xếp bàn → nhận bàn → gọi 2 món, gửi Bếp → Bếp xong → Chạy bàn → trả món → yêu cầu thanh toán → Thu ngân thu tiền → doanh thu hôm nay.")]
    public void W00_T_MotLuotKhachTronVen()
    {
        // ---- Bước 1: Khách đặt bàn trên website
        var (tenKhach, sdt) = KhachKiemThu("W00");
        var gioDen = DateTime.Now.AddMinutes(40);
        var dat = KhachDatBan(tenKhach, sdt, gioDen, "Bước 1");

        // ---- Bước 2: Lễ tân xếp bàn trống
        var ban = CoSoDuLieu.BanTrong(2, gioDen)
                  ?? throw new InconclusiveException("Database kiểm thử không còn bàn trống nào để xếp cho khách.");
        DangNhapVaiTro("LeTan");
        var leTan = new LeTanPage(driver).MoTab("cho-xep");
        var truoc = leTan.DuongDanHienTai();
        Buoc($"Bước 2: Lễ tân bấm Xếp, chọn bàn {ban.SoBan} trên sơ đồ. Hỏi: \"{leTan.XepBan(dat.Id, ban.Id, ban.KhuVucId)}\"");
        leTan.DongYVaChoTaiTrang();
        var thongBao = leTan.ThongBaoMayChu();
        ChupBuoc($"Bước 2: Đã xếp bàn {ban.SoBan}");
        KiemTra.ThongBaoVaHanhDong($"Đã xếp bàn {ban.SoBan}.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));
        dat = DocDatCho(sdt);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Đã xếp bàn"), "SQL: phiếu đặt chỗ chưa chuyển sang Đã xếp bàn.");
            Assert.That(dat.BanAnId, Is.EqualTo(ban.Id), "SQL: phiếu đặt chỗ không gắn đúng bàn đã chọn.");
        });
        ReportRun.GhiKiemChung($"DatChos #{dat.Id}: {dat.TrangThai}, bàn {ban.SoBan}");

        // ---- Bước 3: Khách đến, Lễ tân nhận bàn → mở Order
        leTan.MoTab("so");
        truoc = leTan.DuongDanHienTai();
        Buoc($"Bước 3: Lễ tân bấm Nhận bàn. Hỏi: \"{leTan.BamNhanBan(dat.Id)}\"");
        leTan.DongYVaChoTaiTrang();
        thongBao = leTan.ThongBaoMayChu();
        ChupBuoc("Bước 3: Khách đã nhận bàn, Order phục vụ đã mở");
        dat = DocDatCho(sdt);
        KiemTra.ThongBaoVaHanhDong(
            $"Khách {dat.TenKhach} đã nhận bàn {ban.SoBan} lúc {dat.NhanBanLuc:HH:mm}. Order phục vụ đã mở.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));
        var donId = CoSoDuLieu.DonHangCuaDatCho(dat.Id);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Đã nhận bàn"), "SQL: phiếu đặt chỗ chưa chuyển sang Đã nhận bàn.");
            Assert.That(donId, Is.Not.Null, "SQL: nhận bàn nhưng không có Order phục vụ trong DonHangs.");
        });
        ReportRun.GhiKiemChung($"DatChos #{dat.Id}: Đã nhận bàn lúc {dat.NhanBanLuc:HH:mm}; DonHangs #{donId} mở cho bàn {ban.SoBan}");

        // ---- Bước 4: Phục vụ mở order của bàn, gọi 2 món, gửi Bếp/Bar
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderCuaBan(ban.Id);
        var daChon = new List<int>();
        for (var i = 1; i <= 2; i++)
        {
            truoc = order.DuongDanHienTai();
            var (monId, tenMon, hoi) = order.BamThemMon(daChon);
            daChon.Add(monId);
            Buoc($"Bước 4.{i}: Phục vụ chọn món {tenMon}. Hỏi: \"{hoi}\"");
            order.DongYVaChoTaiTrang();
            KiemTra.ThongBaoVaHanhDong("Đã thêm món vào Order.", HanhDong.OLai(truoc),
                order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        }
        truoc = order.DuongDanHienTai();
        Buoc($"Bước 4.3: Phục vụ bấm Gửi bếp/bar. Hỏi: \"{order.BamGuiBepOrderDangMo()}\"");
        order.DongYVaChoTaiTrang();
        thongBao = order.ThongBaoMayChu();
        ChupBuoc("Bước 4: Đã gửi 2 món đến Bếp/Bar");
        KiemTra.ThongBaoVaHanhDong("Đã gửi 2 món đến Bếp/Bar.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        var dsMon = CoSoDuLieu.DocDongMon(donId!.Value);
        Assert.That(dsMon.Select(x => x.TrangThai), Is.EqualTo(new[] { "Chờ chế biến", "Chờ chế biến" }),
            "SQL: order phải có đúng 2 dòng món ở trạng thái Chờ chế biến.");
        ReportRun.GhiKiemChung($"ChiTietDons order #{donId}: {string.Join(", ", dsMon.Select(x => $"{x.Ten} × {x.SoLuong} ({x.TrangThai})"))}");

        // ---- Bước 5: Bếp làm xong từng món của bàn
        DangNhapVaiTro("Bep");
        var bep = new BepPage(driver).Mo();
        foreach (var dong in dsMon)
        {
            truoc = bep.DuongDanHienTai();
            Buoc($"Bước 5: Bếp lọc bàn {ban.SoBan}, bấm Xong món {dong.Ten}. Hỏi: \"{bep.BamXongDongMon(donId.Value, dong.Id)}\"");
            bep.DongYVaChoTaiTrang();
            KiemTra.ThongBaoVaHanhDong($"Đã xong {dong.SoLuong} phần. Chạy bàn đã nhận thông báo mang món ra.", HanhDong.OLai(truoc),
                bep.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, bep.DuongDanHienTai()));
        }
        ChupBuoc("Bước 5: Bếp đã làm xong món của bàn");

        // ---- Bước 6: Màn hình Chạy bàn hiện món kèm tên bàn; Phục vụ ghi nhận mang ra
        DangNhapVaiTro("ChayBan");
        var chayBan = new ChayBanPage(driver).Mo();
        ChupBuoc("Bước 6: Màn hình Chạy bàn");
        var choMangRa = chayBan.MonChoMangRa();
        var tenBan = $"Bàn {ban.SoBan} - Tầng {ban.Tang}";
        foreach (var dong in dsMon)
            Assert.That(choMangRa.Any(x => x.Id == dong.Id && x.Ban == tenBan), Is.True,
                $"Màn hình Chạy bàn không có món {dong.Ten} của {tenBan}.");
        ReportRun.GhiKiemChung($"Màn Chạy bàn (/ChayBan/DanhSach): {dsMon.Count} món của {tenBan} chờ mang ra");

        DangNhapVaiTro("PhucVu");
        order = new PhucVuPage(driver).MoTraMon();
        foreach (var dong in dsMon)
        {
            truoc = order.DuongDanHienTai();
            Buoc($"Bước 6: Phục vụ bấm Trả món {dong.Ten}. Hỏi: \"{order.BamTraMon(dong.Id)}\"");
            order.DongYVaChoTaiTrang();
            KiemTra.ThongBaoVaHanhDong("Đã ghi nhận món mang ra bàn.", HanhDong.OLai(truoc),
                order.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        }
        ChupBuoc("Bước 6: Đã mang món ra bàn");

        // ---- Bước 7: Phục vụ yêu cầu thanh toán
        order.MoOrder(donId.Value);
        truoc = order.DuongDanHienTai();
        Buoc($"Bước 7: Phục vụ bấm Thanh toán → Gửi yêu cầu. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
        order.DongYVaChoTaiTrang();
        thongBao = order.ThongBaoMayChu();
        ChupBuoc("Bước 7: Đã chuyển yêu cầu thanh toán tới Thu ngân");
        KiemTra.ThongBaoVaHanhDong("Đã chuyển yêu cầu thanh toán tới Thu ngân.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, order.DuongDanHienTai()));
        Assert.That(CoSoDuLieu.DocDonHang(donId.Value)!.TrangThai, Is.EqualTo("Chờ thanh toán"), "SQL: order chưa chuyển sang Chờ thanh toán.");

        // ---- Bước 8: Thu ngân (đã mở ca) thu tiền, khách đưa dư để có tiền trả lại
        var doanhThuTruoc = CoSoDuLieu.DoanhThuHomNay();
        var thuNgan = ThuNganCoCa("ThuNgan", "Bước 8");
        thuNgan.MoTinhTien(donId.Value);
        Assert.That(thuNgan.BamThuTien(), Is.Empty, "Bấm THU TIỀN mà popup Thu tiền không mở.");
        var canThu = thuNgan.SoCanThu();
        var khachDua = Math.Ceiling((canThu + 1) / 100_000m) * 100_000m;
        thuNgan.NhapTienKhachDua(khachDua);
        Buoc($"Bước 8: Thu ngân nhập tiền khách đưa {khachDua:N0}đ (cần thu {canThu:N0}đ)");
        ChupBuoc("Bước 8: Popup Thu tiền");
        Assert.That(thuNgan.LoiTrongPopup(), Is.Empty, "Popup Thu tiền báo lỗi dù khách đưa đủ tiền.");
        truoc = thuNgan.DuongDanHienTai();
        var hoiThu = thuNgan.BamDong();
        if (hoiThu is null)
        {
            Buoc("Bước 8: Thu ngân bấm nút ĐÓNG nhưng không có hộp xác nhận, hóa đơn không đóng");
        }
        else
        {
            Buoc($"Bước 8: Thu ngân bấm ĐÓNG. Hỏi: \"{hoiThu}\"");
            thuNgan.DongYVaChoTaiTrang();
        }
        thongBao = thuNgan.ThongBaoMayChu();
        ChupBuoc("Bước 8: Đã thu tiền, hóa đơn đóng");
        var maDon = CoSoDuLieu.DocDonHang(donId.Value)!.Ma;
        KiemTra.ThongBaoVaHanhDong(
            $"Đã thu {canThu.ToString("N0", SoKhongDau)}đ cho Order #{maDon}. Trả lại khách {(khachDua - canThu).ToString("N0", SoKhongDau)}đ.",
            HanhDong.ChuyenToi("/ThuNgan"),
            thongBao, HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai(), "/ThuNgan"));

        // ---- Bước 9: Kiểm chứng SQL và Quản lý xem Báo cáo doanh thu hôm nay
        var hd = CoSoDuLieu.DocHoaDon(donId.Value);
        var don = CoSoDuLieu.DocDonHang(donId.Value)!;
        var monSau = CoSoDuLieu.DocDongMon(donId.Value);
        var doanhThuSau = CoSoDuLieu.DoanhThuHomNay();
        dat = DocDatCho(sdt);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Đã nhận bàn"), "SQL: DatChos phải ở trạng thái Đã nhận bàn.");
            Assert.That(don.TrangThai, Is.EqualTo("Đã thanh toán"), "SQL: DonHangs chưa Đã thanh toán.");
            Assert.That(monSau.All(x => x.TrangThai == "Đã trả"), Is.True, "SQL: còn món chưa Đã trả.");
            Assert.That(hd, Is.Not.Null, "SQL: không có hóa đơn.");
            Assert.That(hd!.TrangThai, Is.EqualTo("Đã thanh toán"), "SQL: HoaDons chưa Đã thanh toán.");
            Assert.That(hd.TongThu, Is.EqualTo(canThu), "SQL: tổng ThuTiens không khớp số tiền cần thu.");
            Assert.That(hd.ThuHomNay, Is.EqualTo(canThu), "SQL: tiền thu của hóa đơn không nằm trong doanh thu hôm nay.");
            Assert.That(doanhThuSau - doanhThuTruoc, Is.GreaterThanOrEqualTo(canThu), "SQL: doanh thu hôm nay không tăng đúng số tiền hóa đơn.");
        });
        ReportRun.GhiKiemChung($"DonHangs #{donId}: {don.TrangThai}; {monSau.Count} món Đã trả; HoaDons #{hd!.Id}: {hd.TrangThai}, " +
                               $"phải thu {hd.PhaiThu:N0}đ, ThuTiens {hd.TongThu:N0}đ; doanh thu hôm nay {doanhThuTruoc:N0}đ → {doanhThuSau:N0}đ");

        DangNhapVaiTro("QuanLy");
        new TrangNoiBoPage(driver).Mo("/QuanLy/BaoCao").TieuDeTrang();
        ChupBuoc("Bước 9: Quản lý mở Báo cáo doanh thu");
    }

    // ===================== W00-N1: nhận bàn khi bàn còn khách cũ =====================

    [Test]
    [Workflow("W00", "W00-N1", "UC07")]
    [Description("Bàn đã xếp cho khách đặt trước vẫn còn khách cũ: Lễ tân bấm Nhận bàn thì hệ thống chặn, không mở order.")]
    public void W00_N1_NhanBan_BanConKhachCu()
    {
        // Giờ đến xa hơn một lượt dùng bàn nên sơ đồ vẫn cho xếp vào bàn đang có khách.
        var gioDen = DateTime.Now.AddHours(4);
        var ban = CoSoDuLieu.BanDangCoKhach(2, gioDen)
                  ?? throw new InconclusiveException("Database kiểm thử không có bàn nào đang có khách để dựng tình huống.");
        var (tenKhach, sdt) = KhachKiemThu("N1");
        var dat = KhachDatBan(tenKhach, sdt, gioDen, "Chuẩn bị");

        DangNhapVaiTro("LeTan");
        var leTan = new LeTanPage(driver).MoTab("cho-xep");
        Buoc($"Chuẩn bị: Lễ tân xếp khách vào bàn {ban.SoBan} (đang có khách). Hỏi: \"{leTan.XepBan(dat.Id, ban.Id, ban.KhuVucId)}\"");
        leTan.DongYVaChoTaiTrang();
        Assert.That(DocDatCho(sdt).TrangThai, Is.EqualTo("Đã xếp bàn"), "Chuẩn bị: xếp bàn không thành công.");

        leTan.MoTab("so");
        var truoc = leTan.DuongDanHienTai();
        Buoc($"Lễ tân bấm Nhận bàn khi bàn {ban.SoBan} còn khách. Hỏi: \"{leTan.BamNhanBan(dat.Id)}\"");
        leTan.DongYVaChoTaiTrang();
        var thongBao = leTan.ThongBaoMayChu();
        ChupBuoc("Hệ thống chặn nhận bàn");
        KiemTra.ThongBaoVaHanhDong($"Bàn {ban.SoBan} vẫn còn khách đang phục vụ. Hãy xếp bàn khác cho khách.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, leTan.DuongDanHienTai()));

        dat = DocDatCho(sdt);
        var donId = CoSoDuLieu.DonHangCuaDatCho(dat.Id);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Đã xếp bàn"), "SQL: phiếu phải giữ trạng thái Đã xếp bàn.");
            Assert.That(donId, Is.Null, "SQL: bị chặn nhận bàn nhưng vẫn mở Order.");
        });
        ReportRun.GhiKiemChung($"DatChos #{dat.Id}: vẫn {dat.TrangThai}; DonHangs: không có order nào của phiếu này");
    }

    // ===================== W00-N2: gọi món Bếp đã báo hết =====================

    [Test]
    [Workflow("W00", "W00-N2", "UC08, UC10")]
    [Description("Bếp báo hết một món: trên màn Order của Phục vụ, món đó hiện Hết món và bị khóa, không gọi được.")]
    public void W00_N2_GoiMonBepDaBaoHet()
    {
        var (monId, tenMon) = CoSoDuLieu.MonDangBanCuoi()
                              ?? throw new InconclusiveException("Database kiểm thử không còn món nào đang bán.");
        try
        {
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            Buoc($"Chuẩn bị: Bếp báo hết món {tenMon}. Hỏi: \"{bep.BamBaoHetHoacCon(monId, true)}\"");
            bep.DongYVaChoTaiTrang();
            Assert.That(CoSoDuLieu.MonDangHet(monId), Is.True, "Chuẩn bị: báo hết món không thành công.");

            DangNhapVaiTro("PhucVu");
            var order = new PhucVuPage(driver).MoOrderMoi();
            var (biKhoa, nhan) = order.TrangThaiTheMon(monId);
            ChupBuoc($"Phục vụ thấy món {tenMon} hết");
            const string khongChoChon = "Thẻ món bị khóa, không gọi được món này";
            KiemTra.ThongBaoVaHanhDong("Hết món", khongChoChon, nhan, biKhoa ? khongChoChon : "Thẻ món vẫn bấm được");
            ReportRun.GhiKiemChung($"MonAns #{monId} ({tenMon}): HetMon = 1");
        }
        finally
        {
            TraLaiMon(monId, tenMon);
        }
    }

    // ===================== W00-N3: hủy món đã gửi bếp quá thời gian =====================

    [Test]
    [Workflow("W00", "W00-N3", "UC08")]
    [Description("Món đã gửi Bếp/Bar quá số phút được hủy: nút Hủy món bị khóa, món vẫn Chờ chế biến.")]
    public void W00_N3_HuyMonQuaThoiGian()
    {
        var phut = CoSoDuLieu.PhutHuyMon();
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, món {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        var dong = CoSoDuLieu.DocDongMon(donId).First();

        // Thay cho việc ngồi chờ quá hạn: lùi giờ gửi bếp của chính dòng món vừa tạo.
        var guiLuc = DateTime.Now.AddMinutes(-(phut + 5));
        CoSoDuLieu.LuiGioGuiBep(dong.Id, guiLuc);
        Buoc($"Chuẩn bị: món {dong.Ten} đã gửi bếp lúc {guiLuc:HH:mm}, quá {phut} phút được hủy");

        order.MoOrder(donId);
        var (biKhoa, goiY) = order.TrangThaiNutHuyMon(dong.Id);
        ChupBuoc("Nút Hủy món bị khóa");
        const string khoaHuy = "Nút Hủy món bị khóa, món vẫn Chờ chế biến";
        KiemTra.ThongBaoVaHanhDong($"Đã quá {phut} phút kể từ lúc gửi Bếp/Bar (gửi lúc {guiLuc:HH:mm}), không được hủy món.", khoaHuy,
            goiY, biKhoa ? khoaHuy : "Nút Hủy món vẫn bấm được");
        var sau = CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id);
        Assert.That(sau.TrangThai, Is.EqualTo("Chờ chế biến"), "SQL: món phải giữ trạng thái Chờ chế biến.");
        ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: {sau.TrangThai}, gửi bếp {sau.GuiBepLuc:HH:mm}");
    }

    // ===================== W00-N4: thu tiền khi chưa mở ca =====================

    [Test]
    [Workflow("W00", "W00-N4", "UC12, UC13")]
    [Description("Người thu tiền chưa mở ca: bấm THU TIỀN thì hệ thống báo phải mở ca, order không đổi. (Dùng tài khoản Quản lý vào màn Thu ngân vì Quản lý chưa mở ca.)")]
    public void W00_N4_ThuTienKhiChuaMoCa()
    {
        var quanLy = DuLieuTest.TaiKhoanCua("QuanLy");
        if (CoSoDuLieu.CoCaDangMo(quanLy.TenDangNhap))
            throw new InconclusiveException("Tài khoản Quản lý đang có ca thu ngân mở, không dựng được tình huống chưa mở ca.");
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        try
        {
            DangNhapVaiTro("QuanLy");
            var thuNgan = new ThuNganPage(driver).MoTinhTien(donId);
            var truoc = thuNgan.DuongDanHienTai();
            Buoc("Quản lý (chưa mở ca) mở Tính tiền, bấm THU TIỀN");
            var thongBao = thuNgan.BamThuTien();
            ChupBuoc("Hệ thống báo phải mở ca");
            var hanhDong = thuNgan.PopupThuTienDangMo() ? "Mở popup Thu tiền" : HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai());
            KiemTra.ThongBaoVaHanhDong("Phải mở ca trước khi thu tiền (Thu ngân › Mở / đóng ca).", HanhDong.OLai(truoc), thongBao, hanhDong);
            var don = CoSoDuLieu.DocDonHang(donId)!;
            Assert.That(don.TrangThai, Is.EqualTo("Chờ thanh toán"), "SQL: order phải giữ trạng thái Chờ thanh toán.");
            ReportRun.GhiKiemChung($"DonHangs #{donId}: vẫn {don.TrangThai}, chưa có tiền thu");
        }
        finally
        {
            ThuTienDonDep(donId);
        }
    }

    // ===================== W00-N5: khách trả thiếu =====================

    [Test]
    [Workflow("W00", "W00-N5", "UC13")]
    [Description("Khách đưa ít hơn số phải thu: popup Thu tiền báo còn thiếu, nút ĐÓNG bị khóa, hóa đơn chưa đóng.")]
    public void W00_N5_KhachTraThieu()
    {
        var donId = TaoOrderChoThanhToan("Chuẩn bị");
        var thuNgan = ThuNganCoCa("ThuNgan", "Chuẩn bị");
        thuNgan.MoTinhTien(donId);
        Assert.That(thuNgan.BamThuTien(), Is.Empty, "Chuẩn bị: bấm THU TIỀN mà popup không mở.");
        var canThu = thuNgan.SoCanThu();
        var khachDua = Math.Max(1_000m, Math.Floor(canThu / 2 / 1_000m) * 1_000m);
        thuNgan.NhapTienKhachDua(khachDua);
        Buoc($"Khách đưa {khachDua:N0}đ, cần thu {canThu:N0}đ");
        var loi = thuNgan.LoiTrongPopup();
        Buoc($"Thu ngân bấm ĐÓNG khi khách trả thiếu (nút ĐÓNG {(thuNgan.NutDongBiKhoa() ? "bị khóa" : "không bị khóa")})");
        var hoi = thuNgan.BamDong();
        var oLaiPopup = thuNgan.PopupThuTienDangMo() && hoi is null;
        ChupBuoc("Popup báo khách trả thiếu");
        const string chan = "Ở lại popup Thu tiền, không đóng hóa đơn";
        KiemTra.ThongBaoVaHanhDong($"Còn thiếu {(canThu - khachDua).ToString("N0", SoKhongDau)}đ.", chan,
            loi, oLaiPopup ? chan : $"Hỏi xác nhận thu tiền: \"{hoi}\"");
        var hd = CoSoDuLieu.DocHoaDon(donId);
        Assert.That(hd?.TrangThai, Is.Not.EqualTo("Đã thanh toán"), "SQL: khách trả thiếu nhưng hóa đơn đã đóng.");
        ReportRun.GhiKiemChung($"HoaDons của order #{donId}: {hd?.TrangThai ?? "chưa lập"}, đã thu {hd?.TongThu ?? 0:N0}đ");

        // Dọn: khách đưa đủ để đóng hóa đơn, trả bàn (dùng phím tắt F8).
        thuNgan.NhapTienKhachDua(canThu);
        DongHoaDonBangF8(thuNgan, donId);
    }

    // ===================== Hàm dùng chung =====================

    /// <summary>Tên và số điện thoại khách kiểm thử, khác nhau mỗi lần chạy.</summary>
    private static (string Ten, string Sdt) KhachKiemThu(string ma)
    {
        var luc = DateTime.Now;
        return ($"[KT] Khách {ma} {luc:HHmmss}", "09" + luc.ToString("ddHHmmss"));
    }

    /// <summary>Đăng xuất phiên cũ (xóa cookie) rồi đăng nhập bằng tài khoản của vai trò.</summary>
    private TaiKhoan DangNhapVaiTro(string vaiTro)
    {
        var tk = DuLieuTest.TaiKhoanCua(vaiTro);
        var trang = new DangNhapPage(driver);
        trang.XoaPhienDangNhap();
        trang.DangNhapThanhCong(tk.TenDangNhap, tk.MatKhau);
        Buoc($"Đăng nhập '{tk.TenDangNhap}' ({vaiTro})");
        return tk;
    }

    private static DatChoSql DocDatCho(string sdt) =>
        CoSoDuLieu.DocDatChoTheoSdt(sdt) ?? throw new AssertionException($"SQL: không thấy phiếu đặt chỗ của SĐT {sdt}.");

    /// <summary>Khách đặt bàn trên website (chưa đăng nhập) và kiểm tra thông báo, phiếu trong SQL.</summary>
    private DatChoSql KhachDatBan(string tenKhach, string sdt, DateTime gioDen, string buoc)
    {
        XoaPhien();
        var khach = new KhachDatChoPage(driver).Mo();
        var truoc = khach.DuongDanHienTai();
        Buoc($"{buoc}: Khách đặt bàn trên website: {tenKhach}, {sdt}, 2 người, {gioDen:HH:mm dd/MM}");
        khach.DatBan(tenKhach, EmailKiemThu, sdt, gioDen, 2, "[KT] Kiểm thử tự động W00");
        var thongBao = khach.ThongBaoMayChu();
        ChupBuoc($"{buoc}: Khách gửi yêu cầu đặt bàn");
        KiemTra.ThongBaoVaHanhDong("Đã nhận yêu cầu đặt bàn. Lễ tân sẽ liên hệ xác nhận trong thời gian sớm nhất.", HanhDong.OLai(truoc),
            thongBao, HanhDong.TuDuongDan(truoc, khach.DuongDanHienTai()));
        var dat = DocDatCho(sdt);
        Assert.Multiple(() =>
        {
            Assert.That(dat.TrangThai, Is.EqualTo("Chờ xếp bàn"), "SQL: phiếu mới phải ở trạng thái Chờ xếp bàn.");
            Assert.That(dat.NguonDat, Is.EqualTo("Web"), "SQL: phiếu đặt từ website phải có nguồn Web.");
        });
        ReportRun.GhiKiemChung($"DatChos #{dat.Id}: {dat.TrangThai}, nguồn {dat.NguonDat}, khách {dat.TenKhach}, giờ đến {dat.GioDen:HH:mm dd/MM}");
        return dat;
    }

    private void XoaPhien() => new DangNhapPage(driver).XoaPhienDangNhap();

    /// <summary>Đăng nhập Thu ngân; nếu tài khoản chưa có ca đang mở thì mở ca (kiểm tra thông báo).</summary>
    private ThuNganPage ThuNganCoCa(string vaiTro, string buoc)
    {
        var tk = DangNhapVaiTro(vaiTro);
        var thuNgan = new ThuNganPage(driver);
        if (CoSoDuLieu.CoCaDangMo(tk.TenDangNhap)) return thuNgan;
        thuNgan.MoCaLamViec();
        var truoc = thuNgan.DuongDanHienTai();
        Buoc($"{buoc}: '{tk.TenDangNhap}' chưa có ca, bấm MỞ CA");
        thuNgan.MoCa();
        KiemTra.ThongBaoVaHanhDong("Đã mở ca làm việc.", HanhDong.OLai(truoc),
            thuNgan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai()));
        Assert.That(CoSoDuLieu.CoCaDangMo(tk.TenDangNhap), Is.True, "SQL: mở ca nhưng CaLamViecs không có ca đang mở.");
        return thuNgan;
    }

    /// <summary>Phục vụ lập order 1 món (Cất, chưa gửi bếp) rồi yêu cầu thanh toán; trả về mã order.</summary>
    private int TaoOrderChoThanhToan(string buoc)
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien();
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"{buoc}: Phục vụ lập order {tenBan}, món {tenMon}, bấm Cất. Hỏi: \"{order.BamCat()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        Buoc($"{buoc}: Phục vụ yêu cầu thanh toán order #{donId}. Hỏi: \"{order.BamYeuCauThanhToan()}\"");
        order.DongYVaChoTaiTrang();
        Assert.That(CoSoDuLieu.DocDonHang(donId)!.TrangThai, Is.EqualTo("Chờ thanh toán"), $"{buoc}: order chưa Chờ thanh toán.");
        return donId;
    }

    /// <summary>Dọn dữ liệu: Thu ngân thu đủ tiền để đóng order (trả bàn). Lỗi khi dọn chỉ ghi nhật ký.</summary>
    private void ThuTienDonDep(int donId)
    {
        try
        {
            var thuNgan = ThuNganCoCa("ThuNgan", "Dọn dữ liệu");
            thuNgan.MoTinhTien(donId);
            if (thuNgan.BamThuTien().Length > 0) return;
            thuNgan.NhapTienKhachDua(thuNgan.SoCanThu());
            DongHoaDonBangF8(thuNgan, donId);
        }
        catch (Exception ex)
        {
            Log.Info($"[CANH BAO] Không dọn được order #{donId}: {ex.Message}");
        }
    }

    /// <summary>Dọn dữ liệu: nhấn F8 trong popup Thu tiền để đóng hóa đơn (trả bàn).</summary>
    private static void DongHoaDonBangF8(ThuNganPage thuNgan, int donId)
    {
        var hoi = thuNgan.NhanF8();
        if (hoi is null) { Log.Info($"[CANH BAO] Dọn dữ liệu: nhấn F8 không có hộp xác nhận, order #{donId} chưa đóng."); return; }
        Buoc($"Dọn dữ liệu: nhấn F8 thu đủ tiền order #{donId}. Hỏi: \"{hoi}\"");
        thuNgan.DongYVaChoTaiTrang();
    }

    /// <summary>Dọn dữ liệu: Bếp báo còn món đã báo hết trong ca test. Lỗi khi dọn chỉ ghi nhật ký.</summary>
    private void TraLaiMon(int monId, string tenMon)
    {
        try
        {
            if (!CoSoDuLieu.MonDangHet(monId)) return;
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            Buoc($"Dọn dữ liệu: Bếp báo còn món {tenMon}. Hỏi: \"{bep.BamBaoHetHoacCon(monId, false)}\"");
            bep.DongYVaChoTaiTrang();
        }
        catch (Exception ex)
        {
            Log.Info($"[CANH BAO] Không báo còn được món #{monId} {tenMon}: {ex.Message}");
        }
    }
}
