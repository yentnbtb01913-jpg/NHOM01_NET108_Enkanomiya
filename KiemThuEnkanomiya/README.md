# KiemThuEnkanomiya – Kiểm thử tự động website nội bộ Enkanomiya

**Một câu:** Bộ kiểm thử tự động end-to-end cho hệ thống quản lý nhà hàng Enkanomiya chạy ở localhost. Viết bằng C# + NUnit + Selenium theo Page Object Model; kiểm theo **workflow Thuận / Nghịch gắn use case**; dữ liệu test đọc và kiểm chứng trực tiếp trong **SQL Server**; chạy song song, tự ghi log, chụp ảnh, xuất báo cáo HTML/Excel/PDF, lưu lịch sử chạy vào SQL Server và nhờ **AI Gemini** phân tích kết quả.

| | |
|---|---|
| **Dự án** | Enkanomiya – Hệ thống order & quản lý nhà hàng (ASP.NET Core MVC .NET 8 + SQL Server) |
| **Nhóm** | Nhóm 01 – NET108 – SD22301 (môn kiểm thử: SOF3091) |
| **Đối tượng test** | `http://localhost:5088` (đổi trong `KiemThuEnkanomiya/Config/appsettings.json`) |
| **Kết quả gần nhất** | 13/12/2026: 84 ca – 83 Pass, 1 Bỏ qua (DN_12) |

## 1. Công nghệ

| Thành phần | Dùng để |
|---|---|
| **.NET 8 · C#** | Cùng phiên bản với dự án Enkanomiya |
| **NUnit 4** | `[TestCaseSource]` (dữ liệu từ JSON), `[Category]`, chạy song song 3 luồng |
| **Selenium WebDriver 4** | Điều khiển Chrome (Selenium Manager tự tải driver) |
| **Page Object Model** | `BasePage` → `DangNhapPage`, `TrangNoiBoPage`, `KhachDatChoPage`, `LeTanPage`, `PhucVuPage`, `BepPage`, `ChayBanPage`, `ThuNganPage` |
| **Microsoft.Data.SqlClient** | Đọc dữ liệu test và kiểm chứng kết quả trong SQL Server (database `Enkanomiya_KiemThu`), lưu lịch sử chạy |
| **Microsoft.Extensions.Configuration** | Đọc `Config/appsettings.json`, cho phép ghi đè bằng biến môi trường `TEST_*` |
| **QuestPDF · ClosedXML** | Xuất `TestReport_yyyyMMdd_HHmmss.pdf` và `.xlsx` sau mỗi lượt chạy |
| **Google Gemini (REST)** | Phân tích kết quả từng ca: 3 cột Phân tích – đánh giá, Hướng khắc phục, Đối chiếu log |

## 2. Cấu trúc thư mục

```
NHOM01_NET108_Enkanomiya/
├── Enkanomiya/                     Dự án web (KHÔNG bị bộ test sửa gì)
└── KiemThuEnkanomiya/
    ├── KiemThuEnkanomiya.slnx
    ├── ChayWebKiemThu.ps1          Bật web với database riêng cho kiểm thử
    ├── KichBanWorkflow.md          25 workflow, 25 luồng Thuận + 102 luồng Nghịch, gắn use case và mã test case Excel
    ├── SoDoWorkflow/               Code PlantUML (.txt) của 25 sơ đồ hoạt động, để nhìn theo khi vẽ StarUML
    ├── DemoKiemThu.docx            Kịch bản thuyết trình và demo của nhóm
    ├── KiemThuEnkanomiya/
    │   ├── Config/                 appsettings.json, Workflow.json (sinh từ KichBanWorkflow.md), EvidenceNames.json (mô tả ca cho báo cáo)
    │   ├── Core/                   BaseTest, DriverFactory, KiemTra (so Thông báo + Hành động), WorkflowAttribute
    │   ├── Pages/                  BasePage (tìm phần tử KÈM chờ) và các trang
    │   ├── Tests/                  SqlServer, DangNhap, PhanQuyen, MoTrang, Order, W00, W02, W06–W14
    │   ├── Data/                   CoSoDuLieu.cs (truy vấn SQL Server), LichSuChaySql.cs (lịch sử chạy), DuLieuTest.cs + các file *.json
    │   ├── Utilities/              Log, ScreenshotHelper, ReportExporter, ReportRun, GeminiClient, PhanTichAI…
    │   ├── AssemblyInfo.cs         Chạy song song (3 luồng)
    │   └── VongDoiLuotChay.cs      Đầu lượt: kiểm tra web và SQL Server; cuối lượt: AI phân tích, xuất báo cáo, lưu lịch sử
    ├── TroLyAI/                    Console Trợ lý AI: chạy luồng Phục vụ → Thu ngân, dừng ở điểm ⏸ để hỏi người kiểm thử
    ├── screenshots/                Ảnh PNG cuối mỗi ca + ảnh JPG từng bước
    └── TestReport/                 TestReport_yyyyMMdd_HHmmss.html/.xlsx/.pdf + NhatKy_yyyyMMdd_HHmmss.log
```

