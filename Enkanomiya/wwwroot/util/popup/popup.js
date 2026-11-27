/* ===========================================================================
   ENKANOMIYA - POPUP DÙNG CHUNG
   Điều khiển duy nhất cho popup chuẩn: mở, đóng, phím Escape và cảnh báo thay đổi.
   ======================================================================== */
(() => {
    'use strict';

    function layPopup(id) {
        return document.getElementById(id);
    }

    function canHoiKhiDong(hop) {
        const form = hop?.querySelector('form[data-canh-bao-thay-doi]');
        return !!(hop && form && hop.dataset.canhBaoKhiDong === 'true' && form.dataset.daThayDoi === 'true');
    }

    function mo(id) {
        const hop = layPopup(id);
        if (!hop) return;
        hop.hidden = false;
        hop.querySelector('input:not([type=hidden]), select, button')?.focus();
    }

    // Có thay đổi chưa lưu thì hỏi bằng popup xác nhận chung (giao-dien.js), không dùng hộp thoại trình duyệt.
    function dong(id) {
        const hop = layPopup(id);
        if (!hop) return false;
        if (canHoiKhiDong(hop) && typeof window.moXacNhanNghiepVu === 'function') {
            window.moXacNhanNghiepVu('Các thay đổi chưa lưu sẽ bị bỏ. Bạn có muốn đóng cửa sổ này không?', () => { hop.hidden = true; });
            return false;
        }
        hop.hidden = true;
        return true;
    }

    document.addEventListener('click', e => {
        const nutMo = e.target.closest('[data-mo-popup]');
        if (nutMo) { e.preventDefault(); mo(nutMo.dataset.moPopup); return; }

        const nutDong = e.target.closest('[data-dong-popup]');
        if (nutDong) { e.preventDefault(); dong(nutDong.dataset.dongPopup); return; }

        if (e.target.classList?.contains('enka-popup-chuan')) dong(e.target.id);
    });

    document.addEventListener('keydown', e => {
        if (e.key !== 'Escape') return;
        // Đang mở hộp xác nhận thì Esc chỉ đóng hộp xác nhận.
        if (document.getElementById('hop-xac-nhan-nghiep-vu')?.hidden === false) return;
        const hop = [...document.querySelectorAll('.enka-popup-chuan')].filter(x => !x.hidden).at(-1);
        if (hop) { e.preventDefault(); dong(hop.id); }
    });

    window.EnkaPopup = { mo, dong };
})();
