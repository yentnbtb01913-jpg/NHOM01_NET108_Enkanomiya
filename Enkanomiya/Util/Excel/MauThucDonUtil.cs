using System.Globalization;
using System.Text.RegularExpressions;

namespace QuanLyNhaHangMVC.Util.Excel;

// Mẫu Excel thực đơn theo bố cục CUKCUK: định nghĩa cột, vẽ file mẫu/xuất khẩu và đọc file người dùng tải lên.
// Khi đọc, cột được nhận theo TÊN (bỏ dấu, bỏ "(*)") chứ không theo vị trí, nên đọc được cả mẫu của hệ thống,
// mẫu CUKCUK đã điền sẵn và mẫu cũ của Enkanomiya (LoaiMon, MaMon...).
public static class MauThucDonUtil
{
    public const string NhomChinh = "chinh", NhomDinhLuong = "dl", NhomSoThich = "st", NhomCombo = "cb", NhomChuyenDoi = "cd", NhomKhungGio = "kg";

    public sealed record CotMau(string Ma, string TieuDe, string Nhom, bool BatBuoc, double DoRong, string YNghia,
        string GiaTriHopLe, string[] BiDanh, string? DinhDangSo = null, bool ThamKhao = false);

    // Thứ tự cột trong file mẫu. BiDanh: các tên cột khác vẫn được nhận (mẫu CUKCUK, mẫu cũ, tiếng Anh).
    public static readonly IReadOnlyList<CotMau> CacCot =
    [
        new("LOAI", "Loại", NhomChinh, true, 22, "Loại món.", "Chọn trong danh sách: Món ăn, Món ăn bán thành phẩm, Đồ uống pha chế, Đồ uống đóng chai, Đồ uống bán thành phẩm, Combo, Mặt hàng khác.", ["loai", "loai mon", "loaimon", "phan loai", "type"]),
        new("MA", "Mã món", NhomChinh, true, 14, "Mã duy nhất của món. Mã đã có trong hệ thống thì dòng này dùng để CẬP NHẬT món đó.", "Tối đa 50 ký tự.", ["ma mon", "mamon", "ma hang", "ma hang hoa", "ma mat hang", "ma", "code"], "@"),
        new("MAVACH", "Mã vạch", NhomChinh, false, 15, "Chỉ Đồ uống đóng chai / Mặt hàng khác: mã in trên bao bì. Món khác hệ thống tự sinh EAN-13.", "EAN-8, UPC-A hoặc EAN-13, không trùng món khác.", ["ma vach", "mavach", "barcode"], "@"),
        new("TEN", "Tên món", NhomChinh, true, 28, "Tên món hiển thị khi gọi món.", "Tối đa 120 ký tự.", ["ten mon", "tenmon", "ten hang", "ten hang hoa", "ten mat hang", "ten", "name"]),
        new("TENKHAC", "Tên món ngôn ngữ khác", NhomChinh, false, 24, "Tên tiếng Anh/Nhật... in kèm trên hóa đơn.", "Tối đa 120 ký tự.", ["ten mon ngon ngu khac", "ten ngon ngu khac", "ten tieng anh", "ten khac"]),
        new("DVT", "Đơn vị tính", NhomChinh, true, 13, "Đơn vị bán: Suất, Đĩa, Ly, Chai...", "Tối đa 30 ký tự.", ["don vi tinh", "dvt", "don vi", "donvi", "unit"]),
        new("GIA", "Giá bán", NhomChinh, true, 14, "Giá bán (đồng).", "Số ≥ 0. Gõ 125000, 125.000 hay 125,000 đều được.", ["gia ban", "giaban", "don gia", "gia", "price"], "#,##0"),
        new("GIAVON", "Giá vốn", NhomChinh, false, 13, "Giá vốn tham khảo (đồng).", "Số ≥ 0.", ["gia von", "giavon", "cost"], "#,##0"),
        new("THOIGIA", "Thay đổi theo thời giá", NhomChinh, false, 13, "Giá thay đổi theo thời điểm (dùng cùng nhóm cột Giá theo khung giờ).", "Có / Không.", ["thay doi theo thoi gia", "theo thoi gia"]),
        new("GIATUDO", "Điều chỉnh giá tự do", NhomChinh, false, 13, "Cho phép nhân viên sửa giá khi bán.", "Có / Không.", ["dieu chinh gia tu do", "gia tu do"]),
        new("MOTA", "Mô tả", NhomChinh, false, 30, "Mô tả món cho nhân viên và khách.", "Tối đa 1000 ký tự.", ["mo ta", "mota", "ghi chu", "description"]),
        new("NHOM", "Nhóm thực đơn", NhomChinh, false, 18, "Nhóm hiển thị ở màn hình gọi món. Để trống thì xếp theo loại món.", "Chọn trong danh sách Danh mục › Nhóm món; tên mới sẽ được hỏi tạo nhóm khi nhập.", ["nhom thuc don", "nhom", "nhom mon", "nhom hang", "nhom hang hoa", "danh muc", "group"]),
        new("THUTU", "Thứ tự món", NhomChinh, false, 10, "Số nhỏ đứng trước trong nhóm.", "Số nguyên ≥ 0.", ["thu tu mon", "thu tu", "thu tu hien thi", "stt hien thi"]),
        new("CHEBIEN", "Chế biến tại", NhomChinh, false, 12, "Nơi nhận phiếu chế biến. Để trống: đồ uống về Bar, còn lại về Bếp.", "Bếp / Bar.", ["che bien tai", "noi che bien", "khu che bien", "khuchebien", "bep bar"]),
        new("ANTD", "Không hiển thị trên thực đơn", NhomChinh, false, 14, "Ẩn món khỏi thực đơn khách xem.", "Có / Không.", ["khong hien thi tren thuc don", "an tren thuc don", "khong hien thi"]),
        new("DACTRUNG", "Là món đặc trưng", NhomChinh, false, 12, "Đánh dấu món đặc trưng của quán.", "Có / Không.", ["la mon dac trung", "mon dac trung", "dac trung"]),
        new("LOAIDOUONG", "Loại đồ uống", NhomChinh, false, 0, "Chỉ dùng khi đọc mẫu cũ (cột LoaiDoUong).", "Pha chế / Đóng chai.", ["loai do uong", "loaidouong"]),
        new("DL_MA", "Mã nguyên vật liệu", NhomDinhLuong, false, 16, "Mã nguyên vật liệu đã có trong Danh mục › Nguyên vật liệu.", "Chọn trong danh sách; mã chưa có sẽ được báo khi nhập.", ["ma nguyen vat lieu", "ma nvl", "nguyen vat lieu", "ma nguyen lieu"], "@"),
        new("DL_TEN", "Tên nguyên vật liệu", NhomDinhLuong, false, 20, "Chỉ để tham khảo; khi thiếu mã thì hệ thống tìm theo tên.", "", ["ten nguyen vat lieu", "ten nvl", "ten nguyen lieu"], ThamKhao: true),
        new("DL_SL", "Số lượng", NhomDinhLuong, false, 10, "Lượng nguyên vật liệu cho 1 đơn vị món (theo đơn vị tính của nguyên vật liệu).", "Số > 0.", ["so luong", "dinh luong", "luong"], "0.######"),
        new("DL_DVT", "Đơn vị tính", NhomDinhLuong, false, 10, "Chỉ để tham khảo, hệ thống dùng đơn vị của nguyên vật liệu.", "", ["don vi tinh", "dvt", "don vi"], ThamKhao: true),
        new("ST_TEN", "Sở thích phục vụ", NhomSoThich, false, 20, "Lựa chọn kèm khi phục vụ: Ít đá, Thêm cay...", "Tối đa 120 ký tự.", ["so thich phuc vu", "so thich", "ten so thich", "yeu cau"]),
        new("ST_GIA", "Giá thu thêm", NhomSoThich, false, 12, "Số tiền cộng thêm khi chọn sở thích.", "Số ≥ 0.", ["gia thu them", "thu them", "them tien", "gia", "so tien", "gia dieu chinh", "phu thu"], "#,##0"),
        new("CB_HT", "Hình thức combo", NhomCombo, false, 13, "Combo cố định hay cho khách tùy chọn món.", "Cố định / Tùy chọn.", ["hinh thuc combo", "loai combo"]),
        new("CB_MA", "Mã món thành phần", NhomCombo, false, 15, "Mã món nằm trong combo (đã có trong hệ thống hoặc có trong file này).", "", ["ma mon thanh phan", "ma mon chi tiet", "ma mon", "ma thanh phan"], "@"),
        new("CB_TEN", "Tên món thành phần", NhomCombo, false, 22, "Chỉ để tham khảo; khi thiếu mã thì hệ thống tìm theo tên.", "", ["ten mon thanh phan", "ten mon chi tiet", "ten mon", "ten thanh phan"], ThamKhao: true),
        new("CB_SL", "Số lượng", NhomCombo, false, 10, "Số lượng món thành phần trong combo.", "Số nguyên ≥ 1.", ["so luong"], "0"),
        new("CD_DVT", "Đơn vị chuyển đổi", NhomChuyenDoi, false, 15, "Đơn vị bán khác: Bình, Két, Hộp...", "Tối đa 30 ký tự.", ["don vi chuyen doi", "don vi quy doi", "don vi"]),
        new("CD_TYLE", "Tỷ lệ chuyển đổi", NhomChuyenDoi, false, 12, "1 đơn vị chuyển đổi bằng bao nhiêu đơn vị tính chính.", "Số > 0.", ["ty le chuyen doi", "ty le quy doi", "ty le", "he so"], "0.######"),
        new("KG_TEN", "Tên khung giờ", NhomKhungGio, false, 16, "Ví dụ: Giờ vàng, Buổi tối.", "Tối đa 80 ký tự.", ["ten khung gio", "khung gio"]),
        new("KG_TU", "Từ giờ", NhomKhungGio, false, 9, "Giờ bắt đầu.", "Dạng 14:00.", ["tu gio", "gio bat dau"], "hh:mm"),
        new("KG_DEN", "Đến giờ", NhomKhungGio, false, 9, "Giờ kết thúc (lớn hơn Từ giờ).", "Dạng 16:00.", ["den gio", "gio ket thuc"], "hh:mm"),
        new("KG_GIA", "Giá theo khung giờ", NhomKhungGio, false, 13, "Giá bán trong khung giờ.", "Số ≥ 0.", ["gia theo khung gio", "gia khung gio", "gia ban", "gia"], "#,##0"),
    ];

