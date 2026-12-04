using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Thiết lập hệ thống › Mục thu/chi: danh mục phân loại khoản thu/chi cho phiếu quỹ và báo cáo.
public static class MucThuChiUtil
{
    public const string MaChiKhac = "CK";
    public const string MaThuKhac = "TK";
    // Mục 2 – Mua hàng: mục chi hệ thống cho phiếu chi tự sinh khi nhập hàng thanh toán ngay.
    public const string MaChiMuaHang = "CMH";

    // Danh mục mặc định theo CUKCUK (mã, tên, loại, diễn giải).
    public static readonly (string Ma, string Ten, string Loai, string DienGiai)[] MacDinh =
    [
        (MaChiKhac, "Chi khác", MucThuChi.Chi, "Khoản chi không thuộc các mục khác"),
        ("CMDV.TD", "Tiền điện", MucThuChi.Chi, "Chi mua dịch vụ: tiền điện"),
        ("CMDV.TDT", "Tiền điện thoại", MucThuChi.Chi, "Chi mua dịch vụ: tiền điện thoại"),
        ("CMDV.TI", "Tiền internet", MucThuChi.Chi, "Chi mua dịch vụ: tiền internet"),
        ("CMDV.TN", "Tiền nước", MucThuChi.Chi, "Chi mua dịch vụ: tiền nước"),
        ("CMDV.TTCH", "Tiền thuê cửa hàng", MucThuChi.Chi, "Chi mua dịch vụ: thuê mặt bằng, cửa hàng"),
        ("CMSTS.CCDC", "Công cụ dụng cụ", MucThuChi.Chi, "Chi mua sắm tài sản: công cụ dụng cụ"),
        ("CMSTS.TSCD", "Tài sản cố định", MucThuChi.Chi, "Chi mua sắm tài sản: tài sản cố định"),
        (MaThuKhac, "Thu khác", MucThuChi.Thu, "Khoản thu không thuộc các mục khác"),
    ];

    // Lần chạy đầu (bảng trống) tạo danh mục mặc định. Đã có dữ liệu thì không đụng tới.
    public static async Task NapSanAsync(NhaHangDbContext db)
    {
        if (await db.MucThuChis.AnyAsync()) return;
        foreach (var (ma, ten, loai, dg) in MacDinh)
            db.MucThuChis.Add(new MucThuChi { Ma = ma, Ten = ten, Loai = loai, DienGiai = dg });
        await db.SaveChangesAsync();
    }

    // Mục chi hệ thống (Chi mua hàng) phải luôn có: thêm nếu thiếu, không đụng các mục khác. Trả về Id.
    public static async Task<int> DamBaoChiMuaHangAsync(NhaHangDbContext db)
    {
        await NapSanAsync(db);
        var m = await db.MucThuChis.FirstOrDefaultAsync(x => x.Ma == MaChiMuaHang);
        if (m == null)
        {
            m = new MucThuChi { Ma = MaChiMuaHang, Ten = "Chi mua hàng", Loai = MucThuChi.Chi, DienGiai = "Chi tiền mua nguyên vật liệu, hàng hóa (phiếu nhập hàng thanh toán ngay)" };
            db.MucThuChis.Add(m);
            await db.SaveChangesAsync();
        }
        return m.Id;
    }

    // Mã: chữ không dấu viết hoa, chữ số và . _ - (tối đa 30 ký tự).
    public static bool MaHopLe(string ma) => System.Text.RegularExpressions.Regex.IsMatch(ma, @"^[A-Z0-9._-]{1,30}$");

    // Mục đã được dùng trên phiếu quỹ (theo mã danh mục hoặc theo tên ở phiếu cũ) thì không xóa được.
    public static Task<bool> DaDungAsync(NhaHangDbContext db, MucThuChi m) =>
        db.ChiTietGiaoDichQuys.AnyAsync(x => x.MucThuChiId == m.Id || x.MucThuChi == m.Ten);
}
