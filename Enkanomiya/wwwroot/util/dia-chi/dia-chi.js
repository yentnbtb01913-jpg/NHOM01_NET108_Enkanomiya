/* ===========================================================================
   ENKANOMIYA - Ô ĐỊA CHỈ DÙNG CHUNG (EnkaDiaChi)
   Tỉnh/Thành phố → Phường/Xã (lọc theo tỉnh, gõ không dấu để tìm) → Số nhà, đường phố.
   Địa chỉ hành chính 2 cấp sau sáp nhập; dữ liệu lấy từ /DiaChi/Tinh và /DiaChi/PhuongXa (lưu đệm trong trang).
   Dùng: <partial name="~/Views/Shared/Util/DiaChi/_ODiaChi.cshtml" model="new ODiaChiCauHinh { TienTo = "diaChi" }" />
   JS:   EnkaDiaChi.dat(khung, { maTinh, maXa, tenXa, duongPho }) · EnkaDiaChi.giaTri(khung) · EnkaDiaChi.kiemTra(khung)
   ======================================================================== */
(() => {
    'use strict';
    // Đường dẫn lấy từ ô (Url.Action, đúng cả khi chạy trong thư mục con); mặc định /DiaChi/...
    let urlTinh = '/DiaChi/Tinh', urlXa = '/DiaChi/PhuongXa';
    let huaTinh = null;
    const hoXa = new Map();

    const boDau = s => String(s ?? '').toLowerCase().replace(/đ/g, 'd').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/\s+/g, ' ').trim();
    const boLoai = s => boDau(s).replace(/^(phuong|xa|dac khu|thi tran)\s+/, '');
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    function layTinh() {
        huaTinh ??= fetch(urlTinh, { headers: { 'X-Requested-With': 'XMLHttpRequest' } }).then(r => r.ok ? r.json() : []).catch(() => { huaTinh = null; return []; });
        return huaTinh;
    }
    function layXa(maTinh, giu) {
        const khoa = `${maTinh}|${giu || ''}`;
        if (!hoXa.has(khoa))
            hoXa.set(khoa, fetch(`${urlXa}?tinh=${encodeURIComponent(maTinh)}${giu ? `&giu=${encodeURIComponent(giu)}` : ''}`, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
                .then(r => r.ok ? r.json() : []).catch(() => { hoXa.delete(khoa); return []; }));
        return hoXa.get(khoa);
    }

    function phan(khung) {
        return {
            tinh: khung.querySelector('[data-dc-tinh]'), xaChu: khung.querySelector('[data-dc-xa-chu]'), xa: khung.querySelector('[data-dc-xa]'),
            duong: khung.querySelector('[data-dc-duong]'), ds: khung.querySelector('[data-dc-ds]')
        };
    }

    async function veTinh(khung, maTinh) {
        const p = phan(khung);
        const ds = await layTinh();
        const giaTri = String(maTinh ?? p.tinh.value ?? '');
        p.tinh.innerHTML = `<option value="">-- Tỉnh/Thành phố --</option>` + ds.map(t => `<option value="${t.ma}">${esc(t.ten)}</option>`).join('');
        p.tinh.value = ds.some(t => String(t.ma) === giaTri) ? giaTri : '';
    }

    function dongDs(khung) { const p = phan(khung); p.ds.hidden = true; p.xaChu.setAttribute('aria-expanded', 'false'); }

    async function veDs(khung) {
        const p = phan(khung);
        if (!p.tinh.value) { dongDs(khung); return; }
        const ds = await layXa(p.tinh.value, khung.dataset.giuXa);
        const tu = boLoai(p.xaChu.value);
        const khop = ds.map(x => ({ x, k: boLoai(x.ten), d: boDau(x.ten) }))
            .filter(o => !tu || o.k.includes(tu) || o.d.includes(boDau(p.xaChu.value)))
            .sort((a, b) => (a.k.startsWith(tu) ? 0 : 1) - (b.k.startsWith(tu) ? 0 : 1)).slice(0, 60);
        p.ds.innerHTML = khop.length
            ? khop.map((o, i) => `<li role="option" data-ma="${o.x.ma}" class="${i === 0 ? 'dang-chon' : ''}${o.x.dangDung === false ? ' ngung' : ''}">${esc(o.x.ten)}${o.x.dangDung === false ? ' <small>(ngừng dùng)</small>' : ''}</li>`).join('')
            : `<li class="trong">Không có phường/xã phù hợp</li>`;
        p.ds.hidden = false;
        p.xaChu.setAttribute('aria-expanded', 'true');
    }

    async function chonXa(khung, ma) {
        const p = phan(khung);
        const ds = await layXa(p.tinh.value, khung.dataset.giuXa);
        const x = ds.find(o => String(o.ma) === String(ma));
        p.xa.value = x ? x.ma : '';
        p.xaChu.value = x ? x.ten : '';
        p.xaChu.classList.remove('co-loi');
        dongDs(khung);
        khung.dispatchEvent(new Event('input', { bubbles: true }));
    }

    function gan(khung) {
        if (khung.dataset.dcDaGan) return;
        khung.dataset.dcDaGan = '1';
        if (khung.dataset.urlTinh) urlTinh = khung.dataset.urlTinh;
        if (khung.dataset.urlXa) urlXa = khung.dataset.urlXa;
        const p = phan(khung);
        veTinh(khung, khung.dataset.maTinh);
        // Mở trang có sẵn mã phường/xã nhưng chưa có tên (vd. Thông tin chung): tra tên để hiện lại.
        if (p.xa.value && !p.xaChu.value && khung.dataset.maTinh)
            layXa(khung.dataset.maTinh, khung.dataset.giuXa).then(ds => {
                if (!p.xaChu.value) p.xaChu.value = ds.find(x => String(x.ma) === String(p.xa.value))?.ten || '';
            });
        p.tinh.addEventListener('change', () => { p.xa.value = ''; p.xaChu.value = ''; p.xaChu.disabled = !p.tinh.value; });
        p.xaChu.disabled = !khung.dataset.maTinh;
        p.xaChu.addEventListener('focus', () => veDs(khung));
        p.xaChu.addEventListener('input', () => { p.xa.value = ''; veDs(khung); });
        p.xaChu.addEventListener('keydown', e => {
            const cac = [...p.ds.querySelectorAll('li[data-ma]')];
            let i = cac.findIndex(li => li.classList.contains('dang-chon'));
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                e.preventDefault();
                if (p.ds.hidden) { veDs(khung); return; }
                cac[i]?.classList.remove('dang-chon');
                i = e.key === 'ArrowDown' ? Math.min(cac.length - 1, i + 1) : Math.max(0, i - 1);
                cac[i]?.classList.add('dang-chon'); cac[i]?.scrollIntoView({ block: 'nearest' });
            } else if (e.key === 'Enter' && !p.ds.hidden && cac[i]) { e.preventDefault(); chonXa(khung, cac[i].dataset.ma); }
            else if (e.key === 'Escape' && !p.ds.hidden) { e.stopPropagation(); dongDs(khung); }
        });
        p.ds.addEventListener('mousedown', e => { const li = e.target.closest('li[data-ma]'); if (li) { e.preventDefault(); chonXa(khung, li.dataset.ma); } });
        // Rời ô mà chưa chọn đúng trong danh sách: tự khớp nếu gõ đúng tên, không thì báo.
        p.xaChu.addEventListener('blur', async () => {
            setTimeout(() => dongDs(khung), 120);
            if (p.xa.value || !p.xaChu.value.trim() || !p.tinh.value) { p.xaChu.classList.remove('co-loi'); return; }
            const ds = await layXa(p.tinh.value, khung.dataset.giuXa);
            const khop = ds.filter(x => boLoai(x.ten) === boLoai(p.xaChu.value) || boDau(x.ten) === boDau(p.xaChu.value));
            if (khop.length === 1) chonXa(khung, khop[0].ma); else p.xaChu.classList.add('co-loi');
        });
    }

    // Đặt giá trị (mở popup Sửa, tự điền từ hồ sơ nhân viên...).
    async function dat(khung, gt = {}) {
        gan(khung);
        const p = phan(khung);
        khung.dataset.giuXa = gt.maXa || '';
        await veTinh(khung, gt.maTinh || '');
        p.xaChu.disabled = !p.tinh.value;
        p.xa.value = p.tinh.value && gt.maXa ? gt.maXa : '';
        p.xaChu.value = p.xa.value ? (gt.tenXa || '') : '';
        p.duong.value = gt.duongPho || '';
        p.xaChu.classList.remove('co-loi');
        if (p.xa.value && !gt.tenXa) { const ds = await layXa(p.tinh.value, khung.dataset.giuXa); p.xaChu.value = ds.find(x => String(x.ma) === String(gt.maXa))?.ten || ''; }
    }

    function giaTri(khung) {
        const p = phan(khung);
        const tenTinh = p.tinh.selectedOptions[0]?.value ? p.tinh.selectedOptions[0].textContent : '';
        const tenXa = p.xa.value ? p.xaChu.value : '';
        const duongPho = p.duong.value.trim();
        return { maTinh: Number(p.tinh.value) || null, tenTinh, maXa: Number(p.xa.value) || null, tenXa, duongPho,
            dayDu: [duongPho, tenXa, tenTinh].filter(Boolean).join(', ') };
    }

    // Trả câu lỗi (null = hợp lệ). batBuoc: phải có tỉnh và phường/xã.
    function kiemTra(khung, batBuoc) {
        const p = phan(khung);
        p.xaChu.classList.remove('co-loi'); p.tinh.classList.remove('co-loi');
        if (p.xaChu.value.trim() && !p.xa.value) { p.xaChu.classList.add('co-loi'); return 'Phường/Xã: hãy chọn trong danh sách gợi ý.'; }
        if (batBuoc && !p.tinh.value) { p.tinh.classList.add('co-loi'); return 'Địa chỉ: chưa chọn Tỉnh/Thành phố.'; }
        if (batBuoc && !p.xa.value) { p.xaChu.classList.add('co-loi'); return 'Địa chỉ: chưa chọn Phường/Xã.'; }
        return null;
    }

    document.querySelectorAll('[data-dia-chi]').forEach(gan);
    window.EnkaDiaChi = { gan, dat, giaTri, kiemTra };
})();
