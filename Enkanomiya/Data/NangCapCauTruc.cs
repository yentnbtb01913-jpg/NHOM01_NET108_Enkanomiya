using Microsoft.EntityFrameworkCore;

namespace QuanLyNhaHangMVC.Data;

// Nâng cấp cấu trúc bảng DonHangs cho luồng liên kết Phục vụ ↔ Thu ngân.
// Dự án dùng EnsureCreated nên không có migration; lớp này thêm cột còn thiếu
// theo cách idempotent: chạy nhiều lần vẫn an toàn.
public static class NangCapCauTruc
{
    public static async Task ThucHien(NhaHangDbContext db)
    {
        // Chỉ chạy khi bảng DonHangs đã tồn tại; nếu chưa có thì EnsureCreated
        // sẽ tạo đủ cột theo model hiện tại.
        var daCoBang = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.tables WHERE name = 'DonHangs'")
            .FirstOrDefaultAsync();
        if (daCoBang == 0) return;

        // Mỗi dòng là một cột cần có, kèm câu lệnh thêm nếu thiếu.
        var danhSachCot = new (string Ten, string Lenh)[]
        {
            ("YeuCauThanhToanLuc", "ALTER TABLE dbo.DonHangs ADD YeuCauThanhToanLuc DATETIME2(7) NULL;"),
            ("NguoiYeuCauId",      "ALTER TABLE dbo.DonHangs ADD NguoiYeuCauId INT NULL;"),
            ("DaTiepNhan",         "ALTER TABLE dbo.DonHangs ADD DaTiepNhan BIT NOT NULL CONSTRAINT DF_DonHangs_DaTiepNhan DEFAULT (0);"),
            ("ThuNganDongLuc",     "ALTER TABLE dbo.DonHangs ADD ThuNganDongLuc DATETIME2(7) NULL;")
        };

        foreach (var cot in danhSachCot)
        {
            // Kiểm tra cột đã tồn tại chưa để tránh lỗi khi chạy lại.
            var daCo = await db.Database
                .SqlQueryRaw<int>(
                    "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id = OBJECT_ID('dbo.DonHangs') AND name = {0}",
                    cot.Ten)
                .FirstOrDefaultAsync();
            if (daCo == 0)
            {
                await db.Database.ExecuteSqlRawAsync(cot.Lenh);
            }
        }

        // Khóa ngoại tới NhanViens cho cột người yêu cầu, chỉ thêm khi chưa có.
        var daCoKhoaNgoai = await db.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.foreign_keys WHERE name = 'FK_DonHangs_NhanViens_NguoiYeuCauId'")
            .FirstOrDefaultAsync();
        if (daCoKhoaNgoai == 0)
        {
            await db.Database.ExecuteSqlRawAsync(
                "IF COL_LENGTH('dbo.DonHangs','NguoiYeuCauId') IS NOT NULL " +
                "ALTER TABLE dbo.DonHangs ADD CONSTRAINT FK_DonHangs_NhanViens_NguoiYeuCauId " +
                "FOREIGN KEY (NguoiYeuCauId) REFERENCES dbo.NhanViens(Id);");
        }

        // Chỉ mục tra cứu hàng chờ thanh toán.
        // Cột TrangThai đang là nvarchar(max) nên không dùng được làm khóa chỉ mục;
        // vì vậy chỉ đánh chỉ mục trên mốc yêu cầu để việc sắp xếp hàng chờ đỡ quét bảng.
        var daCoChiMuc = await db.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.indexes WHERE name = 'IX_DonHangs_YeuCauThanhToanLuc'")
            .FirstOrDefaultAsync();
        if (daCoChiMuc == 0)
        {
            await db.Database.ExecuteSqlRawAsync(
                "IF COL_LENGTH('dbo.DonHangs','YeuCauThanhToanLuc') IS NOT NULL " +
                "CREATE INDEX IX_DonHangs_YeuCauThanhToanLuc " +
                "ON dbo.DonHangs (YeuCauThanhToanLuc);");
        }

        // Bổ sung các trường của popup Thêm món. Dự án dùng EnsureCreated nên các
        // CSDL cũ phải được nâng cấp có kiểm soát thay vì xóa dữ liệu đang có.
        var cotMon = new (string Ten, string Lenh)[]
        {
            ("TenNgonNguKhac", "ALTER TABLE dbo.MonAns ADD TenNgonNguKhac NVARCHAR(120) NULL;"),
            ("MaVach", "ALTER TABLE dbo.MonAns ADD MaVach NVARCHAR(50) NULL;"),
            ("ThuTuHienThi", "ALTER TABLE dbo.MonAns ADD ThuTuHienThi INT NOT NULL CONSTRAINT DF_MonAns_ThuTuHienThi DEFAULT (0);"),
            ("LaMonDacTrung", "ALTER TABLE dbo.MonAns ADD LaMonDacTrung BIT NOT NULL CONSTRAINT DF_MonAns_LaMonDacTrung DEFAULT (0);"),
            ("GiaVon", "ALTER TABLE dbo.MonAns ADD GiaVon DECIMAL(18,2) NOT NULL CONSTRAINT DF_MonAns_GiaVon DEFAULT (0);"),
            ("ThayDoiTheoThoiGia", "ALTER TABLE dbo.MonAns ADD ThayDoiTheoThoiGia BIT NOT NULL CONSTRAINT DF_MonAns_ThayDoiTheoThoiGia DEFAULT (0);"),
            ("DieuChinhGiaTuDo", "ALTER TABLE dbo.MonAns ADD DieuChinhGiaTuDo BIT NOT NULL CONSTRAINT DF_MonAns_DieuChinhGiaTuDo DEFAULT (0);"),
            ("NhomNganhNghe", "ALTER TABLE dbo.MonAns ADD NhomNganhNghe NVARCHAR(100) NULL;"),
            ("KhongHienThiTrenThucDon", "ALTER TABLE dbo.MonAns ADD KhongHienThiTrenThucDon BIT NOT NULL CONSTRAINT DF_MonAns_KhongHienThi DEFAULT (0);"),
            ("LaBanThanhPham", "ALTER TABLE dbo.MonAns ADD LaBanThanhPham BIT NOT NULL CONSTRAINT DF_MonAns_LaBanThanhPham DEFAULT (0);"),
            // Website khách hàng: món nào lên web. Lần đầu WebsiteUtil.KhoiTaoAsync bật cho các món đang hiện để trang khách không đổi.
            ("HienTrenWeb", "ALTER TABLE dbo.MonAns ADD HienTrenWeb BIT NOT NULL CONSTRAINT DF_MonAns_HienTrenWeb DEFAULT (0);")
        };
        foreach (var cot in cotMon)
        {
            var daCo = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id = OBJECT_ID('dbo.MonAns') AND name = {0}", cot.Ten)
                .FirstOrDefaultAsync();
            if (daCo == 0) await db.Database.ExecuteSqlRawAsync(cot.Lenh);
        }
        var daCoChiMucMaVach = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.indexes WHERE name = 'IX_MonAns_MaVach'").FirstOrDefaultAsync();
        if (daCoChiMucMaVach == 0)
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IX_MonAns_MaVach ON dbo.MonAns (MaVach) WHERE MaVach IS NOT NULL;");

        // Email được dùng cho yêu cầu đặt chỗ trực tuyến; cột để trống với khách cũ
        // nhằm không làm mất hay bắt buộc bổ sung ngay dữ liệu đã có.
        var daCoEmailKhach = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id = OBJECT_ID('dbo.KhachHangs') AND name = 'Email'")
            .FirstOrDefaultAsync();
        if (daCoEmailKhach == 0)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.KhachHangs ADD Email NVARCHAR(100) NULL;");

        // Các bảng con chỉ lưu cấu hình món. Định lượng vẫn là tham chiếu công thức,
        // tuyệt đối không tạo phiếu nhập/xuất hoặc trừ tồn khi người dùng lưu ở đây.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.DonViChuyenDoiMons', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DonViChuyenDoiMons (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    MonAnId INT NOT NULL,
                    DonVi NVARCHAR(30) NOT NULL,
                    TyLeQuyDoi DECIMAL(18,6) NOT NULL,
                    CONSTRAINT CK_DonViChuyenDoiMon_TyLe CHECK (TyLeQuyDoi > 0),
                    CONSTRAINT FK_DonViChuyenDoiMons_MonAns FOREIGN KEY (MonAnId) REFERENCES dbo.MonAns(Id) ON DELETE CASCADE,
                    CONSTRAINT UX_DonViChuyenDoiMons_MonAnId_DonVi UNIQUE (MonAnId, DonVi)
                );
            END
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.SoThichPhucVuMons', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SoThichPhucVuMons (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    MonAnId INT NOT NULL,
                    Ten NVARCHAR(120) NOT NULL,
                    GiaDieuChinh DECIMAL(18,2) NOT NULL,
                    CONSTRAINT CK_SoThichPhucVuMon_Gia CHECK (GiaDieuChinh >= 0),
                    CONSTRAINT FK_SoThichPhucVuMons_MonAns FOREIGN KEY (MonAnId) REFERENCES dbo.MonAns(Id) ON DELETE CASCADE,
                    CONSTRAINT UX_SoThichPhucVuMons_MonAnId_Ten UNIQUE (MonAnId, Ten)
                );
            END
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.GiaTheoKhungGios', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.GiaTheoKhungGios (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    MonAnId INT NOT NULL,
                    TenKhungGio NVARCHAR(80) NOT NULL,
                    TuGio TIME NOT NULL,
                    DenGio TIME NOT NULL,
                    GiaBan DECIMAL(18,2) NOT NULL,
                    CONSTRAINT CK_GiaTheoKhungGio_Gia CHECK (GiaBan >= 0),
                    CONSTRAINT CK_GiaTheoKhungGio_ThoiGian CHECK (TuGio < DenGio),
                    CONSTRAINT FK_GiaTheoKhungGios_MonAns FOREIGN KEY (MonAnId) REFERENCES dbo.MonAns(Id) ON DELETE CASCADE,
                    CONSTRAINT UX_GiaTheoKhungGios_MonAnId_TenKhungGio UNIQUE (MonAnId, TenKhungGio)
                );
            END
            """);
    
        // Luồng Lễ tân và tiền cọc: chỉ thêm cột còn thiếu, giữ nguyên dữ liệu đặt chỗ cũ.
        // Phiếu cũ được xem là do Lễ tân tạo; tiền cọc yêu cầu mặc định 0.
        var cotLeTan = new (string Bang, string Ten, string Lenh)[]
        {
            ("DatChos", "NguonDat", "ALTER TABLE dbo.DatChos ADD NguonDat NVARCHAR(20) NOT NULL CONSTRAINT DF_DatChos_NguonDat DEFAULT (N'Lễ tân');"),
            ("DatChos", "LyDoHuy", "ALTER TABLE dbo.DatChos ADD LyDoHuy NVARCHAR(250) NULL;"),
            ("DatChos", "NhanBanLuc", "ALTER TABLE dbo.DatChos ADD NhanBanLuc DATETIME2(7) NULL;"),
            ("DatChos", "TienCocYeuCau", "ALTER TABLE dbo.DatChos ADD TienCocYeuCau DECIMAL(18,2) NOT NULL CONSTRAINT DF_DatChos_TienCocYeuCau DEFAULT (0);"),
            ("DatChos", "XuLyCoc", "ALTER TABLE dbo.DatChos ADD XuLyCoc NVARCHAR(20) NULL;"),
            ("ChiTietDatChos", "GhiChu", "ALTER TABLE dbo.ChiTietDatChos ADD GhiChu NVARCHAR(250) NULL;"),
            ("ThuTiens", "DatChoId", "ALTER TABLE dbo.ThuTiens ADD DatChoId INT NULL;")
        };
        foreach (var cot in cotLeTan)
        {
            var daCo = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id = OBJECT_ID({0}) AND name = {1}", "dbo." + cot.Bang, cot.Ten)
                .FirstOrDefaultAsync();
            if (daCo == 0) await db.Database.ExecuteSqlRawAsync(cot.Lenh);
        }
        // Khóa ngoại phiếu cọc -> đặt chỗ; không xóa dây chuyền để giữ lịch sử tiền.
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ThuTiens_DatChos_DatChoId')
                ALTER TABLE dbo.ThuTiens ADD CONSTRAINT FK_ThuTiens_DatChos_DatChoId
                FOREIGN KEY (DatChoId) REFERENCES dbo.DatChos(Id);
            """);
        // Phòng, cửa vào, cửa thoát hiểm trên sơ đồ nhà hàng.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.VatTheSoDos', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.VatTheSoDos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    KhuVucId INT NOT NULL,
                    Loai NVARCHAR(20) NOT NULL,
                    Ten NVARCHAR(50) NULL,
                    X FLOAT NOT NULL,
                    Y FLOAT NOT NULL,
                    Rong FLOAT NOT NULL,
                    Cao FLOAT NOT NULL,
                    Xoay INT NOT NULL CONSTRAINT DF_VatTheSoDos_Xoay DEFAULT (0),
                    CONSTRAINT CK_VatTheSoDos_Loai CHECK (Loai IN (N'Phong', N'CuaVao', N'CuaThoat')),
                    CONSTRAINT CK_VatTheSoDos_ViTri CHECK (X >= 0 AND Y >= 0 AND Rong > 0 AND Cao > 0 AND X + Rong <= 100.5 AND Y + Cao <= 100.5),
                    CONSTRAINT CK_VatTheSoDos_Xoay CHECK (Xoay IN (0, 90, 180, 270)),
                    CONSTRAINT FK_VatTheSoDos_KhuVucNhaHangs FOREIGN KEY (KhuVucId) REFERENCES dbo.KhuVucNhaHangs(Id) ON DELETE CASCADE
                );
            END
            """);
        // Ghép order giữ bàn: order bị ghép ghi lại order chính để bàn vẫn tính là đang phục vụ.
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH(N'dbo.DonHangs', N'GhepVaoDonId') IS NULL
                ALTER TABLE dbo.DonHangs ADD GhepVaoDonId INT NULL;
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DonHangs_GhepVaoDonId' AND object_id = OBJECT_ID(N'dbo.DonHangs'))
                CREATE INDEX IX_DonHangs_GhepVaoDonId ON dbo.DonHangs(GhepVaoDonId);
            """);
        // Quy định giữ bàn do Quản lý thiết lập (thay cho số 120 phút ghi cứng trước đây).
        // Tạo bảng khi CSDL cũ chưa có; quy định mặc định được thêm ở QuyDinhGiuBanUtil khi cần.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.QuyDinhGiuBans', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.QuyDinhGiuBans (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ten NVARCHAR(80) NOT NULL,
                    PhutDungBan INT NOT NULL,
                    PhutChoBao INT NOT NULL,
                    PhutGiuToiDa INT NOT NULL,
                    LaMacDinh BIT NOT NULL CONSTRAINT DF_QuyDinhGiuBans_LaMacDinh DEFAULT (0),
                    DangApDung BIT NOT NULL CONSTRAINT DF_QuyDinhGiuBans_DangApDung DEFAULT (1),
                    GhiChu NVARCHAR(250) NULL,
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_QuyDinhGiuBans_CapNhatLuc DEFAULT (SYSDATETIME()),
                    CONSTRAINT CK_QuyDinhGiuBan_Phut CHECK (PhutChoBao > 0 AND PhutChoBao < PhutGiuToiDa AND PhutGiuToiDa < PhutDungBan),
                    CONSTRAINT UX_QuyDinhGiuBans_Ten UNIQUE (Ten)
                );
            END
            IF OBJECT_ID(N'dbo.KhungGioGiuBans', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.KhungGioGiuBans (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    QuyDinhGiuBanId INT NOT NULL,
                    CacThu NVARCHAR(30) NOT NULL,
                    TuGio TIME NOT NULL,
                    DenGio TIME NOT NULL,
                    CONSTRAINT CK_KhungGioGiuBan_ThoiGian CHECK (TuGio < DenGio),
                    CONSTRAINT FK_KhungGioGiuBans_QuyDinhGiuBans FOREIGN KEY (QuyDinhGiuBanId) REFERENCES dbo.QuyDinhGiuBans(Id) ON DELETE CASCADE
                );
            END
            """);
        // Danh mục Nhóm món. Bảng mới tạo rỗng; danh sách nhóm được lấy từ thực đơn đang có
        // ở lần mở đầu tiên (NhomMonUtil.DongBoTuThucDonAsync), nên không mất dữ liệu cũ.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.NhomMons', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.NhomMons (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    MaNhom NVARCHAR(20) NOT NULL,
                    TenNhom NVARCHAR(60) NOT NULL,
                    ThuTu INT NOT NULL CONSTRAINT DF_NhomMons_ThuTu DEFAULT (0),
                    GhiChu NVARCHAR(250) NULL,
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_NhomMons_CapNhatLuc DEFAULT (SYSDATETIME()),
                    CONSTRAINT CK_NhomMon_ThuTu CHECK (ThuTu >= 0),
                    CONSTRAINT UX_NhomMons_MaNhom UNIQUE (MaNhom),
                    CONSTRAINT UX_NhomMons_TenNhom UNIQUE (TenNhom)
                );
            END
            """);
        // Danh mục thẻ & tài khoản ngân hàng (Quỹ tiền gửi › Đối chiếu). Danh sách thẻ mặc định do TheNganHangUtil
        // bổ sung ở lần mở đầu tiên; phiếu thu cũ không gắn thẻ và chưa đối chiếu.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.TheNganHangs', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.TheNganHangs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(20) NOT NULL,
                    Ten NVARCHAR(80) NOT NULL,
                    Loai NVARCHAR(20) NOT NULL CONSTRAINT DF_TheNganHangs_Loai DEFAULT (N'Thẻ'),
                    NganHang NVARCHAR(100) NULL,
                    SoTaiKhoan NVARCHAR(30) NULL,
                    ChuTaiKhoan NVARCHAR(100) NULL,
                    ThuTu INT NOT NULL CONSTRAINT DF_TheNganHangs_ThuTu DEFAULT (0),
                    DangDung BIT NOT NULL CONSTRAINT DF_TheNganHangs_DangDung DEFAULT (1),
                    GhiChu NVARCHAR(250) NULL,
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_TheNganHangs_CapNhatLuc DEFAULT (SYSDATETIME()),
                    CONSTRAINT UX_TheNganHangs_Ma UNIQUE (Ma)
                );
            END
            IF COL_LENGTH('dbo.ThuTiens', 'TheNganHangId') IS NULL
                ALTER TABLE dbo.ThuTiens ADD TheNganHangId INT NULL;
            IF COL_LENGTH('dbo.ThuTiens', 'DaDoiChieu') IS NULL
                ALTER TABLE dbo.ThuTiens ADD DaDoiChieu BIT NOT NULL CONSTRAINT DF_ThuTiens_DaDoiChieu DEFAULT (0);
            IF COL_LENGTH('dbo.ThuTiens', 'DoiChieuLuc') IS NULL
                ALTER TABLE dbo.ThuTiens ADD DoiChieuLuc DATETIME2(7) NULL;
            IF COL_LENGTH('dbo.ThuTiens', 'NguoiDoiChieuId') IS NULL
                ALTER TABLE dbo.ThuTiens ADD NguoiDoiChieuId INT NULL;
            IF COL_LENGTH('dbo.ChiTietDons', 'KieuGiam') IS NULL
                ALTER TABLE dbo.ChiTietDons ADD KieuGiam NVARCHAR(10) NULL;
            IF COL_LENGTH('dbo.ChiTietDons', 'GiaTriGiam') IS NULL
                ALTER TABLE dbo.ChiTietDons ADD GiaTriGiam DECIMAL(18,2) NOT NULL CONSTRAINT DF_ChiTietDons_GiaTriGiam DEFAULT (0);
            IF COL_LENGTH('dbo.ChiTietDons', 'LyDoGiam') IS NULL
                ALTER TABLE dbo.ChiTietDons ADD LyDoGiam NVARCHAR(100) NULL;
            IF COL_LENGTH('dbo.HoaDons', 'KhuyenMaiId') IS NULL
                ALTER TABLE dbo.HoaDons ADD KhuyenMaiId INT NULL;
            IF COL_LENGTH('dbo.HoaDons', 'CoPhiDichVu') IS NULL
                ALTER TABLE dbo.HoaDons ADD CoPhiDichVu BIT NOT NULL CONSTRAINT DF_HoaDons_CoPhiDichVu DEFAULT (0);
            IF COL_LENGTH('dbo.HoaDons', 'LayHoaDonGtgt') IS NULL
                ALTER TABLE dbo.HoaDons ADD LayHoaDonGtgt BIT NOT NULL CONSTRAINT DF_HoaDons_LayHoaDonGtgt DEFAULT (0);
            IF COL_LENGTH('dbo.HoaDons', 'TienGiamTay') IS NULL
            BEGIN
                ALTER TABLE dbo.HoaDons ADD TienGiamTay DECIMAL(18,2) NOT NULL CONSTRAINT DF_HoaDons_TienGiamTay DEFAULT (0);
                -- Chạy một lần khi thêm cột: hóa đơn cũ giữ nguyên giảm giá tay, phí dịch vụ và thuế đã chọn.
                EXEC(N'UPDATE dbo.HoaDons SET TienGiamTay = GiamGia, CoPhiDichVu = CASE WHEN PhiDichVu > 0 THEN 1 ELSE 0 END, LayHoaDonGtgt = CASE WHEN Thue > 0 THEN 1 ELSE 0 END');
            END
            IF COL_LENGTH('dbo.GiaoDichQuys', 'SoChungTu') IS NULL
                ALTER TABLE dbo.GiaoDichQuys ADD SoChungTu NVARCHAR(20) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'DoiTuong') IS NULL
                ALTER TABLE dbo.GiaoDichQuys ADD DoiTuong NVARCHAR(120) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'NguoiLapId') IS NULL
                ALTER TABLE dbo.GiaoDichQuys ADD NguoiLapId INT NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'TheNganHangId') IS NULL
                ALTER TABLE dbo.GiaoDichQuys ADD TheNganHangId INT NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'CapNhatLuc') IS NULL
                ALTER TABLE dbo.GiaoDichQuys ADD CapNhatLuc DATETIME2(7) NULL;
            IF OBJECT_ID(N'dbo.ChiTietGiaoDichQuys', N'U') IS NULL
                CREATE TABLE dbo.ChiTietGiaoDichQuys (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    GiaoDichQuyId INT NOT NULL CONSTRAINT FK_ChiTietGiaoDichQuys_GiaoDichQuys REFERENCES dbo.GiaoDichQuys (Id) ON DELETE CASCADE,
                    DienGiai NVARCHAR(250) NOT NULL,
                    SoTien DECIMAL(18,2) NOT NULL,
                    MucThuChi NVARCHAR(60) NULL
                );
            IF COL_LENGTH('dbo.TheNganHangs', 'AnhQr') IS NULL
                ALTER TABLE dbo.TheNganHangs ADD AnhQr NVARCHAR(260) NULL;
            IF OBJECT_ID(N'dbo.CauHinhThuNgans', N'U') IS NULL
                CREATE TABLE dbo.CauHinhThuNgans (
                    Id INT NOT NULL PRIMARY KEY,
                    MenhGiaNhanh NVARCHAR(120) NOT NULL CONSTRAINT DF_CauHinhThuNgans_MenhGia DEFAULT (N'500,200,100,50,20,10,5,2,1'),
                    HienGoiYTienMat BIT NOT NULL CONSTRAINT DF_CauHinhThuNgans_GoiY DEFAULT (1),
                    SoGoiYTienMat INT NOT NULL CONSTRAINT DF_CauHinhThuNgans_SoGoiY DEFAULT (5),
                    SoHinhThucHienNgay INT NOT NULL CONSTRAINT DF_CauHinhThuNgans_SoHinhThuc DEFAULT (4),
                    HienChuyenKhoanChung BIT NOT NULL CONSTRAINT DF_CauHinhThuNgans_CkChung DEFAULT (1),
                    NutMacDinh NVARCHAR(20) NOT NULL CONSTRAINT DF_CauHinhThuNgans_Nut DEFAULT (N'Đóng'),
                    ChoBotTienLe BIT NOT NULL CONSTRAINT DF_CauHinhThuNgans_BotLe DEFAULT (1),
                    BotTienLeToiDa DECIMAL(18,2) NOT NULL CONSTRAINT DF_CauHinhThuNgans_BotLeToiDa DEFAULT (10000),
                    BatBuocKiemTraChuyenKhoan BIT NOT NULL CONSTRAINT DF_CauHinhThuNgans_KiemTra DEFAULT (1),
                    PhiDichVuPhanTram DECIMAL(5,2) NOT NULL CONSTRAINT DF_CauHinhThuNgans_Phi DEFAULT (5),
                    ThueGtgtPhanTram DECIMAL(5,2) NOT NULL CONSTRAINT DF_CauHinhThuNgans_Thue DEFAULT (10),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_CauHinhThuNgans_CapNhat DEFAULT (SYSDATETIME())
                );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ThuTiens_TheNganHangs_TheNganHangId')
                ALTER TABLE dbo.ThuTiens ADD CONSTRAINT FK_ThuTiens_TheNganHangs_TheNganHangId
                FOREIGN KEY (TheNganHangId) REFERENCES dbo.TheNganHangs (Id);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_GiaoDichQuys_TheNganHangs_TheNganHangId')
                ALTER TABLE dbo.GiaoDichQuys ADD CONSTRAINT FK_GiaoDichQuys_TheNganHangs_TheNganHangId
                FOREIGN KEY (TheNganHangId) REFERENCES dbo.TheNganHangs (Id);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ThuTiens_DaDoiChieu_TaoLuc')
                CREATE INDEX IX_ThuTiens_DaDoiChieu_TaoLuc ON dbo.ThuTiens (DaDoiChieu, TaoLuc);
            """);
        // Thiết lập hệ thống: địa chỉ hành chính 2 cấp (sau sáp nhập), mục thu/chi, thiết lập khóa – giá trị, quy tắc đánh số chứng từ.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.TinhThanhs', N'U') IS NULL
                CREATE TABLE dbo.TinhThanhs (
                    Id INT NOT NULL PRIMARY KEY,
                    Ten NVARCHAR(100) NOT NULL,
                    Loai NVARCHAR(40) NOT NULL CONSTRAINT DF_TinhThanhs_Loai DEFAULT (N''),
                    DangDung BIT NOT NULL CONSTRAINT DF_TinhThanhs_DangDung DEFAULT (1),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_TinhThanhs_CapNhat DEFAULT (SYSDATETIME())
                );
            IF OBJECT_ID(N'dbo.PhuongXas', N'U') IS NULL
                CREATE TABLE dbo.PhuongXas (
                    Id INT NOT NULL PRIMARY KEY,
                    TinhThanhId INT NOT NULL CONSTRAINT FK_PhuongXas_TinhThanhs_TinhThanhId REFERENCES dbo.TinhThanhs (Id),
                    Ten NVARCHAR(100) NOT NULL,
                    Loai NVARCHAR(20) NOT NULL CONSTRAINT DF_PhuongXas_Loai DEFAULT (N''),
                    DangDung BIT NOT NULL CONSTRAINT DF_PhuongXas_DangDung DEFAULT (1),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_PhuongXas_CapNhat DEFAULT (SYSDATETIME())
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhuongXas_TinhThanhId')
                CREATE INDEX IX_PhuongXas_TinhThanhId ON dbo.PhuongXas (TinhThanhId);
            IF OBJECT_ID(N'dbo.MucThuChis', N'U') IS NULL
                CREATE TABLE dbo.MucThuChis (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(30) NOT NULL,
                    Ten NVARCHAR(100) NOT NULL,
                    Loai NVARCHAR(10) NOT NULL CONSTRAINT CK_MucThuChis_Loai CHECK (Loai IN (N'Thu', N'Chi')),
                    DienGiai NVARCHAR(250) NULL,
                    DangDung BIT NOT NULL CONSTRAINT DF_MucThuChis_DangDung DEFAULT (1),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_MucThuChis_CapNhat DEFAULT (SYSDATETIME())
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MucThuChis_Ma')
                CREATE UNIQUE INDEX IX_MucThuChis_Ma ON dbo.MucThuChis (Ma);
            IF COL_LENGTH('dbo.ChiTietGiaoDichQuys', 'MucThuChiId') IS NULL
                ALTER TABLE dbo.ChiTietGiaoDichQuys ADD MucThuChiId INT NULL
                    CONSTRAINT FK_ChiTietGiaoDichQuys_MucThuChis_MucThuChiId REFERENCES dbo.MucThuChis (Id);
            IF OBJECT_ID(N'dbo.ThietLapHeThongs', N'U') IS NULL
                CREATE TABLE dbo.ThietLapHeThongs (
                    Ma NVARCHAR(100) NOT NULL PRIMARY KEY,
                    GiaTri NVARCHAR(MAX) NOT NULL CONSTRAINT DF_ThietLapHeThongs_GiaTri DEFAULT (N''),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_ThietLapHeThongs_CapNhat DEFAULT (SYSDATETIME()),
                    NguoiCapNhatId INT NULL
                );
            IF OBJECT_ID(N'dbo.QuyTacSoChungTus', N'U') IS NULL
                CREATE TABLE dbo.QuyTacSoChungTus (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    LoaiChungTu NVARCHAR(20) NOT NULL,
                    TenLoai NVARCHAR(100) NOT NULL,
                    TienTo NVARCHAR(10) NOT NULL,
                    DoDaiSo INT NOT NULL CONSTRAINT DF_QuyTacSoChungTus_DoDai DEFAULT (6) CONSTRAINT CK_QuyTacSoChungTus_DoDai CHECK (DoDaiSo BETWEEN 1 AND 10),
                    SoTiepTheo INT NOT NULL CONSTRAINT DF_QuyTacSoChungTus_So DEFAULT (1) CONSTRAINT CK_QuyTacSoChungTus_So CHECK (SoTiepTheo >= 1),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_QuyTacSoChungTus_CapNhat DEFAULT (SYSDATETIME())
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_QuyTacSoChungTus_LoaiChungTu')
                CREATE UNIQUE INDEX IX_QuyTacSoChungTus_LoaiChungTu ON dbo.QuyTacSoChungTus (LoaiChungTu);
            """);
        // Hồ sơ nhân viên: mã NV, giới tính, ngày sinh, địa chỉ 2 cấp, giấy tờ. Mã NV cũ được cấp theo Id (NV0001...).
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.NhanViens', 'MaNhanVien') IS NULL ALTER TABLE dbo.NhanViens ADD MaNhanVien NVARCHAR(20) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'GioiTinh') IS NULL ALTER TABLE dbo.NhanViens ADD GioiTinh NVARCHAR(10) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'NgaySinh') IS NULL ALTER TABLE dbo.NhanViens ADD NgaySinh DATETIME2(7) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'MaTinh') IS NULL ALTER TABLE dbo.NhanViens ADD MaTinh INT NULL;
            IF COL_LENGTH('dbo.NhanViens', 'TenTinh') IS NULL ALTER TABLE dbo.NhanViens ADD TenTinh NVARCHAR(100) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'MaXa') IS NULL ALTER TABLE dbo.NhanViens ADD MaXa INT NULL;
            IF COL_LENGTH('dbo.NhanViens', 'TenXa') IS NULL ALTER TABLE dbo.NhanViens ADD TenXa NVARCHAR(100) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'DuongPho') IS NULL ALTER TABLE dbo.NhanViens ADD DuongPho NVARCHAR(200) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'DiaChi') IS NULL ALTER TABLE dbo.NhanViens ADD DiaChi NVARCHAR(420) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'SoCccd') IS NULL ALTER TABLE dbo.NhanViens ADD SoCccd NVARCHAR(12) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'NgayCapCccd') IS NULL ALTER TABLE dbo.NhanViens ADD NgayCapCccd DATETIME2(7) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'NoiCapCccd') IS NULL ALTER TABLE dbo.NhanViens ADD NoiCapCccd NVARCHAR(150) NULL;
            IF COL_LENGTH('dbo.NhanViens', 'CapNhatLuc') IS NULL ALTER TABLE dbo.NhanViens ADD CapNhatLuc DATETIME2(7) NULL;
            """);
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE dbo.NhanViens SET MaNhanVien = N'NV' + RIGHT(N'0000' + CAST(Id AS NVARCHAR(10)), 4) WHERE MaNhanVien IS NULL OR MaNhanVien = N'';
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhanViens_MaNhanVien')
                EXEC(N'CREATE UNIQUE INDEX IX_NhanViens_MaNhanVien ON dbo.NhanViens (MaNhanVien) WHERE MaNhanVien IS NOT NULL');
            """);
        // Phiếu thu/chi kiểu CUKCUK: loại phiếu, đối tượng nhân viên, địa chỉ 2 cấp, nhân viên chi/thu.
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.GiaoDichQuys', 'LoaiPhieu') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD LoaiPhieu NVARCHAR(40) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'DoiTuongNhanVienId') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD DoiTuongNhanVienId INT NULL
                CONSTRAINT FK_GiaoDichQuys_NhanViens_DoiTuongNhanVienId REFERENCES dbo.NhanViens (Id);
            IF COL_LENGTH('dbo.GiaoDichQuys', 'MaTinh') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD MaTinh INT NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'TenTinh') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD TenTinh NVARCHAR(100) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'MaXa') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD MaXa INT NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'TenXa') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD TenXa NVARCHAR(100) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'DuongPho') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD DuongPho NVARCHAR(200) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'DiaChi') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD DiaChi NVARCHAR(420) NULL;
            IF COL_LENGTH('dbo.GiaoDichQuys', 'NhanVienThucHienId') IS NULL ALTER TABLE dbo.GiaoDichQuys ADD NhanVienThucHienId INT NULL
                CONSTRAINT FK_GiaoDichQuys_NhanViens_NhanVienThucHienId REFERENCES dbo.NhanViens (Id);
            """);
        // Nhật ký tài khoản: đăng nhập / đăng nhập sai / phiên / thay đổi tài khoản.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.NhatKyTaiKhoans', N'U') IS NULL
                CREATE TABLE dbo.NhatKyTaiKhoans (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    NhanVienId INT NULL,
                    TenDangNhap NVARCHAR(60) NOT NULL CONSTRAINT DF_NhatKyTaiKhoans_Ten DEFAULT (N''),
                    HoTen NVARCHAR(100) NULL,
                    SuKien NVARCHAR(30) NOT NULL,
                    ThoiGian DATETIME2(7) NOT NULL CONSTRAINT DF_NhatKyTaiKhoans_ThoiGian DEFAULT (SYSDATETIME()),
                    MaPhien NVARCHAR(36) NULL,
                    HoatDongCuoi DATETIME2(7) NULL,
                    KetThucLuc DATETIME2(7) NULL,
                    CachKetThuc NVARCHAR(30) NULL,
                    GhiNhoDangNhap BIT NOT NULL CONSTRAINT DF_NhatKyTaiKhoans_GhiNho DEFAULT (0),
                    DiaChiIp NVARCHAR(45) NULL,
                    TrinhDuyet NVARCHAR(60) NULL,
                    HeDieuHanh NVARCHAR(60) NULL,
                    ThietBi NVARCHAR(30) NULL,
                    UserAgent NVARCHAR(400) NULL,
                    ChiTiet NVARCHAR(400) NULL,
                    NguoiThucHienId INT NULL
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhatKyTaiKhoans_NhanVienId_ThoiGian')
                CREATE INDEX IX_NhatKyTaiKhoans_NhanVienId_ThoiGian ON dbo.NhatKyTaiKhoans (NhanVienId, ThoiGian);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhatKyTaiKhoans_MaPhien')
                CREATE INDEX IX_NhatKyTaiKhoans_MaPhien ON dbo.NhatKyTaiKhoans (MaPhien);
            """);
        // Nhập số dư ban đầu: quỹ tiền mặt, từng tài khoản tiền gửi.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.SoDuBanDaus', N'U') IS NULL
                CREATE TABLE dbo.SoDuBanDaus (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Loai NVARCHAR(10) NOT NULL CONSTRAINT CK_SoDuBanDaus_Loai CHECK (Loai IN (N'TienMat', N'TienGui')),
                    TheNganHangId INT NULL CONSTRAINT FK_SoDuBanDaus_TheNganHangs_TheNganHangId REFERENCES dbo.TheNganHangs (Id),
                    SoTien DECIMAL(18,2) NOT NULL CONSTRAINT DF_SoDuBanDaus_SoTien DEFAULT (0) CONSTRAINT CK_SoDuBanDaus_SoTien CHECK (SoTien >= 0),
                    CapNhatLuc DATETIME2(7) NOT NULL CONSTRAINT DF_SoDuBanDaus_CapNhat DEFAULT (SYSDATETIME()),
                    NguoiCapNhatId INT NULL
                );
            """);
        // Website khách hàng › Trang thực đơn: tên tiếng Anh, ảnh bìa, bật trên web, thứ tự trên web của từng nhóm món.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.NhomMons', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.NhomMons', 'TenTiengAnh') IS NULL ALTER TABLE dbo.NhomMons ADD TenTiengAnh NVARCHAR(80) NULL;
                IF COL_LENGTH('dbo.NhomMons', 'AnhBia') IS NULL ALTER TABLE dbo.NhomMons ADD AnhBia NVARCHAR(260) NULL;
                IF COL_LENGTH('dbo.NhomMons', 'HienTrenWeb') IS NULL ALTER TABLE dbo.NhomMons ADD HienTrenWeb BIT NOT NULL CONSTRAINT DF_NhomMons_HienTrenWeb DEFAULT (0);
                IF COL_LENGTH('dbo.NhomMons', 'ThuTuWeb') IS NULL ALTER TABLE dbo.NhomMons ADD ThuTuWeb INT NOT NULL CONSTRAINT DF_NhomMons_ThuTuWeb DEFAULT (0);
            END
            """);

        // Bỏ hẳn sổ "Chi phí" cũ (không trừ quỹ, trùng với Phiếu chi): xóa bảng và dữ liệu. Tiền chi chỉ lấy từ Phiếu chi.
        await db.Database.ExecuteSqlRawAsync("IF OBJECT_ID(N'dbo.ChiPhis', N'U') IS NOT NULL DROP TABLE dbo.ChiPhis;");

        // Danh mục › Nguyên vật liệu kiểu CUKCUK: kho, nhóm NVL, đơn vị tính, đơn vị chuyển đổi nhiều dòng và các cột mới của NVL.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Khos', N'U') IS NULL
                CREATE TABLE dbo.Khos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(20) NOT NULL, Ten NVARCHAR(100) NOT NULL, GhiChu NVARCHAR(255) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_Khos_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Khos_Ma') CREATE UNIQUE INDEX IX_Khos_Ma ON dbo.Khos (Ma);
            IF OBJECT_ID(N'dbo.NhomNguyenVatLieus', N'U') IS NULL
                CREATE TABLE dbo.NhomNguyenVatLieus (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(20) NOT NULL, Ten NVARCHAR(100) NOT NULL, GhiChu NVARCHAR(255) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_NhomNguyenVatLieus_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhomNguyenVatLieus_Ma') CREATE UNIQUE INDEX IX_NhomNguyenVatLieus_Ma ON dbo.NhomNguyenVatLieus (Ma);
            IF OBJECT_ID(N'dbo.DonViTinhs', N'U') IS NULL
                CREATE TABLE dbo.DonViTinhs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ten NVARCHAR(30) NOT NULL, GhiChu NVARCHAR(255) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_DonViTinhs_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonViTinhs_Ten') CREATE UNIQUE INDEX IX_DonViTinhs_Ten ON dbo.DonViTinhs (Ten);
            IF OBJECT_ID(N'dbo.NguyenVatLieux', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.NguyenVatLieux', 'TinhChat') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD TinhChat NVARCHAR(30) NOT NULL CONSTRAINT DF_NguyenVatLieux_TinhChat DEFAULT (N'Nguyên vật liệu');
                IF COL_LENGTH('dbo.NguyenVatLieux', 'NhomNguyenVatLieuId') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD NhomNguyenVatLieuId INT NULL CONSTRAINT FK_NguyenVatLieux_NhomNguyenVatLieus_NhomNguyenVatLieuId REFERENCES dbo.NhomNguyenVatLieus (Id);
                IF COL_LENGTH('dbo.NguyenVatLieux', 'KhoNgamDinhId') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD KhoNgamDinhId INT NULL CONSTRAINT FK_NguyenVatLieux_Khos_KhoNgamDinhId REFERENCES dbo.Khos (Id);
                IF COL_LENGTH('dbo.NguyenVatLieux', 'HanSuDung') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD HanSuDung INT NOT NULL CONSTRAINT DF_NguyenVatLieux_HanSuDung DEFAULT (0);
                IF COL_LENGTH('dbo.NguyenVatLieux', 'DonViHanSuDung') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD DonViHanSuDung NVARCHAR(10) NOT NULL CONSTRAINT DF_NguyenVatLieux_DonViHanSuDung DEFAULT (N'Ngày');
                IF COL_LENGTH('dbo.NguyenVatLieux', 'TonToiThieu') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD TonToiThieu DECIMAL(18,3) NOT NULL CONSTRAINT DF_NguyenVatLieux_TonToiThieu DEFAULT (0);
                IF COL_LENGTH('dbo.NguyenVatLieux', 'GhiChu') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD GhiChu NVARCHAR(500) NULL;
                IF COL_LENGTH('dbo.NguyenVatLieux', 'NgungTheoDoi') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD NgungTheoDoi BIT NOT NULL CONSTRAINT DF_NguyenVatLieux_NgungTheoDoi DEFAULT (0);
                IF COL_LENGTH('dbo.NguyenVatLieux', 'MonAnId') IS NULL ALTER TABLE dbo.NguyenVatLieux ADD MonAnId INT NULL;
            END
            IF OBJECT_ID(N'dbo.DonViChuyenDoiNguyenLieus', N'U') IS NULL AND OBJECT_ID(N'dbo.NguyenVatLieux', N'U') IS NOT NULL
                CREATE TABLE dbo.DonViChuyenDoiNguyenLieus (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    NguyenVatLieuId INT NOT NULL CONSTRAINT FK_DonViChuyenDoiNguyenLieus_NguyenVatLieux_NguyenVatLieuId REFERENCES dbo.NguyenVatLieux (Id) ON DELETE CASCADE,
                    DonVi NVARCHAR(30) NOT NULL,
                    TyLe DECIMAL(18,6) NOT NULL CONSTRAINT CK_DonViChuyenDoiNguyenLieu_TyLe CHECK (TyLe > 0),
                    PhepTinh NVARCHAR(1) NOT NULL CONSTRAINT DF_DonViChuyenDoiNguyenLieus_PhepTinh DEFAULT (N'*') CONSTRAINT CK_DonViChuyenDoiNguyenLieu_PhepTinh CHECK (PhepTinh IN (N'*', N'/')),
                    ThuTu INT NOT NULL CONSTRAINT DF_DonViChuyenDoiNguyenLieus_ThuTu DEFAULT (0));
            IF OBJECT_ID(N'dbo.DonViChuyenDoiNguyenLieus', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DonViChuyenDoiNguyenLieus_NguyenVatLieuId_DonVi')
                CREATE UNIQUE INDEX IX_DonViChuyenDoiNguyenLieus_NguyenVatLieuId_DonVi ON dbo.DonViChuyenDoiNguyenLieus (NguyenVatLieuId, DonVi);
            IF OBJECT_ID(N'dbo.HoaDons', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.HoaDons', 'LyDoHuy') IS NULL ALTER TABLE dbo.HoaDons ADD LyDoHuy NVARCHAR(250) NULL;
                IF COL_LENGTH('dbo.HoaDons', 'HuyLuc') IS NULL ALTER TABLE dbo.HoaDons ADD HuyLuc DATETIME2 NULL;
                IF COL_LENGTH('dbo.HoaDons', 'NguoiHuyId') IS NULL ALTER TABLE dbo.HoaDons ADD NguoiHuyId INT NULL;
            END
            IF OBJECT_ID(N'dbo.NhanViens', N'U') IS NOT NULL AND COL_LENGTH('dbo.NhanViens', 'PhaiDoiMatKhau') IS NULL
                ALTER TABLE dbo.NhanViens ADD PhaiDoiMatKhau BIT NOT NULL CONSTRAINT DF_NhanViens_PhaiDoiMatKhau DEFAULT (0);
            IF OBJECT_ID(N'dbo.MaXacThucs', N'U') IS NULL
                CREATE TABLE dbo.MaXacThucs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    NhanVienId INT NOT NULL, Token NVARCHAR(64) NOT NULL, MaBam NVARCHAR(100) NOT NULL, Email NVARCHAR(100) NOT NULL,
                    TaoLuc DATETIME2 NOT NULL, HetHanLuc DATETIME2 NOT NULL,
                    SoLanSai INT NOT NULL CONSTRAINT DF_MaXacThucs_SoLanSai DEFAULT (0),
                    DaDungLuc DATETIME2 NULL, DiaChiIp NVARCHAR(60) NULL);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MaXacThucs_Token') CREATE UNIQUE INDEX IX_MaXacThucs_Token ON dbo.MaXacThucs (Token);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MaXacThucs_NhanVienId_TaoLuc') CREATE INDEX IX_MaXacThucs_NhanVienId_TaoLuc ON dbo.MaXacThucs (NhanVienId, TaoLuc);
            IF OBJECT_ID(N'dbo.NhomKhachHangs', N'U') IS NULL
                CREATE TABLE dbo.NhomKhachHangs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(20) NOT NULL, Ten NVARCHAR(100) NOT NULL, GhiChu NVARCHAR(255) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_NhomKhachHangs_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhomKhachHangs_Ma') CREATE UNIQUE INDEX IX_NhomKhachHangs_Ma ON dbo.NhomKhachHangs (Ma);
            IF OBJECT_ID(N'dbo.NhomNhaCungCaps', N'U') IS NULL
                CREATE TABLE dbo.NhomNhaCungCaps (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Ma NVARCHAR(20) NOT NULL, Ten NVARCHAR(100) NOT NULL, GhiChu NVARCHAR(255) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_NhomNhaCungCaps_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhomNhaCungCaps_Ma') CREATE UNIQUE INDEX IX_NhomNhaCungCaps_Ma ON dbo.NhomNhaCungCaps (Ma);
            IF OBJECT_ID(N'dbo.NhaCungCaps', N'U') IS NULL
                CREATE TABLE dbo.NhaCungCaps (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    LaCaNhan BIT NOT NULL CONSTRAINT DF_NhaCungCaps_LaCaNhan DEFAULT (0),
                    Ma NVARCHAR(30) NOT NULL, Ten NVARCHAR(200) NOT NULL, DiaChi NVARCHAR(255) NULL,
                    MaSoThue NVARCHAR(20) NULL, DienThoai NVARCHAR(20) NULL, Fax NVARCHAR(20) NULL, Email NVARCHAR(100) NULL,
                    NhomNhaCungCapId INT NULL CONSTRAINT FK_NhaCungCaps_NhomNhaCungCaps_NhomNhaCungCapId REFERENCES dbo.NhomNhaCungCaps (Id),
                    SoNoToiDa DECIMAL(18,2) NOT NULL CONSTRAINT DF_NhaCungCaps_SoNoToiDa DEFAULT (0),
                    HanNo INT NOT NULL CONSTRAINT DF_NhaCungCaps_HanNo DEFAULT (0),
                    SoTaiKhoan NVARCHAR(30) NULL, NganHang NVARCHAR(150) NULL,
                    XungHo NVARCHAR(20) NULL, NguoiLienHe NVARCHAR(100) NULL, ChucDanh NVARCHAR(100) NULL,
                    DiaChiLienHe NVARCHAR(255) NULL, DiDongLienHe NVARCHAR(20) NULL, EmailLienHe NVARCHAR(100) NULL,
                    GhiChu NVARCHAR(500) NULL,
                    NgungTheoDoi BIT NOT NULL CONSTRAINT DF_NhaCungCaps_NgungTheoDoi DEFAULT (0));
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NhaCungCaps_Ma') CREATE UNIQUE INDEX IX_NhaCungCaps_Ma ON dbo.NhaCungCaps (Ma);
            IF OBJECT_ID(N'dbo.NguyenVatLieuNhaCungCaps', N'U') IS NULL AND OBJECT_ID(N'dbo.NguyenVatLieux', N'U') IS NOT NULL
                CREATE TABLE dbo.NguyenVatLieuNhaCungCaps (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    NguyenVatLieuId INT NOT NULL CONSTRAINT FK_NguyenVatLieuNhaCungCaps_NguyenVatLieux_NguyenVatLieuId REFERENCES dbo.NguyenVatLieux (Id) ON DELETE CASCADE,
                    NhaCungCapId INT NOT NULL CONSTRAINT FK_NguyenVatLieuNhaCungCaps_NhaCungCaps_NhaCungCapId REFERENCES dbo.NhaCungCaps (Id) ON DELETE CASCADE,
                    ThuTu INT NOT NULL CONSTRAINT DF_NguyenVatLieuNhaCungCaps_ThuTu DEFAULT (0));
            IF OBJECT_ID(N'dbo.NguyenVatLieuNhaCungCaps', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_NguyenVatLieuNhaCungCaps_NguyenVatLieuId_NhaCungCapId')
                CREATE UNIQUE INDEX IX_NguyenVatLieuNhaCungCaps_NguyenVatLieuId_NhaCungCapId ON dbo.NguyenVatLieuNhaCungCaps (NguyenVatLieuId, NhaCungCapId);
            IF OBJECT_ID(N'dbo.KhachHangs', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.KhachHangs', 'Ma') IS NULL ALTER TABLE dbo.KhachHangs ADD Ma NVARCHAR(30) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'NhomKhachHangId') IS NULL ALTER TABLE dbo.KhachHangs ADD NhomKhachHangId INT NULL CONSTRAINT FK_KhachHangs_NhomKhachHangs_NhomKhachHangId REFERENCES dbo.NhomKhachHangs (Id);
                IF COL_LENGTH('dbo.KhachHangs', 'CCCD') IS NULL ALTER TABLE dbo.KhachHangs ADD CCCD NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'SoHoChieu') IS NULL ALTER TABLE dbo.KhachHangs ADD SoHoChieu NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'NgaySinh') IS NULL ALTER TABLE dbo.KhachHangs ADD NgaySinh DATETIME2 NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'GioiTinh') IS NULL ALTER TABLE dbo.KhachHangs ADD GioiTinh NVARCHAR(10) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'NgheNghiep') IS NULL ALTER TABLE dbo.KhachHangs ADD NgheNghiep NVARCHAR(100) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'TenCongTy') IS NULL ALTER TABLE dbo.KhachHangs ADD TenCongTy NVARCHAR(200) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'MaSoThue') IS NULL ALTER TABLE dbo.KhachHangs ADD MaSoThue NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'MaDonViQhns') IS NULL ALTER TABLE dbo.KhachHangs ADD MaDonViQhns NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.KhachHangs', 'GhiChu') IS NULL ALTER TABLE dbo.KhachHangs ADD GhiChu NVARCHAR(500) NULL;
            END
            IF OBJECT_ID(N'dbo.KhachHangs', N'U') IS NOT NULL AND COL_LENGTH('dbo.KhachHangs', 'Ma') IS NOT NULL
                EXEC(N'UPDATE dbo.KhachHangs SET Ma = N''KH'' + RIGHT(N''000000'' + CAST(Id AS NVARCHAR(10)), 6) WHERE Ma IS NULL OR Ma = N''''');
            IF OBJECT_ID(N'dbo.KhachHangs', N'U') IS NOT NULL AND COL_LENGTH('dbo.KhachHangs', 'Ma') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KhachHangs_Ma')
                EXEC(N'CREATE UNIQUE INDEX IX_KhachHangs_Ma ON dbo.KhachHangs (Ma) WHERE Ma IS NOT NULL');
            IF OBJECT_ID(N'dbo.MonAns', N'U') IS NOT NULL AND COL_LENGTH('dbo.MonAns', 'NgungBan') IS NULL
                ALTER TABLE dbo.MonAns ADD NgungBan BIT NOT NULL CONSTRAINT DF_MonAns_NgungBan DEFAULT (0);
            IF OBJECT_ID(N'dbo.DinhLuongMons', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.DinhLuongMons', 'DonViNhap') IS NULL ALTER TABLE dbo.DinhLuongMons ADD DonViNhap NVARCHAR(30) NULL;
                IF COL_LENGTH('dbo.DinhLuongMons', 'SoLuongNhap') IS NULL ALTER TABLE dbo.DinhLuongMons ADD SoLuongNhap DECIMAL(18,6) NULL;
            END
            """);

        // Yên chốt 05/12: bỏ cơ chế ép đổi mật khẩu → xóa dấu "phải đổi mật khẩu" còn sót trên các tài khoản cũ.
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.NhanViens', 'PhaiDoiMatKhau') IS NOT NULL
                EXEC(N'UPDATE dbo.NhanViens SET PhaiDoiMatKhau = 0 WHERE PhaiDoiMatKhau = 1');
            """);

        // Ràng buộc dữ liệu cho cột mới, tạo một lần.
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DatChos_TienCocYeuCau')
                ALTER TABLE dbo.DatChos ADD CONSTRAINT CK_DatChos_TienCocYeuCau CHECK (TienCocYeuCau >= 0);
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DatChos_XuLyCoc')
                ALTER TABLE dbo.DatChos ADD CONSTRAINT CK_DatChos_XuLyCoc
                CHECK (XuLyCoc IS NULL OR XuLyCoc IN (N'Giữ cọc', N'Chờ hoàn cọc', N'Đã hoàn cọc'));
            """);

        // 07/12: bỏ chức năng AI nhận diện thực đơn (đã có Nhập thực đơn từ Excel). Xóa 2 bảng của chức năng này;
        // xóa bảng dòng trước (có khóa ngoại tới phiên, món) rồi mới xóa bảng phiên.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.DongNhanDienThucDons', N'U') IS NOT NULL DROP TABLE dbo.DongNhanDienThucDons;
            IF OBJECT_ID(N'dbo.PhienNhanDienThucDons', N'U') IS NOT NULL DROP TABLE dbo.PhienNhanDienThucDons;
            """);

        await TaoThuTucThongKeAsync(db);
        await NangCapMuaHangAsync(db);
    }

    // Mục 2 – Mua hàng (sườn): kho trên từng dòng phiếu kho, liên kết chứng từ gốc, bảng phiếu nhập hàng và phân bổ trả nợ NCC.
    // Chỉ thêm cột/bảng còn thiếu, không đổi dữ liệu cũ (kho cho dòng cũ được gán ở NguyenVatLieuUtil.KhoiTaoAsync).
    public static async Task NangCapMuaHangAsync(NhaHangDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.ChiTietPhieuKhos', N'U') IS NOT NULL AND COL_LENGTH('dbo.ChiTietPhieuKhos', 'KhoId') IS NULL AND OBJECT_ID(N'dbo.Khos', N'U') IS NOT NULL
                ALTER TABLE dbo.ChiTietPhieuKhos ADD KhoId INT NULL CONSTRAINT FK_ChiTietPhieuKhos_Khos_KhoId REFERENCES dbo.Khos (Id);
            IF OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.PhieuKhos', 'NguonId') IS NULL ALTER TABLE dbo.PhieuKhos ADD NguonId INT NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'LyDo') IS NULL ALTER TABLE dbo.PhieuKhos ADD LyDo NVARCHAR(100) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'NhaCungCapId') IS NULL ALTER TABLE dbo.PhieuKhos ADD NhaCungCapId INT NULL;
            END
            IF OBJECT_ID(N'dbo.NhaCungCaps', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.NhaCungCaps', 'NgayCap') IS NULL ALTER TABLE dbo.NhaCungCaps ADD NgayCap DATETIME2 NULL;
                IF COL_LENGTH('dbo.NhaCungCaps', 'NoiCap') IS NULL ALTER TABLE dbo.NhaCungCaps ADD NoiCap NVARCHAR(100) NULL;
            END
            """);
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.ChiTietPhieuKhos', N'U') IS NOT NULL AND COL_LENGTH('dbo.ChiTietPhieuKhos', 'KhoId') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ChiTietPhieuKhos_NguyenVatLieuId_KhoId')
                CREATE INDEX IX_ChiTietPhieuKhos_NguyenVatLieuId_KhoId ON dbo.ChiTietPhieuKhos (NguyenVatLieuId, KhoId);
            IF OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL AND COL_LENGTH('dbo.PhieuKhos', 'NguonId') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuKhos_Nguon_NguonId')
                CREATE INDEX IX_PhieuKhos_Nguon_NguonId ON dbo.PhieuKhos (Nguon, NguonId);
            IF OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NULL AND OBJECT_ID(N'dbo.NhaCungCaps', N'U') IS NOT NULL
                CREATE TABLE dbo.PhieuNhapHangs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    SoPhieu NVARCHAR(30) NOT NULL,
                    Ngay DATETIME2 NOT NULL,
                    NhaCungCapId INT NULL CONSTRAINT FK_PhieuNhapHangs_NhaCungCaps_NhaCungCapId REFERENCES dbo.NhaCungCaps (Id),
                    HinhThuc NVARCHAR(20) NOT NULL,
                    Quy NVARCHAR(20) NULL,
                    TheNganHangId INT NULL CONSTRAINT FK_PhieuNhapHangs_TheNganHangs_TheNganHangId REFERENCES dbo.TheNganHangs (Id),
                    DienGiai NVARCHAR(500) NULL,
                    TongTien DECIMAL(18,2) NOT NULL CONSTRAINT DF_PhieuNhapHangs_TongTien DEFAULT (0),
                    NhanVienId INT NOT NULL,
                    TaoLuc DATETIME2 NOT NULL,
                    CapNhatLuc DATETIME2 NULL,
                    PhieuKhoId INT NULL,
                    GiaoDichQuyId INT NULL,
                    CONSTRAINT CK_PhieuNhapHang_HinhThuc CHECK (HinhThuc IN (N'Ghi nợ', N'Thanh toán ngay')),
                    CONSTRAINT CK_PhieuNhapHang_GhiNoCoNcc CHECK (HinhThuc <> N'Ghi nợ' OR NhaCungCapId IS NOT NULL),
                    CONSTRAINT CK_PhieuNhapHang_TongTien CHECK (TongTien >= 0));
            IF OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuNhapHangs_SoPhieu')
                CREATE UNIQUE INDEX IX_PhieuNhapHangs_SoPhieu ON dbo.PhieuNhapHangs (SoPhieu);
            IF OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuNhapHangs_NhaCungCapId_Ngay')
                CREATE INDEX IX_PhieuNhapHangs_NhaCungCapId_Ngay ON dbo.PhieuNhapHangs (NhaCungCapId, Ngay);
            IF OBJECT_ID(N'dbo.ChiTietPhieuNhapHangs', N'U') IS NULL AND OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL
                CREATE TABLE dbo.ChiTietPhieuNhapHangs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    PhieuNhapHangId INT NOT NULL CONSTRAINT FK_ChiTietPhieuNhapHangs_PhieuNhapHangs_PhieuNhapHangId REFERENCES dbo.PhieuNhapHangs (Id) ON DELETE CASCADE,
                    NguyenVatLieuId INT NOT NULL CONSTRAINT FK_ChiTietPhieuNhapHangs_NguyenVatLieux_NguyenVatLieuId REFERENCES dbo.NguyenVatLieux (Id),
                    DonVi NVARCHAR(30) NOT NULL,
                    KhoId INT NOT NULL CONSTRAINT FK_ChiTietPhieuNhapHangs_Khos_KhoId REFERENCES dbo.Khos (Id),
                    SoLuong DECIMAL(18,6) NOT NULL,
                    DonGia DECIMAL(18,2) NOT NULL,
                    ThanhTien DECIMAL(18,2) NOT NULL,
                    ThuTu INT NOT NULL CONSTRAINT DF_ChiTietPhieuNhapHangs_ThuTu DEFAULT (0),
                    CONSTRAINT CK_ChiTietPhieuNhapHang_SoLuong CHECK (SoLuong > 0),
                    CONSTRAINT CK_ChiTietPhieuNhapHang_DonGia CHECK (DonGia >= 0));
            IF OBJECT_ID(N'dbo.PhanBoTraNoNhaCungCaps', N'U') IS NULL AND OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL
                CREATE TABLE dbo.PhanBoTraNoNhaCungCaps (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    GiaoDichQuyId INT NOT NULL CONSTRAINT FK_PhanBoTraNoNhaCungCaps_GiaoDichQuys_GiaoDichQuyId REFERENCES dbo.GiaoDichQuys (Id) ON DELETE CASCADE,
                    PhieuNhapHangId INT NOT NULL CONSTRAINT FK_PhanBoTraNoNhaCungCaps_PhieuNhapHangs_PhieuNhapHangId REFERENCES dbo.PhieuNhapHangs (Id),
                    SoTien DECIMAL(18,2) NOT NULL,
                    CONSTRAINT CK_PhanBoTraNoNhaCungCap_SoTien CHECK (SoTien > 0));
            IF OBJECT_ID(N'dbo.PhanBoTraNoNhaCungCaps', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhanBoTraNoNhaCungCaps_GiaoDichQuyId_PhieuNhapHangId')
                CREATE UNIQUE INDEX IX_PhanBoTraNoNhaCungCaps_GiaoDichQuyId_PhieuNhapHangId ON dbo.PhanBoTraNoNhaCungCaps (GiaoDichQuyId, PhieuNhapHangId);
            IF OBJECT_ID(N'dbo.TepPhieuNhapHangs', N'U') IS NULL AND OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL
                CREATE TABLE dbo.TepPhieuNhapHangs (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    PhieuNhapHangId INT NOT NULL CONSTRAINT FK_TepPhieuNhapHangs_PhieuNhapHangs_PhieuNhapHangId REFERENCES dbo.PhieuNhapHangs (Id) ON DELETE CASCADE,
                    TenGoc NVARCHAR(200) NOT NULL,
                    DuongDan NVARCHAR(300) NOT NULL,
                    KichThuoc BIGINT NOT NULL,
                    TaiLuc DATETIME2 NOT NULL);
            """);
        // Mục 2 – Nhập hàng (đợt giao diện): cột bổ sung theo màn hình CUKCUK.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.PhieuNhapHangs', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'NguoiGiao') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD NguoiGiao NVARCHAR(100) NULL;
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'ThamChieu') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD ThamChieu NVARCHAR(100) NULL;
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'NhanVienMuaHangId') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD NhanVienMuaHangId INT NULL;
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'NhanKemHoaDon') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD NhanKemHoaDon BIT NOT NULL CONSTRAINT DF_PhieuNhapHangs_NhanKemHoaDon DEFAULT (0);
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'KyHieuHoaDon') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD KyHieuHoaDon NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'SoHoaDon') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD SoHoaDon NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.PhieuNhapHangs', 'NgayHoaDon') IS NULL ALTER TABLE dbo.PhieuNhapHangs ADD NgayHoaDon DATETIME2 NULL;
            END
            IF OBJECT_ID(N'dbo.ChiTietPhieuNhapHangs', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.ChiTietPhieuNhapHangs', 'HanSuDung') IS NULL ALTER TABLE dbo.ChiTietPhieuNhapHangs ADD HanSuDung DATETIME2 NULL;
                IF COL_LENGTH('dbo.ChiTietPhieuNhapHangs', 'GhiChu') IS NULL ALTER TABLE dbo.ChiTietPhieuNhapHangs ADD GhiChu NVARCHAR(250) NULL;
            END
            """);

        // Mục 3 – Kho: phiếu xuất kho / chuyển kho kiểu CUKCUK (loại chứng từ, đối tượng, kho nhập của dòng chuyển kho...),
        // tài liệu đính kèm phiếu kho và bảng hóa đơn đã xuất kho bán hàng. Chạy lại nhiều lần không lỗi.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.PhieuKhos', 'LoaiChungTu') IS NULL ALTER TABLE dbo.PhieuKhos ADD LoaiChungTu NVARCHAR(60) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'DoiTuongLoai') IS NULL ALTER TABLE dbo.PhieuKhos ADD DoiTuongLoai NVARCHAR(20) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'DoiTuongId') IS NULL ALTER TABLE dbo.PhieuKhos ADD DoiTuongId INT NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'DoiTuong') IS NULL ALTER TABLE dbo.PhieuKhos ADD DoiTuong NVARCHAR(200) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'DiaChi') IS NULL ALTER TABLE dbo.PhieuKhos ADD DiaChi NVARCHAR(255) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'ThamChieu') IS NULL ALTER TABLE dbo.PhieuKhos ADD ThamChieu NVARCHAR(100) NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'NguoiVanChuyenId') IS NULL ALTER TABLE dbo.PhieuKhos ADD NguoiVanChuyenId INT NULL;
                IF COL_LENGTH('dbo.PhieuKhos', 'CapNhatLuc') IS NULL ALTER TABLE dbo.PhieuKhos ADD CapNhatLuc DATETIME2 NULL;
                -- Thêm loại "Chuyển" vào ràng buộc loại phiếu.
                IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PhieuKho_Loai' AND definition NOT LIKE N'%Chuy%')
                    ALTER TABLE dbo.PhieuKhos DROP CONSTRAINT CK_PhieuKho_Loai;
                IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PhieuKho_Loai')
                    ALTER TABLE dbo.PhieuKhos ADD CONSTRAINT CK_PhieuKho_Loai CHECK ([Loai] IN (N'Nhập', N'Xuất', N'Chuyển'));
            END
            IF OBJECT_ID(N'dbo.ChiTietPhieuKhos', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'KhoNhapId') IS NULL
                    ALTER TABLE dbo.ChiTietPhieuKhos ADD KhoNhapId INT NULL CONSTRAINT FK_ChiTietPhieuKhos_Khos_KhoNhapId REFERENCES dbo.Khos (Id);
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'DonViNhap') IS NULL ALTER TABLE dbo.ChiTietPhieuKhos ADD DonViNhap NVARCHAR(30) NULL;
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'SoLuongNhap') IS NULL ALTER TABLE dbo.ChiTietPhieuKhos ADD SoLuongNhap DECIMAL(18,6) NULL;
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'HanSuDung') IS NULL ALTER TABLE dbo.ChiTietPhieuKhos ADD HanSuDung DATETIME2 NULL;
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'GhiChu') IS NULL ALTER TABLE dbo.ChiTietPhieuKhos ADD GhiChu NVARCHAR(250) NULL;
                IF COL_LENGTH('dbo.ChiTietPhieuKhos', 'ThuTu') IS NULL ALTER TABLE dbo.ChiTietPhieuKhos ADD ThuTu INT NOT NULL CONSTRAINT DF_ChiTietPhieuKhos_ThuTu DEFAULT (0);
            END
            IF OBJECT_ID(N'dbo.TepPhieuKhos', N'U') IS NULL AND OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL
                CREATE TABLE dbo.TepPhieuKhos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    PhieuKhoId INT NOT NULL CONSTRAINT FK_TepPhieuKhos_PhieuKhos_PhieuKhoId REFERENCES dbo.PhieuKhos (Id) ON DELETE CASCADE,
                    TenGoc NVARCHAR(200) NOT NULL,
                    DuongDan NVARCHAR(300) NOT NULL,
                    KichThuoc BIGINT NOT NULL,
                    TaiLuc DATETIME2 NOT NULL);
            IF OBJECT_ID(N'dbo.XuatKhoHoaDons', N'U') IS NULL AND OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.HoaDons', N'U') IS NOT NULL
                CREATE TABLE dbo.XuatKhoHoaDons (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    HoaDonId INT NOT NULL CONSTRAINT FK_XuatKhoHoaDons_HoaDons_HoaDonId REFERENCES dbo.HoaDons (Id),
                    ChiTietDonId INT NOT NULL CONSTRAINT FK_XuatKhoHoaDons_ChiTietDons_ChiTietDonId REFERENCES dbo.ChiTietDons (Id),
                    PhieuKhoId INT NULL CONSTRAINT FK_XuatKhoHoaDons_PhieuKhos_PhieuKhoId REFERENCES dbo.PhieuKhos (Id) ON DELETE SET NULL,
                    SoLuongMon INT NOT NULL CONSTRAINT DF_XuatKhoHoaDons_SoLuongMon DEFAULT (0),
                    Luc DATETIME2 NOT NULL);
            IF OBJECT_ID(N'dbo.XuatKhoHoaDons', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_XuatKhoHoaDons_ChiTietDonId')
                CREATE UNIQUE INDEX IX_XuatKhoHoaDons_ChiTietDonId ON dbo.XuatKhoHoaDons (ChiTietDonId);
            IF OBJECT_ID(N'dbo.XuatKhoHoaDons', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_XuatKhoHoaDons_HoaDonId')
                CREATE INDEX IX_XuatKhoHoaDons_HoaDonId ON dbo.XuatKhoHoaDons (HoaDonId);
            IF OBJECT_ID(N'dbo.PhieuKhos', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PhieuKhos_Loai_Ngay')
                CREATE INDEX IX_PhieuKhos_Loai_Ngay ON dbo.PhieuKhos (Loai, Ngay);
            -- Kho › Kiểm kê kho: biên bản, dòng NVL, thành viên tham gia, tài liệu đính kèm.
            IF OBJECT_ID(N'dbo.KiemKeKhos', N'U') IS NULL AND OBJECT_ID(N'dbo.Khos', N'U') IS NOT NULL
                CREATE TABLE dbo.KiemKeKhos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    SoPhieu NVARCHAR(50) NOT NULL,
                    KhoId INT NOT NULL CONSTRAINT FK_KiemKeKhos_Khos_KhoId REFERENCES dbo.Khos (Id),
                    DenNgay DATETIME2 NOT NULL,
                    Ngay DATETIME2 NOT NULL,
                    MucDich NVARCHAR(255) NULL,
                    KetLuan NVARCHAR(1000) NULL,
                    NguoiLapId INT NOT NULL,
                    CapNhatLuc DATETIME2 NULL);
            IF OBJECT_ID(N'dbo.KiemKeKhos', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KiemKeKhos_SoPhieu')
                CREATE UNIQUE INDEX IX_KiemKeKhos_SoPhieu ON dbo.KiemKeKhos (SoPhieu);
            IF OBJECT_ID(N'dbo.ChiTietKiemKeKhos', N'U') IS NULL AND OBJECT_ID(N'dbo.KiemKeKhos', N'U') IS NOT NULL
                CREATE TABLE dbo.ChiTietKiemKeKhos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    KiemKeKhoId INT NOT NULL CONSTRAINT FK_ChiTietKiemKeKhos_KiemKeKhos_KiemKeKhoId REFERENCES dbo.KiemKeKhos (Id) ON DELETE CASCADE,
                    NguyenVatLieuId INT NOT NULL CONSTRAINT FK_ChiTietKiemKeKhos_NguyenVatLieux_NguyenVatLieuId REFERENCES dbo.NguyenVatLieux (Id),
                    TheoSo DECIMAL(18,6) NOT NULL,
                    KiemKe DECIMAL(18,6) NOT NULL,
                    DonGia DECIMAL(18,2) NOT NULL,
                    NguyenNhan NVARCHAR(250) NULL,
                    ThuTu INT NOT NULL CONSTRAINT DF_ChiTietKiemKeKhos_ThuTu DEFAULT (0));
            IF OBJECT_ID(N'dbo.ThanhVienKiemKeKhos', N'U') IS NULL AND OBJECT_ID(N'dbo.KiemKeKhos', N'U') IS NOT NULL
                CREATE TABLE dbo.ThanhVienKiemKeKhos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    KiemKeKhoId INT NOT NULL CONSTRAINT FK_ThanhVienKiemKeKhos_KiemKeKhos_KiemKeKhoId REFERENCES dbo.KiemKeKhos (Id) ON DELETE CASCADE,
                    NhanVienId INT NULL,
                    HoTen NVARCHAR(100) NOT NULL,
                    ChucDanh NVARCHAR(100) NULL,
                    DaiDien NVARCHAR(150) NULL,
                    ThuTu INT NOT NULL CONSTRAINT DF_ThanhVienKiemKeKhos_ThuTu DEFAULT (0));
            -- Quản lý bán hàng › Khuyến mại (kiểu danh mục CUKCUK): mã, thời gian áp dụng, ghi chú; gán mã KM + Id cho chương trình cũ.
            IF OBJECT_ID(N'dbo.KhuyenMais', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH('dbo.KhuyenMais', 'Ma') IS NULL ALTER TABLE dbo.KhuyenMais ADD Ma NVARCHAR(30) NULL;
                IF COL_LENGTH('dbo.KhuyenMais', 'TuNgay') IS NULL ALTER TABLE dbo.KhuyenMais ADD TuNgay DATETIME2 NULL;
                IF COL_LENGTH('dbo.KhuyenMais', 'DenNgay') IS NULL ALTER TABLE dbo.KhuyenMais ADD DenNgay DATETIME2 NULL;
                IF COL_LENGTH('dbo.KhuyenMais', 'GhiChu') IS NULL ALTER TABLE dbo.KhuyenMais ADD GhiChu NVARCHAR(500) NULL;
                IF COL_LENGTH('dbo.KhuyenMais', 'CapNhatLuc') IS NULL ALTER TABLE dbo.KhuyenMais ADD CapNhatLuc DATETIME2 NULL;
            END
            IF OBJECT_ID(N'dbo.KhuyenMais', N'U') IS NOT NULL AND COL_LENGTH('dbo.KhuyenMais', 'Ma') IS NOT NULL
                EXEC(N'UPDATE dbo.KhuyenMais SET Ma = N''KM'' + RIGHT(N''000000'' + CAST(Id AS NVARCHAR(10)), 6) WHERE Ma IS NULL OR Ma = N''''');
            IF OBJECT_ID(N'dbo.KhuyenMais', N'U') IS NOT NULL AND COL_LENGTH('dbo.KhuyenMais', 'Ma') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_KhuyenMais_Ma')
                EXEC(N'CREATE UNIQUE INDEX IX_KhuyenMais_Ma ON dbo.KhuyenMais (Ma) WHERE Ma IS NOT NULL');
            IF OBJECT_ID(N'dbo.TepKiemKeKhos', N'U') IS NULL AND OBJECT_ID(N'dbo.KiemKeKhos', N'U') IS NOT NULL
                CREATE TABLE dbo.TepKiemKeKhos (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    KiemKeKhoId INT NOT NULL CONSTRAINT FK_TepKiemKeKhos_KiemKeKhos_KiemKeKhoId REFERENCES dbo.KiemKeKhos (Id) ON DELETE CASCADE,
                    TenGoc NVARCHAR(200) NOT NULL,
                    DuongDan NVARCHAR(300) NOT NULL,
                    KichThuoc BIGINT NOT NULL,
                    TaiLuc DATETIME2 NOT NULL);
            """);
    }

    // Lab 6 – Bài 2: hai stored procedure thống kê. CREATE OR ALTER nên chạy lại nhiều lần vẫn an toàn,
    // sửa nội dung thủ tục ở đây thì lần chạy sau tự cập nhật. Mỗi thủ tục là một lệnh riêng (CREATE PROCEDURE phải đứng đầu batch).
    public static async Task TaoThuTucThongKeAsync(NhaHangDbContext db)
    {
        // 5 (hoặc @SoMon) món bán chạy nhất: tính trên hóa đơn ĐÃ THANH TOÁN lập trong khoảng ngày, bỏ món đã hủy và phần trả lại,
        // sắp theo tổng số lượng giảm dần; kèm doanh thu từng món. @SoMon NULL hoặc <= 0 = lấy tất cả (dùng cho bảng báo cáo).
        // @LoaiMon: N'Đồ uống' = chỉ thức uống (đề: "5 thức uống bán chạy"); NULL = mọi món.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE OR ALTER PROCEDURE dbo.sp_ThongKeMonBanChay
                @TuNgay DATE,
                @DenNgay DATE,
                @SoMon INT = 5,
                @LoaiMon NVARCHAR(50) = NULL
            AS
            BEGIN
                SET NOCOUNT ON;
                WITH ChiTietDaBan AS (
                    SELECT c.MonAnId,
                           CASE WHEN c.SoLuong - c.SoLuongTraLai > 0 THEN c.SoLuong - c.SoLuongTraLai ELSE 0 END AS SoLuong,
                           c.DonGia
                    FROM dbo.ChiTietDons c
                    INNER JOIN dbo.HoaDons h ON h.DonHangId = c.DonHangId
                    WHERE h.TrangThai = N'Đã thanh toán'
                      AND h.LapLuc >= @TuNgay AND h.LapLuc < DATEADD(DAY, 1, @DenNgay)
                      AND c.TrangThai <> N'Đã hủy'
                )
                SELECT TOP (CASE WHEN @SoMon IS NULL OR @SoMon <= 0 THEN 2147483647 ELSE @SoMon END)
                       m.Id AS MonAnId,
                       ISNULL(m.MaMon, N'MON' + RIGHT(N'000' + CAST(m.Id AS NVARCHAR(10)), 3)) AS MaMon,
                       m.Ten, m.Nhom, m.DonVi,
                       SUM(ct.SoLuong) AS TongSoLuong,
                       SUM(ct.SoLuong * ct.DonGia) AS DoanhThu
                FROM ChiTietDaBan ct
                INNER JOIN dbo.MonAns m ON m.Id = ct.MonAnId
                WHERE @LoaiMon IS NULL OR m.LoaiMon = @LoaiMon
                GROUP BY m.Id, m.MaMon, m.Ten, m.Nhom, m.DonVi
                HAVING SUM(ct.SoLuong) > 0
                ORDER BY TongSoLuong DESC, DoanhThu DESC, m.Ten;
            END
            """);

        // Doanh thu theo ngày: số hóa đơn đã thanh toán và tổng phải thu từng ngày lập hóa đơn, ngày tăng dần.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE OR ALTER PROCEDURE dbo.sp_ThongKeDoanhThuTheoNgay
                @TuNgay DATE,
                @DenNgay DATE
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT CAST(h.LapLuc AS DATE) AS Ngay,
                       COUNT(*) AS SoHoaDon,
                       SUM(h.PhaiThu) AS DoanhThu
                FROM dbo.HoaDons h
                WHERE h.TrangThai = N'Đã thanh toán'
                  AND h.LapLuc >= @TuNgay AND h.LapLuc < DATEADD(DAY, 1, @DenNgay)
                GROUP BY CAST(h.LapLuc AS DATE)
                ORDER BY Ngay;
            END
            """);
    }

    // ===================== KHÓA NGOẠI BỔ SUNG (07/12) =====================
    // Các cột Id trước đây chỉ nối "bằng lời" (thêm bằng ALTER TABLE ADD, chưa có ràng buộc) nay được gắn khóa ngoại.
    // Tên khóa và chỉ mục theo quy ước của EF (FK_Bang_BangCha_Cot, IX_Bang_Cot) để trùng với CSDL tạo mới bằng EnsureCreated
    // (khai báo tương ứng ở NhaHangDbContext). Mỗi khóa chạy riêng: lỗi ở một khóa không chặn các khóa còn lại.
    // Cố ý KHÔNG nối: NhatKyTaiKhoans (giữ lịch sử khi xóa nhân viên, ghi cả đăng nhập sai bằng tên không tồn tại),
    // PhieuKhos.NguonId / DoiTuongId (một cột trỏ nhiều bảng), các cột lưu tên lúc lập chứng từ (nhóm món, đơn vị tính...).
    private enum XuLyMoCoi { DeTrong, Xoa, GiuNguyen }

    // KhiXoa: hành động khi xóa dòng ở bảng cha. MoCoi: cách xử lý Id trỏ tới dòng không còn tồn tại trước khi thêm khóa
    // (DeTrong = để trống, Xoa = xóa dòng con, GiuNguyen = không sửa dữ liệu và chưa thêm khóa, ghi log để người vận hành xem).
    private sealed record KhoaNgoai(string Bang, string Cot, string BangCha, string KhiXoa, XuLyMoCoi MoCoi);

    private static readonly KhoaNgoai[] DsKhoaNgoai =
    [
        new("HoaDons", "KhuyenMaiId", "KhuyenMais", "NO ACTION", XuLyMoCoi.DeTrong),
        // Người làm trên chứng từ: nhân viên đã có chứng từ thì không xóa được (chỉ Ngừng làm việc).
        new("GiaoDichQuys", "NguoiLapId", "NhanViens", "NO ACTION", XuLyMoCoi.DeTrong),
        new("PhieuNhapHangs", "NhanVienId", "NhanViens", "NO ACTION", XuLyMoCoi.GiuNguyen),
        new("PhieuNhapHangs", "NhanVienMuaHangId", "NhanViens", "NO ACTION", XuLyMoCoi.DeTrong),
        new("PhieuKhos", "NguoiVanChuyenId", "NhanViens", "NO ACTION", XuLyMoCoi.DeTrong),
        new("KiemKeKhos", "NguoiLapId", "NhanViens", "NO ACTION", XuLyMoCoi.GiuNguyen),
        new("HoaDons", "NguoiHuyId", "NhanViens", "NO ACTION", XuLyMoCoi.DeTrong),
        new("ThuTiens", "NguoiDoiChieuId", "NhanViens", "NO ACTION", XuLyMoCoi.DeTrong),
        // Thông tin phụ: xóa nhân viên thì để trống (ban kiểm kê đã lưu sẵn họ tên).
        new("ThanhVienKiemKeKhos", "NhanVienId", "NhanViens", "SET NULL", XuLyMoCoi.DeTrong),
        new("SoDuBanDaus", "NguoiCapNhatId", "NhanViens", "SET NULL", XuLyMoCoi.DeTrong),
        new("ThietLapHeThongs", "NguoiCapNhatId", "NhanViens", "SET NULL", XuLyMoCoi.DeTrong),
        // Mã OTP là dữ liệu tạm: xóa theo nhân viên.
        new("MaXacThucs", "NhanVienId", "NhanViens", "CASCADE", XuLyMoCoi.Xoa),
        // Địa chỉ hành chính: mã không có trong danh mục thì giữ nguyên (tên đơn vị vẫn lưu kèm), chưa thêm khóa.
        new("NhanViens", "MaTinh", "TinhThanhs", "NO ACTION", XuLyMoCoi.GiuNguyen),
        new("NhanViens", "MaXa", "PhuongXas", "NO ACTION", XuLyMoCoi.GiuNguyen),
        new("GiaoDichQuys", "MaTinh", "TinhThanhs", "NO ACTION", XuLyMoCoi.GiuNguyen),
        new("GiaoDichQuys", "MaXa", "PhuongXas", "NO ACTION", XuLyMoCoi.GiuNguyen),
        // Liên kết giữa chứng từ / danh mục.
        new("DonHangs", "GhepVaoDonId", "DonHangs", "NO ACTION", XuLyMoCoi.DeTrong),
        new("NguyenVatLieux", "MonAnId", "MonAns", "NO ACTION", XuLyMoCoi.DeTrong),
        new("PhieuKhos", "NhaCungCapId", "NhaCungCaps", "NO ACTION", XuLyMoCoi.DeTrong),
        new("PhieuNhapHangs", "PhieuKhoId", "PhieuKhos", "NO ACTION", XuLyMoCoi.DeTrong),
        new("PhieuNhapHangs", "GiaoDichQuyId", "GiaoDichQuys", "NO ACTION", XuLyMoCoi.DeTrong),
    ];

    // Gọi sau khi nạp danh mục địa chỉ (ChuongTrinh.cs). Trả về các khóa chưa thêm được kèm lý do để ghi log.
    public static async Task<List<string>> ThemKhoaNgoaiAsync(NhaHangDbContext db)
    {
        var chuaThem = new List<string>();
        foreach (var k in DsKhoaNgoai)
        {
            var ten = $"FK_{k.Bang}_{k.BangCha}_{k.Cot}";
            try
            {
                // Bảng / cột chưa có, hoặc cột đã có khóa ngoại (kể cả khóa do EnsureCreated tạo) thì bỏ qua.
                var sqlCanThem = $"""
                    SELECT CASE WHEN OBJECT_ID(N'dbo.{k.Bang}', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.{k.BangCha}', N'U') IS NOT NULL
                        AND COL_LENGTH('dbo.{k.Bang}', '{k.Cot}') IS NOT NULL
                        AND NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns f
                            WHERE f.parent_object_id = OBJECT_ID(N'dbo.{k.Bang}')
                              AND f.parent_column_id = COLUMNPROPERTY(OBJECT_ID(N'dbo.{k.Bang}'), '{k.Cot}', 'ColumnId'))
                        THEN 1 ELSE 0 END AS Value
                    """;
                if (await db.Database.SqlQueryRaw<int>(sqlCanThem).FirstAsync() == 1)
                {
                    var dieuKienMoCoi = $"c.{k.Cot} IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.{k.BangCha} p WHERE p.Id = c.{k.Cot})";
                    var sqlDem = $"SELECT COUNT(*) AS Value FROM dbo.{k.Bang} c WHERE {dieuKienMoCoi}";
                    var soMoCoi = await db.Database.SqlQueryRaw<int>(sqlDem).FirstAsync();
                    if (soMoCoi > 0 && k.MoCoi == XuLyMoCoi.GiuNguyen)
                    {
                        chuaThem.Add($"{ten}: {soMoCoi} dòng của {k.Bang}.{k.Cot} trỏ tới {k.BangCha} không còn tồn tại (giữ nguyên dữ liệu).");
                        continue;
                    }
                    if (soMoCoi > 0)
                    {
                        var sqlDon = k.MoCoi == XuLyMoCoi.Xoa
                            ? $"DELETE c FROM dbo.{k.Bang} c WHERE {dieuKienMoCoi}"
                            : $"UPDATE c SET c.{k.Cot} = NULL FROM dbo.{k.Bang} c WHERE {dieuKienMoCoi}";
                        await db.Database.ExecuteSqlRawAsync(sqlDon);
                    }
                    var sqlKhoa = $"ALTER TABLE dbo.{k.Bang} ADD CONSTRAINT {ten} FOREIGN KEY ({k.Cot}) REFERENCES dbo.{k.BangCha} (Id) ON DELETE {k.KhiXoa}";
                    await db.Database.ExecuteSqlRawAsync(sqlKhoa);
                }
                // Chỉ mục cho cột khóa ngoại (như EF): chỉ tạo khi chưa có chỉ mục nào bắt đầu bằng cột này.
                var sqlChiMuc = $"""
                    IF COL_LENGTH('dbo.{k.Bang}', '{k.Cot}') IS NOT NULL
                       AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic
                           WHERE ic.object_id = OBJECT_ID(N'dbo.{k.Bang}') AND ic.key_ordinal = 1
                             AND ic.column_id = COLUMNPROPERTY(OBJECT_ID(N'dbo.{k.Bang}'), '{k.Cot}', 'ColumnId'))
                        CREATE INDEX IX_{k.Bang}_{k.Cot} ON dbo.{k.Bang} ({k.Cot});
                    """;
                await db.Database.ExecuteSqlRawAsync(sqlChiMuc);
            }
            catch (Exception loi) when (loi is not OperationCanceledException)
            {
                chuaThem.Add($"{ten}: {loi.Message}");
            }
        }
        return chuaThem;
    }
}
