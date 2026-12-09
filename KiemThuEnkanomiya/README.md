# KiemThuEnkanomiya – Kiểm thử tự động website nội bộ Enkanomiya

**Một câu:** Bộ kiểm thử tự động end-to-end cho hệ thống quản lý nhà hàng Enkanomiya chạy ở localhost. Viết bằng C# + NUnit + Selenium theo Page Object Model; dữ liệu test đọc và kiểm chứng trực tiếp trong **SQL Server**; chạy song song, tự ghi log, chụp ảnh, xuất báo cáo HTML/Excel/PDF và lưu lịch sử chạy vào SQL Server.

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
| **Microsoft.Data.SqlClient** | Đọc dữ liệu test và kiểm chứng kết quả trong SQL Server (database `Enkanomiya_KiemThu`), lưu lịch sử chạy |
| **Microsoft.Extensions.Configuration** | Đọc `Config/appsettings.json`, cho phép ghi đè bằng biến môi trường `TEST_*` |
| **QuestPDF · ClosedXML** | Xuất `TestReport_yyyyMMdd_HHmmss.pdf` và `.xlsx` sau mỗi lượt chạy |

## 2. Cấu trúc thư mục

```
NHOM01_NET108_Enkanomiya/
├── Enkanomiya/                     Dự án web (KHÔNG bị bộ test sửa gì)
└── KiemThuEnkanomiya/
    ├── KiemThuEnkanomiya.slnx
    ├── ChayWebKiemThu.ps1          Bật web với database riêng cho kiểm thử
    ├── KiemThuEnkanomiya/
    │   ├── Config/                 appsettings.json (URL, trình duyệt, headless, chuỗi kết nối SqlServer), EvidenceNames.json (mô tả ca cho báo cáo)
    │   ├── Core/                   BaseTest (mở/đóng driver, chụp ảnh, ghi log), DriverFactory
    │   ├── Pages/                  BasePage (tìm phần tử KÈM chờ) và các trang
    │   ├── Tests/                  SqlServerTests, DangNhapTests, PhanQuyenTests, MoTrangTests, OrderTests
    │   ├── Data/                   CoSoDuLieu.cs (truy vấn SQL Server), LichSuChaySql.cs (lưu lịch sử chạy), DuLieuTest.cs + các file *.json
    │   ├── Utilities/              Log, ScreenshotHelper, ReportExporter, ReportRun, ProjectPaths, EvidenceNames
    │   ├── AssemblyInfo.cs         Chạy song song (3 luồng)
    │   └── VongDoiLuotChay.cs      Đầu lượt: kiểm tra web đã bật và SQL Server kết nối được; cuối lượt: xuất báo cáo, lưu lịch sử vào SQL
    ├── screenshots/                Ảnh PNG cuối mỗi ca (mã ca + Passed/Failed) và ảnh JPG từng bước
    └── TestReport/                 TestReport_yyyyMMdd_HHmmss.html/.xlsx/.pdf + NhatKy_yyyyMMdd_HHmmss.log (cùng mốc giờ, mỗi lượt một bộ)
```

## 3. Cách chạy

**Bước 1 – Bật web với database kiểm thử** (PowerShell, cửa sổ thứ nhất):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
.\ChayWebKiemThu.ps1
```

Script dùng database `Enkanomiya_KiemThu` (tự tạo lần đầu và nạp 6 tài khoản demo, mật khẩu `Demo@123456`), nên dữ liệu demo cho doanh nghiệp không bị bẩn. Nếu PowerShell chặn script: `Set-ExecutionPolicy -Scope Process Bypass`.

> Bộ test đọc và kiểm chứng dữ liệu trong **cùng database với web** (`SqlServer` trong `Config/appsettings.json`, mặc định `YAAI\SQLEXPRESS` / `Enkanomiya_KiemThu`). Máy khác tên SQL Server thì sửa ở **cả 2 chỗ**: `ChayWebKiemThu.ps1` và `appsettings.json` (hoặc đặt biến môi trường `TEST_SqlServer`). Để bảo vệ dữ liệu thật, bộ test từ chối chạy trên database không có chữ `KiemThu` trong tên (trừ khi đặt `ChoPhepDatabaseThat = true`).

**Bước 2 – Chạy test** (cửa sổ thứ hai, hoặc Test Explorer trong Visual Studio → Run All):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
dotnet test KiemThuEnkanomiya.slnx
```

Chạy riêng một nhóm: `dotnet test KiemThuEnkanomiya.slnx --filter "Category=DangNhap"` (các nhóm: `SqlServer`, `DangNhap`, `PhanQuyen`, `QuanLy`, `WebsiteKhach`, `Order`).

Chạy ẩn trình duyệt: `$env:TEST_Headless="true"; dotnet test KiemThuEnkanomiya.slnx`.

Nếu web chưa bật, lượt chạy dừng ngay với thông báo **"CHƯA BẬT WEB ENKANOMIYA…"**. Nếu không kết nối được SQL Server: **"CHƯA KẾT NỐI ĐƯỢC SQL SERVER…"**.

## 4. Các ca kiểm thử

