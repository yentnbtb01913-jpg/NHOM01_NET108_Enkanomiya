/* ===========================================================================
   ENKANOMIYA - QUÊN MẬT KHẨU / ĐỔI MẬT KHẨU (Lab 5)
   - Ô OTP: chỉ nhận chữ số, đủ 6 số thì tự gửi.
   - Nút gửi: khóa lại khi đang gửi để không bấm 2 lần (tránh gửi 2 thư OTP).
   - Đổi mật khẩu: hộp "Hiện mật khẩu" cho cả 3 ô.
   ======================================================================== */
(() => {
    'use strict';
    const oOtp = document.getElementById('otp-ma');
    if (oOtp) {
        oOtp.addEventListener('input', () => {
            oOtp.value = oOtp.value.replace(/\D/g, '').slice(0, 6);
            if (oOtp.value.length === 6) oOtp.form.requestSubmit();
        });
    }
    document.querySelectorAll('.enka-dang-nhap-form form').forEach(f => f.addEventListener('submit', () => {
        const nut = f.querySelector('button[type=submit]');
        if (nut) { nut.disabled = true; nut.dataset.chu = nut.textContent; nut.textContent = 'ĐANG XỬ LÝ...'; }
    }));
    const hien = document.querySelector('[data-tk-hien-mat-khau]');
    hien?.addEventListener('change', () => {
        document.querySelectorAll('#form-doi-mat-khau input[name^="matKhau"], #form-doi-mat-khau input[name="nhapLaiMatKhau"]')
            .forEach(o => { o.type = hien.checked ? 'text' : 'password'; });
    });
})();