    public static readonly Dictionary<string, (string Ten, string GoiYMo)> TenNhom = new()
    {
        [NhomChinh] = ("Thông tin món ăn/đồ uống", ""),
        [NhomDinhLuong] = ("Định lượng nguyên vật liệu", "Định lượng NVL"),
        [NhomSoThich] = ("Sở thích phục vụ", "Sở thích phục vụ"),
        [NhomCombo] = ("Thành phần combo", "Thành phần combo"),
        [NhomChuyenDoi] = ("Đơn vị chuyển đổi", "Đơn vị chuyển đổi"),
        [NhomKhungGio] = ("Giá theo khung giờ", "Giá theo khung giờ"),
    };

    // Các loại món trong ô sổ xuống (đều được hệ thống hỗ trợ).
    public static readonly string[] CacLoai =
        ["Món ăn", "Món ăn bán thành phẩm", "Đồ uống pha chế", "Đồ uống đóng chai", "Đồ uống bán thành phẩm", "Combo", "Mặt hàng khác"];

    public static readonly string[] DonViMacDinh = ["Suất", "Phần", "Đĩa", "Bát", "Tô", "Nồi", "Ly", "Cốc", "Chai", "Lon", "Ấm", "Bình", "Cái", "Hộp", "Gói", "Kg", "Lạng"];

    // Các cột CUKCUK có nhưng hệ thống cố ý không dùng: bỏ qua lặng lẽ, không báo người dùng.
    private static readonly string[] CotBoQuaLangLe = ["phi dich vu dac biet", "so tien", "phan tram", "phan tram %", "kiem tra", "ket qua kiem tra", "stt", "so thu tu",
        "nguyen nhan loi kiem tra", "nguyen nhan loi", "nguyen nhan"];

    // ---------- Vẽ file mẫu / file xuất khẩu ----------

    public const int DongNhom = 10, DongTieuDe = 11, DongDuLieu = 13, SoDongNhap = 1000;

    public sealed record DanhSachMau(IReadOnlyList<string> Nhom, IReadOnlyList<string> DonVi,
        IReadOnlyList<(string Ma, string Ten)> NguyenLieu, IReadOnlyList<(string Ma, string Ten)> Mon);

