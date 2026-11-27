using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Dữ liệu sơ đồ nhà hàng dùng chung cho Quản lý, Lễ tân, Phục vụ và Thu ngân.
// Một bàn có 3 trạng thái màu: trống (xanh dương), đang phục vụ (xám), đã đặt trước (vàng).
// Quy tắc giữ bàn lấy từ quy định do Quản lý thiết lập (QuyDinhGiuBanUtil), không ghi cứng số phút:
//  - Đặt chỗ đã xếp bàn chiếm bàn từ giờ hẹn đến hết "thời gian dùng bàn"; khách mới cũng cần trọn
//    một lượt dùng bàn, nên hai lượt không được giao nhau.
//  - Khách trễ quá "thời gian giữ bàn tối đa" mà chưa nhận bàn thì bàn được nhả cho khách khác.
//  - Bàn đang phục vụ chỉ tính là bận nếu thời điểm xem nằm trong một lượt dùng bàn tính từ bây giờ.
public static class SoDoUtil
{
    // Kích thước mặt bằng chuẩn (px); tọa độ trong database lưu theo % của mặt bằng này.
    public const double RongMatBang = 1600;
    public const double CaoMatBang = 1000;

    // Một bàn trên sơ đồ; TrangThai là "trong", "dang-phuc-vu" hoặc "dat-truoc".
    public sealed record BanTrenSoDo(
        int Id, int SoBan, int Tang, int? KhuVucId, string KhuVuc, int SoCho,
        double X, double Y, string HinhDang, string TrangThai, string? GhiChu, int? DonId);

    // Kích thước mặt bàn (không tính ghế) theo hình dạng, đơn vị px trên mặt bằng chuẩn.
    public static (double Rong, double Cao) KichThuocBan(string hinhDang, int soCho) => hinhDang switch
    {
        "tron" => (soCho > 6 ? 96 : 80, soCho > 6 ? 96 : 80),
        "chu-nhat" => (Math.Max(128, 30 * Math.Ceiling(soCho / 2.0)), 64),
        _ => (soCho > 4 ? 104 : 88, 64)
    };

    // Chuẩn hóa hình dạng lưu trong database ("Vuong", "Tron", "ChuNhat"; dữ liệu cũ có thể có dấu).
    public static string MaHinhDang(string? hinhDang) => hinhDang switch
    {
        "Tron" or "Tròn" => "tron",
        "ChuNhat" or "Chữ nhật" => "chu-nhat",
        _ => "vuong"
    };

