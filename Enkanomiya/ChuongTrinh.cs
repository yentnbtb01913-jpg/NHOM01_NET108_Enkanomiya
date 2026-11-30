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
// Đăng ký DAL và dịch vụ AI theo Dependency Injection, không gọi HTTP trong Controller.
builder.Services.AddScoped<PhienNhanDienDAL>();
builder.Services.AddHttpClient<INhanDienThucDonService, NhanDienThucDonService>(http =>
{
    http.Timeout = TimeSpan.FromSeconds(65);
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

// Chỉ nạp dữ liệu DEMO khi chủ dự án chủ động bật, tránh sửa dữ liệu thật.
var choPhepKhoiTao = args.Contains("--khoi-tao") ||
    (app.Environment.IsDevelopment() &&
     builder.Configuration.GetValue<bool>("TuDongKhoiTaoDemo"));
if (choPhepKhoiTao)
{
    using var phamVi = app.Services.CreateScope();
    var duLieu = phamVi.ServiceProvider.GetRequiredService<NhaHangDbContext>();
    await KhoiTaoDuLieu.ThucHien(duLieu);
}

// Thứ tự hiển thị không được trùng (thẻ & tài khoản, nhóm món, món trong nhóm): gỡ trùng dữ liệu cũ, giữ nguyên cách xếp.
try
{
    using var phamViThuTu = app.Services.CreateScope();
    await ThuTuUtil.GiaiTrungToanBoAsync(phamViThuTu.ServiceProvider.GetRequiredService<NhaHangDbContext>());
}
catch (Exception loi)
{
    app.Logger.LogWarning(loi, "Không gỡ trùng được thứ tự hiển thị.");
}

app.Run();
