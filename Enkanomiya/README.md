# Enkanomiya — Website quản lý một nhà hàng

Dự án ASP.NET Core MVC (.NET 8), Razor Views, Entity Framework Core và SQL Server. Đây là **mã nguồn tiếp tục phát triển từ khung MVC do nhóm cung cấp**, không phải phần mềm POS đã được nghiệm thu. Phần giao diện quản lý sử dụng ý tưởng từ ảnh CUKCUK trong Word CHÍNH THỨC, nhưng **không thể khẳng định độ giống giao diện tuyệt đối** khi chưa so sánh ảnh ở cùng kích thước trình duyệt.

## 1. Phạm vi nghiệp vụ

- **Khách hàng:** xem website nhà hàng, liên hệ, gửi tin nhắn, theo dõi hội thoại bằng mã tra cứu.
- **Lễ tân:** quản lý đặt chỗ, nhận/trả lời tin nhắn và tiếp nhận khách.
- **Phục vụ:** quản lý bàn và Order, gọi thêm, ghi chú, hủy có lý do, kiểm đồ và gửi yêu cầu thanh toán.
- **Bếp/Bar:** tiếp nhận món, xem ghi chú và cập nhật tình trạng chế biến.
- **Chạy bàn:** hiển thị món hoàn thành trên màn hình TV, chuyển trang/tự dịch chuyển danh sách.
- **Thu ngân:** thanh toán, hóa đơn, mở/đóng ca, báo cáo ca; **tiền mặt hoặc QR/chuyển khoản ghi nhận thủ công**.
- **Quản lý:** tổng quan, danh mục thực đơn/món/Combo, nguyên liệu/định lượng, phiếu nhập/xuất cơ bản, sơ đồ bàn, nhân viên và nhiều vai trò, khách hàng, cấu hình, quỹ/chi phí, báo cáo và nhật ký.

Không triển khai: Công nợ, mua hàng từ nhà cung cấp, nhiều chi nhánh, giao hàng tận nơi, tích hợp ngân hàng/BankHub, chữ ký số, hóa đơn điện tử qua dịch vụ bên ngoài, kê khai thuế. **Không tự động trừ kho khi thanh toán.** Chức năng nhận diện thực đơn bằng AI đã được bổ sung qua Google Gemini GenerateContent API, mặc định TẮT cho đến khi chủ dự án cấu hình API Key; kết quả phải được Quản lý duyệt, AI không tự tạo món. Một số nhánh nâng cao trong Word vẫn cần kiểm chứng thêm khi chạy với SQL Server.

## 2. Cài đặt database — không xóa dữ liệu cũ

1. Sao lưu database hiện có bằng SQL Server Management Studio.
2. Đọc `appsettings.json`, đổi `ConnectionStrings:DefaultConnection` thành chuỗi kết nối SQL Server trên máy của bạn. Không đưa mật khẩu thật lên Git.
3. **Nếu database còn trống:** chạy `TaoBangVaDuLieuMau.sql` trước để tạo 14 bảng nền và dữ liệu demo. Kiểm tra lại tên database trong SQL.
4. **Sau khi đã có bảng nền:** chạy `SqlBoSung/01_BoSungEnkanomiya_KhongXoaDuLieu.sql`. Script này bổ sung bảng quan hệ Combo, định lượng, nguyên liệu, phiếu kho, phân quyền, hội thoại, nhật ký và những cột cần thiết; không có lệnh `DROP`.
5. Nếu database đã có dữ liệu từ trước, **không chạy lại script tạo dữ liệu mẫu**. Chỉ áp dụng script bổ sung sau khi kiểm tra và sao lưu.
6. Tùy chọn: chỉ trên database DEMO, chạy `SqlBoSung/02_DuLieuMauNguyenLieu_TuyChon.sql` để có nguyên liệu/phiếu nhập minh họa. Không cần dùng trên dữ liệu nhà hàng thật.
7. **Nâng cấp database đã có:** chạy `SqlBoSung/00_KiemTraTruocChuanHoa_AI.sql` trước để rà soát dữ liệu cũ. Sau đó chạy `SqlBoSung/03_ChuanHoaCSDL_Va_AI_KhongXoaDuLieu.sql` và cuối cùng `SqlBoSung/04_KiemTraToanVen_SauNangCap.sql`. Script 03 tạo `VaiTros`, liên kết khu vực-bàn và hai bảng phiên/dòng nhận diện AI, không xóa bản ghi cũ. Nếu dữ liệu sai, lệnh sẽ THROW và ROLLBACK.
8. `TuDongKhoiTaoDemo` được đặt `false` mặc định để tránh thay đổi dữ liệu ngoài ý muốn. Cách `EnsureCreated()` của EF Core không thay thế được SQL migration khi bảng đã tồn tại.

Lưu ý: Script bổ sung sử dụng mặc định `USE [QuanLyNhaHangDemo];`. Hãy sửa tên database này nếu bạn sử dụng một tên khác. Các thay đổi DB cần chạy trên database TEST trước.

## 3. Chạy dự án

