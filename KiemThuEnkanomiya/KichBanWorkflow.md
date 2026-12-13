# KỊCH BẢN TEST CỦA WORKFLOW – ENKANOMIYA

Bộ kiểm thử `KiemThuEnkanomiya` · nhánh `kiem-thu` · cập nhật 08/12/2026

Tài liệu này là nội dung để nhóm **vẽ sơ đồ hoạt động (Activity Diagram) trong StarUML** và là nguồn cho phần "Kịch bản test của workflow" trong báo cáo HTML / PDF / Excel.

## 0. Quy ước

**25 workflow:** W00 là workflow xuyên suốt một lượt khách. W01–W24 mỗi cái gắn với một hoặc vài use case.

**Mỗi workflow luôn có 2 loại luồng, chạy song song trong cùng một lượt test:**

| Ký hiệu | Ý nghĩa | Màu khi vẽ |
|---|---|---|
| `Wxx-T` | **Luồng Thuận (Positive):** người dùng làm đúng, hệ thống cho qua | Xanh lá |
| `Wxx-N1`, `N2`… | **Luồng Nghịch (Negative):** rẽ ra tại một nút quyết định, hệ thống phải chặn | Đỏ |

**Kết quả mong đợi của mỗi luồng gồm 2 phần.** Báo cáo chỉ ghi **Pass** khi **cả hai đều khớp**:
1. **Thông báo:** câu chữ trên màn hình (toast, chữ đỏ dưới ô, hộp thông báo).
2. **Hành động (action):** chuyển trang hay ở lại, lưu hay không lưu, nút bị khóa…

Ví dụ: mong đợi "Số điện thoại phải có 9 đến 11 chữ số." mà thực tế hiện thông báo về email thì là **Fail**. Đúng thông báo nhưng trang lại chuyển đi (mong đợi là ở lại) cũng là **Fail**.

**Kiểm chứng SQL:** sau mỗi luồng, bộ test truy vấn CSDL `Enkanomiya_KiemThu` để xác nhận dữ liệu đã đổi đúng. Luồng Thuận thì dữ liệu phải thay đổi. Luồng Nghịch thì dữ liệu **không được** thay đổi.

**Điểm dừng AI (luồng 2):** những bước đánh dấu ⏸ là chỗ Trợ lý AI dừng lại hỏi người kiểm thử trong cửa sổ console, rồi mới đi tiếp.

### Cách vẽ trong StarUML (mỗi workflow một sơ đồ)
1. Add Diagram → **Activity Diagram**, đặt tên `W08 Lap order va gui Bep`.
2. Kéo **Swimlane** (làn) cho từng tác nhân ở cột "Làn" bên dưới, ví dụ Phục vụ | Hệ thống | Bếp.
3. Đi từ **Initial Node** → các **Action** theo thứ tự bước của luồng Thuận → **Final Node** ghi "Thuận – Pass".
4. Mỗi luồng Nghịch: tại bước rẽ, đặt một **Decision Node** có điều kiện trong ngoặc vuông, ví dụ `[món đã quá 15 phút]`. Nhánh đỏ đi tới một Action "Hệ thống báo: …", rồi tới **Activity Final** ghi mã luồng `W08-N1`.
5. Ghi mã test case (TC_…) vào Note gắn ở Final Node để đối chiếu với file Excel.

---

## W00 – Một lượt khách trọn vẹn (xuyên suốt)

**Use case:** UC03, UC07, UC08, UC09, UC10, UC11, UC12, UC13, UC19
**Làn:** Khách | Lễ tân | Phục vụ | Bếp | Chạy bàn | Thu ngân | Quản lý | Hệ thống

**W00-T Thuận**
1. Khách gửi yêu cầu đặt bàn trên website. Hệ thống báo "Đã nhận yêu cầu đặt bàn. Lễ tân sẽ liên hệ xác nhận trong thời gian sớm nhất."
2. Lễ tân xác nhận phiếu, xếp bàn trống ("Đã xếp bàn N.").
3. Khách đến, Lễ tân bấm Nhận bàn. Hệ thống báo "Khách … đã nhận bàn N lúc HH:mm. Order phục vụ đã mở."
4. Phục vụ mở order của bàn, gọi 2 món, bấm Gửi bếp/bar. Hệ thống báo "Đã gửi 2 món đến Bếp/Bar." ⏸ *AI hỏi: "Có thêm món mới không?"*
5. Bếp lọc theo bàn, bấm Xong từng món. Mỗi món hệ thống báo "Đã xong 1 phần. Chạy bàn đã nhận thông báo mang món ra."
6. Màn hình Chạy bàn hiện món kèm tên bàn. Phục vụ ghi nhận mang ra ("Đã ghi nhận món mang ra bàn.").
7. Phục vụ kiểm đồ, bấm Yêu cầu thanh toán. Hệ thống báo "Đã chuyển yêu cầu thanh toán tới Thu ngân." ⏸ *AI hỏi: "Tiếp tục luồng thanh toán không?"*
8. Thu ngân (đã mở ca) mở Tính tiền, nhập tiền khách đưa, bấm ĐÓNG (F8). Hóa đơn chuyển Đã thanh toán, bàn trở về trống. ⏸ *AI hỏi: "Có sửa đổi gì trước khi thanh toán không?"*
9. Quản lý mở Báo cáo doanh thu hôm nay: doanh thu tăng đúng số tiền hóa đơn.

