using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W11 – Bếp chế biến, báo hết / báo còn món (UC10). Bản rút gọn: luồng Thuận + N1 + N3. N2 (Phục vụ gọi món đang báo hết) đã có ở W00-N2.
/// [NonParallelizable]: ca này báo hết / báo còn món, không cho ca khác chạy cùng lúc để không đổi thực đơn của ca đó.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Workflow")]
public class W11Tests : BaseTest
{
    [Test]
    [Workflow("W11", "W11-T", "UC10")]
    [Description("Bếp bấm Xong món 2 phần: báo đã xong, món Đã xong. Bếp báo hết rồi báo còn một món: cờ hết món bật rồi tắt.")]
    public void W11_T_BepXongMon_BaoHetBaoCon()
    {
        var donId = TaoOrderGuiBep(2, out var dong);
        int? monHet = null; var tenMonHet = "";
        try
        {
            // Bước 1–2: Bếp thấy món, bấm Xong
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            var truoc = bep.DuongDanHienTai();
            Buoc($"Bước 2: Bếp bấm Xong món {dong.Ten} ({dong.SoLuong} phần). Hỏi: \"{bep.BamXongDongMon(donId, dong.Id)}\"");
            bep.DongYVaChoTaiTrang();
            ChupBuoc("Bước 2: Bếp đã làm xong món");
            KiemTra.ThongBaoVaHanhDong("Đã xong 2 phần. Chạy bàn đã nhận thông báo mang món ra.", HanhDong.OLai(truoc),
                bep.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, bep.DuongDanHienTai()));
            var sau = CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id);
            Assert.That(sau.TrangThai, Is.EqualTo("Đã xong"), "SQL: món chưa chuyển sang Đã xong.");
            ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: {sau.TrangThai}");

