// ============================================================================
// MÀN HÌNH CHẾ BIẾN (BẾP / BAR)
// - Món gộp theo tên, bong bóng là tổng số phần cần làm; bấm chuông = chế biến xong.
// - Bấm thẻ bàn ở hàng dưới để chỉ xem / chỉ bấm xong món của bàn đó.
// - Tự tải lại khi Phục vụ gửi món mới hoặc trạng thái món thay đổi.
// ============================================================================
(() => {
    'use strict';
    const goc = document.getElementById('bep-pos');
    if (!goc) return;
    const dsMon = document.getElementById('bep-ds-mon');
    const tieuDeLoc = document.getElementById('bep-tieu-de-loc');
    const nutBoLoc = document.getElementById('bep-bo-loc');
    let donLoc = '';

    // Các dòng (bàn) của một món đang hiển thị theo bộ lọc bàn hiện tại.
    const dongDangHien = monEl => [...monEl.querySelectorAll('[data-bep-dong]')].filter(li => !donLoc || li.dataset.bepDon === donLoc);

    // Tính lại số phần, mô tả và ẩn món không thuộc bàn đang lọc.
    function veLai() {
        let soMonHien = 0;
        dsMon.querySelectorAll('[data-bep-mon]').forEach(monEl => {
            const cacDong = dongDangHien(monEl);
            monEl.querySelectorAll('[data-bep-dong]').forEach(li => { li.hidden = !cacDong.includes(li); });
            const tong = cacDong.reduce((t, li) => t + Number(li.dataset.bepSl), 0);
            monEl.hidden = tong === 0;
            if (!tong) return;
            soMonHien++;
            monEl.querySelector('[data-bep-tong]').textContent = tong;
            const lauNhat = Math.max(...cacDong.map(li => Number(li.dataset.bepPhut)));
            monEl.querySelector('[data-bep-mo-ta]').textContent = `${cacDong.length} bàn · gọi từ ${lauNhat}' trước`;
            monEl.classList.toggle('lau', lauNhat >= 15);
        });
        tieuDeLoc.textContent = donLoc
            ? `Món chờ của ${document.querySelector(`[data-bep-loc-don="${donLoc}"]`)?.dataset.bepTenBan || 'bàn'}`
            : 'Tất cả món chờ chế biến';
        nutBoLoc.hidden = !donLoc;
        document.querySelectorAll('[data-bep-loc-don]').forEach(nut => nut.classList.toggle('dang-chon', nut.dataset.bepLocDon === donLoc));
        if (!soMonHien && dsMon.querySelector('[data-bep-mon]')) tieuDeLoc.textContent += ' (không còn món)';
    }

    // Nút chuông của cả món: gửi đúng các dòng đang hiển thị và hỏi xác nhận rõ số phần.
    dsMon.addEventListener('submit', suKien => {
        const form = suKien.target.closest('[data-bep-xong]');
        if (!form) return;
        const monEl = form.closest('[data-bep-mon]');
        const cacDong = dongDangHien(monEl);
        form.querySelectorAll('input[name="ids"]').forEach(o => o.remove());
        cacDong.forEach(li => {
            const o = document.createElement('input');
            o.type = 'hidden'; o.name = 'ids'; o.value = li.dataset.bepDong;
            form.appendChild(o);
        });
        const tong = cacDong.reduce((t, li) => t + Number(li.dataset.bepSl), 0);
        form.dataset.confirm = `Đã chế biến xong ${tong} phần ${monEl.dataset.bepTen} (${cacDong.length} bàn)? Chạy bàn sẽ nhận thông báo mang ra.`;
    }, true);

    // Mở / thu gọn danh sách bàn của một món.
    dsMon.addEventListener('click', suKien => {
        const nut = suKien.target.closest('[data-bep-mo-rong]');
        if (!nut) return;
        const chiTiet = nut.closest('[data-bep-mon]').querySelector('.bep-chi-tiet');
        chiTiet.hidden = !chiTiet.hidden;
        nut.setAttribute('aria-expanded', String(!chiTiet.hidden));
    });

    // Thẻ bàn ở hàng dưới: bấm để lọc, bấm lại để bỏ lọc.
    document.querySelector('.bep-the-ban')?.addEventListener('click', suKien => {
        const nut = suKien.target.closest('[data-bep-loc-don]');
        if (!nut) return;
        donLoc = donLoc === nut.dataset.bepLocDon ? '' : nut.dataset.bepLocDon;
        // Khi lọc theo bàn thì mở sẵn chi tiết để thấy ghi chú của bàn đó.
        dsMon.querySelectorAll('.bep-chi-tiet').forEach(ct => { ct.hidden = !donLoc; });
        veLai();
    });
    nutBoLoc.addEventListener('click', () => { donLoc = ''; dsMon.querySelectorAll('.bep-chi-tiet').forEach(ct => { ct.hidden = true; }); veLai(); });

    // Tìm món trong popup Món hết (không dấu, gõ chữ cái đầu đều được).
    document.getElementById('bep-tim-het')?.addEventListener('input', suKien => {
        const tuKhoa = suKien.target.value;
        document.querySelectorAll('[data-bep-tim]').forEach(dong => {
            dong.hidden = !(window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(dong.dataset.bepTim, tuKhoa) : true);
        });
    });

    veLai();

    // Tự tải lại khi hàng chờ thay đổi; không tải khi đang mở popup hoặc hộp xác nhận.
    let vanTayCu = null;
    async function kiemTra() {
        try {
            const phanHoi = await fetch('/Bep/TrangThai', { credentials: 'same-origin', cache: 'no-store' });
            if (!phanHoi.ok) return;
            const { vanTay } = await phanHoi.json();
            if (vanTayCu === null) { vanTayCu = vanTay; return; }
            const dangThaoTac = document.querySelector('.enka-popup-chuan:not([hidden])')
                || document.querySelector('#hop-xac-nhan-nghiep-vu:not([hidden])');
            if (vanTay !== vanTayCu && !dangThaoTac) window.location.reload();
        } catch { /* lỗi mạng tạm thời, lần sau thử lại */ }
    }
    kiemTra();
    setInterval(kiemTra, 8000);
    // Tăng số phút chờ mỗi phút để bếp thấy món nào đã đợi lâu.
    setInterval(() => {
        document.querySelectorAll('[data-bep-phut]').forEach(li => {
            li.dataset.bepPhut = Number(li.dataset.bepPhut) + 1;
            const gio = li.querySelector('.bep-gio');
            if (gio) gio.lastChild.textContent = ` ${li.dataset.bepPhut}'`;
        });
        document.querySelectorAll('.bep-the-ban b').forEach(b => { b.textContent = `${parseInt(b.textContent, 10) + 1}'`; });
        veLai();
    }, 60000);
})();
