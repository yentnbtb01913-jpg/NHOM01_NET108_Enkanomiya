using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;

namespace QuanLyNhaHangMVC.Util.Excel;

// Nhập khẩu thực đơn từ Excel theo 2 bước:
//  1. Xem trước: đọc file, kiểm tra từng dòng, so với dữ liệu đang có → Thêm mới / Cập nhật / Lỗi / Cảnh báo / Cần chọn. Chưa lưu gì.
//  2. Xác nhận: người dùng chọn món được cập nhật, cách xử lý loại/nhóm lạ → kiểm tra lại với dữ liệu mới nhất rồi lưu trong một giao dịch.
// Định lượng chỉ là công thức tham chiếu: không tạo phiếu kho, không trừ tồn.
public static class NhapThucDonUtil
{
    // ---------- Dữ liệu trả về cho màn hình xem trước (JSON) ----------
    public sealed class LuaChonNhap
    {
        // Khi gặp món đã có: "capNhat" (gộp, không xóa gì) | "ghiDe" (thay toàn bộ Định lượng NVL) | "boQua" (không đổi). Xem GopDanhSachUtil.
        public string? CheDo { get; set; }
        public List<string> CapNhat { get; set; } = new();
        public Dictionary<string, string> Loai { get; set; } = new();
        public Dictionary<string, string> Nhom { get; set; } = new();
    }

    public sealed record Loi(int SoDong, string Cot, string NoiDung);
    public sealed record CanhBao(int SoDong, string NoiDung);
    public sealed record ThayDoi(string Truong, string Cu, string Moi);
    public sealed record DongMoi(int SoDong, string Ma, string Ten, string Loai, string Nhom, string DonVi, decimal Gia, string ChiTiet);
    // MatDinhLuong: chế độ Ghi đè sẽ bỏ định lượng NVL đang có nhưng không có trong tệp (tô cam để người dùng lưu ý).
    public sealed record DongCapNhat(int SoDong, string Ma, string Ten, List<ThayDoi> ThayDoi, bool MatDinhLuong = false);
    public sealed record DongKhongDoi(int SoDong, string Ma, string Ten);
    public sealed record ChonLoai(string Khoa, string GiaTri, List<int> CacDong, string GoiY);
    public sealed record ChonNhom(string Khoa, string Ten, int SoMon, string GoiY, string LyDo);
    public sealed record CotHien(string Ma, string TieuDe, bool CanPhai);
    // TrangThai: moi | capNhat | khongDoi | loi. Doi: ô bị thay đổi (cũ → mới); Loi: ô lỗi và lý do; GhiChu: cảnh báo/lỗi của dòng.
    public sealed record DongHien(int SoDong, string Ma, bool LaChiTiet, string TrangThai, Dictionary<string, string> Gt,
        Dictionary<string, string> Doi, Dictionary<string, string> Loi, List<string> GhiChu, bool MatDinhLuong = false, List<string>? MoTaDoi = null);

    public sealed class KeHoachNhap
    {
        public string Token { get; set; } = "";
        public string TenFile { get; set; } = "";
        public string CheDo { get; set; } = GopDanhSachUtil.CapNhat;
        public string DinhDang { get; set; } = "";
        public string TenTrang { get; set; } = "";
        public int SoDongDoc { get; set; }
        public List<DongMoi> Moi { get; } = new();
        public List<DongCapNhat> CapNhat { get; } = new();
        public List<DongKhongDoi> KhongDoi { get; } = new();
        public List<Loi> Loi { get; } = new();
        public List<CanhBao> CanhBao { get; } = new();
        public List<ChonLoai> ChonLoai { get; } = new();
        public List<ChonNhom> ChonNhom { get; } = new();
        public List<string> CotBoQua { get; set; } = new();
        public List<string> DsLoai { get; } = MauThucDonUtil.CacLoai.ToList();
        public List<string> DsNhom { get; set; } = new();
        // Bảng kéo ngang ở bước "Kiểm tra dữ liệu": mỗi dòng file là một dòng bảng, cột theo đúng thứ tự file mẫu.
        public List<CotHien> Cot { get; } = new();
        public List<DongHien> Dong { get; } = new();
        public int SoMonHopLe { get; set; }
        public int SoMonLoi { get; set; }
        [JsonIgnore] internal List<MonNhap> Mon { get; } = new();
        [JsonIgnore] internal HashSet<int> DongLoiRieng { get; } = new();
    }

    // ---------- Lưu tạm kết quả đọc file giữa bước xem trước và bước xác nhận (20 phút, theo người dùng) ----------
    private sealed class TamNhap
    {
        public DateTime HetHan; public string NguoiDung = ""; public string TenFile = ""; public MauThucDonUtil.KetQuaDoc Doc = null!;
        // Đã lưu thì không cho xác nhận lần nữa; file các dòng lỗi được giữ lại để tải ở bước Kết quả.
        public bool DaLuu; public byte[]? FileLoi;
    }
    private static readonly ConcurrentDictionary<string, TamNhap> KhoTam = new();

    public static string LuuTam(string nguoiDung, string tenFile, MauThucDonUtil.KetQuaDoc doc)
    {
        foreach (var (k, v) in KhoTam) if (v.HetHan < DateTime.Now) KhoTam.TryRemove(k, out _);
        var token = Guid.NewGuid().ToString("N");
        KhoTam[token] = new TamNhap { HetHan = DateTime.Now.AddMinutes(30), NguoiDung = nguoiDung, TenFile = tenFile, Doc = doc };
        return token;
    }

    public static (string TenFile, MauThucDonUtil.KetQuaDoc Doc, bool DaLuu, byte[]? FileLoi)? LayTam(string? token, string nguoiDung)
    {
        if (string.IsNullOrEmpty(token) || !KhoTam.TryGetValue(token, out var v) || v.NguoiDung != nguoiDung || v.HetHan < DateTime.Now) return null;
        return (v.TenFile, v.Doc, v.DaLuu, v.FileLoi);
    }

    public static void DanhDauDaLuu(string token, byte[]? fileLoi)
    {
        if (KhoTam.TryGetValue(token, out var v)) { v.DaLuu = true; v.FileLoi = fileLoi; }
    }

    public static void XoaTam(string token) => KhoTam.TryRemove(token, out _);

    // ---------- Món đọc được từ file ----------
    internal sealed class MonNhap
    {
        public int SoDong;
        public string Ma = "";
        public MonAn? Cu;
        public bool ChiChiTiet;
        public Dictionary<string, OExcel> Chinh = new();
        public Dictionary<string, List<(int SoDong, Dictionary<string, OExcel> GiaTri)>> ChiTiet = new();
        // Giá trị đã kiểm tra (null = không đổi khi cập nhật).
        public string? LoaiMon, LoaiDoUong, LoaiCombo, Ten, TenKhac, DonVi, MoTa, MaVach, Nhom, KhuCheBien;
        public bool? BanThanhPham, ThoiGia, GiaTuDo, AnThucDon, DacTrung;
        public decimal? Gia, GiaVon;
        public int? ThuTu;
        public bool NhomMoi;
        public List<(int NvlId, decimal SoLuong)>? DinhLuong;
        public List<(string Ten, decimal Gia)>? SoThich;
        public List<(string? MaFile, int? MonId, int SoLuong)>? ThanhPhan;
        public List<(string DonVi, decimal TyLe)>? ChuyenDoi;
        public List<(string Ten, TimeOnly Tu, TimeOnly Den, decimal Gia)>? KhungGio;
        public bool CoLoi;
        public bool MatDinhLuong;
        public List<ThayDoi> ThayDoi = new();
        public string? Khoa;
        public string? LoaiDuKien;
        public List<int> CacDong = new();
    }

    private static readonly string[] NhomPhu = [MauThucDonUtil.NhomDinhLuong, MauThucDonUtil.NhomSoThich, MauThucDonUtil.NhomCombo, MauThucDonUtil.NhomChuyenDoi, MauThucDonUtil.NhomKhungGio];
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private static string TenCot(string ma) => MauThucDonUtil.CacCot.First(x => x.Ma == ma).TieuDe;
    private static string Tien(decimal? so) => so == null ? "" : so.Value.ToString("#,##0.##", Vi);

