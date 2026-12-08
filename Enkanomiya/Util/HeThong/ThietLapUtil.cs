using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.HeThong;

// Thiết lập hệ thống › Thiết lập chung: định nghĩa các tùy chọn (khóa, nhóm, kiểu, mặc định) và đọc/ghi bảng ThietLapHeThongs.
// ApDung = true: hệ thống đã dùng thiết lập này; false: đã lưu nhưng nghiệp vụ bổ sung sau (giao diện ghi "chưa áp dụng").
public static class ThietLapUtil
{
    // Kiểu: bool | time | so | chon | chu | the (danh sách thẻ, phân cách dấu phẩy)
    public sealed record Muc(string Ma, string Khoi, string Ten, string Kieu, string MacDinh, bool ApDung,
        string? LuaChon = null, string? Cha = null, string? GoiY = null, string? DonVi = null);

    // Mã khóa dùng trong code (tránh gõ sai chuỗi).
    public const string XuatHoaDonGtgt = "BH.XuatHoaDonGtgt";
    public const string BatBuocChonBan = "GO.BatBuocChonBan";
    public const string ThuNganThemKm = "TT.ThuNganThemKm";
    public const string BatBuocInHoaDon = "TT.BatBuocInHoaDon";
    public const string AnInTamTinh = "TT.AnInTamTinh";
    public const string CoInPhieuTamTinh = "TT.CoInPhieuTamTinh";
    public const string NhanThe = "TT.NhanThe";

