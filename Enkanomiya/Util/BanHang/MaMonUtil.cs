using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.BanHang;

// Mã món và mã vạch của Danh mục › Thực đơn (popup Thêm/Sửa món, nhân bản, nhập Excel).
//  - Mã món: gợi ý mã tiếp theo MON001, MON002... theo số lớn nhất đang dùng; không trùng món khác.
//  - Mã vạch: chuẩn EAN-13. Hệ thống tự sinh mã nội bộ đầu "20" (GS1 dành dải 20–29 cho mã dùng trong cửa hàng,
//    không trùng mã của nhà sản xuất): 20 + Id món 10 chữ số + 1 số kiểm tra.
//    Chỉ Đồ uống đóng chai và Mặt hàng khác (hàng mua về bán lại) được nhập mã in trên bao bì (EAN-8, UPC-A, EAN-13).
public static class MaMonUtil
{
    public const string TienToMaMon = "MON";
    public const string TienToMaVachNoiBo = "20";
    private static readonly Regex MauMaMon = new(@"^MON(\d+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // ===================== MÃ MÓN =====================
    // Mã tiếp theo = số lớn nhất của các mã dạng MON + số đang có + 1, tối thiểu 3 chữ số (MON033).
    public static async Task<string> MaTiepTheoAsync(NhaHangDbContext db)
    {
        var dsMa = await db.MonAns.AsNoTracking().Where(x => x.MaMon != null && x.MaMon.StartsWith(TienToMaMon))
            .Select(x => x.MaMon!).ToListAsync();
        var lonNhat = dsMa.Select(m => MauMaMon.Match(m)).Where(m => m.Success)
            .Select(m => long.TryParse(m.Groups[1].Value, out var so) ? so : 0).DefaultIfEmpty(0).Max();
        var ma = TienToMaMon + (lonNhat + 1).ToString("000");
        // Phòng trường hợp mã tiếp theo đã bị dùng ở dạng khác chữ hoa/thường.
        while (dsMa.Contains(ma, StringComparer.OrdinalIgnoreCase)) ma = TienToMaMon + (++lonNhat + 1).ToString("000");
        return ma;
    }

    // Chạy khi khởi động: món chưa có mã (dữ liệu cũ / dữ liệu mẫu) được cấp đúng mã lưới đang hiển thị "MON" + Id (MON017),
    // để mã nhìn thấy trên lưới cũng là mã thật trong CSDL (kiểm tra trùng, gợi ý mã tiếp theo đều tính đến). Trùng thì lấy mã tiếp theo.
    public static async Task GanMaThieuAsync(NhaHangDbContext db)
    {
        var ds = await db.MonAns.ToListAsync();
        var thieu = ds.Where(m => string.IsNullOrWhiteSpace(m.MaMon)).OrderBy(m => m.Id).ToList();
        if (thieu.Count == 0) return;
        var daDung = ds.Where(m => !string.IsNullOrWhiteSpace(m.MaMon)).Select(m => m.MaMon!.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        long SoCua(string ma) { var k = MauMaMon.Match(ma); return k.Success && long.TryParse(k.Groups[1].Value, out var so) ? so : 0; }
        foreach (var m in thieu)
        {
            var ma = TienToMaMon + m.Id.ToString("000");
            if (daDung.Contains(ma)) ma = TienToMaMon + (daDung.Select(SoCua).DefaultIfEmpty(0).Max() + 1).ToString("000");
            m.MaMon = ma; daDung.Add(ma);
        }
        await db.SaveChangesAsync();
    }

    // ===================== MÃ VẠCH =====================
    // Món được nhập mã vạch in sẵn trên bao bì: Đồ uống đóng chai, Mặt hàng khác. Món còn lại luôn dùng mã tự sinh.
    public static bool ChoNhapMaVach(string? loaiMon, string? loaiDoUong) =>
        loaiMon == "Khác" || (loaiMon == "Đồ uống" && loaiDoUong == "Đóng chai");

    // Số kiểm tra GS1 cho dãy số (không gồm số kiểm tra): từ phải sang trái nhân xen kẽ 3, 1.
    public static int SoKiemTra(string dayChuSo)
    {
        var tong = 0;
        for (var i = 0; i < dayChuSo.Length; i++)
        {
            var so = dayChuSo[dayChuSo.Length - 1 - i] - '0';
            tong += i % 2 == 0 ? so * 3 : so;
        }
        return (10 - tong % 10) % 10;
    }

    // Mã vạch hợp lệ: EAN-8 (8 số), UPC-A (12 số) hoặc EAN-13 (13 số), đúng số kiểm tra.
    public static bool HopLe(string? ma) =>
        !string.IsNullOrEmpty(ma) && ma.Length is 8 or 12 or 13 && ma.All(char.IsAsciiDigit)
        && SoKiemTra(ma[..^1]) == ma[^1] - '0';

    // Mã nội bộ do hệ thống sinh: EAN-13 hợp lệ bắt đầu bằng "20".
    public static bool LaMaNoiBo(string? ma) => ma is { Length: 13 } && ma.StartsWith(TienToMaVachNoiBo) && HopLe(ma);

    // 20 + Id (10 chữ số) + số kiểm tra. Ví dụ món Id 21 → 2000000000213.
    public static string TaoMaNoiBo(long so)
    {
        var than = TienToMaVachNoiBo + so.ToString("D10");
        return than + SoKiemTra(than);
    }

    // Mã nội bộ cho một món, không trùng mã vạch món khác (mã nhập tay hiếm khi trùng dải 20 nhưng vẫn kiểm tra).
    public static async Task<string> TaoChoMonAsync(NhaHangDbContext db, int monId)
    {
        long so = monId;
        var ma = TaoMaNoiBo(so);
        while (await db.MonAns.AnyAsync(x => x.MaVach == ma && x.Id != monId)) ma = TaoMaNoiBo(so += 1_000_000);
        return ma;
    }

    // Mã vạch món cần có sau khi lưu: món được nhập tay giữ mã đang có (nếu hợp lệ); món khác giữ mã nội bộ, chưa có thì null (sinh sau khi có Id).
    public static string? GiuHoacBo(MonAn mon) =>
        ChoNhapMaVach(mon.LoaiMon, mon.LoaiDoUong) ? (HopLe(mon.MaVach) ? mon.MaVach : null) : (LaMaNoiBo(mon.MaVach) ? mon.MaVach : null);

    // Chạy khi khởi động: món chưa có mã vạch, mã cũ "899..." không đúng chuẩn, hoặc món không được nhập tay mà mang mã ngoài
    // → cấp mã nội bộ EAN-13. Mã nhập tay hợp lệ của đồ uống đóng chai / mặt hàng khác giữ nguyên.
    public static async Task ChuanHoaMaVachAsync(NhaHangDbContext db)
    {
        var dsMon = await db.MonAns.ToListAsync();
        var canCap = dsMon.Where(m => m.MaVach == null || GiuHoacBo(m) != m.MaVach).ToList();
        if (canCap.Count == 0) return;
        // Bỏ mã cũ trước (tránh vướng chỉ mục duy nhất khi đổi chéo), rồi cấp mã mới.
        foreach (var m in canCap) m.MaVach = GiuHoacBo(m);
        await db.SaveChangesAsync();
        var daDung = dsMon.Where(m => m.MaVach != null).Select(m => m.MaVach!).ToHashSet();
        foreach (var m in canCap.Where(m => m.MaVach == null))
        {
            long so = m.Id;
            var ma = TaoMaNoiBo(so);
            while (daDung.Contains(ma)) ma = TaoMaNoiBo(so += 1_000_000);
            m.MaVach = ma; daDung.Add(ma);
        }
        await db.SaveChangesAsync();
    }
}
