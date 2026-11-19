using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace QuanLyNhaHangMVC.Models;

// Phiên nhận diện lưu trạng thái của một lần gọi AI; ảnh gốc không lưu vào database.
public class PhienNhanDienThucDon
{
    public long Id { get; set; }
    public int NhanVienId { get; set; }
    [Required, StringLength(150)] public string TenTep { get; set; } = "";
    [Required, StringLength(64)] public string MaBamAnh { get; set; } = "";
    [Required, StringLength(80)] public string MoHinh { get; set; } = "";
    [Required, StringLength(20)] public string TrangThai { get; set; } = "ChoDuyet";
    public DateTime TaoLuc { get; set; } = DateTime.Now;
    public DateTime? DuyetLuc { get; set; }
    public int SoMonLuu { get; set; }
    [Timestamp] public byte[] PhienBan { get; set; } = [];
    public List<DongNhanDienThucDon> CacDong { get; set; } = [];
}

// Một dòng AI là dữ liệu gợi ý, không phải món chính thức cho tới khi được duyệt.
public class DongNhanDienThucDon
{
    public long Id { get; set; }
    public long PhienNhanDienId { get; set; }
    public PhienNhanDienThucDon PhienNhanDien { get; set; } = null!;
    [Required, StringLength(120)] public string Ten { get; set; } = "";
    [Column(TypeName = "decimal(18,2)")] public decimal? GiaDuKien { get; set; }
    [Required, StringLength(30)] public string DonVi { get; set; } = "Suất";
    [Required, StringLength(30)] public string LoaiMon { get; set; } = "Chưa rõ";
    [StringLength(60)] public string Nhom { get; set; } = "";
    public int? MonAnId { get; set; }
}

// Kết quả AI được phân tích từ JSON có cấu trúc, không sinh ra lệnh SQL.
public class KetQuaNhanDienAi
{
    [JsonPropertyName("mons")] public List<DongTraVeAi> Mons { get; set; } = [];
}
public class DongTraVeAi
{
    [JsonPropertyName("ten")] public string Ten { get; set; } = "";
    [JsonPropertyName("gia")] public decimal? Gia { get; set; }
    [JsonPropertyName("don_vi")] public string DonVi { get; set; } = "";
    [JsonPropertyName("loai")] public string Loai { get; set; } = "";
    [JsonPropertyName("nhom")] public string Nhom { get; set; } = "";
}

// Biểu mẫu duyệt: máy chủ kiểm tra lại toàn bộ ID và giá trước khi tạo món.
public class DongDuyetAi
{
    public long Id { get; set; }
    public bool Chon { get; set; }
    public string Ten { get; set; } = "";
    public decimal? Gia { get; set; }
    public string DonVi { get; set; } = "Suất";
    public string LoaiMon { get; set; } = "Món ăn";
    public string Nhom { get; set; } = "Món ăn";
    public string KhuCheBien { get; set; } = "Bếp";
    public string LoaiDoUong { get; set; } = "Pha chế";
}
public class YeuCauDuyetAi
{
    public long PhienId { get; set; }
    public List<DongDuyetAi> CacDong { get; set; } = [];
}
