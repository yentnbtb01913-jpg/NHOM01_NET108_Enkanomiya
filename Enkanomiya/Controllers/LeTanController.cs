using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
namespace QuanLyNhaHangMVC.Controllers;

// Nghiệp vụ Lễ tân: sổ đặt chỗ, xếp bàn, đặt món trước, nhận bàn, hủy đặt chỗ.
// Lễ tân KHÔNG thu tiền: chỉ ghi "tiền cọc yêu cầu"; Thu ngân thu cọc thực tế trong ca.
// Thu ngân được mở Sổ đặt chỗ ở chế độ chỉ xem (menu 3 gạch); mọi thao tác ghi chỉ dành cho Lễ tân, Quản lý.
[Authorize(Roles="LeTan,QuanLy,ThuNgan")]
public class LeTanController(NhaHangDbContext db):CoSoController
{
    private static readonly JsonSerializerOptions DocJson = new() { PropertyNameCaseInsensitive = true };

    // Màn hình chính với 3 tab. Lọc ngày/trạng thái bằng SQL, lọc tên/SĐT bằng TimKiemUtil (bỏ dấu).
    public async Task<IActionResult> Index(string? tab,string? thoiGian,string? trangThai,string? tim)
    {
        var trang=new LeTanTrang
        {
            Tab=tab is "cho-xep" or "sap-den"?tab:"so",
            ThoiGian=string.IsNullOrEmpty(thoiGian)?"tu-hom-nay":thoiGian,
            TrangThai=trangThai,
            TuKhoa=TimKiemUtil.ChuanHoaTuKhoa(tim)
        };
        var homNay=DateTime.Today;
        var bayGio=DateTime.Now;
        var q=db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn).Include(x=>x.ChiTietMon).ThenInclude(x=>x.MonAn).AsQueryable();
        if(trang.Tab=="cho-xep")
        {
            // Gồm cả đơn khách tự đặt trên website và đơn Lễ tân nhập chưa có bàn.
            q=q.Where(x=>x.TrangThai=="Chờ xếp bàn");
        }
        else if(trang.Tab=="sap-den")
        {
            // Khách đã có bàn, giờ đến trong 24 giờ tới hoặc đã trễ không quá 3 giờ.
            var tu=bayGio.AddHours(-3);var den=bayGio.AddHours(24);
            q=q.Where(x=>x.TrangThai=="Đã xếp bàn"&&x.GioDen>tu&&x.GioDen<den);
        }
        else
        {
            q=trang.ThoiGian switch
            {
                "hom-nay"=>q.Where(x=>x.GioDen>=homNay&&x.GioDen<homNay.AddDays(1)),
                "ngay-mai"=>q.Where(x=>x.GioDen>=homNay.AddDays(1)&&x.GioDen<homNay.AddDays(2)),
                "7-ngay"=>q.Where(x=>x.GioDen>=homNay&&x.GioDen<homNay.AddDays(7)),
                "tat-ca"=>q,
                _=>q.Where(x=>x.GioDen>=homNay)
            };
            if(!string.IsNullOrEmpty(trangThai))q=q.Where(x=>x.TrangThai==trangThai);
        }
        // Giới hạn số dòng để màn hình không bị chậm khi dữ liệu nhiều năm.
        var ds=await q.OrderBy(x=>x.GioDen).Take(1000).ToListAsync();
        trang.DanhSach=TimKiemUtil.LocDanhSach(ds,trang.TuKhoa,x=>x.KhachHang?.Ten,x=>x.KhachHang?.DienThoai);

