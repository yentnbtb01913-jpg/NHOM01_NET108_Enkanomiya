/* ===========================================================================
   ENKANOMIYA - POPUP GHÉP ORDER (theo màn hình CUKCUK)
   - Mở từ Order đang thao tác: lưới hiện mọi Order khác đang phục vụ.
   - Lọc theo khu vực ("Toàn bộ nhà hàng" / từng tầng), tìm theo tên bàn hoặc số Order.
   - Bấm thẻ để chọn / bỏ chọn (chọn được nhiều Order).
   - Dòng "Ghép order" và "Vào bàn" tự cập nhật; Đồng ý thì hỏi xác nhận rồi gửi.
   Gọi: window.PvGhepOrder.mo(idOrder)
   ======================================================================== */
(() => {
    'use strict';
    const popup = document.getElementById('pv-popup-ghep-order');
    if (!popup) return;
    const form = popup.querySelector('#pv-form-ghep-order');
    const dsThe = [...popup.querySelectorAll('[data-pv-ghep-don]')];
    const oTim = popup.querySelector('[data-pv-ghep-tim]');
    const nutDongY = popup.querySelector('[data-pv-ghep-dong-y]');
    const tk = window.EnkaTimKiem;
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    let donChinh = null;
    let khuDangLoc = '';
    const daChon = new Set();

    const cacBan = the => (the.dataset.cacBan || '').split(';').filter(Boolean);
    const moTaOrder = the => `#${the.dataset.ma} (${cacBan(the).join(', ')})`;

    function locLuoi() {
        const tuKhoa = oTim.value.trim();
        let dem = 0;
        dsThe.forEach(the => {
            const hien = the !== donChinh
                && (!khuDangLoc || the.dataset.khu === khuDangLoc)
                && (!tuKhoa || (tk ? tk.khopTuKhoa(the.dataset.tim, tuKhoa) : the.dataset.tim.includes(tuKhoa.toLowerCase())));
            the.hidden = !hien;
            if (hien) dem++;
        });
        popup.querySelector('[data-pv-ghep-trong]').hidden = dem > 0;
    }

    function capNhatTomTat() {
        const dsDaChon = dsThe.filter(the => daChon.has(the.dataset.pvGhepDon));
        const tatCa = [donChinh, ...dsDaChon];
        popup.querySelector('[data-pv-ghep-ds-order]').innerHTML = tatCa
            .map(the => `<b>#${the.dataset.ma}</b> (${cacBan(the).join(', ')})`).join('; ');
        // Bàn của Order sau khi ghép: bàn của Order đang thao tác cộng bàn của các Order được chọn.
        const dsBan = [...new Set(tatCa.flatMap(cacBan).filter(b => b.startsWith('#')))];
        popup.querySelector('[data-pv-ghep-ds-ban]').textContent = dsBan.join('; ') || '—';
        nutDongY.disabled = dsDaChon.length === 0;
        dsThe.forEach(the => {
            const chon = daChon.has(the.dataset.pvGhepDon);
            the.classList.toggle('dang-chon', chon);
            the.setAttribute('aria-pressed', String(chon));
        });
    }

    function mo(idOrder) {
        donChinh = dsThe.find(the => the.dataset.pvGhepDon === String(idOrder));
        if (!donChinh) {
            thongBao('Chỉ ghép được Order đang phục vụ. Nếu Order đang chờ thanh toán, hãy hủy yêu cầu thanh toán trước.', 'canh-bao');
            return;
        }
        daChon.clear();
        oTim.value = '';
        khuDangLoc = '';
        popup.querySelectorAll('[data-pv-ghep-khu]').forEach(n => n.classList.toggle('dang-chon', n.dataset.pvGhepKhu === ''));
        form.elements.id.value = idOrder;
        locLuoi();
        capNhatTomTat();
        window.EnkaPopup.mo('pv-popup-ghep-order');
        oTim.focus();
    }

    popup.addEventListener('click', e => {
        const khu = e.target.closest('[data-pv-ghep-khu]');
        if (khu) {
            khuDangLoc = khu.dataset.pvGhepKhu;
            popup.querySelectorAll('[data-pv-ghep-khu]').forEach(n => n.classList.toggle('dang-chon', n === khu));
            locLuoi();
            return;
        }
        const the = e.target.closest('[data-pv-ghep-don]');
        if (the) {
            const id = the.dataset.pvGhepDon;
            if (daChon.has(id)) daChon.delete(id); else daChon.add(id);
            capNhatTomTat();
        }
    });
    oTim.addEventListener('input', locLuoi);

    // Trước bộ xác nhận chung: ghi danh sách Order được chọn và câu xác nhận.
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') return;
        const dsDaChon = dsThe.filter(the => daChon.has(the.dataset.pvGhepDon));
        if (!donChinh || !dsDaChon.length) { e.preventDefault(); e.stopImmediatePropagation(); thongBao('Hãy chọn ít nhất một Order để ghép.', 'loi'); return; }
        form.querySelectorAll('input[name="donGhepIds"]').forEach(o => o.remove());
        dsDaChon.forEach(the => {
            const o = document.createElement('input');
            o.type = 'hidden'; o.name = 'donGhepIds'; o.value = the.dataset.pvGhepDon;
            form.appendChild(o);
        });
        const dsBan = popup.querySelector('[data-pv-ghep-ds-ban]').textContent;
        form.dataset.confirm = `Ghép ${dsDaChon.map(moTaOrder).join('; ')} vào Order #${donChinh.dataset.ma}? `
            + `Toàn bộ món chuyển về Order #${donChinh.dataset.ma}, Order dùng bàn ${dsBan}.`;
    });

    // Nút "Ghép order" ở màn gọi món: <button data-pv-mo-ghep="idOrder">.
    document.addEventListener('click', e => {
        const nut = e.target.closest('[data-pv-mo-ghep]');
        if (nut) mo(nut.dataset.pvMoGhep);
    });

    window.PvGhepOrder = { mo };
})();