    // Một dòng ghi ra file: khóa là mã cột (LOAI, MA...), giá trị là chữ hoặc số.
    public sealed class DongGhi : Dictionary<string, object?> { }

    private static readonly KieuChu ChuThuong = new(Co: 11);
    private static readonly KieuO KieuNhom = new(new KieuChu(Dam: true, Co: 12), "CCC0DA", true, "center", "center", true);
    private static readonly KieuO KieuTieuDe = new(new KieuChu(Dam: true, Co: 11), "CCC0DA", true, "center", "center", true);
    private static readonly KieuO KieuTieuDeBatBuoc = new(new KieuChu(Dam: true, Co: 11, Mau: "000000"), "CCC0DA", true, "center", "center", true);
    private static readonly KieuO KieuTieuDeThamKhao = new(new KieuChu(Dam: true, Nghieng: true, Co: 11, Mau: "595959"), "E4DFEC", true, "center", "center", true);
    private static readonly KieuO KieuNutNhom = new(new KieuChu(Dam: true, Co: 10, Mau: "1F4E79"), "DDEBF7", true, "center", "center", true, Xoay: 90);
    private static readonly KieuO KieuKiemTra = new(new KieuChu(Dam: true, Co: 10, Mau: "C00000"), "FFF2CC", true, "left", "center", true);

    // tieuDe: tiêu đề riêng (ví dụ file các dòng nhập không thành công); dòng có khóa NGUYENNHAN ghi lý do vào cột Kiểm tra.
    public static byte[] TaoFile(DanhSachMau ds, IReadOnlyList<DongGhi>? duLieu = null, string? tieuDe = null)
    {
        var so = new SoGhi(ChuThuong);
        var trangChinh = so.ThemTrang("Thực đơn", mauTab: "7030A0", nutNhomBenTrai: true);
        var trangViDu = so.ThemTrang("Ví dụ mẫu", mauTab: "00B050", nutNhomBenTrai: true);
        var trangHuongDan = so.ThemTrang("Hướng dẫn", mauTab: "0070C0");
        var trangDs = so.ThemTrang("DanhSach", an: true);

        var boCuc = LapBoCuc();
        VeTrangNhap(trangChinh, boCuc, tieuDe ?? (duLieu == null
            ? "MẪU NHẬP KHẨU THỰC ĐƠN – ENKANOMIYA"
            : $"THỰC ĐƠN XUẤT NGÀY {DateTime.Now:dd/MM/yyyy HH:mm} – sửa rồi nhập lại để cập nhật"), duLieu ?? [], true);
        VeTrangNhap(trangViDu, boCuc, "VÍ DỤ MẪU – sheet này chỉ để tham khảo, hệ thống KHÔNG đọc sheet này", DuLieuViDu(), false);
        VeHuongDan(trangHuongDan);
        VeDanhSach(so, trangDs, ds);
        return so.Xuat();
    }

    // Vị trí cột: nhóm chính liền nhau, cột Kiểm tra, rồi mỗi nhóm phụ có một cột "nút" hẹp đứng trước để bấm + mở nhóm.
    private sealed record BoCuc(Dictionary<string, int> ViTri, int CotKiemTra, List<(string Nhom, int CotNut, int Dau, int Cuoi)> NhomPhu, int CotCuoi);

    private static BoCuc LapBoCuc()
    {
        var viTri = new Dictionary<string, int>();
        var cot = 1;
        foreach (var c in CacCot.Where(x => x.Nhom == NhomChinh && x.DoRong > 0)) viTri[c.Ma] = cot++;
        var cotKiemTra = cot++;
        var nhomPhu = new List<(string, int, int, int)>();
        foreach (var nhom in new[] { NhomDinhLuong, NhomSoThich, NhomCombo, NhomChuyenDoi, NhomKhungGio })
        {
            var cotNut = cot++;
            var dau = cot;
            foreach (var c in CacCot.Where(x => x.Nhom == nhom)) viTri[c.Ma] = cot++;
            nhomPhu.Add((nhom, cotNut, dau, cot - 1));
        }
        return new BoCuc(viTri, cotKiemTra, nhomPhu, cot - 1);
    }

