// ============================================================================
// DANH SÁCH ORDER CỦA PHỤC VỤ (thẻ Order kiểu CUKCUK)
// Lọc theo trạng thái, tìm theo bàn / số order, mở popup nghiệp vụ của từng thẻ
// và tự làm mới khi có Order mới hoặc Order đổi trạng thái.
// ============================================================================
(() => {
    'use strict';
    const luoi = document.getElementById('pv-ds-luoi');
    if (!luoi) return;
    const oTim = document.getElementById('pv-ds-tim');
    const oLoc = document.getElementById('pv-ds-loc');
    const thongBaoTrong = document.getElementById('pv-ds-trong');
    const duLieuKiemDo = JSON.parse(document.getElementById('pv-du-lieu-kiem-do')?.textContent || '{}');
    const KHOA_LOC = 'enka-pv-loc';

    // Mã hóa chữ trước khi đưa vào HTML.
    const maHoa = giaTri => String(giaTri ?? '').replace(/[&<>'"]/g, k => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[k]));

    // Ẩn / hiện thẻ theo trạng thái đang lọc và từ khóa (không dấu, gõ chữ cái đầu đều được).
    function locThe() {
        const trangThai = oLoc.value;
        const tuKhoa = oTim.value;
        let soHien = 0;
        luoi.querySelectorAll('.pv-the').forEach(the => {
            const dungTrangThai = !trangThai || the.dataset.pvTrangThai === trangThai;
            const dungTuKhoa = window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(the.dataset.pvTim, tuKhoa) : the.dataset.pvTim.includes(tuKhoa.toLowerCase());
            the.hidden = !(dungTrangThai && dungTuKhoa);
            if (!the.hidden) soHien++;
        });
        thongBaoTrong.hidden = soHien > 0;
        try { sessionStorage.setItem(KHOA_LOC, trangThai); } catch { /* bỏ qua */ }
    }

    // Điền mã Order và tiêu đề vào popup rồi mở.
    function moPopup(idPopup, the) {
        const popup = document.getElementById(idPopup);
        if (!popup) return;
        const form = popup.querySelector('form');
        form.elements.id.value = the.dataset.pvDon;
        popup.querySelectorAll('[data-pv-tieu-de]').forEach(o => { o.textContent = `Order #${the.dataset.pvMa} · ${the.dataset.pvBan}`; });
        window.EnkaPopup.mo(idPopup);
    }

    // Dựng bảng Kiểm đồ: mỗi món một ô nhập số lượng khách trả lại.
    function moKiemDo(the) {
        const cacDong = duLieuKiemDo[the.dataset.pvDon] || [];
        const than = document.querySelector('#pv-popup-kiem-do [data-pv-dong-kiem-do]');
        than.innerHTML = cacDong.length
            ? cacDong.map(d => `<tr><td>${maHoa(d.ten)}</td><td>${d.soLuong} ${maHoa(d.donVi)}</td><td><input type="number" name="traLai[${d.id}]" min="0" max="${d.soLuong}" value="${d.traLai}" aria-label="Số lượng ${maHoa(d.ten)} khách trả lại"></td></tr>`).join('')
            : '<tr><td colspan="3" class="pv-o-trong">Order chưa có món.</td></tr>';
        moPopup('pv-popup-kiem-do', the);
    }

    // Popup Ghép order: không cho chọn chính Order đang thao tác.
    // Ghép order: popup dùng chung (phuc-vu-ghep.js), chọn được nhiều Order.
    function moGhep(the) {
        window.PvGhepOrder?.mo(the.dataset.pvDon);
    }

    // Chuyển bàn: mở popup sơ đồ chọn bàn (cùng Util với Lễ tân). Chỉ chọn được bàn trống;
    // bấm Đồng ý thì hỏi xác nhận rồi gửi form ChuyenBan.
    function moChuyenBan(the) {
        const form = document.getElementById('pv-form-chuyen-ban');
        window.EnkaSoDo.mo({
            cheDo: 'chon-ban',
            soNguoi: Number(the.dataset.pvSoKhach) || 0,
            tieuDe: `Chuyển bàn · Order #${the.dataset.pvMa} · đang ở ${the.dataset.pvBan}`,
            khiDongY: ban => {
                form.elements.id.value = the.dataset.pvDon;
                form.elements.banId.value = ban.id;
                form.dataset.confirm = `Chuyển Order #${the.dataset.pvMa} từ ${the.dataset.pvBan} sang bàn ${ban.soBan} (${ban.soCho} chỗ)?`;
                form.requestSubmit();
            }
        });
    }

    luoi.addEventListener('click', suKien => {
        const the = suKien.target.closest('.pv-the');
        if (!the) return;
        if (suKien.target.closest('[data-pv-kiem-do]')) { moKiemDo(the); return; }
        if (suKien.target.closest('[data-pv-thanh-toan]')) {
            moPopup(the.dataset.pvTrangThai === 'Chờ thanh toán' ? 'pv-popup-huy-tt' : 'pv-popup-thanh-toan', the);
            return;
        }
        const nut = suKien.target.closest('[data-pv-nghiep-vu]');
        if (!nut) return;
        nut.closest('details')?.removeAttribute('open');
        const loai = nut.dataset.pvNghiepVu;
        if (loai === 'ghep') moGhep(the);
        else if (loai === 'chuyen-ban') moChuyenBan(the);
        else moPopup({ 'gui-bep': 'pv-popup-gui-bep', huy: 'pv-popup-huy' }[loai], the);
    });

    // Chỉ mở một menu 3 chấm tại một thời điểm; bấm ra ngoài thì đóng.
    document.addEventListener('click', suKien => {
        document.querySelectorAll('.pv-the-menu[open]').forEach(menu => { if (!menu.contains(suKien.target)) menu.removeAttribute('open'); });
    });

    oTim.addEventListener('input', locThe);
    oLoc.addEventListener('change', locThe);
    try { const daLuu = sessionStorage.getItem(KHOA_LOC); if (daLuu !== null) oLoc.value = daLuu; } catch { /* bỏ qua */ }
    locThe();

    // Tự làm mới khi danh sách Order thay đổi (Lễ tân nhận bàn, Thu ngân thu tiền...).
    // Không tải lại khi nhân viên đang mở popup, menu hoặc đang gõ tìm kiếm.
    const dauVanTay = ds => ds.filter(o => o.trangThai === 'Đang phục vụ' || o.trangThai === 'Chờ thanh toán')
        .map(o => `${o.id}:${o.trangThai}:${o.tongTien}`).sort().join('|');
    let vanTayCu = null;
    async function kiemTra() {
        try {
            const phanHoi = await fetch('/PhucVu/TrangThaiOrder', { credentials: 'same-origin', cache: 'no-store' });
            if (!phanHoi.ok) return;
            const vanTay = dauVanTay((await phanHoi.json()).danhSach || []);
            if (vanTayCu === null) { vanTayCu = vanTay; return; }
            const dangThaoTac = document.querySelector('.enka-popup-chuan:not([hidden]), .pv-the-menu[open]') || document.activeElement === oTim;
            if (vanTay !== vanTayCu && !dangThaoTac) window.location.reload();
        } catch { /* lỗi mạng tạm thời, lần sau thử lại */ }
    }
    kiemTra();
    setInterval(kiemTra, 10000);
    // Cập nhật số phút khách đã ngồi mỗi phút mà không tải lại trang.
    setInterval(() => luoi.querySelectorAll('.pv-the-gio span').forEach(o => {
        const nut = o.lastChild;
        const phut = parseInt(nut.textContent, 10);
        if (!Number.isNaN(phut)) nut.textContent = ` ${phut + 1}'`;
    }), 60000);
})();
