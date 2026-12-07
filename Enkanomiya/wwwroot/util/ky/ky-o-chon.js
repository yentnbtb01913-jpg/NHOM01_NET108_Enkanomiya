/* ===========================================================================
   ENKANOMIYA - UTIL › Ô CHỌN KỲ GẮN VỚI TỪ NGÀY / ĐẾN NGÀY (dùng chung, cần util/ky/ky.js)
   Trong một form: <select data-ky-chon> + <input type="date" data-ky-tu> + <input type="date" data-ky-den>.
   - Chọn kỳ (Hôm nay, Tuần này, Tháng này...) → tự điền Từ ngày / Đến ngày (người dùng vẫn bấm Lọc / Lấy dữ liệu).
   - Sửa tay ngày → ô Kỳ tự chuyển sang kỳ trùng khớp, không trùng kỳ nào thì "Khác".
   - Khi mở trang: ô Kỳ hiện đúng kỳ ứng với khoảng ngày đang lọc (không khớp thì "Khác").
   ======================================================================== */
(() => {
    'use strict';
    if (!window.EnkaKy) return;
    document.querySelectorAll('select[data-ky-chon]').forEach(o => {
        const vung = o.closest('form') || document;
        const tu = vung.querySelector('[data-ky-tu]'), den = vung.querySelector('[data-ky-den]');
        if (!tu || !den) return;
        // Kỳ có khoảng ngày trùng với hai ô ngày hiện tại; không có thì "Khac".
        function kyKhop() {
            for (const op of o.options) {
                const kq = EnkaKy.tinh(op.value);
                if (kq && EnkaKy.iso(kq[0]) === tu.value && EnkaKy.iso(kq[1]) === den.value) return op.value;
            }
            return 'Khac';
        }
        o.value = kyKhop();
        o.addEventListener('change', () => {
            const kq = EnkaKy.tinh(o.value);
            if (!kq) return;
            tu.value = EnkaKy.iso(kq[0]); den.value = EnkaKy.iso(kq[1]);
        });
        [tu, den].forEach(x => x.addEventListener('input', () => { o.value = kyKhop(); }));
    });
})();