    private static void VeTrangNhap(TrangGhi t, BoCuc bc, string tieuDe, IReadOnlyList<DongGhi> duLieu, bool laTrangNhap)
    {
        var cuoiChinh = bc.CotKiemTra;
        // Nhóm cột chi tiết thu gọn như CUKCUK; trang ví dụ và nhóm đang có dữ liệu (file xuất khẩu) thì mở sẵn.
        var nhomMo = laTrangNhap
            ? duLieu.SelectMany(d => d.Where(x => x.Value != null).Select(x => CacCot.FirstOrDefault(c => c.Ma == x.Key)?.Nhom)).OfType<string>().ToHashSet()
            : TenNhom.Keys.ToHashSet();
        t.Ghi(1, 1, tieuDe, new KieuO(new KieuChu(Dam: true, Co: 15, Mau: laTrangNhap ? "1F4E79" : "00703C")));
        t.ChieuCaoDong(1, 24);
        string Cot(string ma) => TrangGhi.TenCot(bc.ViTri[ma]);
        var huongDan = new List<DoanChu[]>
        {
            new DoanChu[] { new("Các cột có dấu "), new("(*)", true, Mau: "C00000"), new(" là bắt buộc khi thêm món mới. Một dòng = một món; "), new("ô để trống khi cập nhật thì giữ nguyên dữ liệu cũ", true, true), new(".") },
            new DoanChu[] { new("Đối với các "), new("món ăn, đồ uống pha chế có Định lượng nguyên vật liệu", true, true), new(", khai báo ở nhóm cột Định lượng NVL (bấm dấu "), new("+", true), new(" trên đầu cột tím nhạt để mở).") },
            new DoanChu[] { new("Đối với các "), new("món có Sở thích phục vụ, Combo, Đơn vị chuyển đổi, Giá theo khung giờ", true, true), new(", khai báo ở nhóm cột tương ứng. Món có nhiều dòng chi tiết thì ghi thêm dòng bên dưới, "), new("để trống Loại và Tên món", true), new(" (có thể ghi lại Mã món).") },
            new DoanChu[] { new("Mã món "), new("đã có trong hệ thống", true, true), new(" thì dòng đó dùng để "), new("cập nhật", true), new(" món; hệ thống luôn cho xem trước các thay đổi và chỉ lưu khi bạn bấm Xác nhận.") },
            new DoanChu[] { new("Cột "), new("Kiểm tra", true, Mau: "C00000"), new(" tự báo thiếu thông tin hoặc trùng mã ngay khi bạn gõ. Ô sổ xuống lấy từ dữ liệu hiện có của nhà hàng.") },
        };
        for (var i = 0; i < huongDan.Count; i++) t.GhiNhieuDoan(2 + i, 1, huongDan[i], new KieuO(ChuThuong, CanhNgang: "left"));
        t.GhiNhieuDoan(8, 1, [new("Lưu ý: ", true, true), new("Nhận file .xlsx, .xls (Excel 97-2003, CUKCUK), .csv. Không cần chép sang mẫu này nếu bạn đã có file CUKCUK đã điền – hệ thống tự nhận cột theo tên.", Nghieng: true)], new KieuO(ChuThuong, CanhNgang: "left"));
        if (laTrangNhap)
        {
            t.Ghi(9, 1, "Xem các ví dụ hướng dẫn", new KieuO(new KieuChu(GachChan: true, Mau: "0563C1"), CanhNgang: "left"));
            t.LienKetTrong(9, 1, "'Ví dụ mẫu'!A1", "Xem các ví dụ hướng dẫn");
            t.Ghi(9, 4, "Xem ý nghĩa từng cột", new KieuO(new KieuChu(GachChan: true, Mau: "0563C1"), CanhNgang: "left"));
            t.LienKetTrong(9, 4, "'Hướng dẫn'!A1", "Xem ý nghĩa từng cột");
        }

        // Dòng nhóm (10) và tiêu đề cột (11-12, gộp dọc).
        t.Ghi(DongNhom, 1, TenNhom[NhomChinh].Ten, KieuNhom);
        t.KieuVung(DongNhom, 1, DongNhom, cuoiChinh, KieuNhom);
        t.Gop(DongNhom, 1, DongNhom, cuoiChinh);
        foreach (var c in CacCot.Where(x => x.DoRong > 0))
        {
            var cot = bc.ViTri[c.Ma];
            var kieu = c.ThamKhao ? KieuTieuDeThamKhao : c.BatBuoc ? KieuTieuDeBatBuoc : KieuTieuDe;
            if (c.BatBuoc) t.GhiNhieuDoan(DongTieuDe, cot, [new(c.TieuDe + " "), new("(*)", Mau: "C00000")], kieu);
            else t.Ghi(DongTieuDe, cot, c.TieuDe + (c.ThamKhao ? " (tham khảo)" : ""), kieu);
            t.KieuVung(DongTieuDe, cot, DongTieuDe + 1, cot, kieu);
            t.Gop(DongTieuDe, cot, DongTieuDe + 1, cot);
            t.DoRongCot(cot, c.DoRong, an: c.Nhom != NhomChinh && !nhomMo.Contains(c.Nhom), capNhom: c.Nhom == NhomChinh ? 0 : 1);
        }
        var coNguyenNhan = duLieu.Any(d => d.ContainsKey("NGUYENNHAN"));
        t.Ghi(DongTieuDe, bc.CotKiemTra, coNguyenNhan ? "Nguyên nhân lỗi / Kiểm tra" : "Kiểm tra", KieuKiemTra with { CanhNgang = "center" });
        t.KieuVung(DongNhom, bc.CotKiemTra, DongTieuDe + 1, bc.CotKiemTra, KieuKiemTra with { CanhNgang = "center" });
        t.Gop(DongTieuDe, bc.CotKiemTra, DongTieuDe + 1, bc.CotKiemTra);
        t.DoRongCot(bc.CotKiemTra, coNguyenNhan ? 48 : 26);
        foreach (var (nhom, cotNut, dau, cuoi) in bc.NhomPhu)
        {
            t.Ghi(DongNhom, cotNut, "＋ " + TenNhom[nhom].GoiYMo, KieuNutNhom);
            t.KieuVung(DongNhom, cotNut, DongTieuDe + 1, cotNut, KieuNutNhom);
            t.Gop(DongNhom, cotNut, DongTieuDe + 1, cotNut);
            t.DoRongCot(cotNut, 5.5, thuGon: !nhomMo.Contains(nhom));
            t.Ghi(DongNhom, dau, TenNhom[nhom].Ten, KieuNhom);
            t.KieuVung(DongNhom, dau, DongNhom, cuoi, KieuNhom);
            t.Gop(DongNhom, dau, DongNhom, cuoi);
        }
        t.ChieuCaoDong(DongNhom, 24); t.ChieuCaoDong(DongTieuDe, 24); t.ChieuCaoDong(DongTieuDe + 1, 24);
        t.CoDinh(DongTieuDe + 1, bc.ViTri["TEN"]);

        // Vùng nhập: kẻ ô, định dạng số/chữ theo cột.
        var soDongVe = Math.Max(duLieu.Count + 50, laTrangNhap ? 300 : 20);
        var cuoiDuLieu = DongDuLieu + soDongVe - 1;
        foreach (var c in CacCot.Where(x => x.DoRong > 0))
        {
            var cot = bc.ViTri[c.Ma];
            var canh = c.DinhDangSo is "#,##0" or "0" or "0.######" ? "right" : c.DinhDangSo == "hh:mm" ? "center" : "left";
            t.KieuVung(DongDuLieu, cot, cuoiDuLieu, cot, new KieuO(ChuThuong, null, true, canh, "center", c.Ma == "MOTA", c.DinhDangSo));
        }
        foreach (var (_, cotNut, _, _) in bc.NhomPhu) t.KieuVung(DongDuLieu, cotNut, cuoiDuLieu, cotNut, new KieuO(ChuThuong, "F2F2F2", true));
        t.KieuVung(DongDuLieu, bc.CotKiemTra, cuoiDuLieu, bc.CotKiemTra, KieuKiemTra);

        // Dữ liệu (file xuất khẩu, ví dụ mẫu).
        var dong = DongDuLieu;
        foreach (var d in duLieu)
        {
            if (d.TryGetValue("NGUYENNHAN", out var nguyenNhan) && nguyenNhan != null)
                t.Ghi(dong, bc.CotKiemTra, nguyenNhan.ToString(), KieuKiemTra);
            foreach (var (ma, giaTri) in d)
            {
                if (!bc.ViTri.TryGetValue(ma, out var cot) || giaTri == null) continue;
                var c = CacCot.First(x => x.Ma == ma);
                var canh = c.DinhDangSo is "#,##0" or "0" or "0.######" ? "right" : c.DinhDangSo == "hh:mm" ? "center" : "left";
                var kieu = new KieuO(ChuThuong, null, true, canh, "center", ma == "MOTA", c.DinhDangSo);
                switch (giaTri)
                {
                    case decimal so: t.GhiSo(dong, cot, (double)so, kieu); break;
                    case int so: t.GhiSo(dong, cot, so, kieu); break;
                    case double so: t.GhiSo(dong, cot, so, kieu); break;
                    case TimeOnly gio: t.GhiSo(dong, cot, gio.ToTimeSpan().TotalDays, kieu); break;
                    default: t.Ghi(dong, cot, giaTri.ToString(), kieu); break;
                }
            }
            dong++;
        }

        // Ràng buộc nhập và công thức kiểm tra cho vùng nhập.
        var cuoiRangBuoc = DongDuLieu + SoDongNhap - 1;
        string Vung(string ma) => $"{Cot(ma)}{DongDuLieu}:{Cot(ma)}{cuoiRangBuoc}";
        t.RangBuocDanhSach(Vung("LOAI"), "DS_Loai", "Vui lòng chọn Loại trong danh sách.", "Loại (*)|Chọn loại món trong danh sách.");
        t.RangBuocDoDai(Vung("MA"), 50, "Mã món tối đa 50 ký tự.", "Mã món (*)|Mã đã có trong hệ thống sẽ cập nhật món đó.");
        t.RangBuocDoDai(Vung("MAVACH"), 50, "Mã vạch tối đa 50 ký tự.", "Mã vạch|Đồ uống đóng chai / Mặt hàng khác: nhập mã in trên bao bì. Để trống thì hệ thống tự sinh.");
        t.RangBuocDoDai(Vung("TEN"), 120, "Tên món tối đa 120 ký tự.");
        t.RangBuocDoDai(Vung("TENKHAC"), 120, "Tên tối đa 120 ký tự.");
        t.RangBuocDanhSach(Vung("DVT"), "DS_DonVi", "Đơn vị chưa có trong danh sách. Bấm Yes để vẫn dùng đơn vị mới.", "Đơn vị tính (*)|Chọn hoặc gõ đơn vị mới.", chan: false);
        t.RangBuocSo(Vung("GIA"), 0, null, false, "Giá bán phải là số không âm.", "Giá bán (*)|Ví dụ 125000.");
        t.RangBuocSo(Vung("GIAVON"), 0, null, false, "Giá vốn phải là số không âm.");
        foreach (var ma in new[] { "THOIGIA", "GIATUDO", "ANTD", "DACTRUNG" }) t.RangBuocDanhSach(Vung(ma), "\"Có,Không\"", "Chỉ chọn Có hoặc Không.");
        t.RangBuocDoDai(Vung("MOTA"), 1000, "Mô tả tối đa 1000 ký tự.");
        t.RangBuocDanhSach(Vung("NHOM"), "DS_Nhom", "Nhóm này chưa có. Bấm Yes để vẫn dùng – khi nhập hệ thống sẽ hỏi tạo nhóm mới.", "Nhóm thực đơn|Lấy từ Danh mục › Nhóm món.", chan: false);
        t.RangBuocSo(Vung("THUTU"), 0, 1_000_000, true, "Thứ tự là số nguyên không âm.");
        t.RangBuocDanhSach(Vung("CHEBIEN"), "\"Bếp,Bar\"", "Chỉ chọn Bếp hoặc Bar.");
        t.RangBuocDanhSach(Vung("DL_MA"), "DS_NguyenLieu", "Mã nguyên vật liệu chưa có trong danh mục. Bấm Yes để vẫn giữ.", "Mã NVL|Lấy từ Danh mục › Nguyên vật liệu.", chan: false);
        t.RangBuocSo(Vung("DL_SL"), 0.000001, null, false, "Số lượng định lượng phải lớn hơn 0.");
        t.RangBuocSo(Vung("ST_GIA"), 0, null, false, "Giá thu thêm phải là số không âm.");
        t.RangBuocDanhSach(Vung("CB_HT"), "\"Cố định,Tùy chọn\"", "Chỉ chọn Cố định hoặc Tùy chọn.");
        t.RangBuocDanhSach(Vung("CB_MA"), "DS_Mon", "Mã món chưa có trong hệ thống. Bấm Yes nếu món này có trong chính file.", "Mã món thành phần|Món đã có hoặc món thêm trong file này.", chan: false);
        t.RangBuocSo(Vung("CB_SL"), 1, 1000, true, "Số lượng là số nguyên từ 1.");
        t.RangBuocSo(Vung("CD_TYLE"), 0.000001, null, false, "Tỷ lệ chuyển đổi phải lớn hơn 0.");
        t.GoiYO($"{Cot("KG_TU")}{DongDuLieu}:{Cot("KG_DEN")}{cuoiRangBuoc}", "Giờ|Gõ dạng 14:00.");
        t.RangBuocSo(Vung("KG_GIA"), 0, null, false, "Giá phải là số không âm.");

        if (!laTrangNhap) return;
        string A(string ma, int d) => $"{Cot(ma)}{d}";
        string TuyetDoi(string ma) => $"${Cot(ma)}${DongDuLieu}:${Cot(ma)}${cuoiRangBuoc}";
        for (var d = DongDuLieu; d <= cuoiRangBuoc; d++)
        {
            // Dòng đã có nguyên nhân lỗi thì giữ chữ, không ghi đè bằng công thức.
            if (d - DongDuLieu < duLieu.Count && duLieu[d - DongDuLieu].ContainsKey("NGUYENNHAN")) continue;
            var congThuc =
                $"IF(AND({A("LOAI", d)}=\"\",{A("TEN", d)}=\"\"),\"\"," +
                $"IF(OR({A("LOAI", d)}=\"\",{A("MA", d)}=\"\",{A("TEN", d)}=\"\",{A("DVT", d)}=\"\",{A("GIA", d)}=\"\"),\"Thiếu thông tin bắt buộc (*)\"," +
                $"IF(COUNTIFS({TuyetDoi("MA")},{A("MA", d)},{TuyetDoi("TEN")},\"<>\")>1,\"Mã món bị trùng trong file\"," +
                $"IF(ISNUMBER({A("GIA", d)}),\"\",\"Giá bán phải là số\"))))";
            t.GhiCongThuc(d, bc.CotKiemTra, congThuc, KieuKiemTra);
        }
    }

