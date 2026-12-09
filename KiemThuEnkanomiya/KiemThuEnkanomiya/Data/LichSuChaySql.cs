using KiemThuEnkanomiya.Utilities;

namespace KiemThuEnkanomiya.Data;

/// <summary>
/// Lưu lịch sử chạy kiểm thử vào SQL Server, cùng database kiểm thử:
///  - KiemThu_LuotChay: mỗi lượt chạy một dòng (bắt đầu, kết thúc, số ca đạt / rớt, file nhật ký).
///  - KiemThu_KetQuaCa: kết quả từng ca của lượt chạy (trạng thái, thời gian, lỗi, ảnh, kiểm chứng SQL).
/// Hai bảng có tiền tố KiemThu_ nên không đụng tới bảng của web Enkanomiya. Chưa có thì tự tạo.
/// </summary>
public static class LichSuChaySql
{
    private const string TaoBang =
        """
        IF OBJECT_ID(N'dbo.KiemThu_LuotChay', N'U') IS NULL
        CREATE TABLE dbo.KiemThu_LuotChay (
            Id           int IDENTITY(1,1) PRIMARY KEY,
            BatDau       datetimeoffset NOT NULL,
            KetThuc      datetimeoffset NOT NULL,
            MayChay      nvarchar(100)  NOT NULL,
            TongCa       int NOT NULL,
            Dat          int NOT NULL,
            Rot          int NOT NULL,
            Khac         int NOT NULL,
            FileNhatKy   nvarchar(400)  NULL
        );
        IF OBJECT_ID(N'dbo.KiemThu_KetQuaCa', N'U') IS NULL
        CREATE TABLE dbo.KiemThu_KetQuaCa (
            Id           int IDENTITY(1,1) PRIMARY KEY,
            LuotChayId   int NOT NULL REFERENCES dbo.KiemThu_LuotChay(Id),
            TenCa        nvarchar(200)  NOT NULL,
            LopTest      nvarchar(200)  NOT NULL,
            TenDayDu     nvarchar(400)  NOT NULL,
            KetQua       nvarchar(20)   NOT NULL,
            ThoiGianGiay float          NOT NULL,
            HoanThanhLuc datetimeoffset NOT NULL,
            Loi          nvarchar(max)  NULL,
            AnhChup      nvarchar(400)  NULL,
            KiemChungSql nvarchar(max)  NULL
        );
        -- Giai đoạn 2: thêm workflow, luồng, KQ mong đợi / thực tế (bảng đã tạo từ trước thì bổ sung cột).
        IF COL_LENGTH(N'dbo.KiemThu_KetQuaCa', N'Workflow') IS NULL ALTER TABLE dbo.KiemThu_KetQuaCa ADD Workflow nvarchar(20) NULL;
        IF COL_LENGTH(N'dbo.KiemThu_KetQuaCa', N'Luong') IS NULL ALTER TABLE dbo.KiemThu_KetQuaCa ADD Luong nvarchar(20) NULL;
        IF COL_LENGTH(N'dbo.KiemThu_KetQuaCa', N'KetQuaMongDoi') IS NULL ALTER TABLE dbo.KiemThu_KetQuaCa ADD KetQuaMongDoi nvarchar(max) NULL;
        IF COL_LENGTH(N'dbo.KiemThu_KetQuaCa', N'KetQuaThucTe') IS NULL ALTER TABLE dbo.KiemThu_KetQuaCa ADD KetQuaThucTe nvarchar(max) NULL;
        """;

    /// <summary>Ghi 1 lượt chạy và toàn bộ kết quả ca. Trả về mã lượt chạy (Id) hoặc null nếu không ghi được.</summary>
    public static int? Ghi(IReadOnlyList<TestRunRow> ketQua, DateTimeOffset batDau, string? fileNhatKy)
    {
        try
        {
            CoSoDuLieu.ThucThi(TaoBang);
            var dat = ketQua.Count(x => x.Outcome == "Passed");
            var rot = ketQua.Count(x => x.Outcome == "Failed");
            var luotChayId = CoSoDuLieu.GiaTri<int>("Ghi lượt chạy vào KiemThu_LuotChay",
                """
                INSERT dbo.KiemThu_LuotChay (BatDau, KetThuc, MayChay, TongCa, Dat, Rot, Khac, FileNhatKy)
                OUTPUT INSERTED.Id
                VALUES (@batDau, @ketThuc, @may, @tong, @dat, @rot, @khac, @log)
                """,
                ("@batDau", batDau), ("@ketThuc", DateTimeOffset.Now), ("@may", Environment.MachineName),
                ("@tong", ketQua.Count), ("@dat", dat), ("@rot", rot), ("@khac", ketQua.Count - dat - rot),
                ("@log", fileNhatKy is null ? null : Path.GetFileName(fileNhatKy)));

            foreach (var ca in ketQua)
                CoSoDuLieu.ThucThi(
                    """
                    INSERT dbo.KiemThu_KetQuaCa
                        (LuotChayId, TenCa, LopTest, TenDayDu, KetQua, ThoiGianGiay, HoanThanhLuc, Loi, AnhChup, KiemChungSql,
                         Workflow, Luong, KetQuaMongDoi, KetQuaThucTe)
                    VALUES (@id, @ten, @lop, @full, @kq, @giay, @luc, @loi, @anh, @sql, @wf, @luong, @mongDoi, @thucTe)
                    """,
                    ("@id", luotChayId), ("@ten", ca.TestName), ("@lop", ca.TestClass), ("@full", ca.FullName),
                    ("@kq", ca.Outcome), ("@giay", ca.DurationSeconds), ("@luc", ca.CompletedAt),
                    ("@loi", string.IsNullOrEmpty(ca.Error) ? null : ca.Error),
                    ("@anh", string.IsNullOrEmpty(ca.Screenshot) ? null : Path.GetFileName(ca.Screenshot)),
                    ("@sql", string.IsNullOrEmpty(ca.KiemChungSql) ? null : ca.KiemChungSql),
                    ("@wf", string.IsNullOrEmpty(ca.WorkflowMa) ? null : ca.WorkflowMa),
                    ("@luong", string.IsNullOrEmpty(ca.Luong) ? null : ca.Luong),
                    ("@mongDoi", ca.SoSanh.Count == 0 ? null : string.Join(" || ", ca.SoSanh.Select(x => $"{x.MongDoiThongBao} / {x.MongDoiHanhDong}"))),
                    ("@thucTe", ca.SoSanh.Count == 0 ? null : string.Join(" || ", ca.SoSanh.Select(x => $"{x.ThucTeThongBao} / {x.ThucTeHanhDong}"))));

            Log.Info($"[SQL] Đã lưu lượt chạy #{luotChayId} ({ketQua.Count} ca) vào KiemThu_LuotChay / KiemThu_KetQuaCa");
            return luotChayId;
        }
        catch (Exception ex)
        {
            // Lỗi lưu lịch sử không được làm đổi kết quả các ca đã chạy.
            Log.Error("[SQL] Không lưu được lịch sử chạy vào SQL Server: " + ex.Message);
            return null;
        }
    }
}