**Kiểm chứng SQL:**
- `DatChos` có thêm 1 phiếu, trạng thái Đã nhận bàn.
- `DonHangs` có thêm 1 order, trạng thái Đã thanh toán.
- `ChiTietDons` có 2 dòng Đã trả.
- `HoaDons` và `ThuTiens` có 1 hóa đơn, tổng tiền khớp.

| Luồng | Rẽ ở bước | Điều kiện | KQ mong đợi – Thông báo | KQ mong đợi – Hành động | TC |
|---|---|---|---|---|---|
| W00-N1 | 3 | Bàn đã xếp vẫn còn khách cũ | "Bàn N vẫn còn khách đang phục vụ. Hãy xếp bàn khác cho khách." | Không mở order, phiếu giữ trạng thái Đã xếp bàn | TC_LT_019 |
| W00-N2 | 4 | Gọi món Bếp đã báo hết | Món hiện trạng thái hết. Nếu vẫn cất được thì báo "Một món đã chọn không còn được phép bán." | Không gửi món đó | TC_PV_012 |
| W00-N3 | 4 | Hủy món đã gửi bếp quá thời gian cho phép | "Đã quá N phút kể từ lúc gửi Bếp/Bar …, không được hủy món." | Nút Hủy món bị khóa, món vẫn Chờ chế biến | TC_PV_020 |
| W00-N4 | 8 | Thu ngân chưa mở ca | "Phải mở ca trước khi thu tiền (Thu ngân › Mở / đóng ca)." | Order không đổi | TC_TN_004 |
| W00-N5 | 8 | Khách trả thiếu | Popup Thu tiền hiện "Còn thiếu …đ.", nút ĐÓNG bị khóa | Ở lại popup thu tiền, chưa đóng hóa đơn | TC_TN_011 |

---

## W01 – Xem thực đơn và thông tin nhà hàng

**Use case:** UC01, UC02 · **Làn:** Khách | Hệ thống

**W01-T:** Khách mở `/Khach`, `/Khach/ThucDon`, `/Khach/VeChungToi`. Cả 3 trang mở được, không cần đăng nhập. Thực đơn hiện đúng nhóm, đúng thứ tự, chỉ món được chọn lên web.
**Kiểm chứng SQL:** số món hiện trên web = số món trong `MonAns` có cờ hiện trên web và không Ngừng bán.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W01-N1 | Món đã tick Ngừng bán | (không có) | Món B không có trên trang Thực đơn | TC_WK_005 |
| W01-N2 | Mở trang nội bộ khi chưa đăng nhập (`/QuanLy`) | (không có) | Chuyển về `/TaiKhoan/DangNhap?ReturnUrl=/QuanLy` | TC_PQ_001 |

## W02 – Đặt bàn trực tuyến

**Use case:** UC03 · **Làn:** Khách | Hệ thống | Lễ tân

**W02-T:** Khách mở Đặt chỗ, nhập họ tên, email, SĐT, giờ đến (sau ít nhất 30 phút), số khách, rồi Gửi. Hệ thống báo "Đã nhận yêu cầu đặt bàn. Lễ tân sẽ liên hệ xác nhận trong thời gian sớm nhất." Lễ tân thấy yêu cầu chờ xác nhận.
**Kiểm chứng SQL:** `DatChos` có thêm 1 dòng, nguồn website, chờ xác nhận.

Mọi luồng Nghịch dưới đây có chung thông báo: **"Vui lòng nhập họ tên, email, số điện thoại, thời gian đặt trước ít nhất 30 phút và số khách hợp lệ."** Hành động chung: ở lại trang, không tạo phiếu, `DatChos` không đổi.

| Luồng | Điều kiện | TC |
|---|---|---|
| W02-N1 | Giờ đến còn dưới 30 phút | TC_WK_007 |
| W02-N2 | Email sai định dạng (`hoa@gmail`) | TC_WK_008 |
| W02-N3 | Số khách vượt 50 | TC_WK_009 |
| W02-N4 | Họ tên 1 ký tự | TC_WK_010 |

## W03 – Đăng nhập theo vai trò, đăng xuất

**Use case:** UC04, UC05 · **Làn:** Nhân viên | Hệ thống

**W03-T:** Nhập tài khoản và mật khẩu đúng, bấm Đăng nhập. Hệ thống báo "Đăng nhập thành công. Chào mừng đến với Enkanomiya." và chuyển tới trang chủ của vai trò: `/QuanLy` Tổng quan, `/LeTan`, `/PhucVu`, `/Bep`, `/ChayBan`, `/ThuNgan`. Sau đó bấm Đăng xuất thì về trang đăng nhập; mở lại `/QuanLy` bị đưa về đăng nhập.
**Kiểm chứng SQL:** `NhatKyTaiKhoans` có thêm 1 dòng đăng nhập thành công và 1 dòng đăng xuất.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W03-N1 | Sai mật khẩu | "Tên đăng nhập hoặc mật khẩu không đúng." | Ở lại trang đăng nhập, ô tên giữ giá trị | TC_DN_007 |
| W03-N2 | Tài khoản không tồn tại | "Tên đăng nhập hoặc mật khẩu không đúng." (không lộ tài khoản có hay không) | Ở lại trang | TC_DN_008 |
| W03-N3 | Bỏ trống tên đăng nhập | Trình duyệt nhắc nhập ô (required) | Không gửi form | TC_DN_009 |
| W03-N4 | Tài khoản đã Ngừng làm việc | "Tên đăng nhập hoặc mật khẩu không đúng." | Ở lại trang | TC_DN_011 |
| W03-N5 | Bỏ trống mật khẩu | Trình duyệt nhắc nhập ô (required) | Không gửi form | TC_DN_010 |