    private static void VeHuongDan(TrangGhi t)
    {
        t.Ghi(1, 1, "Ý NGHĨA CÁC CỘT TRONG MẪU NHẬP KHẨU THỰC ĐƠN", new KieuO(new KieuChu(Dam: true, Co: 15, Mau: "1F4E79")));
        t.ChieuCaoDong(1, 24);
        var dau = new KieuO(new KieuChu(Dam: true), "CCC0DA", true, "center", "center", true);
        string[] tieuDe = ["Nhóm cột", "Tên cột", "Bắt buộc", "Ý nghĩa", "Giá trị hợp lệ"];
        for (var i = 0; i < tieuDe.Length; i++) t.Ghi(3, i + 1, tieuDe[i], dau);
        var dong = 4;
        var oThuong = new KieuO(ChuThuong, null, true, "left", "center", true);
        foreach (var c in CacCot.Where(x => x.DoRong > 0))
        {
            t.Ghi(dong, 1, TenNhom[c.Nhom].Ten, oThuong);
            t.Ghi(dong, 2, c.TieuDe, oThuong with { Chu = new KieuChu(Dam: true) });
            t.Ghi(dong, 3, c.BatBuoc ? "Có (khi thêm mới)" : "", oThuong with { CanhNgang = "center" });
            t.Ghi(dong, 4, c.YNghia, oThuong);
            t.Ghi(dong, 5, c.GiaTriHopLe, oThuong);
            dong++;
        }
        dong++;
        var ghiChu = new[]
        {
            "• Thêm mới: Mã món chưa có trong hệ thống. Cập nhật: Mã món đã có – ô để trống giữ nguyên dữ liệu cũ; nhóm cột chi tiết nào có dòng thì danh sách đó được thay bằng dữ liệu trong file.",
            "• Một món có nhiều nguyên vật liệu / sở thích / thành phần / đơn vị / khung giờ: ghi mỗi dòng một chi tiết, các dòng sau để trống Loại và Tên món (có thể ghi lại Mã món).",
            "• Combo: Loại = Combo, khai báo món thành phần ở nhóm cột Thành phần combo. Món thành phần có thể là món mới thêm trong cùng file.",
            "• Định lượng chỉ là công thức tham chiếu: không tạo phiếu kho, không trừ tồn kho.",
            "• Trước khi lưu, hệ thống hiển thị bảng xem trước (thêm mới, cập nhật, lỗi, cảnh báo); còn lỗi thì không lưu dòng nào.",
        };
        foreach (var g in ghiChu) { t.Ghi(dong, 1, g, new KieuO(ChuThuong, CanhNgang: "left")); dong++; }
        t.DoRongCot(1, 26); t.DoRongCot(2, 26); t.DoRongCot(3, 14); t.DoRongCot(4, 60); t.DoRongCot(5, 50);
        t.CoDinh(3, 0);
    }

