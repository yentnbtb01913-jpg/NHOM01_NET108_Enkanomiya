using KiemThuEnkanomiya.Core;
using KiemThuEnkanomiya.Data;
using KiemThuEnkanomiya.Pages;
using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Tests;

/// <summary>
/// W13 – Thu ngân mở / đóng ca (UC12). Bản rút gọn: luồng Thuận + N2.
/// N1 (mở ca khi đã có ca mở): màn hình ẩn form MỞ CA khi đang có ca, kiểm thử thủ công. N3 (thu tiền khi chưa mở ca) đã có ở W00-N4.
/// [NonParallelizable]: ca này đóng ca của tài khoản Thu ngân, không cho ca thu tiền nào khác chạy cùng lúc.
/// Các ca thu tiền sau đó tự mở lại ca khi cần (BaseTest.ThuNganCoCa).
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Workflow")]
public class W13Tests : BaseTest
{
    private const decimal TienDauCa = 500_000m;

    [Test]
    [Workflow("W13", "W13-T", "UC12")]
    [Description("Thu ngân mở ca với 500.000đ quỹ đầu ca, cuối ca kiểm đếm 1 tờ 500.000đ rồi đóng ca: có biên bản bàn giao.")]
    public void W13_T_MoCa_DongCa()
    {
        var tk = DangNhapVaiTro("ThuNgan");
        var thuNgan = new ThuNganPage(driver).MoCaLamViec();
        DongCaNeuDangMo(thuNgan);

        // Bước 1: mở ca
        var truoc = thuNgan.DuongDanHienTai();
        Buoc($"Bước 1: Thu ngân nhập tiền quỹ đầu ca {TienDauCa.ToString("N0", SoKhongDau)}đ, bấm MỞ CA");
        thuNgan.MoCa(TienDauCa);
        ChupBuoc("Bước 1: Đã mở ca");
        KiemTra.ThongBaoVaHanhDong("Đã mở ca làm việc.", HanhDong.OLai(truoc),
            thuNgan.ThongBaoMayChu(), HanhDong.TuDuongDan(truoc, thuNgan.DuongDanHienTai()));
        var ca = CoSoDuLieu.CaMoiNhat(tk.TenDangNhap)!;
        Assert.Multiple(() =>
        {
            Assert.That(ca.DongLuc, Is.Null, "SQL: ca vừa mở phải chưa có giờ đóng.");
            Assert.That(ca.TienDauCa, Is.EqualTo(TienDauCa), "SQL: tiền đầu ca không đúng số đã nhập.");
        });
        ReportRun.GhiKiemChung($"CaLamViecs #{ca.Id}: mở lúc {ca.MoLuc:HH:mm}, tiền đầu ca {ca.TienDauCa:N0}đ");

        // Bước 2: kiểm đếm, đóng ca
        Buoc($"Bước 2: Kiểm đếm 1 tờ 500.000đ, bấm Đóng ca & lập biên bản. Hỏi: \"{thuNgan.DongCa(new Dictionary<int, int> { [500000] = 1 })}\"");
        thuNgan.DongYVaChoTaiTrang();
        ChupBuoc("Bước 2: Biên bản bàn giao ca");
        KiemTra.ThongBaoVaHanhDong("Đã kiểm đếm và đóng ca.", HanhDong.ChuyenToi("/ThuNgan/BienBan"),
            thuNgan.ThongBaoMayChu(), HanhDong.ChuyenToi(TrangBienBan(thuNgan.DuongDanHienTai())));
        var daDong = CoSoDuLieu.CaMoiNhat(tk.TenDangNhap)!;
        Assert.Multiple(() =>
        {
            Assert.That(daDong.Id, Is.EqualTo(ca.Id), "SQL: ca vừa đóng phải là ca vừa mở.");
            Assert.That(daDong.DongLuc, Is.Not.Null, "SQL: ca chưa có giờ đóng.");
            Assert.That(daDong.TienThucDem, Is.EqualTo(500_000m), "SQL: tiền thực đếm phải là 500.000đ.");
        });
        ReportRun.GhiKiemChung($"CaLamViecs #{daDong.Id}: đóng lúc {daDong.DongLuc:HH:mm}, thực đếm {daDong.TienThucDem:N0}đ, " +
                               $"chênh lệch so với đầu ca {daDong.TienThucDem - daDong.TienDauCa:N0}đ");
    }

    [Test]
    [Workflow("W13", "W13-N2", "UC12")]
    [Description("Nhập tiền quỹ đầu ca âm: trình duyệt chặn gửi form (min = 0), không mở ca.")]
    public void W13_N2_TienDauCaAm()
    {
        var tk = DangNhapVaiTro("ThuNgan");
        var thuNgan = new ThuNganPage(driver).MoCaLamViec();
        DongCaNeuDangMo(thuNgan);

        Buoc("Thu ngân nhập tiền quỹ đầu ca -100.000đ, bấm MỞ CA");
        var nhac = thuNgan.MoCaVaDocNhacTrinhDuyet(-100_000m);
        Buoc($"Trình duyệt nhắc ở ô Tiền quỹ đầu ca: \"{nhac}\"");
        ChupBuoc("Trình duyệt chặn tiền đầu ca âm");
        const string chan = "Trình duyệt chặn (min = 0)";
        const string khongMo = "Không mở ca";
        KiemTra.ThongBaoVaHanhDong(chan, khongMo, nhac.Length > 0 ? chan : "Trình duyệt không nhắc",
            thuNgan.ChuaMoCa() && !thuNgan.DangCoCaMo() ? khongMo : "Đã mở ca");
        Assert.That(CoSoDuLieu.SoCaDangMo(tk.TenDangNhap), Is.EqualTo(0), "SQL: tiền đầu ca âm mà vẫn có ca được mở.");
        ReportRun.GhiKiemChung($"CaLamViecs: không có ca đang mở của '{tk.TenDangNhap}'");
    }

    /// <summary>Chuẩn bị: tài khoản đang có ca mở (do ca test khác mở) thì đóng ca đó trước.</summary>
    private void DongCaNeuDangMo(ThuNganPage thuNgan)
    {
        if (!thuNgan.DangCoCaMo()) return;
        Buoc($"Chuẩn bị: đang có ca mở, đóng ca trước. Hỏi: \"{thuNgan.DongCa(new Dictionary<int, int>())}\"");
        thuNgan.DongYVaChoTaiTrang();
        thuNgan.MoCaLamViec();
    }

    /// <summary>"/ThuNgan/BienBan/12" → "/ThuNgan/BienBan" để so với hành động mong đợi.</summary>
    private static string TrangBienBan(string duongDan)
    {
        var gon = HanhDong.DuongDanGon(duongDan);
        var i = gon.IndexOf("/ThuNgan/BienBan", StringComparison.OrdinalIgnoreCase);
        return i >= 0 ? "/ThuNgan/BienBan" : gon;
    }
}
