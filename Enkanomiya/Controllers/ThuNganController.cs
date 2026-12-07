using System.Data;
using Microsoft.AspNetCore.Authorization;
using QuanLyNhaHangMVC.Util;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="ThuNgan,QuanLy")]
public class ThuNganController(NhaHangDbContext db):CoSoController
{
    private static decimal GioiHan(decimal n,decimal min=0)=>Math.Max(min,n);
    // Hiển thị trang tổng quan hoặc danh sách theo vai trò đang đăng nhập.
    public async Task<IActionResult> Index(string? tim,string? trangThai)
    {
        var q=db.DonHangs.Include(x=>x.BanAn).Include(x=>x.NguoiYeuCau).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn)
        .Where(x=>x.TrangThai!="Đã hủy" && x.TrangThai!="Đã ghép" && x.TrangThai!="Đã thanh toán" && x.TrangThai!="Đặt trước");
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.Ma.Contains(tim)||(x.BanAn!=null && x.BanAn.SoBan.ToString()==tim));
        if(!string.IsNullOrEmpty(trangThai))q=q.Where(x=>x.TrangThai==trangThai);
        ViewBag.Ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId && x.DongLuc==null);
        var ds=await q.OrderBy(x=>x.TrangThai=="Chờ thanh toán"?0:1).ThenBy(x=>x.TaoLuc).ToListAsync();
        // Bàn của các Order đã ghép, để hiện "Bàn 2 + 8".
        ViewBag.BanGhep=await GhepOrderUtil.LayBanGhepAsync(db,ds.Select(x=>x.Id));
        return View(ds);
    }
    // Tính chi tiết tiền cần thanh toán từ Order hợp lệ.
    public async Task<IActionResult> TinhTien(int id)
    {
        var don=await db.DonHangs.Include(x=>x.BanAn).Include(x=>x.KhachHang).Include(x=>x.DatCho).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();
        if(don.TrangThai=="Đã hủy"||don.TrangThai=="Đã ghép")return BadRequest();
        ViewBag.TenBan=GhepOrderUtil.NoiSoBan(don.BanAn,(await GhepOrderUtil.LayBanGhepAsync(db,[id])).GetValueOrDefault(id));
        // Lap hoa don tam thoi khi mo man hinh tinh tien. Khong can bam mot nut phu de hien tong.
        // Nếu du lieu kiem do thay doi truoc khi thu tien, cap nhat lai thanh tien tu SQL.
        var hoaDonTuDong=await db.HoaDons.FirstOrDefaultAsync(x=>x.DonHangId==id);
        var cauHinh=await TheNganHangUtil.LayCauHinhAsync(db);
        if(don.TrangThai!="Đã thanh toán" && (hoaDonTuDong==null || hoaDonTuDong.DaThu==0m))
        {
            // Tính lại theo khuyến mại món / hóa đơn, phí dịch vụ và thuế GTGT trong Chức năng nhân viên › Thu ngân.
            hoaDonTuDong ??= new HoaDon{DonHangId=id};
            await TinhTienUtil.ApDungAsync(db,don,hoaDonTuDong,cauHinh);
            if(hoaDonTuDong.Id==0)db.HoaDons.Add(hoaDonTuDong);
            await db.SaveChangesAsync();
        }
        ViewBag.CauHinhThuNgan=cauHinh;
        // Thiết lập hệ thống › Bán hàng: tắt "Thẻ ngân hàng" thì bỏ các nút thẻ khỏi popup Thu tiền.
        var thietLap=await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.LayAsync(db);
        ViewBag.ThietLap=thietLap;
        ViewBag.HinhThuc=(await TheNganHangUtil.LayHinhThucAsync(db,cauHinh))
            .Where(x=>QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.Bat(thietLap,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.NhanThe)||x.PhuongThuc!=TheNganHangUtil.PtThe).ToList();
        ViewBag.Ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId && x.DongLuc==null);
        ViewBag.KhuyenMais=await db.KhuyenMais.Where(QuanLyNhaHangMVC.Util.BanHang.KhuyenMaiUtil.DangHieuLuc(DateTime.Today)).ToListAsync();
        ViewBag.KhachHangs=await db.KhachHangs.OrderBy(x=>x.Ten).ToListAsync();
        ViewBag.HoaDon=await db.HoaDons.FirstOrDefaultAsync(x=>x.DonHangId==id);
        ViewBag.TienThucThu=await db.ThuTiens.Where(x=>x.HoaDon!=null&&x.HoaDon.DonHangId==id).SumAsync(x=>(decimal?)x.SoTien)??0;
        // Phiếu xử lý tiền cọc dư (trả khách hoặc khách không lấy), nếu đã có.
        ViewBag.XuLyCocDu=await db.ThuTiens.Where(x=>x.HoaDon!=null&&x.HoaDon.DonHangId==id&&x.Loai.StartsWith("Cọc dư")).Select(x=>x.Loai).FirstOrDefaultAsync();
        // Đánh dấu đã tiếp nhận để Phục vụ thấy Thu ngân đã mở đơn này ra xử lý.
        if(don.TrangThai=="Chờ thanh toán" && !don.DaTiepNhan)
        {
            don.DaTiepNhan=true;
            await db.SaveChangesAsync();
        }
        return View(don);
    }
    // Tinh thanh tien tu so luong thuc dung sau kiem do, khuyen mai, dich vu, thue.
    [HttpPost,ValidateAntiForgeryToken]
    // Lập hóa đơn nội bộ trước khi ghi nhận thu tiền.
    public async Task<IActionResult> LapHoaDon(int id,decimal giamGia=0,bool phiDichVu=false,bool thue=false)
    {
        var don=await db.DonHangs.Include(x=>x.DatCho).Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();if(don.TrangThai=="Đã thanh toán"||don.TrangThai=="Đã hủy")return BadRequest();
        var subtotal=don.ChiTiets.Where(x=>x.TrangThai!="Đã hủy").Sum(x=>x.ThanhTien);
        if(giamGia<0||giamGia>subtotal)return BadRequest("Giảm giá không hợp lệ.");
        var hoaDon=await db.HoaDons.FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hoaDon==null){hoaDon=new HoaDon{DonHangId=id};db.HoaDons.Add(hoaDon);}
        // Giữ cách gọi cũ: giảm giá tay + bật/tắt phí dịch vụ, thuế; tính bằng công thức chung (TinhTienUtil).
        hoaDon.TienGiamTay=giamGia;hoaDon.CoPhiDichVu=phiDichVu;hoaDon.LayHoaDonGtgt=thue;
        await TinhTienUtil.ApDungAsync(db,don,hoaDon,await TheNganHangUtil.LayCauHinhAsync(db));
        if(hoaDon.DaThu>hoaDon.PhaiThu)return BadRequest("Không thể giảm thấp hơn số tiền đã thu.");
        if(hoaDon.PhaiThu==0 && don.ChiTiets.Any(x=>x.TrangThai!="Đã hủy" && x.SoLuongTinhTien>0))
        {
            hoaDon.TrangThai="Đã thanh toán";don.TrangThai="Đã thanh toán";don.ThanhToanLuc=DateTime.Now;
            // Đơn không còn gì phải thu (ví dụ trừ hết bằng tiền cọc) cũng phải
            // ghi mốc đóng để Phục vụ tự giải phóng bàn.
            don.ThuNganDongLuc=DateTime.Now;don.DaTiepNhan=true;
        }
        await db.SaveChangesAsync();
        // Mục 3: thiết lập "Xuất kho ngay sau khi thu tiền hóa đơn" → trừ kho NVL của hóa đơn vừa đóng.
        if(hoaDon.TrangThai=="Đã thanh toán")await QuanLyNhaHangMVC.Util.KhoHang.XuatKhoBanHangUtil.SauThuTienAsync(db,hoaDon.Id,NhanVienId);
        TempData["ThongBao"]="Đã cập nhật khách hàng của Order.";return RedirectToAction("TinhTien",new{id});
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận thanh toán và kiểm tra số tiền nhận từ khách.
    public async Task<IActionResult> ThuTien(int id,decimal soTien,string phuongThuc,decimal tienKhachDua=0,bool khachKhongLayTienThua=false,decimal botTienLe=0,bool daKiemTraThanhToan=false)
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        if(ca==null){TempData["Loi"]="Phải mở ca trước khi thu tiền.";return RedirectToAction("Index");}
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var hoaDon=await db.HoaDons.Include(x=>x.DonHang).FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hoaDon==null)return BadRequest("Vui lòng lập hóa đơn trước khi thu tiền.");
        if(hoaDon.TrangThai=="Đã thanh toán"||hoaDon.TrangThai=="Đã hủy")return BadRequest("Hóa đơn đã đóng."); // Lab 6: hóa đơn Quản lý đã hủy cũng coi như đã đóng.
        var conLai=Math.Max(0,hoaDon.PhaiThu-hoaDon.DaThu);
        var allowed=new[]{"Tiền mặt","QR/chuyển khoản"};
        if (!allowed.Contains(phuongThuc)) return BadRequest("Phương thức không hợp lệ.");
        if (botTienLe < 0 || botTienLe > conLai) return BadRequest("Khoản bớt tiền lẻ không hợp lệ.");
        if (phuongThuc != "Tiền mặt" && !daKiemTraThanhToan)
        {
            TempData["Loi"] = "Vui lòng xác nhận đã kiểm tra giao dịch QR/chuyển khoản thực tế.";
            return RedirectToAction("TinhTien", new { id });
        }
        // Bot tien le giam phai thu truoc khi doi chieu so tien nhan.
        var canThu = conLai - botTienLe;
        if(botTienLe<0||botTienLe>conLai||soTien!=canThu)return BadRequest("Số tiền thu phải đúng bằng số tiền cần thanh toán.");
        if(phuongThuc=="Tiền mặt" && tienKhachDua<soTien)return BadRequest("Tiền khách đưa không đủ.");
        var tienTra=phuongThuc=="Tiền mặt"?tienKhachDua-soTien:0;
        // Tien thua khong lay duoc ghi nhan trong giao dich, khong ghi tang so tien hoa don.
        db.ThuTiens.Add(new ThuTien
        {
            HoaDonId=hoaDon.Id,CaLamViecId=ca.Id,KhachHangId=hoaDon.DonHang.KhachHangId,
            Loai=khachKhongLayTienThua?"Bán hàng (khách không lấy tiền thừa)":"Bán hàng",
            PhuongThuc=phuongThuc,SoTien=soTien,TienKhachDua=phuongThuc=="Tiền mặt"?tienKhachDua:soTien,TienTraLai=khachKhongLayTienThua?0:tienTra
        }
        );
        hoaDon.DaThu+=soTien;hoaDon.PhuongThuc=phuongThuc;
        if(botTienLe>0){hoaDon.PhaiThu-=botTienLe;hoaDon.GiamGia+=botTienLe;}
        if(hoaDon.DaThu>=hoaDon.PhaiThu)
        {
            hoaDon.TrangThai="Đã thanh toán";
            hoaDon.DonHang.TrangThai="Đã thanh toán";
            hoaDon.DonHang.ThanhToanLuc=DateTime.Now;
            // Ghi mốc đóng để màn hình Phục vụ biết bàn đã trả xong.
            // Nhờ mốc này, Phục vụ tự đóng bàn mà không cần tải lại trang.
            hoaDon.DonHang.ThuNganDongLuc=DateTime.Now;
            hoaDon.DonHang.DaTiepNhan=true;
        }
        else hoaDon.TrangThai="Thanh toán một phần";
        // Ghi thu tiền và trạng thái hóa đơn trong cùng một giao dịch SQL.
        try
        {
            KhoUtil.GhiNhatKy(db, NhanVienId, "ThuTien", "Thu " + soTien + " cho Order " + id);
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        catch (InvalidOperationException ex)
        {
            await giaoDich.RollbackAsync();
            TempData["Loi"] = ex.Message;
            return RedirectToAction("TinhTien", new { id });
        }
        if(hoaDon.TrangThai=="Đã thanh toán")await QuanLyNhaHangMVC.Util.KhoHang.XuatKhoBanHangUtil.SauThuTienAsync(db,hoaDon.Id,NhanVienId);
        TempData["ThongBao"]="Đã ghi nhận thu tiền và cập nhật trạng thái giao dịch.";

        return RedirectToAction(hoaDon.TrangThai=="Đã thanh toán"?"InHoaDon":"TinhTien",new
        {
            id
        }
        );
    }
    // ===================== MÀN HÌNH TÍNH TIỀN (giống CUKCUK) =====================
    public sealed class DongGiamGui { public int Id { get; set; } public string? KieuGiam { get; set; } public decimal GiaTri { get; set; } public string? LyDo { get; set; } }
    public sealed class LuuTamGui
    {
        public int? KhachHangId { get; set; } public int? KhuyenMaiId { get; set; } public decimal TienGiamTay { get; set; }
        public bool CoPhiDichVu { get; set; } public bool LayHoaDonGtgt { get; set; } public List<DongGiamGui> Dong { get; set; } = [];
    }

    // Lưu tạm hóa đơn: khách hàng, chương trình khuyến mại, giảm giá theo món, phí dịch vụ, hóa đơn GTGT. Trả về tổng mới.
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuTamHoaDon(int id,[FromForm] string duLieu)
    {
        LuuTamGui? gui;
        try{gui=System.Text.Json.JsonSerializer.Deserialize<LuuTamGui>(duLieu??"",new System.Text.Json.JsonSerializerOptions{PropertyNameCaseInsensitive=true});}
        catch(System.Text.Json.JsonException){gui=null;}
        if(gui==null)return BadRequest(new{thongBao="Dữ liệu hóa đơn không hợp lệ. Hãy tải lại trang."});
        var don=await db.DonHangs.Include(x=>x.DatCho).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound(new{thongBao="Không tìm thấy Order."});
        if(don.TrangThai is "Đã thanh toán" or "Đã hủy" or "Đã ghép")return BadRequest(new{thongBao="Order đã đóng, không sửa được hóa đơn."});
        var hd=await db.HoaDons.FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hd!=null&&hd.DaThu>0)return BadRequest(new{thongBao="Hóa đơn đã thu một phần tiền, không đổi khuyến mại được nữa."});
        if(gui.KhachHangId is int kh&&!await db.KhachHangs.AnyAsync(x=>x.Id==kh))return BadRequest(new{thongBao="Khách hàng không còn tồn tại. Hãy chọn lại."});
        if(gui.KhuyenMaiId is int km&&!await db.KhuyenMais.Where(QuanLyNhaHangMVC.Util.BanHang.KhuyenMaiUtil.DangHieuLuc(DateTime.Today)).AnyAsync(x=>x.Id==km))return BadRequest(new{thongBao="Chương trình khuyến mại không còn áp dụng. Hãy chọn lại."});
        if(gui.TienGiamTay<0)return BadRequest(new{thongBao="Giảm giá hóa đơn không được âm."});
        // Thiết lập hệ thống › Bán hàng: không xuất hóa đơn GTGT / không cho Thu ngân thêm khuyến mại khác.
        var thietLap=await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.LayAsync(db);
        if(!QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.Bat(thietLap,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.XuatHoaDonGtgt))gui.LayHoaDonGtgt=false;
        if(!QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.Bat(thietLap,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.ThuNganThemKm)
            &&(gui.TienGiamTay>0||gui.Dong.Any(x=>!string.IsNullOrEmpty(x.KieuGiam)&&don.ChiTiets.Any(d=>d.Id==x.Id&&d.KieuGiam!=x.KieuGiam))))
            return BadRequest(new{thongBao="Thiết lập hệ thống không cho Thu ngân thêm khuyến mại khác (giảm giá tay, khuyến mại món)."});
        foreach(var g in gui.Dong)
        {
            var d=don.ChiTiets.FirstOrDefault(x=>x.Id==g.Id&&x.TrangThai!="Đã hủy");
            if(d==null)return BadRequest(new{thongBao="Có món không còn trong Order. Hãy tải lại trang."});
            var ten=d.MonAn?.Ten??"món";
            if(string.IsNullOrEmpty(g.KieuGiam)){d.KieuGiam=null;d.GiaTriGiam=0;d.LyDoGiam=null;continue;}
            if(!TinhTienUtil.CacKieuGiam.Contains(g.KieuGiam))return BadRequest(new{thongBao=$"Kiểu khuyến mại của \"{ten}\" không hợp lệ."});
            if(g.GiaTri<=0)return BadRequest(new{thongBao=$"Giá trị khuyến mại của \"{ten}\" phải lớn hơn 0."});
            if(g.KieuGiam==TinhTienUtil.KieuTien&&g.GiaTri>d.ThanhTien)return BadRequest(new{thongBao=$"Số tiền giảm của \"{ten}\" không được vượt thành tiền {d.ThanhTien:N0}đ."});
            if(g.KieuGiam==TinhTienUtil.KieuPhanTram&&g.GiaTri>100)return BadRequest(new{thongBao=$"Phần trăm giảm của \"{ten}\" tối đa 100%."});
            if(g.KieuGiam==TinhTienUtil.KieuMoi&&(g.GiaTri!=Math.Floor(g.GiaTri)||g.GiaTri>d.SoLuongTinhTien))return BadRequest(new{thongBao=$"Số lượng mời của \"{ten}\" phải là số nguyên, tối đa {d.SoLuongTinhTien}."});
            d.KieuGiam=g.KieuGiam;d.GiaTriGiam=g.GiaTri;d.LyDoGiam=KiemTraUtil.ChuanHoa(g.LyDo,100) is {Length:>0} ly?ly:null;
        }
        if(hd==null){hd=new HoaDon{DonHangId=id};db.HoaDons.Add(hd);}
        don.KhachHangId=gui.KhachHangId;
        hd.KhuyenMaiId=gui.KhuyenMaiId;hd.TienGiamTay=gui.TienGiamTay;hd.CoPhiDichVu=gui.CoPhiDichVu;hd.LayHoaDonGtgt=gui.LayHoaDonGtgt;
        var kq=await TinhTienUtil.ApDungAsync(db,don,hd,await TheNganHangUtil.LayCauHinhAsync(db));
        if(kq.GiamHoaDon<gui.TienGiamTay)return BadRequest(new{thongBao="Giảm giá hóa đơn vượt số tiền còn lại sau khuyến mại món."});
        KhoUtil.GhiNhatKy(db,NhanVienId,"ThuTien",$"Lưu tạm hóa đơn Order {don.Ma}: giảm {kq.GiamGia:N0}đ, phải thu {kq.PhaiThu:N0}đ");
        await db.SaveChangesAsync();
        return Json(new{thongBao="Đã lưu tạm hóa đơn.",tienHang=kq.TienHang,giamGia=kq.GiamGia,phiDichVu=kq.PhiDichVu,thue=kq.Thue,tienCoc=kq.TienCoc,phaiThu=kq.PhaiThu,daThu=hd.DaThu});
    }

    public sealed class DongThuGui { public string? PhuongThuc { get; set; } public int? TheId { get; set; } public decimal SoTien { get; set; } }
    public sealed class ThuTienGui
    {
        public List<DongThuGui> Dong { get; set; } = []; public decimal BotTienLe { get; set; }
        public bool KhachKhongLayTienThua { get; set; } public bool DaKiemTra { get; set; } public bool InHoaDon { get; set; }
    }

    // Popup Thu tiền: một hóa đơn trả bằng một hoặc nhiều hình thức (tiền mặt, chuyển khoản, thẻ...).
    // Tiền mặt có thể đưa dư để trả lại; thẻ / chuyển khoản không được vượt số còn phải thu.
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ThuTienNhieu(int id,[FromForm] string duLieu)
    {
        ThuTienGui? gui;
        try{gui=System.Text.Json.JsonSerializer.Deserialize<ThuTienGui>(duLieu??"",new System.Text.Json.JsonSerializerOptions{PropertyNameCaseInsensitive=true});}
        catch(System.Text.Json.JsonException){gui=null;}
        if(gui==null||gui.Dong.Count==0)return BadRequest(new{thongBao="Hãy chọn ít nhất một hình thức thanh toán."});
        // Thiết lập hệ thống › Bán hàng: không nhận thẻ ngân hàng; bắt buộc in hóa đơn khi thu tiền.
        var thietLapThu=await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.LayAsync(db);
        if(!QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.Bat(thietLapThu,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.NhanThe)&&gui.Dong.Any(x=>x.PhuongThuc==TheNganHangUtil.PtThe))
            return BadRequest(new{thongBao="Nhà hàng không nhận thanh toán bằng thẻ (Thiết lập hệ thống › Bán hàng)."});
        if(QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.Bat(thietLapThu,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatBuocInHoaDon))gui.InHoaDon=true;
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        if(ca==null)return BadRequest(new{thongBao="Phải mở ca trước khi thu tiền (Thu ngân › Mở / đóng ca)."});
        var ch=await TheNganHangUtil.LayCauHinhAsync(db);
        await using var giaoDich=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var hoaDon=await db.HoaDons.Include(x=>x.DonHang).FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hoaDon==null)return BadRequest(new{thongBao="Order chưa có hóa đơn. Hãy tải lại màn hình Tính tiền."});
        if(hoaDon.TrangThai=="Đã hủy")return BadRequest(new{thongBao="Hóa đơn đã bị Quản lý hủy, không thu tiền được."});
        if(hoaDon.TrangThai=="Đã thanh toán")return BadRequest(new{thongBao="Hóa đơn đã thanh toán xong."});
        var conLai=Math.Max(0,hoaDon.PhaiThu-hoaDon.DaThu);
        var botToiDa=ch.ChoBotTienLe?Math.Min(ch.BotTienLeToiDa,conLai):0;
        if(gui.BotTienLe<0||gui.BotTienLe>botToiDa)return BadRequest(new{thongBao=ch.ChoBotTienLe?$"Bớt tiền lẻ tối đa {botToiDa:N0}đ.":"Nhà hàng không cho phép bớt tiền lẻ."});
        var canThu=conLai-gui.BotTienLe;

        var dsThe=await db.TheNganHangs.Where(x=>x.DangDung).ToDictionaryAsync(x=>x.Id);
        decimal tienMat=0,khongTienMat=0;
        var dsKhongTienMat=new List<(string PhuongThuc,int? TheId,decimal SoTien,string Ten)>();
        foreach(var d in gui.Dong)
        {
            if(d.SoTien<=0)return BadRequest(new{thongBao="Số tiền của mỗi hình thức phải lớn hơn 0."});
            if(d.PhuongThuc==TheNganHangUtil.PtTienMat){tienMat+=d.SoTien;continue;}
            if(!TheNganHangUtil.CacPhuongThuc.Contains(d.PhuongThuc))return BadRequest(new{thongBao="Hình thức thanh toán không hợp lệ."});
            string ten;
            if(d.TheId is int theId)
            {
                if(!dsThe.TryGetValue(theId,out var the))return BadRequest(new{thongBao="Thẻ / tài khoản đã ngừng dùng. Hãy tải lại màn hình."});
                var dungPt=the.Loai==TheNganHang.LoaiQr?TheNganHangUtil.PtChuyenKhoan:TheNganHangUtil.PtThe;
                if(dungPt!=d.PhuongThuc)return BadRequest(new{thongBao="Hình thức thanh toán không khớp thẻ / tài khoản."});
                ten=the.Ten;
            }
            else
            {
                if(d.PhuongThuc==TheNganHangUtil.PtThe)return BadRequest(new{thongBao="Thanh toán thẻ phải chọn loại thẻ."});
                if(!ch.HienChuyenKhoanChung)return BadRequest(new{thongBao="Hãy chọn tài khoản nhận chuyển khoản."});
                ten="Chuyển khoản";
            }
            khongTienMat+=d.SoTien;
            dsKhongTienMat.Add((d.PhuongThuc!,d.TheId,d.SoTien,ten));
        }
        if(khongTienMat>canThu)return BadRequest(new{thongBao=$"Tiền thẻ / chuyển khoản ({khongTienMat:N0}đ) không được vượt số còn phải thu ({canThu:N0}đ)."});
        if(tienMat+khongTienMat<canThu)return BadRequest(new{thongBao=$"Khách trả chưa đủ: còn thiếu {canThu-tienMat-khongTienMat:N0}đ."});
        var tienMatThu=canThu-khongTienMat;
        if(tienMat>0&&tienMatThu<=0)return BadRequest(new{thongBao="Thẻ / chuyển khoản đã đủ, hãy bỏ dòng tiền mặt."});
        if(khongTienMat>0&&ch.BatBuocKiemTraChuyenKhoan&&!gui.DaKiemTra)return BadRequest(new{thongBao="Hãy tick \"Đã kiểm tra giao dịch\" sau khi xác nhận tiền thẻ / chuyển khoản đã về."});
        var tienThua=tienMat-tienMatThu;
        var loai=gui.KhachKhongLayTienThua&&tienThua>0?"Bán hàng (khách không lấy tiền thừa)":"Bán hàng";

        if(tienMatThu>0)
            db.ThuTiens.Add(new ThuTien{HoaDonId=hoaDon.Id,CaLamViecId=ca.Id,KhachHangId=hoaDon.DonHang.KhachHangId,Loai=loai,
                PhuongThuc=TheNganHangUtil.PtTienMat,SoTien=tienMatThu,TienKhachDua=tienMat,TienTraLai=gui.KhachKhongLayTienThua?0:tienThua});
        foreach(var k in dsKhongTienMat)
            db.ThuTiens.Add(new ThuTien{HoaDonId=hoaDon.Id,CaLamViecId=ca.Id,KhachHangId=hoaDon.DonHang.KhachHangId,Loai="Bán hàng",
                PhuongThuc=k.PhuongThuc,TheNganHangId=k.TheId,SoTien=k.SoTien,TienKhachDua=k.SoTien});
        var dsTen=(tienMatThu>0?new[]{"Tiền mặt"}:[]).Concat(dsKhongTienMat.Select(x=>x.Ten)).Distinct().ToList();
        hoaDon.PhuongThuc=dsTen.Count==1?(tienMatThu>0?TheNganHangUtil.PtTienMat:dsKhongTienMat[0].PhuongThuc):string.Join(" + ",dsTen);
        if(hoaDon.PhuongThuc.Length>100)hoaDon.PhuongThuc=hoaDon.PhuongThuc[..100];
        hoaDon.DaThu+=canThu;
        if(gui.BotTienLe>0){hoaDon.PhaiThu-=gui.BotTienLe;hoaDon.GiamGia+=gui.BotTienLe;}
        hoaDon.TrangThai="Đã thanh toán";
        hoaDon.DonHang.TrangThai="Đã thanh toán";
        hoaDon.DonHang.ThanhToanLuc=DateTime.Now;
        hoaDon.DonHang.ThuNganDongLuc=DateTime.Now;
        hoaDon.DonHang.DaTiepNhan=true;
        try
        {
            KhoUtil.GhiNhatKy(db,NhanVienId,"ThuTien",$"Thu {canThu:N0}đ Order {hoaDon.DonHang.Ma} ({string.Join(", ",dsTen)})"+(gui.BotTienLe>0?$", bớt lẻ {gui.BotTienLe:N0}đ":""));
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
        }
        catch(InvalidOperationException ex)
        {
            await giaoDich.RollbackAsync();
            return BadRequest(new{thongBao=ex.Message});
        }
        await QuanLyNhaHangMVC.Util.KhoHang.XuatKhoBanHangUtil.SauThuTienAsync(db,hoaDon.Id,NhanVienId);
        TempData["ThongBao"]=$"Đã thu {canThu:N0}đ cho Order #{hoaDon.DonHang.Ma}."+(tienThua>0&&!gui.KhachKhongLayTienThua?$" Trả lại khách {tienThua:N0}đ.":"");
        return Json(new{chuyenDen=gui.InHoaDon?Url.Action("InHoaDon",new{id}):Url.Action("Index")});
    }

    // Thêm nhanh khách hàng từ màn hình Tính tiền (nút + cạnh Tên thành viên).
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemKhachNhanh(string? ten,string? dienThoai)
    {
        var tenSach=KiemTraUtil.ChuanHoa(ten,100);
        var dtSach=KiemTraUtil.ChuanHoa(dienThoai,20).Replace(" ","");
        if(tenSach.Length==0)return BadRequest(new{thongBao="Tên khách hàng là bắt buộc."});
        if(dtSach.Length>0&&!System.Text.RegularExpressions.Regex.IsMatch(dtSach,@"^\+?\d{8,15}$"))return BadRequest(new{thongBao="Số điện thoại gồm 8 đến 15 chữ số."});
        if(dtSach.Length>0&&await db.KhachHangs.AnyAsync(x=>x.DienThoai==dtSach))return BadRequest(new{thongBao=$"Đã có khách hàng dùng số {dtSach}. Hãy tìm theo số điện thoại."});
        var kh=new KhachHang{Ten=tenSach,DienThoai=dtSach.Length==0?null:dtSach};
        await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.GanMaNeuThieuAsync(db,kh);
        db.KhachHangs.Add(kh);
        KhoUtil.GhiNhatKy(db,NhanVienId,"ThuTien",$"Thêm nhanh khách hàng \"{tenSach}\"");
        await db.SaveChangesAsync();
        return Json(new{id=kh.Id,ten=kh.Ten,dienThoai=kh.DienThoai??"",ma=QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.HienThiMa(kh),thongBao=$"Đã thêm khách hàng \"{kh.Ten}\"."});
    }

    // Phieu hoa don chinh thuc chi hien thi sau khi thanh toan du.
    public async Task<IActionResult> InHoaDon(int id)
    {
        var h=await db.HoaDons.Include(x=>x.DonHang).ThenInclude(x=>x.BanAn)
        .Include(x=>x.DonHang).ThenInclude(x=>x.ChiTiets).ThenInclude(x=>x.MonAn)
        .FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(h==null)return NotFound();
        ViewBag.TenBan=GhepOrderUtil.NoiSoBan(h.DonHang.BanAn,(await GhepOrderUtil.LayBanGhepAsync(db,[id])).GetValueOrDefault(id));
        // Tên, địa chỉ, điện thoại theo Thiết lập hệ thống › Thông tin chung.
        ViewBag.NhaHang=await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==1);
        return View(h);
    }
    [HttpGet]
    // Hàng chờ thanh toán cho Thu ngân.
    // Trả về danh sách có định danh thay vì chỉ một con số, để trình duyệt tự so
    // sánh và cập nhật tại chỗ, không phải tải lại cả trang.
    public async Task<IActionResult> SoYeuCau()
    {
        var danhSach = await db.DonHangs
            .Include(x=>x.BanAn)
            .Include(x=>x.NguoiYeuCau)
            .Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn)
            .Where(x=>x.TrangThai=="Chờ thanh toán")
            .OrderBy(x=>x.YeuCauThanhToanLuc ?? x.TaoLuc)
            .Select(x=>new
            {
                id=x.Id,
                ma=x.Ma,
                ban=x.BanAn==null?(x.MangVe?"Mang về":"Chưa xếp bàn"):("Bàn "+x.BanAn.SoBan),
                banAnId=x.BanAnId,
                soNguoi=x.SoNguoi,
                nguoiYeuCau=x.NguoiYeuCau==null?null:x.NguoiYeuCau.HoTen,
                // Số giây đã chờ, để giao diện tô đậm đơn chờ lâu.
                choGiay=x.YeuCauThanhToanLuc==null?0:(int)(DateTime.Now-(x.YeuCauThanhToanLuc.Value)).TotalSeconds,
                daTiepNhan=x.DaTiepNhan,
                // Tổng tiền tạm tính theo số lượng thực dùng sau kiểm đồ.
                tamTinh=x.ChiTiets.Where(d=>d.TrangThai!="Đã hủy").Sum(d=>(decimal?)(d.DonGia*(d.SoLuong-d.SoLuongTraLai)))??0m
            })
            .ToListAsync();
        // Order có bàn ghép thì ghi đủ các bàn, ví dụ "Bàn 2 + 8".
        var banGhep=await GhepOrderUtil.LayBanGhepAsync(db,danhSach.Select(x=>x.id));
        var dsHienThi=danhSach.Select(x=>new
        {
            x.id,x.ma,
            ban=banGhep.TryGetValue(x.id,out var dsBan)&&x.ban.StartsWith("Bàn ")?x.ban+" + "+string.Join(" + ",dsBan.Select(b=>b.SoBan)):x.ban,
            x.banAnId,x.soNguoi,x.nguoiYeuCau,x.choGiay,x.daTiepNhan,x.tamTinh
        }).ToList();
        return Json(new {count=dsHienThi.Count,danhSach=dsHienThi});
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Đánh dấu Thu ngân đã mở xem yêu cầu. Dùng để làm mờ đơn đã đọc
    // và cho Phục vụ biết yêu cầu đã được tiếp nhận.
    public async Task<IActionResult> TiepNhan(int id)
    {
        var don=await db.DonHangs.FindAsync(id);
        if(don==null)return NotFound();
        if(don.TrangThai!="Chờ thanh toán")return BadRequest();
        don.DaTiepNhan=true;
        await db.SaveChangesAsync();
        return Json(new {thanhCong=true,thongBao="Đã tiếp nhận yêu cầu thanh toán."});
    }
    // Tach hoa don: chuyen mot phan so luong mon sang order moi, khong xoa thong tin mon goc.
    [HttpPost,ValidateAntiForgeryToken]
    // Tách một phần món sang Order khác có điều kiện.
    public async Task<IActionResult> TachHoaDon(int id,int dongId,int soLuong)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null||don.TrangThai=="Đã thanh toán"||don.TrangThai=="Đã hủy")return BadRequest();
        var dong=don.ChiTiets.FirstOrDefault(x=>x.Id==dongId);
        if(dong==null||soLuong<1||soLuong>dong.SoLuong||dong.TrangThai=="Đã hủy")return BadRequest();
        if(await db.HoaDons.AnyAsync(x=>x.DonHangId==id&&x.DaThu>0))return BadRequest("Không thể tách sau khi đã nhận một phần tiền.");
        var moi=new DonHang
        {
            Ma="T"+DateTime.Now.ToString("MMddHHmmssfff"),SoNguoi=1,MangVe=don.MangVe,
            BanAnId=null,KhachHangId=don.KhachHangId,NhanVienId=NhanVienId,TrangThai="Chờ thanh toán"};
        db.DonHangs.Add(moi);
        db.ChiTietDons.Add(new ChiTietDon
        {
            DonHang=moi,MonAnId=dong.MonAnId,SoLuong=soLuong,DaTra=Math.Min(dong.DaTra,soLuong),
            DonGia=dong.DonGia,TrangThai=dong.TrangThai,GuiBepLuc=dong.GuiBepLuc,HoanThanhLuc=dong.HoanThanhLuc,GhiChu=dong.GhiChu});
        dong.SoLuong-=soLuong;dong.DaTra=Math.Min(dong.DaTra,dong.SoLuong);
        if(dong.SoLuong==0)db.ChiTietDons.Remove(dong);
        var hoaDon=await db.HoaDons.FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hoaDon!=null)db.HoaDons.Remove(hoaDon); // Tong tien phai duoc lap lai theo hai order sau tach.
        await db.SaveChangesAsync();
        TempData["ThongBao"]=$"Đã tách thành Order #{moi.Ma}, vui lòng lập lại hóa đơn cho mỗi order.";
        return RedirectToAction("TinhTien",new{id=moi.Id});
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Gán khách hàng vào Order để hiển thị thông tin.
    public async Task<IActionResult> ChonKhach(int id,int khachHangId)
    {
        var don=await db.DonHangs.FindAsync(id);var kh=await db.KhachHangs.FindAsync(khachHangId);
        if(don==null||kh==null)return NotFound();if(don.TrangThai=="Đã thanh toán")return BadRequest();
        don.KhachHangId=khachHangId;await db.SaveChangesAsync();TempData["ThongBao"]="Đã cập nhật khách hàng của Order.";return RedirectToAction("TinhTien",new{id});
    }
    // Hiển thị phiếu tạm tính trước khi hoàn tất giao dịch.
    public async Task<IActionResult> PhieuTamTinh(int id)
    {
        var don=await db.DonHangs.Include(x=>x.BanAn).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();
        ViewBag.TenBan=GhepOrderUtil.NoiSoBan(don.BanAn,(await GhepOrderUtil.LayBanGhepAsync(db,[id])).GetValueOrDefault(id));
        ViewBag.HoaDon=await db.HoaDons.AsNoTracking().FirstOrDefaultAsync(x=>x.DonHangId==id);
        return View(don);
    }
    // Liệt kê và tra cứu hóa đơn trong hệ thống.
    public async Task<IActionResult> HoaDons(string? cheDo)
    {
        // cheDo = "sua-huy": mở từ menu "Sửa/Hủy hóa đơn"; dùng chung danh sách, mở hóa đơn để điều chỉnh.
        ViewBag.CheDo=cheDo;
        return View(await db.HoaDons.Include(x=>x.DonHang).ThenInclude(x=>x.BanAn).OrderByDescending(x=>x.LapLuc).Take(100).ToListAsync());
    }
    // Hiển thị dữ liệu ca làm việc đang mở và lịch sử.
    public async Task<IActionResult> CaLamViec()
    {
        ViewBag.Ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId && x.DongLuc==null);
        ViewBag.CaCu=await db.CaLamViecs.Where(x=>x.DongLuc!=null).OrderByDescending(x=>x.DongLuc).FirstOrDefaultAsync();
        ViewBag.LichSu=await db.CaLamViecs.Include(x=>x.NhanVien).OrderByDescending(x=>x.MoLuc).Take(15).ToListAsync();
        // Danh sách ca do Quản lý thiết lập (Chức năng nhân viên › Thu ngân › Ca làm việc); chọn sẵn ca đúng giờ hiện tại.
        var dsCa=await CaLamViecUtil.LayAsync(db);
        ViewBag.DsCa=CaLamViecUtil.DangDung(dsCa);
        ViewBag.CaGoiY=CaLamViecUtil.ChonTheoGio(dsCa,TimeOnly.FromDateTime(DateTime.Now))?.Ten;
        return View();
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Mở ca làm việc với tiền đầu ca và thời gian bắt đầu.
    public async Task<IActionResult> MoCa(string tenCa,decimal tienDauCa,int soHoaDonNhan=0,int soCuongTheNhan=0,int soVoucherNhan=0,string? nguoiBanGiao=null)
    {
        if(await db.CaLamViecs.AnyAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null))return BadRequest("Bạn đã có ca đang mở.");
        // Chỉ nhận ca đang dùng trong danh sách Quản lý thiết lập.
        var dsCaDung=CaLamViecUtil.DangDung(await CaLamViecUtil.LayAsync(db));
        if(!dsCaDung.Any(x=>x.Ten==tenCa)){TempData["Loi"]="Ca làm việc không hợp lệ hoặc đã ngừng dùng, hãy chọn lại.";return RedirectToAction("CaLamViec");}
        if(tienDauCa<0||soHoaDonNhan<0||soCuongTheNhan<0||soVoucherNhan<0)return BadRequest();
        db.CaLamViecs.Add(new CaLamViec
        {
            NhanVienId=NhanVienId,TenCa=tenCa,TienDauCa=tienDauCa,SoHoaDonNhan=soHoaDonNhan,SoCuongTheNhan=soCuongTheNhan,SoVoucherNhan=soVoucherNhan,NguoiBanGiao=nguoiBanGiao
        }
        );
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã mở ca làm việc.";return RedirectToAction("CaLamViec");
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Kiểm đếm tiền theo mệnh giá và đóng ca.
    public async Task<IActionResult> DongCa(int so500000,int so200000,int so100000,int so50000,int so20000,int so10000,int so5000,int so2000,int so1000)
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        var counts=new Dictionary<int,int>
        {
            {
                500000,so500000
            }
            ,
            {
                200000,so200000
            }
            ,
            {
                100000,so100000
            }
            ,
            {
                50000,so50000
            }
            ,
            {
                20000,so20000
            }
            ,
            {
                10000,so10000
            }
            ,
            {
                5000,so5000
            }
            ,
            {
                2000,so2000
            }
            ,
            {
                1000,so1000
            }
        }
        ;
        if(ca==null||counts.Values.Any(v=>v<0))return BadRequest();
        ca.TienThucDem=counts.Sum(x=>(decimal)x.Key*x.Value);
        ca.ChiTietKiemDem=System.Text.Json.JsonSerializer.Serialize(counts);
        ca.DongLuc=DateTime.Now;
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã kiểm đếm và đóng ca.";return RedirectToAction("BienBan",new{id=ca.Id});
    }
    // Lập báo cáo bàn giao từ giao dịch và kiểm đếm.
    public async Task<IActionResult> BienBan(int id)
    {
        var ca=await db.CaLamViecs.Include(x=>x.NhanVien).FirstOrDefaultAsync(x=>x.Id==id);
        if(ca==null)return NotFound();
        if(User.IsInRole("ThuNgan")&&ca.NhanVienId!=NhanVienId)return Forbid();
        ViewBag.GiaoDich=await db.ThuTiens.Where(x=>x.CaLamViecId==id).ToListAsync();
        ViewBag.KiemDem=System.Text.Json.JsonSerializer.Deserialize<Dictionary<int,int>>(ca.ChiTietKiemDem)??new Dictionary<int,int>();
        return View(ca);
    }
    // ===== GIAO DIỆN MÁY BÁN HÀNG: SƠ ĐỒ VÀ CÁC TRANG TRONG MENU 3 GẠCH =====
    // Sơ đồ dùng chung: bấm bàn đang phục vụ để tính tiền.
    public IActionResult SoDo() => View();

    // Lịch sử món đã gửi Bếp/Bar trong ngày, kèm trạng thái chế biến.
    public async Task<IActionResult> LichSuBep()
    {
        var homNay=DateTime.Today;
        return View(await db.ChiTietDons.Include(x=>x.MonAn).Include(x=>x.DonHang).ThenInclude(x=>x.BanAn)
            .Where(x=>x.GuiBepLuc!=null&&x.GuiBepLuc>=homNay).OrderByDescending(x=>x.GuiBepLuc).Take(500).ToListAsync());
    }

    // Thực đơn để Thu ngân tra cứu giá, tình trạng hết món (chỉ xem).
    public async Task<IActionResult> ThucDon(string? tim,string? nhom)
    {
        ViewBag.Tim=tim;ViewBag.Nhom=nhom;
        var ds=await db.MonAns.AsNoTracking().OrderBy(x=>x.Nhom).ThenBy(x=>x.ThuTuHienThi).ThenBy(x=>x.Ten).ToListAsync();
        ViewBag.CacNhom=ds.Select(x=>x.Nhom).Distinct().ToList();
        if(!string.IsNullOrEmpty(nhom))ds=ds.Where(x=>x.Nhom==nhom).ToList();
        return View(TimKiemUtil.LocDanhSach(ds,tim,x=>x.Ten));
    }

    // Nhóm thực đơn và số món trong từng nhóm (chỉ xem).
    public async Task<IActionResult> NhomThucDon()
    {
        var ds=await db.MonAns.AsNoTracking().GroupBy(x=>x.Nhom)
            .Select(g=>new NhomThucDonDong{Nhom=g.Key,SoMon=g.Count(),DangBan=g.Count(x=>x.DangBan&&!x.HetMon),HetMon=g.Count(x=>x.HetMon)})
            .OrderBy(x=>x.Nhom).ToListAsync();
        return View(ds);
    }

    // ===== TIỀN CỌC ĐẶT CHỖ =====
    // Lễ tân chỉ ghi "tiền cọc yêu cầu"; Thu ngân thu và hoàn tiền thực tế, mọi phiếu gắn với ca đang mở.
    // Phiếu hoàn (chi) lưu SoTien âm để báo cáo ca tự trừ đúng.
    public async Task<IActionResult> TienCoc()
    {
        ViewBag.Ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        ViewBag.ChoThu=await db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn)
            .Where(x=>x.TienCocYeuCau>x.TienCoc&&(x.TrangThai=="Chờ xếp bàn"||x.TrangThai=="Đã xếp bàn"))
            .OrderBy(x=>x.GioDen).ToListAsync();
        ViewBag.ChoHoan=await db.DatChos.Include(x=>x.KhachHang)
            .Where(x=>x.XuLyCoc=="Chờ hoàn cọc").OrderBy(x=>x.GioDen).ToListAsync();
        ViewBag.LichSu=await db.ThuTiens.Include(x=>x.DatCho).ThenInclude(x=>x!.KhachHang)
            .Where(x=>x.DatChoId!=null).OrderByDescending(x=>x.TaoLuc).Take(30).ToListAsync();
        return View();
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Thu tiền cọc cho một đặt chỗ; không thu vượt số Lễ tân yêu cầu.
    public async Task<IActionResult> ThuCoc(int id,decimal soTien,string phuongThuc,bool daKiemTraThanhToan=false)
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        if(ca==null){TempData["Loi"]="Phải mở ca trước khi thu tiền cọc.";return RedirectToAction(nameof(TienCoc));}
        var dat=await db.DatChos.Include(x=>x.KhachHang).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.TrangThai is not ("Chờ xếp bàn" or "Đã xếp bàn")){TempData["Loi"]="Đặt chỗ đã đóng, không thể thu cọc.";return RedirectToAction(nameof(TienCoc));}
        var conThieu=dat.TienCocYeuCau-dat.TienCoc;
        if(soTien<=0||soTien>conThieu){TempData["Loi"]=$"Số tiền cọc phải lớn hơn 0 và không vượt {conThieu:N0} đ còn thiếu.";return RedirectToAction(nameof(TienCoc));}
        if(phuongThuc is not ("Tiền mặt" or "QR/chuyển khoản"))return BadRequest("Phương thức không hợp lệ.");
        if(phuongThuc!="Tiền mặt"&&!daKiemTraThanhToan){TempData["Loi"]="Vui lòng xác nhận đã kiểm tra giao dịch chuyển khoản thực tế.";return RedirectToAction(nameof(TienCoc));}
        db.ThuTiens.Add(new ThuTien
        {
            DatChoId=dat.Id,CaLamViecId=ca.Id,KhachHangId=dat.KhachHangId,Loai="Đặt cọc",
            PhuongThuc=phuongThuc,SoTien=soTien,TienKhachDua=soTien
        });
        dat.TienCoc+=soTien;
        KhoUtil.GhiNhatKy(db,NhanVienId,"ThuCoc",$"Thu cọc {soTien:N0} đ cho đặt chỗ #{id}");
        await db.SaveChangesAsync();
        TempData["ThongBao"]=$"Đã thu {soTien:N0} đ tiền cọc của {dat.KhachHang?.Ten}.";
        return RedirectToAction(nameof(TienCoc));
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Hoàn cọc cho đặt chỗ đã hủy mà Lễ tân chọn "Hoàn cọc". Cần Quản lý đồng ý.
    public async Task<IActionResult> HoanCoc(int id,decimal soTien,string phuongThuc,bool quanLyDongY=false)
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        if(ca==null){TempData["Loi"]="Phải mở ca trước khi hoàn tiền cọc.";return RedirectToAction(nameof(TienCoc));}
        var dat=await db.DatChos.Include(x=>x.KhachHang).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.XuLyCoc!="Chờ hoàn cọc"){TempData["Loi"]="Đặt chỗ này không có yêu cầu hoàn cọc.";return RedirectToAction(nameof(TienCoc));}
        if(!quanLyDongY&&!User.IsInRole("QuanLy")){TempData["Loi"]="Hoàn cọc cần Quản lý đồng ý.";return RedirectToAction(nameof(TienCoc));}
        if(soTien<=0||soTien>dat.TienCoc){TempData["Loi"]=$"Số tiền hoàn phải lớn hơn 0 và không vượt {dat.TienCoc:N0} đ đã cọc.";return RedirectToAction(nameof(TienCoc));}
        if(phuongThuc is not ("Tiền mặt" or "QR/chuyển khoản"))return BadRequest("Phương thức không hợp lệ.");
        db.ThuTiens.Add(new ThuTien
        {
            DatChoId=dat.Id,CaLamViecId=ca.Id,KhachHangId=dat.KhachHangId,Loai="Hoàn cọc",
            PhuongThuc=phuongThuc,SoTien=-soTien,TienKhachDua=0,TienTraLai=soTien
        });
        dat.TienCoc-=soTien;
        dat.XuLyCoc="Đã hoàn cọc";
        KhoUtil.GhiNhatKy(db,NhanVienId,"HoanCoc",$"Hoàn cọc {soTien:N0} đ cho đặt chỗ #{id}");
        await db.SaveChangesAsync();
        TempData["ThongBao"]=$"Đã hoàn {soTien:N0} đ tiền cọc cho {dat.KhachHang?.Ten}.";
        return RedirectToAction(nameof(TienCoc));
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Tiền cọc lớn hơn tổng hóa đơn: trả lại phần dư cho khách hoặc ghi nhận khách không lấy.
    public async Task<IActionResult> XuLyCocDu(int id,string cach)
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        if(ca==null){TempData["Loi"]="Phải mở ca trước khi xử lý tiền cọc dư.";return RedirectToAction(nameof(TinhTien),new{id});}
        var hoaDon=await db.HoaDons.Include(x=>x.DonHang).FirstOrDefaultAsync(x=>x.DonHangId==id);
        if(hoaDon==null)return NotFound();
        var du=hoaDon.TienCoc-(hoaDon.TienHang-hoaDon.GiamGia+hoaDon.PhiDichVu+hoaDon.Thue);
        if(du<=0){TempData["Loi"]="Hóa đơn không có tiền cọc dư.";return RedirectToAction(nameof(TinhTien),new{id});}
        if(await db.ThuTiens.AnyAsync(x=>x.HoaDonId==hoaDon.Id&&x.Loai.StartsWith("Cọc dư"))){TempData["Loi"]="Tiền cọc dư đã được xử lý.";return RedirectToAction(nameof(TinhTien),new{id});}
        var traLai=cach=="TraLai";
        db.ThuTiens.Add(new ThuTien
        {
            HoaDonId=hoaDon.Id,DatChoId=hoaDon.DonHang.DatChoId,CaLamViecId=ca.Id,KhachHangId=hoaDon.DonHang.KhachHangId,
            Loai=traLai?"Cọc dư trả khách":"Cọc dư khách không lấy",PhuongThuc="Tiền mặt",
            SoTien=traLai?-du:0,TienKhachDua=traLai?0:du,TienTraLai=traLai?du:0
        });
        KhoUtil.GhiNhatKy(db,NhanVienId,"CocDu",$"Order {id}: {(traLai?"trả khách":"khách không lấy")} {du:N0} đ cọc dư");
        await db.SaveChangesAsync();
        TempData["ThongBao"]=traLai?$"Đã ghi nhận trả lại khách {du:N0} đ tiền cọc dư.":$"Đã ghi nhận khách không lấy {du:N0} đ tiền cọc dư.";
        return RedirectToAction(nameof(TinhTien),new{id});
    }
    // Tổng hợp hóa đơn và tiền đã thu trong ca.
    public async Task<IActionResult> BaoCaoCa()
    {
        var ca=await db.CaLamViecs.FirstOrDefaultAsync(x=>x.NhanVienId==NhanVienId&&x.DongLuc==null);
        ViewBag.Ca=ca;
        ViewBag.GiaoDich=ca==null?new List<ThuTien>():await db.ThuTiens.Include(x=>x.HoaDon).Where(x=>x.CaLamViecId==ca.Id).OrderByDescending(x=>x.TaoLuc).ToListAsync();
        return View();
    }
}

// Một dòng của trang Nhóm thực đơn.
public class NhomThucDonDong
{
    public string Nhom { get; set; } = "";
    public int SoMon { get; set; }
    public int DangBan { get; set; }
    public int HetMon { get; set; }
}
