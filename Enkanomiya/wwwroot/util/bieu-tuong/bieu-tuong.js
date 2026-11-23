/* Vẽ icon đơn sắc trong JavaScript, cùng sprite với BieuTuongUtil.Ve() phía máy chủ.
   Ví dụ: element.innerHTML = EnkaBieuTuong('check') + ' Đã lưu'; */
(() => {
    'use strict';
    const SPRITE = '/util/bieu-tuong/bieu-tuong.svg?v=2';
    window.EnkaBieuTuong = (ten, lopThem = '') =>
        `<svg class="bt ${lopThem}" aria-hidden="true" focusable="false"><use href="${SPRITE}#${String(ten).replace(/[^a-z0-9-]/g, '')}"></use></svg>`;
})();