    private static void VeDanhSach(SoGhi so, TrangGhi t, DanhSachMau ds)
    {
        void Cot(int cot, string tieuDe, string tenVung, IEnumerable<string> giaTri)
        {
            t.Ghi(1, cot, tieuDe);
            var dong = 2;
            foreach (var g in giaTri.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase)) t.Ghi(dong++, cot, g);
            var cuoi = Math.Max(2, dong - 1);
            so.DatTenVung(tenVung, $"DanhSach!${TrangGhi.TenCot(cot)}$2:${TrangGhi.TenCot(cot)}${cuoi}");
        }
        Cot(1, "Loại", "DS_Loai", CacLoai);
        Cot(2, "Nhóm thực đơn", "DS_Nhom", ds.Nhom);
        Cot(3, "Đơn vị tính", "DS_DonVi", ds.DonVi.Concat(DonViMacDinh));
        Cot(4, "Mã nguyên vật liệu", "DS_NguyenLieu", ds.NguyenLieu.Select(x => x.Ma));
        Cot(5, "Mã món", "DS_Mon", ds.Mon.Select(x => x.Ma));
        // Tên tham khảo đứng cạnh mã để người dùng tra khi cần.
        var dong = 2;
        foreach (var (_, ten) in ds.NguyenLieu) t.Ghi(dong++, 6, ten);
    }

    private static List<DongGhi> DuLieuViDu()
    {
        DongGhi D(params (string, object?)[] o) { var d = new DongGhi(); foreach (var (k, v) in o) d[k] = v; return d; }
        return
        [
            D(("LOAI", "Món ăn"), ("MA", "VD001"), ("TEN", "Sushi cá hồi (ví dụ)"), ("TENKHAC", "Salmon sushi"), ("DVT", "Suất"), ("GIA", 249000m), ("GIAVON", 120000m),
              ("NHOM", "Sushi Nhật"), ("THUTU", 1), ("CHEBIEN", "Bếp"), ("DACTRUNG", "Có"), ("MOTA", "Cá hồi Na Uy, cơm giấm."),
              ("DL_MA", "NVL001"), ("DL_TEN", "Cá hồi"), ("DL_SL", 0.1m), ("DL_DVT", "kg"), ("ST_TEN", "Ít wasabi"), ("ST_GIA", 0m)),
            D(("MA", "VD001"), ("DL_MA", "NVL002"), ("DL_TEN", "Gạo Nhật"), ("DL_SL", 0.15m), ("DL_DVT", "kg"), ("ST_TEN", "Thêm gừng hồng"), ("ST_GIA", 5000m)),
            D(("LOAI", "Đồ uống pha chế"), ("MA", "VD002"), ("TEN", "Trà đào cam sả (ví dụ)"), ("DVT", "Ly"), ("GIA", 35000m), ("NHOM", "Đồ uống"),
              ("THOIGIA", "Có"), ("CHEBIEN", "Bar"), ("ST_TEN", "Ít đá"), ("CD_DVT", "Bình"), ("CD_TYLE", 4m),
              ("KG_TEN", "Giờ vàng"), ("KG_TU", new TimeOnly(14, 0)), ("KG_DEN", new TimeOnly(16, 0)), ("KG_GIA", 29000m)),
            D(("ST_TEN", "Không đường")),
            D(("LOAI", "Combo"), ("MA", "VD003"), ("TEN", "Combo trưa (ví dụ)"), ("DVT", "Suất"), ("GIA", 269000m), ("NHOM", "Combo"),
              ("CB_HT", "Cố định"), ("CB_MA", "VD001"), ("CB_TEN", "Sushi cá hồi (ví dụ)"), ("CB_SL", 1)),
            D(("MA", "VD003"), ("CB_MA", "VD002"), ("CB_TEN", "Trà đào cam sả (ví dụ)"), ("CB_SL", 1)),
            D(("LOAI", "Đồ uống đóng chai"), ("MA", "VD004"), ("TEN", "Nước suối (ví dụ)"), ("DVT", "Chai"), ("GIA", 10000m), ("NHOM", "Đồ uống"), ("CD_DVT", "Thùng"), ("CD_TYLE", 24m)),
            D(("LOAI", "Mặt hàng khác"), ("MA", "VD005"), ("TEN", "Khăn lạnh (ví dụ)"), ("DVT", "Cái"), ("GIA", 3000m), ("NHOM", "Khác"), ("ANTD", "Có")),
        ];
    }

    // ---------- Đọc file người dùng tải lên ----------

    public sealed record DongDoc(int SoDong, Dictionary<string, OExcel> GiaTri);

    public sealed record KetQuaDoc(string DinhDang, string TenTrang, List<DongDoc> Dong, List<string> CotBoQua, HashSet<string> CotCo);

    public static string ChuanHoaTen(string? s)
    {
        var b = TimKiemUtil.BoDau(s).Replace("(*)", " ").Replace("*", " ");
        b = Regex.Replace(b, @"[^a-z0-9%]+", " ");
        b = Regex.Replace(b, @"\s+", " ").Trim();
        // Cột ghi chú "(tham khảo)" trong mẫu của hệ thống vẫn là cùng một cột.
        return b.EndsWith(" tham khao") ? b[..^" tham khao".Length] : b;
    }

    private static readonly Dictionary<string, string[]> TuKhoaNhom = new()
    {
        // Thứ tự kiểm tra quan trọng: nhãn CUKCUK "Món ăn theo nguyên vật liệu; combo; ... set mặc định" là nhóm chi tiết món (combo),
        // nên xét combo trước định lượng.
        [NhomSoThich] = ["so thich"],
        [NhomCombo] = ["combo", "thanh phan", "mon chi tiet", "chi tiet mon", "set mac dinh"],
        [NhomDinhLuong] = ["dinh luong", "nguyen vat lieu", "nguyen lieu", "nvl"],
        [NhomChuyenDoi] = ["chuyen doi", "quy doi"],
        [NhomKhungGio] = ["khung gio", "thoi gia"],
        [NhomChinh] = ["thong tin", "mon an", "do uong", "hang hoa"],
    };

    public static KetQuaDoc Doc(SoExcel so)
    {
        // Chọn trang: bỏ trang ẩn, "Ví dụ mẫu", "Hướng dẫn"; ưu tiên trang tên "Thực đơn"; trang phải có dòng tiêu đề nhận được.
        var ungVien = so.Trang.Where(x => !x.An).Select(t => (Trang: t, Ten: ChuanHoaTen(t.Ten)))
            .Where(x => !x.Ten.Contains("vi du") && !x.Ten.Contains("huong dan") && !x.Ten.Contains("danhsach") && x.Ten != "danh sach")
            .OrderByDescending(x => x.Ten.Contains("thuc don") ? 1 : 0).ToList();
        foreach (var (trang, _) in ungVien)
        {
            var dongTieuDe = TimDongTieuDe(trang);
            if (dongTieuDe >= 0) return DocTrang(so.DinhDang, trang, dongTieuDe);
        }
        throw new ArgumentException("Không tìm thấy dòng tiêu đề có cột \"Mã món\" và \"Tên món\" trong file. Vui lòng dùng file mẫu của hệ thống hoặc file thực đơn CUKCUK.");
    }

    private static int TimDongTieuDe(TrangExcel t)
    {
        foreach (var (dong, hang) in t.Dong.Where(x => x.Key < 60))
        {
            var ten = hang.Values.Select(x => ChuanHoaTen(x.Chu)).ToHashSet();
            var coMa = ten.Overlaps(CacCot.First(x => x.Ma == "MA").BiDanh);
            var coTenHoacLoai = ten.Overlaps(CacCot.First(x => x.Ma == "TEN").BiDanh) || ten.Overlaps(CacCot.First(x => x.Ma == "LOAI").BiDanh)
                || ten.Overlaps(CacCot.First(x => x.Ma == "GIA").BiDanh);
            if (coMa && coTenHoacLoai) return dong;
        }
        return -1;
    }

    private static KetQuaDoc DocTrang(string dinhDang, TrangExcel t, int dongTieuDe)
    {
        var soCot = t.SoCot;
        string Lay(int d, int c) => t.Chu(d, c);
        var maCot = new Dictionary<int, string>();
        var biBoQua = new List<string>();

        // Dòng ngay dưới tiêu đề là "tiêu đề phụ" nếu không có Loại/Mã/Tên (ví dụ CUKCUK: Phí dịch vụ › Số tiền / Phần trăm).
        int CotTheoTen(params string[] ma) => Enumerable.Range(0, soCot).FirstOrDefault(c => ma.Any(m => CacCot.First(x => x.Ma == m).BiDanh.Contains(ChuanHoaTen(Lay(dongTieuDe, c)))), -1);
        var cotMaTam = CotTheoTen("MA"); var cotTenTam = CotTheoTen("TEN"); var cotLoaiTam = CotTheoTen("LOAI");
        bool OTrong(int d, int c) => c < 0 || string.IsNullOrWhiteSpace(Lay(d, c));
        var coTieuDePhu = OTrong(dongTieuDe + 1, cotMaTam) && OTrong(dongTieuDe + 1, cotTenTam) && OTrong(dongTieuDe + 1, cotLoaiTam)
                          && t.Dong.ContainsKey(dongTieuDe + 1);
        var dongDuLieu = dongTieuDe + (coTieuDePhu ? 2 : 1);

        // Tên nhóm của từng cột: lấy từ các dòng phía trên tiêu đề, ô gộp thì kéo sang phải đến ô có chữ kế tiếp.
        var nhomCot = new string[soCot];
        for (var d = Math.Max(0, dongTieuDe - 2); d < dongTieuDe; d++)
        {
            var hienTai = "";
            for (var c = 0; c < soCot; c++)
            {
                var chu = ChuanHoaTen(Lay(d, c));
                if (chu.Length > 0) hienTai = chu;
                if (hienTai.Length > 0) nhomCot[c] = hienTai;
            }
        }
        var tieuDeCha = "";
        var daGan = new HashSet<string>();
        for (var c = 0; c < soCot; c++)
        {
            var tren = Lay(dongTieuDe, c);
            if (!string.IsNullOrWhiteSpace(tren)) tieuDeCha = tren;
            var duoi = coTieuDePhu ? Lay(dongTieuDe + 1, c) : "";
            var ten = ChuanHoaTen(string.IsNullOrWhiteSpace(duoi) ? tren : (string.IsNullOrWhiteSpace(tren) ? tieuDeCha : tren) + " " + duoi);
            if (ten.Length == 0) continue;
            // Cột CUKCUK hệ thống không dùng (Phí dịch vụ đặc biệt...) và cột Kiểm tra: bỏ qua lặng lẽ.
            if (CotBoQuaLangLe.Contains(ten) || ten.StartsWith("phi dich vu")) continue;
            // Tên cột trùng nhau giữa các nhóm (Đơn vị tính, Số lượng...): ưu tiên cột thuộc đúng nhóm ghi ở dòng trên,
            // không có dòng nhóm thì gán lần lượt theo thứ tự nhóm chính → định lượng → ... như mẫu CUKCUK.
            var nhom = NhomCuaCot(nhomCot[c]);
            var phuHop = CacCot.Where(x => !daGan.Contains(x.Ma) && x.BiDanh.Contains(ten)).ToList();
            // Biết nhóm: chỉ nhận cột của đúng nhóm đó (hoặc nhóm chính), không gán sang nhóm phụ khác
            // (ví dụ "Giá bán" trong nhóm Đơn vị chuyển đổi của CUKCUK không phải giá theo khung giờ).
            var chon = nhom == null ? phuHop.FirstOrDefault()
                : phuHop.FirstOrDefault(x => x.Nhom == nhom) ?? phuHop.FirstOrDefault(x => x.Nhom == NhomChinh);
            // Cột tham khảo lặp lại (Đơn vị tính, Tên món... trong nhóm phụ) không cần báo bỏ qua.
            if (chon == null && CacCot.Any(x => x.BiDanh.Contains(ten))) continue;
            if (chon == null) { biBoQua.Add(string.IsNullOrWhiteSpace(tren) ? duoi : tren); continue; }
            maCot[c] = chon.Ma;
            daGan.Add(chon.Ma);
        }
        if (!maCot.ContainsValue("MA")) throw new ArgumentException("File thiếu cột \"Mã món\".");

        var ketQua = new List<DongDoc>();
        foreach (var (dong, hang) in t.Dong.Where(x => x.Key >= dongDuLieu))
        {
            var giaTri = new Dictionary<string, OExcel>();
            foreach (var (c, ma) in maCot)
                if (hang.TryGetValue(c, out var o) && !string.IsNullOrWhiteSpace(o.Chu)) giaTri[ma] = o;
            if (giaTri.Count > 0) ketQua.Add(new DongDoc(dong + 1, giaTri));
        }
        return new KetQuaDoc(dinhDang, t.Ten, ketQua, biBoQua.Distinct().ToList(), maCot.Values.ToHashSet());
    }

    private static string? NhomCuaCot(string? tenNhom)
    {
        if (string.IsNullOrWhiteSpace(tenNhom)) return null;
        foreach (var (nhom, tuKhoa) in TuKhoaNhom)
            if (tuKhoa.Any(tenNhom.Contains)) return nhom;
        return null;
    }

    // ---------- Chuyển giá trị ô ----------

    // Số theo thói quen Việt Nam: 125.000 / 125,000 / 125000 / 1.234,5 / 0,5 / "125.000 đ".
    public static bool DocSo(OExcel? o, out decimal so)
    {
        so = 0;
        if (o == null) return false;
        if (o.So is double d && !o.LaNgay) { so = (decimal)Math.Round(d, 6); return true; }
        var s = Regex.Replace(o.Chu.ToLowerInvariant(), @"(vnđ|vnd|đồng|dong|đ|\s)", "");
        if (s.Length == 0) return false;
        var coCham = s.Contains('.'); var coPhay = s.Contains(',');
        if (coCham && coPhay)
            s = s.LastIndexOf(',') > s.LastIndexOf('.') ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        else if (coCham && Regex.IsMatch(s, @"^-?\d{1,3}(\.\d{3})+$")) s = s.Replace(".", "");
        else if (coPhay && Regex.IsMatch(s, @"^-?\d{1,3}(,\d{3})+$")) s = s.Replace(",", "");
        else if (coPhay) s = s.Replace(',', '.');
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out so);
    }

    public static bool? DocCoKhong(OExcel? o)
    {
        if (o == null) return null;
        var s = ChuanHoaTen(o.Chu);
        if (s is "co" or "x" or "yes" or "y" or "true" or "1" or "dung" or "v") return true;
        if (s is "khong" or "no" or "n" or "false" or "0" or "sai" or "") return false;
        if (o.Chu.Trim() is "✓" or "✔" or "☑") return true;
        return null;
    }

    // Giờ: ô giờ của Excel, "14:00", "14h", "14h30", "2:30 PM".
    public static bool DocGio(OExcel? o, out TimeOnly gio)
    {
        gio = default;
        if (o == null) return false;
        if (o.So is double d && (o.LaNgay || d < 1) && d >= 0)
        {
            var phan = d - Math.Floor(d);
            gio = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(Math.Round(phan * 24 * 60) % (24 * 60)));
            return true;
        }
        var s = o.Chu.Trim().ToLowerInvariant().Replace("giờ", ":").Replace("g", ":").Replace("h", ":").Replace("phút", "").Trim();
        if (s.EndsWith(':')) s += "00";
        return TimeOnly.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out gio)
               || TimeOnly.TryParse(s, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out gio);
    }
}
