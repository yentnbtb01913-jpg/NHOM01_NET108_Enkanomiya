/* ===========================================================================
   ENKANOMIYA - Ô CHỌN DẠNG BẢNG (combobox kiểu CUKCUK, dùng chung)
   Gõ mã / tên vào ô → hiện bảng gợi ý nhiều cột (VD Mã | Tên | ĐVT) ngay dưới ô; ↑ ↓ để di chuyển, Enter / bấm chuột để chọn,
   Esc để đóng. Rời ô mà nội dung trùng đúng mã của một dòng thì tự chọn dòng đó.

   EnkaOChon.gan(o, {
       layDs: () => [...],                       // danh sách nguồn (đã lọc đang dùng nếu cần)
       cot: [{ ten: 'Mã', lay: x => x.ma, rong: '110px' }, ...],
       chuoi: x => x.ma,                         // nội dung ghi vào ô khi chọn
       khiChon: (x, tuRoi) => {},                // gọi khi chọn một dòng (tuRoi = tự chọn khi rời ô gõ đúng mã; nên kiểm tra trùng)
       khiKhongKhop: chu => {},                  // rời ô mà nội dung không khớp dòng nào (tùy chọn)
       toiDa: 50,                                // số dòng gợi ý tối đa
       moKhiBam: true                            // (tùy chọn) bấm vào ô thì mở bảng đầy đủ, tô dòng đang chọn (ô lọc kiểu CUKCUK)
   }) → { mo(tatCa), dong() }
   ======================================================================== */
(() => {
    'use strict';
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const khop = (chu, tk) => window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(chu, tk) : String(chu ?? '').toLowerCase().includes(String(tk ?? '').toLowerCase());
    let hop = null, dangMo = null;

    function layHop() {
        if (hop) return hop;
        hop = document.createElement('div');
        hop.className = 'enka-o-chon-hop';
        hop.hidden = true;
        hop.setAttribute('role', 'listbox');
        document.body.appendChild(hop);
        // Bấm chuột chọn (mousedown để ô chưa kịp mất focus).
        hop.addEventListener('mousedown', e => {
            e.preventDefault();
            const tr = e.target.closest('tr[data-i]');
            if (tr && dangMo) dangMo.chon(Number(tr.dataset.i));
        });
        window.addEventListener('resize', () => dangMo?.dong());
        document.addEventListener('scroll', e => { if (dangMo && !hop.contains(e.target)) dangMo.datViTri(); }, true);
        return hop;
    }

    function gan(o, cfg) {
        const toiDa = cfg.toiDa || 50;
        let ds = [], viTri = -1;
        o.setAttribute('autocomplete', 'off');
        o.setAttribute('role', 'combobox');
        o.setAttribute('aria-expanded', 'false');

        function datViTri() {
            const r = o.getBoundingClientRect();
            const h = layHop();
            const rong = Math.max(r.width, cfg.rongToiThieu || 420);
            h.style.left = Math.max(4, Math.min(r.left, window.innerWidth - rong - 4)) + 'px';
            h.style.width = rong + 'px';
            const duoi = window.innerHeight - r.bottom;
            if (duoi < 220 && r.top > duoi) { h.style.top = ''; h.style.bottom = (window.innerHeight - r.top + 2) + 'px'; }
            else { h.style.bottom = ''; h.style.top = (r.bottom + 2) + 'px'; }
        }
        function ve(tatCa) {
            const tk = tatCa ? '' : o.value.trim();
            const nguon = cfg.layDs();
            ds = (tk ? nguon.filter(x => cfg.cot.some(c => khop(c.lay(x), tk))) : nguon).slice(0, toiDa);
            // Dòng có mã trùng đúng lên đầu.
            const dung = ds.findIndex(x => String(cfg.chuoi(x)).toLowerCase() === tk.toLowerCase());
            if (dung > 0) ds.unshift(ds.splice(dung, 1)[0]);
            viTri = ds.length ? 0 : -1;
            if (tatCa) { const i = ds.findIndex(x => String(cfg.chuoi(x)).toLowerCase() === o.value.trim().toLowerCase()); if (i >= 0) viTri = i; }
            const h = layHop();
            h.innerHTML = `<table><thead><tr>${cfg.cot.map(c => `<th style="${c.rong ? `width:${c.rong}` : ''}">${esc(c.ten)}</th>`).join('')}</tr></thead><tbody>`
                + (ds.length ? ds.map((x, i) => `<tr data-i="${i}" role="option">${cfg.cot.map(c => `<td>${esc(c.lay(x))}</td>`).join('')}</tr>`).join('')
                    : `<tr><td colspan="${cfg.cot.length}" class="enka-o-chon-trong">Không có dữ liệu phù hợp.</td></tr>`)
                + '</tbody></table>';
            toDam();
        }
        function toDam() {
            hop.querySelectorAll('tr.dang-chon').forEach(x => x.classList.remove('dang-chon'));
            const tr = hop.querySelector(`tr[data-i="${viTri}"]`);
            tr?.classList.add('dang-chon');
            tr?.scrollIntoView({ block: 'nearest' });
        }
        const api = {
            mo(tatCa) {
                if (o.disabled || o.readOnly) return;
                if (dangMo && dangMo !== api) dangMo.dong();
                dangMo = api; ve(tatCa); datViTri(); layHop().hidden = false; o.setAttribute('aria-expanded', 'true');
            },
            dong() { if (dangMo === api) { layHop().hidden = true; dangMo = null; o.setAttribute('aria-expanded', 'false'); } },
            chon(i) {
                const x = ds[i];
                if (!x) return;
                o.value = cfg.chuoi(x);
                api.dong();
                cfg.khiChon(x);
            },
            datViTri
        };
        o.addEventListener('input', () => api.mo());
        o.addEventListener('focus', () => { if (cfg.moKhiFocus) api.mo(); });
        o.addEventListener('dblclick', () => api.mo());
        if (cfg.moKhiBam) o.addEventListener('click', () => { if (dangMo === api) api.dong(); else { api.mo(true); o.select(); } });
        o.addEventListener('keydown', e => {
            const mo = dangMo === api;
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                e.preventDefault();
                if (!mo) { api.mo(); return; }
                if (!ds.length) return;
                viTri = (viTri + (e.key === 'ArrowDown' ? 1 : -1) + ds.length) % ds.length; toDam();
            } else if (e.key === 'Enter' && mo) {
                e.preventDefault(); e.stopPropagation();
                if (viTri >= 0) api.chon(viTri); else api.dong();
            } else if (e.key === 'Escape' && mo) {
                e.preventDefault(); e.stopPropagation(); api.dong();
            } else if (e.key === 'Tab' && mo && viTri >= 0 && o.value.trim()) {
                api.chon(viTri);
            }
        });
        o.addEventListener('blur', () => {
            setTimeout(() => {
                if (dangMo === api) api.dong();
                const chu = o.value.trim();
                if (!chu) { cfg.khiKhongKhop?.(''); return; }
                const x = cfg.layDs().find(d => String(cfg.chuoi(d)).toLowerCase() === chu.toLowerCase());
                if (x) { o.value = cfg.chuoi(x); cfg.khiChon(x, true); }
                else cfg.khiKhongKhop?.(chu);
            }, 120);
        });
        return api;
    }

    window.EnkaOChon = { gan };
})();