    public static async Task<KeHoachNhap> LapKeHoachAsync(NhaHangDbContext db, MauThucDonUtil.KetQuaDoc doc, LuaChonNhap? chon)
    {
        chon ??= new LuaChonNhap();
        var cheDo = GopDanhSachUtil.ChuanHoa(chon.CheDo);
        var kh = new KeHoachNhap { CheDo = cheDo, DinhDang = doc.DinhDang, TenTrang = doc.TenTrang, SoDongDoc = doc.Dong.Count, CotBoQua = doc.CotBoQua };

        var dsMon = await db.MonAns.AsNoTracking().ToListAsync();
        // Mã món như trên lưới Thực đơn: món chưa lưu mã hiển thị dạng MON + Id (ví dụ MON001).
        var monTheoMa = dsMon.GroupBy(MaHienThi, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.OrderByDescending(m => m.MaMon != null).First(), StringComparer.OrdinalIgnoreCase);
        // Bổ sung vào danh mục các nhóm đang dùng trong thực đơn (giống khi mở màn hình Thực đơn) để so khớp nhóm cho đúng.
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        var dsNhom = await NhomMonUtil.LayDanhSachTenAsync(db);
        kh.DsNhom = dsNhom;
        var dsNvl = await db.NguyenVatLieux.AsNoTracking().ToListAsync();

        // 1. Gom dòng thành món: dòng có thông tin chính là món mới; dòng chỉ có cột chi tiết thuộc món ghi Mã món hoặc món ngay phía trên.
        var monTrongFile = new Dictionary<string, MonNhap>(StringComparer.OrdinalIgnoreCase);
        MonNhap? monTruoc = null;
        var cotChinh = MauThucDonUtil.CacCot.Where(x => x.Nhom == MauThucDonUtil.NhomChinh && x.Ma != "MA").Select(x => x.Ma).ToHashSet();
        foreach (var dong in doc.Dong)
        {
            var ma = dong.GiaTri.TryGetValue("MA", out var oMa) ? KiemTraUtil.ChuanHoa(oMa.Chu, 200) : "";
            var laDongChinh = dong.GiaTri.Keys.Any(cotChinh.Contains);
            MonNhap? mon;
            if (laDongChinh)
            {
                if (ma.Length == 0) { kh.Loi.Add(new(dong.SoDong, "Mã món", "Thiếu mã món.")); kh.DongLoiRieng.Add(dong.SoDong); monTruoc = null; continue; }
                if (monTrongFile.TryGetValue(ma, out var daCo) && !daCo.ChiChiTiet)
                {
                    kh.Loi.Add(new(dong.SoDong, "Mã món", $"Mã \"{ma}\" bị trùng với dòng {daCo.SoDong} trong file."));
                    kh.DongLoiRieng.Add(dong.SoDong); monTruoc = null; continue;
                }
                mon = new MonNhap { SoDong = dong.SoDong, Ma = ma };
                foreach (var (k, v) in dong.GiaTri) if (cotChinh.Contains(k)) mon.Chinh[k] = v;
                monTrongFile[ma] = mon;
                monTruoc = mon;
            }
            else if (ma.Length > 0)
            {
                if (!monTrongFile.TryGetValue(ma, out mon))
                {
                    // Chỉ có dòng chi tiết cho món đã có: cập nhật riêng danh sách chi tiết của món đó.
                    if (!monTheoMa.ContainsKey(ma)) { kh.Loi.Add(new(dong.SoDong, "Mã món", $"Dòng chi tiết ghi mã \"{ma}\" nhưng không có dòng thông tin món này trong file hay trong hệ thống.")); kh.DongLoiRieng.Add(dong.SoDong); continue; }
                    mon = new MonNhap { SoDong = dong.SoDong, Ma = ma, ChiChiTiet = true };
                    monTrongFile[ma] = mon;
                }
                monTruoc = mon;
            }
            else
            {
                mon = monTruoc;
                if (mon == null) { kh.Loi.Add(new(dong.SoDong, "Mã món", "Dòng chi tiết không biết thuộc món nào. Hãy ghi Mã món.")); kh.DongLoiRieng.Add(dong.SoDong); continue; }
            }
            mon.CacDong.Add(dong.SoDong);
            foreach (var nhom in NhomPhu)
            {
                var giaTri = dong.GiaTri.Where(x => MauThucDonUtil.CacCot.First(c => c.Ma == x.Key).Nhom == nhom).ToDictionary(x => x.Key, x => x.Value);
                if (giaTri.Count == 0) continue;
                if (!mon.ChiTiet.TryGetValue(nhom, out var ds)) mon.ChiTiet[nhom] = ds = new();
                ds.Add((dong.SoDong, giaTri));
            }
        }

        // 2. Kiểm tra từng món.
        var chonLoai = new Dictionary<string, ChonLoai>();
        var chonNhom = new Dictionary<string, (string Ten, int SoMon, string GoiY, string LyDo)>();
        var maVachTrongFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // Gắn món đã có trước khi kiểm tra, để combo nhắc tới món nằm phía dưới trong file vẫn nhận ra đúng món.
        foreach (var mon in monTrongFile.Values)
        {
            monTheoMa.TryGetValue(mon.Ma, out mon.Cu);
            var loaiFile = mon.Chinh.TryGetValue("LOAI", out var oLoai) ? PhanLoai(oLoai.Chu, mon.Chinh.GetValueOrDefault("LOAIDOUONG")?.Chu) : null;
            mon.LoaiDuKien = loaiFile?.LoaiMon ?? mon.Cu?.LoaiMon;
        }
        foreach (var mon in monTrongFile.Values.OrderBy(x => x.SoDong))
        {
            var laMoi = mon.Cu == null;
            void L(string cot, string nd, int? soDong = null) { kh.Loi.Add(new(soDong ?? mon.SoDong, cot, nd)); mon.CoLoi = true; }
            string? Chu(string ma) => mon.Chinh.TryGetValue(ma, out var o) ? KiemTraUtil.ChuanHoa(o.Chu, 5000) : null;

            if (mon.Ma.Length > 50) L("Mã món", "Mã món tối đa 50 ký tự.");

            // Loại món.
            var loaiGoc = Chu("LOAI");
            if (loaiGoc != null)
            {
                var pl = PhanLoai(loaiGoc, Chu("LOAIDOUONG"));
                if (pl == null) L("Loại", $"Loại \"{loaiGoc}\" không hợp lệ. Chọn: {string.Join(", ", MauThucDonUtil.CacLoai)}.");
                else
                {
                    if (pl.Value.CanChon)
                    {
                        var khoa = MauThucDonUtil.ChuanHoaTen(loaiGoc);
                        if (!chonLoai.TryGetValue(khoa, out var cl)) chonLoai[khoa] = cl = new ChonLoai(khoa, loaiGoc, new(), pl.Value.GoiY);
                        cl.CacDong.Add(mon.SoDong);
                        var daChon = chon.Loai.TryGetValue(khoa, out var x) && MauThucDonUtil.CacLoai.Contains(x) ? x : pl.Value.GoiY;
                        pl = PhanLoai(daChon, null);
                    }
                    (mon.LoaiMon, mon.LoaiDoUong, mon.BanThanhPham) = (pl!.Value.LoaiMon, pl.Value.LoaiDoUong, pl.Value.BanThanhPham);
                }
            }
            else if (laMoi) L("Loại", "Thiếu Loại.");

            // Chữ.
            mon.Ten = Chu("TEN"); mon.TenKhac = Chu("TENKHAC"); mon.DonVi = Chu("DVT"); mon.MoTa = Chu("MOTA"); mon.MaVach = Chu("MAVACH");
            if (laMoi && !mon.ChiChiTiet)
            {
                if (mon.Ten == null) L("Tên món", "Thiếu Tên món.");
                if (mon.DonVi == null) L("Đơn vị tính", "Thiếu Đơn vị tính.");
                if (!mon.Chinh.ContainsKey("GIA")) L("Giá bán", "Thiếu Giá bán.");
            }
            if (mon.Ten?.Length > 120) L("Tên món", "Tên món tối đa 120 ký tự.");
            if (mon.TenKhac?.Length > 120) L("Tên món ngôn ngữ khác", "Tối đa 120 ký tự.");
            if (mon.DonVi?.Length > 30) L("Đơn vị tính", "Đơn vị tính tối đa 30 ký tự.");
            if (mon.MoTa?.Length > 1000) L("Mô tả", "Mô tả tối đa 1000 ký tự.");
            if (mon.MaVach != null)
            {
                if (mon.MaVach.Length > 50) L("Mã vạch", "Mã vạch tối đa 50 ký tự.");
                else if (!QuanLyNhaHangMVC.Util.BanHang.MaMonUtil.HopLe(mon.MaVach))
                    L("Mã vạch", "Mã vạch phải là EAN-8, UPC-A hoặc EAN-13 (8, 12 hoặc 13 chữ số, đúng số kiểm tra).");
                if (dsMon.Any(x => string.Equals(x.MaVach, mon.MaVach, StringComparison.OrdinalIgnoreCase) && x.Id != mon.Cu?.Id))
                    L("Mã vạch", $"Mã vạch \"{mon.MaVach}\" đã dùng cho món khác.");
                if (maVachTrongFile.TryGetValue(mon.MaVach, out var dongTrung)) L("Mã vạch", $"Mã vạch trùng với dòng {dongTrung} trong file.");
                else maVachTrongFile[mon.MaVach] = mon.SoDong;
            }

            // Số.
            decimal? So(string ma, string ten, bool soNguyen = false)
            {
                if (!mon.Chinh.TryGetValue(ma, out var o)) return null;
                if (!MauThucDonUtil.DocSo(o, out var so)) { L(ten, $"\"{o.Chu}\" không phải là số."); return null; }
                if (so < 0) { L(ten, "Không được là số âm."); return null; }
                if (soNguyen && so != Math.Floor(so)) { L(ten, "Phải là số nguyên."); return null; }
                if (so > 999_999_999_999m) { L(ten, "Số quá lớn."); return null; }
                return so;
            }
            mon.Gia = So("GIA", "Giá bán"); mon.GiaVon = So("GIAVON", "Giá vốn");
            var thuTu = So("THUTU", "Thứ tự món", true); mon.ThuTu = thuTu == null ? null : (int)Math.Min(thuTu.Value, 1_000_000);

            bool? CoKhong(string ma, string ten)
            {
                if (!mon.Chinh.TryGetValue(ma, out var o)) return null;
                var gt = MauThucDonUtil.DocCoKhong(o);
                if (gt == null) L(ten, $"\"{o.Chu}\" không hợp lệ, chỉ ghi Có hoặc Không.");
                return gt;
            }
            mon.ThoiGia = CoKhong("THOIGIA", "Thay đổi theo thời giá"); mon.GiaTuDo = CoKhong("GIATUDO", "Điều chỉnh giá tự do");
            mon.AnThucDon = CoKhong("ANTD", "Không hiển thị trên thực đơn"); mon.DacTrung = CoKhong("DACTRUNG", "Là món đặc trưng");

            var loaiCuoi = mon.LoaiMon ?? mon.Cu?.LoaiMon ?? "Món ăn";
            var doUongCuoi = mon.LoaiMon != null ? mon.LoaiDoUong : mon.Cu?.LoaiDoUong;

            var cheBien = Chu("CHEBIEN");
            if (cheBien != null)
            {
                var cb = MauThucDonUtil.ChuanHoaTen(cheBien);
                mon.KhuCheBien = cb is "bep" or "nha bep" or "kitchen" ? "Bếp" : cb is "bar" or "quay bar" or "quay pha che" or "pha che" ? "Bar" : null;
                if (mon.KhuCheBien == null) L("Chế biến tại", $"\"{cheBien}\" không hợp lệ, chỉ ghi Bếp hoặc Bar.");
            }
            else if (laMoi && !mon.ChiChiTiet) mon.KhuCheBien = loaiCuoi == "Đồ uống" ? "Bar" : "Bếp";

            // Nhóm thực đơn: có sẵn → dùng; gần giống → gợi ý gộp; hoàn toàn mới → gợi ý tạo nhóm.
            var nhom = Chu("NHOM");
            if (nhom == null && laMoi && !mon.ChiChiTiet)
            {
                nhom = loaiCuoi switch { "Đồ uống" => "Đồ uống", "Combo" => "Combo", "Khác" => "Khác", _ => "Món ăn" };
                kh.CanhBao.Add(new(mon.SoDong, $"Món \"{mon.Ten}\" chưa ghi Nhóm thực đơn, sẽ xếp vào nhóm \"{nhom}\"."));
            }
            if (nhom != null)
            {
                if (nhom.Length > 60) L("Nhóm thực đơn", "Tên nhóm tối đa 60 ký tự.");
                var coSan = dsNhom.FirstOrDefault(x => string.Equals(x, nhom, StringComparison.OrdinalIgnoreCase));
                if (coSan != null) mon.Nhom = coSan;
                else
                {
                    var khoa = MauThucDonUtil.ChuanHoaTen(nhom);
                    if (!chonNhom.TryGetValue(khoa, out var cn))
                    {
                        var (goiY, lyDo) = GoiYNhom(nhom, dsNhom);
                        cn = (nhom, 0, goiY, lyDo);
                    }
                    chonNhom[khoa] = cn with { SoMon = cn.SoMon + 1 };
                    var daChon = chon.Nhom.TryGetValue(khoa, out var x) ? x : cn.GoiY;
                    var nhomCoSan = dsNhom.FirstOrDefault(n => string.Equals(n, daChon, StringComparison.OrdinalIgnoreCase));
                    if (nhomCoSan != null) mon.Nhom = nhomCoSan;
                    else { mon.Nhom = cn.Ten; mon.NhomMoi = true; }
                }
            }

            // Hình thức combo (ghi ở nhóm cột Thành phần combo).
            var htCombo = mon.ChiTiet.GetValueOrDefault(MauThucDonUtil.NhomCombo)?.Select(x => x.GiaTri.GetValueOrDefault("CB_HT")).FirstOrDefault(x => x != null);
            if (htCombo != null)
            {
                var ht = MauThucDonUtil.ChuanHoaTen(htCombo.Chu);
                mon.LoaiCombo = ht is "co dinh" or "cố định" ? "Cố định" : ht is "tuy chon" ? "Tùy chọn" : null;
                if (mon.LoaiCombo == null) L("Hình thức combo", $"\"{htCombo.Chu}\" không hợp lệ, chỉ ghi Cố định hoặc Tùy chọn.");
            }
            if (loaiCuoi == "Combo" && laMoi && mon.LoaiCombo == null) mon.LoaiCombo = "Cố định";

            KiemTraChiTiet(mon, kh, loaiCuoi, doUongCuoi, dsNvl, dsMon, monTrongFile, L);
            if (mon.ChiChiTiet && mon.DinhLuong == null && mon.SoThich == null && mon.ThanhPhan == null && mon.ChuyenDoi == null && mon.KhungGio == null && !mon.CoLoi)
                continue;
            kh.Mon.Add(mon);
        }
        // Nhập một phần: món lỗi không được lưu, nên combo nhắc tới món MỚI bị lỗi trong file phải bỏ thành phần đó.
        var maMonLoi = monTrongFile.Values.Where(x => x.CoLoi && x.Cu == null).Select(x => x.Ma).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var mon in kh.Mon.Where(x => !x.CoLoi && x.ThanhPhan != null))
        {
            var bo = mon.ThanhPhan!.Where(x => x.MonId == null && x.MaFile != null && maMonLoi.Contains(x.MaFile)).ToList();
            foreach (var tp in bo)
            {
                mon.ThanhPhan!.Remove(tp);
                kh.CanhBao.Add(new(mon.SoDong, $"\"{mon.Ten ?? mon.Ma}\": món thành phần \"{tp.MaFile}\" có lỗi nên không được nhập, combo bỏ thành phần này."));
            }
        }
        kh.ChonLoai.AddRange(chonLoai.Values);
        kh.ChonNhom.AddRange(chonNhom.Select(x => new ChonNhom(x.Key, x.Value.Ten, x.Value.SoMon, x.Value.GoiY, x.Value.LyDo)));

