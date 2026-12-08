using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Util;
using QuanLyNhaHangMVC.Util.BanHang;
namespace QuanLyNhaHangMVC.Controllers;
[Authorize(Roles="PhucVu,QuanLy")]
public class PhucVuController(NhaHangDbContext db):CoSoController
{
    // Màn hình chính của Phục vụ: danh sách thẻ Order đang có (do Lễ tân nhận bàn hoặc Phục vụ tự thêm).
    // Mở một Order (donId) hoặc tạo Order mới (taoMoi) thì chuyển sang màn hình gọi món kiểu máy bán hàng.
    public async Task<IActionResult> Index(int? donId,string? tim,bool taoMoi=false,int? banId=null)
    {
        var q=db.DonHangs.Include(x=>x.BanAn).ThenInclude(x=>x!.KhuVucLienKet).Include(x=>x.NhanVien).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn).Where(x=>x.TrangThai!="Đã thanh toán" && x.TrangThai!="Đã hủy" && x.TrangThai!="Đặt trước" && x.TrangThai!="Đã ghép");
        if(!string.IsNullOrWhiteSpace(tim))q=q.Where(x=>x.Ma.Contains(tim)||(x.BanAn!=null && x.BanAn.SoBan.ToString()==tim));
        var danhSachDon=await q.OrderByDescending(x=>x.TaoLuc).ToListAsync();
        var danhSachMon=await db.MonAns.Where(x=>x.DangBan&&!x.NgungBan&&!x.KhongHienThiTrenThucDon).OrderBy(x=>x.Nhom).ThenBy(x=>x.Ten).ToListAsync();
        var danhSachBan=await db.BanAns.OrderBy(x=>x.Tang).ThenBy(x=>x.SoBan).ToListAsync();
        var danhSachDatCho=await db.DatChos.Include(x=>x.KhachHang).Include(x=>x.BanAn)
            .Where(x=>x.TrangThai=="Đã xếp bàn"||x.TrangThai=="Chờ xếp bàn").OrderBy(x=>x.GioDen).ToListAsync();
        var moHinh=new PhucVuPos
        {
            DanhSachDon=danhSachDon,
            DonHienTai=donId.HasValue?danhSachDon.FirstOrDefault(x=>x.Id==donId):null,
            DanhSachMon=danhSachMon,
            DanhSachBan=danhSachBan,
            DanhSachDatCho=danhSachDatCho
        };
        // Bàn của các Order đã ghép vào từng Order chính, để hiện "Bàn 2 + 8".
        ViewBag.BanGhep=await GhepOrderUtil.LayBanGhepAsync(db,danhSachDon.Select(x=>x.Id));
        // Số phút cho phép hủy món sau khi gửi Bếp/Bar (Chức năng nhân viên › Phục vụ).
        ViewBag.PhutHuyMon=await HuyMonUtil.LayPhutAsync(db);
        if(!donId.HasValue&&!taoMoi)return View(moHinh);
        // Bàn được chọn sẵn khi mở Order mới từ sơ đồ.
        ViewBag.BanChon=banId;
        // Cột nhóm món bên trái màn hình gọi món, theo thứ tự Quản lý đặt tại Danh mục › Nhóm món.
        await NhomMonUtil.DongBoTuThucDonAsync(db);
        ViewBag.DsNhomMon=await NhomMonUtil.LayDanhSachTenAsync(db);
        return View("Order",moHinh);
    }
    // Sau thao tác từ thẻ Order ở danh sách thì quay lại danh sách, còn lại giữ màn hình gọi món.
    private IActionResult QuayVe(int id)=>!Request.HasFormContentType ? RedirectToAction(nameof(Index),new{donId=id})
        : Request.Form["traVe"]=="danh-sach" ? RedirectToAction(nameof(Index))
        : Request.Form["traVe"]=="tra-mon" ? RedirectToAction(nameof(TraMon))
        : RedirectToAction(nameof(Index),new{donId=id});
    // Hiển thị sơ đồ bàn theo trạng thái và khu vực.
    public async Task<IActionResult> SoDo()
    {
        ViewBag.BanAns=await db.BanAns.OrderBy(x=>x.Tang).ThenBy(x=>x.SoBan).ToListAsync();
        ViewBag.BanDangDung=await GhepOrderUtil.DonChiemBan(db).Select(x=>x.BanAnId!.Value).ToListAsync();
        return View();
    }
    // Hiển thị các món đã chế biến xong để nhân viên phục vụ xác nhận mang ra bàn.
    public async Task<IActionResult> TraMon()
    {
        // Order có món Bếp/Bar đã làm xong nhưng chưa mang ra đủ; order có món xong sớm nhất đứng đầu.
        var danhSachDon=await db.DonHangs.Include(x=>x.BanAn).ThenInclude(x=>x!.KhuVucLienKet).Include(x=>x.ChiTiets).ThenInclude(x=>x.MonAn)
            .Where(x=>(x.TrangThai=="Đang phục vụ"||x.TrangThai=="Chờ thanh toán")&&x.ChiTiets.Any(d=>d.TrangThai=="Đã xong"&&d.DaTra<d.SoLuong))
            .ToListAsync();
        danhSachDon=danhSachDon.OrderBy(x=>x.ChiTiets.Where(d=>d.TrangThai=="Đã xong"&&d.DaTra<d.SoLuong).Min(d=>d.HoanThanhLuc)).ToList();
        return View(danhSachDon);
    }
    // Giữ mọi thao tác trong cùng giao diện POS thay vì mở trang chi tiết cũ.
    public async Task<IActionResult> ChiTiet(int id)
    {
        return await db.DonHangs.AnyAsync(x=>x.Id==id)
            ? RedirectToAction(nameof(Index),new{donId=id})
            : NotFound();
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Tạo mới nghiệp vụ theo dữ liệu đầu vào đã kiểm tra.
    public async Task<IActionResult> Tao(int? banId,int soNguoi,bool mangVe)
    {
        if(!mangVe && !banId.HasValue){TempData["Loi"]="Phải chọn bàn hoặc chọn mang về.";return RedirectToAction("Index");}
        // Thiết lập hệ thống › Bán hàng: bắt buộc chọn bàn khi lập order (không cho order mang về / không bàn).
        if(mangVe&&await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatAsync(db,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatBuocChonBan))
        {
            TempData["Loi"]="Thiết lập hệ thống bắt buộc chọn bàn khi lập order (không lập order mang về).";
            return RedirectToAction(nameof(Index));
        }
        if(banId.HasValue && await GhepOrderUtil.DonChiemBan(db).AnyAsync(x=>x.BanAnId==banId))
        {
            TempData["Loi"]="Bàn đang có order. Hãy sửa order hiện tại.";
            return RedirectToAction("Index");
        }
        var don=new DonHang
        {
            Ma="S"+DateTime.Now.ToString("MMddHHmmss"),BanAnId=mangVe?null:banId,SoNguoi=Math.Max(1,soNguoi),MangVe=mangVe,NhanVienId=NhanVienId
        }
        ;
        db.DonHangs.Add(don);await db.SaveChangesAsync();TempData["ThongBao"]="Đã tạo Order mới.";return RedirectToAction(nameof(Index),new{donId=don.Id});
    }

    [HttpPost,ValidateAntiForgeryToken]
    // Lưu nháp POS gồm bàn, số khách và các món đã chọn thành một Order thực tế.
    public async Task<IActionResult> TaoTuPos(int? banId,int soNguoi,bool mangVe,List<DongPos>? danhSachMon,bool guiBep,bool taoMoi)
    {
        var cacDong=danhSachMon?.Where(x=>x.SoLuong>0).ToList()??[];
        if(cacDong.Count==0)
        {
            TempData["Loi"]="Cần chọn ít nhất một món trước khi cất Order.";
            return RedirectToAction(nameof(Index));
        }
        // Thiết lập hệ thống › Bán hàng: bắt buộc chọn bàn khi lập order (không cho order mang về / không bàn).
        if(mangVe&&await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatAsync(db,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatBuocChonBan))
        {
            TempData["Loi"]="Thiết lập hệ thống bắt buộc chọn bàn khi lập order (không lập order mang về).";
            return RedirectToAction(nameof(Index));
        }
        if(!mangVe&&!banId.HasValue)
        {
            TempData["Loi"]="Phải chọn bàn hoặc chọn hình thức mang về.";
            return RedirectToAction(nameof(Index));
        }
        if(banId.HasValue&&await GhepOrderUtil.DonChiemBan(db).AnyAsync(x=>x.BanAnId==banId))
        {
            TempData["Loi"]="Bàn đang có Order. Hãy mở Order hiện tại để gọi thêm món.";
            return RedirectToAction(nameof(Index));
        }
        var cacMaMon=cacDong.Where(x=>x.MonId.HasValue).Select(x=>x.MonId!.Value).Distinct().ToList();
        var monTheoId=await db.MonAns.Where(x=>cacMaMon.Contains(x.Id)).ToDictionaryAsync(x=>x.Id);
        var dongHopLe=new List<(MonAn mon,int soLuong,string ghiChu)>();
        var monTuDo=new List<MonAn>();
        foreach(var dong in cacDong)
        {
            if(dong.SoLuong is < 1 or > 99)
            {
                TempData["Loi"]="Số lượng món phải từ 1 đến 99.";
                return RedirectToAction(nameof(Index));
            }
            if(dong.MonId.HasValue)
            {
                if(!monTheoId.TryGetValue(dong.MonId.Value,out var mon)||!mon.DangBan||mon.NgungBan||mon.HetMon||mon.KhongHienThiTrenThucDon)
                {
                    TempData["Loi"]="Một món đã chọn không còn được phép bán.";
                    return RedirectToAction(nameof(Index));
                }
                dongHopLe.Add((mon,dong.SoLuong,dong.GhiChu?.Trim()??""));
                continue;
            }
            if(string.IsNullOrWhiteSpace(dong.TenMon)||dong.DonGia<0)
            {
                TempData["Loi"]="Món khác cần có tên và đơn giá hợp lệ.";
                return RedirectToAction(nameof(Index));
            }
            var monKhac=new MonAn
            {
                Ten=dong.TenMon.Trim(),Gia=dong.DonGia,Nhom="Khác",LoaiMon="Món khác",KhuCheBien="Bếp",DangBan=false
            };
            monTuDo.Add(monKhac);
            dongHopLe.Add((monKhac,dong.SoLuong,dong.GhiChu?.Trim()??""));
        }
        await using var giaoDich=await db.Database.BeginTransactionAsync();
        try
        {
            if(monTuDo.Count>0)
            {
                db.MonAns.AddRange(monTuDo);
                await db.SaveChangesAsync();
            }
            var don=new DonHang
            {
                Ma="S"+DateTime.Now.ToString("MMddHHmmss"),BanAnId=mangVe?null:banId,
                SoNguoi=Math.Clamp(soNguoi,1,99),MangVe=mangVe,NhanVienId=NhanVienId
            };
            db.DonHangs.Add(don);
            await db.SaveChangesAsync();
            foreach(var dong in dongHopLe)
            {
                db.ChiTietDons.Add(new ChiTietDon
                {
                    DonHangId=don.Id,MonAnId=dong.mon.Id,SoLuong=dong.soLuong,DonGia=dong.mon.Gia,
                    GhiChu=dong.ghiChu,TrangThai=guiBep?"Chờ chế biến":"Chưa gửi",GuiBepLuc=guiBep?DateTime.Now:null
                });
            }
            await db.SaveChangesAsync();
            await giaoDich.CommitAsync();
            TempData["ThongBao"]=guiBep?"Đã cất Order và gửi món đến Bếp/Bar.":"Đã cất Order.";
            if(taoMoi)return RedirectToAction(nameof(Index),new{taoMoi=true});
            return RedirectToAction(nameof(Index),new{donId=don.Id});
        }
        catch
        {
            await giaoDich.RollbackAsync();
            throw;
        }
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Thêm món ăn hoặc đồ uống vào Order hiện tại.
    public async Task<IActionResult> ThemMon(int id,int monId,int soLuong,string? ghiChu)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        var mon=await db.MonAns.FindAsync(monId);
        if(don==null||mon==null)return NotFound();
        if(mon.HetMon||!mon.DangBan||mon.NgungBan||mon.KhongHienThiTrenThucDon||soLuong<1||don.TrangThai is "Đã thanh toán" or "Đã hủy")return BadRequest("Không thể gọi món này.");
        var dong=don.ChiTiets.FirstOrDefault(x=>x.MonAnId==monId && x.TrangThai=="Chưa gửi" && x.GhiChu==(ghiChu??""));
        if(dong==null)db.ChiTietDons.Add(new ChiTietDon
        {
            DonHangId=id,MonAnId=monId,SoLuong=soLuong,DonGia=mon.Gia,GhiChu=ghiChu??""
        }
        );
        else dong.SoLuong+=soLuong;
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã thêm món vào Order.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Thêm món ngoài thực đơn vào một Order và không công khai món đó cho các Order sau.
    public async Task<IActionResult> ThemMonKhac(int id,string tenMon,decimal donGia,int soLuong,string? ghiChu)
    {
        var don=await db.DonHangs.FindAsync(id);
        if(don==null)return NotFound();
        if(don.TrangThai is "Đã thanh toán" or "Đã hủy"||string.IsNullOrWhiteSpace(tenMon)||donGia<0||soLuong is < 1 or > 99)
        {
            TempData["Loi"]="Thông tin món khác không hợp lệ hoặc Order đã đóng.";
            return QuayVe(id);
        }
        var mon=new MonAn { Ten=tenMon.Trim(),Gia=donGia,Nhom="Khác",LoaiMon="Món khác",KhuCheBien="Bếp",DangBan=false };
        db.MonAns.Add(mon);
        await db.SaveChangesAsync();
        db.ChiTietDons.Add(new ChiTietDon { DonHangId=id,MonAnId=mon.Id,SoLuong=soLuong,DonGia=mon.Gia,GhiChu=ghiChu?.Trim()??"" });
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã thêm món khác vào Order.";
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Cập nhật bàn, số khách và hình thức phục vụ của Order đang mở.
    public async Task<IActionResult> CapNhatThongTin(int id,int? banId,int soNguoi,bool mangVe)
    {
        var don=await db.DonHangs.FindAsync(id);
        if(don==null)return NotFound();
        if(don.TrangThai is "Đã thanh toán" or "Đã hủy")return BadRequest("Order đã đóng.");
        // Thiết lập hệ thống › Bán hàng: bắt buộc chọn bàn khi lập order (không cho order mang về / không bàn).
        if(mangVe&&await QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatAsync(db,QuanLyNhaHangMVC.Util.HeThong.ThietLapUtil.BatBuocChonBan))
        {
            TempData["Loi"]="Thiết lập hệ thống bắt buộc chọn bàn khi lập order (không lập order mang về).";
            return QuayVe(id);
        }
        if(!mangVe&&!banId.HasValue)
        {
            TempData["Loi"]="Phải chọn bàn hoặc chọn hình thức mang về.";
            return QuayVe(id);
        }
        if(banId.HasValue&&await GhepOrderUtil.DonChiemBan(db).AnyAsync(x=>x.Id!=id&&x.BanAnId==banId))
        {
            TempData["Loi"]="Bàn đang có Order khác.";
            return QuayVe(id);
        }
        don.BanAnId=mangVe?null:banId;
        don.MangVe=mangVe;
        don.SoNguoi=Math.Clamp(soNguoi,1,99);
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã cập nhật thông tin phục vụ.";
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Điều chỉnh món trong Order khi trạng thái cho phép.
    public async Task<IActionResult> CapNhatMon(int id,int dongId,int soLuong,string? ghiChu)
    {
        var dong=await db.ChiTietDons.FirstOrDefaultAsync(x=>x.Id==dongId && x.DonHangId==id);
        if(dong==null)return NotFound();if(dong.TrangThai!="Chưa gửi"||soLuong<1)return BadRequest("Chỉ được sửa món chưa gửi bếp.");
        dong.SoLuong=soLuong;dong.GhiChu=ghiChu;await db.SaveChangesAsync();TempData["ThongBao"]="Đã cập nhật món chưa gửi Bếp/Bar.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Hủy món có lý do và thông báo bộ phận liên quan.
    public async Task<IActionResult> HuyMon(int id,int dongId,string lyDo)
    {
        var dong=await db.ChiTietDons.FirstOrDefaultAsync(x=>x.Id==dongId&&x.DonHangId==id);
        if(dong==null)return NotFound();
        var trangThaiDon=await db.DonHangs.Where(x=>x.Id==id).Select(x=>x.TrangThai).FirstOrDefaultAsync();
        if (trangThaiDon is "Đã thanh toán" or "Đã hủy")
        {
            TempData["Loi"]="Không thể hủy món của Order đã đóng.";
            return QuayVe(id);
        }
        // Món đã gửi Bếp/Bar chỉ hủy được trong N phút; món đã xong hoặc đã ra bàn thì cấm (HuyMonUtil).
        var loiHuy=HuyMonUtil.LyDoKhongHuyMon(dong,await HuyMonUtil.LayPhutAsync(db),DateTime.Now);
        if (loiHuy!=null)
        {
            TempData["Loi"]=loiHuy;
            return QuayVe(id);
        }
        if (string.IsNullOrWhiteSpace(lyDo))
        {
            TempData["Loi"] = "Hủy món phải nhập hoặc chọn lý do.";
            return QuayVe(id);
        }
        dong.TrangThai="Đã hủy";
        dong.LyDoHuy=lyDo.Trim();
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã hủy món với lý do: " + dong.LyDoHuy;
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Chỉ gửi món chưa gửi đến khu chế biến liên quan.
    public async Task<IActionResult> GuiBep(int id)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();
        if(don.TrangThai is "Đã thanh toán" or "Đã hủy" or "Chờ thanh toán")
        {
            TempData["Loi"]="Order đã chuyển sang thanh toán hoặc đã đóng, không thể gửi món.";
            return QuayVe(id);
        }
        var changed=0;
        foreach(var d in don.ChiTiets.Where(x=>x.TrangThai=="Chưa gửi")){d.TrangThai="Chờ chế biến";d.GuiBepLuc=DateTime.Now;changed++;}
        if(changed==0){TempData["Loi"]="Không có món mới để gửi.";return QuayVe(id);}
        await db.SaveChangesAsync();TempData["ThongBao"]=$"Đã gửi {changed} món đến Bếp/Bar.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận món đã mang tới bàn để đồng bộ Chạy bàn.
    public async Task<IActionResult> TraMon(int id,int dongId,int soLuong)
    {
        var d=await db.ChiTietDons.FirstOrDefaultAsync(x=>x.Id==dongId && x.DonHangId==id);
        if(d==null)return NotFound();
        if(d.TrangThai!="Đã xong"||soLuong<1||soLuong>d.SoLuong-d.DaTra){TempData["Loi"]="Số lượng trả món phải từ 1 đến số phần còn lại.";return QuayVe(id);}
        d.DaTra+=soLuong;if(d.DaTra==d.SoLuong)d.TrangThai="Đã trả";
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã ghi nhận món mang ra bàn.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghi nhận số lượng đã gọi và số lượng khách trả lại.
    public async Task<IActionResult> KiemDo(int id,int dongId,int soLuongTraLai)
    {
        var d=await db.ChiTietDons.FirstOrDefaultAsync(x=>x.Id==dongId && x.DonHangId==id);
        if(d==null)return NotFound();
        var trangThaiDon=await db.DonHangs.Where(x=>x.Id==id).Select(x=>x.TrangThai).FirstOrDefaultAsync();
        if(trangThaiDon is "Đã thanh toán" or "Đã hủy")
        {
            TempData["Loi"]="Không được kiểm đồ sau khi Order đã đóng.";
            return QuayVe(id);
        }
        if(soLuongTraLai<0||soLuongTraLai>d.SoLuong)
        {
            TempData["Loi"]="Số lượng trả lại phải từ 0 đến số lượng đã gọi.";
            return QuayVe(id);
        }
        d.SoLuongTraLai=soLuongTraLai;
        await db.SaveChangesAsync();TempData["ThongBao"]="Đã cập nhật số lượng thực dùng.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Kiểm đồ cả Order trong một lần: traLai[dongId] = số lượng khách trả lại của từng món.
    public async Task<IActionResult> KiemDoNhieu(int id,Dictionary<int,int>? traLai)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();
        if(don.TrangThai is "Đã thanh toán" or "Đã hủy")
        {
            TempData["Loi"]="Không được kiểm đồ sau khi Order đã đóng.";
            return QuayVe(id);
        }
        foreach(var (dongId,soLuong) in traLai??[])
        {
            var dong=don.ChiTiets.FirstOrDefault(x=>x.Id==dongId);
            if(dong==null||dong.TrangThai=="Đã hủy")continue;
            if(soLuong<0||soLuong>dong.SoLuong)
            {
                TempData["Loi"]="Số lượng trả lại phải từ 0 đến số lượng đã gọi.";
                return QuayVe(id);
            }
            dong.SoLuongTraLai=soLuong;
        }
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã kiểm đồ Order #"+don.Ma+".";
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Chuyển Order sang bàn khác sau khi kiểm tra điều kiện.
    public async Task<IActionResult> ChuyenBan(int id,int banId)
    {
        var don=await db.DonHangs.FindAsync(id);if(don==null)return NotFound();
        if(await GhepOrderUtil.DonChiemBan(db).AnyAsync(x=>x.Id!=id && x.BanAnId==banId)){TempData["Loi"]="Bàn đã có Order. Hãy dùng Ghép order.";return QuayVe(id);}
        don.BanAnId=banId;don.MangVe=false;await db.SaveChangesAsync();TempData["ThongBao"]="Đã chuyển bàn cho Order.";return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Ghép một hoặc nhiều Order vào Order đang thao tác (giống CUKCUK).
    // Món và số khách chuyển về Order chính; Order bị ghép chuyển "Đã ghép" nhưng VẪN GIỮ BÀN,
    // nên sơ đồ hiện các bàn này đang phục vụ đến khi Order chính thanh toán hoặc bị hủy.
    // donGhepId giữ cho các form cũ chỉ chọn một Order.
    public async Task<IActionResult> GhepOrder(int id,List<int>? donGhepIds,int? donGhepId)
    {
        var dsId=(donGhepIds??[]).Concat(donGhepId.HasValue?[donGhepId.Value]:[]).Where(x=>x!=id).Distinct().ToList();
        if(dsId.Count==0){TempData["Loi"]="Hãy chọn ít nhất một Order khác để ghép.";return QuayVe(id);}
        var target=await db.DonHangs.Include(x=>x.BanAn).Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(target==null||target.TrangThai!="Đang phục vụ"){TempData["Loi"]="Order hiện tại cần còn đang phục vụ mới ghép được.";return QuayVe(id);}
        var dsNguon=await db.DonHangs.Include(x=>x.BanAn).Include(x=>x.ChiTiets).Where(x=>dsId.Contains(x.Id)).ToListAsync();
        if(dsNguon.Count!=dsId.Count||dsNguon.Any(x=>x.TrangThai!="Đang phục vụ"))
        {
            TempData["Loi"]="Các Order được chọn cần còn đang phục vụ. Hãy tải lại danh sách rồi chọn lại.";
            return QuayVe(id);
        }
        foreach(var source in dsNguon)
        {
            foreach(var dong in source.ChiTiets)dong.DonHangId=id;
            target.SoNguoi+=source.SoNguoi;
            source.TrangThai="Đã ghép";
            source.GhepVaoDonId=id;
        }
        // Order đã từng gom Order khác: các Order con đó cũng chuyển về Order chính.
        var dsCon=await db.DonHangs.Where(x=>x.TrangThai=="Đã ghép"&&x.GhepVaoDonId!=null&&dsId.Contains(x.GhepVaoDonId.Value)).ToListAsync();
        foreach(var con in dsCon)con.GhepVaoDonId=id;
        await db.SaveChangesAsync();
        var banGhep=(await GhepOrderUtil.LayBanGhepAsync(db,[id])).GetValueOrDefault(id);
        var tenBan=GhepOrderUtil.NoiSoBan(target.BanAn,banGhep);
        TempData["ThongBao"]=$"Đã ghép {dsNguon.Count} Order vào Order {target.Ma}."+(tenBan.Length>0?$" Order dùng bàn {tenBan}.":"");
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Gửi yêu cầu thanh toán sang Thu ngân.
    // Ghi thêm mốc thời gian và người gửi để Thu ngân xếp hàng chờ có thứ tự,
    // thay vì chỉ đổi trạng thái trơn.
    public async Task<IActionResult> YeuCauThanhToan(int id)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);
        if(don==null)return NotFound();
        if(don.TrangThai=="Đã thanh toán"||don.TrangThai=="Đã hủy")
        {
            TempData["Loi"]="Order đã đóng, không thể gửi yêu cầu thanh toán.";
            return QuayVe(id);
        }
        if(don.TrangThai=="Chờ thanh toán")
        {
            TempData["Loi"]="Order này đã được gửi yêu cầu thanh toán trước đó.";
            return QuayVe(id);
        }
        if(!don.ChiTiets.Any(x=>x.TrangThai!="Đã hủy"))
        {
            TempData["Loi"]="Order chưa có món.";
            return QuayVe(id);
        }
        don.TrangThai="Chờ thanh toán";
        don.YeuCauThanhToanLuc=DateTime.Now;
        don.NguoiYeuCauId=NhanVienId>0?NhanVienId:null;
        don.DaTiepNhan=false;
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã chuyển yêu cầu thanh toán tới Thu ngân.";
        // Giữ nguyên Order đang mở để phục vụ theo dõi trạng thái chờ thu tiền.
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Thu hồi yêu cầu thanh toán khi khách gọi thêm món.
    // Đây là chiều ngược lại của liên kết: Phục vụ tự rút yêu cầu khỏi hàng chờ.
    public async Task<IActionResult> HuyYeuCauThanhToan(int id)
    {
        var don=await db.DonHangs.FindAsync(id);
        if(don==null)return NotFound();
        if(don.TrangThai!="Chờ thanh toán")
        {
            TempData["Loi"]="Order không ở trạng thái chờ thanh toán.";
            return QuayVe(id);
        }
        // Không cho thu hồi khi Thu ngân đã thu một phần tiền.
        var daThuMotPhan=await db.HoaDons.AnyAsync(x=>x.DonHangId==id && x.DaThu>0);
        if(daThuMotPhan)
        {
            TempData["Loi"]="Thu ngân đã nhận tiền, không thể thu hồi yêu cầu.";
            return QuayVe(id);
        }
        don.TrangThai="Đang phục vụ";
        don.YeuCauThanhToanLuc=null;
        don.NguoiYeuCauId=null;
        don.DaTiepNhan=false;
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã thu hồi yêu cầu thanh toán, Order trở lại đang phục vụ.";
        return QuayVe(id);
    }
    [HttpPost,ValidateAntiForgeryToken]
    // Hủy toàn Order theo điều kiện nghiệp vụ.
    public async Task<IActionResult> HuyOrder(int id,string lyDo)
    {
        var don=await db.DonHangs.Include(x=>x.ChiTiets).FirstOrDefaultAsync(x=>x.Id==id);if(don==null)return NotFound();
        // Không hủy cả Order khi còn món đã gửi Bếp/Bar (đang nấu hoặc khách đang dùng).
        var loiHuy=HuyMonUtil.LyDoKhongHuyOrder(don.TrangThai,don.ChiTiets);
        if(loiHuy!=null)
        {
            TempData["Loi"]=loiHuy;
            return QuayVe(id);
        }
        don.TrangThai="Đã hủy";
        don.LyDoHuy=string.IsNullOrWhiteSpace(lyDo)?"Khác":lyDo.Trim();
        await db.SaveChangesAsync();
        TempData["ThongBao"]="Đã hủy Order và lưu lý do.";
        return RedirectToAction("Index");
    }

    [HttpGet]
    // Trạng thái các Order đang mở, dùng cho Phục vụ tự cập nhật màn hình.
    // Nhờ endpoint này, khi Thu ngân thu tiền xong thì bàn tự đóng bên Phục vụ
    // mà nhân viên không phải tải lại trang.
    public async Task<IActionResult> TrangThaiOrder()
    {
        var danhSach = await db.DonHangs
            .Include(x=>x.BanAn)
            .Include(x=>x.ChiTiets)
            .Where(x=>x.TrangThai!="Đã hủy"&&x.TrangThai!="Đặt trước")
            .Select(x=>new
            {
                id=x.Id,
                ma=x.Ma,
                trangThai=x.TrangThai,
                banAnId=x.BanAnId,
                ban=x.BanAn==null?(x.MangVe?"Mang về":"Chưa xếp bàn"):("Bàn "+x.BanAn.SoBan),
                // Yêu cầu đã được Thu ngân mở ra xem hay chưa.
                daTiepNhan=x.DaTiepNhan,
                // Mốc Thu ngân thu xong, Phục vụ dùng để biết bàn đã trống.
                thuNganDongLuc=x.ThuNganDongLuc,
                // Dòng món chưa gửi bếp cần hiện nút Gửi.
                conMonChuaGui=x.ChiTiets.Any(d=>d.TrangThai=="Chưa gửi"),
                tongTien=x.ChiTiets.Where(d=>d.TrangThai!="Đã hủy").Sum(d=>(decimal?)(d.DonGia*(d.SoLuong-d.SoLuongTraLai)))??0m
            })
            .ToListAsync();
        return Json(new {danhSach});
    }
}