    public static readonly Muc[] CacMuc =
    [
        // ----- Thông tin chung -----
        new("TTC.PhongCach", "ttc", "Phong cách ẩm thực", "the", "", false, GoiY: "Ví dụ: Việt Nam, Nhật Bản, Âu. Nhập rồi bấm Enter."),
        new("TTC.MaTinh", "ttc-dc", "Tỉnh/Thành phố", "chu", "", true),
        new("TTC.MaXa", "ttc-dc", "Phường/Xã", "chu", "", true),
        new("TTC.DuongPho", "ttc-dc", "Đường phố", "chu", "", true),
        // ----- Mô hình triển khai -----
        new("MHTK.PhucVu", "mhtk", "Nhà hàng phục vụ gì?", "chon", "Cả hai", false, "Chuyên phục vụ đồ ăn|Chuyên phục vụ đồ uống|Cả hai"),
        new("MHTK.HinhThuc", "mhtk", "Nhà hàng phục vụ theo hình thức nào?", "chon", "Gọi món phục vụ tại bàn", false, "Gọi món phục vụ tại bàn|Phục vụ nhanh|Buffet"),
        // ----- Mua hàng -----
        new("MH.ChietKhauThue", "mh", "Hiển thị thông tin tiền chiết khấu, tiền thuế trên Phiếu nhập hàng, Đơn đặt hàng, Phiếu trả lại hàng mua", "bool", "true", false),
        new("MH.LapPhieuTheoNgay", "mh", "Cho phép lập phiếu báo hàng, đơn đặt hàng, phiếu nhập hàng NVL theo ngày", "bool", "true", false),
        // ----- Bán hàng › Chung -----
        new("BH.DoanhThuTuGio", "bh-chung", "Doanh thu trong ngày được tính từ", "time", "03:00", false, GoiY: "Ví dụ 03:00: doanh thu ngày gồm các hóa đơn từ 03:00 hôm đó đến 02:59 hôm sau."),
        new("BH.ThoiGianPhucVu", "bh-chung", "Thời gian sử dụng dịch vụ trung bình", "so", "3", false, DonVi: "giờ"),
        new("BH.CongSuat", "bh-chung", "Công suất phục vụ tối đa", "so", "500", false, DonVi: "lượt khách/ngày"),
        new(XuatHoaDonGtgt, "bh-chung", "Nhà hàng có xuất hóa đơn giá trị gia tăng", "bool", "true", true, GoiY: "Bỏ chọn thì màn hình Tính tiền ẩn ô \"Khách lấy hóa đơn GTGT\" (không tính thuế GTGT)."),
        new("BH.HienAnhMon", "bh-chung", "Hiển thị ảnh các món trên thực đơn", "bool", "true", false),
        new("BH.MaVach", "bh-chung", "Quản lý món ăn theo mã vạch", "bool", "false", false),
        new("BH.TenNgonNguKhac", "bh-chung", "Cho phép thiết lập tên món và tên sở thích phục vụ theo ngôn ngữ khác", "bool", "true", false),
        new("BH.RiengSdtTenKhach", "bh-chung", "Hiển thị riêng số điện thoại và tên khách hàng trên báo cáo", "bool", "false", false),
        // ----- Bán hàng › Ghi order -----
        new("GO.ChinhSachGia", "bh-order", "Áp dụng chính sách giá bán", "bool", "false", false),
        new("GO.KieuChinhSachGia", "bh-order", "Chính sách giá", "chon", "Theo khung giờ thêm món", false, "Theo khung giờ tạo order|Theo khung giờ thêm món|Theo khu vực", Cha: "GO.ChinhSachGia"),
        new("GO.NhieuDonViTinh", "bh-order", "Cho phép bán một món theo nhiều đơn vị tính khác nhau", "bool", "true", false),
        new("GO.ThuThemCombo", "bh-order", "Thu thêm tiền cho sở thích phục vụ có giá trong combo", "bool", "true", false),
        new("GO.ChonNvKinhDoanh", "bh-order", "Cho phép chọn nhân viên kinh doanh khi bán hàng", "bool", "false", false),
        new("GO.ThemMonKhac", "bh-order", "Cho phép Nhân viên phục vụ, Thu ngân thêm món khác", "bool", "true", false),
        new("GO.DanhDauMonMoi", "bh-order", "Cho phép nhân viên phục vụ đánh dấu món mời khi ghi order", "bool", "false", false),
        new("GO.HienTen", "bh-order", "Hiển thị tên khách hàng, nhân viên phục vụ trên order", "bool", "true", false),
        new("GO.KieuHienTen", "bh-order", "Hiển thị", "chon", "Tên nhân viên phục vụ", false, "Tên khách hàng|Tên nhân viên phục vụ", Cha: "GO.HienTen"),
        new("GO.GhiSoKhach", "bh-order", "Ghi nhận số lượng khách hàng", "bool", "true", false),
        new("GO.KieuSoKhach", "bh-order", "Cách ghi nhận", "chon", "Theo số lượng ghế trong bàn", false, "Bắt buộc nhân viên phục vụ nhập SL khách|Theo số lượng ghế trong bàn|Theo số lượng đồ uống trong order", Cha: "GO.GhiSoKhach"),
        new(BatBuocChonBan, "bh-order", "Bắt buộc chọn bàn khi lập order", "bool", "false", true, GoiY: "Chọn thì Phục vụ không lập được order mang về / không có bàn."),
        new("GO.NgoiChungBan", "bh-order", "Cho phép các nhóm khách khác nhau ngồi chung bàn", "bool", "false", false),
        new("GO.GuiBepTheoLuot", "bh-order", "Cho phép gửi món xuống bếp/bar theo các lượt phục vụ", "bool", "true", false),
        new("GO.PhieuHoiMon", "bh-order", "Gửi phiếu hồi món cho Bếp/Bar khi khách trả lại đồ", "bool", "true", false),
        new("GO.SoLuongTraTheoLan", "bh-order", "Hiển thị số lượng món trả lại theo từng lần kiểm đồ", "bool", "false", false, Cha: "GO.PhieuHoiMon"),
        new("GO.MotMonNhieuBep", "bh-order", "Cho phép gửi 1 món xuống nhiều bếp/bar", "bool", "true", false),
        new("GO.TheoDoiCheBien", "bh-order", "Cho phép theo dõi thời gian chế biến", "bool", "true", false),
        new("GO.NoiTheoDoi", "bh-order", "Theo dõi tại", "the", "Bar,Bếp,Bếp + Bar", false, Cha: "GO.TheoDoiCheBien"),
        new("GO.NhacBep", "bh-order", "Sử dụng tính năng Lịch sử gửi bếp/bar - Nhắc bếp", "bool", "true", false),
        new("GO.InThayDoi", "bh-order", "In thay đổi thông tin order (vd: thay đổi bàn, chuyển món...)", "bool", "false", false),
        // ----- Bán hàng › Tính tiền/Thu tiền -----
        new("TT.HachToanDiem", "bh-tien", "Hạch toán điểm tích lũy vào tiền khuyến mại/chiết khấu khi thanh toán hóa đơn", "bool", "false", false),
        new(ThuNganThemKm, "bh-tien", "Cho phép Thu ngân thêm Khuyến mại khác", "bool", "true", true, GoiY: "Bỏ chọn thì màn hình Tính tiền ẩn nút Khuyến mại khác và nút khuyến mại món."),
        new("TT.DoiGiaVoucher", "bh-tien", "Cho phép thu ngân thay đổi giá bán của voucher", "bool", "false", false),
        new("TT.DonGia0MonTang", "bh-tien", "Tự động áp dụng đơn giá 0đ cho món tặng, món mời khi tính tiền", "bool", "false", false, GoiY: "Chỉ áp dụng với món nằm trong chương trình khuyến mại tặng món và món mời."),
        new("TT.AnMaTheKhach", "bh-tien", "Không hiển thị mã thẻ khách hàng trên màn hình tính tiền", "bool", "false", false),
        new("TT.HienTheKhach", "bh-tien", "Hiển thị thông tin thẻ của khách hàng trên màn hình thanh toán", "bool", "false", false),
        new("TT.TraTienThua", "bh-tien", "Cho phép trả lại tiền thừa khi khách hàng thanh toán qua ATM, Ví điện tử, QR Code,...", "bool", "true", false),
        new(BatBuocInHoaDon, "bh-tien", "Bắt buộc thu ngân in hóa đơn khi thu tiền", "bool", "false", true, GoiY: "Chọn thì sau khi thu tiền luôn mở bản in hóa đơn."),
        new(AnInTamTinh, "bh-tien", "Ẩn chức năng \"In/Gửi tạm tính\"", "bool", "false", true),
        new(CoInPhieuTamTinh, "bh-tien", "Có in phiếu tạm tính", "bool", "true", true, GoiY: "Bỏ chọn thì màn hình Tính tiền không có nút In tạm tính."),
        new(NhanThe, "bh-tien-ht", "Thẻ ngân hàng", "bool", "true", true, GoiY: "Bỏ chọn thì popup Thu tiền không có các nút thẻ (Tiền mặt và chuyển khoản/QR vẫn dùng được)."),
        new("TT.NhanVoucher", "bh-tien-ht", "Voucher", "bool", "true", false),
        new("TT.NhanNo", "bh-tien-ht", "Cho khách nợ", "bool", "true", false),
        // ----- Phục vụ (Danh mục › Chức năng nhân viên › Phục vụ) -----
        new(BanHang.HuyMonUtil.KhoaPhutHuyMon, "pv", "Thời gian cho phép hủy món sau khi gửi Bếp/Bar", "so", "15", true, DonVi: "phút",
            GoiY: "Quá số phút này thì không ai được hủy món (kể cả Quản lý). Món Bếp/Bar đã làm xong hoặc đã ra bàn luôn không được hủy."),
        // ----- Website khách hàng › Chân trang (dùng chung mọi trang web khách) -----
        new("WEB.CT.HienDiaChi", "web-ct", "Hiện cột Địa chỉ", "bool", "true", true),
        new("WEB.CT.HienGio", "web-ct", "Hiện cột Thời gian mở cửa", "bool", "true", true),
        new("WEB.CT.HienLienHe", "web-ct", "Hiện cột Liên hệ", "bool", "true", true),
        new("WEB.CT.GhiChuGio", "web-ct", "Ghi chú giờ mở cửa", "chu", "Hàng ngày", true, GoiY: "Hiện dưới giờ mở cửa, ví dụ: Hàng ngày, Thứ 2 – Chủ nhật."),
        new("WEB.CT.Facebook", "web-ct", "Facebook", "chu", "", true),
        new("WEB.CT.Zalo", "web-ct", "Zalo", "chu", "", true),
        new("WEB.CT.TikTok", "web-ct", "TikTok", "chu", "", true),
        new("WEB.CT.Instagram", "web-ct", "Instagram", "chu", "", true),
        new("WEB.CT.YouTube", "web-ct", "YouTube", "chu", "", true),
        new("WEB.CT.BanDo", "web-ct", "Google Maps (chỉ đường)", "chu", "", true),
        new("WEB.CT.BanQuyen", "web-ct", "Dòng bản quyền", "chu", "© {Nam} {TenNhaHang}. Bảo lưu mọi quyền.", true, GoiY: "{Nam} = năm hiện tại, {TenNhaHang} = tên nhà hàng. Để trống thì không hiện."),
        // ----- Kho (thẻ Kho riêng): kho mặc định, xuất kho tự động khi bán hàng, cảnh báo xuất quá tồn -----
        new(KhoUtil.KhoaKhoMacDinh, "kho", "Kho mặc định", "kho-id", "", true,
            GoiY: "Phiếu nhập/xuất, nhập hàng tự điền kho này; nguyên vật liệu chưa có kho ngầm định xuất từ kho này."),
        new(KhoHang.XuatKhoBanHangUtil.TuDongXuat, "kho", "Tự động xuất kho khi bán hàng", "bool", "false", true,
            GoiY: "Chỉ trừ kho món đã có định lượng nguyên vật liệu, đồ uống đóng chai và mặt hàng khác. Nên nhập hàng đầy đủ trước khi bật để tránh âm kho."),
        new(KhoHang.XuatKhoBanHangUtil.CachXuat, "kho", "Cách xuất kho tự động", "chon", KhoHang.XuatKhoBanHangUtil.CachNgay, true,
            KhoHang.XuatKhoBanHangUtil.CachNgay + "|" + KhoHang.XuatKhoBanHangUtil.CachTheoMoc, Cha: KhoHang.XuatKhoBanHangUtil.TuDongXuat),
        new(KhoHang.XuatKhoBanHangUtil.MocGio, "kho", "Mốc giờ xuất kho", "moc-gio", "23:00", true, Cha: KhoHang.XuatKhoBanHangUtil.TuDongXuat),
        new(KhoHang.XuatKhoBanHangUtil.CanhBaoQuaTon, "kho", "Cảnh báo khi xuất kho quá số lượng tồn", "bool", "true", true,
            GoiY: "Bật: khi cất phiếu xuất kho / chuyển kho vượt tồn sẽ hỏi Có/Không. Tắt: cất luôn không hỏi."),
        // ----- Website khách hàng › Trang thực đơn › Lời mở đầu (mỗi dòng là một đoạn) -----
        new("WEB.TD.HienLoiMoDau", "web-td", "Hiện khối Lời mở đầu", "bool", "true", true),
        new("WEB.TD.TieuDe", "web-td", "Tiêu đề", "chu", "Lời mở đầu", true),
        new("WEB.TD.LoiVi", "web-td", "Lời mở đầu tiếng Việt", "van-ban", "{TenNhaHang} bắt đầu từ những chuyến thuyền ra khơi lúc rạng sáng của làng chài ven biển. Mỗi mẻ lưới trở về mang theo tôm, cá, mực còn tươi rói, được chế biến ngay bên bờ bằng than hồng, chút muối biển và những loại rau thơm quen thuộc. Hương vị mộc mạc ấy trở thành ký ức của biết bao bữa cơm sum vầy.\nThực đơn này được chắt lọc từ ký ức đó: hải sản chọn lựa mỗi ngày, chế biến chỉn chu để giữ trọn vị ngọt tự nhiên của biển cả, kết hợp nét tinh tế của ẩm thực Nhật Bản. Mời bạn cùng bắt đầu hành trình \"Trọn vị biển\" của chúng tôi…", true, GoiY: "Mỗi dòng là một đoạn. {TenNhaHang} = tên nhà hàng."),
        new("WEB.TD.LoiEn", "web-td", "Lời mở đầu tiếng Anh", "van-ban", "{TenNhaHang} began with the fishing boats that set out at dawn from a small seaside village. Every catch brought home fresh prawns, fish and squid, grilled right on the shore over glowing charcoal with sea salt and fragrant herbs.\nThis menu is drawn from those memories: seafood selected every day, carefully prepared to keep the natural sweetness of the sea, with a touch of Japanese refinement. Welcome to our journey of the full flavor of the sea…", true, GoiY: "Mỗi dòng là một đoạn (chữ nghiêng, màu nhạt dưới phần tiếng Việt)."),
    ];

