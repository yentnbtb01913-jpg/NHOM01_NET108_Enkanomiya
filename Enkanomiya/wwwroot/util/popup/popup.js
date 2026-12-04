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

    // Hộp 3 nút như CUKCUK: "Dữ liệu đã thay đổi, bạn có muốn cất không?" Có = cất · Không = đóng bỏ thay đổi · Hủy bỏ = ở lại.
    function hoiCat(hop) {
        let hoi = document.getElementById('hop-hoi-cat');
        if (!hoi) {
            hoi = document.createElement('div');
            hoi.id = 'hop-hoi-cat';
            hoi.className = 'enka-modal';
            hoi.hidden = true;
            hoi.innerHTML = '<div class="enka-cua-so nho" role="dialog" aria-modal="true" aria-labelledby="tieu-de-hoi-cat"><div class="enka-dau-modal"><h2 id="tieu-de-hoi-cat">Enkanomiya - Quản lý nhà hàng</h2><button type="button" class="enka-dong" data-hoi-cat="huy" aria-label="Đóng">×</button></div>'
                + '<div class="enka-than-modal"><p>Dữ liệu đã thay đổi, bạn có muốn cất không?</p></div>'
                + '<div class="enka-chan-modal"><button type="button" class="enka-nut enka-nut-chinh" data-hoi-cat="co">Có</button><button type="button" class="enka-nut" data-hoi-cat="khong">Không</button><button type="button" class="enka-nut" data-hoi-cat="huy">Hủy bỏ</button></div></div>';
            hoi.style.zIndex = '1900';
            document.body.appendChild(hoi);
        }
        hoi.onclick = e => {
            const chon = e.target.closest('[data-hoi-cat]')?.dataset.hoiCat;
            if (!chon) return;
            hoi.hidden = true;
            const form = hop.querySelector('form[data-canh-bao-thay-doi]');
            if (chon === 'khong') { if (form) form.dataset.daThayDoi = 'false'; hop.hidden = true; }
            if (chon === 'co' && form) {
                // "Có" đã là xác nhận của người dùng: không hỏi lại bằng popup xác nhận thao tác.
                form.dataset.daXacNhan = '1';
                form.requestSubmit(form.querySelector('[type=submit][data-nut-cat]') || form.querySelector('[type=submit]') || undefined);
            }
        };
        hoi.hidden = false;
        hoi.querySelector('[data-hoi-cat="co"]').focus();
    }

    // Có thay đổi chưa lưu thì hỏi bằng popup xác nhận chung (giao-dien.js), không dùng hộp thoại trình duyệt.
    function dong(id) {
        const hop = layPopup(id);
        if (!hop) return false;
        if (canHoiKhiDong(hop) && hop.dataset.hoiCatKhiDong === 'true') { hoiCat(hop); return false; }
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
        const hoi = document.getElementById('hop-hoi-cat');
        if (hoi && !hoi.hidden) { e.preventDefault(); hoi.hidden = true; return; }
        const hop = [...document.querySelectorAll('.enka-popup-chuan')].filter(x => !x.hidden).at(-1);
        if (hop) { e.preventDefault(); dong(hop.id); }
    });

    window.EnkaPopup = { mo, dong };
})();