            // Bước 3: báo hết rồi báo còn
            var (monId, tenMon) = CoSoDuLieu.MonDangBanCuoi()
                                  ?? throw new InconclusiveException("Database kiểm thử không còn món nào đang bán.");
            monHet = monId; tenMonHet = tenMon;
            Buoc($"Bước 3: Bếp báo hết món {tenMon}. Hỏi: \"{bep.BamBaoHetHoacCon(monId, true)}\"");
            bep.DongYVaChoTaiTrang();
            KiemTra.ThongBaoVaHanhDong("Đã báo hết món.", HanhDong.OLai(truoc),
                bep.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, bep.DuongDanHienTai()));
            Assert.That(CoSoDuLieu.MonDangHet(monId), Is.True, "SQL: cờ hết món chưa bật.");

            Buoc($"Bước 3: Bếp báo còn món {tenMon}. Hỏi: \"{bep.BamBaoHetHoacCon(monId, false)}\"");
            bep.DongYVaChoTaiTrang();
            ChupBuoc("Bước 3: Món đã bán lại");
            KiemTra.ThongBaoVaHanhDong("Đã báo còn món.", HanhDong.OLai(truoc),
                bep.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, bep.DuongDanHienTai()));
            Assert.That(CoSoDuLieu.MonDangHet(monId), Is.False, "SQL: cờ hết món chưa tắt.");
            ReportRun.GhiKiemChung($"MonAns #{monId} ({tenMon}): HetMon bật rồi tắt");
        }
        finally
        {
            if (monHet is int id) TraLaiMon(id, tenMonHet);
            DongOrderDonDep(donId);
        }
    }

    [Test]
    [Workflow("W11", "W11-N1", "UC10")]
    [Description("Bếp bấm Xong một món mà máy Bếp khác đã làm xong trước: hệ thống báo món đã được xử lý, không đổi gì.")]
    public void W11_N1_XongMonDaXuLyOMayKhac()
    {
        var donId = TaoOrderGuiBep(1, out var dong);
        try
        {
            DangNhapVaiTro("Bep");
            var bep = new BepPage(driver).Mo();
            var truoc = bep.DuongDanHienTai();
            Buoc($"Bếp bấm Xong món {dong.Ten}. Hỏi: \"{bep.BamXongDongMon(donId, dong.Id)}\"");
            // Trong lúc hộp xác nhận đang mở, một máy Bếp khác đã bấm Xong món này.
            CoSoDuLieu.DanhDauDongMonDaXong(dong.Id);
            Buoc("Máy Bếp khác đã bấm Xong món này trước (giả lập bằng SQL), bây giờ mới bấm Đồng ý");
            bep.DongYVaChoTaiTrang();
            ChupBuoc("Hệ thống báo món đã được xử lý");
            var thongBao = bep.ThongBaoMayChu();
            var ds = CoSoDuLieu.DocDongMon(donId);
            // "Không đổi": vẫn ở màn hình Bếp, order vẫn đúng 1 dòng món Đã xong (do máy kia làm), không sinh thêm gì.
            var khongDoi = HanhDong.DuongDanGon(bep.DuongDanHienTai()) == HanhDong.DuongDanGon(truoc)
                           && ds.Count == 1 && ds[0].TrangThai == "Đã xong";
            KiemTra.ThongBaoVaHanhDong("Món đã được xử lý hoặc không còn chờ chế biến.", "Không đổi",
                thongBao, khongDoi ? "Không đổi" : $"Có thay đổi: {HanhDong.TuDuongDan(truoc, bep.DuongDanHienTai())}, {ds.Count} dòng món");
            Assert.That(ds.Select(x => (x.Id, x.TrangThai)), Is.EqualTo(new[] { (dong.Id, "Đã xong") }),
                "SQL: order phải vẫn 1 dòng món, trạng thái Đã xong do máy kia làm.");
            ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: vẫn 1 dòng, Đã xong");
        }
        finally
        {
            DongOrderDonDep(donId);
        }
    }

    [Test]
    [Workflow("W11", "W11-N3", "UC10")]
    [Description("Phục vụ hủy món vừa gửi Bếp: món rời hàng chờ trên màn hình Bếp.")]
    public void W11_N3_MonBiHuyRoiHangChoBep()
    {
        var donId = TaoOrderGuiBep(1, out var dong);
        DangNhapVaiTro("Bep");
        Assert.That(new BepPage(driver).CoDongMon(dong.Id), Is.True, "Chuẩn bị: món vừa gửi phải hiện trên màn hình Bếp.");
        Buoc($"Chuẩn bị: màn hình Bếp đang có món {dong.Ten}");

        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrder(donId);
        Buoc($"Phục vụ hủy món {dong.Ten}. Hỏi: \"{order.HuyMon(dong.Id, "Khách đổi món")}\"");
        order.DongYVaChoTaiTrang();

        DangNhapVaiTro("Bep");
        var bep = new BepPage(driver);
        var conTrenBep = bep.CoDongMon(dong.Id);
        ChupBuoc("Màn hình Bếp sau khi Phục vụ hủy món");
        const string roiBep = "Món rời hàng chờ Bếp";
        KiemTra.ThongBaoVaHanhDong("(không có)", roiBep,
            bep.ThongBaoMayChu() is { Length: > 0 } tb ? tb : "(không có)",
            conTrenBep ? "Món vẫn nằm trên màn hình Bếp" : roiBep);
        Assert.That(CoSoDuLieu.DocDongMon(donId).First(x => x.Id == dong.Id).TrangThai, Is.EqualTo("Đã hủy"), "SQL: món chưa Đã hủy.");
        ReportRun.GhiKiemChung($"ChiTietDons #{dong.Id}: Đã hủy, không còn trên màn hình Bếp");

        // Dọn: order không còn món, hủy cả order để trả bàn.
        DangNhapVaiTro("PhucVu");
        order = new PhucVuPage(driver).MoOrder(donId);
        Buoc($"Dọn dữ liệu: hủy order #{donId}. Hỏi: \"{order.HuyOrder(donId, "Khách không đến")}\"");
        order.DongYVaChoTaiTrang();
    }

    /// <summary>Phục vụ lập order 1 món (bấm <paramref name="soPhan"/> lần = số phần), Cất và gửi bếp; trả về mã order và dòng món.</summary>
    private int TaoOrderGuiBep(int soPhan, out DongMonSql dong)
    {
        DangNhapVaiTro("PhucVu");
        var order = new PhucVuPage(driver).MoOrderMoi();
        var tenMon = order.ChonMonDauTien(soPhan);
        var tenBan = order.ChonBanTrongDauTien(1);
        Buoc($"Chuẩn bị: Phục vụ lập order {tenBan}, {soPhan} × {tenMon}, Cất và gửi bếp. Hỏi: \"{order.BamCatVaGuiBep()}\"");
        order.XacNhan();
        var donId = order.DonIdHienTai();
        dong = CoSoDuLieu.DocDongMon(donId).First();
        return donId;
    }
}
