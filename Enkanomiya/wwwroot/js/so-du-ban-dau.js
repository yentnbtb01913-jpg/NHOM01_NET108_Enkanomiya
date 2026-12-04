/* ===========================================================================
   ENKANOMIYA - NHẬP SỐ DƯ BAN ĐẦU
   Định dạng số tiền khi gõ (1.250.000), cộng tổng, thành tiền tồn kho, lọc dòng.
   ======================================================================== */
(() => {
    'use strict';
    const form = document.querySelector('[data-sdbd-form]');
    if (!form) return;
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const chuSo = s => String(s || '').replace(/\D/g, '');
    const tong = form.querySelector('[data-sdbd-tong]');

    // Tiền: chỉ giữ chữ số, tối đa 15 chữ số, hiển thị dấu chấm ngăn cách hàng nghìn.
    function dinhDang(o) {
        const so = chuSo(o.value).replace(/^0+(?=\d)/, '').slice(0, 15);
        o.value = so ? vn.format(Number(so)) : '';
    }
    function congTien() {
        if (!tong || form.hasAttribute('data-sdbd-kho')) return;
        const t = [...form.querySelectorAll('[data-sdbd-tien]')].reduce((a, o) => a + Number(chuSo(o.value) || 0), 0);
        tong.textContent = vn.format(t);
    }
    form.querySelectorAll('[data-sdbd-tien]').forEach(o => {
        o.addEventListener('input', () => { dinhDang(o); congTien(); });
        o.addEventListener('focus', () => o.select());
    });

    // Tồn kho: thành tiền từng dòng, tổng giá trị, số dòng có tồn; lọc theo từ khóa / chỉ dòng đã nhập.
    const dongKho = [...form.querySelectorAll('[data-sdbd-dong]')];
    const so = v => { const n = Number(v); return Number.isFinite(n) && n > 0 ? n : 0; };
    function tinhDong(d) {
        const sl = so(d.querySelector('[data-sdbd-sl]').value), gia = so(d.querySelector('[data-sdbd-gia]').value);
        const tt = Math.round(sl * gia);
        d.querySelector('[data-sdbd-thanh-tien]').textContent = sl > 0 && tt > 0 ? vn.format(tt) : '';
        d.classList.toggle('co-gia-tri', sl > 0);
        return { sl, tt };
    }
    function congKho() {
        let tien = 0, dem = 0;
        dongKho.forEach(d => { const r = tinhDong(d); tien += r.tt; if (r.sl > 0) dem++; });
        if (tong) tong.textContent = vn.format(tien);
        const o = form.querySelector('[data-sdbd-dem]');
        if (o) o.textContent = dem;
    }
    const tim = form.querySelector('[data-sdbd-tim]'), chiCo = form.querySelector('[data-sdbd-chi-co]');
    function loc() {
        const tu = (tim?.value || '').trim();
        dongKho.forEach(d => {
            const khop = !tu || (window.EnkaTimKiem?.khopTuKhoa ? EnkaTimKiem.khopTuKhoa(d.dataset.tim, tu) : d.dataset.tim.toLowerCase().includes(tu.toLowerCase()));
            d.hidden = !khop || (chiCo?.checked && !d.classList.contains('co-gia-tri'));
        });
    }
    if (dongKho.length) {
        form.addEventListener('input', e => { if (e.target.matches('[data-sdbd-sl], [data-sdbd-gia]')) { e.target.classList.toggle('co-loi', Number(e.target.value) < 0); congKho(); } });
        tim?.addEventListener('input', loc);
        chiCo?.addEventListener('change', loc);
        congKho();
    }

    // Chặn số âm trước khi qua bước xác nhận (listener của form chạy trước luồng data-confirm).
    form.addEventListener('submit', e => {
        const am = [...form.querySelectorAll('[data-sdbd-sl], [data-sdbd-gia]')].find(o => Number(o.value) < 0);
        if (am) {
            e.preventDefault(); e.stopImmediatePropagation();
            am.closest('tr').hidden = false; am.focus();
            window.EnkaUtil?.thongBao?.('Số lượng và đơn giá không được âm.', 'loi');
        }
    });
})();