        // 3. So với dữ liệu đang có để chia Thêm mới / Cập nhật / Không đổi.
        var idCapNhat = kh.Mon.Where(x => x.Cu != null).Select(x => x.Cu!.Id).ToList();
        var dlCu = (await db.DinhLuongMons.AsNoTracking().Where(x => idCapNhat.Contains(x.MonAnId)).ToListAsync()).ToLookup(x => x.MonAnId);
        var stCu = (await db.SoThichPhucVuMons.AsNoTracking().Where(x => idCapNhat.Contains(x.MonAnId)).ToListAsync()).ToLookup(x => x.MonAnId);
        var tpCu = (await db.ThanhPhanCombos.AsNoTracking().Where(x => idCapNhat.Contains(x.ComboId)).ToListAsync()).ToLookup(x => x.ComboId);
        var cdCu = (await db.DonViChuyenDoiMons.AsNoTracking().Where(x => idCapNhat.Contains(x.MonAnId)).ToListAsync()).ToLookup(x => x.MonAnId);
        var kgCu = (await db.GiaTheoKhungGios.AsNoTracking().Where(x => idCapNhat.Contains(x.MonAnId)).ToListAsync()).ToLookup(x => x.MonAnId);
        static string ChuSo(decimal d) => d.ToString("0.######", CultureInfo.InvariantCulture);
        foreach (var mon in kh.Mon.Where(x => !x.CoLoi))
        {
            if (mon.Cu == null)
            {
                var chiTiet = new List<string>();
                if (mon.DinhLuong?.Count > 0) chiTiet.Add(mon.DinhLuong.Count + " NVL");
                if (mon.SoThich?.Count > 0) chiTiet.Add(mon.SoThich.Count + " sở thích");
                if (mon.ThanhPhan?.Count > 0) chiTiet.Add(mon.ThanhPhan.Count + " món thành phần");
                if (mon.ChuyenDoi?.Count > 0) chiTiet.Add(mon.ChuyenDoi.Count + " đơn vị chuyển đổi");
                if (mon.KhungGio?.Count > 0) chiTiet.Add(mon.KhungGio.Count + " khung giờ");
                kh.Moi.Add(new DongMoi(mon.SoDong, mon.Ma, mon.Ten ?? "", TenLoai(mon.LoaiMon, mon.LoaiDoUong, mon.BanThanhPham ?? false),
                    (mon.Nhom ?? "") + (mon.NhomMoi ? " (nhóm mới)" : ""), mon.DonVi ?? "", mon.Gia ?? 0, string.Join(" · ", chiTiet)));
                continue;
            }
            var cu = mon.Cu;
            void So(string truong, string cuGt, string? moiGt) { if (moiGt != null && !string.Equals(cuGt, moiGt, StringComparison.Ordinal)) mon.ThayDoi.Add(new(truong, cuGt, moiGt)); }
            string? Bool(bool? b) => b == null ? null : b.Value ? "Có" : "Không";
            if (mon.LoaiMon != null) So("Loại", TenLoai(cu.LoaiMon, cu.LoaiDoUong, cu.LaBanThanhPham), TenLoai(mon.LoaiMon, mon.LoaiDoUong, mon.BanThanhPham ?? false));
            So("Tên món", cu.Ten, mon.Ten);
            So("Tên món ngôn ngữ khác", cu.TenNgonNguKhac ?? "", mon.TenKhac);
            So("Mã vạch", cu.MaVach ?? "", mon.MaVach);
            So("Đơn vị tính", cu.DonVi, mon.DonVi);
            So("Giá bán", Tien(cu.Gia), mon.Gia == null ? null : Tien(mon.Gia));
            So("Giá vốn", Tien(cu.GiaVon), mon.GiaVon == null ? null : Tien(mon.GiaVon));
            So("Thay đổi theo thời giá", Bool(cu.ThayDoiTheoThoiGia)!, Bool(mon.ThoiGia));
            So("Điều chỉnh giá tự do", Bool(cu.DieuChinhGiaTuDo)!, Bool(mon.GiaTuDo));
            So("Mô tả", cu.MoTa ?? "", mon.MoTa);
            So("Nhóm thực đơn", cu.Nhom, mon.Nhom == null ? null : mon.Nhom + (mon.NhomMoi ? " (nhóm mới)" : ""));
            So("Thứ tự món", cu.ThuTuHienThi.ToString(), mon.ThuTu?.ToString());
            So("Chế biến tại", cu.KhuCheBien, mon.KhuCheBien);
            So("Không hiển thị trên thực đơn", Bool(cu.KhongHienThiTrenThucDon)!, Bool(mon.AnThucDon));
            So("Là món đặc trưng", Bool(cu.LaMonDacTrung)!, Bool(mon.DacTrung));
            if (cu.LoaiMon == "Combo" || mon.LoaiMon == "Combo") So("Hình thức combo", cu.LoaiCombo ?? "", mon.LoaiCombo);
            // Danh sách chi tiết theo chế độ (GopDanhSachUtil): Cập nhật = gộp (thêm / sửa, giữ dòng cũ không có trong tệp);
            // Ghi đè = riêng Định lượng NVL thay toàn bộ. Tệp không ghi danh sách nào (null) thì giữ nguyên. Không khác gì thì không ghi lại.
            bool KhacDs(string truong, IEnumerable<(string, string)> cuDs, IEnumerable<(string, string)>? moiDs, bool thay = false)
            {
                if (moiDs == null) return false;
                var c = cuDs.ToList(); var m = moiDs.ToList();
                var ss = GopDanhSachUtil.SoSanhDs(c, m, thay);
                if (!ss.CoDoi) return false;
                mon.ThayDoi.Add(new(truong, c.Count + " dòng", GopDanhSachUtil.MoTa(ss, c.Count, m.Count)));
                if (ss.Thay && ss.Bo > 0)
                    mon.MatDinhLuong = true;
                if (ss.Thay && ss.Bo > 0)
                    kh.CanhBao.Add(new(mon.SoDong, $"\"{mon.Ten ?? cu.Ten}\": Ghi đè sẽ bỏ {ss.Bo} {char.ToLowerInvariant(truong[0]) + truong[1..]} đang có nhưng không có trong tệp."));
                return true;
            }
            var ghiDe = cheDo == GopDanhSachUtil.GhiDe;
            if (!KhacDs("Định lượng NVL", dlCu[cu.Id].Select(x => (x.NguyenVatLieuId.ToString(), ChuSo(x.SoLuong))), mon.DinhLuong?.Select(x => (x.NvlId.ToString(), ChuSo(x.SoLuong))), ghiDe)) mon.DinhLuong = null;
            if (!KhacDs("Sở thích phục vụ", stCu[cu.Id].Select(x => (x.Ten.Trim(), ChuSo(x.GiaDieuChinh))), mon.SoThich?.Select(x => (x.Ten.Trim(), ChuSo(x.Gia))))) mon.SoThich = null;
            if (!KhacDs("Thành phần combo", tpCu[cu.Id].Select(x => (x.MonThanhPhanId.ToString(), x.SoLuong.ToString())), mon.ThanhPhan?.Select(x => (x.MonId?.ToString() ?? "moi-" + x.MaFile, x.SoLuong.ToString())))) mon.ThanhPhan = null;
            if (!KhacDs("Đơn vị chuyển đổi", cdCu[cu.Id].Select(x => (x.DonVi.Trim(), ChuSo(x.TyLeQuyDoi))), mon.ChuyenDoi?.Select(x => (x.DonVi.Trim(), ChuSo(x.TyLe))))) mon.ChuyenDoi = null;
            if (!KhacDs("Giá theo khung giờ", kgCu[cu.Id].Select(x => (x.TenKhungGio.Trim(), $"{x.TuGio:HHmm}:{x.DenGio:HHmm}:{ChuSo(x.GiaBan)}")), mon.KhungGio?.Select(x => (x.Ten.Trim(), $"{x.Tu:HHmm}:{x.Den:HHmm}:{ChuSo(x.Gia)}")))) mon.KhungGio = null;
            if (!cu.DangBan) mon.ThayDoi.Insert(0, new("Trạng thái", "Đã xóa khỏi danh mục bán", "Kinh doanh lại"));
            if (mon.ThayDoi.Count == 0) kh.KhongDoi.Add(new DongKhongDoi(mon.SoDong, mon.Ma, cu.Ten));
            else kh.CapNhat.Add(new DongCapNhat(mon.SoDong, mon.Ma, mon.Ten ?? cu.Ten, mon.ThayDoi, mon.MatDinhLuong));
        }
        kh.Loi.Sort((a, b) => a.SoDong.CompareTo(b.SoDong));
        kh.CanhBao.Sort((a, b) => a.SoDong.CompareTo(b.SoDong));
        DungBang(kh, doc, monTrongFile.Values);
        return kh;
    }

    // Tên cột trong thông báo lỗi/thay đổi → mã cột để tô đúng ô trên bảng kéo ngang.
    private static readonly Dictionary<string, string> CotGhep = new()
    {
        ["Định lượng · Số lượng"] = "DL_SL", ["Sở thích · Giá thu thêm"] = "ST_GIA", ["Combo · Số lượng"] = "CB_SL",
        ["Khung giờ"] = "KG_TU", ["Định lượng NVL"] = "DL_MA", ["Thành phần combo"] = "CB_MA", ["Sở thích phục vụ"] = "ST_TEN",
        ["Đơn vị chuyển đổi"] = "CD_DVT", ["Giá theo khung giờ"] = "KG_TEN",
    };

    private static readonly HashSet<string> DsCon = new() { "Định lượng NVL", "Thành phần combo", "Sở thích phục vụ", "Đơn vị chuyển đổi", "Giá theo khung giờ" };

    private static string? MaCot(string ten, bool laLoi)
    {
        if (laLoi && ten == "Giá theo khung giờ") return "KG_GIA";
        if (CotGhep.TryGetValue(ten, out var ma)) return ma;
        return MauThucDonUtil.CacCot.FirstOrDefault(x => x.TieuDe == ten)?.Ma;
    }

    private static void DungBang(KeHoachNhap kh, MauThucDonUtil.KetQuaDoc doc, IEnumerable<MonNhap> dsMon)
    {
        var cotSo = new HashSet<string> { "GIA", "GIAVON", "THUTU", "DL_SL", "ST_GIA", "CB_SL", "CD_TYLE", "KG_GIA" };
        foreach (var c in MauThucDonUtil.CacCot.Where(x => x.Ma != "MA" && doc.CotCo.Contains(x.Ma)))
            kh.Cot.Add(new CotHien(c.Ma, c.TieuDe, cotSo.Contains(c.Ma)));

        var monTheoDong = new Dictionary<int, MonNhap>();
        foreach (var m in dsMon) foreach (var d in m.CacDong) monTheoDong[d] = m;
        var loiTheoDong = kh.Loi.ToLookup(x => x.SoDong);
        var canhBaoTheoDong = kh.CanhBao.ToLookup(x => x.SoDong);
        foreach (var dong in doc.Dong)
        {
            monTheoDong.TryGetValue(dong.SoDong, out var mon);
            var trangThai = mon == null || mon.CoLoi || kh.DongLoiRieng.Contains(dong.SoDong) ? "loi"
                : mon.Cu == null ? "moi" : mon.ThayDoi.Count > 0 ? "capNhat" : "khongDoi";
            var laChiTiet = mon != null && mon.SoDong != dong.SoDong;
            var gt = new Dictionary<string, string>();
            foreach (var (ma, o) in dong.GiaTri)
            {
                if (ma == "MA") continue;
                gt[ma] = cotSo.Contains(ma) && MauThucDonUtil.DocSo(o, out var so) ? so.ToString("#,##0.######", Vi) : o.Chu;
            }
            var doi = new Dictionary<string, string>();
            if (!laChiTiet && mon != null && trangThai == "capNhat")
                foreach (var t in mon.ThayDoi) { var ma = MaCot(t.Truong, false); if (ma != null) doi[ma] = $"{t.Cu} → {t.Moi}"; }
            var loi = new Dictionary<string, string>();
            var ghiChu = new List<string>();
            foreach (var l in loiTheoDong[dong.SoDong])
            {
                var ma = MaCot(l.Cot, true) ?? "";
                if (ma.Length > 0) loi[ma] = loi.TryGetValue(ma, out var cu) ? cu + " " + l.NoiDung : l.NoiDung;
                ghiChu.Add(l.NoiDung);
            }
            if (trangThai == "loi" && ghiChu.Count == 0 && mon != null)
                ghiChu.Add($"Món {mon.Ma} có lỗi ở dòng {string.Join(", ", kh.Loi.Where(x => mon.CacDong.Contains(x.SoDong) || x.SoDong == mon.SoDong).Select(x => x.SoDong).Distinct())} nên không được nhập.");
            // Cột không có trên bảng và danh sách con (định lượng, sở thích...) ghi rõ ở cột ghi chú: "Định lượng NVL: thêm 2, sửa 1, giữ 3".
            // Để riêng (MoTaDoi) để bộ lọc "Có cảnh báo" chỉ đếm cảnh báo thật.
            var moTaDoi = new List<string>();
            if (!laChiTiet && mon != null && trangThai == "capNhat")
                moTaDoi.AddRange(mon.ThayDoi.Where(t => MaCot(t.Truong, false) == null || DsCon.Contains(t.Truong))
                    .Select(t => DsCon.Contains(t.Truong) ? $"{t.Truong}: {t.Moi}" : $"{t.Truong}: {t.Cu} → {t.Moi}"));
            ghiChu.AddRange(canhBaoTheoDong[dong.SoDong].Select(x => x.NoiDung));
            kh.Dong.Add(new DongHien(dong.SoDong, mon?.Ma ?? (dong.GiaTri.TryGetValue("MA", out var oMa) ? oMa.Chu : ""), laChiTiet, trangThai, gt, doi, loi, ghiChu,
                trangThai == "capNhat" && mon!.MatDinhLuong, moTaDoi));
        }
        kh.SoMonLoi = dsMon.Count(x => x.CoLoi) + kh.DongLoiRieng.Count;
        kh.SoMonHopLe = kh.Moi.Count + kh.CapNhat.Count + kh.KhongDoi.Count;
    }

    // Các dòng nhập không thành công, ghi lại đúng mẫu kèm cột "Nguyên nhân" để người dùng sửa rồi nhập lại.
    public static List<MauThucDonUtil.DongGhi> TaoDongLoi(KeHoachNhap kh, MauThucDonUtil.KetQuaDoc doc)
    {
        var dongLoi = kh.Dong.Where(x => x.TrangThai == "loi").ToDictionary(x => x.SoDong);
        var ketQua = new List<MauThucDonUtil.DongGhi>();
        foreach (var dong in doc.Dong.Where(x => dongLoi.ContainsKey(x.SoDong)))
        {
            var d = new MauThucDonUtil.DongGhi();
            foreach (var (ma, o) in dong.GiaTri)
                d[ma] = o.So is double so && !o.LaNgay ? (decimal)so
                    : o.LaNgay && o.So is double gio && gio < 1 && MauThucDonUtil.DocGio(o, out var g) ? g : o.Chu;
            d["NGUYENNHAN"] = $"Dòng {dong.SoDong}: " + string.Join(" ", dongLoi[dong.SoDong].GhiChu);
            ketQua.Add(d);
        }
        return ketQua;
    }

    private static void KiemTraChiTiet(MonNhap mon, KeHoachNhap kh, string loai, string? doUong, List<NguyenVatLieu> dsNvl,
        List<MonAn> dsMon, Dictionary<string, MonNhap> monTrongFile, Action<string, string, int?> L)
    {
        var tenMon = mon.Ten ?? mon.Cu?.Ten ?? mon.Ma;
        List<(int SoDong, Dictionary<string, OExcel> GiaTri)> Ds(string nhom) => mon.ChiTiet.GetValueOrDefault(nhom) ?? [];
        static string? C(Dictionary<string, OExcel> g, string ma) => g.TryGetValue(ma, out var o) ? KiemTraUtil.ChuanHoa(o.Chu, 500) : null;

        // Định lượng nguyên vật liệu.
        var dsDl = Ds(MauThucDonUtil.NhomDinhLuong).Where(x => x.GiaTri.ContainsKey("DL_MA") || x.GiaTri.ContainsKey("DL_TEN") || x.GiaTri.ContainsKey("DL_SL")).ToList();
        if (dsDl.Count > 0)
        {
            if (!(loai == "Món ăn" || (loai == "Đồ uống" && doUong == "Pha chế")))
                kh.CanhBao.Add(new(dsDl[0].SoDong, $"\"{tenMon}\": loại món này không có định lượng nguyên vật liệu, bỏ qua {dsDl.Count} dòng định lượng."));
            else
            {
                mon.DinhLuong = new();
                foreach (var (soDong, g) in dsDl)
                {
                    var ma = C(g, "DL_MA"); var ten = C(g, "DL_TEN");
                    if (ma != null && ma.Contains(" - ")) ma = ma.Split(" - ")[0].Trim();
                    var nvl = (ma == null ? null : dsNvl.FirstOrDefault(x => string.Equals(x.Ma, ma, StringComparison.OrdinalIgnoreCase)))
                              ?? (ten == null ? null : dsNvl.FirstOrDefault(x => MauThucDonUtil.ChuanHoaTen(x.Ten) == MauThucDonUtil.ChuanHoaTen(ten)));
                    if (!MauThucDonUtil.DocSo(g.GetValueOrDefault("DL_SL"), out var sl) || sl <= 0)
                    { L("Định lượng · Số lượng", $"Số lượng nguyên vật liệu \"{ma ?? ten}\" phải là số lớn hơn 0.", soDong); continue; }
                    if (nvl == null)
                    { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": không tìm thấy nguyên vật liệu \"{ma ?? ten}\" trong danh mục, bỏ qua dòng định lượng này.")); continue; }
                    if (mon.DinhLuong.Any(x => x.NvlId == nvl.Id))
                    { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": nguyên vật liệu \"{nvl.Ma}\" ghi hai lần, chỉ lấy dòng đầu.")); continue; }
                    mon.DinhLuong.Add((nvl.Id, Math.Round(sl, 6)));
                }
            }
        }

        // Sở thích phục vụ.
        var dsSt = Ds(MauThucDonUtil.NhomSoThich);
        if (dsSt.Count > 0)
        {
            mon.SoThich = new();
            foreach (var (soDong, g) in dsSt)
            {
                var ten = C(g, "ST_TEN");
                if (ten == null) { L("Sở thích phục vụ", "Có giá thu thêm nhưng thiếu tên sở thích.", soDong); continue; }
                if (ten.Length > 120) { L("Sở thích phục vụ", "Tên sở thích tối đa 120 ký tự.", soDong); continue; }
                decimal gia = 0;
                if (g.TryGetValue("ST_GIA", out var oGia) && (!MauThucDonUtil.DocSo(oGia, out gia) || gia < 0))
                { L("Sở thích · Giá thu thêm", $"\"{oGia.Chu}\" phải là số không âm.", soDong); continue; }
                if (mon.SoThich.Any(x => string.Equals(x.Ten, ten, StringComparison.OrdinalIgnoreCase)))
                { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": sở thích \"{ten}\" ghi hai lần, chỉ lấy dòng đầu.")); continue; }
                mon.SoThich.Add((ten, gia));
            }
        }

        // Thành phần combo.
        var dsCb = Ds(MauThucDonUtil.NhomCombo).Where(x => x.GiaTri.ContainsKey("CB_MA") || x.GiaTri.ContainsKey("CB_TEN")).ToList();
        if (dsCb.Count > 0)
        {
            if (loai != "Combo") kh.CanhBao.Add(new(dsCb[0].SoDong, $"\"{tenMon}\" không phải Combo, bỏ qua {dsCb.Count} dòng thành phần combo."));
            else
            {
                mon.ThanhPhan = new();
                foreach (var (soDong, g) in dsCb)
                {
                    var ma = C(g, "CB_MA"); var ten = C(g, "CB_TEN");
                    var soLuong = 1m;
                    if (g.TryGetValue("CB_SL", out var oSl) && (!MauThucDonUtil.DocSo(oSl, out soLuong) || soLuong < 1 || soLuong != Math.Floor(soLuong) || soLuong > 1000))
                    { L("Combo · Số lượng", $"\"{oSl.Chu}\" phải là số nguyên từ 1.", soDong); continue; }
                    (string? MaFile, int? MonId) tp = (null, null);
                    if (ma != null && monTrongFile.TryGetValue(ma, out var mf) && !mf.ChiChiTiet && mf.LoaiDuKien != "Combo") tp = (mf.Ma, mf.Cu?.Id);
                    var monDb = tp.MaFile == null ? dsMon.FirstOrDefault(x => x.DangBan && x.LoaiMon != "Combo" &&
                        ((ma != null && string.Equals(MaHienThi(x), ma, StringComparison.OrdinalIgnoreCase)) ||
                         (ma == null && ten != null && MauThucDonUtil.ChuanHoaTen(x.Ten) == MauThucDonUtil.ChuanHoaTen(ten)))) : null;
                    if (monDb != null) tp = (null, monDb.Id);
                    if (tp.MaFile == null && tp.MonId == null)
                    { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": không tìm thấy món thành phần \"{ma ?? ten}\" (phải là món ăn/đồ uống đang kinh doanh), bỏ qua dòng này.")); continue; }
                    if (string.Equals(tp.MaFile, mon.Ma, StringComparison.OrdinalIgnoreCase) || (tp.MonId != null && tp.MonId == mon.Cu?.Id)) continue;
                    if (mon.ThanhPhan.Any(x => (x.MaFile != null && x.MaFile == tp.MaFile) || (x.MonId != null && x.MonId == tp.MonId)))
                    { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": món thành phần \"{ma ?? ten}\" ghi hai lần, chỉ lấy dòng đầu.")); continue; }
                    mon.ThanhPhan.Add((tp.MaFile, tp.MonId, (int)soLuong));
                }
            }
        }

        // Đơn vị chuyển đổi.
        var dsCd = Ds(MauThucDonUtil.NhomChuyenDoi);
        if (dsCd.Count > 0)
        {
            mon.ChuyenDoi = new();
            foreach (var (soDong, g) in dsCd)
            {
                var dv = C(g, "CD_DVT");
                if (dv == null) { L("Đơn vị chuyển đổi", "Thiếu tên đơn vị chuyển đổi.", soDong); continue; }
                if (dv.Length > 30) { L("Đơn vị chuyển đổi", "Tên đơn vị tối đa 30 ký tự.", soDong); continue; }
                if (!MauThucDonUtil.DocSo(g.GetValueOrDefault("CD_TYLE"), out var tyLe) || tyLe <= 0)
                { L("Tỷ lệ chuyển đổi", $"Tỷ lệ của đơn vị \"{dv}\" phải là số lớn hơn 0.", soDong); continue; }
                if (mon.ChuyenDoi.Any(x => string.Equals(x.DonVi, dv, StringComparison.OrdinalIgnoreCase)))
                { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": đơn vị \"{dv}\" ghi hai lần, chỉ lấy dòng đầu.")); continue; }
                mon.ChuyenDoi.Add((dv, Math.Round(tyLe, 6)));
            }
        }

        // Giá theo khung giờ: chỉ lưu khi món "Thay đổi theo thời giá".
        var dsKg = Ds(MauThucDonUtil.NhomKhungGio);
        if (dsKg.Count > 0)
        {
            var thoiGia = mon.ThoiGia ?? mon.Cu?.ThayDoiTheoThoiGia;
            if (mon.ThoiGia == false)
            { kh.CanhBao.Add(new(dsKg[0].SoDong, $"\"{tenMon}\" ghi Thay đổi theo thời giá = Không, bỏ qua {dsKg.Count} dòng giá theo khung giờ.")); return; }
            if (thoiGia != true)
            {
                mon.ThoiGia = true;
                kh.CanhBao.Add(new(dsKg[0].SoDong, $"\"{tenMon}\" có giá theo khung giờ nên hệ thống tự bật \"Thay đổi theo thời giá\"."));
            }
            mon.KhungGio = new();
            foreach (var (soDong, g) in dsKg)
            {
                var ten = C(g, "KG_TEN") ?? "Khung giờ " + (mon.KhungGio.Count + 1);
                if (ten.Length > 80) { L("Tên khung giờ", "Tên khung giờ tối đa 80 ký tự.", soDong); continue; }
                if (!MauThucDonUtil.DocGio(g.GetValueOrDefault("KG_TU"), out var tu) || !MauThucDonUtil.DocGio(g.GetValueOrDefault("KG_DEN"), out var den))
                { L("Khung giờ", $"Khung \"{ten}\": Từ giờ / Đến giờ phải ghi dạng 14:00.", soDong); continue; }
                if (tu >= den) { L("Khung giờ", $"Khung \"{ten}\": Từ giờ phải nhỏ hơn Đến giờ.", soDong); continue; }
                if (!MauThucDonUtil.DocSo(g.GetValueOrDefault("KG_GIA"), out var gia) || gia < 0)
                { L("Giá theo khung giờ", $"Khung \"{ten}\": giá phải là số không âm.", soDong); continue; }
                if (mon.KhungGio.Any(x => string.Equals(x.Ten, ten, StringComparison.OrdinalIgnoreCase)))
                { kh.CanhBao.Add(new(soDong, $"\"{tenMon}\": khung giờ \"{ten}\" ghi hai lần, chỉ lấy dòng đầu.")); continue; }
                mon.KhungGio.Add((ten, tu, den, gia));
            }
        }
    }

    public static string MaHienThi(MonAn m) => string.IsNullOrWhiteSpace(m.MaMon) ? $"MON{m.Id:000}" : m.MaMon.Trim();

    // Loại theo cách gọi của CUKCUK → loại của hệ thống. CanChon = hệ thống chưa có loại này, cần người dùng chọn loại thay thế.
    public static (string LoaiMon, string? LoaiDoUong, bool BanThanhPham, bool CanChon, string GoiY)? PhanLoai(string goc, string? doUong)
    {
        var s = MauThucDonUtil.ChuanHoaTen(goc);
        var du = MauThucDonUtil.ChuanHoaTen(doUong);
        return s switch
        {
            "mon an" or "mon" => ("Món ăn", null, false, false, ""),
            "mon an ban thanh pham" => ("Món ăn", null, true, false, ""),
            "do uong pha che" => ("Đồ uống", "Pha chế", false, false, ""),
            "do uong dong chai" => ("Đồ uống", "Đóng chai", false, false, ""),
            "do uong ban thanh pham" => ("Đồ uống", "Pha chế", true, false, ""),
            "combo" => ("Combo", null, false, false, ""),
            "mat hang khac" or "khac" or "hang khac" => ("Khác", null, false, false, ""),
            "do uong" when du == "pha che" => ("Đồ uống", "Pha chế", false, false, ""),
            "do uong" when du == "dong chai" => ("Đồ uống", "Đóng chai", false, false, ""),
            "do uong" or "nuoc" or "thuc uong" => ("Đồ uống", "Pha chế", false, true, "Đồ uống pha chế"),
            "mon an theo nguyen vat lieu" or "mon an theo nhom" or "do an" or "thuc an" => ("Món ăn", null, false, true, "Món ăn"),
            "do uong theo nhom" => ("Đồ uống", "Pha chế", false, true, "Đồ uống pha chế"),
            "set mac dinh" or "set" => ("Combo", null, false, true, "Combo"),
            _ => null
        };
    }

    public static string TenLoai(string? loaiMon, string? loaiDoUong, bool banThanhPham) => loaiMon switch
    {
        "Món ăn" => banThanhPham ? "Món ăn bán thành phẩm" : "Món ăn",
        "Đồ uống" => banThanhPham ? "Đồ uống bán thành phẩm" : loaiDoUong == "Đóng chai" ? "Đồ uống đóng chai" : "Đồ uống pha chế",
        "Combo" => "Combo",
        "Khác" => "Mặt hàng khác",
        _ => loaiMon ?? ""
    };

    // Gợi ý nhóm: trùng khi bỏ dấu/hoa thường → gộp; gần giống (sai 1-2 ký tự) → gộp; còn lại → tạo nhóm mới ("").
    private static (string GoiY, string LyDo) GoiYNhom(string ten, List<string> dsNhom)
    {
        var a = MauThucDonUtil.ChuanHoaTen(ten);
        var trung = dsNhom.FirstOrDefault(x => MauThucDonUtil.ChuanHoaTen(x) == a);
        if (trung != null) return (trung, $"Giống nhóm \"{trung}\" (chỉ khác dấu hoặc hoa/thường).");
        var gan = dsNhom.Select(x => (Ten: x, KhoangCach: KhoangCach(a, MauThucDonUtil.ChuanHoaTen(x))))
            .Where(x => a.Length >= 4 && x.KhoangCach <= (a.Length >= 8 ? 2 : 1)).OrderBy(x => x.KhoangCach).FirstOrDefault();
        if (gan.Ten != null) return (gan.Ten, $"Gần giống nhóm \"{gan.Ten}\" (có thể gõ nhầm).");
        return ("", "Chưa có trong Danh mục › Nhóm món.");
    }

    private static int KhoangCach(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    // ---------- Bước 2: lưu ----------
    public sealed record KetQuaLuu(bool ThanhCong, string ThongBao, KeHoachNhap? KeHoach,
        int SoMoi = 0, int SoCapNhat = 0, int SoBoQua = 0, int SoLoi = 0, int SoNhomMoi = 0);

    public static async Task<KetQuaLuu> LuuAsync(NhaHangDbContext db, MauThucDonUtil.KetQuaDoc doc, LuaChonNhap chon, int? nhanVienId)
    {
        var kh = await LapKeHoachAsync(db, doc, chon);
        // Nhập một phần (như CUKCUK): chỉ lưu món hợp lệ; món lỗi bỏ qua cùng toàn bộ dòng chi tiết của nó.
        var cheDo = GopDanhSachUtil.ChuanHoa(chon.CheDo);
        // Bỏ qua: không đổi món đã có, chỉ thêm món mới (máy chủ tự bỏ danh sách cập nhật gửi lên).
        var capNhat = new HashSet<string>(cheDo == GopDanhSachUtil.BoQua ? [] : chon.CapNhat, StringComparer.OrdinalIgnoreCase);
        var dsLuu = kh.Mon.Where(x => !x.CoLoi && (x.Cu == null || (x.ThayDoi.Count > 0 && capNhat.Contains(x.Ma)))).ToList();
        if (dsLuu.Count == 0) return new(false, "Không có món hợp lệ nào để nhập (không có món mới, hoặc chưa chọn cập nhật món đã có).", kh);

        await using var giaoDich = await db.Database.BeginTransactionAsync();
        // Nhóm mới: cấp mã NHOMxxx và xếp cuối danh sách.
        var nhomMoi = dsLuu.Where(x => x.NhomMoi && x.Nhom != null).Select(x => x.Nhom!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (nhomMoi.Count > 0)
        {
            var dsMa = await db.NhomMons.Select(x => x.MaNhom).ToListAsync();
            var thuTu = (await db.NhomMons.MaxAsync(x => (int?)x.ThuTu) ?? 0) + 1;
            foreach (var ten in nhomMoi)
            {
                var ma = NhomMonUtil.MaTiepTheo(dsMa); dsMa.Add(ma);
                db.NhomMons.Add(new NhomMon { MaNhom = ma, TenNhom = KiemTraUtil.ChuanHoa(ten, 60), ThuTu = thuTu++, GhiChu = "Tạo khi nhập khẩu thực đơn từ Excel." });
            }
        }

        var theoMa = new Dictionary<string, MonAn>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in dsLuu)
        {
            var mon = m.Cu == null ? new MonAn() : await db.MonAns.FirstAsync(x => x.Id == m.Cu.Id);
            // Món cũ chưa lưu mã thì ghi luôn mã đang hiển thị để lần nhập sau khớp chính xác.
            if (m.Cu == null || string.IsNullOrWhiteSpace(mon.MaMon)) mon.MaMon = KiemTraUtil.ChuanHoa(m.Ma, 50);
            if (m.LoaiMon != null)
            {
                mon.LoaiMon = m.LoaiMon;
                mon.LoaiDoUong = m.LoaiMon == "Đồ uống" ? m.LoaiDoUong : null;
                mon.LaBanThanhPham = m.BanThanhPham ?? false;
            }
            if (mon.LoaiMon == "Combo") mon.LoaiCombo = m.LoaiCombo ?? mon.LoaiCombo ?? "Cố định"; else mon.LoaiCombo = null;
            if (m.Ten != null) mon.Ten = KiemTraUtil.ChuanHoa(m.Ten, 120);
            if (m.TenKhac != null) mon.TenNgonNguKhac = KiemTraUtil.ChuanHoa(m.TenKhac, 120);
            if (m.MaVach != null) mon.MaVach = KiemTraUtil.ChuanHoa(m.MaVach, 50);
            if (m.DonVi != null) mon.DonVi = KiemTraUtil.ChuanHoa(m.DonVi, 30);
            if (m.Gia != null) mon.Gia = m.Gia.Value;
            if (m.GiaVon != null) mon.GiaVon = m.GiaVon.Value;
            if (m.ThoiGia != null) mon.ThayDoiTheoThoiGia = m.ThoiGia.Value;
            if (m.GiaTuDo != null) mon.DieuChinhGiaTuDo = m.GiaTuDo.Value;
            if (m.MoTa != null) mon.MoTa = m.MoTa.Length > 1000 ? m.MoTa[..1000] : m.MoTa;
            if (m.Nhom != null) mon.Nhom = KiemTraUtil.ChuanHoa(m.Nhom, 60);
            if (m.ThuTu != null) mon.ThuTuHienThi = m.ThuTu.Value;
            if (m.KhuCheBien != null) mon.KhuCheBien = m.KhuCheBien;
            if (m.AnThucDon != null) mon.KhongHienThiTrenThucDon = m.AnThucDon.Value;
            if (m.DacTrung != null) mon.LaMonDacTrung = m.DacTrung.Value;
            mon.DangBan = true;
            if (m.Cu == null) db.MonAns.Add(mon);
            theoMa[m.Ma] = mon;
        }
        await db.SaveChangesAsync();
        // Giống popup Thêm/Sửa món: Đồ uống đóng chai / Mặt hàng khác giữ mã in trên bao bì; món khác (hoặc chưa có mã) dùng mã EAN-13 tự sinh.
        foreach (var m in dsLuu)
        {
            var monLuu = theoMa[m.Ma];
            monLuu.MaVach = QuanLyNhaHangMVC.Util.BanHang.MaMonUtil.GiuHoacBo(monLuu)
                ?? await QuanLyNhaHangMVC.Util.BanHang.MaMonUtil.TaoChoMonAsync(db, monLuu.Id);
        }
        // Thứ tự món trong nhóm không trùng: món có ghi "Thứ tự món" trong file giữ đúng số đó, món đang giữ số đó lùi 1.
        var monCoThuTu = dsLuu.Where(x => x.ThuTu != null).Select(x => theoMa[x.Ma]).ToList();
        foreach (var nhomMon in dsLuu.Select(x => theoMa[x.Ma].Nhom).Distinct().ToList())
            await ThuTuUtil.GiaiTrungMonAsync(db, nhomMon, monCoThuTu);

        foreach (var m in dsLuu)
        {
            var id = theoMa[m.Ma].Id;
            // Danh sách chi tiết: gộp (Cập nhật) hoặc thay toàn bộ Định lượng NVL (Ghi đè) - GopDanhSachUtil. Món mới: danh sách cũ rỗng.
            if (m.DinhLuong != null)
                GopDanhSachUtil.Gop(await db.DinhLuongMons.Where(x => x.MonAnId == id).ToListAsync(), m.DinhLuong,
                    x => x.NguyenVatLieuId.ToString(), x => x.NvlId.ToString(), (e, x) => e.SoLuong = x.SoLuong,
                    x => new DinhLuongMon { MonAnId = id, NguyenVatLieuId = x.NvlId, SoLuong = x.SoLuong },
                    e => db.DinhLuongMons.Add(e), e => db.DinhLuongMons.Remove(e), cheDo == GopDanhSachUtil.GhiDe);
            if (m.SoThich != null)
                GopDanhSachUtil.Gop(await db.SoThichPhucVuMons.Where(x => x.MonAnId == id).ToListAsync(), m.SoThich,
                    x => x.Ten.Trim(), x => x.Ten.Trim(), (e, x) => { e.Ten = x.Ten; e.GiaDieuChinh = x.Gia; },
                    x => new SoThichPhucVuMon { MonAnId = id, Ten = x.Ten, GiaDieuChinh = x.Gia },
                    e => db.SoThichPhucVuMons.Add(e), e => db.SoThichPhucVuMons.Remove(e), false);
            if (m.ChuyenDoi != null)
                GopDanhSachUtil.Gop(await db.DonViChuyenDoiMons.Where(x => x.MonAnId == id).ToListAsync(), m.ChuyenDoi,
                    x => x.DonVi.Trim(), x => x.DonVi.Trim(), (e, x) => { e.DonVi = x.DonVi; e.TyLeQuyDoi = x.TyLe; },
                    x => new DonViChuyenDoiMon { MonAnId = id, DonVi = x.DonVi, TyLeQuyDoi = x.TyLe },
                    e => db.DonViChuyenDoiMons.Add(e), e => db.DonViChuyenDoiMons.Remove(e), false);
            if (m.KhungGio != null)
                GopDanhSachUtil.Gop(await db.GiaTheoKhungGios.Where(x => x.MonAnId == id).ToListAsync(), m.KhungGio,
                    x => x.TenKhungGio.Trim(), x => x.Ten.Trim(), (e, x) => { e.TenKhungGio = x.Ten; e.TuGio = x.Tu; e.DenGio = x.Den; e.GiaBan = x.Gia; },
                    x => new GiaTheoKhungGio { MonAnId = id, TenKhungGio = x.Ten, TuGio = x.Tu, DenGio = x.Den, GiaBan = x.Gia },
                    e => db.GiaTheoKhungGios.Add(e), e => db.GiaTheoKhungGios.Remove(e), false);
            // Món đổi sang loại khác Combo thì bỏ danh sách thành phần cũ, giống khi lưu ở popup món.
            if (m.Cu?.LoaiMon == "Combo" && theoMa[m.Ma].LoaiMon != "Combo")
                db.ThanhPhanCombos.RemoveRange(await db.ThanhPhanCombos.Where(x => x.ComboId == id).ToListAsync());
            if (m.ThanhPhan != null && theoMa[m.Ma].LoaiMon == "Combo")
            {
                var tuyChon = theoMa[m.Ma].LoaiCombo == "Tùy chọn";
                var dsTp = m.ThanhPhan.Select(x => (Id: x.MaFile != null && theoMa.TryGetValue(x.MaFile, out var mf) ? mf.Id : x.MonId, x.SoLuong))
                    .Where(x => x.Id != null && x.Id != id).Select(x => (Id: x.Id!.Value, x.SoLuong)).ToList();
                GopDanhSachUtil.Gop(await db.ThanhPhanCombos.Where(x => x.ComboId == id).ToListAsync(), dsTp,
                    x => x.MonThanhPhanId.ToString(), x => x.Id.ToString(), (e, x) => { e.SoLuong = x.SoLuong; e.ChoTuyChon = tuyChon; },
                    x => new ThanhPhanCombo { ComboId = id, MonThanhPhanId = x.Id, SoLuong = x.SoLuong, ChoTuyChon = tuyChon },
                    e => db.ThanhPhanCombos.Add(e), e => db.ThanhPhanCombos.Remove(e), false);
            }
        }

        var soMoi = dsLuu.Count(x => x.Cu == null);
        var soCapNhat = dsLuu.Count - soMoi;
        KhoUtil.GhiNhatKy(db, nhanVienId, "ThucDon", $"Nhập khẩu Excel ({GopDanhSachUtil.TenCheDo(cheDo)} khi trùng): thêm {soMoi} món, "
            + (cheDo == GopDanhSachUtil.GhiDe ? "ghi đè" : "cập nhật") + $" {soCapNhat} món" + (nhomMoi.Count > 0 ? $", tạo {nhomMoi.Count} nhóm mới" : "") + ".");
        // Lưu giá trị cũ của từng món được cập nhật để tra lại khi cần.
        foreach (var m in dsLuu.Where(x => x.Cu != null))
            KhoUtil.GhiNhatKy(db, nhanVienId, "ThucDon", $"Nhập khẩu cập nhật {m.Ma}: " + string.Join("; ", m.ThayDoi.Select(x => $"{x.Truong} {x.Cu} → {x.Moi}")));
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        var soBoQua = kh.SoMonHopLe - dsLuu.Count;
        var thongBao = $"Đã nhập khẩu thực đơn ({GopDanhSachUtil.TenCheDo(cheDo)} khi trùng): thêm {soMoi} món, " + (cheDo == GopDanhSachUtil.GhiDe ? "ghi đè" : "cập nhật") + $" {soCapNhat} món" + (nhomMoi.Count > 0 ? $", tạo {nhomMoi.Count} nhóm mới" : "")
            + (kh.SoMonLoi > 0 ? $"; {kh.SoMonLoi} dòng/món không hợp lệ không được nhập" : "") + ".";
        return new(true, thongBao, kh, soMoi, soCapNhat, soBoQua, kh.SoMonLoi, nhomMoi.Count);
    }

    // ---------- Xuất thực đơn hiện tại theo đúng mẫu (để sửa rồi nhập lại) ----------
    public static async Task<List<MauThucDonUtil.DongGhi>> TaoDongXuatAsync(NhaHangDbContext db)
    {
        var dsMon = await db.MonAns.AsNoTracking().Where(x => x.DangBan).OrderBy(x => x.Nhom).ThenBy(x => x.ThuTuHienThi).ThenBy(x => x.Ten).ToListAsync();
        var maTheoId = dsMon.ToDictionary(x => x.Id, MaHienThi);
        var tenTheoId = dsMon.ToDictionary(x => x.Id, x => x.Ten);
        var dinhLuong = (await db.DinhLuongMons.AsNoTracking().Include(x => x.NguyenVatLieu).ToListAsync()).ToLookup(x => x.MonAnId);
        var soThich = (await db.SoThichPhucVuMons.AsNoTracking().ToListAsync()).ToLookup(x => x.MonAnId);
        var thanhPhan = (await db.ThanhPhanCombos.AsNoTracking().ToListAsync()).ToLookup(x => x.ComboId);
        var chuyenDoi = (await db.DonViChuyenDoiMons.AsNoTracking().ToListAsync()).ToLookup(x => x.MonAnId);
        var khungGio = (await db.GiaTheoKhungGios.AsNoTracking().ToListAsync()).ToLookup(x => x.MonAnId);
        string Co(bool b) => b ? "Có" : "Không";
        var ketQua = new List<MauThucDonUtil.DongGhi>();
        foreach (var m in dsMon)
        {
            var dau = new MauThucDonUtil.DongGhi
            {
                ["LOAI"] = TenLoai(m.LoaiMon, m.LoaiDoUong, m.LaBanThanhPham), ["MA"] = MaHienThi(m), ["MAVACH"] = m.MaVach,
                ["TEN"] = m.Ten, ["TENKHAC"] = m.TenNgonNguKhac, ["DVT"] = m.DonVi, ["GIA"] = m.Gia, ["GIAVON"] = m.GiaVon == 0 ? null : m.GiaVon,
                ["THOIGIA"] = Co(m.ThayDoiTheoThoiGia), ["GIATUDO"] = Co(m.DieuChinhGiaTuDo), ["MOTA"] = m.MoTa, ["NHOM"] = m.Nhom,
                ["THUTU"] = m.ThuTuHienThi, ["CHEBIEN"] = m.KhuCheBien, ["ANTD"] = Co(m.KhongHienThiTrenThucDon), ["DACTRUNG"] = Co(m.LaMonDacTrung),
            };
            if (m.LoaiMon == "Combo") dau["CB_HT"] = m.LoaiCombo ?? "Cố định";
            var chiTiet = new List<MauThucDonUtil.DongGhi> { dau };
            MauThucDonUtil.DongGhi Dong(int i)
            {
                while (chiTiet.Count <= i) chiTiet.Add(new MauThucDonUtil.DongGhi { ["MA"] = dau["MA"] });
                return chiTiet[i];
            }
            var j = 0;
            foreach (var d in dinhLuong[m.Id]) { var r = Dong(j++); r["DL_MA"] = d.NguyenVatLieu.Ma; r["DL_TEN"] = d.NguyenVatLieu.Ten; r["DL_SL"] = d.SoLuong; r["DL_DVT"] = d.NguyenVatLieu.DonVi; }
            j = 0;
            foreach (var s in soThich[m.Id]) { var r = Dong(j++); r["ST_TEN"] = s.Ten; r["ST_GIA"] = s.GiaDieuChinh; }
            j = 0;
            foreach (var t in thanhPhan[m.Id]) { var r = Dong(j++); r["CB_MA"] = maTheoId.GetValueOrDefault(t.MonThanhPhanId); r["CB_TEN"] = tenTheoId.GetValueOrDefault(t.MonThanhPhanId); r["CB_SL"] = t.SoLuong; }
            j = 0;
            foreach (var c in chuyenDoi[m.Id]) { var r = Dong(j++); r["CD_DVT"] = c.DonVi; r["CD_TYLE"] = c.TyLeQuyDoi; }
            j = 0;
            foreach (var k in khungGio[m.Id]) { var r = Dong(j++); r["KG_TEN"] = k.TenKhungGio; r["KG_TU"] = k.TuGio; r["KG_DEN"] = k.DenGio; r["KG_GIA"] = k.GiaBan; }
            ketQua.AddRange(chiTiet);
        }
        return ketQua;
    }

    public static async Task<MauThucDonUtil.DanhSachMau> LayDanhSachMauAsync(NhaHangDbContext db)
    {
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        var nhom = await NhomMonUtil.LayDanhSachTenAsync(db);
        var donVi = await db.MonAns.Where(x => x.DangBan).Select(x => x.DonVi).Distinct().ToListAsync();
        var nvl = (await db.NguyenVatLieux.OrderBy(x => x.Ma).Select(x => new { x.Ma, x.Ten }).ToListAsync()).Select(x => (x.Ma, x.Ten)).ToList();
        var mon = (await db.MonAns.Where(x => x.DangBan && x.LoaiMon != "Combo" && x.MaMon != null).OrderBy(x => x.MaMon)
            .Select(x => new { x.MaMon, x.Ten }).ToListAsync()).Select(x => (x.MaMon!, x.Ten)).ToList();
        return new(nhom, donVi, nvl, mon);
    }
}
