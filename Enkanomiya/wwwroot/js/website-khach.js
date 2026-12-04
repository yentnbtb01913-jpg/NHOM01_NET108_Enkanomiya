/* ===========================================================================
   ENKANOMIYA - THIẾT LẬP HỆ THỐNG › WEBSITE KHÁCH HÀNG
   Chân trang (kiểm tra link mạng xã hội) · Trang thực đơn: lọc nhóm, xếp thứ tự nhóm/món, nổi bật, ẩn món,
   popup Sửa nhóm, popup Thêm món lên web (chọn món có sẵn + ảnh, tạo món mới bằng popup đầy đủ), đổi ảnh món.
   ======================================================================== */
(() => {
    'use strict';
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const bao = (nd, loai = 'loi') => window.EnkaUtil?.thongBao?.(nd, loai);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const boDau = s => String(s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
    const khop = (gt, tu) => window.EnkaTimKiem?.khopTuKhoa ? EnkaTimKiem.khopTuKhoa(gt, tu) : boDau(gt).includes(boDau(tu));
    const vn = new Intl.NumberFormat('vi-VN');
    const gia = m => `${vn.format(Math.round(m.gia))} đ${m.donVi ? '/' + m.donVi.toLowerCase() : ''}`;
    const gui = (form, cauHoi) => { form.dataset.confirm = cauHoi; form.requestSubmit(); };

    // ===================== CHÂN TRANG =====================
    const formCt = $('[data-wk-chan-trang]');
    formCt?.addEventListener('submit', e => {
        if (formCt.dataset.daXacNhan === '1') return;
        formCt.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        for (const o of $$('[data-wk-link]', formCt)) {
            const v = o.value.trim();
            if (!v) continue;
            const laZaloSo = o.dataset.wkLink === 'WEB.CT.Zalo' && /^\+?\d{8,15}$/.test(v);
            if (!laZaloSo && !/^https:\/\/[^\s/$.?#].[^\s]*$/i.test(v)) {
                e.preventDefault(); e.stopImmediatePropagation();
                o.classList.add('co-loi'); o.focus();
                return bao(`${o.labels?.[0]?.textContent.trim() || 'Liên kết'}: phải bắt đầu bằng https://${o.dataset.wkLink === 'WEB.CT.Zalo' ? ' hoặc là số điện thoại Zalo' : ''}.`);
            }
        }
    });

    // ===================== TRANG THỰC ĐƠN =====================
    const nguon = document.getElementById('du-lieu-website');
    if (!nguon) return;
    const dl = JSON.parse(nguon.textContent);
    const nhomTheoId = new Map(dl.nhom.map(n => [n.id, n]));
    const monTheoId = new Map(dl.mon.map(m => [m.id, m]));
    const dsNhomEl = $('[data-wk-ds-nhom]');

    // Lọc nhóm: tất cả / đang lên web / chưa lên web / thiếu ảnh bìa.
    $$('[data-wk-loc]').forEach(nut => nut.addEventListener('click', () => {
        $$('[data-wk-loc]').forEach(x => x.setAttribute('aria-pressed', x === nut ? 'true' : 'false'));
        const loc = nut.dataset.wkLoc;
        $$('[data-wk-nhom]', dsNhomEl).forEach(a => {
            a.hidden = loc === 'web' ? a.dataset.web !== '1' : loc === 'an' ? a.dataset.web !== '0' : loc === 'thieu-bia' ? a.dataset.thieuBia !== '1' : false;
        });
    }));

    // Xếp thứ tự: đổi chỗ trên màn hình, bấm Cất mới lưu (qua popup xác nhận).
    function doiCho(el, len, chon) {
        const cung = $$(chon, el.parentElement);
        const i = cung.indexOf(el), j = len ? i - 1 : i + 1;
        if (j < 0 || j >= cung.length) return false;
        if (len) cung[j].before(el); else cung[j].after(el);
        el.classList.add('wk-vua-doi'); setTimeout(() => el.classList.remove('wk-vua-doi'), 600);
        return true;
    }
    const nutCatNhom = $('[data-wk-cat-thu-tu-nhom]');
    document.addEventListener('click', e => {
        const n = e.target.closest('[data-wk-len-nhom], [data-wk-xuong-nhom]');
        if (n) {
            const the = n.closest('[data-wk-nhom]');
            if (doiCho(the, n.hasAttribute('data-wk-len-nhom'), '[data-wk-nhom][data-web="1"]')) nutCatNhom.hidden = false;
            return;
        }
        const m = e.target.closest('[data-wk-len-mon], [data-wk-xuong-mon]');
        if (m) {
            const o = m.closest('[data-wk-mon]');
            if (doiCho(o, m.hasAttribute('data-wk-len-mon'), '[data-wk-mon]')) o.closest('[data-wk-nhom]').querySelector('[data-wk-cat-thu-tu-mon]').hidden = false;
        }
    });
    nutCatNhom?.addEventListener('click', () => {
        const f = document.getElementById('form-wk-thu-tu-nhom');
        $$('input[name="ids"]', f).forEach(x => x.remove());
        const ten = [];
        $$('[data-wk-nhom][data-web="1"]', dsNhomEl).forEach(a => {
            const id = Number(a.dataset.wkNhom);
            f.insertAdjacentHTML('beforeend', `<input type="hidden" name="ids" value="${id}" />`);
            ten.push(nhomTheoId.get(id)?.ten);
        });
        gui(f, `Lưu thứ tự nhóm trên website: ${ten.join(' → ')}?`);
    });
    $$('[data-wk-cat-mon]').forEach(nut => nut.addEventListener('click', () => {
        const f = document.getElementById('form-wk-thu-tu-mon');
        $$('input[name="ids"]', f).forEach(x => x.remove());
        f.elements.namedItem('nhomId').value = nut.dataset.wkCatMon;
        const ten = [];
        $$('[data-wk-mon]', $(`[data-wk-luoi-mon="${nut.dataset.wkCatMon}"]`)).forEach(o => {
            f.insertAdjacentHTML('beforeend', `<input type="hidden" name="ids" value="${o.dataset.wkMon}" />`);
            ten.push(monTheoId.get(Number(o.dataset.wkMon))?.ten);
        });
        gui(f, `Lưu thứ tự món nhóm "${nut.dataset.ten}": ${ten.join(' → ')}? Thứ tự này dùng chung với máy order.`);
    }));
    $$('[data-wk-hoan-mon]').forEach(nut => nut.addEventListener('click', () => location.reload()));

    // Nổi bật / ẩn món khỏi web.
    $$('[data-wk-noi-bat]').forEach(nut => nut.addEventListener('click', () => {
        const f = document.getElementById('form-wk-noi-bat');
        f.elements.namedItem('monId').value = nut.dataset.wkNoiBat;
        f.elements.namedItem('bat').value = nut.dataset.bat === '1' ? 'true' : 'false';
        gui(f, nut.dataset.bat === '1' ? `Đặt "${nut.dataset.ten}" làm món nổi bật (nhãn "Nên thử", hiện ô lớn trong nhóm)?` : `Bỏ món nổi bật "${nut.dataset.ten}"?`);
    }));
    $$('[data-wk-an-mon]').forEach(nut => nut.addEventListener('click', () => {
        const f = document.getElementById('form-wk-an-mon');
        f.elements.namedItem('monId').value = nut.dataset.wkAnMon;
        gui(f, `Ẩn món "${nut.dataset.ten}" khỏi website? Máy order và thu ngân không bị ảnh hưởng.`);
    }));

    // ===================== POPUP SỬA NHÓM =====================
    const formNhom = document.getElementById('form-wk-nhom');
    const khungBiaNhom = document.getElementById('wk-nhom-anh');
    $$('[data-wk-sua-nhom]').forEach(nut => nut.addEventListener('click', () => {
        const n = nhomTheoId.get(Number(nut.dataset.wkSuaNhom));
        if (!n || !formNhom) return;
        formNhom.reset();
        formNhom.elements.namedItem('id').value = n.id;
        $('[data-wk-nhom-ten]', formNhom).value = n.ten;
        formNhom.elements.namedItem('tenTiengAnh').value = n.tenEn;
        $('[data-wk-nhom-web]', formNhom).checked = n.web;
        window.EnkaChonAnh?.dat(khungBiaNhom, n.anhBia);
        formNhom.dataset.daThayDoi = 'false';
        document.getElementById('tieu-de-hop-nhom-web').textContent = `Nhóm trên website: ${n.ten}`;
        window.EnkaPopup.mo('hop-nhom-web');
    }));
    formNhom?.addEventListener('submit', () => {
        const n = nhomTheoId.get(Number(formNhom.elements.namedItem('id').value));
        const web = $('[data-wk-nhom-web]', formNhom).checked;
        formNhom.dataset.confirm = `Lưu nhóm "${n?.ten}" trên website?` + (n && n.web !== web ? (web ? ' Nhóm sẽ hiện trên trang thực đơn (đứng cuối, xếp lại sau).' : ' Nhóm và các món của nhóm sẽ ẩn khỏi trang thực đơn.') : '');
    });

    // ===================== POPUP THÊM MÓN LÊN WEB / ĐỔI ẢNH =====================
    const formMon = document.getElementById('form-wk-mon');
    if (!formMon) return;
    const khungAnhMon = document.getElementById('wk-anh-mon');
    const khungBiaMoi = document.getElementById('wk-mn-anh-bia');
    const oTim = $('[data-wk-tim-mon]', formMon), oLocNhom = $('[data-wk-loc-nhom]', formMon), dsChon = $('[data-wk-ds-chon]', formMon);
    const oViTri = $('[data-wk-vi-tri]', formMon);
    let cheDo = 'them', nhomDangDung = 0;

    oLocNhom.innerHTML = '<option value="0">Tất cả nhóm</option>' + dl.nhom.map(n => `<option value="${n.id}">${esc(n.ten)}</option>`).join('');

    function chuyenThe(ten) {
        $$('[data-wk-the]', formMon).forEach(b => b.setAttribute('aria-selected', b.dataset.wkThe === ten ? 'true' : 'false'));
        $$('[data-wk-phan]', formMon).forEach(p => { p.hidden = p.dataset.wkPhan !== ten; });
        $('[data-wk-nut-cat]', formMon).hidden = ten === 'tao-moi';
    }
    $$('[data-wk-the]', formMon).forEach(b => b.addEventListener('click', () => chuyenThe(b.dataset.wkThe)));

    function veDanhSach() {
        const tu = oTim.value.trim(), nhom = Number(oLocNhom.value);
        const chon = Number(formMon.elements.namedItem('monId').value);
        const ds = dl.mon.filter(m => !m.web && (!nhom || m.nhomId === nhom) && (!tu || khop(m.ten, tu) || khop(m.ma, tu)));
        dsChon.innerHTML = ds.length ? ds.map(m => `<li role="option" tabindex="0" data-wk-chon="${m.id}" aria-selected="${m.id === chon}" class="${m.id === chon ? 'dang-chon' : ''}">
                <span class="wk-mon-anh nho">${m.anh ? `<img src="${esc(m.anh)}" alt="" loading="lazy" />` : '<span class="wk-o-trong"></span>'}</span>
                <span><b>${esc(m.ten)}</b><small>${esc(nhomTheoId.get(m.nhomId)?.ten)} · ${gia(m)}${!m.anh && !m.combo ? ' · <em>chưa có ảnh</em>' : ''}${m.het ? ' · đang hết' : ''}</small></span></li>`).join('')
            : `<li class="wk-trong">${dl.mon.some(m => !m.web) ? 'Không có món phù hợp.' : 'Tất cả món đang bán đã lên web.'} Có thể tạo món mới ở thẻ “Tạo món mới”.</li>`;
    }
    oTim.addEventListener('input', veDanhSach);
    oTim.addEventListener('keydown', e => { if (e.key === 'Enter') e.preventDefault(); });
    oLocNhom.addEventListener('change', () => { nhomDangDung = Number(oLocNhom.value); veDanhSach(); capNhatTaoMoi(); });
    dsChon.addEventListener('click', e => { const li = e.target.closest('[data-wk-chon]'); if (li) chonMon(Number(li.dataset.wkChon)); });
    dsChon.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { const li = e.target.closest('[data-wk-chon]'); if (li) { e.preventDefault(); chonMon(Number(li.dataset.wkChon)); } } });

    function chonMon(id) {
        const m = monTheoId.get(id);
        if (!m) return;
        const n = nhomTheoId.get(m.nhomId);
        formMon.elements.namedItem('monId').value = id;
        $('[data-wk-mon-chon]', formMon).innerHTML = `<div class="wk-mon-chon-dong"><span class="wk-mon-anh">${m.anh ? `<img src="${esc(m.anh)}" alt="" />` : '<span class="wk-o-trong"></span>'}</span>
            <span><b>${esc(m.ten)}</b><small>${esc(m.ma)} · ${esc(n?.ten)} · ${gia(m)}</small>${m.het ? '<small class="wk-chu-cam">Món đang hết: lên web nhưng tạm ẩn cho tới khi Bếp báo còn.</small>' : ''}${m.combo ? '<small>Combo hiện ở khu Combo cuối trang (không dùng ảnh).</small>' : ''}</span></div>`;
        $('[data-wk-khoi-anh-mon]', formMon).hidden = false;
        $('[data-wk-bat-buoc-anh]', formMon).hidden = m.combo;
        window.EnkaChonAnh?.dat(khungAnhMon, m.anh);
        // Nhóm của món chưa lên web: bật nhóm luôn (tên tiếng Anh, ảnh bìa, vị trí).
        const canNhom = cheDo === 'them' && n && !n.web && !m.combo;
        const khoiNhom = $('[data-wk-khoi-nhom-moi]', formMon);
        khoiNhom.hidden = !canNhom;
        $$('input, select', khoiNhom).forEach(x => { x.disabled = !canNhom; });
        if (canNhom) {
            $('[data-wk-nhom-moi-ten]', formMon).textContent = `Nhóm "${n.ten}" chưa lên web — nhóm sẽ được bật cùng món này`;
            formMon.elements.namedItem('tenTiengAnhNhom').value = n.tenEn;
            const web = dl.nhom.filter(x => x.web).sort((a, b) => a.thuTu - b.thuTu);
            oViTri.innerHTML = '<option value="0">Đầu trang (trước tất cả nhóm)</option>' + web.map(x => `<option value="${x.id}">Sau "${esc(x.ten)}"</option>`).join('');
            oViTri.value = web.length ? String(web.at(-1).id) : '0';
            window.EnkaChonAnh?.dat(khungBiaMoi, n.anhBia);
        }
        $$('[data-wk-chon]', dsChon).forEach(li => { const c = Number(li.dataset.wkChon) === id; li.classList.toggle('dang-chon', c); li.setAttribute('aria-selected', c); });
    }

    function capNhatTaoMoi() {
        const n = nhomTheoId.get(nhomDangDung);
        $('[data-wk-tao-moi-nhom]', formMon).textContent = n ? `Nhóm thực đơn điền sẵn: ${n.ten}.` : 'Chọn nhóm thực đơn trong form.';
    }

    function moPopup(che, nhomId, monId) {
        cheDo = che;
        nhomDangDung = nhomId || 0;
        formMon.reset();
        formMon.elements.namedItem('monId').value = '0';
        $('[data-wk-mon-chon]', formMon).innerHTML = '<p class="wk-ghi-chu">Chọn một món trong danh sách.</p>';
        $('[data-wk-khoi-anh-mon]', formMon).hidden = true;
        $('[data-wk-khoi-nhom-moi]', formMon).hidden = true;
        formMon.classList.toggle('wk-che-do-doi-anh', che === 'doi-anh');
        $('[data-wk-the-popup]', formMon).hidden = che === 'doi-anh';
        $('[data-wk-chon-mon]', formMon).hidden = che === 'doi-anh';
        $('[data-wk-nut-cat]', formMon).innerHTML = che === 'doi-anh' ? 'Cất ảnh' : 'Đưa lên web';
        oLocNhom.value = String(nhomDangDung); oTim.value = '';
        chuyenThe('co-san'); capNhatTaoMoi(); veDanhSach();
        const m = monId ? monTheoId.get(monId) : null;
        document.getElementById('tieu-de-hop-mon-web').textContent = che === 'doi-anh' ? `Đổi ảnh món: ${m?.ten ?? ''}` : 'Thêm món lên website';
        if (m) { if (che === 'them' && m.web) { oLocNhom.value = '0'; } chonMon(m.id); }
        formMon.dataset.daThayDoi = 'false';
        window.EnkaPopup.mo('hop-mon-web');
        if (che === 'them') oTim.focus();
    }
    $$('[data-wk-them-mon]').forEach(nut => nut.addEventListener('click', () => moPopup('them', Number(nut.dataset.wkThemMon), Number(nut.dataset.mon || 0))));
    $$('[data-wk-doi-anh]').forEach(nut => nut.addEventListener('click', () => moPopup('doi-anh', 0, Number(nut.dataset.wkDoiAnh))));

    formMon.addEventListener('submit', e => {
        if (formMon.dataset.daXacNhan === '1') return;
        const dung = (nd) => { e.preventDefault(); e.stopImmediatePropagation(); bao(nd); };
        const m = monTheoId.get(Number(formMon.elements.namedItem('monId').value));
        if (!m) return dung('Hãy chọn một món trong danh sách.');
        if (cheDo === 'doi-anh' && !window.EnkaChonAnh?.daDoi(khungAnhMon)) return dung('Bạn chưa chọn ảnh mới cho món.');
        if (!m.combo && !window.EnkaChonAnh?.coAnh(khungAnhMon)) return dung(`Món "${m.ten}" chưa có ảnh. Hãy chọn ảnh trong thư viện hoặc tải ảnh mới.`);
        const n = nhomTheoId.get(m.nhomId);
        formMon.dataset.confirm = cheDo === 'doi-anh' ? `Đổi ảnh món "${m.ten}"? Ảnh mới dùng cho mọi nơi (web, máy order, thu ngân).`
            : `Đưa món "${m.ten}" lên website?` + (!$('[data-wk-khoi-nhom-moi]', formMon).hidden ? ` Nhóm "${n?.ten}" cũng sẽ được bật trên trang thực đơn.` : '')
              + (window.EnkaChonAnh?.daDoi(khungAnhMon) ? ' Ảnh món sẽ được thay bằng ảnh vừa chọn.' : '');
    });

    // Tạo món mới: đóng popup này, mở popup Thêm món đầy đủ (Danh mục › Thực đơn) với nhóm điền sẵn.
    $('[data-wk-mo-form-mon]', formMon).addEventListener('click', () => {
        formMon.dataset.daThayDoi = 'false';
        window.EnkaPopup.dong('hop-mon-web');
        $('[data-wk-tao-mon-an]')?.click();
        setTimeout(() => {
            const f = document.getElementById('form-mon');
            const n = nhomTheoId.get(nhomDangDung);
            const o = f?.elements.namedItem('nhom');
            if (o && n) { const lc = [...o.options].find(x => x.value.toLocaleLowerCase('vi') === n.ten.toLocaleLowerCase('vi')); if (lc) o.value = lc.value; }
        }, 0);
    });

    // Vừa lưu món mới từ form đầy đủ (chonMon) → mở sẵn bước đưa món lên web.
    if (dl.chonMon && monTheoId.has(dl.chonMon)) {
        const m = monTheoId.get(dl.chonMon);
        moPopup(m.web ? 'doi-anh' : 'them', 0, m.id);
    }
    // Quay lại sau khi lưu nhóm/món: cuộn tới nhóm vừa thao tác.
    const nhomUrl = new URLSearchParams(location.search).get('nhom');
    if (nhomUrl) { const a = document.getElementById(`wk-nhom-${nhomUrl}`); if (a) { a.scrollIntoView({ block: 'start' }); a.classList.add('wk-vua-doi'); setTimeout(() => a.classList.remove('wk-vua-doi'), 1500); } }
})();
