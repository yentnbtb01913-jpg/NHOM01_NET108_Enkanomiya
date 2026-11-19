/* ============================================================================
   WEBSITE KHÁCH HÀNG ENKANOMIYA
   Điều khiển cuộn mượt, menu nhỏ, popup và thông báo cho trải nghiệm khách.
   ============================================================================ */
(() => {
    'use strict';

    // Mở popup, khóa cuộn nền và đưa tiêu điểm vào phần tử đầu tiên của biểu mẫu.
    function moHopThoai(id) {
        const hop = document.getElementById(id);
        if (!hop) return;
        hop.hidden = false;
        document.body.classList.add('khach-khoa-cuon');
        hop.querySelector('input, textarea, button')?.focus();
    }

    // Đóng popup và trả lại trạng thái cuộn thông thường cho trang.
    function dongHopThoai(id) {
        const hop = document.getElementById(id);
        if (!hop) return;
        hop.hidden = true;
        if (!document.querySelector('.khach-modal:not([hidden])')) document.body.classList.remove('khach-khoa-cuon');
    }

    // Hiển thị thông báo ngắn cho phản hồi sau khi gửi form.
    function thongBao(noiDung, loai = 'thanh-cong') {
        const cu = document.querySelector('.khach-toast');
        if (cu) cu.remove();
        const hop = document.createElement('div');
        hop.className = `khach-toast ${loai}`;
        hop.setAttribute('role', loai === 'loi' ? 'alert' : 'status');
        hop.textContent = noiDung;
        document.body.appendChild(hop);
        window.setTimeout(() => hop.remove(), 5200);
    }

    // Đồng bộ hiệu ứng thanh đầu với trạng thái cuộn của người dùng.
    function capNhatThanhDau() {
        document.querySelector('[data-thanh-dau]')?.classList.toggle('da-cuon', window.scrollY > 40);
    }

    document.addEventListener('click', suKien => {
        const nutMo = suKien.target.closest('[data-mo-modal]');
        if (nutMo) { suKien.preventDefault(); moHopThoai(nutMo.dataset.moModal); return; }
        const nutDong = suKien.target.closest('[data-dong-modal]');
        if (nutDong) { suKien.preventDefault(); dongHopThoai(nutDong.dataset.dongModal); return; }
        const nutChuyen = suKien.target.closest('[data-chuyen-modal]');
        if (nutChuyen) {
            suKien.preventDefault();
            const [hopCu, hopMoi] = nutChuyen.dataset.chuyenModal.split(':');
            dongHopThoai(hopCu);
            moHopThoai(hopMoi);
            return;
        }
        if (suKien.target.classList.contains('khach-modal')) dongHopThoai(suKien.target.id);

        const nutMenu = suKien.target.closest('[data-mo-menu]');
        if (nutMenu) {
            const dieuHuong = document.getElementById('khach-dieu-huong');
            const dangMo = dieuHuong?.classList.toggle('dang-mo') ?? false;
            nutMenu.setAttribute('aria-expanded', String(dangMo));
        }
    });

    document.addEventListener('keydown', suKien => {
        if (suKien.key !== 'Escape') return;
        document.querySelectorAll('.khach-modal:not([hidden])').forEach(hop => dongHopThoai(hop.id));
    });

    // Kiểm tra ngay phía trình duyệt; máy chủ vẫn kiểm tra dữ liệu lần cuối.
    document.querySelectorAll('.khach-form, .khach-dat-cho-form').forEach(form => form.addEventListener('submit', suKien => {
        if (form.checkValidity()) return;
        suKien.preventDefault();
        form.reportValidity();
        thongBao('Vui lòng kiểm tra các trường bắt buộc trước khi gửi.', 'loi');
    }));

    // Làm nổi khối nội dung khi khối đi vào vùng quan sát của người dùng.
    const boQuanSat = new IntersectionObserver(muc => {
        muc.forEach(mucHienTai => {
            if (mucHienTai.isIntersecting) mucHienTai.target.classList.add('da-hien');
        });
    }, { threshold: .14 });
    document.querySelectorAll('.khach-hien-dan').forEach(muc => boQuanSat.observe(muc));

    // Lọc nhóm món trong popup thực đơn bằng dữ liệu đang hiển thị trên trang.
    document.querySelectorAll('[data-loc-menu]').forEach(nut => nut.addEventListener('click', () => {
        const nhom = nut.dataset.locMenu;
        document.querySelectorAll('[data-loc-menu]').forEach(muc => muc.setAttribute('aria-selected', String(muc === nut)));
        document.querySelectorAll('[data-nhom-menu]').forEach(dong => {
            dong.hidden = nhom !== 'tat-ca' && dong.dataset.nhomMenu !== nhom;
        });
    }));

    document.querySelectorAll('[data-thong-bao-tu-may-chu]').forEach(muc => {
        thongBao(muc.dataset.thongBaoTuMayChu, muc.dataset.loaiThongBao || 'thanh-cong');
        muc.remove();
    });
    window.addEventListener('scroll', capNhatThanhDau, { passive: true });
    capNhatThanhDau();
})();
