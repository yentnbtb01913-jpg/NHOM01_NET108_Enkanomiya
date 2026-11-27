/* ===========================================================================
   ENKANOMIYA - TRANG ĐĂNG NHẬP
   - Con mắt trong ô mật khẩu: bấm để hiện / ẩn mật khẩu.
   - Trình chiếu 3 ảnh nhân viên: tự chuyển mỗi 4,5 giây, bấm chấm để chọn ảnh,
     dừng khi rê chuột vào hoặc khi tab bị ẩn; ảnh lỗi thì tự bỏ khỏi trình chiếu.
   ======================================================================== */
(() => {
    'use strict';

    // ----- Hiện / ẩn mật khẩu -----
    const nutMat = document.getElementById('hienMatKhau');
    const oMatKhau = document.getElementById('mat-khau');
    nutMat?.addEventListener('click', () => {
        const dangAn = oMatKhau.type === 'password';
        oMatKhau.type = dangAn ? 'text' : 'password';
        nutMat.setAttribute('aria-pressed', String(dangAn));
        nutMat.setAttribute('aria-label', dangAn ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
        nutMat.title = dangAn ? 'Ẩn mật khẩu' : 'Hiện mật khẩu';
        // Thẻ <svg> không có thuộc tính .hidden như phần tử HTML, nên bật/tắt bằng attribute.
        nutMat.querySelector('.dn-mat-dong').toggleAttribute('hidden', dangAn);
        nutMat.querySelector('.dn-mat-mo').toggleAttribute('hidden', !dangAn);
        oMatKhau.focus();
    });

    // ----- Trình chiếu ảnh -----
    const khung = document.querySelector('[data-dn-trinh-chieu]');
    const vungCham = document.querySelector('[data-dn-cham]');
    if (!khung || !vungCham) return;
    const THOI_GIAN = 4500;
    const giamChuyenDong = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    let dsAnh = [...khung.querySelectorAll('.dn-anh')];
    let viTri = 0;
    let hen = null;

    function veCham() {
        vungCham.innerHTML = '';
        dsAnh.forEach((anh, i) => {
            const nut = document.createElement('button');
            nut.type = 'button';
            nut.setAttribute('aria-label', `Ảnh ${i + 1}`);
            nut.addEventListener('click', () => { chuyen(i); batDau(); });
            vungCham.appendChild(nut);
        });
        vungCham.hidden = dsAnh.length < 2;
        capNhatCham();
    }
    function capNhatCham() {
        [...vungCham.children].forEach((n, i) => n.setAttribute('aria-current', String(i === viTri)));
    }

    function chuyen(moi) {
        if (!dsAnh.length) return;
        moi = (moi + dsAnh.length) % dsAnh.length;
        if (moi === viTri && dsAnh[viTri].classList.contains('dang-hien')) return;
        const cu = dsAnh[viTri];
        cu.classList.remove('dang-hien');
        cu.classList.add('vua-an');
        setTimeout(() => cu.classList.remove('vua-an'), 800);
        viTri = moi;
        dsAnh[viTri].classList.add('dang-hien');
        capNhatCham();
    }

    const dung = () => { clearInterval(hen); hen = null; };
    function batDau() {
        dung();
        if (!giamChuyenDong && dsAnh.length > 1) hen = setInterval(() => chuyen(viTri + 1), THOI_GIAN);
    }

    // Ảnh không tải được thì bỏ khỏi trình chiếu, không để khung trống.
    dsAnh.forEach(anh => {
        const img = anh.querySelector('img');
        const boAnh = () => {
            const dangHien = anh.classList.contains('dang-hien');
            anh.remove();
            dsAnh = dsAnh.filter(x => x !== anh);
            viTri = Math.min(viTri, Math.max(0, dsAnh.length - 1));
            if (dangHien && dsAnh.length) dsAnh[viTri].classList.add('dang-hien');
            veCham();
            batDau();
        };
        if (img.complete && img.naturalWidth === 0) boAnh();
        else img.addEventListener('error', boAnh, { once: true });
    });

    khung.addEventListener('mouseenter', dung);
    khung.addEventListener('mouseleave', batDau);
    document.addEventListener('visibilitychange', () => (document.hidden ? dung() : batDau()));

    veCham();
    batDau();
})();