## W04 – Quên mật khẩu (OTP qua email)

**Use case:** UC04 · **Làn:** Nhân viên | Hệ thống | Hộp thư

**W04-T:**
1. Bấm Quên mật khẩu, nhập tên đăng nhập và email đúng hồ sơ.
2. Chuyển sang trang Nhập OTP, email hiện dạng che. Thư "[Tên nhà hàng] Mã OTP cấp lại mật khẩu: xxxxxx" về hộp thư.
3. Nhập đúng OTP, sang trang "Đã cấp lại mật khẩu", thư chứa mật khẩu mới.
4. Đăng nhập bằng mật khẩu mới thì bị chuyển tới Đổi mật khẩu.

**Kiểm chứng SQL:** `MaXacThucs` có 1 mã đã dùng. `NhanViens.MatKhau` (hash) đã đổi.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W04-N1 | Bỏ trống tên hoặc email | "Hãy nhập tên đăng nhập và email đã khai trong hồ sơ nhân viên." | Ở lại trang | TC_DN_027 |
| W04-N2 | Nhập sai OTP | "Mã OTP không đúng. Bạn còn 4 lần thử." | Ở lại trang OTP | TC_DN_032 |
| W04-N3 | Sai OTP lần thứ 5 | "Bạn đã nhập sai 5 lần, mã OTP này đã bị khóa. Hãy yêu cầu mã mới." | Mã bị khóa, nhập đúng cũng không nhận | TC_DN_033 |
| W04-N4 | Xin mã mới trong 60 giây | "Mã OTP vừa được gửi. Vui lòng chờ N giây rồi thử lại." | Không gửi thư mới | TC_DN_035 |

## W05 – Phân quyền truy cập

**Use case:** UC04 (kiểm tra quyền) · **Làn:** Nhân viên | Hệ thống

**W05-T:** Quản lý mở được `/Bep`, `/PhucVu`, `/ThuNgan`, `/LeTan`. Phục vụ mở được `/ChayBan`. Thu ngân xem được Sổ tay lễ tân.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W05-N1 | Nhân viên (Bếp, Lễ tân, Chạy bàn) mở `/QuanLy` | "Tài khoản của bạn không có quyền truy cập chức năng này." | Bị đưa về `/Bep` | TC_PQ_002 |
| W05-N2 | Nhân viên mở màn hình của vai trò khác (Phục vụ → `/ThuNgan`, Thu ngân → `/Bep`) | Như trên | Bị đưa về `/PhucVu` | TC_PQ_003 |
| W05-N3 | Nhân viên mở trang quản lý (Nhóm món, Chức năng nhân viên, Mua hàng, Quỹ tiền…) | Như trên | Bị đưa về `/ThuNgan` | TC_PQ_013 |
| W05-N4 | Thu ngân gửi lưu đặt chỗ | Như trên | Không lưu, bị đưa về `/ThuNgan` | TC_PQ_010 |

## W06 – Đổi mật khẩu

**Use case:** UC04 · **Làn:** Nhân viên | Hệ thống

**W06-T:** Menu tài khoản › Đổi mật khẩu. Nhập mật khẩu hiện tại, mật khẩu mới và nhập lại, rồi Lưu và Xác nhận. Hệ thống báo "Đã đổi mật khẩu thành công. Lần đăng nhập sau dùng mật khẩu mới." Đăng nhập lại: mật khẩu mới vào được, mật khẩu cũ bị từ chối.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W06-N1 | Mật khẩu hiện tại sai | "Mật khẩu hiện tại không đúng." | Ở lại popup, mật khẩu không đổi | TC_DN_021 |
| W06-N2 | Mật khẩu mới dưới 8 ký tự | "Mật khẩu mới phải có ít nhất 8 ký tự." | Như trên | TC_DN_022 |
| W06-N3 | Nhập lại không khớp | "Nhập lại mật khẩu mới không khớp." | Như trên | TC_DN_025 |
| W06-N4 | Mật khẩu mới trùng mật khẩu cũ | "Mật khẩu mới phải khác mật khẩu hiện tại." | Như trên | TC_DN_026 |

## W07 – Lễ tân: đặt chỗ → xếp bàn → nhận bàn / hủy

**Use case:** UC07 · **Làn:** Lễ tân | Hệ thống | Phục vụ | Thu ngân

**W07-T:**
1. Thêm đặt chỗ hợp lệ. Hệ thống báo "Đã thêm đặt chỗ."
2. Xếp bàn 3. Hệ thống báo "Đã xếp bàn 3.", bàn 3 hiện vàng.
3. Đặt 2 món trước, gửi Bếp. Hệ thống báo "Đã gửi món đặt trước vào hàng chờ chế biến của Bếp/Bar."
4. Khách đến, bấm Nhận bàn. Hệ thống báo "Khách … đã nhận bàn 3 lúc HH:mm. Order phục vụ đã mở."

