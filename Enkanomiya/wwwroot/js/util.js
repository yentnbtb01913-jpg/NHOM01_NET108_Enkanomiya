/* ===========================================================================
   ENKANOMIYA - UTIL DÙNG CHUNG
   Các hàm có tên tiếng Việt không dấu; chú thích tiếng Việt có dấu.
   Chỉ thông báo thành công khi máy chủ trả kết quả thành công.
   =========================================================================== */
(() => {
    'use strict';

    // Hiển thị thông báo cho thao tác, lỗi nhập và phản hồi từ máy chủ.
    function thongBao(noiDung, loai = 'thong-tin', thoiGian = 3800) {
        const cu = document.getElementById('enka-thong-bao');
        if (cu) cu.remove();
        const hop = document.createElement('div');
        hop.id = 'enka-thong-bao';
        hop.className = `enka-thong-bao ${loai}`;
        hop.role = loai === 'loi' ? 'alert' : 'status';
        hop.textContent = noiDung;
        document.body.appendChild(hop);
        if (thoiGian > 0) window.setTimeout(() => hop.remove(), thoiGian);
    }

    // Khóa màn hình khi trang gửi hoặc nạp dữ liệu để tránh thao tác lặp trong lúc chờ máy chủ.
    function hienThiDangTai(noiDung = 'Đang lấy dữ liệu...') {
        const lop = document.getElementById('lop-tai-du-lieu');
        if (!lop) return;
        const chu = lop.querySelector('[data-noi-dung-dang-tai]');
        if (chu) chu.textContent = noiDung;
        lop.hidden = false;
        document.body.classList.add('enka-dang-tai-du-lieu');
    }

    // Mở lại thao tác sau khi dữ liệu đã được hiển thị xong trên màn hình.
    function anDangTai() {
        const lop = document.getElementById('lop-tai-du-lieu');
        if (lop) lop.hidden = true;
        document.body.classList.remove('enka-dang-tai-du-lieu');
    }

    // Mở modal khi chức năng không cần chuyển sang trang khác.
    function moHopThoai(id) {
        const hop = document.getElementById(id);
        if (!hop) return thongBao('Không tìm thấy cửa sổ thao tác.', 'loi');
        hop.hidden = false;
        const truongDau = hop.querySelector('input:not([type=hidden]), select, button');
        truongDau?.focus();
        thongBao('Đã mở biểu mẫu thao tác.');
    }

    // Đóng modal mà không lưu dữ liệu.
    function dongHopThoai(id) {
        const hop = document.getElementById(id);
        if (!hop) return;
        hop.hidden = true;
        thongBao('Đã đóng cửa sổ.');
    }

    // Hiển thị hộp xác nhận trước thao tác có ảnh hưởng dữ liệu.
    function xacNhan(noiDung) {
        return window.confirm(noiDung);
    }

    // Lọc bảng theo từ khóa, hỗ trợ tiếng Việt có dấu và không phân biệt hoa/thường.
    function locBang(idBang, tuKhoa) {
        const bang = document.getElementById(idBang);
        if (!bang) return;
        const tu = (tuKhoa || '').trim().toLocaleLowerCase('vi');
        let daHien = 0;
        bang.querySelectorAll('tbody tr').forEach(dong => {
            const hien = (dong.dataset.tim || dong.innerText).toLocaleLowerCase('vi').includes(tu);
            dong.hidden = !hien;
            if (hien) daHien += 1;
        });
        const so = document.querySelector(`[data-dem-dong="${idBang}"]`);
        if (so) so.textContent = `Hiển thị ${daHien} dòng`;
    }

    // Đọc token CSRF phát sinh từ Razor để gửi yêu cầu AJAX.
    function layToken() {
        return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    }

    // Gửi POST dạng FormData và trả kết quả JSON có kiểm soát lỗi.
    async function guiDuLieu(url, duLieu) {
        const body = duLieu instanceof FormData ? duLieu : new FormData();
        if (!(duLieu instanceof FormData)) {
            Object.entries(duLieu || {}).forEach(([ten, giaTri]) => body.append(ten, giaTri));
        }
        body.append('__RequestVerificationToken', layToken());
        try {
            const phanHoi = await fetch(url, {
                method: 'POST',
                body,
                headers: { RequestVerificationToken: layToken() },
                credentials: 'same-origin'
            });
            if (!phanHoi.ok) throw new Error(`Máy chủ trả mã ${phanHoi.status}.`);
            const ketQua = await phanHoi.json();
            thongBao(ketQua.thongBao || 'Máy chủ đã xử lý yêu cầu.', ketQua.thanhCong ? 'thanh-cong' : 'loi');
            return ketQua;
        } catch (loi) {
            thongBao(`Không thể thực hiện thao tác: ${loi.message}`, 'loi');
            throw loi;
        }
    }

    // Kiểm tra hợp lệ trước khi gửi form; máy chủ vẫn là nơi xác thực cuối cùng.
    function kiemTraForm(form) {
        if (form.checkValidity()) return true;
        form.reportValidity();
        thongBao('Vui lòng kiểm tra các trường bắt buộc và giá trị nhập.', 'loi');
        return false;
    }

    // Kết nối sự kiện chung cho các trang và mọi nút mở/đóng modal.
    document.addEventListener('click', e => {
        const nutMo = e.target.closest('[data-mo-modal]');
        if (nutMo) { e.preventDefault(); moHopThoai(nutMo.dataset.moModal); }
        const nutDong = e.target.closest('[data-dong-modal]');
        if (nutDong) { e.preventDefault(); dongHopThoai(nutDong.dataset.dongModal); }
        if (e.target.classList?.contains('enka-modal')) dongHopThoai(e.target.id);
    });
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') {
            const hop = [...document.querySelectorAll('.enka-modal')].find(x => !x.hidden);
            if (hop) dongHopThoai(hop.id);
        }
    });

    // Mọi lần gửi form đều kiểm tra giá trị và giải thích trạng thái chờ xử lý.
    document.addEventListener('submit', e => {
        // Hộp xác nhận nghiệp vụ chuyên biệt đã chặn sự kiện thì không hỏi lại bằng hộp trình duyệt.
        if (e.defaultPrevented) return;
        if (!kiemTraForm(e.target)) { e.preventDefault(); return; }
        // Bỏ qua nếu người dùng vừa xác nhận trong popup nội bộ (giao-dien.js), tránh hỏi hai lần.
        const daXacNhanNoiBo = e.target.dataset.daXacNhanNoiBo === '1';
        delete e.target.dataset.daXacNhanNoiBo;
        const canXacNhan = e.target.dataset.confirm || e.submitter?.dataset.confirm;
        if (canXacNhan && !daXacNhanNoiBo && !xacNhan(canXacNhan)) {
            e.preventDefault();
            thongBao('Đã hủy thao tác theo lựa chọn của bạn.');
            return;
        }
        if (!e.defaultPrevented) {
            if (e.target.matches('[data-tai-du-lieu]')) hienThiDangTai('Đang lấy dữ liệu...');
            else thongBao('Đang gửi yêu cầu đến hệ thống...');
        }
    });

    // Biến thông báo ASP.NET TempData thành toast dùng chung.
    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-thong-bao-tu-may-chu]').forEach(el => {
            thongBao(el.dataset.thongBaoTuMayChu, el.dataset.loaiThongBao || 'thanh-cong', 5200);
        });
    });

    window.EnkaUtil = { thongBao, hienThiDangTai, anDangTai, moHopThoai, dongHopThoai, xacNhan, locBang, layToken, guiDuLieu, kiemTraForm };
})();