## 3. Cách chạy

**Bước 1 – Bật web với database kiểm thử** (PowerShell, cửa sổ thứ nhất):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
powershell -ExecutionPolicy Bypass -File .\ChayWebKiemThu.ps1
```

Script dùng database `Enkanomiya_KiemThu` (tự tạo lần đầu và nạp 6 tài khoản demo, mật khẩu `Demo@123456`), nên dữ liệu demo cho doanh nghiệp không bị bẩn. Database mới tạo thì chạy script **2 lần** (lần 2 nạp đủ bảng địa chỉ). Không bật web bằng F5 trong Visual Studio cùng lúc: VS dùng database khác và khóa file build.

> Bộ test đọc và kiểm chứng dữ liệu trong **cùng database với web** (`SqlServer` trong `Config/appsettings.json`, mặc định `YAAI\SQLEXPRESS` / `Enkanomiya_KiemThu`). Máy khác tên SQL Server thì sửa ở **cả 2 chỗ**: `ChayWebKiemThu.ps1` và `appsettings.json` (hoặc đặt biến môi trường `TEST_SqlServer`). Để bảo vệ dữ liệu thật, bộ test từ chối chạy trên database không có chữ `KiemThu` trong tên (trừ khi đặt `ChoPhepDatabaseThat = true`).

**Bước 2 – Chạy test** (cửa sổ thứ hai):

```powershell
cd NHOM01_NET108_Enkanomiya\KiemThuEnkanomiya
dotnet build KiemThuEnkanomiya\KiemThuEnkanomiya.csproj
dotnet test KiemThuEnkanomiya\KiemThuEnkanomiya.csproj --no-build
```

Đủ 84 ca chạy khoảng 9–10 phút. Trong lúc chạy không bấm vào cửa sổ Chrome đang tự thao tác.

Chạy riêng một phần:

```powershell
dotnet test KiemThuEnkanomiya\KiemThuEnkanomiya.csproj --no-build --filter "FullyQualifiedName~W14Tests"
dotnet test KiemThuEnkanomiya\KiemThuEnkanomiya.csproj --no-build --filter "Category=DangNhap"
dotnet test KiemThuEnkanomiya\KiemThuEnkanomiya.csproj --no-build --filter "Name~DN_07"
```

Các nhóm `Category`: `SqlServer`, `DangNhap`, `PhanQuyen`, `QuanLy`, `WebsiteKhach`, `Order`, `Workflow`. Sửa bất kỳ file nào (kể cả `Data/*.json`) thì build lại trước khi chạy với `--no-build`.

Chạy ẩn trình duyệt: `$env:TEST_Headless="true"`. Tắt phần AI: `$env:TEST_AI="off"`.

Nếu web chưa bật, lượt chạy dừng ngay với thông báo **"CHƯA BẬT WEB ENKANOMIYA…"**. Nếu không kết nối được SQL Server: **"CHƯA KẾT NỐI ĐƯỢC SQL SERVER…"**.

**AI Gemini:** dán khóa vào hằng `KhoaTrongCode` trong `Utilities/GeminiClient.cs` (hoặc đặt biến môi trường `GEMINI_API_KEY`). **Xóa khóa (để `""`) trước khi `git add` / `commit`.** Không có khóa hay mất mạng thì báo cáo vẫn xuất đầy đủ, chỉ để trống 3 cột AI.

**Trợ lý AI (console):** web đang bật, chạy `dotnet run --project TroLyAI`.

## 4. Các ca kiểm thử (84 ca)

| Nhóm | Số ca | Nội dung |
|---|---|---|
| `SQL_01`–`08` | 8 | Kết nối đúng database kiểm thử; 6 tài khoản trong `users.json` có thật, đang làm việc, đúng vai trò; còn món và bàn trống để lập order |
| `TC_DN_01`–`12` | 12 | 6 vai trò đăng nhập đúng trang; sai mật khẩu, tài khoản không có, bỏ trống (dữ liệu từ `dang_nhap_loi.json`); đăng xuất; tài khoản Ngừng làm việc lấy từ SQL (chưa có thì bỏ qua, ghi rõ lý do) |
| `TC_PQ_01`–`12` | 12 | Chưa đăng nhập / sai vai trò bị chặn; Quản lý vào được mọi màn hình |
| `TC_KH_01`–`04`, `TC_QL_01`–`08` | 12 | Trang website khách và các trang quản lý mở được |
| `TC_OD_01`–`02` | 2 | Phục vụ gửi bếp, Bếp nhận đúng món; bấm Hủy bỏ thì không lưu order |
| `W00` | 6 | Một lượt khách trọn vẹn qua 6 vai trò (Thuận) + 5 luồng Nghịch |
| `W02` | 5 | Đặt bàn trực tuyến: Thuận + giờ đến dưới 30 phút, email sai, quá 50 khách, họ tên 1 ký tự |
| `W06` | 5 | Đổi mật khẩu: Thuận + 4 luồng Nghịch |
| `W07` | 4 | Lễ tân: đặt chỗ → xếp bàn → gửi bếp → nhận bàn + 3 luồng Nghịch (popup giữ dữ liệu khi báo lỗi) |
| `W08`–`W10` | 7 | Lập order (cất thiếu món / thiếu bàn, gửi bếp không có món mới), hủy món và hủy order có giới hạn thời gian, kiểm đồ và yêu cầu thanh toán |
| `W11`–`W12` | 5 | Bếp xong món, báo hết / còn, món đã xử lý ở máy khác, món bị hủy rời hàng chờ; chạy bàn giao món |
| `W13`–`W14` | 6 | Mở / đóng ca theo mệnh giá; tính tiền, trả lại tiền thừa, in hóa đơn F9, khách trả thiếu, chưa tick kiểm tra giao dịch, bớt tiền lẻ vượt mức |

Mỗi ca workflow kiểm **Thông báo + Hành động** rồi **kiểm chứng SQL** (luồng Thuận dữ liệu phải đổi, luồng Nghịch dữ liệu không được đổi). Luồng chưa tự động (OTP email, ca cần 2 trình duyệt, một số luồng Nghịch, W15–W24) có test case tay trong `KeHoachKiemThu_Enkanomiya_NHOM1_v2.xlsx`; sheet **Ánh xạ NUnit** nối từng ca tự động với test case Excel.

## 5. Logging, báo cáo và ảnh

- `TestReport/NhatKy_yyyyMMdd_HHmmss.log`: BẮT ĐẦU / OK / RỚT từng ca, có thời gian; mỗi truy vấn SQL, mỗi lần so sánh và lời gọi AI ghi một dòng.
- SQL Server: bảng `KiemThu_LuotChay` (mỗi lượt chạy một dòng) và `KiemThu_KetQuaCa` (kết quả, lỗi, ảnh, kiểm chứng SQL của từng ca). Xem lịch sử: `SELECT TOP 10 * FROM KiemThu_LuotChay ORDER BY Id DESC`.
- `TestReport/TestReport_yyyyMMdd_HHmmss.html|xlsx|pdf` (cùng mốc giờ với file nhật ký):
  - **Tổng quan:** số ca, Pass / Fail / Bỏ qua, biểu đồ tròn, kết quả theo phần, số ca luồng Thuận / Nghịch, dòng thời gian chạy từng ca (PDF chia đoạn 40 ca để vừa trang A4).
  - **Kết quả chi tiết:** KQ mong đợi và KQ thực tế tách 2 phần **Thông báo** và **Hành động**. Ca chỉ Pass khi cả hai khớp (`Core/KiemTra.cs`).
  - **Từng ca:** điều kiện trước, quá trình chạy có giờ (BƯỚC, SQL, SO SÁNH, ẢNH, LỖI), kiểm chứng SQL Server, ảnh từng bước nhúng thẳng vào báo cáo, nhận xét AI.
  - **Kịch bản test của workflow:** 25 workflow, mỗi luồng Thuận / Nghịch kèm thông báo, hành động mong đợi, mã test case Excel và ca tự động đã chạy.
  - **Excel:** đủ cột như ASM02, thêm Workflow, Luồng, Use case, KQ mong đợi / thực tế (Thông báo, Hành động), Kiểm chứng SQL, ảnh, 3 cột AI. Các sheet: TongQuan, TestCases, KichBanWorkflow, QuaTrinhChay, NhatKy.
- Gắn ca vào workflow: thuộc tính `[Workflow("W08", "W08-N1", "UC08")]` trên ca, hoặc cột `Luong` trong file `Data/*.json`.
- `screenshots/`: ảnh PNG trang web thật khi ca kết thúc + ảnh JPG nhỏ từng bước (`ChupBuoc`).

## 6. Nguyên tắc của framework

- Test chỉ kế thừa `BaseTest`, không tự tạo driver, không có `By` hay `FindElement` trong `Tests/`.
- Chỉ dùng Explicit Wait; **không có `Thread.Sleep`**.
- URL, trình duyệt, thời gian chờ nằm ở `Config/appsettings.json`; tài khoản và dữ liệu nằm ở `Data/*.json`.
- Chạy song song theo fixture (3 luồng). Fixture đổi dữ liệu dùng chung hoặc đếm dữ liệu toàn bảng phải `[NonParallelizable]`: W06 (đổi mật khẩu), W08 (đếm order mới), W11 (báo hết món), W13 (đóng ca). Các ca còn lại giữ bàn và số điện thoại riêng để không giẫm lên nhau.
- Dữ liệu test tạo ra có chữ `[KT]`.

## 7. Giới hạn hiện tại

- Chỉ đã chạy với Chrome.
- W15–W24 (phía quản lý) mới kiểm tra mở trang; quên mật khẩu OTP qua email chưa tự động.
- Chưa chạy trên GitHub Actions vì cần web và SQL Server chạy trên máy.
- Chạy nhiều lượt liên tiếp thì database đầy order cũ, có thể hết bàn trống: tạo lại database kiểm thử rồi chạy lại.