**Kiểm chứng SQL:** `DatChos` trạng thái Đã nhận bàn. `DonHangs` có order Đang phục vụ ở bàn 3.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W07-N1 | Bỏ trống tên khách | "Vui lòng nhập tên khách hàng." | Không lưu, ở lại popup, giữ dữ liệu đã nhập | TC_LT_002 |
| W07-N2 | SĐT sai độ dài | "Số điện thoại phải có 9 đến 11 chữ số." | Như trên | TC_LT_004 |
| W07-N3 | Giờ đến đã qua | "Giờ đến đã qua. Vui lòng kiểm tra lại ngày và giờ." | Như trên | TC_LT_007 |
| W07-N4 | Xếp vào bàn đang có khách | "Bàn N đang có khách phục vụ, chưa thể giữ cho giờ HH:mm." | Không xếp | TC_LT_010 |
| W07-N5 | Gửi bếp khi chưa xếp bàn | "Cần xếp bàn trước khi gửi Bếp/Bar." | Món không vào Bếp | TC_LT_013 |
| W07-N6 | Hủy phiếu rồi thao tác tiếp | "Phiếu đang ở trạng thái "Đã hủy", không thể …" | Không đổi | TC_LT_022 |

## W08 – Lập order, gửi Bếp/Bar, gọi thêm, chuyển và ghép bàn

**Use case:** UC08 · **Làn:** Phục vụ | Hệ thống | Bếp

**W08-T:**
1. Tạo order, chọn món, chọn bàn trống, bấm Cất và gửi bếp, Xác nhận. Hệ thống báo "Đã cất Order và gửi món đến Bếp/Bar." ⏸ *AI hỏi: "Có thêm món mới không?"*
2. Nếu trả lời có: thêm món, bấm Gửi bếp. Hệ thống báo "Đã gửi N món đến Bếp/Bar."
3. Chuyển sang bàn trống. Hệ thống báo "Đã chuyển bàn cho Order."

**Kiểm chứng SQL:** `DonHangs` có thêm 1 dòng. `ChiTietDons` có các dòng Chờ chế biến, `GuiBepLuc` có giá trị.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W08-N1 | Cất khi chưa chọn món | "Hãy chọn ít nhất một món trước khi cất Order." | Không lưu | TC_PV_004 |
| W08-N2 | Không chọn bàn, không chọn mang về | "Hãy chọn bàn hoặc đổi hình thức sang mang về." | Không lưu | TC_PV_005 |
| W08-N3 | Chọn bàn đang có order | "Bàn đang có Order. Hãy mở Order hiện tại để gọi thêm món." | Không lưu | TC_PV_008 |
| W08-N4 | Gửi bếp khi không có món mới | "Không có món mới để gửi." | Không đổi | TC_PV_015 |
| W08-N5 | Chuyển sang bàn đang có order | "Bàn đã có Order. Hãy dùng Ghép order." | Order vẫn ở bàn cũ | TC_PV_025 |
| W08-N6 | Bấm Hủy bỏ ở hộp xác nhận "Cất và gửi bếp" | (không có) | Ở lại màn hình gọi món, không lưu order, Bếp không nhận món | TC_PV_004 (tự động: OD_02) |

## W09 – Hủy món và hủy Order (giới hạn thời gian)

**Use case:** UC08 · **Làn:** Phục vụ / Quản lý | Hệ thống | Bếp

**W09-T:**
1. Gửi món X đến Bếp. Bấm ⋮ ở món X, thấy "Hủy món (còn mm:ss)".
2. Bấm Hủy món, chọn lý do, Xác nhận. Hệ thống báo "Đã hủy món với lý do: Khách đổi món"; món rời màn hình Bếp.
3. Khi order không còn món đã gửi, bấm Hủy bỏ, nhập lý do, Xác nhận. Hệ thống báo "Đã hủy Order và lưu lý do."; bàn trở về trống.

**Kiểm chứng SQL:** `ChiTietDons.TrangThai` = Đã hủy, có lý do. `DonHangs.TrangThai` = Đã hủy, có `LyDoHuy`.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W09-N1 | Hủy món không có lý do | "Hủy món phải nhập hoặc chọn lý do." | Món không bị hủy | TC_PV_018 |
| W09-N2 | Món đã gửi quá N phút | "Đã quá N phút kể từ lúc gửi Bếp/Bar, không được hủy món." | Nút Hủy món tự khóa, popup đang mở tự đóng | TC_PV_020 |
| W09-N3 | Quản lý hủy món quá hạn | "Đã quá N phút kể từ lúc gửi Bếp/Bar (gửi lúc HH:mm), không được hủy món." | Nút khóa; gửi thẳng lên máy chủ cũng bị từ chối | TC_PV_021 |
| W09-N4 | Món Bếp đã làm xong | "Bếp/Bar đã làm xong món, không được hủy." | Nút khóa, Trả món không có nút Hủy | TC_PV_022 |
| W09-N5 | Hủy Order còn món đã gửi Bếp | "Order còn N món đã gửi Bếp/Bar (đang nấu hoặc khách đang dùng), không được hủy cả Order. Hãy hủy từng món còn trong thời gian cho phép trước." | Nút Hủy bỏ khóa, order vẫn Đang phục vụ | TC_PV_037 |
| W09-N6 | Hủy Order đang Chờ thanh toán | "Order đang chờ Thu ngân thanh toán. Hãy thu hồi yêu cầu thanh toán trước." | Nút Hủy khóa | TC_PV_039 |

## W10 – Kiểm đồ và yêu cầu thanh toán

**Use case:** UC09 · **Làn:** Phục vụ | Hệ thống | Thu ngân