        var tuSapDen=bayGio.AddHours(-3);var denSapDen=bayGio.AddHours(24);
        trang.SoChoXepBan=await db.DatChos.CountAsync(x=>x.TrangThai=="Chờ xếp bàn");
        trang.SoSapDen=await db.DatChos.CountAsync(x=>x.TrangThai=="Đã xếp bàn"&&x.GioDen>tuSapDen&&x.GioDen<denSapDen);
        trang.ThucDon=await db.MonAns.AsNoTracking().Where(x=>x.DangBan&&!x.NgungBan&&!x.KhongHienThiTrenThucDon)
            .OrderBy(x=>x.Nhom).ThenBy(x=>x.ThuTuHienThi).ThenBy(x=>x.Ten).ToListAsync();
        // Khách quá giờ hẹn chưa đến: đếm trên toàn bộ phiếu còn mở trong 24 giờ qua, không phụ thuộc bộ lọc.
        trang.QuyDinh=await QuyDinhGiuBanUtil.TaiAsync(db);
        var tuQuaGio=bayGio.AddDays(-1);
        var dsConMo=await db.DatChos.AsNoTracking()
            .Where(x=>(x.TrangThai=="Chờ xếp bàn"||x.TrangThai=="Đã xếp bàn")&&x.GioDen>tuQuaGio&&x.GioDen<bayGio).ToListAsync();
        trang.SoQuaGio=dsConMo.Count(x=>trang.QuyDinh.Xet(x,bayGio).QuaGioChoBao);
        return View(trang);
    }

    // Gợi ý khách hàng cũ khi gõ tên hoặc số điện thoại trong popup Đặt chỗ.
    [HttpGet]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> GoiYKhach(string? tim)
    {
        var tuKhoa=TimKiemUtil.ChuanHoaTuKhoa(tim,60);
        if(tuKhoa.Length<2)return Json(Array.Empty<object>());
        var dsKhach=await db.KhachHangs.AsNoTracking().OrderByDescending(x=>x.Id).Take(3000).ToListAsync();
        var ketQua=TimKiemUtil.LocDanhSach(dsKhach,tuKhoa,x=>x.Ten,x=>x.DienThoai).Take(8)
            .Select(x=>new{ten=x.Ten,sdt=x.DienThoai??""});
        return Json(ketQua);
    }

    // Thêm mới (id = null) hoặc thay đổi một đặt chỗ từ popup Đặt chỗ.
    // Sửa được tên, SĐT, giờ, số người, bàn, món, yêu cầu và tiền cọc yêu cầu.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> Luu(int? id,string khach,string sdt,DateTime ngay,TimeSpan gio,int soNguoi,int? banId,
        string? yeuCau,decimal tienCocYeuCau,string? monJson)
    {
        var gioDen=ngay.Date.Add(gio);
        var loi=KiemTraThongTin(khach,sdt,soNguoi,tienCocYeuCau);
        if(loi!=null)return LoiGiuForm(loi);

        DatCho? dat=null;
        if(id.HasValue)
        {
            dat=await db.DatChos.Include(x=>x.ChiTietMon).FirstOrDefaultAsync(x=>x.Id==id);
            if(dat==null)return NotFound();
            if(dat.TrangThai is "Đã hủy" or "Đã nhận bàn")return Loi($"Phiếu đang ở trạng thái \"{dat.TrangThai}\", không thể thay đổi.");
        }
        // Không nhận giờ đến đã qua quá 15 phút để tránh nhập nhầm ngày.
        if((dat==null||dat.GioDen!=gioDen)&&gioDen<DateTime.Now.AddMinutes(-15))return LoiGiuForm("Giờ đến đã qua. Vui lòng kiểm tra lại ngày và giờ.");
        // Chỉ kiểm tra khung giữ bàn khi đổi bàn hoặc đổi giờ, để sửa tên/SĐT/món không bị chặn oan.
        if(banId.HasValue&&(dat==null||dat.BanAnId!=banId||dat.GioDen!=gioDen))
        {
            var banBan=await SoDoUtil.KiemTraBanBanAsync(db,banId.Value,gioDen,dat?.Id);
            if(banBan!=null)return LoiGiuForm(banBan);
        }
        var dsMon=DocMon(monJson,out var loiMon);
        if(loiMon!=null)return LoiGiuForm(loiMon);

        var khachHang=await LayHoacTaoKhach(khach,sdt);
        var laMoi=dat==null;
        dat??=new DatCho{NguonDat="Lễ tân"};
        dat.KhachHangId=khachHang.Id;
        dat.GioDen=gioDen;
        dat.SoNguoi=soNguoi;
        dat.BanAnId=banId;
        dat.YeuCau=(yeuCau??"").Trim();
        dat.TienCocYeuCau=tienCocYeuCau;
        dat.TrangThai=banId.HasValue?"Đã xếp bàn":"Chờ xếp bàn";
        if(laMoi)db.DatChos.Add(dat);
        var ghiChuThem="";
        // Món đã gửi Bếp/Bar thì khóa, tránh lệch giữa phiếu đặt và hàng chờ chế biến.
        if(dat.DaGuiBep)ghiChuThem=" Món đặt trước đã gửi Bếp/Bar nên giữ nguyên.";
        else await GhiMon(dat,dsMon!);
        // Đơn Đặt trước đã gửi bếp đi theo bàn mới của phiếu.
        var donDatTruoc=dat.Id==0?null:await db.DonHangs.FirstOrDefaultAsync(x=>x.DatChoId==dat.Id&&x.TrangThai=="Đặt trước");
        if(donDatTruoc!=null){donDatTruoc.BanAnId=dat.BanAnId;donDatTruoc.SoNguoi=dat.SoNguoi;donDatTruoc.KhachHangId=dat.KhachHangId;}
        KhoUtil.GhiNhatKy(db,NhanVienId,"LeTan",(laMoi?"Thêm":"Sửa")+$" đặt chỗ {khachHang.Ten} lúc {gioDen:dd/MM HH:mm}");
        await db.SaveChangesAsync();
        return QuayLai((laMoi?"Đã thêm đặt chỗ.":"Đã cập nhật đặt chỗ.")+ghiChuThem);
    }

    // Xếp hoặc đổi bàn từ popup sơ đồ; kiểm tra khung giữ bàn theo quy định Quản lý thiết lập.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> XepBan(int id,int banId)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        if(dat.TrangThai is "Đã hủy" or "Đã nhận bàn")return Loi($"Phiếu đang ở trạng thái \"{dat.TrangThai}\", không thể xếp bàn.");
        var banBan=await SoDoUtil.KiemTraBanBanAsync(db,banId,dat.GioDen,dat.Id);
        if(banBan!=null)return Loi(banBan);
        dat.BanAnId=banId;
        dat.TrangThai="Đã xếp bàn";
        var donDatTruoc=await db.DonHangs.FirstOrDefaultAsync(x=>x.DatChoId==id&&x.TrangThai=="Đặt trước");
        if(donDatTruoc!=null)donDatTruoc.BanAnId=banId;
        var ban=await db.BanAns.FindAsync(banId);
        KhoUtil.GhiNhatKy(db,NhanVienId,"LeTan",$"Xếp bàn {ban?.SoBan} cho đặt chỗ #{id}");
        await db.SaveChangesAsync();
        return QuayLai($"Đã xếp bàn {ban?.SoBan}.");
    }

    // Lưu món đặt trước từ nút "Đặt món" trên dòng.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> LuuMon(int id,string? monJson)
    {
        var dat=await db.DatChos.Include(x=>x.ChiTietMon).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.DaGuiBep||dat.TrangThai is "Đã hủy" or "Đã nhận bàn")return Loi("Món đặt trước đã gửi Bếp/Bar hoặc phiếu đã đóng, không thể sửa.");
        var dsMon=DocMon(monJson,out var loiMon);
        if(loiMon!=null)return Loi(loiMon);
        await GhiMon(dat,dsMon!);
        await db.SaveChangesAsync();
        return QuayLai(dsMon!.Count==0?"Đã xóa món đặt trước.":$"Đã lưu {dsMon.Count} món đặt trước.");
    }

    // Gửi món đặt trước vào hàng chờ của Bếp/Bar.
    // Đơn hàng tạo ra ở trạng thái "Đặt trước": bàn KHÔNG hiện là đang phục vụ cho đến khi khách nhận bàn.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> GuiBep(int id)
    {
        var dat=await db.DatChos.Include(x=>x.ChiTietMon).ThenInclude(x=>x.MonAn).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.DaGuiBep)return Loi("Món đặt trước đã được gửi Bếp/Bar.");
        if(dat.TrangThai!="Đã xếp bàn"||!dat.BanAnId.HasValue)return Loi("Cần xếp bàn trước khi gửi Bếp/Bar.");
        if(!dat.ChiTietMon.Any())return Loi("Phiếu chưa có món đặt trước.");
        var hetMon=dat.ChiTietMon.Where(x=>x.MonAn.HetMon||!x.MonAn.DangBan||x.MonAn.NgungBan).Select(x=>x.MonAn.Ten).ToList();
        if(hetMon.Count>0)return Loi("Món đã hết hoặc ngừng bán: "+string.Join(", ",hetMon)+".");
        var order=await db.DonHangs.FirstOrDefaultAsync(x=>x.DatChoId==id&&x.TrangThai!="Đã hủy");
        if(order==null)
        {
            order=new DonHang
            {
                Ma=$"DC{DateTime.Now:MMddHHmmss}{id}",DatChoId=id,KhachHangId=dat.KhachHangId,BanAnId=dat.BanAnId,
                SoNguoi=dat.SoNguoi,NhanVienId=NhanVienId,TrangThai="Đặt trước"
            };
            db.DonHangs.Add(order);
            await db.SaveChangesAsync();
        }
        foreach(var x in dat.ChiTietMon)
        {
            db.ChiTietDons.Add(new ChiTietDon
            {
                DonHangId=order.Id,MonAnId=x.MonAnId,SoLuong=x.SoLuong,DonGia=x.MonAn.Gia,GhiChu=x.GhiChu,
                TrangThai="Chờ chế biến",GuiBepLuc=DateTime.Now
            });
        }
        dat.DaGuiBep=true;
        KhoUtil.GhiNhatKy(db,NhanVienId,"LeTan",$"Gửi Bếp/Bar món đặt trước của đặt chỗ #{id}");
        await db.SaveChangesAsync();
        return QuayLai("Đã gửi món đặt trước vào hàng chờ chế biến của Bếp/Bar.");
    }

    // Khách đến: chuyển phiếu sang "Đã nhận bàn", ghi giờ thực tế và mở Order phục vụ.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> NhanBan(int id,int? banMoiId)
    {
        var dat=await db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn).FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        if(dat.TrangThai is "Đã hủy" or "Đã nhận bàn")return Loi($"Phiếu đang ở trạng thái \"{dat.TrangThai}\", không thể nhận bàn.");
        if(!dat.BanAnId.HasValue)return Loi("Cần xếp bàn trước khi nhận bàn.");
        var bayGio=DateTime.Now;
        var tinhTrang=(await QuyDinhGiuBanUtil.TaiAsync(db)).Xet(dat,bayGio);
        if(banMoiId.HasValue&&banMoiId!=dat.BanAnId)
        {
            // Khách đến sau khi bàn đã nhả: Lễ tân chọn bàn khác ngay lúc nhận bàn.
            var banBanMoi=await SoDoUtil.KiemTraBanBanAsync(db,banMoiId.Value,bayGio,dat.Id);
            if(banBanMoi!=null)return Loi(banBanMoi);
            dat.BanAnId=banMoiId;
            dat.BanAn=await db.BanAns.FindAsync(banMoiId.Value);
        }
        else if(tinhTrang.DaNhaBan)
        {
            // Bàn đã nhả có thể đã có khách khác hoặc đặt chỗ khác: kiểm tra lại ở thời điểm hiện tại.
            var banBanCu=await SoDoUtil.KiemTraBanBanAsync(db,dat.BanAnId.Value,bayGio,dat.Id);
            if(banBanCu!=null)return Loi($"Bàn {dat.BanAn?.SoBan} đã được nhả và không còn trống. Hãy chọn bàn khác cho khách.");
        }
        // Bàn còn khách cũ (Order khác chưa thanh toán) thì phải đổi bàn trước.
        // Tính cả bàn đang được ghép vào Order khác (GhepOrderUtil).
        var banDangCoKhach=await GhepOrderUtil.DonChiemBan(db).AnyAsync(x=>x.BanAnId==dat.BanAnId&&x.DatChoId!=id);
        if(banDangCoKhach)return Loi($"Bàn {dat.BanAn?.SoBan} vẫn còn khách đang phục vụ. Hãy xếp bàn khác cho khách.");
        dat.TrangThai="Đã nhận bàn";
        dat.NhanBanLuc=DateTime.Now;
        var order=await db.DonHangs.FirstOrDefaultAsync(x=>x.DatChoId==id&&x.TrangThai!="Đã hủy");
        if(order==null)
        {
            db.DonHangs.Add(new DonHang
            {
                Ma=$"DC{DateTime.Now:MMddHHmmss}{id}",DatChoId=id,KhachHangId=dat.KhachHangId,BanAnId=dat.BanAnId,
                SoNguoi=dat.SoNguoi,NhanVienId=NhanVienId,TrangThai="Đang phục vụ"
            });
        }
        else if(order.TrangThai=="Đặt trước")
        {
            // Đơn đặt trước trở thành Order phục vụ thật khi khách ngồi vào bàn.
            order.TrangThai="Đang phục vụ";order.BanAnId=dat.BanAnId;order.SoNguoi=dat.SoNguoi;order.TaoLuc=DateTime.Now;
        }
        KhoUtil.GhiNhatKy(db,NhanVienId,"LeTan",$"Nhận bàn {dat.BanAn?.SoBan} cho đặt chỗ #{id}");
        await db.SaveChangesAsync();
        return QuayLai($"Khách {dat.KhachHang?.Ten} đã nhận bàn {dat.BanAn?.SoBan} lúc {dat.NhanBanLuc:HH:mm}. Order phục vụ đã mở.");
    }

    // Hủy đặt chỗ. Nếu đã thu cọc: mặc định GIỮ CỌC; chọn hoàn cọc thì chuyển Thu ngân xử lý.
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Roles="LeTan,QuanLy")]
    public async Task<IActionResult> Huy(int id,string? lyDo,string? xuLyCoc)
    {
        var dat=await db.DatChos.FindAsync(id);
        if(dat==null)return NotFound();
        if(dat.TrangThai is "Đã hủy" or "Đã nhận bàn")return Loi($"Phiếu đang ở trạng thái \"{dat.TrangThai}\", không thể hủy.");
        var lyDoGon=string.IsNullOrWhiteSpace(lyDo)?"Khách báo hủy":lyDo.Trim();
        if(lyDoGon.Length>250)lyDoGon=lyDoGon[..250];
        dat.TrangThai="Đã hủy";
        dat.LyDoHuy=lyDoGon;
        var thongBaoCoc="";
        if(dat.TienCoc>0)
        {
            dat.XuLyCoc=xuLyCoc=="Hoàn cọc"?"Chờ hoàn cọc":"Giữ cọc";
            thongBaoCoc=dat.XuLyCoc=="Giữ cọc"
                ?$" Nhà hàng giữ {dat.TienCoc:N0} đ tiền cọc."
                :$" Đã chuyển yêu cầu hoàn {dat.TienCoc:N0} đ cho Thu ngân.";
        }
        // Món đã gửi bếp nhưng chưa làm xong thì hủy theo phiếu.
        var order=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.DatChoId==id&&x.TrangThai=="Đặt trước");
        if(order!=null)
        {
            order.TrangThai="Đã hủy";order.LyDoHuy="Hủy đặt chỗ: "+lyDoGon;
            foreach(var ct in order.ChiTiets.Where(x=>x.TrangThai!="Đã xong"&&x.TrangThai!="Đã hủy"))
            {
                ct.TrangThai="Đã hủy";ct.LyDoHuy="Khách hủy đặt chỗ";
            }
        }
        KhoUtil.GhiNhatKy(db,NhanVienId,"LeTan",$"Hủy đặt chỗ #{id}: {lyDoGon}");
        await db.SaveChangesAsync();
        return QuayLai("Đã hủy đặt chỗ."+thongBaoCoc);
    }

    // Trang xem trước phiếu đặt chỗ; người dùng tự bấm In trên trang này.
    public async Task<IActionResult> In(int id)
    {
        var dat=await db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn).Include(x=>x.ChiTietMon).ThenInclude(x=>x.MonAn)
            .FirstOrDefaultAsync(x=>x.Id==id);
        if(dat==null)return NotFound();
        ViewBag.NhaHang=await db.CauHinhNhaHangs.AsNoTracking().FirstOrDefaultAsync();
        return View(dat);
    }

    // ===== Hàm phụ =====

    // Kiểm tra thông tin bắt buộc của phiếu đặt chỗ.
    private static string? KiemTraThongTin(string? khach,string? sdt,int soNguoi,decimal tienCocYeuCau)
    {
        if(string.IsNullOrWhiteSpace(khach))return "Vui lòng nhập tên khách hàng.";
        if(khach.Trim().Length>100)return "Tên khách hàng tối đa 100 ký tự.";
        var so=new string((sdt??"").Where(char.IsDigit).ToArray());
        if(so.Length is <9 or >11)return "Số điện thoại phải có 9 đến 11 chữ số.";
        if(soNguoi is <1 or >500)return "Số người phải từ 1 đến 500.";
        if(tienCocYeuCau<0)return "Tiền cọc yêu cầu không được âm.";
        return null;
    }

    // Tìm khách theo số điện thoại; có rồi thì cập nhật tên theo lần nhập mới nhất.
    private async Task<KhachHang> LayHoacTaoKhach(string ten,string sdt)
    {
        var so=new string(sdt.Where(char.IsDigit).ToArray());
        var khach=await db.KhachHangs.FirstOrDefaultAsync(x=>x.DienThoai==so);
        if(khach==null)
        {
            khach=new KhachHang{Ten=ten.Trim(),DienThoai=so};
            await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.GanMaNeuThieuAsync(db,khach);
            db.KhachHangs.Add(khach);
            await db.SaveChangesAsync();
        }
        else khach.Ten=ten.Trim();
        return khach;
    }

    // Đọc danh sách món gửi lên dạng JSON và kiểm tra giới hạn.
    private static List<MonDatTruocGui>? DocMon(string? monJson,out string? loi)
    {
        loi=null;
        if(string.IsNullOrWhiteSpace(monJson))return [];
        List<MonDatTruocGui>? ds;
        try{ds=JsonSerializer.Deserialize<List<MonDatTruocGui>>(monJson,DocJson);}
        catch(JsonException){loi="Danh sách món không hợp lệ.";return null;}
        ds??=[];
        if(ds.Count>100){loi="Tối đa 100 món cho một đặt chỗ.";return null;}
        if(ds.Any(x=>x.SoLuong is <1 or >999)){loi="Số lượng món phải từ 1 đến 999.";return null;}
        if(ds.Any(x=>(x.GhiChu?.Length??0)>250)){loi="Ghi chú món tối đa 250 ký tự.";return null;}
        return ds;
    }

    // Thay toàn bộ món đặt trước của phiếu bằng danh sách mới.
    private async Task GhiMon(DatCho dat,List<MonDatTruocGui> dsMon)
    {
        var cacMa=dsMon.Select(x=>x.MonId).Distinct().ToList();
        var monHopLe=await db.MonAns.Where(x=>cacMa.Contains(x.Id)&&x.DangBan&&!x.NgungBan).ToDictionaryAsync(x=>x.Id);
        db.ChiTietDatChos.RemoveRange(dat.ChiTietMon);
        dat.ChiTietMon=[];
        // Gộp cùng món + cùng ghi chú để phiếu gọn.
        foreach(var nhom in dsMon.Where(x=>monHopLe.ContainsKey(x.MonId)).GroupBy(x=>new{x.MonId,GhiChu=(x.GhiChu??"").Trim()}))
        {
            var dong=new ChiTietDatCho
            {
                DatCho=dat,DatChoId=dat.Id,MonAnId=nhom.Key.MonId,SoLuong=Math.Min(999,nhom.Sum(x=>x.SoLuong)),
                GhiChu=nhom.Key.GhiChu.Length==0?null:nhom.Key.GhiChu
            };
            dat.ChiTietMon.Add(dong);
            db.ChiTietDatChos.Add(dong);
        }
        // Giữ bản tóm tắt dạng chữ cho dữ liệu cũ và màn hình khác còn đọc cột này.
        dat.MonDatTruoc=string.Join(", ",dat.ChiTietMon.Select(x=>$"{monHopLe[x.MonAnId].Ten} × {x.SoLuong}"));
        if(dat.MonDatTruoc.Length>1000)dat.MonDatTruoc=dat.MonDatTruoc[..1000];
    }

    // Báo lỗi nghiệp vụ bằng thông báo và quay lại màn hình đang đứng.
    private IActionResult Loi(string noiDung)
    {
        TempData["Loi"]=noiDung;
        return QuayLai();
    }

    // Lỗi khi lưu popup Đặt chỗ: giữ lại đúng dữ liệu Lễ tân vừa nhập để trang mở lại popup,
    // Lễ tân sửa chỗ sai rồi lưu tiếp, không phải nhập lại từ đầu.
    private IActionResult LoiGiuForm(string noiDung)
    {
        var f=Request.Form;
        string? Lay(string ten)=>f.TryGetValue(ten,out var v)?v.ToString():null;
        var nhan="";
        if(int.TryParse(Lay("banId"),out var banId))
        {
            var ban=db.BanAns.Find(banId);
            if(ban!=null)nhan=$"Bàn {ban.SoBan} · Tầng {ban.Tang} · {ban.SoCho} chỗ";
        }
        TempData["LtDatChoNhapLai"]=JsonSerializer.Serialize(new
        {
            id=Lay("id"),khach=Lay("khach"),sdt=Lay("sdt"),ngay=Lay("ngay"),gio=Lay("gio"),soNguoi=Lay("soNguoi"),
            banId=Lay("banId"),ban=nhan,yeuCau=Lay("yeuCau"),tienCocYeuCau=Lay("tienCocYeuCau"),monJson=Lay("monJson")
        });
        return Loi(noiDung);
    }
}
