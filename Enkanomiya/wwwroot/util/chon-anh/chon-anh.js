/* ===========================================================================
   ENKANOMIYA - Ô CHỌN ẢNH DÙNG CHUNG (Views/Shared/Util/ChonAnh/_ChonAnh.cshtml)
   Giữ ảnh hiện tại · chọn từ thư viện · tải ảnh mới (xem trước, kiểm tra ≤ 3 MB, đúng loại) · bỏ ảnh.
   JS: EnkaChonAnh.gan(khung) · EnkaChonAnh.dat(khung, duongDan) · EnkaChonAnh.coAnh(khung) · EnkaChonAnh.daDoi(khung)
   ======================================================================== */
(() => {
    'use strict';
    const GIOI_HAN = 3 * 1024 * 1024;
    const LOAI = ['image/png', 'image/jpeg', 'image/webp'];
    const hoThuVien = new Map();
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const boDau = s => String(s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
    const bao = (nd, loai = 'loi') => window.EnkaUtil?.thongBao?.(nd, loai);

    function phan(k) {
        return {
            anh: k.querySelector('[data-ca-anh]'), trong: k.querySelector('[data-ca-trong]'), tep: k.querySelector('[data-ca-tep]'),
            chon: k.querySelector('[data-ca-chon]'), xoa: k.querySelector('[data-ca-xoa]'), hoan: k.querySelector('[data-ca-hoan]'),
            bo: k.querySelector('[data-ca-bo]'), tv: k.querySelector('[data-ca-thu-vien]'), luoi: k.querySelector('[data-ca-luoi]'), tim: k.querySelector('[data-ca-tim]')
        };
    }
    function hien(k, url) {
        const p = phan(k);
        if (p.anh.dataset.blob) { URL.revokeObjectURL(p.anh.dataset.blob); delete p.anh.dataset.blob; }
        p.anh.hidden = !url; p.trong.hidden = !!url;
        if (url) p.anh.src = url; else p.anh.removeAttribute('src');
        k.classList.toggle('ca-co-anh', !!url);
    }
    function capNhatHoan(k) {
        const p = phan(k);
        p.hoan.hidden = !daDoi(k);
        if (p.bo) p.bo.hidden = !coAnh(k);
        k.dispatchEvent(new Event('ca:doi', { bubbles: true }));
    }
    function daDoi(k) { const p = phan(k); return !!(p.chon.value || p.tep.files.length || p.xoa.value === 'true'); }
    function coAnh(k) { const p = phan(k); return p.xoa.value !== 'true' && !!(p.chon.value || p.tep.files.length || k.dataset.goc); }

    // Đặt ảnh hiện tại (khi mở popup cho một món/nhóm khác), xóa mọi lựa chọn chưa lưu.
    function dat(k, url) {
        gan(k);
        const p = phan(k);
        k.dataset.goc = url || '';
        p.chon.value = ''; p.xoa.value = 'false'; p.tep.value = '';
        p.tv.hidden = true;
        hien(k, url || '');
        capNhatHoan(k);
    }

    async function napThuVien(k) {
        const url = k.dataset.urlThuVien;
        if (!hoThuVien.has(url))
            hoThuVien.set(url, fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } }).then(r => r.ok ? r.json() : []).catch(() => { hoThuVien.delete(url); return []; }));
        return hoThuVien.get(url);
    }
    async function veThuVien(k) {
        const p = phan(k);
        const ds = await napThuVien(k);
        const tu = boDau(p.tim.value.trim());
        const loc = ds.filter(x => !tu || boDau(x.duongDan).includes(tu) || boDau(x.dangDungCho).includes(tu));
        const dangChon = p.chon.value || (!p.tep.files.length && p.xoa.value !== 'true' ? k.dataset.goc : '');
        p.luoi.innerHTML = loc.length ? loc.map(x => `<button type="button" class="ca-o${x.duongDan === dangChon ? ' dang-chon' : ''}" data-ca-o="${esc(x.duongDan)}" title="${esc(x.dangDungCho ? 'Đang dùng: ' + x.dangDungCho : x.duongDan.split('/').pop())}">
                <img src="${esc(x.duongDan)}" alt="" loading="lazy" /><span>${esc(x.dangDungCho || x.duongDan.split('/').pop())}</span></button>`).join('')
            : '<p class="ca-dang-tai">Không có ảnh phù hợp.</p>';
    }

    function gan(k) {
        if (k.dataset.caDaGan) return;
        k.dataset.caDaGan = '1';
        const p = phan(k);
        k.classList.toggle('ca-co-anh', !!k.dataset.goc);
        if (p.bo) p.bo.hidden = !k.dataset.goc;
        k.querySelector('[data-ca-mo-thu-vien]').addEventListener('click', () => { p.tv.hidden = !p.tv.hidden; if (!p.tv.hidden) { veThuVien(k); p.tim.focus(); } });
        k.querySelector('[data-ca-dong-thu-vien]').addEventListener('click', () => { p.tv.hidden = true; });
        p.tim.addEventListener('input', () => veThuVien(k));
        p.tim.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });
        p.luoi.addEventListener('click', e => {
            const o = e.target.closest('[data-ca-o]');
            if (!o) return;
            p.chon.value = o.dataset.caO; p.xoa.value = 'false'; p.tep.value = '';
            hien(k, o.dataset.caO); p.tv.hidden = true; capNhatHoan(k);
        });
        p.tep.addEventListener('change', () => {
            const f = p.tep.files[0];
            if (!f) return;
            if (!LOAI.includes(f.type)) { p.tep.value = ''; return bao('Chỉ nhận ảnh JPG, PNG hoặc WebP.'); }
            if (f.size > GIOI_HAN) { p.tep.value = ''; return bao('Ảnh phải nhỏ hơn 3 MB.'); }
            p.chon.value = ''; p.xoa.value = 'false';
            hien(k, ''); const u = URL.createObjectURL(f); p.anh.dataset.blob = u; p.anh.src = u; p.anh.hidden = false; p.trong.hidden = true; k.classList.add('ca-co-anh');
            capNhatHoan(k);
        });
        p.bo?.addEventListener('click', () => { p.chon.value = ''; p.tep.value = ''; p.xoa.value = 'true'; hien(k, ''); capNhatHoan(k); });
        p.hoan.addEventListener('click', () => dat(k, k.dataset.goc));
    }

    document.querySelectorAll('[data-chon-anh]').forEach(gan);
    window.EnkaChonAnh = { gan, dat, coAnh, daDoi };
})();