**W10-T:**
1. Mở Kiểm đồ, nhập số lượng trả lại 2 (trên 5 đã gọi), Lưu. Hệ thống báo "Đã kiểm đồ Order #…"; số lượng tính tiền còn 3.
2. Bấm Yêu cầu thanh toán, Xác nhận. Hệ thống báo "Đã chuyển yêu cầu thanh toán tới Thu ngân."; order sang Chờ thanh toán. ⏸ *AI hỏi: "Tiếp tục thanh toán hay thu hồi?"*

**Kiểm chứng SQL:** `ChiTietDons` có số lượng trả lại = 2. `DonHangs.TrangThai` = Chờ thanh toán.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W10-N1 | Trả lại nhiều hơn đã gọi | "Số lượng trả lại phải từ 0 đến số lượng đã gọi." | Không lưu | TC_PV_030 |
| W10-N2 | Gửi yêu cầu lần 2 | "Order này đã được gửi yêu cầu thanh toán trước đó." | Không đổi | TC_PV_032 |
| W10-N3 | Gửi món khi order Chờ thanh toán | "Order đã chuyển sang thanh toán hoặc đã đóng, không thể gửi món." | Món không vào Bếp | TC_PV_033 |
| W10-N4 | Thu hồi khi Thu ngân đã nhận tiền | "Thu ngân đã nhận tiền, không thể thu hồi yêu cầu." | Order giữ trạng thái | TC_PV_035 |

## W11 – Bếp chế biến, báo hết / báo còn món

**Use case:** UC10 · **Làn:** Bếp | Hệ thống | Phục vụ

**W11-T:**
1. Món mới tự hiện trên màn hình Bếp, không cần tải lại.
2. Chọn 2 món, bấm Hoàn thành. Hệ thống báo "Đã xong 2 phần. Chạy bàn đã nhận thông báo mang món ra."
3. Báo hết món A ("Đã báo hết món."), rồi báo còn ("Đã báo còn món.").

**Kiểm chứng SQL:** `ChiTietDons.TrangThai` = Đã xong, có giờ hoàn thành. Cờ hết món của `MonAns` A bật rồi tắt.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W11-N1 | Hoàn thành món đã được xử lý ở máy khác | "Món đã được xử lý hoặc không còn chờ chế biến." | Không đổi | TC_BEP_006 |
| W11-N2 | Phục vụ gọi món A đang báo hết | Món A hiện trạng thái hết | Không chọn được món A | TC_BEP_007 |
| W11-N3 | Món đã bị Phục vụ hủy | (không có) | Món rời hàng chờ Bếp | TC_BEP_009 |

## W12 – Chạy bàn giao món

**Use case:** UC11 · **Làn:** Bếp | Chạy bàn (màn hình TV) | Phục vụ

**W12-T:**
1. Bếp hoàn thành món X của Bàn 2. Màn hình Chạy bàn tự hiện món X kèm tên bàn và số phần.
2. Phục vụ mở Trả món, ghi nhận mang ra. Hệ thống báo "Đã ghi nhận món mang ra bàn."; món X rời màn hình Chạy bàn.

**Kiểm chứng SQL:** `ChiTietDons.TrangThai` = Đã trả.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W12-N1 | Món chưa được Bếp hoàn thành | (không có) | Món không hiện trên Chạy bàn và Trả món | TC_BEP_010 |
| W12-N2 | Chạy bàn mở trang Quản lý | "Tài khoản của bạn không có quyền truy cập chức năng này." | Bị đưa về `/ChayBan` | TC_PQ_006 |

## W13 – Thu ngân mở / đóng ca

**Use case:** UC12 · **Làn:** Thu ngân | Hệ thống

**W13-T:**
1. Mở ca với tiền quỹ đầu ca. Hệ thống báo "Đã mở ca làm việc."
2. Cuối ca, kiểm đếm theo mệnh giá, đóng ca. Hệ thống báo "Đã kiểm đếm và đóng ca."; có biên bản bàn giao.

**Kiểm chứng SQL:** `CaLamViecs` có 1 ca, giờ mở, giờ đóng, tiền thực đếm, chênh lệch.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W13-N1 | Mở ca khi đã có ca mở | "Bạn đã có ca đang mở." | Không tạo ca thứ 2 | TC_TN_002 |
| W13-N2 | Tiền đầu ca âm | Trình duyệt chặn (min = 0) | Không mở ca | TC_TN_003 |
| W13-N3 | Thu tiền khi chưa mở ca | "Phải mở ca trước khi thu tiền (Thu ngân › Mở / đóng ca)." | Order không đổi | TC_TN_004 |

## W14 – Tính tiền và thanh toán

**Use case:** UC13 · **Làn:** Thu ngân | Hệ thống | Quỹ tiền

**W14-T:**
1. Mở Tính tiền của order Chờ thanh toán; hệ thống tự tiếp nhận.
2. Chọn khuyến mại, nhập tiền mặt khách đưa (dư 250.000), bấm IN & ĐÓNG (F9). ⏸ *AI hỏi: "Bạn có muốn thanh toán không?"*
3. Câu xác nhận có "trả lại khách 250.000đ". Thu thành công, mở trang in hóa đơn, bàn trở về trống.

