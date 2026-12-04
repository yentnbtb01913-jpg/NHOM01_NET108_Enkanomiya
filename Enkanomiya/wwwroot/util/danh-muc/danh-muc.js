/* ===========================================================================
   ENKANOMIYA - BẢNG DANH MỤC LỚN
   Mở/đóng bảng danh mục; đặt mép trên ngang thanh trái; bấm ra ngoài hoặc Escape thì đóng.
   ======================================================================== */
(() => {
    'use strict';
    // Có thể có nhiều bảng lớn (Danh mục, Thiết lập hệ thống); mở bảng này thì đóng bảng kia.
    const cacBang = [...document.querySelectorAll('[data-danh-muc-lon]')];
    cacBang.forEach(danhMuc => {
        const thanhTrai = danhMuc.closest('.enka-thanh-trai');

        function canhViTri() {
            const tren = Math.max(0, Math.round(thanhTrai?.getBoundingClientRect().top ?? 60));
            danhMuc.style.setProperty('--enka-dm-tren', `${tren}px`);
        }

        danhMuc.addEventListener('toggle', () => {
            if (!danhMuc.open) return;
            canhViTri();
            cacBang.forEach(x => { if (x !== danhMuc && x.open) x.open = false; });
        });
        window.addEventListener('resize', () => { if (danhMuc.open) canhViTri(); });
        window.addEventListener('scroll', () => { if (danhMuc.open) canhViTri(); }, { passive: true });

        // Bấm ra ngoài bảng thì đóng; bấm vào mục sổ xuống bên trong thì giữ nguyên.
        document.addEventListener('click', e => {
            if (danhMuc.open && !danhMuc.contains(e.target)) danhMuc.open = false;
        });
        document.addEventListener('keydown', e => {
            if (e.key === 'Escape' && danhMuc.open && !document.querySelector('.enka-popup-chuan:not([hidden])')) danhMuc.open = false;
        });
    });
})();
