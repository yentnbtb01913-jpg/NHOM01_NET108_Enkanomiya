using QuanLyNhaHangMVC.Models;
using QuanLyNhaHangMVC.Services;
using Microsoft.EntityFrameworkCore;
namespace QuanLyNhaHangMVC.Data;
public static class KhoiTaoDuLieu
{
    // Du lieu mau chi khoi tao khi bang nhan vien dang trong.
    public static async Task ThucHien(NhaHangDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        // Sửa dữ liệu mẫu cũ: Khăn lạnh là dịch vụ phụ trợ, không phải món ăn.
        var khanLanh = await db.MonAns.FirstOrDefaultAsync(x => x.MaMon == "MON011" || x.Ten == "Khăn lạnh");
        if (khanLanh != null && khanLanh.LoaiMon != "Khác")
        {
            khanLanh.LoaiMon = "Khác";
            await db.SaveChangesAsync();
        }
        if(await db.NhanViens.AnyAsync()) return;
        // Tạo các danh mục được tham chiếu trước khi tạo nhân viên và bàn ăn.
        // Nếu không, database có FK sẽ từ chối dữ liệu mẫu vừa khởi tạo.
        if (!await db.VaiTros.AnyAsync())
        {
            db.VaiTros.AddRange(new[]
            {
                new VaiTro { Ma = "LeTan", Ten = "Lễ tân" },
                new VaiTro { Ma = "PhucVu", Ten = "Phục vụ" },
                new VaiTro { Ma = "Bep", Ten = "Bếp/Bar" },
                new VaiTro { Ma = "ChayBan", Ten = "Chạy bàn" },
                new VaiTro { Ma = "ThuNgan", Ten = "Thu ngân" },
                new VaiTro { Ma = "QuanLy", Ten = "Quản lý" }
            });
            await db.SaveChangesAsync();
        }
        if (!await db.KhuVucNhaHangs.AnyAsync())
        {
            db.KhuVucNhaHangs.AddRange(Enumerable.Range(1, 3)
                .Select(tang => new KhuVucNhaHang { Ten = $"T{tang}", Tang = tang }));
            await db.SaveChangesAsync();
        }
        var maKhuVuc = await db.KhuVucNhaHangs.ToDictionaryAsync(x => x.Ten, x => x.Id);
        var users=new[]
        {
            ("letan","Mai Ngọc Sơn","LeTan"),("phucvu","Cao Bảo Trang","PhucVu"),("bep","Nguyễn Minh Tuấn","Bep"),("chayban","Nhân viên chạy bàn","ChayBan"),("thungan","Hoàng Hiền","ThuNgan"),("quanly","Chủ / Quản lý","QuanLy")
        }
        ;
        db.NhanViens.AddRange(users.Select(u=>new NhanVien
        {
            TenDangNhap=u.Item1,HoTen=u.Item2,VaiTro=u.Item3,MatKhauHash=MatKhauService.TaoHash("Demo@123456")
        }
        ));
        foreach(var tang in new[]{1,2,3}) for(var b=1;b<=8;b++)db.BanAns.Add(new BanAn{Tang=tang,SoBan=b,SoCho=b%3==0?6:4,
            KhuVuc=$"T{tang}", KhuVucId=maKhuVuc[$"T{tang}"]});
        var mons=new[]{
            ("Sushi cá hồi",249000m,"Sushi","sushi-ca-hoi.jpg","Bếp"),
            ("Sushi cá ngừ",690000m,"Sushi","sushi-ca-ngu.jpg","Bếp"),
            ("Bánh xèo nhật",135000m,"Món ăn","banh-xeo-nhat.jpg","Bếp"),
            ("Dưa muối tổng hợp",42000m,"Khai vị","dua-muoi.jpg","Bếp"),
            ("Cơm gà Nhật bản",69000m,"Món ăn","com-ga-nhat.jpg","Bếp"),
            ("Bạch tuộc ngâm dấm",69000m,"Khai vị","bach-tuoc-ngam-dam.jpg","Bếp"),
            ("Sushi bạch tuộc",70000m,"Sushi","sushi-bach-tuoc.jpg","Bếp"),
            ("Sushi cuốn cá hồi",115000m,"Sushi","sushi-cuon-ca-hoi.jpg","Bếp"),
            ("Cơm sushi trứng cá hồi",157000m,"Món ăn","com-sushi-trung-ca-hoi.jpg","Bếp"),
            ("Chanh dây",20000m,"Đồ uống","chanh-day.jpg","Bar"),
            ("Khăn lạnh",3000m,"Khác","","Bar"),
            ("Khoai tây chiên",25000m,"Món ăn","khoai-tay-chien.jpg","Bếp")};
        db.MonAns.AddRange(mons.Select(m=>new MonAn{Ten=m.Item1,Gia=m.Item2,Nhom=m.Item3,Anh=m.Item4,KhuCheBien=m.Item5,
            LoaiMon=m.Item3=="Đồ uống" ? "Đồ uống" : m.Item3=="Khác" ? "Khác" : "Món ăn"}));
        db.KhachHangs.AddRange(new[]
        {
            new KhachHang
            {
                Ten="Chị Nga",DienThoai="0985746259"
            }
            ,new KhachHang
            {
                Ten="Anh Hoàng",DienThoai="0905123456",VIP=true
            }
            ,new KhachHang
            {
                Ten="Chị Minh",DienThoai="0986237458"
            }
        }
        );
        db.KhuyenMais.Add(new KhuyenMai{Ten="Giảm giá khách VIP 10%",TyLe=10, DangApDung=true});
        await db.SaveChangesAsync();
        // Đồng bộ bảng N-N quyền và nhân viên cho cơ sở dữ liệu mới.
        var danhSachNhanVien = await db.NhanViens.ToListAsync();
        foreach (var nhanVien in danhSachNhanVien)
            db.NhanVienVaiTros.Add(new NhanVienVaiTro
            {
                NhanVienId = nhanVien.Id, VaiTro = nhanVien.VaiTro
            });
        await db.SaveChangesAsync();
        // Bo du lieu de khi vua mo trang da thay cac trang thai nghiep vu can demo.
        // Du lieu nay chi tao lan dau, khong ghi de khi khach hang da co giao dich.
        var phucVu=await db.NhanViens.SingleAsync(x=>x.TenDangNhap=="phucvu");
        var thuNgan=await db.NhanViens.SingleAsync(x=>x.TenDangNhap=="thungan");
        var ban=await db.BanAns.Where(x=>x.Tang==1).OrderBy(x=>x.SoBan).ToListAsync();
        var menu=await db.MonAns.ToDictionaryAsync(x=>x.Ten);
        var khach=await db.KhachHangs.OrderBy(x=>x.Id).ToListAsync();
        db.DatChos.Add(new DatCho
        {
            KhachHangId=khach[0].Id,GioDen=DateTime.Now.AddHours(2),SoNguoi=4,
            BanAnId=ban[6].Id,TrangThai="Đã xếp bàn",YeuCau="Gần cửa sổ",MonDatTruoc="Bánh xèo nhật × 2"});
        DonHang Make(string code,int banIndex,string status,int people,int? customer=null)=>new()
        {
            Ma=code,BanAnId=ban[banIndex].Id,
            TrangThai=status,SoNguoi=people,KhachHangId=customer,NhanVienId=phucVu.Id,TaoLuc=DateTime.Now.AddMinutes(-22)};
        ChiTietDon Line(MonAn food,int qty,string status,int served=0)=>new()
        {
            MonAnId=food.Id,SoLuong=qty,
            DonGia=food.Gia,TrangThai=status,DaTra=served,GuiBepLuc=status=="Chưa gửi"?null:DateTime.Now.AddMinutes(-16),
            HoanThanhLuc=status=="Đã xong"||status=="Đã trả"?DateTime.Now.AddMinutes(-2):null};
        var doiThanhToan=Make("S1.130",0,"Chờ thanh toán",6,khach[1].Id);
        doiThanhToan.ChiTiets.Add(Line(menu["Sushi cá hồi"],2,"Đã trả",2));
        doiThanhToan.ChiTiets.Add(Line(menu["Bánh xèo nhật"],1,"Đã trả",1));
        doiThanhToan.ChiTiets.Add(Line(menu["Dưa muối tổng hợp"],3,"Đã trả",3));
        var dangPhucVu=Make("S1.131",1,"Đang phục vụ",4);
        dangPhucVu.ChiTiets.Add(Line(menu["Sushi bạch tuộc"],2,"Chờ chế biến"));
        dangPhucVu.ChiTiets.Add(Line(menu["Cơm gà Nhật bản"],1,"Chưa gửi"));
        var monDaXong=Make("S1.132",2,"Đang phục vụ",4);
        monDaXong.ChiTiets.Add(Line(menu["Sushi cá hồi"],2,"Đã xong"));
        monDaXong.ChiTiets.Add(Line(menu["Chanh dây"],2,"Đang chế biến"));
        var daThanhToan=Make("S1.129",3,"Đã thanh toán",4,khach[0].Id);
        daThanhToan.ThanhToanLuc=DateTime.Now.AddMinutes(-30);
        daThanhToan.ChiTiets.Add(Line(menu["Sushi cá hồi"],1,"Đã trả",1));
        daThanhToan.ChiTiets.Add(Line(menu["Bánh xèo nhật"],1,"Đã trả",1));
        var huy=Make("S1.127",5,"Đã hủy",2);huy.LyDoHuy="Khách về do đợi lâu";
        huy.ChiTiets.Add(Line(menu["Sushi cá hồi"],1,"Đã hủy"));
        huy.ChiTiets[0].LyDoHuy="Khách đổi món";
        db.DonHangs.AddRange(doiThanhToan,dangPhucVu,monDaXong,daThanhToan,huy);
        await db.SaveChangesAsync();
        var oldShift=new CaLamViec
        {
            NhanVienId=thuNgan.Id,TenCa="Sáng",MoLuc=DateTime.Now.AddHours(-8),
            DongLuc=DateTime.Now.AddHours(-3),TienDauCa=500000m,TienThucDem=884000m,ChiTietKiemDem="{\"200000\":4,\"20000\":4,\"2000\":2}"};
        db.CaLamViecs.Add(oldShift);await db.SaveChangesAsync();
        var paid=new HoaDon
        {
            DonHangId=daThanhToan.Id,TienHang=384000,PhaiThu=384000,DaThu=384000,
            TrangThai="Đã thanh toán",PhuongThuc="Tiền mặt",LapLuc=DateTime.Now.AddMinutes(-40)};
        db.HoaDons.Add(paid);await db.SaveChangesAsync();
        db.ThuTiens.Add(new ThuTien
        {
            HoaDonId=paid.Id,KhachHangId=khach[0].Id,CaLamViecId=oldShift.Id,
            SoTien=384000,TienKhachDua=384000,PhuongThuc="Tiền mặt",Loai="Bán hàng",TaoLuc=DateTime.Now.AddMinutes(-35)});
        await db.SaveChangesAsync();
    }