**Kiểm chứng SQL:** `HoaDons` có 1 hóa đơn Đã thanh toán. `ThuTiens` có các dòng theo hình thức. `DonHangs` = Đã thanh toán.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W14-N1 | Khách trả thiếu | "Còn thiếu 50.000đ." | Ở lại popup, chưa đóng | TC_TN_011 |
| W14-N2 | Không chọn hình thức thanh toán | "Hãy chọn ít nhất một hình thức thanh toán." | Như trên | TC_TN_012 |
| W14-N3 | Chuyển khoản chưa tick "Đã kiểm tra giao dịch" | "Hãy tick "Đã kiểm tra giao dịch" sau khi xác nhận tiền thẻ / chuyển khoản đã về." | Như trên | TC_TN_014 |
| W14-N4 | Bớt tiền lẻ vượt mức | "Bớt tiền lẻ tối đa 10.000đ." (mức mặc định, Quản lý đổi được) | Như trên | TC_TN_016 |
| W14-N5 | Tách hóa đơn sau khi đã thu một phần | "Không thể tách sau khi đã nhận một phần tiền." | Không tách | TC_TN_024 |

## W15 – Quản lý thực đơn

**Use case:** UC14 · **Làn:** Quản lý | Hệ thống | AI Gemini

**W15-T:**
1. Thêm món hợp lệ, bấm "AI gợi ý mô tả", Cất. Hệ thống báo "Đã lưu thông tin món …"; món hiện trong lưới.
2. Phục vụ gọi được món mới.

**Kiểm chứng SQL:** `MonAns` có thêm 1 dòng đúng mã, giá, nhóm.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W15-N1 | Mã món trùng | "Mã món đã tồn tại." | Không lưu | TC_TD_003 |
| W15-N2 | Mã vạch trùng | "Mã vạch đã tồn tại." | Không lưu | TC_TD_004 |
| W15-N3 | Đồ uống chưa chọn pha chế / đóng chai | "Vui lòng chọn đồ uống pha chế hoặc đóng chai." | Không lưu | TC_TD_005 |
| W15-N4 | Xóa nhóm đang có món | "Không xóa được nhóm …" | Nhóm còn nguyên | TC_TD_018 |

## W16 – Sơ đồ nhà hàng (thiết kế bàn, khu vực)

**Use case:** UC21 · **Làn:** Quản lý | Hệ thống

**W16-T:** Mở thiết kế sơ đồ, thêm bàn, kéo đổi vị trí, bấm Lưu. Hệ thống lưu bố cục; tải lại trang thì bàn ở đúng vị trí mới, mọi vai trò thấy bàn mới.
**Kiểm chứng SQL:** `BanAns` có bàn mới. `VatTheSoDos` cập nhật vị trí.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W16-N1 | Số bàn trùng trong cùng tầng | "Số bàn N bị trùng ở tầng T." | Không lưu bố cục | TC_TD_021 |
| W16-N2 | Lưu khi không có thay đổi | "Không có thay đổi để lưu." | Không đổi | – |
| W16-N3 | Xóa bàn đã có Order / đặt chỗ | "Bàn N đã có Order hoặc đặt chỗ nên không xóa được (để giữ lịch sử)." | Bàn còn nguyên | – |

## W17 – Khách hàng và nhà cung cấp

**Use case:** UC15 (khách hàng), UC23 (nhà cung cấp) · **Làn:** Quản lý | Hệ thống

**W17-T:**
1. Thêm khách hàng. Hệ thống báo "Đã lưu khách hàng KH… - …"
2. Gộp 2 khách trùng. Hệ thống báo "Đã gộp 2 khách hàng vào …"
3. Thêm nhà cung cấp tổ chức. Hệ thống báo "Đã lưu nhà cung cấp NCC… - …"

**Kiểm chứng SQL:** `KhachHangs` và `NhaCungCaps` có dòng mới. Sau khi gộp, khách bị gộp không còn.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W17-N1 | Bỏ trống ĐT di động | "ĐT di động là bắt buộc." | Không lưu | TC_DT_002 |
| W17-N2 | ĐT trùng khách khác | "ĐT … đã dùng cho khách … Có thể dùng Gộp khách hàng nếu là cùng một người." | Không lưu | TC_DT_003 |
| W17-N3 | Xóa NCC đã có phiếu nhập | "Nhà cung cấp … đã phát sinh phiếu nhập hàng, không xóa được. Có thể chọn Ngừng theo dõi." | Không xóa | TC_DT_017 |

## W18 – Nhân viên và nhật ký tài khoản

**Use case:** UC16 · **Làn:** Quản lý | Hệ thống | Nhân viên mới

**W18-T:**
1. Thêm nhân viên vai trò Phục vụ. Hệ thống báo "Đã lưu nhân viên NV… - …"
2. Nhân viên mới đăng nhập được, vào `/PhucVu`.
3. Nhật ký tài khoản có dòng đăng nhập của nhân viên đó.

**Kiểm chứng SQL:** `NhanViens` và `NhanVienVaiTros` có dòng mới. `NhatKyTaiKhoans` có lần đăng nhập.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W18-N1 | Mật khẩu dưới 10 ký tự | "Mật khẩu tối thiểu 10 ký tự." | Không lưu | TC_NV_004 |
| W18-N2 | Không chọn vai trò | "Chọn ít nhất một vai trò." | Không lưu | TC_NV_005 |
| W18-N3 | Ngừng tài khoản đang đăng nhập | "Không được chuyển tài khoản đang đăng nhập sang Ngừng làm việc." | Không đổi | TC_NV_011 |
| W18-N4 | Xóa nhân viên đã có dữ liệu | "Không xóa được … Hãy dùng Ngừng làm việc." | Không xóa | TC_NV_014 |

## W19 – Khuyến mại

**Use case:** UC17 · **Làn:** Quản lý | Hệ thống | Thu ngân

