# Enkanomiya – Hệ thống quản lý nhà hàng

[![Kiểm thử tự động](https://github.com/yentnbtb01913-jpg/NHOM01_NET108_Enkanomiya/actions/workflows/kiem-thu.yml/badge.svg?branch=kiem-thu)](https://github.com/yentnbtb01913-jpg/NHOM01_NET108_Enkanomiya/actions/workflows/kiem-thu.yml)

Dự án tốt nghiệp của Nhóm 01 – lớp SD22301 – FPT Polytechnic Đồng Nai.
Website quản lý nhà hàng viết bằng ASP.NET Core MVC (.NET 8) + SQL Server, kèm bộ kiểm thử tự động NUnit + Selenium.

## Cấu trúc repo

| Thư mục | Nội dung |
|---|---|
| `Enkanomiya/` | Mã nguồn website (ASP.NET Core MVC, EF Core 8, SQL Server) |
| `KiemThuEnkanomiya/` | Bộ kiểm thử tự động (C#, NUnit, Selenium, Page Object Model) – xem [README chi tiết](KiemThuEnkanomiya/README.md) |
| `.github/workflows/kiem-thu.yml` | CI trên GitHub Actions |

## Kiểm thử tự động trên GitHub Actions (CI)

Badge phía trên lấy từ lượt chạy mới nhất trên nhánh `kiem-thu`: **xanh** = bộ test đạt, **đỏ** = có ca lỗi.

Mỗi lần push hoặc mở Pull request vào nhánh `kiem-thu`, GitHub tự:

1. Dựng một SQL Server tạm (chỉ tồn tại trong lượt chạy).
2. Build và bật website Enkanomiya.
3. Chạy bộ kiểm thử NUnit + Selenium bằng Chrome không giao diện (headless).
4. Lưu báo cáo, nhật ký và ảnh chụp vào mục **Artifacts › BaoCaoKiemThu** của lượt chạy.

Xem kết quả: tab **Actions** › workflow **Kiem thu tu dong Enkanomiya**. Có thể bấm **Run workflow** để chạy tay.

## Chạy trên máy

```powershell
cd KiemThuEnkanomiya
powershell -ExecutionPolicy Bypass -File .\ChayWebKiemThu.ps1   # cửa sổ 1: bật web http://localhost:5088
dotnet test KiemThuEnkanomiya\KiemThuEnkanomiya.csproj           # cửa sổ 2: chạy bộ test
```

## Thành viên

Trần Nguyễn Bình Yên (TB01913, nhóm trưởng) · Phùng Xuân Linh (TB01945) · Nguyễn Kim Khánh (TB01901) · Ngô Nguyễn Ngọc Minh (TB01963) · Lý Hoàng Phúc (TB01915)