```bash
dotnet restore
dotnet build
dotnet run
```

Sau khi chạy, sử dụng đường dẫn hiển thị từ `dotnet run`. Trình duyệt có thể chuyển tới HTTPS theo cấu hình mặc định. Không sử dụng `--khoi-tao` nếu đã nạp dữ liệu SQL qua SSMS.

Tài khoản thử nghiệm được thiết lập bởi bộ dữ liệu mẫu (nếu có): `quanly`, `letan`, `phucvu`, `bep`, `chayban`, `thungan`. Mật khẩu thử nghiệm trong bản gốc là `Demo@123456`. **Chỉ dùng cho môi trường demo, không dùng khi triển khai thật.**

## 4. Cấu trúc mã nguồn

- `ChuongTrinh.cs`: dịch vụ, kết nối SQL, cookie và thứ tự middleware.
- `Models/`: entity, khóa và thuộc tính nghiệp vụ.
- `Data/NhaHangDbContext.cs`: ánh xạ EF Core.
- `Controllers/`: tiếp nhận HTTP, kiểm tra quyền, kiểm tra đầu vào.
- `Services/TienIch/KiemTraUtil.cs`: chuẩn hóa và xác thực dữ liệu.
- `Services/TienIch/ExcelUtil.cs`: nhập/xuất XLSX danh mục.
- `Services/TienIch/TapTinUtil.cs`: kiểm tra và lưu ảnh món.
- `Services/TienIch/KhoUtil.cs`: tính tồn từ phiếu và ghi nhật ký.
- `Services/TienIch/ThongBaoUtil.cs`: thông báo thành công/thất bại.
- `Services/TienIch/DbUtil.cs`: chạy các bước ghi trong một giao dịch SQL Server có rollback.
- `DAL/PhienNhanDienDAL.cs`: lưu phiên AI, đọc dữ liệu đề xuất và duyệt vào `MonAns` an toàn.
- `Services/Ai/`: dịch vụ gọi Google Gemini GenerateContent API; không gửi API Key xuống trình duyệt.
- `Controllers/NhanDienThucDonController.cs`: quyền Quản lý, kiểm tra ảnh và xử lý duyệt.
- `Views/NhanDienThucDon/`: pop-up tải ảnh và trang kiểm tra từng món.
- `TaiLieu/ERD_QuanHeBoSung.md`: ERD và giới hạn chuẩn hóa dữ liệu giai đoạn chuyển tiếp.
- `TaiLieu/TESTCASE_AI_DATABASE.md`: các trường hợp phải kiểm thử với SQL Server/API thật.
- `wwwroot/js/util.js`: thông báo, pop-up, lọc bảng, CSRF và gửi AJAX chung.
- `wwwroot/js/quan-ly.js`: thao tác quản lý, cửa sổ chọn nguyên liệu và kéo thả sơ đồ bàn.
- `wwwroot/css/enkanomiya.css`: lớp giao diện riêng của Enkanomiya.
- `wwwroot/favicon.png`, `wwwroot/images/enka-ten.png`: biểu trưng Enkanomiya.
- `SqlBoSung/`: script SQL bổ sung không xóa dữ liệu.

Quy ước: **tên hàm/biến mới viết tiếng Việt không dấu; chú thích viết tiếng Việt có dấu**. Một số mã nền cũ vẫn giữ tên lớp/controller nguyên bản để tránh đứt liên kết.

## 5. Nguyên tắc xử lý giao diện

- Trang danh sách và trang tổng quan có thể chuyển trang; thêm, sửa, chi tiết, chọn nguyên liệu và các thao tác nhập liệu ưu tiên **pop-up**. AI tải ảnh qua pop-up; trang kiểm tra kết quả là trang riêng.
- Biểu mẫu sử dụng **một nút ghi dữ liệu “Cất”**, không tạo hai nút Cất và Lưu trùng chức năng.
- Mọi thao tác quan trọng có thông báo trạng thái; không hiện thông báo lưu thành công trước khi máy chủ xác nhận.
- Phân quyền kiểm tra ở Controller bằng `[Authorize]`, không chỉ ẩn nút trên HTML.
- Form POST có token chống CSRF; dữ liệu cần được kiểm tra lại tại máy chủ.
- Không dùng biểu tượng emoji; biểu trưng đơn sắc từ bộ ảnh Enkanomiya.

## 6. Những bước phải kiểm thử trên máy có SQL Server

1. `dotnet build`, kiểm tra lỗi Razor/C# và lỗi package.
2. Mở giao diện Quản lý: tạo món ăn, đồ uống, Combo cố định/tùy chọn; thử form thiếu trường bắt buộc.
3. Nhập file XLSX đúng mẫu, thử mã trùng và lỗi dữ liệu; kiểm tra có lưu dở khi gặp lỗi không.
4. Tạo nguyên liệu, nhập phiếu kho qua pop-up chọn mã, xuất quá tồn và kiểm tra không thể xuất.
5. Tạo khu vực rồi thêm bàn, kéo thả và tải lại trang xác nhận tọa độ lưu.
6. Tạo nhân viên nhiều vai trò, xác nhận chỉ truy cập các phân hệ được phép.
7. Khách gửi tin, Lễ tân nhận/trả lời; kiểm tra mã tra cứu và quyền xem hội thoại.
8. Tạo Order, gửi Bếp, gọi thêm không gửi món cũ; hủy có lý do, kiểm đồ.
9. Thu ngân thanh toán bằng tiền mặt hoặc QR/chuyển khoản được xác nhận; không xuất kho tự động.
10. Đối chiếu doanh thu, phiếu thu, ca và báo cáo; kiểm thử hồi quy các vai trò.