**W19-T:** Thêm chương trình khuyến mại (mã, tên, tỷ lệ 10%, thời gian áp dụng), Cất. Thu ngân chọn được chương trình khi tính tiền; tiền hàng giảm 10%.
**Kiểm chứng SQL:** `KhuyenMais` có dòng mới, trạng thái Đang áp dụng.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W19-N1 | Tỷ lệ giảm bằng 0 hoặc trên 100 | "Tỷ lệ giảm phải lớn hơn 0 và không quá 100%." | Không lưu | – |
| W19-N2 | Bỏ trống tên chương trình | "Tên chương trình là bắt buộc." | Không lưu | – |
| W19-N3 | Từ ngày sau đến ngày | "Áp dụng từ ngày không được sau đến ngày." | Không lưu | – |
| W19-N4 | Xóa khuyến mại đã dùng ở hóa đơn | "Khuyến mại … đã dùng ở N hóa đơn nên không xóa được … Hãy bấm Tạm dừng để ngừng áp dụng." | Không xóa | – |

## W20 – Quỹ tiền và đối chiếu tiền gửi

**Use case:** UC18 · **Làn:** Quản lý | Hệ thống

**W20-T:**
1. Thêm phiếu thu tiền mặt 200.000. Hệ thống báo "Đã lưu phiếu thu PT…"; tồn quỹ tăng 200.000.
2. Đối chiếu 2 giao dịch chuyển khoản. Hệ thống báo "Đã xác nhận đối chiếu 2 giao dịch."

**Kiểm chứng SQL:** `GiaoDichQuys` và `ChiTietGiaoDichQuys` có phiếu mới. Tồn quỹ tính lại khớp.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W20-N1 | Phiếu chi không chọn đối tượng | "Phiếu chi cần chọn Đối tượng (nhân viên nhận tiền)." | Không lưu | TC_QT_003 |
| W20-N2 | Số tiền dòng bằng 0 | "Dòng 1: số tiền phải lớn hơn 0." | Không lưu | TC_QT_005 |
| W20-N3 | Số chứng từ trùng | "Số chứng từ … đã tồn tại." | Không lưu | TC_QT_007 |
| W20-N4 | Đối chiếu khi chưa tick giao dịch | "Hãy tick chọn ít nhất một giao dịch cần đối chiếu." | Không đổi | TC_QT_013 |

## W21 – Kho (nguyên vật liệu, phiếu kho, tồn đầu kỳ)

**Use case:** UC22 (mới) · **Làn:** Quản lý | Hệ thống

**W21-T:**
1. Thêm nguyên vật liệu có đơn vị chuyển đổi. Hệ thống báo "Đã lưu nguyên vật liệu …"
2. Cất tồn đầu kỳ. Hệ thống báo "Đã cất tồn kho đầu kỳ: N nguyên vật liệu."
3. Trang `/Kho` hiện tồn đúng.

**Kiểm chứng SQL:** `NguyenVatLieux` có dòng mới. `PhieuKhos` có phiếu tồn đầu kỳ.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W21-N1 | Bỏ trống ĐVT chính | "Đơn vị tính là bắt buộc." | Không lưu | TC_KHO_002 |
| W21-N2 | Đơn vị chuyển đổi trùng ĐVT chính | "Đơn vị chuyển đổi … trùng ĐVT chính." | Không lưu | TC_KHO_003 |
| W21-N3 | Xuất vượt tồn | "Không đủ nguyên liệu để xuất. Kiểm tra tồn kho hiện tại." | Không lưu phiếu | TC_KHO_014 |
| W21-N4 | Xóa kho đã có chứng từ | "Kho … đã phát sinh chứng từ nhập/xuất, không xóa được. Có thể chọn Ngừng theo dõi." | Không xóa | TC_KHO_009 |

## W22 – Mua hàng và trả nợ nhà cung cấp

**Use case:** UC23 (mới) · **Làn:** Quản lý | Hệ thống | Kho | Quỹ tiền

**W22-T:**
1. Lập phiếu nhập chưa thanh toán (ghi nợ), Cất. Kho tự có phiếu nhập kho; công nợ NCC tăng.
2. Trả nợ: gõ số trả, hệ thống tự chia vào phiếu cũ trước. Lập phiếu chi, Cất. Công nợ giảm đúng số.

**Kiểm chứng SQL:**
- `PhieuNhapHangs` và `PhieuKhos` (nguồn Mua hàng) có dòng mới.
- `PhanBoTraNoNhaCungCaps` có phân bổ.
- `GiaoDichQuys` có phiếu chi trả nợ.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W22-N1 | Ghi nợ nhưng không chọn NCC | "Phiếu chưa thanh toán (ghi nợ) cần chọn Nhà cung cấp." | Không lưu | TC_MH_004 |
| W22-N2 | Phiếu không có dòng hàng | "Phiếu nhập cần ít nhất một dòng hàng." | Không lưu | TC_MH_005 |
| W22-N3 | Ngày nhập ở tương lai | "Ngày nhập không được ở tương lai." | Không lưu | TC_MH_007 |
| W22-N4 | Trả thừa | "Số trả vượt tổng số chưa trả …đ." | Không lưu | TC_MH_032 |
| W22-N5 | Xóa phiếu đã trả nợ | "Phiếu … đã trả nợ …đ, không xóa được. Hãy xóa phiếu trả nợ trước." | Không xóa | TC_MH_024 |

## W23 – Báo cáo và hóa đơn

