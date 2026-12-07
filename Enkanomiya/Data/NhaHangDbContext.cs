using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Models;
namespace QuanLyNhaHangMVC.Data;
public class NhaHangDbContext(DbContextOptions<NhaHangDbContext> options):DbContext(options)
{
    public DbSet<NhanVien> NhanViens => Set<NhanVien>();
    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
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
    public DbSet<GiaoDichQuy> GiaoDichQuys => Set<GiaoDichQuy>();
    public DbSet<ChiTietGiaoDichQuy> ChiTietGiaoDichQuys => Set<ChiTietGiaoDichQuy>();
    public DbSet<KhuVucNhaHang> KhuVucNhaHangs => Set<KhuVucNhaHang>();
    public DbSet<VatTheSoDo> VatTheSoDos => Set<VatTheSoDo>();
    public DbSet<NguyenVatLieu> NguyenVatLieux => Set<NguyenVatLieu>();
    public DbSet<DinhLuongMon> DinhLuongMons => Set<DinhLuongMon>();
    public DbSet<Kho> Khos => Set<Kho>();
    public DbSet<NhomNguyenVatLieu> NhomNguyenVatLieus => Set<NhomNguyenVatLieu>();
    public DbSet<DonViTinh> DonViTinhs => Set<DonViTinh>();
    public DbSet<DonViChuyenDoiNguyenLieu> DonViChuyenDoiNguyenLieus => Set<DonViChuyenDoiNguyenLieu>();
    public DbSet<NhomKhachHang> NhomKhachHangs => Set<NhomKhachHang>();
    public DbSet<NhomNhaCungCap> NhomNhaCungCaps => Set<NhomNhaCungCap>();
    public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>();
    public DbSet<NguyenVatLieuNhaCungCap> NguyenVatLieuNhaCungCaps => Set<NguyenVatLieuNhaCungCap>();
    public DbSet<DonViChuyenDoiMon> DonViChuyenDoiMons => Set<DonViChuyenDoiMon>();
    public DbSet<SoThichPhucVuMon> SoThichPhucVuMons => Set<SoThichPhucVuMon>();
    public DbSet<GiaTheoKhungGio> GiaTheoKhungGios => Set<GiaTheoKhungGio>();
    public DbSet<ThanhPhanCombo> ThanhPhanCombos => Set<ThanhPhanCombo>();
    public DbSet<PhieuKho> PhieuKhos => Set<PhieuKho>();
    public DbSet<ChiTietPhieuKho> ChiTietPhieuKhos => Set<ChiTietPhieuKho>();
    public DbSet<PhieuNhapHang> PhieuNhapHangs => Set<PhieuNhapHang>();
    public DbSet<ChiTietPhieuNhapHang> ChiTietPhieuNhapHangs => Set<ChiTietPhieuNhapHang>();
    public DbSet<PhanBoTraNoNhaCungCap> PhanBoTraNoNhaCungCaps => Set<PhanBoTraNoNhaCungCap>();
    public DbSet<TepPhieuNhapHang> TepPhieuNhapHangs => Set<TepPhieuNhapHang>();
    public DbSet<TepPhieuKho> TepPhieuKhos => Set<TepPhieuKho>();
    public DbSet<XuatKhoHoaDon> XuatKhoHoaDons => Set<XuatKhoHoaDon>();
    public DbSet<KiemKeKho> KiemKeKhos => Set<KiemKeKho>();
    public DbSet<ChiTietKiemKeKho> ChiTietKiemKeKhos => Set<ChiTietKiemKeKho>();
    public DbSet<ThanhVienKiemKeKho> ThanhVienKiemKeKhos => Set<ThanhVienKiemKeKho>();
    public DbSet<TepKiemKeKho> TepKiemKeKhos => Set<TepKiemKeKho>();
    public DbSet<NhanVienVaiTro> NhanVienVaiTros => Set<NhanVienVaiTro>();
    public DbSet<CauHinhNhaHang> CauHinhNhaHangs => Set<CauHinhNhaHang>();
    public DbSet<NhatKyThaoTac> NhatKyThaoTacs => Set<NhatKyThaoTac>();
    public DbSet<QuyDinhGiuBan> QuyDinhGiuBans => Set<QuyDinhGiuBan>();
    public DbSet<KhungGioGiuBan> KhungGioGiuBans => Set<KhungGioGiuBan>();
    public DbSet<NhomMon> NhomMons => Set<NhomMon>();
    public DbSet<TheNganHang> TheNganHangs => Set<TheNganHang>();
    public DbSet<CauHinhThuNgan> CauHinhThuNgans => Set<CauHinhThuNgan>();
    public DbSet<TinhThanh> TinhThanhs => Set<TinhThanh>();
    public DbSet<PhuongXa> PhuongXas => Set<PhuongXa>();
    public DbSet<MucThuChi> MucThuChis => Set<MucThuChi>();
    public DbSet<ThietLapHeThong> ThietLapHeThongs => Set<ThietLapHeThong>();
    public DbSet<QuyTacSoChungTu> QuyTacSoChungTus => Set<QuyTacSoChungTu>();
    public DbSet<NhatKyTaiKhoan> NhatKyTaiKhoans => Set<NhatKyTaiKhoan>();
    public DbSet<MaXacThuc> MaXacThucs => Set<MaXacThuc>();
    public DbSet<SoDuBanDau> SoDuBanDaus => Set<SoDuBanDau>();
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
            t.HasCheckConstraint("CK_PhieuKho_Loai", "[Loai] IN (N'Nhập',N'Xuất',N'Chuyển')"));
        b.Entity<ChiTietPhieuKho>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ChiTietPhieuKho_SoLuong", "[SoLuong] > 0");
            t.HasCheckConstraint("CK_ChiTietPhieuKho_DonGia", "[DonGia] >= 0");
        });
        b.Entity<ThanhPhanCombo>().HasIndex(x => new { x.ComboId, x.MonThanhPhanId }).IsUnique();
        b.Entity<MonAn>().HasIndex(x => x.MaMon).IsUnique().HasFilter("[MaMon] IS NOT NULL");
        b.Entity<MonAn>().HasIndex(x => x.MaVach).IsUnique().HasFilter("[MaVach] IS NOT NULL");
        b.Entity<KhuVucNhaHang>().HasIndex(x => x.Ten).IsUnique();
        // Xóa khu vực thì xóa luôn phòng và cửa vẽ trong khu đó.
        b.Entity<VatTheSoDo>().HasOne(x => x.KhuVuc).WithMany().HasForeignKey(x => x.KhuVucId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<NguyenVatLieu>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<Kho>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<NhomNguyenVatLieu>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<DonViTinh>().HasIndex(x => x.Ten).IsUnique();
        b.Entity<NguyenVatLieu>().HasOne<Kho>().WithMany().HasForeignKey(x => x.KhoNgamDinhId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NguyenVatLieu>().HasOne<NhomNguyenVatLieu>().WithMany().HasForeignKey(x => x.NhomNguyenVatLieuId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<DonViChuyenDoiNguyenLieu>().HasIndex(x => new { x.NguyenVatLieuId, x.DonVi }).IsUnique();
        b.Entity<NhomKhachHang>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<NhomNhaCungCap>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<NhaCungCap>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<NhaCungCap>().HasOne<NhomNhaCungCap>().WithMany().HasForeignKey(x => x.NhomNhaCungCapId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<KhachHang>().HasIndex(x => x.Ma).IsUnique().HasFilter("[Ma] IS NOT NULL");
        b.Entity<KhachHang>().HasOne<NhomKhachHang>().WithMany().HasForeignKey(x => x.NhomKhachHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NguyenVatLieuNhaCungCap>().HasIndex(x => new { x.NguyenVatLieuId, x.NhaCungCapId }).IsUnique();
        // Mục 2 – Mua hàng: không xóa dây chuyền nhà cung cấp / nguyên vật liệu / kho đã có chứng từ.
        b.Entity<ChiTietPhieuKho>().HasOne<Kho>().WithMany().HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ChiTietPhieuKho>().HasIndex(x => new { x.NguyenVatLieuId, x.KhoId });
        b.Entity<PhieuKho>().HasIndex(x => new { x.Nguon, x.NguonId });
        b.Entity<PhieuNhapHang>().HasIndex(x => x.SoPhieu).IsUnique();
        b.Entity<PhieuNhapHang>().HasIndex(x => new { x.NhaCungCapId, x.Ngay });
        b.Entity<PhieuNhapHang>().HasOne(x => x.NhaCungCap).WithMany().HasForeignKey(x => x.NhaCungCapId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuNhapHang>().HasOne<TheNganHang>().WithMany().HasForeignKey(x => x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuNhapHang>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_PhieuNhapHang_HinhThuc", "[HinhThuc] IN (N'Ghi nợ',N'Thanh toán ngay')");
            t.HasCheckConstraint("CK_PhieuNhapHang_GhiNoCoNcc", "[HinhThuc] <> N'Ghi nợ' OR [NhaCungCapId] IS NOT NULL");
            t.HasCheckConstraint("CK_PhieuNhapHang_TongTien", "[TongTien] >= 0");
        });
        b.Entity<ChiTietPhieuNhapHang>().HasOne(x => x.PhieuNhapHang).WithMany(x => x.ChiTiets).HasForeignKey(x => x.PhieuNhapHangId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChiTietPhieuNhapHang>().HasOne(x => x.NguyenVatLieu).WithMany().HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ChiTietPhieuNhapHang>().HasOne<Kho>().WithMany().HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ChiTietPhieuNhapHang>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ChiTietPhieuNhapHang_SoLuong", "[SoLuong] > 0");
            t.HasCheckConstraint("CK_ChiTietPhieuNhapHang_DonGia", "[DonGia] >= 0");
        });
        b.Entity<TepPhieuNhapHang>().HasOne<PhieuNhapHang>().WithMany().HasForeignKey(x => x.PhieuNhapHangId).OnDelete(DeleteBehavior.Cascade);
        // Mục 3 – Kho: kho nhập của dòng chuyển kho, tài liệu phiếu kho, hóa đơn đã xuất kho.
        b.Entity<ChiTietPhieuKho>().HasOne<Kho>().WithMany().HasForeignKey(x => x.KhoNhapId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<TepPhieuKho>().HasOne<PhieuKho>().WithMany().HasForeignKey(x => x.PhieuKhoId).OnDelete(DeleteBehavior.Cascade);
        // Hóa đơn -> chương trình khuyến mại; khuyến mại đã dùng ở hóa đơn thì không xóa được.
        b.Entity<HoaDon>().HasOne<KhuyenMai>().WithMany().HasForeignKey(x => x.KhuyenMaiId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<XuatKhoHoaDon>().HasOne<HoaDon>().WithMany().HasForeignKey(x => x.HoaDonId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<XuatKhoHoaDon>().HasOne<ChiTietDon>().WithMany().HasForeignKey(x => x.ChiTietDonId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<XuatKhoHoaDon>().HasOne<PhieuKho>().WithMany().HasForeignKey(x => x.PhieuKhoId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<XuatKhoHoaDon>().HasIndex(x => x.ChiTietDonId).IsUnique();
        b.Entity<XuatKhoHoaDon>().HasIndex(x => x.HoaDonId);
        // Kiểm kê kho: kho, nguyên vật liệu giữ lại (Restrict); dòng, thành viên, tệp xóa theo biên bản.
        b.Entity<KiemKeKho>().HasOne<Kho>().WithMany().HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<KiemKeKho>().HasIndex(x => x.SoPhieu).IsUnique();
        b.Entity<ChiTietKiemKeKho>().HasOne<KiemKeKho>().WithMany(x => x.ChiTiets).HasForeignKey(x => x.KiemKeKhoId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ChiTietKiemKeKho>().HasOne<NguyenVatLieu>().WithMany().HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThanhVienKiemKeKho>().HasOne<KiemKeKho>().WithMany(x => x.ThanhViens).HasForeignKey(x => x.KiemKeKhoId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<TepKiemKeKho>().HasOne<KiemKeKho>().WithMany().HasForeignKey(x => x.KiemKeKhoId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PhieuKho>().HasIndex(x => new { x.Loai, x.Ngay });
        b.Entity<PhanBoTraNoNhaCungCap>().HasIndex(x => new { x.GiaoDichQuyId, x.PhieuNhapHangId }).IsUnique();
        b.Entity<PhanBoTraNoNhaCungCap>().HasOne<GiaoDichQuy>().WithMany().HasForeignKey(x => x.GiaoDichQuyId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PhanBoTraNoNhaCungCap>().HasOne<PhieuNhapHang>().WithMany().HasForeignKey(x => x.PhieuNhapHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhanBoTraNoNhaCungCap>().ToTable(t => t.HasCheckConstraint("CK_PhanBoTraNoNhaCungCap_SoTien", "[SoTien] > 0"));
        b.Entity<NguyenVatLieuNhaCungCap>().HasOne<NguyenVatLieu>().WithMany().HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<NguyenVatLieuNhaCungCap>().HasOne<NhaCungCap>().WithMany().HasForeignKey(x => x.NhaCungCapId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DonViChuyenDoiNguyenLieu>().HasOne<NguyenVatLieu>().WithMany()
            .HasForeignKey(x => x.NguyenVatLieuId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DonViChuyenDoiNguyenLieu>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_DonViChuyenDoiNguyenLieu_TyLe", "[TyLe] > 0");
            t.HasCheckConstraint("CK_DonViChuyenDoiNguyenLieu_PhepTinh", "[PhepTinh] IN (N'*', N'/')");
        });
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
        // Thiết lập hệ thống: địa chỉ hành chính 2 cấp, mục thu/chi, quy tắc đánh số chứng từ.
        b.Entity<PhuongXa>().HasOne<TinhThanh>().WithMany().HasForeignKey(x => x.TinhThanhId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhuongXa>().HasIndex(x => x.TinhThanhId);
        b.Entity<MucThuChi>().HasIndex(x => x.Ma).IsUnique();
        b.Entity<NhanVien>().HasIndex(x => x.MaNhanVien).IsUnique().HasFilter("[MaNhanVien] IS NOT NULL");
        b.Entity<GiaoDichQuy>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.DoiTuongNhanVienId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GiaoDichQuy>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NhanVienThucHienId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<QuyTacSoChungTu>().HasIndex(x => x.LoaiChungTu).IsUnique();
        b.Entity<NhatKyTaiKhoan>().HasIndex(x => new { x.NhanVienId, x.ThoiGian });
        b.Entity<NhatKyTaiKhoan>().HasIndex(x => x.MaPhien);
        b.Entity<MaXacThuc>().HasIndex(x => x.Token).IsUnique();
        b.Entity<MaXacThuc>().HasIndex(x => new { x.NhanVienId, x.TaoLuc });
        b.Entity<SoDuBanDau>().HasOne<TheNganHang>().WithMany().HasForeignKey(x => x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ChiTietGiaoDichQuy>().HasOne<MucThuChi>().WithMany().HasForeignKey(x => x.MucThuChiId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GiaoDichQuy>().HasOne(x => x.TheNganHang).WithMany().HasForeignKey(x => x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne(x=>x.TheNganHang).WithMany().HasForeignKey(x=>x.TheNganHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasIndex(x => new { x.DaDoiChieu, x.TaoLuc });

        // Khóa ngoại bổ sung 07/12 (CSDL đã có được thêm ở NangCapCauTruc.ThemKhoaNgoaiAsync, cùng tên).
        // Người làm trên chứng từ (người lập, mua hàng, vận chuyển, hủy, đối chiếu): nhân viên đã có chứng từ thì không xóa được.
        b.Entity<GiaoDichQuy>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuNhapHang>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NhanVienId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuNhapHang>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NhanVienMuaHangId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuKho>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiVanChuyenId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<KiemKeKho>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<HoaDon>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiHuyId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ThuTien>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiDoiChieuId).OnDelete(DeleteBehavior.Restrict);
        // Thông tin phụ: thành viên ban kiểm kê (đã lưu sẵn họ tên), người cập nhật số dư / thiết lập → xóa nhân viên thì để trống.
        b.Entity<ThanhVienKiemKeKho>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NhanVienId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<SoDuBanDau>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiCapNhatId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<ThietLapHeThong>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NguoiCapNhatId).OnDelete(DeleteBehavior.SetNull);
        // Mã OTP quên mật khẩu là dữ liệu tạm: xóa nhân viên thì xóa theo.
        b.Entity<MaXacThuc>().HasOne<NhanVien>().WithMany().HasForeignKey(x => x.NhanVienId).OnDelete(DeleteBehavior.Cascade);
        // Địa chỉ hành chính (mã tỉnh, mã xã); tên đơn vị vẫn lưu kèm để hồ sơ cũ hiển thị đúng khi danh mục đổi tên.
        b.Entity<NhanVien>().HasOne<TinhThanh>().WithMany().HasForeignKey(x => x.MaTinh).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NhanVien>().HasOne<PhuongXa>().WithMany().HasForeignKey(x => x.MaXa).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GiaoDichQuy>().HasOne<TinhThanh>().WithMany().HasForeignKey(x => x.MaTinh).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GiaoDichQuy>().HasOne<PhuongXa>().WithMany().HasForeignKey(x => x.MaXa).OnDelete(DeleteBehavior.Restrict);
        // Liên kết giữa chứng từ / danh mục.
        b.Entity<DonHang>().HasOne<DonHang>().WithMany().HasForeignKey(x => x.GhepVaoDonId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<NguyenVatLieu>().HasOne<MonAn>().WithMany().HasForeignKey(x => x.MonAnId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PhieuKho>().HasOne<NhaCungCap>().WithMany().HasForeignKey(x => x.NhaCungCapId).OnDelete(DeleteBehavior.Restrict);
        // Phiếu nhập kho, phiếu chi sinh kèm phiếu nhập hàng: xóa phiếu kèm thì EF để trống cột trên phiếu nhập (ClientSetNull).
        b.Entity<PhieuNhapHang>().HasOne<PhieuKho>().WithMany().HasForeignKey(x => x.PhieuKhoId).OnDelete(DeleteBehavior.ClientSetNull);
        b.Entity<PhieuNhapHang>().HasOne<GiaoDichQuy>().WithMany().HasForeignKey(x => x.GiaoDichQuyId).OnDelete(DeleteBehavior.ClientSetNull);
    }
}
