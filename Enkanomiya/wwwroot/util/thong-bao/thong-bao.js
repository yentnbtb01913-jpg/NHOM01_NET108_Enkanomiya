/* ===========================================================================
   ENKANOMIYA - THÔNG BÁO DÙNG CHUNG (góc phải phía trên màn hình)
   Mẫu thông báo DUY NHẤT của toàn website (nội bộ và trang khách hàng).
   - EnkaThongBao.hien(noiDung, loai, thoiGian)
     loai: "thanh-cong" | "loi" | "canh-bao" | "thong-tin"; thoiGian = 0 thì không tự ẩn.
   - Thông báo từ máy chủ (TempData) được partial _ThongBao.cshtml đặt sẵn trong
     các thẻ ẩn [data-thong-bao-tu-may-chu]; file này tự đọc và hiển thị khi tải trang.
   Cần nạp kèm wwwroot/util/bieu-tuong/bieu-tuong.js để có icon.
   ======================================================================== */
(() => {
    'use strict';

    const TOI_DA = 4;
    const ICON = { 'thanh-cong': 'circle-check', 'loi': 'circle-x', 'canh-bao': 'triangle-alert', 'thong-tin': 'info' };
    const TIEU_DE = { 'thanh-cong': 'Thành công', 'loi': 'Có lỗi', 'canh-bao': 'Lưu ý', 'thong-tin': 'Thông báo' };

    function layChong() {
        let chong = document.getElementById('enka-thong-bao-chong');
        if (!chong) {
            chong = document.createElement('section');
            chong.id = 'enka-thong-bao-chong';
            chong.className = 'enka-tb-chong';
            chong.setAttribute('aria-live', 'polite');
            document.body.appendChild(chong);
        }
        return chong;
    }

    function an(hop) {
        if (!hop || hop.dataset.dangAn) return;
        hop.dataset.dangAn = '1';
        hop.classList.add('dang-an');
        window.setTimeout(() => hop.remove(), 220);
    }

    function hien(noiDung, loai = 'thong-tin', thoiGian = 4200) {
        if (!noiDung) return null;
        if (!ICON[loai]) loai = 'thong-tin';
        const chong = layChong();
        // Không lặp lại đúng nội dung đang hiển thị.
        const trung = [...chong.children].find(x => x.dataset.noiDung === String(noiDung) && !x.dataset.dangAn);
        if (trung) an(trung);
        while (chong.children.length >= TOI_DA) chong.firstElementChild.remove();

        const hop = document.createElement('div');
        hop.className = `enka-tb ${loai}`;
        hop.dataset.noiDung = String(noiDung);
        hop.setAttribute('role', loai === 'loi' ? 'alert' : 'status');
        const bieuTuong = window.EnkaBieuTuong ? window.EnkaBieuTuong(ICON[loai], 'lon') : '';
        hop.innerHTML = `<span class="enka-tb-icon">${bieuTuong}</span>
            <div class="enka-tb-noi-dung"><strong></strong><p></p></div>
            <button type="button" class="enka-tb-dong" aria-label="Đóng thông báo">${window.EnkaBieuTuong ? window.EnkaBieuTuong('x', 'nho') : '×'}</button>`;
        hop.querySelector('strong').textContent = TIEU_DE[loai];
        hop.querySelector('p').textContent = noiDung;
        hop.querySelector('.enka-tb-dong').addEventListener('click', () => an(hop));
        if (thoiGian > 0) {
            hop.style.setProperty('--enka-tb-thoi-gian', `${thoiGian}ms`);
            hop.classList.add('tu-an');
            let hen = window.setTimeout(() => an(hop), thoiGian);
            // Rê chuột vào thì tạm dừng để kịp đọc.
            hop.addEventListener('mouseenter', () => { window.clearTimeout(hen); hop.classList.add('tam-dung'); });
            hop.addEventListener('mouseleave', () => { hop.classList.remove('tam-dung'); hen = window.setTimeout(() => an(hop), 1800); });
        }
        chong.appendChild(hop);
        return hop;
    }

    // Đọc thông báo máy chủ đặt sẵn trong trang.
    function docTuMayChu() {
        document.querySelectorAll('[data-thong-bao-tu-may-chu]').forEach(el => {
            hien(el.dataset.thongBaoTuMayChu, el.dataset.loaiThongBao || 'thanh-cong', 5200);
            el.remove();
        });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', docTuMayChu);
    else docTuMayChu();

    window.EnkaThongBao = { hien, an };
})();
