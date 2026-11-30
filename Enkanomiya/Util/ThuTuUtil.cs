using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util;

// Thứ tự hiển thị dùng chung (thẻ & tài khoản ngân hàng, nhóm món, món trong cùng nhóm): không cho hai dòng trùng số.
// Cách làm "chèn và tự dời": dòng vừa lưu giữ đúng số người dùng nhập; dòng đang giữ số đó và các dòng liền sau
// lùi xuống 1 cho tới khi gặp khoảng trống. Khoảng trống (ví dụ 10, 20, 30) được giữ nguyên, không tự dồn.
public static class ThuTuUtil
{
    public sealed record ThayDoi(string Ten, int Cu, int Moi);

    private static readonly StringComparer SoSanhTen = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), true);

    // ds: mọi dòng cùng phạm vi (kể cả dòng vừa sửa, đã mang số mới). laUuTien: dòng được đứng trước khi trùng số.
    // Trả về các dòng bị dời (tên, số cũ, số mới); số mới đã được gán vào đối tượng.
    public static List<ThayDoi> GiaiTrung<T>(IEnumerable<T> ds, Func<T, int> lay, Action<T, int> dat, Func<T, string> ten,
        Func<T, bool>? laUuTien = null)
    {
        var sapXep = ds.OrderBy(lay).ThenBy(x => laUuTien?.Invoke(x) == true ? 0 : 1).ThenBy(ten, SoSanhTen).ToList();
        var doi = new List<ThayDoi>();
        int? truoc = null;
        foreach (var x in sapXep)
        {
            var v = lay(x);
            if (truoc is int t && v <= t)
            {
                doi.Add(new ThayDoi(ten(x), v, t + 1));
                dat(x, t + 1);
                v = t + 1;
            }
            truoc = v;
        }
        return doi;
    }

    // Đánh lại thứ tự 1, 2, 3... theo đúng thứ tự đang hiển thị.
    public static List<ThayDoi> DanhLai<T>(IEnumerable<T> ds, Func<T, int> lay, Action<T, int> dat, Func<T, string> ten)
    {
        var doi = new List<ThayDoi>();
        var i = 1;
        foreach (var x in ds.OrderBy(lay).ThenBy(ten, SoSanhTen).ToList())
        {
            if (lay(x) != i) { doi.Add(new ThayDoi(ten(x), lay(x), i)); dat(x, i); }
            i++;
        }
        return doi;
    }

    // "JCB (8 → 9), Union Pay (9 → 10) và 3 dòng khác" để đưa vào thông báo / nhật ký.
    public static string MoTa(IReadOnlyCollection<ThayDoi> doi, int toiDa = 5)
    {
        if (doi.Count == 0) return "";
        var phan = string.Join(", ", doi.Take(toiDa).Select(x => $"{x.Ten} ({x.Cu} → {x.Moi})"));
        return doi.Count > toiDa ? $"{phan} và {doi.Count - toiDa} dòng khác" : phan;
    }

    // ===================== THEO TỪNG DANH MỤC =====================
    public static async Task<List<ThayDoi>> GiaiTrungTheAsync(NhaHangDbContext db, TheNganHang? uuTien = null)
    {
        var ds = await db.TheNganHangs.Where(x => uuTien == null || x.Id != uuTien.Id).ToListAsync();
        if (uuTien != null) ds.Add(uuTien);
        return GiaiTrung(ds, x => x.ThuTu, (x, v) => { x.ThuTu = v; x.CapNhatLuc = DateTime.Now; }, x => x.Ten, x => ReferenceEquals(x, uuTien));
    }

    public static async Task<List<ThayDoi>> GiaiTrungNhomAsync(NhaHangDbContext db, NhomMon? uuTien = null)
    {
        var ds = await db.NhomMons.Where(x => uuTien == null || x.Id != uuTien.Id).ToListAsync();
        if (uuTien != null) ds.Add(uuTien);
        return GiaiTrung(ds, x => x.ThuTu, (x, v) => { x.ThuTu = v; x.CapNhatLuc = DateTime.Now; }, x => x.TenNhom, x => ReferenceEquals(x, uuTien));
    }

    // Món: thứ tự tính trong cùng một nhóm, chỉ các món đang bán.
    public static async Task<List<ThayDoi>> GiaiTrungMonAsync(NhaHangDbContext db, string nhom, ICollection<MonAn>? uuTien = null)
    {
        uuTien ??= [];
        var idUuTien = uuTien.Where(x => x.Id > 0).Select(x => x.Id).ToList();
        var ds = await db.MonAns.Where(x => x.DangBan && x.Nhom == nhom && !idUuTien.Contains(x.Id)).ToListAsync();
        ds.AddRange(uuTien.Where(x => x.DangBan && x.Nhom == nhom));
        return GiaiTrung(ds, x => x.ThuTuHienThi, (x, v) => x.ThuTuHienThi = v, x => x.Ten, x => uuTien.Contains(x));
    }

    // Xem trước khi lưu món (popup Thực đơn): món nào sẽ bị dời nếu đặt thứ tự này. Không ghi gì vào CSDL.
    public static async Task<List<ThayDoi>> XemTruocMonAsync(NhaHangDbContext db, int id, string nhom, int thuTu, string ten)
    {
        var ds = await db.MonAns.AsNoTracking().Where(x => x.DangBan && x.Nhom == nhom && x.Id != id)
            .Select(x => new MonAn { Id = x.Id, Ten = x.Ten, ThuTuHienThi = x.ThuTuHienThi, Nhom = x.Nhom, DangBan = true }).ToListAsync();
        var moi = new MonAn { Id = id, Ten = ten, ThuTuHienThi = thuTu, Nhom = nhom, DangBan = true };
        ds.Add(moi);
        return GiaiTrung(ds, x => x.ThuTuHienThi, (x, v) => x.ThuTuHienThi = v, x => x.Ten, x => ReferenceEquals(x, moi))
            .Where(x => x.Ten != ten || x.Cu != thuTu).ToList();
    }

    // Chạy khi khởi động: gỡ các dòng đang trùng số (giữ nguyên cách xếp hiện tại: số rồi đến tên).
    // Lỗi (ví dụ CSDL chưa có bảng) do nơi gọi bắt; khi đó chưa có gì được lưu.
    public static async Task GiaiTrungToanBoAsync(NhaHangDbContext db)
    {
        var doi = new List<ThayDoi>();
        doi.AddRange(await GiaiTrungTheAsync(db));
        doi.AddRange(await GiaiTrungNhomAsync(db));
        var dsNhom = await db.MonAns.Where(x => x.DangBan).Select(x => x.Nhom).Distinct().ToListAsync();
        foreach (var nhom in dsNhom) doi.AddRange(await GiaiTrungMonAsync(db, nhom));
        if (doi.Count == 0) return;
        KhoUtil.GhiNhatKy(db, null, "HeThong", $"Gỡ trùng thứ tự hiển thị khi khởi động: {doi.Count} dòng ({MoTa(doi, 3)})");
        await db.SaveChangesAsync();
    }
}
