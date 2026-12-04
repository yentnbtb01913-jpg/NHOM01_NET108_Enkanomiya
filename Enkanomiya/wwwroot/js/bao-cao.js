// Đồng bộ ba điều khiển ngày và hiển thị lớp tải trong lúc báo cáo được truy vấn.
(() => {
    document.addEventListener('DOMContentLoaded', () => {
        const form = document.querySelector('[data-form-bao-cao]');
        const ky = form?.querySelector('[data-ky-bao-cao]');
        const tuNgay = form?.querySelector('[data-tu-ngay]');
        const denNgay = form?.querySelector('[data-den-ngay]');
        const lopTai = document.getElementById('lop-tai-bao-cao');

        function dinhDangNgay(ngay) {
            return ngay.toISOString().slice(0, 10);
        }

        function datThangNay() {
            const homNay = new Date();
            tuNgay.value = dinhDangNgay(new Date(homNay.getFullYear(), homNay.getMonth(), 1));
            denNgay.value = dinhDangNgay(homNay);
        }

        ky?.addEventListener('change', () => {
            if (ky.value === 'ThangNay') datThangNay();
        });
        [tuNgay, denNgay].forEach(oNgay => oNgay?.addEventListener('change', () => {
            ky.value = 'TuChon';
        }));
        form?.addEventListener('submit', () => { if (lopTai) lopTai.hidden = false; });
        document.querySelector('[data-tai-bao-cao]')?.addEventListener('submit', () => { if (lopTai) lopTai.hidden = false; });
        // Tổng hợp báo cáo: In toàn trang.
        document.querySelector('[data-bc-in]')?.addEventListener('click', () => window.print());
        // Chi phí theo mục: bấm ô mục chi để lọc cột "Mục chi" của bảng (bấm lại để bỏ lọc).
        const cacO = [...document.querySelectorAll('[data-bc-loc-muc]')];
        if (cacO.length) {
            const cotMuc = [...document.querySelectorAll('#bang-bao-cao thead tr:first-child th')].findIndex(th => th.textContent.trim() === 'Mục chi');
            const oLoc = cotMuc >= 0 ? document.querySelector(`#bang-bao-cao [data-loc-cot="${cotMuc}"]`) : null;
            cacO.forEach(o => o.addEventListener('click', () => {
                if (!oLoc) return;
                const bat = o.getAttribute('aria-pressed') !== 'true';
                cacO.forEach(x => x.setAttribute('aria-pressed', 'false'));
                o.setAttribute('aria-pressed', bat ? 'true' : 'false');
                oLoc.value = bat ? o.dataset.bcLocMuc : '';
                oLoc.dispatchEvent(new Event('input', { bubbles: true }));
                oLoc.dispatchEvent(new Event('change', { bubbles: true }));
            }));
            oLoc?.addEventListener('change', () => cacO.forEach(x => x.setAttribute('aria-pressed', x.dataset.bcLocMuc === oLoc.value ? 'true' : 'false')));
        }
    });
})();
