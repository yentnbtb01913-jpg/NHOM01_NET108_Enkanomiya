/* ===========================================================================
   ENKANOMIYA - THANH KÉO CHIA LƯỚI TRÊN / CHI TIẾT DƯỚI (Yên chốt 06/12)
   - Khung Chi tiết có data-keo-chia: chèn thanh kéo ngay phía trên; lưới trên là .qt-luoi gần nhất phía trước.
   - Kéo lên: Chi tiết cao ra, lưới trên thấp lại; kéo xuống thì ngược lại. Hai lưới dùng hết chiều cao tới đáy màn hình.
   - Lưới trên luôn còn khoảng 4 dòng, Chi tiết luôn còn tiêu đề + 2 dòng.
   - Nháy đúp thanh kéo: về chiều cao mặc định. Bàn phím: chọn thanh kéo rồi nhấn ↑ / ↓.
   - Không nhớ vị trí: mở lại trang là về mặc định.
   ======================================================================== */
(() => {
    'use strict';
    const TOI_THIEU_TREN = 160;   // tiêu đề + dòng lọc + khoảng 4 dòng
    const TOI_THIEU_DUOI = 94;    // tiêu đề + 2 dòng
    const BUOC_PHIM = 25;         // một dòng lưới

    function luoiTren(khung) {
        let e = khung.previousElementSibling;
        while (e && !e.classList.contains('qt-luoi')) e = e.previousElementSibling;
        return e;
    }

    // Đặt cứng chiều cao (bỏ co giãn flex / giới hạn CSS của lưới) để hai bên chia đúng theo vị trí kéo.
    function datChieuCao(o, cao) { Object.assign(o.style, { height: `${Math.round(cao)}px`, maxHeight: 'none', minHeight: '0', flex: '0 0 auto' }); }
    function veMacDinh(tren, duoi) { [tren, duoi].forEach(o => Object.assign(o.style, { height: '', maxHeight: '', minHeight: '', flex: '' })); }

    // Khoảng trắng còn thừa dưới khung Chi tiết (tới đáy màn hình) cũng được chia cho hai lưới.
    function khoangThua(khung) { return Math.max(0, Math.floor(window.innerHeight - khung.getBoundingClientRect().bottom - 6)); }

    // Chia lại: dời ranh giới đi "dich" px (âm = kéo lên); hai lưới dùng hết chiều cao tới đáy màn hình.
    function chia(tren, duoi, caoTren, caoDuoi, dich) {
        const tong = caoTren + caoDuoi;
        let moiTren = Math.min(Math.max(caoTren + dich, TOI_THIEU_TREN), tong - TOI_THIEU_DUOI);
        if (tong < TOI_THIEU_TREN + TOI_THIEU_DUOI) moiTren = caoTren;
        datChieuCao(tren, moiTren);
        datChieuCao(duoi, tong - moiTren);
    }

    function ganThanhKeo(khung) {
        const tren = luoiTren(khung);
        const duoi = khung.querySelector('.qt-chi-tiet-luoi');
        if (!tren || !duoi || khung.previousElementSibling?.classList.contains('enka-keo-chia')) return;
        const thanh = document.createElement('div');
        thanh.className = 'enka-keo-chia';
        thanh.tabIndex = 0;
        thanh.setAttribute('role', 'separator');
        thanh.setAttribute('aria-orientation', 'horizontal');
        thanh.setAttribute('aria-label', 'Kéo lên / xuống để chia chiều cao lưới và Chi tiết');
        thanh.title = 'Kéo lên / xuống để chia chiều cao · Nháy đúp: về mặc định';
        khung.before(thanh);

        thanh.addEventListener('pointerdown', e => {
            if (e.button !== 0) return;
            e.preventDefault();
            const batDau = e.clientY, caoTren = tren.offsetHeight, caoDuoi = duoi.offsetHeight + khoangThua(khung);
            thanh.setPointerCapture(e.pointerId);
            thanh.classList.add('dang-keo');
            document.body.classList.add('enka-dang-keo-chia');
            const keo = ev => chia(tren, duoi, caoTren, caoDuoi, ev.clientY - batDau);
            const tha = () => {
                thanh.classList.remove('dang-keo');
                document.body.classList.remove('enka-dang-keo-chia');
                thanh.removeEventListener('pointermove', keo);
                thanh.removeEventListener('pointerup', tha);
                thanh.removeEventListener('pointercancel', tha);
            };
            thanh.addEventListener('pointermove', keo);
            thanh.addEventListener('pointerup', tha);
            thanh.addEventListener('pointercancel', tha);
        });
        thanh.addEventListener('dblclick', () => veMacDinh(tren, duoi));
        thanh.addEventListener('keydown', e => {
            if (e.key !== 'ArrowUp' && e.key !== 'ArrowDown') return;
            e.preventDefault();
            chia(tren, duoi, tren.offsetHeight, duoi.offsetHeight + khoangThua(khung), e.key === 'ArrowUp' ? -BUOC_PHIM : BUOC_PHIM);
        });
    }

    function batDau() { document.querySelectorAll('.enka-vung-quan-ly [data-keo-chia]').forEach(ganThanhKeo); }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', batDau);
    else batDau();
})();
