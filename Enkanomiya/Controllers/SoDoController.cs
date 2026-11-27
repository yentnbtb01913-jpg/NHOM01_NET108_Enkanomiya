using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.Controllers;

// Một hệ thống sơ đồ duy nhất cho Quản lý, Lễ tân, Phục vụ, Thu ngân.
// Ai cũng xem được trạng thái bàn. Quản lý chỉnh sơ đồ dạng BẢN NHÁP trên màn hình
// (thêm/sửa/xóa khu vực, bàn, phòng, cửa, kéo thả bao nhiêu lần cũng được),
// rồi bấm "Lưu sơ đồ" một lần: toàn bộ thay đổi được kiểm tra và lưu trong một giao dịch.
[Authorize(Roles = "LeTan,PhucVu,ThuNgan,QuanLy")]
public class SoDoController(NhaHangDbContext db) : CoSoController
{
    private static readonly JsonSerializerOptions DocJson = new() { PropertyNameCaseInsensitive = true };
    private static readonly string[] LoaiVatThe = ["Phong", "CuaVao", "CuaThoat"];
    private static readonly string[] HinhDangHopLe = ["Vuong", "Tron", "ChuNhat"];

    // Dữ liệu sơ đồ: khu vực, bàn kèm trạng thái, phòng và cửa.
    // luc: thời điểm cần xem (Lễ tân chọn bàn theo giờ khách đến); bỏ trống là hiện tại.
    [HttpGet]
    public async Task<IActionResult> TrangThai(DateTime? luc, int? boQuaDatChoId)
    {
        var dsBan = await SoDoUtil.LayTrangThaiAsync(db, luc, boQuaDatChoId);
        var quyDinh = (await QuyDinhGiuBanUtil.TaiAsync(db)).ApDung(luc ?? DateTime.Now);
        var dsKhu = await db.KhuVucNhaHangs.AsNoTracking().OrderBy(x => x.Tang).ThenBy(x => x.Ten).ToListAsync();
        var dsVatThe = await db.VatTheSoDos.AsNoTracking().ToListAsync();
        var cauHinh = await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        var duocSua = User.IsInRole("QuanLy");
        // Bàn đã có Order hoặc đặt chỗ thì không xóa được (giữ lịch sử); báo trước cho Quản lý.
        var banCoLichSu = new HashSet<int>();
        if (duocSua)
        {
            banCoLichSu.UnionWith(await db.DonHangs.Where(x => x.BanAnId != null).Select(x => x.BanAnId!.Value).Distinct().ToListAsync());
            banCoLichSu.UnionWith(await db.DatChos.Where(x => x.BanAnId != null).Select(x => x.BanAnId!.Value).Distinct().ToListAsync());
        }
        return Json(new
        {
            luc = (luc ?? DateTime.Now).ToString("HH:mm dd/MM/yyyy"),
            phutGiuBan = quyDinh.PhutDungBan,
            quyDinh = new { ten = quyDinh.Ten, phutDungBan = quyDinh.PhutDungBan, phutChoBao = quyDinh.PhutChoBao, phutGiuToiDa = quyDinh.PhutGiuToiDa },
            rongMatBang = SoDoUtil.RongMatBang,
            caoMatBang = SoDoUtil.CaoMatBang,
            duocSua,
            nhaHang = cauHinh?.Ten ?? "Nhà hàng Enkanomiya",
            dienThoai = cauHinh?.DienThoai ?? "",
            khu = dsKhu.Select(k => new { id = k.Id, ten = k.Ten, tang = k.Tang }),
            ban = dsBan.Select(x => new
            {
                id = x.Id, soBan = x.SoBan, tang = x.Tang, khuVucId = x.KhuVucId ?? dsKhu.FirstOrDefault(k => k.Ten == x.KhuVuc)?.Id,
                khuVuc = x.KhuVuc, soCho = x.SoCho, x = x.X, y = x.Y, hinhDang = x.HinhDang,
                trangThai = x.TrangThai, ghiChu = x.GhiChu, donId = x.DonId, coLichSu = banCoLichSu.Contains(x.Id)
            }),
            vatThe = dsVatThe.Select(v => new { id = v.Id, khuVucId = v.KhuVucId, loai = v.Loai, ten = v.Ten, x = v.X, y = v.Y, rong = v.Rong, cao = v.Cao, xoay = v.Xoay })
        });
    }

