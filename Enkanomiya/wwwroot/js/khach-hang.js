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

    // Video trang chủ: tự phát không tiếng; khách nhấn lớp phủ thì bật tiếng, phát lại từ đầu và hiện thanh điều khiển.
    document.querySelectorAll('[data-video-khung]').forEach(khung => {
        const video = khung.querySelector('video');
        const nutBatTieng = khung.querySelector('[data-bat-tieng-video]');
        if (!video || !nutBatTieng) return;
        nutBatTieng.addEventListener('click', () => {
            video.muted = false;
            video.loop = false;
            video.currentTime = 0;
            video.controls = true;
            video.play().catch(() => { });
            nutBatTieng.hidden = true;
        });
    });

    // ---------------------------------------------------------------------------
    // HIỆU ỨNG ĐỘNG cho trang chủ và trang Về chúng tôi
    // ---------------------------------------------------------------------------
    const giamChuyenDong = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    document.body.classList.add('khach-co-hieu-ung');

    // Gán độ trễ tăng dần cho các phần tử nằm chung một khối để chúng hiện lần lượt.
    function ganDoTreTheoNhom(danhSach) {
        const demTheoCha = new Map();
        danhSach.forEach(phanTu => {
            if (phanTu.style.getPropertyValue('--tre')) return;
            const cha = phanTu.parentElement;
            const thuTu = demTheoCha.get(cha) ?? 0;
            demTheoCha.set(cha, thuTu + 1);
            const treRieng = Number(phanTu.dataset.tre ?? NaN);
            phanTu.style.setProperty('--tre', `${Number.isFinite(treRieng) ? treRieng : thuTu * 130}ms`);
        });
    }

    // Quan sát phần tử [data-hieu-ung] và .khach-hien-dan: hiện khi cuộn tới (chỉ chạy một lần).
    const phanTuHieuUng = Array.from(document.querySelectorAll('[data-hieu-ung], .khach-hien-dan'));
    ganDoTreTheoNhom(phanTuHieuUng);
    if (giamChuyenDong || !('IntersectionObserver' in window)) {
        phanTuHieuUng.forEach(phanTu => phanTu.classList.add('da-hien'));
    } else {
        const boQuanSatHieuUng = new IntersectionObserver(danhSachMuc => {
            danhSachMuc.forEach(muc => {
                if (!muc.isIntersecting) return;
                muc.target.classList.add('da-hien');
                boQuanSatHieuUng.unobserve(muc.target);
            });
        }, { threshold: .12, rootMargin: '0px 0px -40px 0px' });
        phanTuHieuUng.forEach(phanTu => boQuanSatHieuUng.observe(phanTu));
    }

    // Nền trượt chậm hơn tốc độ cuộn (parallax) cho phần tử có data-thi-sai; tắt trên màn hình nhỏ.
    const phanTuThiSai = Array.from(document.querySelectorAll('[data-thi-sai]'));
    let dangChoKhungHinh = false;
    function capNhatThiSai() {
        dangChoKhungHinh = false;
        const manHinhNho = window.innerWidth < 860;
        phanTuThiSai.forEach(phanTu => {
            if (manHinhNho) { phanTu.style.removeProperty('--dich-y'); return; }
            const khung = phanTu.getBoundingClientRect();
            if (khung.bottom < 0 || khung.top > window.innerHeight) return;
            const tiLe = Number(phanTu.dataset.thiSai) || .15;
            const lechTam = (khung.top + khung.height / 2) - window.innerHeight / 2;
            const dich = Math.max(-50, Math.min(50, -lechTam * tiLe));
            phanTu.style.setProperty('--dich-y', `${dich.toFixed(1)}px`);
        });
    }
    function yeuCauThiSai() {
        if (dangChoKhungHinh || giamChuyenDong) return;
        dangChoKhungHinh = true;
        window.requestAnimationFrame(capNhatThiSai);
    }
    if (phanTuThiSai.length) {
        window.addEventListener('scroll', yeuCauThiSai, { passive: true });
        window.addEventListener('resize', yeuCauThiSai);
        yeuCauThiSai();
    }

    // Đánh dấu mục menu của trang đang mở; trên cùng trang thì đánh dấu theo khối (#id) đang xem.
    const lienKetMenu = Array.from(document.querySelectorAll('.khach-dieu-huong a'));
    function chuanHoaDuongDan(duongDan) {
        const ketQua = duongDan.replace(/\/+$/, '').toLowerCase();
        return ketQua === '' || ketQua === '/khach' || ketQua === '/khach/index' ? '/' : ketQua;
    }
    const duongDanHienTai = chuanHoaDuongDan(window.location.pathname);
    const lienKetCungTrangCoNeo = [];
    lienKetMenu.forEach(lienKet => {
        const diaChi = new URL(lienKet.href, window.location.href);
        if (chuanHoaDuongDan(diaChi.pathname) !== duongDanHienTai) return;
        if (diaChi.hash) lienKetCungTrangCoNeo.push({ lienKet, khoi: document.querySelector(diaChi.hash) });
        else lienKet.classList.add('dang-chon');
    });
    const khoiCoNeo = lienKetCungTrangCoNeo.filter(muc => muc.khoi);
    if (khoiCoNeo.length && 'IntersectionObserver' in window) {
        const boQuanSatMenu = new IntersectionObserver(danhSachMuc => {
            danhSachMuc.forEach(muc => {
                const mucMenu = khoiCoNeo.find(x => x.khoi === muc.target);
                mucMenu?.lienKet.classList.toggle('dang-chon', muc.isIntersecting);
            });
        }, { rootMargin: '-45% 0px -45% 0px' });
        khoiCoNeo.forEach(muc => boQuanSatMenu.observe(muc.khoi));
    }

    // Thanh chọn nhóm (trang Thực đơn): sáng nút của nhóm đang xem và cuộn thanh để nút đó luôn hiện.
    const thanhNhom = document.querySelector('[data-thanh-nhom]');
    if (thanhNhom && 'IntersectionObserver' in window) {
        const danhSachNut = Array.from(thanhNhom.querySelectorAll('[data-nut-nhom]'));
        function chonNutNhom(maNhom) {
            danhSachNut.forEach(nut => {
                const laNutChon = nut.dataset.nutNhom === maNhom;
                nut.classList.toggle('dang-chon', laNutChon);
                if (laNutChon) {
                    const khung = thanhNhom.firstElementChild;
                    khung.scrollTo({ left: nut.offsetLeft - (khung.clientWidth - nut.offsetWidth) / 2, behavior: giamChuyenDong ? 'auto' : 'smooth' });
                }
            });
        }
        const boQuanSatNhom = new IntersectionObserver(danhSachMuc => {
            danhSachMuc.forEach(muc => { if (muc.isIntersecting) chonNutNhom(muc.target.id); });
        }, { rootMargin: '-40% 0px -55% 0px' });
        document.querySelectorAll('[data-khoi-nhom]').forEach(khoi => boQuanSatNhom.observe(khoi));
    }

    // Nút về đầu trang: tạo bằng JS, hiện khi đã cuộn quá 600px.
    const nutLenDau = document.createElement('button');
    nutLenDau.type = 'button';
    nutLenDau.className = 'khach-len-dau';
    nutLenDau.setAttribute('aria-label', 'Về đầu trang');
    nutLenDau.addEventListener('click', () => window.scrollTo({ top: 0, behavior: giamChuyenDong ? 'auto' : 'smooth' }));
    document.body.appendChild(nutLenDau);
    function capNhatNutLenDau() { nutLenDau.classList.toggle('dang-hien', window.scrollY > 600); }
    window.addEventListener('scroll', capNhatNutLenDau, { passive: true });
    capNhatNutLenDau();

    // Video tự phát không tiếng: tạm dừng khi cuộn ra khỏi màn hình để nhẹ máy, phát lại khi quay vào.
    if ('IntersectionObserver' in window) {
        const boQuanSatVideo = new IntersectionObserver(danhSachMuc => {
            danhSachMuc.forEach(muc => {
                const video = muc.target;
                if (!video.muted) return; // khách đã bật tiếng thì để khách tự điều khiển
                if (muc.isIntersecting) video.play().catch(() => { });
                else video.pause();
            });
        }, { threshold: .25 });
        document.querySelectorAll('[data-video-khung] video').forEach(video => boQuanSatVideo.observe(video));
    }

    window.addEventListener('scroll', capNhatThanhDau, { passive: true });
    capNhatThanhDau();
})();
