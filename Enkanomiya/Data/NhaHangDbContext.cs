using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Models;
namespace QuanLyNhaHangMVC.Data;
public class NhaHangDbContext(DbContextOptions<NhaHangDbContext> options):DbContext(options)
{
    public DbSet<NhanVien> NhanViens => Set<NhanVien>();
    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<PhienNhanDienThucDon> PhienNhanDienThucDons => Set<PhienNhanDienThucDon>();
    public DbSet<DongNhanDienThucDon> DongNhanDienThucDons => Set<DongNhanDienThucDon>();
    public DbSet<BanAn> BanAns => Set<BanAn>();
    public DbSet<MonAn> MonAns => Set<MonAn>();
    public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
    public DbSet<DatCho> DatChos => Set<DatCho>();
    public DbSet<ChiTietDatCho> ChiTietDatChos => Set<ChiTietDatCho>();
    public DbSet<DonHang> DonHangs => Set<DonHang>();
    public DbSet<ChiTietDon> ChiTietDons => Set<ChiTietDon>();
    public DbSet<HoaDon> HoaDons => Set<HoaDon>();
    public DbSet<ThuTien> ThuTiens => Set<ThuTien>();
    public DbSet<CaLamViec> CaLamViecs => Set<CaLamViec>();
    public DbSet<KhuyenMai> KhuyenMais => Set<KhuyenMai>();
    public DbSet<ChiPhi> ChiPhis => Set<ChiPhi>();
    public DbSet<GiaoDichQuy> GiaoDichQuys => Set<GiaoDichQuy>();
    public DbSet<ChiTietGiaoDichQuy> ChiTietGiaoDichQuys => Set<ChiTietGiaoDichQuy>();
    public DbSet<KhuVucNhaHang> KhuVucNhaHangs => Set<KhuVucNhaHang>();
    public DbSet<VatTheSoDo> VatTheSoDos => Set<VatTheSoDo>();
    public DbSet<NguyenVatLieu> NguyenVatLieux => Set<NguyenVatLieu>();
    public DbSet<DinhLuongMon> DinhLuongMons => Set<DinhLuongMon>();
    public DbSet<DonViChuyenDoiMon> DonViChuyenDoiMons => Set<DonViChuyenDoiMon>();
    public DbSet<SoThichPhucVuMon> SoThichPhucVuMons => Set<SoThichPhucVuMon>();
    public DbSet<GiaTheoKhungGio> GiaTheoKhungGios => Set<GiaTheoKhungGio>();
    public DbSet<ThanhPhanCombo> ThanhPhanCombos => Set<ThanhPhanCombo>();
    public DbSet<PhieuKho> PhieuKhos => Set<PhieuKho>();
    public DbSet<ChiTietPhieuKho> ChiTietPhieuKhos => Set<ChiTietPhieuKho>();
    public DbSet<NhanVienVaiTro> NhanVienVaiTros => Set<NhanVienVaiTro>();
    public DbSet<CauHinhNhaHang> CauHinhNhaHangs => Set<CauHinhNhaHang>();
    public DbSet<HoiThoai> HoiThoais => Set<HoiThoai>();
    public DbSet<TinNhan> TinNhans => Set<TinNhan>();
    public DbSet<NhatKyThaoTac> NhatKyThaoTacs => Set<NhatKyThaoTac>();
    public DbSet<QuyDinhGiuBan> QuyDinhGiuBans => Set<QuyDinhGiuBan>();
    public DbSet<KhungGioGiuBan> KhungGioGiuBans => Set<KhungGioGiuBan>();
    public DbSet<NhomMon> NhomMons => Set<NhomMon>();
    public DbSet<TheNganHang> TheNganHangs => Set<TheNganHang>();
    public DbSet<CauHinhThuNgan> CauHinhThuNgans => Set<CauHinhThuNgan>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        // Các mối quan hệ nhiều-nhiều dùng bảng trung gian, tránh lưu danh sách ID dạng chuỗi.
        b.Entity<VaiTro>().HasKey(x => x.Ma);
        b.Entity<NhanVienVaiTro>().HasOne<VaiTro>().WithMany()
            .HasForeignKey(x => x.VaiTro).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NhanVien>().HasOne<VaiTro>().WithMany()
            .HasForeignKey(x => x.VaiTro).OnDelete(DeleteBehavior.Restrict);
        b.Entity<BanAn>().HasOne(x => x.KhuVucLienKet).WithMany()
            .HasForeignKey(x => x.KhuVucId).OnDelete(DeleteBehavior.Restrict);
        // Bàn mới bắt buộc thuộc khu vực, cả khi tạo DB bằng EnsureCreated trong môi trường demo.
        b.Entity<BanAn>().Property(x => x.KhuVucId).IsRequired();
        b.Entity<BanAn>().ToTable(x => x.HasCheckConstraint(
            "CK_BanAns_PhaiCoKhuVuc", "[KhuVucId] IS NOT NULL"));
        b.Entity<PhienNhanDienThucDon>().HasOne<NhanVien>().WithMany()
            .HasForeignKey(x => x.NhanVienId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhienNhanDienThucDon>().Property(x => x.PhienBan).IsRowVersion();
        // Các điều kiện trong SQL cũng phải áp dụng khi tạo DB demo bằng EF Core.
        b.Entity<PhienNhanDienThucDon>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_PhienAi_TrangThai", "[TrangThai] IN (N'ChoDuyet',N'DaDuyet')");
            t.HasCheckConstraint("CK_PhienAi_SoMon", "[SoMonLuu] >= 0");
            t.HasCheckConstraint("CK_PhienAi_MaBam", "LEN([MaBamAnh]) = 64");
        });
        b.Entity<DongNhanDienThucDon>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_DongAi_Gia", "[GiaDuKien] IS NULL OR [GiaDuKien] >= 0");
            t.HasCheckConstraint("CK_DongAi_Loai", "[LoaiMon] IN (N'Món ăn',N'Đồ uống',N'Chưa rõ')");
        });
        b.Entity<NguyenVatLieu>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_NguyenVatLieux_TyLe", "[TyLeQuyDoi] > 0");
            t.HasCheckConstraint("CK_NguyenVatLieux_Gia", "[GiaDonVi] >= 0");
        });
        b.Entity<DinhLuongMon>().ToTable(t =>
            t.HasCheckConstraint("CK_DinhLuong_SoLuong", "[SoLuong] > 0"));
        b.Entity<DonViChuyenDoiMon>().ToTable(t =>
            t.HasCheckConstraint("CK_DonViChuyenDoiMon_TyLe", "[TyLeQuyDoi] > 0"));
        b.Entity<SoThichPhucVuMon>().ToTable(t =>
            t.HasCheckConstraint("CK_SoThichPhucVuMon_Gia", "[GiaDieuChinh] >= 0"));
        b.Entity<GiaTheoKhungGio>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_GiaTheoKhungGio_Gia", "[GiaBan] >= 0");
            t.HasCheckConstraint("CK_GiaTheoKhungGio_ThoiGian", "[TuGio] < [DenGio]");
        });
        // Ghép order: tra nhanh các order đã ghép vào một order chính.
        b.Entity<DonHang>().HasIndex(x => x.GhepVaoDonId);
        // Quy định giữ bàn: tên không trùng, ba mốc phút đúng thứ tự, khung giờ thuộc quy định (xóa theo).
        b.Entity<QuyDinhGiuBan>().HasIndex(x => x.Ten).IsUnique();
        b.Entity<QuyDinhGiuBan>().ToTable(t =>
            t.HasCheckConstraint("CK_QuyDinhGiuBan_Phut", "[PhutChoBao] > 0 AND [PhutChoBao] < [PhutGiuToiDa] AND [PhutGiuToiDa] < [PhutDungBan]"));
        b.Entity<KhungGioGiuBan>().HasOne(x => x.QuyDinh).WithMany(x => x.CacKhungGio)
            .HasForeignKey(x => x.QuyDinhGiuBanId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<KhungGioGiuBan>().ToTable(t =>
            t.HasCheckConstraint("CK_KhungGioGiuBan_ThoiGian", "[TuGio] < [DenGio]"));
        // Nhóm món: mã và tên đều không trùng, thứ tự không âm.
        b.Entity<NhomMon>().HasIndex(x => x.MaNhom).IsUnique();
        b.Entity<NhomMon>().HasIndex(x => x.TenNhom).IsUnique();
        b.Entity<NhomMon>().ToTable(t => t.HasCheckConstraint("CK_NhomMon_ThuTu", "[ThuTu] >= 0"));
        b.Entity<ThanhPhanCombo>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ThanhPhanCombo_SoLuong", "[SoLuong] > 0");
            t.HasCheckConstraint("CK_ThanhPhanCombo_KhongTuThamChieu", "[ComboId] <> [MonThanhPhanId]");
        });
        b.Entity<PhieuKho>().ToTable(t =>
            t.HasCheckConstraint("CK_PhieuKho_Loai", "[Loai] IN (N'Nhập',N'Xuất')"));
        b.Entity<ChiTietPhieuKho>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ChiTietPhieuKho_SoLuong", "[SoLuong] > 0");
            t.HasCheckConstraint("CK_ChiTietPhieuKho_DonGia", "[DonGia] >= 0");
        });
        b.Entity<DongNhanDienThucDon>().HasOne(x => x.PhienNhanDien).WithMany(x => x.CacDong)
            .HasForeignKey(x => x.PhienNhanDienId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DongNhanDienThucDon>().HasOne<MonAn>().WithMany()
            .HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThanhPhanCombo>().HasIndex(x => new { x.ComboId, x.MonThanhPhanId }).IsUnique();
        b.Entity<MonAn>().HasIndex(x => x.MaMon).IsUnique().HasFilter("[MaMon] IS NOT NULL");
        b.Entity<MonAn>().HasIndex(x => x.MaVach).IsUnique().HasFilter("[MaVach] IS NOT NULL");
        b.Entity<KhuVucNhaHang>().HasIndex(x => x.Ten).IsUnique();
        // Xóa khu vực thì xóa luôn phòng và cửa vẽ trong khu đó.
        b.Entity<VatTheSoDo>().HasOne(x => x.KhuVuc).WithMany().HasForeignKey(x => x.KhuVucId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<NguyenVatLieu>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<PhieuKho>().HasIndex(x => x.SoPhieu).IsUnique();
        b.Entity<PhieuKho>().HasIndex(x => x.DonHangId).IsUnique().HasFilter("[DonHangId] IS NOT NULL");
        b.Entity<PhieuKho>().HasMany(x => x.ChiTiets).WithOne(x => x.PhieuKho)
            .HasForeignKey(x => x.PhieuKhoId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChiTietPhieuKho>().HasOne(x => x.NguyenVatLieu).WithMany()
            .HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DinhLuongMon>().HasIndex(x => new { x.MonAnId, x.NguyenVatLieuId }).IsUnique();
        b.Entity<DinhLuongMon>().HasOne(x => x.MonAn).WithMany()
            .HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DinhLuongMon>().HasOne(x => x.NguyenVatLieu).WithMany()
            .HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DonViChuyenDoiMon>().HasIndex(x => new { x.MonAnId, x.DonVi }).IsUnique();
        b.Entity<DonViChuyenDoiMon>().HasOne<MonAn>().WithMany()
            .HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SoThichPhucVuMon>().HasIndex(x => new { x.MonAnId, x.Ten }).IsUnique();
        b.Entity<SoThichPhucVuMon>().HasOne<MonAn>().WithMany()
            .HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<GiaTheoKhungGio>().HasIndex(x => new { x.MonAnId, x.TenKhungGio }).IsUnique();
        b.Entity<GiaTheoKhungGio>().HasOne<MonAn>().WithMany()
            .HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ThanhPhanCombo>().HasOne(x => x.Combo).WithMany()
            .HasForeignKey(x => x.ComboId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThanhPhanCombo>().HasOne(x => x.MonThanhPhan).WithMany()
            .HasForeignKey(x => x.MonThanhPhanId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NhanVienVaiTro>().HasKey(x => new { x.NhanVienId, x.VaiTro });
        b.Entity<NhanVienVaiTro>().HasOne(x => x.NhanVien).WithMany()
            .HasForeignKey(x => x.NhanVienId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<HoiThoai>().HasIndex(x => x.MaTraCuu).IsUnique();
        b.Entity<TinNhan>().HasOne(x => x.HoiThoai).WithMany(x => x.TinNhans)
            .HasForeignKey(x => x.HoiThoaiId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<NhanVien>().HasIndex(x=>x.TenDangNhap).IsUnique();
        b.Entity<BanAn>().HasIndex(x=>new{x.Tang,x.SoBan}).IsUnique();
        b.Entity<ChiTietDatCho>().HasOne(x=>x.DatCho).WithMany(x=>x.ChiTietMon).HasForeignKey(x=>x.DatChoId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChiTietDatCho>().HasOne(x=>x.MonAn).WithMany().HasForeignKey(x=>x.MonAnId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DonHang>().HasOne(x=>x.HoaDon).WithOne(x=>x.DonHang).HasForeignKey<HoaDon>(x=>x.DonHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DonHang>().HasOne(x=>x.NhanVien).WithMany().HasForeignKey(x=>x.NhanVienId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ChiTietDon>().HasOne(x=>x.DonHang).WithMany(x=>x.ChiTiets).HasForeignKey(x=>x.DonHangId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChiTietDon>().HasOne(x=>x.MonAn).WithMany().HasForeignKey(x=>x.MonAnId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne(x=>x.HoaDon).WithMany().HasForeignKey(x=>x.HoaDonId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne(x=>x.CaLamViec).WithMany().HasForeignKey(x=>x.CaLamViecId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne(x=>x.KhachHang).WithMany().HasForeignKey(x=>x.KhachHangId).OnDelete(DeleteBehavior.Restrict);
        // Phiếu cọc giữ lại khi phiếu đặt chỗ bị hủy, nên không xóa dây chuyền.
        b.Entity<ThuTien>().HasOne(x=>x.DatCho).WithMany().HasForeignKey(x=>x.DatChoId).OnDelete(DeleteBehavior.Restrict);
        // Danh mục thẻ & tài khoản ngân hàng; phiếu thu giữ liên kết, không cho xóa thẻ đã có giao dịch.
        b.Entity<TheNganHang>().HasIndex(x => x.Ma).IsUnique();
        // Phiếu thu/chi quỹ: dòng chi tiết xóa theo phiếu; tài khoản ngân hàng không cho xóa khi đã dùng.
        b.Entity<ChiTietGiaoDichQuy>().HasOne(x => x.GiaoDichQuy).WithMany(x => x.ChiTiets).HasForeignKey(x => x.GiaoDichQuyId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<GiaoDichQuy>().HasOne(x => x.TheNganHang).WithMany().HasForeignKey(x => x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne(x=>x.TheNganHang).WithMany().HasForeignKey(x=>x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasIndex(x => new { x.DaDoiChieu, x.TaoLuc });
    }
}
