/* ===========================================================================
   ENKANOMIYA - POPUP ĐỔI MẬT KHẨU (Lab 5, Yên chốt 05/12)
   - Mở từ menu tài khoản của nhân viên (không có trang riêng).
   - Bấm Lưu → hộp xác nhận nghiệp vụ → gửi AJAX; lỗi báo ở góc phải và tô đỏ đúng ô.
   - Thành công: đóng popup, xóa trắng form, ở lại màn hình đang làm.
   - Hộp "Hiện mật khẩu" dùng chung xử lý trong quen-mat-khau.js.
   ======================================================================== */
(() => {
    'use strict';
    const ID_POPUP = 'hop-doi-mat-khau';
    const form = document.getElementById('form-doi-mat-khau');
    if (!form) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);

    function xoaLoi() { form.querySelectorAll('.co-loi').forEach(o => o.classList.remove('co-loi')); }
    function baoLoi(noiDung, tenO) {
        thongBao(noiDung, 'loi');
        const o = tenO && form.elements[tenO];
        if (o) { o.classList.add('co-loi'); o.focus(); o.select?.(); }
    }

    // Kiểm tra nhanh trên máy trước khi gửi; máy chủ vẫn kiểm tra lại đầy đủ.
    function kiemTra() {
        xoaLoi();
        const cu = form.elements.matKhauHienTai, moi = form.elements.matKhauMoi, lai = form.elements.nhapLaiMatKhau;
        if (!cu.value) { baoLoi('Vui lòng nhập mật khẩu hiện tại.', 'matKhauHienTai'); return false; }
        if (!moi.value) { baoLoi('Vui lòng nhập mật khẩu mới.', 'matKhauMoi'); return false; }
        if (!lai.value) { baoLoi('Vui lòng nhập lại mật khẩu mới.', 'nhapLaiMatKhau'); return false; }
        return true;
    }

    async function gui() {
        const nut = form.querySelector('button[type=submit]');
        nut.disabled = true;
        try {
            const phanHoi = await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin', headers: { Accept: 'application/json' } });
            if (!phanHoi.ok) throw new Error(`Máy chủ trả mã ${phanHoi.status}.`);
            const kq = await phanHoi.json();
            if (!kq.thanhCong) { baoLoi(kq.thongBao, kq.truong); return; }
            window.EnkaPopup?.dong(ID_POPUP);
            form.reset();
            form.querySelectorAll('input[type=text][name]').forEach(o => { o.type = 'password'; });
            thongBao(kq.thongBao, 'thanh-cong');
        } catch (loi) {
            thongBao(`Không đổi được mật khẩu: ${loi.message}`, 'loi');
        } finally {
            nut.disabled = false;
        }
    }

    form.addEventListener('submit', e => {
        e.preventDefault();
        if (!kiemTra()) return;
        window.moXacNhanNghiepVu('Đổi mật khẩu tài khoản của bạn?', gui);
    });
    form.addEventListener('input', e => e.target.classList.remove('co-loi'));

    // Mở popup: đóng menu tài khoản đang xổ, xóa trắng form cũ.
    document.addEventListener('click', e => {
        const nut = e.target.closest('[data-mo-doi-mat-khau]');
        if (!nut) return;
        e.preventDefault();
        nut.closest('details')?.removeAttribute('open');
        form.reset(); xoaLoi();
        window.EnkaPopup?.mo(ID_POPUP);
    });
})();