**Trạng thái kiểm thử của bản ZIP:** Đã chạy kiểm tra tĩnh cho JS, liên kết giao diện và phạm vi thay đổi; **chưa chạy được** `dotnet build`, SQL Server hay thử nghiệp vụ đầu-cuối tại môi trường tạo ZIP. Do đó không thể kết luận tất cả màn hình/luồng đã đạt PASS.

## 7. AI đọc ảnh thực đơn: cấu hình thật, không mô phỏng

- Gemini API có hạn mức miễn phí tùy theo khu vực, mô hình và tài khoản. Khi vượt hạn mức miễn phí, API có thể trả HTTP 429; không tự chuyển sang mô hình có phí. Không cần tài khoản OpenAI API.
- Cấu hình `appsettings.json` có `Gemini:ApiKey` (để trống khi giao), `Gemini:Model=models/gemini-2.5-flash`, `AI:ApiVersion=v1beta`, `AI:Temperature=0.2`, `AI:MaxOutputTokens=4096`, `AI:ThinkingBudget=0` và `NhanDienAi:Bat=false`. Dịch vụ hỗ trợ điền `Gemini:ApiKey` ở cấu hình **riêng trên máy** nhưng khuyến nghị biến môi trường `GEMINI_API_KEY` hoặc `Gemini__ApiKey` qua ASP.NET Configuration. Ví dụ PowerShell (chỉ trong phiên hiện tại): `$env:GEMINI_API_KEY="KHOA_CUA_BAN"; $env:NhanDienAi__Bat="true"`. Không đưa khóa thật vào Git, ảnh chụp, ZIP hoặc JavaScript.
- Đăng nhập Quản lý → Danh mục / AI nhận diện thực đơn → **Đọc ảnh thực đơn** → gửi JPG/PNG/WebP (≤5MB) → xem kết quả nhận diện → chỉnh tên, đơn vị, giá, loại món, khu chế biến → **chọn dòng và duyệt**.
- **Chỉ gửi ảnh ra Google Gemini khi Quản lý chủ động xác nhận** và giao diện đã thông báo ảnh được gửi bên ngoài. Đây là ngoại lệ có chủ đích cho yêu cầu tích hợp AI mới; các phần ngân hàng/hóa đơn điện tử khác vẫn không được tích hợp.
- Nếu giá không đọc được, AI để trống và người duyệt phải nhập giá trước khi chọn dòng. Món chưa được tự động ghi vào `MonAns` khi vừa nhận diện.
- Khi duyệt, `PhienNhanDienDAL` dùng giao dịch `SERIALIZABLE`, từ chối duyệt lại và chỉ tạo những dòng hợp lệ được chọn.
- Dữ liệu phiên được lưu trong `PhienNhanDienThucDons` và `DongNhanDienThucDons`; ảnh gốc và API Key không được lưu trong database.
- Model mặc định `models/gemini-2.5-flash`; có thể đổi bằng `Gemini:Model` nếu model được tài khoản API cho phép và hỗ trợ ảnh/JSON Schema. Không có API Key thật trong ZIP, nên chưa thể xác minh lời gọi Gemini API đầu-cuối; cần kiểm tra hạn mức và vùng hỗ trợ trên Google AI Studio.

Xem thêm `TaiLieu/CAU_HINH_GEMINI.md` để biết cách nhập Gemini API Key, kiểm tra lỗi 429 và các giới hạn bảo mật.

## 8. Phân biệt những gì đã có và chưa nghiệm thu

- Mã nguồn đã bổ sung quan hệ tham chiếu và luồng AI theo hướng Entity → DAL/Util → Controller → Razor. **Đây là kiến trúc mở rộng; các Controller cũ vẫn dùng EF Core DbContext trực tiếp**, chưa được chuyển hết sang DAL như ví dụ trong Slide 3.
- `BanAns.KhuVucId` đã có FK và CHECK bắt buộc; cột tên `BanAns.KhuVuc` vẫn tạm giữ để tương thích giao diện cũ. Hai cột phải đồng bộ; script kiểm tra hậu nâng cấp có điều kiện đối chiếu.
- Chưa có bằng chứng `dotnet build`, thực thi migration trên SQL Server, upload ảnh AI thực, hoặc giao dịch duyệt đồng thời đã PASS. Cần thực thi `TaiLieu/TESTCASE_AI_DATABASE.md` trước khi coi tính năng đủ điều kiện nghiệm thu.