    // ===================== CHỈ QUẢN LÝ: LƯU BẢN NHÁP =====================
    // Nhận toàn bộ thay đổi của bản nháp. Đối tượng mới mang mã tạm (số âm); bàn/vật thể
    // thuộc khu vực mới tham chiếu mã tạm của khu đó. Lỗi ở bất kỳ đâu thì không lưu gì cả.
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "QuanLy")]
    public async Task<IActionResult> LuuBoCuc(string duLieu)
    {
        BanNhapGui? nhap;
        try { nhap = JsonSerializer.Deserialize<BanNhapGui>(duLieu ?? "", DocJson); }
        catch (JsonException) { return Loi("Dữ liệu sơ đồ không hợp lệ."); }
        if (nhap == null) return Loi("Không có thay đổi để lưu.");
        bool TrongMatBang(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0 && v <= 100;

        await using var giaoDich = await db.Database.BeginTransactionAsync();

        // ----- 1. Khu vực: xóa, sửa, thêm (ánh xạ mã tạm -> mã thật) -----
        var maKhu = new Dictionary<int, KhuVucNhaHang>();
        foreach (var k in await db.KhuVucNhaHangs.ToListAsync()) maKhu[k.Id] = k;
        foreach (var g in nhap.Khu.Concat(nhap.KhuMoi))
        {
            g.Ten = KiemTraUtil.ChuanHoa(g.Ten, 30);
            if (g.Ten.Length == 0 || g.Tang is < 1 or > 50) return Loi("Tên khu vực bắt buộc, tầng từ 1 đến 50.");
        }
        foreach (var g in nhap.Khu)
        {
            if (!maKhu.TryGetValue(g.Id, out var khu)) return Loi("Có khu vực không còn tồn tại. Hãy bấm Hoàn tác để tải lại.");
            var tenCu = khu.Ten;
            khu.Ten = g.Ten; khu.Tang = g.Tang;
            foreach (var ban in await db.BanAns.Where(x => x.KhuVucId == g.Id || (x.KhuVucId == null && x.KhuVuc == tenCu)).ToListAsync())
            {
                ban.KhuVuc = g.Ten; ban.Tang = g.Tang; ban.KhuVucId = g.Id;
            }
        }
        foreach (var g in nhap.KhuMoi)
        {
            var khu = new KhuVucNhaHang { Ten = g.Ten, Tang = g.Tang };
            db.KhuVucNhaHangs.Add(khu);
            maKhu[g.Id] = khu;
        }
        var tenKhuConLai = maKhu.Where(x => !nhap.KhuXoa.Contains(x.Key)).Select(x => x.Value.Ten).ToList();
        var tenTrung = tenKhuConLai.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(x => x.Count() > 1);
        if (tenTrung != null) return Loi($"Tên khu vực \"{tenTrung.Key}\" bị trùng.");
        await db.SaveChangesAsync();
        int? MaThatKhu(int? id) => id != null && maKhu.TryGetValue(id.Value, out var k) ? k.Id : null;

        // ----- 2. Bàn: xóa, sửa, thêm -----
        var dsBanXoa = await db.BanAns.Where(x => nhap.BanXoa.Contains(x.Id)).ToListAsync();
        foreach (var ban in dsBanXoa)
        {
            if (await db.DonHangs.AnyAsync(x => x.BanAnId == ban.Id) || await db.DatChos.AnyAsync(x => x.BanAnId == ban.Id))
                return Loi($"Bàn {ban.SoBan} đã có Order hoặc đặt chỗ nên không xóa được (để giữ lịch sử).");
            db.BanAns.Remove(ban);
        }
        var dsBanThayDoi = new List<BanAn>();
        var maBanSua = nhap.Ban.Select(x => x.Id).ToList();
        var dsBanSua = await db.BanAns.Where(x => maBanSua.Contains(x.Id)).ToListAsync();
        foreach (var g in nhap.Ban.Concat(nhap.BanMoi))
        {
            var laMoi = g.Id < 0;
            var ban = laMoi ? new BanAn() : dsBanSua.FirstOrDefault(x => x.Id == g.Id);
            if (ban == null) return Loi("Có bàn không còn tồn tại. Hãy bấm Hoàn tác để tải lại.");
            if (g.SoBan is < 1 or > 9999 || g.SoCho is < 1 or > 30 || !HinhDangHopLe.Contains(g.HinhDang))
                return Loi($"Bàn {g.SoBan}: số bàn 1–9999, số chỗ 1–30, hình dạng Vuông/Tròn/Chữ nhật.");
            var maKhuThat = MaThatKhu(g.KhuVucId);
            if (maKhuThat == null || nhap.KhuXoa.Contains(g.KhuVucId ?? 0)) return Loi($"Bàn {g.SoBan} chưa thuộc khu vực hợp lệ.");
            if (!TrongMatBang(g.X) || !TrongMatBang(g.Y) || g.X > 97 || g.Y > 96) return Loi($"Bàn {g.SoBan} nằm ngoài mặt bằng.");
            var khu = maKhu[g.KhuVucId!.Value];
            ban.SoBan = g.SoBan; ban.SoCho = g.SoCho; ban.HinhDang = g.HinhDang;
            ban.KhuVucId = maKhuThat; ban.KhuVuc = khu.Ten; ban.Tang = khu.Tang;
            ban.ToaDoX = g.X; ban.ToaDoY = g.Y;
            if (laMoi) db.BanAns.Add(ban);
            dsBanThayDoi.Add(ban);
        }

        // ----- 3. Phòng, cửa: xóa, sửa, thêm -----
        db.VatTheSoDos.RemoveRange(await db.VatTheSoDos.Where(x => nhap.VatTheXoa.Contains(x.Id)).ToListAsync());
        var maVatSua = nhap.VatThe.Select(x => x.Id).ToList();
        var dsVatSua = await db.VatTheSoDos.Where(x => maVatSua.Contains(x.Id)).ToListAsync();
        foreach (var g in nhap.VatThe.Concat(nhap.VatTheMoi))
        {
            var laMoi = g.Id < 0;
            var vat = laMoi ? new VatTheSoDo() : dsVatSua.FirstOrDefault(x => x.Id == g.Id);
            if (vat == null) return Loi("Có phòng hoặc cửa không còn tồn tại. Hãy bấm Hoàn tác để tải lại.");
            if (!LoaiVatThe.Contains(g.Loai) || g.Xoay is not (0 or 90 or 180 or 270)) return Loi("Loại vật thể hoặc góc xoay không hợp lệ.");
            var tenLoai = TenLoai(g.Loai);
            if (!TrongMatBang(g.X) || !TrongMatBang(g.Y) || g.Rong <= 0 || g.Cao <= 0 || g.X + g.Rong > 100.5 || g.Y + g.Cao > 100.5)
                return Loi($"Có {tenLoai} nằm ngoài mặt bằng.");
            if (g.Loai == "Phong" && (g.Rong < 8 || g.Cao < 10)) return Loi("Phòng quá nhỏ, tối thiểu đủ chứa một bàn.");
            var maKhuThat = MaThatKhu(g.KhuVucId);
            if (maKhuThat == null || nhap.KhuXoa.Contains(g.KhuVucId ?? 0)) return Loi($"Có {tenLoai} chưa thuộc khu vực hợp lệ.");
            vat.KhuVucId = maKhuThat.Value; vat.Loai = g.Loai; vat.Xoay = g.Xoay;
            vat.Ten = string.IsNullOrWhiteSpace(g.Ten) ? null : KiemTraUtil.ChuanHoa(g.Ten, 50);
            vat.X = g.X; vat.Y = g.Y; vat.Rong = g.Rong; vat.Cao = g.Cao;
            if (laMoi) db.VatTheSoDos.Add(vat);
        }
        await db.SaveChangesAsync();

        // ----- 4. Kiểm tra sau cùng trên dữ liệu đã gộp -----
        // Số bàn không trùng trong cùng tầng.
        var trungSoBan = (await db.BanAns.Select(x => new { x.Tang, x.SoBan }).ToListAsync())
            .GroupBy(x => new { x.Tang, x.SoBan }).FirstOrDefault(x => x.Count() > 1);
        if (trungSoBan != null) return Loi($"Số bàn {trungSoBan.Key.SoBan} bị trùng ở tầng {trungSoBan.Key.Tang}.");
        // Bàn vừa thêm/sửa phải nằm trọn trong một phòng (nếu khu đã vẽ phòng).
        foreach (var ban in dsBanThayDoi)
        {
            var dsPhong = await db.VatTheSoDos.Where(x => x.KhuVucId == ban.KhuVucId && x.Loai == "Phong").ToListAsync();
            if (!SoDoUtil.BanNamTrongPhong(ban.ToaDoX, ban.ToaDoY, SoDoUtil.MaHinhDang(ban.HinhDang), ban.SoCho, dsPhong))
                return Loi($"Bàn {ban.SoBan} phải nằm trọn trong một phòng.");
        }
        // Xóa khu vực khi không còn bàn; phòng, cửa trong khu bị xóa theo.
        foreach (var id in nhap.KhuXoa.Where(x => x > 0))
        {
            if (!maKhu.TryGetValue(id, out var khu)) continue;
            if (await db.BanAns.AnyAsync(x => x.KhuVucId == id || (x.KhuVucId == null && x.KhuVuc == khu.Ten)))
                return Loi($"Khu vực \"{khu.Ten}\" còn bàn. Hãy chuyển hoặc xóa bàn trước.");
            db.VatTheSoDos.RemoveRange(await db.VatTheSoDos.Where(x => x.KhuVucId == id).ToListAsync());
            db.KhuVucNhaHangs.Remove(khu);
        }

        var soThayDoi = nhap.Khu.Count + nhap.KhuMoi.Count + nhap.KhuXoa.Count + nhap.Ban.Count + nhap.BanMoi.Count + nhap.BanXoa.Count
                        + nhap.VatThe.Count + nhap.VatTheMoi.Count + nhap.VatTheXoa.Count;
        KhoUtil.GhiNhatKy(db, NhanVienId, "SoDo", $"Lưu sơ đồ: {soThayDoi} thay đổi");
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        return Json(new { thanhCong = true, thongBao = $"Đã lưu {soThayDoi} thay đổi trên sơ đồ." });
    }

    private static string TenLoai(string loai) => loai switch { "Phong" => "phòng", "CuaVao" => "cửa vào", "CuaThoat" => "cửa thoát hiểm", _ => "vật thể" };

    // Lỗi trả về dạng JSON để màn hình giữ nguyên bản nháp cho Quản lý sửa tiếp.
    // Giao dịch chưa Commit sẽ tự hủy khi kết thúc yêu cầu.
    private IActionResult Loi(string noiDung) => BadRequest(new { thanhCong = false, thongBao = noiDung });

    // ----- Gói dữ liệu bản nháp gửi lên -----
    public sealed class BanNhapGui
    {
        public List<KhuGui> Khu { get; set; } = [];
        public List<KhuGui> KhuMoi { get; set; } = [];
        public List<int> KhuXoa { get; set; } = [];
        public List<BanGui> Ban { get; set; } = [];
        public List<BanGui> BanMoi { get; set; } = [];
        public List<int> BanXoa { get; set; } = [];
        public List<VatTheGui> VatThe { get; set; } = [];
        public List<VatTheGui> VatTheMoi { get; set; } = [];
        public List<int> VatTheXoa { get; set; } = [];
    }
    public sealed class KhuGui { public int Id { get; set; } public string Ten { get; set; } = ""; public int Tang { get; set; } }
    public sealed class BanGui
    {
        public int Id { get; set; } public int SoBan { get; set; } public int SoCho { get; set; }
        public string HinhDang { get; set; } = "Vuong"; public int? KhuVucId { get; set; }
        public double X { get; set; } public double Y { get; set; }
    }
    public sealed class VatTheGui
    {
        public int Id { get; set; } public int? KhuVucId { get; set; } public string Loai { get; set; } = "Phong";
        public string? Ten { get; set; } public double X { get; set; } public double Y { get; set; }
        public double Rong { get; set; } public double Cao { get; set; } public int Xoay { get; set; }
    }
}
