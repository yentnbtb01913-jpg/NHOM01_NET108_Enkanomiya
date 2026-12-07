using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaHangMVC.Data;
using QuanLyNhaHangMVC.DAL;
using QuanLyNhaHangMVC.Services.Ai;
using QuanLyNhaHangMVC.Util;

// Khởi tạo website Enkanomiya theo mô hình ASP.NET Core MVC và SQL Server.
var builder = WebApplication.CreateBuilder(args);

// Đăng ký các dịch vụ và DbContext dùng chung cho tất cả vai trò.
builder.Services.AddControllersWithViews();
// Dịch vụ AI gợi ý mô tả món (Gemini) đăng ký theo Dependency Injection, không gọi HTTP trong Controller.
builder.Services.AddHttpClient<IMoTaMonAiService, MoTaMonAiService>(http =>
{
    http.Timeout = TimeSpan.FromSeconds(30);
})
// Không tự chuyển hướng HTTP, tránh vô tình gửi khóa Gemini sang máy chủ khác.
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false
});
builder.Services.AddDbContext<NhaHangDbContext>(luaChon =>
{
    luaChon.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
// Mục 3 – Kho: dịch vụ nền xuất kho bán hàng tự động (theo Thiết lập chung › Mua hàng/Bán hàng › Kho).
builder.Services.AddHostedService<QuanLyNhaHangMVC.Services.KhoHang.XuatKhoTuDongService>();
// DBUtil dùng cùng chuỗi kết nối, nhưng các luồng hiện có vẫn tiếp tục dùng DbContext như trước.
DbUtil.CauHinhChuoiKetNoi(builder.Configuration.GetConnectionString("DefaultConnection"));

// Xác thực bằng cookie; chỉ máy chủ được quyết định quyền truy cập thực tế.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(luaChon =>
    {
        luaChon.LoginPath = "/TaiKhoan/DangNhap";
        luaChon.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
        luaChon.Cookie.HttpOnly = true;
        luaChon.Cookie.SameSite = SameSiteMode.Lax;
        luaChon.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// Phân quyền theo policy (Lab 4): đặt tên cho nhóm vai trò để Controller khai báo gọn.
// - NhanVienHoacQuanLy: mọi nhân viên nội bộ đã đăng nhập (xem dữ liệu danh mục).
// - ChiQuanLy: chỉ Quản lý (thêm, sửa, xóa danh mục).
// Các Controller cũ vẫn dùng [Authorize(Roles = ...)] như trước, không thay đổi quyền đang chạy.
builder.Services.AddAuthorization(luaChon =>
{
    luaChon.AddPolicy("NhanVienHoacQuanLy", chinhSach =>
        chinhSach.RequireRole("QuanLy", "LeTan", "PhucVu", "Bep", "ChayBan", "ThuNgan"));
    luaChon.AddPolicy("ChiQuanLy", chinhSach => chinhSach.RequireRole("QuanLy"));
});

// Sửa lỗi 06/12: mỗi yêu cầu đối chiếu lại phiên đăng nhập với CSDL (nghỉ việc / đổi vai trò / đặt lại mật khẩu → đăng xuất ngay).
QuanLyNhaHangMVC.Util.HeThong.KiemTraPhienUtil.DangKy(builder.Services);
var app = builder.Build();

// Thứ tự middleware: định tuyến, xác thực, sau đó mới phân quyền.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/TaiKhoan/Loi");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
// Nhật ký tài khoản: cập nhật "hoạt động cuối" của phiên đăng nhập (tối đa 2 phút / lần) để tính thời lượng sử dụng.
app.Use(async (ngCanh, tiep) =>
{
    await tiep();
    await QuanLyNhaHangMVC.Util.HeThong.NhatKyTaiKhoanUtil.GhiHoatDongAsync(ngCanh);
});
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Khach}/{action=Index}/{id?}");

// Bổ sung cột theo dõi yêu cầu thanh toán cho cơ sở dữ liệu đã có sẵn.
// Dự án dùng EnsureCreated nên không có migration; bước này chạy idempotent,
// chỉ thêm cột còn thiếu và không xóa dữ liệu hiện có.
try
{
    using var phamViNangCap = app.Services.CreateScope();
    var csdl = phamViNangCap.ServiceProvider.GetRequiredService<NhaHangDbContext>();
    await NangCapCauTruc.ThucHien(csdl);
}
catch (Exception loi)
{
    // Không chặn ứng dụng khởi động khi cơ sở dữ liệu chưa sẵn sàng;
    // lỗi được ghi lại để người vận hành biết cần chạy script SQL thủ công.
    app.Logger.LogWarning(loi, "Không nâng cấp được cấu trúc bảng DonHangs.");
}

// Dữ liệu danh mục hệ thống (chỉ nạp khi bảng còn trống): địa chỉ hành chính 2 cấp sau sáp nhập, mục thu/chi mặc định.
try
{
    using var phamViHeThong = app.Services.CreateScope();
    var csdlHeThong = phamViHeThong.ServiceProvider.GetRequiredService<NhaHangDbContext>();
    await QuanLyNhaHangMVC.Util.DiaChi.DiaChiUtil.NapSanAsync(csdlHeThong, app.Environment.ContentRootPath);
    await QuanLyNhaHangMVC.Util.HeThong.MucThuChiUtil.NapSanAsync(csdlHeThong);
}
catch (Exception loi)
{
    app.Logger.LogWarning(loi, "Không nạp được dữ liệu danh mục hệ thống (địa chỉ, mục thu/chi).");
}

// Khóa ngoại bổ sung (07/12) cho CSDL đã có: chạy sau khi nạp danh mục địa chỉ để mã tỉnh/xã của hồ sơ cũ khớp danh mục.
try
{
    using var phamViKhoaNgoai = app.Services.CreateScope();
    foreach (var dong in await NangCapCauTruc.ThemKhoaNgoaiAsync(phamViKhoaNgoai.ServiceProvider.GetRequiredService<NhaHangDbContext>()))
        app.Logger.LogWarning("Chưa thêm được khóa ngoại {KhoaNgoai}", dong);
}
catch (Exception loi)
{
    app.Logger.LogWarning(loi, "Không thêm được khóa ngoại bổ sung.");
}

// Chỉ nạp dữ liệu DEMO khi chủ dự án chủ động bật, tránh sửa dữ liệu thật.
var choPhepKhoiTao = args.Contains("--khoi-tao") ||
    (app.Environment.IsDevelopment() &&
     builder.Configuration.GetValue<bool>("TuDongKhoiTaoDemo"));
if (choPhepKhoiTao)
{
    using var phamVi = app.Services.CreateScope();
    var duLieu = phamVi.ServiceProvider.GetRequiredService<NhaHangDbContext>();
    await KhoiTaoDuLieu.ThucHien(duLieu);
    await KhoiTaoDuLieu.TaoHoaDonMauAsync(duLieu);
}

// Thứ tự hiển thị không được trùng (thẻ & tài khoản, nhóm món, món trong nhóm): gỡ trùng dữ liệu cũ, giữ nguyên cách xếp.
try
{
    using var phamViThuTu = app.Services.CreateScope();
    await ThuTuUtil.GiaiTrungToanBoAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    // Nhân viên chưa có mã NV (dữ liệu cũ, dữ liệu mẫu) được cấp NV + Id.
    await QuanLyNhaHangMVC.Util.HeThong.NhanVienUtil.GanMaThieuAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    // Món chưa có mã món được cấp đúng mã lưới đang hiển thị (MON + Id).
    await QuanLyNhaHangMVC.Util.BanHang.MaMonUtil.GanMaThieuAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    // Mã vạch món chuẩn EAN-13: món chưa có mã / mã cũ "899..." được cấp mã nội bộ (đầu 20); mã in trên bao bì hợp lệ giữ nguyên.
    await QuanLyNhaHangMVC.Util.BanHang.MaMonUtil.ChuanHoaMaVachAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    // Website khách hàng (lần đầu): món/nhóm đang hiện giữ nguyên trên web; gắn tên tiếng Anh, ảnh bìa, thứ tự nhóm như trước.
    await QuanLyNhaHangMVC.Util.Website.WebsiteUtil.KhoiTaoAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>(), app.Environment.WebRootPath);
    // Kho: kho mặc định, đơn vị tính, chuyển đơn vị quy đổi cũ sang lưới mới, đồng bộ đồ uống đóng chai / mặt hàng khác từ Thực đơn.
    await QuanLyNhaHangMVC.Util.KhoHang.NguyenVatLieuUtil.KhoiTaoAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    // Danh mục › Khách hàng: nhóm Khách VIP, mã KH000xxx cho khách cũ.
    await QuanLyNhaHangMVC.Util.DoiTac.KhachHangUtil.KhoiTaoAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
}
catch (Exception loi)
{
    app.Logger.LogWarning(loi, "Không gỡ trùng được thứ tự hiển thị.");
}
// Dữ liệu mẫu Mua hàng – Kho (chỉ khi chạy demo --khoi-tao, một lần): kho, NVL, định lượng, phiếu nhập / chuyển / hủy / xuất bán hàng.
if (choPhepKhoiTao)
{
    try
    {
        using var phamViMau = app.Services.CreateScope();
        await QuanLyNhaHangMVC.Util.KhoHang.DuLieuMauKhoUtil.KhoiTaoAsync(phamViMau.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    }
    catch (Exception loi)
    {
        app.Logger.LogWarning(loi, "Không tạo được dữ liệu mẫu Kho.");
    }
    // Dữ liệu mẫu toàn hệ thống (Đợt 4): khách hàng, đặt chỗ, khuyến mại, nhóm NCC, NCC của NVL, quỹ tiền mặt – chỉ đổ vào bảng còn trống.
    try
    {
        using var phamViMauHeThong = app.Services.CreateScope();
        await QuanLyNhaHangMVC.Util.HeThong.DuLieuMauHeThongUtil.KhoiTaoAsync(phamViMauHeThong.ServiceProvider.GetRequiredService<NhaHangDbContext>());
    }
    catch (Exception loi)
    {
        app.Logger.LogWarning(loi, "Không tạo được dữ liệu mẫu hệ thống.");
    }
}

app.Run();