    // Lab 6: khoảng 30 hóa đơn mẫu đã thanh toán rải trong 30 ngày gần nhất để báo cáo, biểu đồ Top 5 món bán chạy
    // và doanh thu theo ngày có số liệu khi demo. Chỉ chạy ở chế độ khởi tạo demo (--khoi-tao); đã có order "MAU." thì bỏ qua.
    public static async Task TaoHoaDonMauAsync(NhaHangDbContext db)
    {
        if (await db.DonHangs.AnyAsync(x => x.Ma.StartsWith("MAU."))) return;
        var nhanVien = await db.NhanViens.Where(x => x.VaiTro == "PhucVu" || x.VaiTro == "ThuNgan").OrderBy(x => x.Id).ToListAsync();
        var ban = await db.BanAns.OrderBy(x => x.Id).ToListAsync();
        var mon = await db.MonAns.Where(x => x.LoaiMon != "Khác" && !x.NgungBan && x.Gia > 0).OrderBy(x => x.Id).ToListAsync();
        var khach = await db.KhachHangs.OrderBy(x => x.Id).Take(10).ToListAsync();
        if (nhanVien.Count == 0 || ban.Count == 0 || mon.Count < 5) return;

        // Cố định hạt giống để lần chạy nào cũng ra cùng bộ số liệu (dễ đối chiếu khi chấm bài).
        var ngauNhien = new Random(2026);
        // Một vài món "ăn khách" được chọn nhiều hơn để Top 5 rõ ràng.
        var monHot = mon.Take(Math.Min(6, mon.Count)).ToList();
        var homNay = DateTime.Today;
        for (var i = 0; i < 30; i++)
        {
            var ngay = homNay.AddDays(-(29 - i));
            var lapLuc = ngay.AddHours(ngauNhien.Next(10, 21)).AddMinutes(ngauNhien.Next(0, 60));
            var don = new DonHang
            {
                Ma = $"MAU.{i + 1:000}", BanAnId = ban[ngauNhien.Next(ban.Count)].Id, SoNguoi = ngauNhien.Next(1, 7),
                KhachHangId = khach.Count > 0 && ngauNhien.Next(3) == 0 ? khach[ngauNhien.Next(khach.Count)].Id : null,
                NhanVienId = nhanVien[ngauNhien.Next(nhanVien.Count)].Id, TrangThai = "Đã thanh toán",
                TaoLuc = lapLuc.AddMinutes(-ngauNhien.Next(35, 90)), ThanhToanLuc = lapLuc
            };
            var daChon = new HashSet<int>();
            for (var j = ngauNhien.Next(2, 6); j > 0; j--)
            {
                var m = ngauNhien.Next(10) < 6 ? monHot[ngauNhien.Next(monHot.Count)] : mon[ngauNhien.Next(mon.Count)];
                if (!daChon.Add(m.Id)) continue;
                var sl = ngauNhien.Next(1, 5);
                don.ChiTiets.Add(new ChiTietDon
                {
                    MonAnId = m.Id, SoLuong = sl, DaTra = sl, DonGia = m.Gia, TrangThai = "Đã trả",
                    GuiBepLuc = don.TaoLuc.AddMinutes(3), HoanThanhLuc = don.TaoLuc.AddMinutes(20)
                });
            }
            db.DonHangs.Add(don);
            await db.SaveChangesAsync();
            var tienHang = don.ChiTiets.Sum(x => x.DonGia * x.SoLuong);
            var phuongThuc = ngauNhien.Next(3) == 0 ? "Chuyển khoản" : "Tiền mặt";
            var hd = new HoaDon
            {
                DonHangId = don.Id, TienHang = tienHang, PhaiThu = tienHang, DaThu = tienHang,
                TrangThai = "Đã thanh toán", PhuongThuc = phuongThuc, LapLuc = lapLuc
            };
            db.HoaDons.Add(hd);
            await db.SaveChangesAsync();
            db.ThuTiens.Add(new ThuTien
            {
                HoaDonId = hd.Id, KhachHangId = don.KhachHangId, SoTien = tienHang, TienKhachDua = tienHang,
                PhuongThuc = phuongThuc, Loai = "Bán hàng", TaoLuc = lapLuc
            });
        }
        await db.SaveChangesAsync();
    }
}