| Mã | Nhóm | Số ca | Nội dung |
|---|---|---|---|
| `SQL_01` | SQL Server | 1 | Kết nối đúng database kiểm thử; có đủ nhân viên, món, bàn |
| `SQL_02`–`07` | SQL Server | 6 | 6 tài khoản trong `users.json` có thật trong bảng `NhanViens`, đang làm việc, đúng vai trò |
| `SQL_08` | SQL Server | 1 | Còn món bán được và bàn trống để lập order |
| `TC_DN_01`–`06` | Đăng nhập | 6 | 6 vai trò đăng nhập đúng → về đúng trang chủ, đúng tiêu đề tab |
| `TC_DN_07`–`10` | Đăng nhập | 4 | Sai mật khẩu, tài khoản không tồn tại (kiểm đúng câu thông báo); bỏ trống tên/mật khẩu (trình duyệt chặn) |
| `TC_DN_11` | Đăng nhập | 1 | Đăng xuất → về trang đăng nhập, vào lại `/QuanLy` bị chặn |
| `TC_DN_12` | Đăng nhập | 1 | Tài khoản **Ngừng làm việc lấy từ SQL Server** không đăng nhập được (database chưa có thì ca được bỏ qua, ghi rõ lý do) |
| `TC_PQ_01`–`07` | Phân quyền | 7 | Chưa đăng nhập / sai vai trò bị đưa về đúng trang; quản lý vào được Bếp |
| `TC_QL_01`–`08` | Quản lý | 8 | Báo cáo, Tổng hợp báo cáo, Thiết lập hệ thống, Website khách, Nhóm món, Nhân viên, Quỹ tiền, Kho mở được |
| `TC_KH_01`–`04` | Website khách | 4 | Trang chủ, Thực đơn, Đặt chỗ, Về chúng tôi mở được khi chưa đăng nhập |
| `TC_OD_01` | Order – Bếp | 1 | Phục vụ tạo order, gửi bếp qua hộp xác nhận → Bếp thấy thêm 1 thẻ order và đúng món; **SQL: order có trong `DonHangs` đúng bàn, số khách; món `Chờ chế biến`, có giờ gửi bếp** |
| `TC_OD_02` | Order – Bếp | 1 | Bấm **Hủy bỏ** ở hộp xác nhận → order không được lưu; **SQL: không có order mới, hàng chờ Bếp không đổi** |

Thêm ca chỉ cần thêm dòng vào file JSON trong `Data/`, không phải sửa code.

## 5. Logging, báo cáo và ảnh

- `TestReport/NhatKy_yyyyMMdd_HHmmss.log`: BẮT ĐẦU / OK / RỚT từng ca, có thời gian; mỗi truy vấn SQL ghi một dòng `[SQL]` kèm kết quả để đối chiếu.
- SQL Server: bảng `KiemThu_LuotChay` (mỗi lượt chạy một dòng) và `KiemThu_KetQuaCa` (kết quả, lỗi, ảnh, dòng kiểm chứng SQL của từng ca). Xem lịch sử: `SELECT TOP 10 * FROM KiemThu_LuotChay ORDER BY Id DESC`.
- `TestReport/TestReport_yyyyMMdd_HHmmss.html|xlsx|pdf` (cùng mốc giờ với file nhật ký):
  - **Tổng quan:** số ca, Pass / Fail / Bỏ qua, biểu đồ tròn, kết quả theo phần, số ca luồng Thuận / Nghịch, dòng thời gian chạy từng ca.
  - **Kết quả chi tiết:** Kết quả mong đợi và Kết quả thực tế tách 2 phần **Thông báo** và **Hành động**. Ca chỉ Pass khi cả hai khớp (`Core/KiemTra.cs`).
  - **Từng ca:** điều kiện trước, quá trình chạy có giờ (BƯỚC, SQL, SO SÁNH, ẢNH, LỖI), kiểm chứng SQL Server, ảnh từng bước nhúng thẳng vào báo cáo.
  - **Kịch bản test của workflow:** 25 workflow, mỗi luồng Thuận / Nghịch kèm thông báo, hành động mong đợi và ca tự động đã chạy (đọc từ `Config/Workflow.json`, sinh từ `KichBanWorkflow.md`).
  - **Excel:** đủ cột như ASM02, thêm cột Workflow, Luồng, Use case, KQ mong đợi / thực tế (Thông báo, Hành động), Kiểm chứng SQL, ảnh, 3 cột AI (Phân tích – đánh giá, Hướng khắc phục, Đối chiếu log). Các sheet: TongQuan, TestCases, KichBanWorkflow, QuaTrinhChay, NhatKy.
- Gắn ca vào workflow: thuộc tính `[Workflow("W08", "W08-T", "UC08")]` trên ca, hoặc cột `Luong` trong file `Data/*.json` với ca chạy theo dữ liệu.
- `screenshots/`: ảnh PNG trang web thật khi ca kết thúc + ảnh JPG nhỏ từng bước (`ChupBuoc`).

## 6. Nguyên tắc của framework

- Test chỉ kế thừa `BaseTest`, không tự tạo driver, không có `By` hay `FindElement` trong `Tests/`.
- Chỉ dùng Explicit Wait; **không có `Thread.Sleep`**.
- URL, trình duyệt, thời gian chờ nằm ở `Config/appsettings.json`; tài khoản và dữ liệu nằm ở `Data/*.json`.

## 7. Giới hạn hiện tại

- Chỉ đã chạy với Chrome.
- `TC_OD_01` cần còn ít nhất 1 bàn trống và món đầu tiên trên màn hình order là món thường (không mở popup tùy chọn).
- Chưa có ca thanh toán ở Thu ngân (cần mở ca trước) – bổ sung ở đợt kiểm thử 5–6/12.
