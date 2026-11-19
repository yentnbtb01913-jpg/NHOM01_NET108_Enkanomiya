using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;

namespace QuanLyNhaHangMVC.DAL;

// DAL tách thao tác ghi/đọc phiên AI khỏi Controller và giao diện Razor.
public sealed class PhienNhanDienDAL(NhaHangDbContext db)
{
    // Lấy lịch sử phiên nhận diện cho màn hình Quản lý.
    public Task<List<PhienNhanDienThucDon>> LayDanhSachAsync() => db.PhienNhanDienThucDons
        .AsNoTracking().Include(x => x.CacDong).OrderByDescending(x => x.TaoLuc)
        .Take(50).ToListAsync();

    // Lấy phiên và tất cả dòng đã nhận diện để Quản lý chỉnh trước khi lưu.
    public Task<PhienNhanDienThucDon?> LayChiTietAsync(long id) => db.PhienNhanDienThucDons
        .AsNoTracking().Include(x => x.CacDong).FirstOrDefaultAsync(x => x.Id == id);

    // Lưu kết quả đề xuất thành phiên chờ duyệt, chưa tạo bất cứ món chính thức nào.
    public async Task<long> TaoPhienAsync(PhienNhanDienThucDon phien, CancellationToken huy)
    {
        db.PhienNhanDienThucDons.Add(phien);
        await db.SaveChangesAsync(huy);
        return phien.Id;
    }

    // Duyệt một lần, kiểm tra toàn bộ ID, giá và quyền trước khi tạo các món.
    public Task<int> DuyetAsync(YeuCauDuyetAi yeuCau, int nhanVienId, CancellationToken huy) =>
        DbUtil.ChayGiaoDichAsync(db, async () =>
        {
            var phien = await db.PhienNhanDienThucDons.Include(x => x.CacDong)
                .SingleOrDefaultAsync(x => x.Id == yeuCau.PhienId, huy);
            if (phien == null) throw new InvalidOperationException("Không tìm thấy phiên nhận diện.");
            if (phien.TrangThai != "ChoDuyet")
                throw new InvalidOperationException("Phiên đã được duyệt. Không thể lưu món lần thứ hai.");
            if (yeuCau.CacDong.Select(x => x.Id).Distinct().Count() != yeuCau.CacDong.Count ||
                yeuCau.CacDong.Count != phien.CacDong.Count ||
                yeuCau.CacDong.Any(x => phien.CacDong.All(d => d.Id != x.Id)))
                throw new InvalidOperationException("Dữ liệu gửi về không khớp phiên nhận diện.");

            var duocChon = yeuCau.CacDong.Where(x => x.Chon).ToList();
            if (duocChon.Count == 0) throw new InvalidOperationException("Cần chọn ít nhất một món để lưu.");
            foreach (var dong in duocChon)
            {
                if (string.IsNullOrWhiteSpace(dong.Ten) || dong.Ten.Length > 120 ||
                    dong.Gia is null || dong.Gia < 0 || dong.Gia > 999999999999m ||
                    string.IsNullOrWhiteSpace(dong.DonVi) || dong.DonVi.Length > 30 ||
                    string.IsNullOrWhiteSpace(dong.Nhom) || dong.Nhom.Length > 60 ||
                    !new[] { "Món ăn", "Đồ uống" }.Contains(dong.LoaiMon) ||
                    !new[] { "Bếp", "Bar" }.Contains(dong.KhuCheBien) ||
                    (dong.LoaiMon == "Đồ uống" &&
                     !new[] { "Pha chế", "Đóng chai" }.Contains(dong.LoaiDoUong)))
                    throw new InvalidOperationException("Tên, giá, đơn vị, nhóm hoặc loại món không hợp lệ.");
            }
            foreach (var dong in duocChon)
            {
                var mon = new MonAn
                {
                    MaMon = "AI" + Guid.NewGuid().ToString("N")[..15].ToUpperInvariant(),
                    Ten = dong.Ten.Trim(), Gia = dong.Gia.GetValueOrDefault(),
                    DonVi = dong.DonVi.Trim(), Nhom = dong.Nhom.Trim(),
                    LoaiMon = dong.LoaiMon, KhuCheBien = dong.KhuCheBien,
                    LoaiDoUong = dong.LoaiMon == "Đồ uống" ? dong.LoaiDoUong : null
                };
                db.MonAns.Add(mon);
                // Gắn món mới với dòng nhận diện để truy vết dữ liệu đã duyệt.
                var dongLuu = phien.CacDong.Single(x => x.Id == dong.Id);
                await db.SaveChangesAsync(huy);
                dongLuu.MonAnId = mon.Id;
            }
            phien.TrangThai = "DaDuyet";
            phien.DuyetLuc = DateTime.Now;
            phien.SoMonLuu = duocChon.Count;
            db.NhatKyThaoTacs.Add(new NhatKyThaoTac
            {
                NhanVienId = nhanVienId,
                ChucNang = "NhanDienThucDonAI",
                NoiDung = $"Duyệt phiên {phien.Id}, lưu {duocChon.Count} món"
            });
            await db.SaveChangesAsync(huy);
            return duocChon.Count;
        }, huy);
}
