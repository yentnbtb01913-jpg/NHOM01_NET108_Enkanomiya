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
            ("LaBanThanhPham", "ALTER TABLE dbo.MonAns ADD LaBanThanhPham BIT NOT NULL CONSTRAINT DF_MonAns_LaBanThanhPham DEFAULT (0);")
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
        // Ràng buộc dữ liệu cho cột mới, tạo một lần.
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DatChos_TienCocYeuCau')
                ALTER TABLE dbo.DatChos ADD CONSTRAINT CK_DatChos_TienCocYeuCau CHECK (TienCocYeuCau >= 0);
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DatChos_XuLyCoc')
                ALTER TABLE dbo.DatChos ADD CONSTRAINT CK_DatChos_XuLyCoc
                CHECK (XuLyCoc IS NULL OR XuLyCoc IN (N'Giữ cọc', N'Chờ hoàn cọc', N'Đã hoàn cọc'));
            """);
    }
}
