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
    });
})();