    public static Muc? TimMuc(string ma) => CacMuc.FirstOrDefault(x => x.Ma == ma);

    // Dữ liệu vẽ một nhóm tùy chọn (Views/ThietLapHeThong/_DanhSachMuc.cshtml).
    public sealed record KhoiHien(IReadOnlyList<Muc> DsMuc, IReadOnlyDictionary<string, string> GiaTri);
    public static KhoiHien Khoi(IReadOnlyDictionary<string, string> giaTri, string khoi) => new(CacMuc.Where(x => x.Khoi == khoi).ToList(), giaTri);

    // Toàn bộ thiết lập (giá trị đã lưu đè lên mặc định).
    public static async Task<Dictionary<string, string>> LayAsync(NhaHangDbContext db)
    {
        var kq = CacMuc.ToDictionary(x => x.Ma, x => x.MacDinh);
        try { foreach (var x in await db.ThietLapHeThongs.AsNoTracking().ToListAsync()) kq[x.Ma] = x.GiaTri; }
        catch (Exception) { /* Bảng chưa có (CSDL cũ chưa nâng cấp) thì dùng mặc định. */ }
        return kq;
    }

    public static bool Bat(IReadOnlyDictionary<string, string> d, string ma) => d.TryGetValue(ma, out var v) && v == "true";
    public static async Task<bool> BatAsync(NhaHangDbContext db, string ma) => Bat(await LayAsync(db), ma);

