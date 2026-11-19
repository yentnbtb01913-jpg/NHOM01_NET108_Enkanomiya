// ============================================================================
// ĐỒNG BỘ TRẠNG THÁI ORDER PHÍA NHÂN VIÊN PHỤC VỤ
// Mục đích: khi Thu ngân thu tiền xong, tách hóa đơn hoặc hủy đơn, màn hình
// Phục vụ tự cập nhật mà nhân viên không phải bấm tải lại trang.
// Đây là chiều ngược lại của luồng Yêu cầu thanh toán.
// ============================================================================

(function () {
    const khuVuc = document.querySelector('.phuc-vu-cukcuk');
    if (!khuVuc) return;

    // Order đang mở trên màn hình; 0 nghĩa là đang tạo đơn mới.
    const donDangMo = Number(khuVuc.getAttribute('data-don-hien-tai') || 0);
    let trangThaiCu = null;
    let daCanhBao = false;

    // Hiển thị một dải thông báo nhỏ ngay dưới đầu phiếu Order.
    // Phần tử này đã có sẵn trong Razor nên chỉ cần đổi nội dung và bỏ ẩn.
    function bao(noiDung, loai) {
        const dai = document.getElementById('phuc-vu-dong-bo');
        if (!dai) return;
        dai.className = 'phuc-vu-dong-bo ' + (loai || '');
        dai.textContent = noiDung;
        dai.hidden = false;
    }

    // Tải lại trang một lần duy nhất để dựng lại đúng dữ liệu mới.
    // Chỉ gọi khi trạng thái Order đang mở thực sự đổi, tránh vòng lặp tải lại.
    function taiLaiMotLan() {
        if (daCanhBao) return;
        daCanhBao = true;
        window.location.reload();
    }

    async function kiemTra() {
        try {
            const phanHoi = await fetch('/PhucVu/TrangThaiOrder', {
                credentials: 'same-origin',
                cache: 'no-store',
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (!phanHoi.ok) return;
            const duLieu = await phanHoi.json();
            const danhSach = duLieu.danhSach || [];

            // Đếm số bàn đang có khách để cập nhật lên thanh đầu trang.
            const soBanDangDung = danhSach.filter(function (o) {
                return o.banAnId && o.trangThai !== 'Đã thanh toán';
            }).length;
            const oDemBan = document.getElementById('phuc-vu-dem-ban');
            if (oDemBan) oDemBan.textContent = soBanDangDung;

            // Không có Order nào đang mở thì không cần theo dõi tiếp.
            if (!donDangMo) return;
            const hienTai = danhSach.find(function (o) { return o.id === donDangMo; });
            if (!hienTai) return;

            const khoaMoi = hienTai.trangThai + '|' + hienTai.daTiepNhan + '|' + (hienTai.thuNganDongLuc || '');
            if (trangThaiCu === null) {
                trangThaiCu = khoaMoi;
                return;
            }
            if (khoaMoi === trangThaiCu) return;

            // Thu ngân vừa thu xong: báo cho phục vụ biết bàn đã trả tiền.
            if (hienTai.trangThai === 'Đã thanh toán') {
                bao('Thu ngân đã thu tiền xong cho Order #' + hienTai.ma + '. Bàn đã được giải phóng.', 'thanh-cong');
                setTimeout(taiLaiMotLan, 1500);
                return;
            }
            // Thu ngân vừa mở đơn ra xem: báo để phục vụ biết đã được tiếp nhận.
            if (hienTai.daTiepNhan && trangThaiCu.indexOf('|false|') > -1) {
                bao('Thu ngân đã tiếp nhận yêu cầu thanh toán cho Order #' + hienTai.ma + '.', 'dang-xu-ly');
                trangThaiCu = khoaMoi;
                return;
            }
            trangThaiCu = khoaMoi;
        } catch (loi) {
            // Bỏ qua lỗi mạng tạm thời, lần kiểm tra sau sẽ thử lại.
        }
    }

    // Kiểm tra mỗi 5 giây; đủ nhanh để phục vụ thấy thay đổi mà không tốn tài nguyên.
    kiemTra();
    setInterval(kiemTra, 5000);
})();
