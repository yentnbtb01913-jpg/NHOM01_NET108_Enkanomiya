# KiemThuEnkanomiya – Kiểm thử tự động website nội bộ Enkanomiya

**Một câu:** Bộ 32 ca kiểm thử tự động end-to-end cho hệ thống quản lý nhà hàng Enkanomiya chạy ở localhost. Viết bằng C# + NUnit + Selenium theo Page Object Model; chạy song song, tự ghi log, chụp ảnh và xuất báo cáo HTML/Excel/PDF.

| | |
|---|---|
| **Dự án** | Enkanomiya – Hệ thống order & quản lý nhà hàng (ASP.NET Core MVC .NET 8 + SQL Server) |
| **Nhóm** | Nhóm 01 – NET108 |
| **Đối tượng test** | `http://localhost:5088` (đổi trong `KiemThuEnkanomiya/Config/appsettings.json`) |

## 1. Công nghệ

| Thành phần | Dùng để |
|---|---|
| **.NET 8 · C#** | Cùng phiên bản với dự án Enkanomiya |
| **NUnit 4** | `[TestCaseSource]` (dữ liệu từ JSON), `[Category]`, chạy song song |
| **Selenium WebDriver 4** | Điều khiển Chrome (Selenium Manager tự tải driver) |
| **Page Object Model** | `BasePage` → `DangNhapPage`, `TrangNoiBoPage`, `PhucVuPage`, `BepPage` |
| **Microsoft.Extensions.Configuration** | Đọc `Config/appsettings.json`, cho phép ghi đè bằng biến môi trường `TEST_*` |
| **QuestPDF · ClosedXML** | Xuất `TestReport.pdf` và `TestReport.xlsx` sau mỗi lượt chạy |

## 2. Cấu trúc thư mục

```
NHOM01_NET108_Enkanomiya/
├── Enkanomiya/                     Dự án web (KHÔNG bị bộ test sửa gì)
└── KiemThuEnkanomiya/
    ├── KiemThuEnkanomiya.slnx
    ├── ChayWebKiemThu.ps1          Bật web với database riêng cho kiểm thử
    ├── KiemThuEnkanomiya/
    │   ├── Config/                 appsettings.json (URL, trình duyệt, headless), EvidenceNames.json (mô tả ca cho báo cáo)
    │   ├── Core/                   BaseTest (mở/đóng driver, chụp ảnh, ghi log), DriverFactory
    │   ├── Pages/                  BasePage (tìm phần tử KÈM chờ) và các trang
    │   ├── Tests/                  DangNhapTests, PhanQuyenTests, MoTrangTests, OrderTests
    │   ├── Data/                   users.json, dang_nhap_loi.json, phan_quyen.json, trang_quan_ly.json, trang_khach.json, du_lieu_test.json
    │   ├── Utilities/              Log, ScreenshotHelper, ReportExporter, ReportRun, ProjectPaths, EvidenceNames
    │   ├── AssemblyInfo.cs         Chạy song song (3 luồng)
    │   └── VongDoiLuotChay.cs      Đầu lượt: kiểm tra web đã bật; cuối lượt: xuất báo cáo
    ├── screenshots/                Ảnh test tự chụp sau mỗi ca (tên ảnh = mã ca + Passed/Failed)
    └── TestReport/                 TestReport.html/.xlsx/.pdf + NhatKy_*.log (mỗi lượt một bộ mới)
```

## 3. Cách chạy

**Bước 1 – Bật web với database kiểm thử** (PowerShell, cửa sổ thứ nhất):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
.\ChayWebKiemThu.ps1
```

Script dùng database `Enkanomiya_KiemThu` (tự tạo lần đầu và nạp 6 tài khoản demo, mật khẩu `Demo@123456`), nên dữ liệu demo cho doanh nghiệp không bị bẩn. Nếu PowerShell chặn script: `Set-ExecutionPolicy -Scope Process Bypass`.

> Muốn test trên database đang dùng thì chạy web bình thường (F5), nhưng ca `OD_01` sẽ tạo thêm 1 order thật.

**Bước 2 – Chạy test** (cửa sổ thứ hai, hoặc Test Explorer trong Visual Studio → Run All):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
dotnet test KiemThuEnkanomiya.slnx
```