    // Lấy toàn bộ bàn kèm trạng thái tại thời điểm "luc" (mặc định là bây giờ).
    // boQuaDatChoId: bỏ qua chính phiếu đang sửa để bàn của phiếu đó không tự báo trùng.
    public static async Task<List<BanTrenSoDo>> LayTrangThaiAsync(NhaHangDbContext db, DateTime? luc, int? boQuaDatChoId)
    {
        var bayGio = DateTime.Now;
        var moc = luc ?? bayGio;
        var dsBan = await db.BanAns.AsNoTracking().OrderBy(x => x.Tang).ThenBy(x => x.KhuVuc).ThenBy(x => x.SoBan).ToListAsync();

        var boQuyDinh = await QuyDinhGiuBanUtil.TaiAsync(db);
        var quyDinhMoc = boQuyDinh.ApDung(moc);

        var dangPhucVu = new Dictionary<int, (int DonId, string Ma, int? GhepVoiBan)>();
        if ((moc - bayGio).TotalMinutes < boQuyDinh.ApDung(bayGio).PhutDungBan)
        {
            // Gồm cả bàn của order đã ghép (khi order chính còn mở); bấm vào bàn ghép thì mở order chính.
            var dsDon = await GhepOrderUtil.DonChiemBan(db).AsNoTracking()
                .Select(x => new { x.Id, x.Ma, BanAnId = x.BanAnId!.Value, x.GhepVaoDonId }).ToListAsync();
            var dsChinhId = dsDon.Where(x => x.GhepVaoDonId != null).Select(x => x.GhepVaoDonId!.Value).Distinct().ToList();
            var donChinh = dsChinhId.Count == 0 ? new Dictionary<int, DonHang>() : await db.DonHangs.AsNoTracking().Include(x => x.BanAn)
                .Where(x => dsChinhId.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
            foreach (var don in dsDon.OrderBy(x => x.GhepVaoDonId != null))
            {
                if (don.GhepVaoDonId is int chinhId && donChinh.TryGetValue(chinhId, out var chinh))
                    dangPhucVu.TryAdd(don.BanAnId, (chinh.Id, chinh.Ma, chinh.BanAn?.SoBan));
                else
                    dangPhucVu.TryAdd(don.BanAnId, (don.Id, don.Ma, null));
            }
        }

        // Lấy rộng theo thời gian dùng bàn dài nhất, sau đó lọc chính xác theo quy định của từng phiếu.
        var bien = boQuyDinh.PhutDungBanLonNhat;
        var tu = moc.AddMinutes(-bien);
        var den = moc.AddMinutes(bien);
        var dsDat = (await db.DatChos.AsNoTracking().Include(x => x.KhachHang)
            .Where(x => x.BanAnId != null && x.TrangThai == "Đã xếp bàn" && x.GioDen > tu && x.GioDen < den
                        && (boQuaDatChoId == null || x.Id != boQuaDatChoId))
            .OrderBy(x => x.GioDen).ToListAsync())
            .Where(d =>
            {
                var qd = boQuyDinh.ApDung(d.GioDen);
                // Khách trễ quá thời gian giữ tối đa mà chưa nhận bàn: bàn đã được nhả.
                if (bayGio > d.GioDen.AddMinutes(qd.PhutGiuToiDa)) return false;
                return moc < d.GioDen.AddMinutes(qd.PhutDungBan) && d.GioDen < moc.AddMinutes(quyDinhMoc.PhutDungBan);
            }).ToList();

        return dsBan.Select(ban =>
        {
            var x = ban.ToaDoX > 0 ? ban.ToaDoX : 4 + (ban.Id * 13 % 80);
            var y = ban.ToaDoY > 0 ? ban.ToaDoY : 6 + (ban.Id * 17 % 76);
            var hinh = MaHinhDang(ban.HinhDang);
            var khu = string.IsNullOrWhiteSpace(ban.KhuVuc) ? "Chưa phân khu" : ban.KhuVuc;
            if (dangPhucVu.TryGetValue(ban.Id, out var don))
                return new BanTrenSoDo(ban.Id, ban.SoBan, ban.Tang, ban.KhuVucId, khu, ban.SoCho, x, y, hinh,
                    "dang-phuc-vu", don.GhepVoiBan is int banChinh
                        ? $"Đang phục vụ · ghép với Bàn {banChinh} · Order {don.Ma}"
                        : $"Đang phục vụ · Order {don.Ma}", don.DonId);
            var dat = dsDat.FirstOrDefault(d => d.BanAnId == ban.Id);
            if (dat != null)
                return new BanTrenSoDo(ban.Id, ban.SoBan, ban.Tang, ban.KhuVucId, khu, ban.SoCho, x, y, hinh, "dat-truoc",
                    $"Đã đặt trước: {dat.KhachHang?.Ten} · {dat.SoNguoi} người · đến {dat.GioDen:HH:mm} · không nhận khách khác từ {dat.GioDen.AddMinutes(-quyDinhMoc.PhutDungBan):HH:mm} · giữ tối đa đến {dat.GioDen.AddMinutes(boQuyDinh.ApDung(dat.GioDen).PhutGiuToiDa):HH:mm}", null);
            return new BanTrenSoDo(ban.Id, ban.SoBan, ban.Tang, ban.KhuVucId, khu, ban.SoCho, x, y, hinh, "trong", null, null);
        }).ToList();
    }

    // Kiểm tra bàn có bị giữ ở giờ đến mong muốn không. Trả về lý do nếu bận, null nếu dùng được.
    public static async Task<string?> KiemTraBanBanAsync(NhaHangDbContext db, int banId, DateTime gioDen, int? boQuaDatChoId)
    {
        var ban = (await LayTrangThaiAsync(db, gioDen, boQuaDatChoId)).FirstOrDefault(x => x.Id == banId);
        if (ban == null) return "Không tìm thấy bàn.";
        return ban.TrangThai switch
        {
            "dang-phuc-vu" => $"Bàn {ban.SoBan} đang có khách phục vụ, chưa thể giữ cho giờ {gioDen:HH:mm}.",
            "dat-truoc" => $"Bàn {ban.SoBan} {ban.GhiChu}.",
            _ => null
        };
    }

    // Bàn có nằm trọn trong một phòng của khu vực không. Khu chưa vẽ phòng thì luôn hợp lệ.
    public static bool BanNamTrongPhong(double x, double y, string hinhDang, int soCho, IEnumerable<VatTheSoDo> dsPhong)
    {
        var phong = dsPhong.Where(p => p.Loai == "Phong").ToList();
        if (phong.Count == 0) return true;
        var (rong, cao) = KichThuocBan(hinhDang, soCho);
        // Ghế nhô ra ngoài mặt bàn khoảng 14px mỗi phía.
        var rongPhanTram = (rong + 28) / RongMatBang * 100;
        var caoPhanTram = (cao + 28) / CaoMatBang * 100;
        var trai = x - 14 / RongMatBang * 100;
        var tren = y - 14 / CaoMatBang * 100;
        const double saiSo = 0.3;
        return phong.Any(p => trai >= p.X - saiSo && tren >= p.Y - saiSo
                              && trai + rongPhanTram <= p.X + p.Rong + saiSo && tren + caoPhanTram <= p.Y + p.Cao + saiSo);
    }
}