    // Đọc & kiểm tra giá trị gửi từ form cho các mục thuộc các khối chỉ định. Trả về (giá trị mới, lỗi).
    public static (Dictionary<string, string> GiaTri, string? Loi) DocForm(IFormCollection form, params string[] khoi)
    {
        var kq = new Dictionary<string, string>();
        foreach (var m in CacMuc.Where(x => khoi.Contains(x.Khoi)))
        {
            var v = form[m.Ma].ToString();
            switch (m.Kieu)
            {
                case "bool":
                    kq[m.Ma] = form[m.Ma].Any(x => x == "true") ? "true" : "false";
                    break;
                case "time":
                    if (!TimeOnly.TryParseExact(v, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return (kq, $"\"{m.Ten}\": giờ không hợp lệ.");
                    kq[m.Ma] = t.ToString("HH:mm");
                    break;
                case "so":
                    if (!decimal.TryParse(v.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var so) || so < 0 || so > 1_000_000)
                        return (kq, $"\"{m.Ten}\": phải là số không âm.");
                    kq[m.Ma] = so.ToString("0.##", CultureInfo.InvariantCulture);
                    break;
                case "chon":
                    var ds = (m.LuaChon ?? "").Split('|');
                    if (!ds.Contains(v)) return (kq, $"\"{m.Ten}\": lựa chọn không hợp lệ.");
                    kq[m.Ma] = v;
                    break;
                case "the":
                    var cacThe = v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                        .Select(x => KiemTraUtil.ChuanHoa(x, 60)).Where(x => x.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToList();
                    kq[m.Ma] = string.Join(",", cacThe);
                    break;
                case "moc-gio":
                    // Danh sách mốc giờ "HH:mm" (chỉ các mốc cho phép), sắp tăng dần, không trùng.
                    var cacMoc = v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
                    if (cacMoc.Any(x => !KhoHang.XuatKhoBanHangUtil.CacMocGio.Contains(x))) return (kq, $"\"{m.Ten}\": mốc giờ không hợp lệ.");
                    if (cacMoc.Count > 24) return (kq, $"\"{m.Ten}\": tối đa 24 mốc giờ.");
                    kq[m.Ma] = string.Join(",", cacMoc.OrderBy(x => x));
                    break;
                case "kho-id":
                    // Id kho (kiểm tra kho còn theo dõi ở controller); trống = để hệ thống tự chọn.
                    if (v.Length == 0) { kq[m.Ma] = ""; break; }
                    if (!int.TryParse(v, out var khoId) || khoId <= 0) return (kq, $"\"{m.Ten}\": kho không hợp lệ.");
                    kq[m.Ma] = khoId.ToString(CultureInfo.InvariantCulture);
                    break;
                case "van-ban":
                    // Giữ xuống dòng (mỗi dòng một đoạn), bỏ dòng trống, tối đa 3000 ký tự.
                    var cacDong = v.Replace("\r\n", "\n").Split('\n').Select(x => KiemTraUtil.ChuanHoa(x, 1500)).Where(x => x.Length > 0).Take(10);
                    var vanBan = string.Join("\n", cacDong);
                    if (vanBan.Length > 3000) return (kq, $"\"{m.Ten}\": tối đa 3000 ký tự.");
                    kq[m.Ma] = vanBan;
                    break;
                default:
                    kq[m.Ma] = KiemTraUtil.ChuanHoa(v, 250);
                    break;
            }
        }
        return (kq, null);
    }

    // Ghi các giá trị; trả về danh sách thay đổi (để ghi nhật ký).
    public static async Task<List<string>> GhiAsync(NhaHangDbContext db, Dictionary<string, string> giaTri, int nguoiId)
    {
        var cu = await db.ThietLapHeThongs.ToDictionaryAsync(x => x.Ma);
        var doi = new List<string>();
        foreach (var (ma, v) in giaTri)
        {
            var m = TimMuc(ma);
            var truoc = cu.TryGetValue(ma, out var dong) ? dong.GiaTri : m?.MacDinh ?? "";
            if (dong == null) { dong = new ThietLapHeThong { Ma = ma }; db.ThietLapHeThongs.Add(dong); cu[ma] = dong; }
            if (dong.GiaTri == v && truoc == v) continue;
            dong.GiaTri = v; dong.CapNhatLuc = DateTime.Now; dong.NguoiCapNhatId = nguoiId;
            if (truoc != v) doi.Add($"{m?.Ten ?? ma}: {MoTa(m, truoc)} → {MoTa(m, v)}");
        }
        return doi;
    }

    private static string MoTa(Muc? m, string v) => m?.Kieu == "bool" ? (v == "true" ? "có" : "không") : v.Length == 0 ? "(trống)"
        : m?.Kieu == "van-ban" ? $"({v.Length} ký tự)" : v;

}