Chạy riêng một nhóm: `dotnet test KiemThuEnkanomiya.slnx --filter "Category=DangNhap"` (các nhóm: `DangNhap`, `PhanQuyen`, `QuanLy`, `WebsiteKhach`, `Order`).

Chạy ẩn trình duyệt: `$env:TEST_Headless="true"; dotnet test KiemThuEnkanomiya.slnx`.

Nếu web chưa bật, lượt chạy dừng ngay với thông báo **"CHƯA BẬT WEB ENKANOMIYA…"**.

## 4. Bộ 32 ca kiểm thử

| Mã | Nhóm | Số ca | Nội dung |
|---|---|---|---|
| `TC_DN_01`–`06` | Đăng nhập | 6 | 6 vai trò đăng nhập đúng → về đúng trang chủ, đúng tiêu đề tab |
| `TC_DN_07`–`10` | Đăng nhập | 4 | Sai mật khẩu, tài khoản không tồn tại (kiểm đúng câu thông báo); bỏ trống tên/mật khẩu (trình duyệt chặn) |
| `TC_DN_11` | Đăng nhập | 1 | Đăng xuất → về trang đăng nhập, vào lại `/QuanLy` bị chặn |
| `TC_PQ_01`–`07` | Phân quyền | 7 | Chưa đăng nhập / sai vai trò bị đưa về đúng trang; quản lý vào được Bếp |
| `TC_QL_01`–`08` | Quản lý | 8 | Báo cáo, Tổng hợp báo cáo, Thiết lập hệ thống, Website khách, Nhóm món, Nhân viên, Quỹ tiền, Kho mở được |
| `TC_KH_01`–`04` | Website khách | 4 | Trang chủ, Thực đơn, Đặt chỗ, Về chúng tôi mở được khi chưa đăng nhập |
| `TC_OD_01` | Order – Bếp | 1 | Phục vụ tạo order, gửi bếp qua hộp xác nhận → Bếp thấy thêm 1 thẻ order và đúng món |
| `TC_OD_02` | Order – Bếp | 1 | Bấm **Hủy bỏ** ở hộp xác nhận → order không được lưu |

Thêm ca chỉ cần thêm dòng vào file JSON trong `Data/`, không phải sửa code.

## 5. Logging, báo cáo và ảnh

- `TestReport/NhatKy_<thời gian>.log`: BẮT ĐẦU / OK / RỚT từng ca, có thời gian.
- `TestReport/TestReport*.html|xlsx|pdf`: mã ca, nhóm, các bước, kết quả mong đợi, kết quả thực tế (lấy từ NUnit), thời gian chạy, đường dẫn ảnh.
- `screenshots/`: ảnh trang web thật ngay khi ca kết thúc.

## 6. Nguyên tắc của framework

- Test chỉ kế thừa `BaseTest`, không tự tạo driver, không có `By` hay `FindElement` trong `Tests/`.
- Chỉ dùng Explicit Wait; **không có `Thread.Sleep`**.
- URL, trình duyệt, thời gian chờ nằm ở `Config/appsettings.json`; tài khoản và dữ liệu nằm ở `Data/*.json`.

## 7. Giới hạn hiện tại

- Chỉ đã chạy với Chrome.
- `TC_OD_01` cần còn ít nhất 1 bàn trống và món đầu tiên trên màn hình order là món thường (không mở popup tùy chọn).
- Chưa có ca thanh toán ở Thu ngân (cần mở ca trước) – bổ sung ở đợt kiểm thử 5–6/12.