**Use case:** UC19, UC13 · **Làn:** Quản lý | Hệ thống

**W23-T:**
1. Mở Báo cáo doanh thu theo thời gian: tổng khớp tổng hóa đơn đã thanh toán. Xuất Excel đúng số liệu.
2. Hủy một hóa đơn với lý do hợp lệ. Hệ thống báo "Đã hủy hóa đơn HD…. Hóa đơn không còn tính vào doanh thu và báo cáo."; doanh thu giảm đúng.

**Kiểm chứng SQL:** tổng `HoaDons` đã thanh toán trong kỳ = số trên báo cáo. Hóa đơn đã hủy có lý do.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W23-N1 | Xem hóa đơn quá 366 ngày | "Chỉ xem tối đa 366 ngày mỗi lần để trang không quá nặng." | Không tải lưới | TC_BC_015 |
| W23-N2 | Lý do hủy dưới 5 ký tự | "Vui lòng nhập lý do hủy (ít nhất 5 ký tự)." | Không hủy | TC_BC_016 |
| W23-N3 | Hủy hóa đơn chưa thanh toán xong | "Hóa đơn HD… chưa thanh toán xong. Hãy xử lý ở màn hình Thu ngân." | Không hủy | TC_BC_018 |
| W23-N4 | Hủy lại hóa đơn đã hủy | "Hóa đơn HD… đã được hủy trước đó." | Không đổi | TC_BC_019 |

## W24 – Website khách và thiết lập hệ thống

**Use case:** UC20, UC21 · **Làn:** Quản lý | Hệ thống | Khách

**W24-T:**
1. Lưu thông tin chung. Hệ thống báo "Đã lưu thông tin chung."
2. Lưu chân trang website. Hệ thống báo "Đã lưu chân trang website."; trang khách hiện thông tin mới.
3. Chức năng nhân viên › Phục vụ: đặt 10 phút. Hệ thống báo "Đã lưu: món đã gửi Bếp/Bar chỉ được hủy trong 10 phút."

**Kiểm chứng SQL:** `CauHinhNhaHangs` và `ThietLapHeThongs` (khóa `PV.PhutHuyMon` = 10) đã đổi.

| Luồng | Điều kiện | Thông báo | Hành động | TC |
|---|---|---|---|---|
| W24-N1 | Bỏ trống tên nhà hàng | "Tên nhà hàng là bắt buộc." | Không lưu | TC_HT_002 |
| W24-N2 | Cổng SMTP ngoài 1–65535 | "Cổng phải từ 1 đến 65535 (Gmail: 587)." | Không lưu | TC_HT_005 |
| W24-N3 | Số phút hủy món ngoài 1–120 | "Thời gian cho phép hủy món phải là số nguyên từ 1 đến 120 phút." | Không hiện hộp xác nhận, không lưu | TC_HT_019 |
| W24-N4 | Lời mở đầu website thiếu tiêu đề | "Tiêu đề lời mở đầu là bắt buộc." | Không lưu | TC_HT_024 |

---

## Bảng tổng hợp

| Workflow | Use case | Số luồng Nghịch | Độ sâu |
|---|---|---|---|
| W00 Một lượt khách | UC03, 07–13, 19 | 5 | Sâu (demo chính) |
| W01 Xem thực đơn | UC01, 02 | 2 | Cơ bản |
| W02 Đặt bàn web | UC03 | 4 | Sâu |
| W03 Đăng nhập | UC04, 05 | 5 | Sâu |
| W04 Quên mật khẩu | UC04 | 4 | Cơ bản |
| W05 Phân quyền | UC04 | 4 | Sâu |
| W06 Đổi mật khẩu | UC04 | 4 | Cơ bản |
| W07 Lễ tân | UC07 | 6 | Sâu |
| W08 Order | UC08 | 6 | Sâu |
| W09 Hủy món / Order | UC08 | 6 | Sâu |
| W10 Kiểm đồ, yêu cầu TT | UC09 | 4 | Sâu |
| W11 Bếp | UC10 | 3 | Sâu |
| W12 Chạy bàn | UC11 | 2 | Sâu |
| W13 Ca thu ngân | UC12 | 3 | Sâu |
| W14 Thanh toán | UC13 | 5 | Sâu |
| W15 Thực đơn | UC14 | 4 | Cơ bản |
| W16 Sơ đồ nhà hàng | UC21 | 3 | Cơ bản |
| W17 Khách hàng, NCC | UC15, 23 | 3 | Cơ bản |
| W18 Nhân viên | UC16 | 4 | Cơ bản |
| W19 Khuyến mại | UC17 | 4 | Cơ bản |
| W20 Quỹ tiền | UC18 | 4 | Cơ bản |
| W21 Kho | UC22 | 4 | Cơ bản |
| W22 Mua hàng, trả nợ | UC23 | 5 | Cơ bản |
| W23 Báo cáo, hóa đơn | UC19, 13 | 4 | Cơ bản |
| W24 Website, thiết lập | UC20, 21 | 4 | Cơ bản |
| **Tổng** | **22 use case** | **25 luồng Thuận + 102 luồng Nghịch** | |

**Ghi chú cho sơ đồ use case:**
- Bỏ **UC06 Quản lý liên hệ khách hàng**, vì chức năng Hội thoại / Nhắn tin đã gỡ khỏi web.
- Thêm **UC22 Quản lý kho** và **UC23 Mua hàng & công nợ nhà cung cấp**, tác nhân là Quản lý.
