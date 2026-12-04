# Bật web Enkanomiya với DATABASE RIÊNG cho kiểm thử (Enkanomiya_KiemThu), không đụng dữ liệu demo.
# Lần đầu: tự tạo database + nạp dữ liệu demo (6 tài khoản, mật khẩu Demo@123456).
# Cách chạy (PowerShell, đứng ở thư mục KiemThuEnkanomiya):  .\ChayWebKiemThu.ps1
# Đổi tên máy SQL nếu máy bạn khác YAAI\SQLEXPRESS.
$env:ConnectionStrings__DefaultConnection = "Server=YAAI\SQLEXPRESS;Database=Enkanomiya_KiemThu;Trusted_Connection=True;TrustServerCertificate=True;"
Set-Location "$PSScriptRoot\..\Enkanomiya"
dotnet run -- --khoi-tao
