/* ===========================================================================
   ENKANOMIYA - DANH MỤC › NGUYÊN VẬT LIỆU (kiểu CUKCUK)
   - Lưới: lọc theo cột, phân trang, chọn dòng bật Nhân bản / Sửa / Xóa, nháy đúp để sửa.
   - Popup: Tính chất, Nhóm NVL (+), ĐVT (+), Kho ngầm định dạng bảng Mã | Tên (+), Hạn sử dụng, SL tồn tối thiểu,
     lưới Đơn vị chuyển đổi (Mô tả tự tính "1 Kg = 1.000 * Gram").
   - Đóng popup khi đã sửa: hỏi "Dữ liệu đã thay đổi, bạn có muốn cất không?" (util/popup).
   ======================================================================== */
(() => {
    'use strict';
    const trang = document.querySelector('.nvl[data-nvl-ma-goi-y]');
    const bang = document.getElementById('bang-nvl');
    const form = document.getElementById('form-nvl');
    if (!trang || !bang || !form) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const ds = JSON.parse(document.getElementById('du-lieu-nvl')?.textContent || '[]');
    const dm = JSON.parse(document.getElementById('danh-muc-nvl')?.textContent || '{"nhom":[],"kho":[],"donVi":[],"ncc":[]}');
    dm.ncc ||= [];
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));
    const so = v => new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 6 }).format(Number(v) || 0);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // ===================== LƯỚI =====================
    const nut = {
        nhanBan: document.querySelector('[data-nvl-nhan-ban]'), sua: document.querySelector('[data-nvl-sua]'), xoa: document.querySelector('[data-nvl-xoa]')
    };
    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-nvl-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'),
        donVi: 'nguyên vật liệu',
        khiChon: tr => Object.values(nut).forEach(b => { b.disabled = !tr; }),
        khiMo: tr => moPopup(banGhi(tr)),
        khiNap: napLai
    });
    function napLai() { window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; }
    document.querySelector('[data-nvl-nap]').addEventListener('click', napLai);
    document.querySelector('[data-nvl-them]').addEventListener('click', () => moPopup(null));
    nut.sua.addEventListener('click', () => { const b = banGhi(luoi.dongChon()); if (b) moPopup(b); });
    // Nhân bản: chép mọi thông tin (kể cả đơn vị chuyển đổi), để trống mã mới; bản sao là nguyên vật liệu thường.
    nut.nhanBan.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (!b) return;
        moPopup({ ...b, id: 0, ma: trang.dataset.nvlMaGoiY || '', dongBo: false, phatSinh: false, ngungTheoDoi: false,
            tinhChat: b.tinhChat === 'Bán thành phẩm' ? 'Nguyên vật liệu' : b.tinhChat }, false, true);
    });
    nut.xoa.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (!b) return;
        if (b.dongBo) { thongBao(`${b.ten} đồng bộ từ Thực đơn, không xóa tại đây. Đổi loại hoặc xóa món tại Thực đơn.`, 'loi'); return; }
        if (b.phatSinh) { thongBao(`${b.ten} đã phát sinh phiếu kho hoặc định lượng món, không xóa được. Có thể chọn Ngừng theo dõi.`, 'loi'); return; }
        const f = document.getElementById('form-xoa-nvl');
        f.elements.id.value = b.id;
        f.dataset.confirm = `Xóa nguyên vật liệu ${b.ma} - ${b.ten}?`;
        f.requestSubmit();
    });

    // ===================== POPUP =====================
    const truong = ten => form.elements[ten];
    const khungCd = form.querySelector('[data-nvl-luoi-cd]');
    const thanCd = khungCd.querySelector('[data-luoi-than]');
    const oKho = form.querySelector('[data-nvl-o-kho]');
    const chuKho = oKho.querySelector('[data-nvl-chu-kho]');
    const idKho = oKho.querySelector('input[name=khoNgamDinhId]');
    const bangKho = oKho.querySelector('[data-nvl-bang-kho]');
    const oNgung = form.querySelector('input[type=checkbox][name=ngungTheoDoi]');
    let dangSua = null;

    function veDanhMuc(giuNhom) {
        const chonNhom = truong('nhomNguyenVatLieuId');
        const cu = giuNhom ?? chonNhom.value;
        chonNhom.innerHTML = '<option value=""></option>' + dm.nhom.filter(x => !x.ngung || String(x.id) === String(cu))
            .map(x => `<option value="${x.id}">${esc(x.ten)}</option>`).join('');
        chonNhom.value = cu ?? '';
        document.getElementById('ds-dvt-nvl').innerHTML = dm.donVi.filter(x => !x.ngung).map(x => `<option value="${esc(x.ten)}"></option>`).join('');
    }

    // ----- Kho ngầm định: ô gõ lọc + bảng sổ xuống Mã | Tên -----
    function datKho(id) {
        const k = dm.kho.find(x => x.id === Number(id));
        idKho.value = k ? k.id : '';
        chuKho.value = k ? k.ten : '';
    }
    function veBangKho(loc) {
        const tk = window.EnkaTimKiem;
        const dsKho = dm.kho.filter(x => (!x.ngung || x.id === Number(idKho.value)) && (!loc || (tk ? tk.khopTuKhoa(`${x.ma} ${x.ten}`, loc) : `${x.ma} ${x.ten}`.toLowerCase().includes(loc.toLowerCase()))));
        bangKho.innerHTML = `<table><thead><tr><th>Mã</th><th>Tên</th></tr></thead><tbody>${dsKho.map(x =>
            `<tr data-kho-id="${x.id}" class="${x.id === Number(idKho.value) ? 'dang-tro' : ''}"><td>${esc(x.ma)}</td><td>${esc(x.ten)}</td></tr>`).join('')
            || '<tr><td colspan="2" class="nvl-bang-so-trong">Không có kho phù hợp. Bấm + để thêm kho.</td></tr>'}</tbody></table>`;
        bangKho.hidden = false;
    }
    chuKho.addEventListener('focus', () => veBangKho(''));
    chuKho.addEventListener('click', () => veBangKho(''));
    chuKho.addEventListener('input', () => { if (!chuKho.value.trim()) idKho.value = ''; veBangKho(chuKho.value.trim()); form.dataset.daThayDoi = 'true'; });
    chuKho.addEventListener('keydown', e => {
        const dong = [...bangKho.querySelectorAll('tr[data-kho-id]')];
        let i = dong.findIndex(x => x.classList.contains('dang-tro'));
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault(); if (bangKho.hidden) veBangKho('');
            dong.forEach(x => x.classList.remove('dang-tro'));
            i = Math.min(Math.max(0, i + (e.key === 'ArrowDown' ? 1 : -1)), dong.length - 1);
            dong[i]?.classList.add('dang-tro'); dong[i]?.scrollIntoView({ block: 'nearest' });
        } else if (e.key === 'Enter' && !bangKho.hidden) {
            e.preventDefault(); if (dong[i]) { datKho(dong[i].dataset.khoId); form.dataset.daThayDoi = 'true'; } bangKho.hidden = true;
        } else if (e.key === 'Escape' && !bangKho.hidden) { e.stopPropagation(); bangKho.hidden = true; }
    });
    bangKho.addEventListener('mousedown', e => {
        const tr = e.target.closest('tr[data-kho-id]');
        if (!tr) return;
        e.preventDefault(); datKho(tr.dataset.khoId); bangKho.hidden = true; form.dataset.daThayDoi = 'true';
    });
    chuKho.addEventListener('blur', () => {
        bangKho.hidden = true;
        // Gõ dở mà không chọn: khớp đúng tên/mã thì nhận, không thì trả về kho đang chọn.
        const go = chuKho.value.trim().toLowerCase();
        const k = go ? dm.kho.find(x => x.ten.toLowerCase() === go || x.ma.toLowerCase() === go) : null;
        if (k) datKho(k.id); else datKho(go ? idKho.value : '');
    });

    // ----- Lưới đơn vị chuyển đổi: Mô tả tự tính -----
    function moTa(tr) {
        const dv = tr.querySelector('[name=cdDonVi]').value.trim();
        const tl = tr.querySelector('[name=cdTyLe]').value;
        const pt = tr.querySelector('[name=cdPhepTinh]').value;
        const chinh = truong('donVi').value.trim();
        tr.querySelector('[data-nvl-mo-ta]').textContent = dv && Number(tl) > 0 && chinh
            ? (pt === '/' ? `1 ${dv} = ${chinh} / ${so(tl)}` : `1 ${dv} = ${so(tl)} * ${chinh}`) : '';
    }
    const veMoTa = () => [...thanCd.rows].forEach(moTa);
    thanCd.addEventListener('input', e => { const tr = e.target.closest('tr'); if (tr) moTa(tr); });
    thanCd.addEventListener('change', e => { const tr = e.target.closest('tr'); if (tr) moTa(tr); });
    truong('donVi').addEventListener('input', veMoTa);
    function themDongCd(c) {
        const tr = window.EnkaLuoiPopup.themDong(khungCd);
        tr.querySelector('[name=cdDonVi]').value = c?.donVi || '';
        tr.querySelector('[name=cdTyLe]').value = c?.tyLe ?? 1;
        tr.querySelector('[name=cdPhepTinh]').value = c?.phepTinh === '/' ? '/' : '*';
        moTa(tr);
        return tr;
    }
    // Enter ở ô cuối của dòng cuối: thêm dòng mới như CUKCUK.
    thanCd.addEventListener('keydown', e => {
        if (e.key !== 'Enter') return;
        const tr = e.target.closest('tr');
        if (!tr) return;
        e.preventDefault();
        const o = [...tr.querySelectorAll('input, select')];
        const i = o.indexOf(e.target);
        if (i < o.length - 1) { o[i + 1].focus(); return; }
        if (tr === thanCd.rows[thanCd.rows.length - 1]) { themDongCd(null).querySelector('input').focus(); form.dataset.daThayDoi = 'true'; }
        else thanCd.rows[tr.sectionRowIndex + 1].querySelector('input').focus();
    });

    // ----- Thẻ Nhà cung cấp: chọn nhà cung cấp thường mua, tự hiện điện thoại, địa chỉ -----
    const khungNcc = form.querySelector('[data-nvl-luoi-ncc]');
    const thanNcc = khungNcc.querySelector('[data-luoi-than]');
    const tenNcc = x => `${x.ma} - ${x.ten}`;
    khungNcc.querySelector('template[data-luoi-mau]').content.querySelector('select[name=nccId]').innerHTML =
        '<option value=""></option>' + dm.ncc.filter(x => !x.ngung).map(x => `<option value="${x.id}">${esc(tenNcc(x))}</option>`).join('');
    function veDongNcc(tr) {
        const n = dm.ncc.find(x => String(x.id) === tr.querySelector('[name=nccId]').value);
        tr.querySelector('[data-ncc-dt]').textContent = n?.dienThoai || '';
        tr.querySelector('[data-ncc-dc]').textContent = n?.diaChi || '';
    }
    thanNcc.addEventListener('change', e => { const tr = e.target.closest('tr'); if (tr) veDongNcc(tr); });
    function themDongNcc(id) {
        const tr = window.EnkaLuoiPopup.themDong(khungNcc);
        const o = tr.querySelector('[name=nccId]');
        const n = dm.ncc.find(x => x.id === Number(id));
        // Nhà cung cấp đã ngừng theo dõi nhưng còn gắn với nguyên vật liệu: vẫn hiện để không mất liên kết.
        if (n && ![...o.options].some(x => x.value === String(n.id))) o.add(new Option(tenNcc(n) + ' (ngừng theo dõi)', n.id));
        o.value = n ? String(n.id) : '';
        veDongNcc(tr);
        return tr;
    }

    // ----- Thẻ -----
    function moThe(ten) {
        form.querySelectorAll('[data-nvl-the]').forEach(b => b.setAttribute('aria-selected', b.dataset.nvlThe === ten ? 'true' : 'false'));
        form.querySelectorAll('[data-nvl-pane]').forEach(p => { p.hidden = p.dataset.nvlPane !== ten; });
    }
    form.querySelectorAll('[data-nvl-the]').forEach(b => b.addEventListener('click', () => moThe(b.dataset.nvlThe)));

    function moPopup(n, tuDuLieuGui, laNhanBan) {
        form.reset();
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        window.EnkaLuoiPopup.xoaHet(khungCd);
        window.EnkaLuoiPopup.xoaHet(khungNcc);
        dangSua = n?.id ? ds.find(x => x.id === n.id) || null : null;
        const g = n || { ma: trang.dataset.nvlMaGoiY || '', tinhChat: 'Nguyên vật liệu', chuyenDoi: [], donViHanSuDung: 'Ngày' };
        document.getElementById('tieu-de-hop-nvl').textContent = dangSua ? `Sửa nguyên vật liệu: ${dangSua.ten}` : laNhanBan ? 'Nhân bản nguyên vật liệu' : 'Thêm nguyên vật liệu';
        veDanhMuc(g.nhomId ?? '');
        truong('id').value = n?.id || 0;
        truong('ma').value = g.ma || '';
        truong('ten').value = g.ten || '';
        const chonTc = truong('tinhChat');
        chonTc.querySelector('[data-chi-dong-bo]').hidden = !g.dongBo;
        chonTc.value = g.tinhChat || 'Nguyên vật liệu';
        truong('donVi').value = g.donVi || '';
        datKho(g.khoId);
        truong('hanSuDung').value = g.hanSuDung ?? 0;
        truong('donViHanSuDung').value = g.donViHanSuDung || 'Ngày';
        truong('tonToiThieu').value = g.tonToiThieu ?? 0;
        truong('ghiChu').value = g.ghiChu || '';
        oNgung.checked = !!g.ngungTheoDoi;
        (g.chuyenDoi || []).forEach(themDongCd);
        window.EnkaLuoiPopup.chonDong(khungCd, null);
        (g.ncc || []).forEach(themDongNcc);
        window.EnkaLuoiPopup.chonDong(khungNcc, null);
        // Đồng bộ từ Thực đơn: khóa mã, tên, ĐVT, tính chất. Đã phát sinh kho/định lượng: khóa ĐVT chính.
        const dongBo = !!g.dongBo;
        ['ma', 'ten'].forEach(t => { truong(t).readOnly = dongBo; });
        chonTc.disabled = dongBo;
        truong('donVi').readOnly = dongBo || !!g.phatSinh;
        form.querySelector('[data-nvl-them-nhanh="don-vi"]').disabled = dongBo || !!g.phatSinh;
        form.querySelector('[data-nvl-chu-y-dong-bo]').hidden = !dongBo;
        truong('donVi').title = g.phatSinh && !dongBo ? 'Đã phát sinh phiếu kho hoặc định lượng nên không đổi được ĐVT chính.' : '';
        moThe('chuyen-doi');
        window.EnkaPopup.mo('hop-nvl');
        form.dataset.daThayDoi = tuDuLieuGui || laNhanBan ? 'true' : 'false';
        (dangSua ? truong('ten') : truong('ma')).focus();
    }
    truong('ma').addEventListener('input', () => { const o = truong('ma'), v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
    form.addEventListener('input', e => { form.dataset.daThayDoi = 'true'; if (e.target.value?.trim?.()) e.target.classList.remove('co-loi'); });
    form.addEventListener('change', () => { form.dataset.daThayDoi = 'true'; });

    // ----- Thêm nhanh Nhóm / ĐVT / Kho -----
    const hopTn = document.getElementById('hop-them-nhanh-nvl');
    const tnMa = document.getElementById('nvl-tn-ma'), tnTen = document.getElementById('nvl-tn-ten');
    let loaiTn = '';
    const TEN_TN = { nhom: 'nhóm nguyên vật liệu', 'don-vi': 'đơn vị tính', kho: 'kho' };
    function maGoiY(loai) {
        const tienTo = loai === 'kho' ? 'KHO' : 'NHOM';
        const ds2 = loai === 'kho' ? dm.kho : dm.nhom;
        const lon = Math.max(0, ...ds2.map(x => Number((x.ma.match(new RegExp(`^${tienTo}(\\d+)$`, 'i')) || [])[1] || 0)));
        return `${tienTo}${String(lon + 1).padStart(2, '0')}`;
    }
    form.querySelectorAll('[data-nvl-them-nhanh]').forEach(b => b.addEventListener('click', () => {
        loaiTn = b.dataset.nvlThemNhanh;
        document.getElementById('tieu-de-them-nhanh-nvl').textContent = `Thêm nhanh ${TEN_TN[loaiTn]}`;
        hopTn.querySelectorAll('[data-nvl-tn-dong-ma]').forEach(x => { x.hidden = loaiTn === 'don-vi'; });
        tnMa.value = loaiTn === 'don-vi' ? '' : maGoiY(loaiTn);
        tnTen.value = '';
        tnTen.maxLength = loaiTn === 'don-vi' ? 30 : 100;
        hopTn.hidden = false;
        (loaiTn === 'don-vi' ? tnTen : tnTen).focus();
    }));
    hopTn.querySelectorAll('[data-nvl-dong-them-nhanh]').forEach(b => b.addEventListener('click', () => { hopTn.hidden = true; }));
    hopTn.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); catThemNhanh(); } if (e.key === 'Escape') { e.stopPropagation(); hopTn.hidden = true; } });
    hopTn.querySelector('[data-nvl-cat-them-nhanh]').addEventListener('click', catThemNhanh);
    async function catThemNhanh() {
        const ten = tnTen.value.trim(), ma = tnMa.value.trim().toUpperCase();
        if (loaiTn !== 'don-vi' && !ma) { thongBao('Mã là bắt buộc.', 'loi'); tnMa.focus(); return; }
        if (!ten) { thongBao('Tên là bắt buộc.', 'loi'); tnTen.focus(); return; }
        const fd = new FormData(document.getElementById('form-them-nhanh-dmk'));
        fd.append('loai', loaiTn); fd.append('ma', ma); fd.append('ten', ten);
        try {
            const kq = await (await fetch('/DanhMucKho/ThemNhanh', { method: 'POST', body: fd, credentials: 'same-origin' })).json();
            if (!kq.thanhCong) { thongBao(kq.thongBao || 'Không thêm được.', 'loi'); return; }
            if (loaiTn === 'nhom') { dm.nhom.push({ id: kq.id, ma: kq.ma, ten: kq.ten, ngung: false }); veDanhMuc(String(kq.id)); }
            else if (loaiTn === 'kho') { dm.kho.push({ id: kq.id, ma: kq.ma, ten: kq.ten, ngung: false }); datKho(kq.id); }
            else { dm.donVi.push({ id: kq.id, ten: kq.ten, ngung: false }); veDanhMuc(); truong('donVi').value = kq.ten; veMoTa(); }
            form.dataset.daThayDoi = 'true';
            hopTn.hidden = true;
            thongBao(`Đã thêm ${TEN_TN[loaiTn]} ${kq.ten}.`);
        } catch { thongBao('Không kết nối được máy chủ, vui lòng thử lại.', 'loi'); }
    }

    // ----- Kiểm tra và lưu -----
    function baoLoi(nd, o) {
        thongBao(nd, 'loi');
        if (o) { if (o.closest('[data-nvl-pane]')) moThe(o.closest('[data-nvl-pane]').dataset.nvlPane); o.classList.add('co-loi'); o.focus(); }
        return false;
    }
    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim(), dvt = truong('donVi').value.trim();
        let loi = true;
        if (!ma) { truong('ma').classList.add('co-loi'); loi = false; }
        if (!ten) { truong('ten').classList.add('co-loi'); loi = false; }
        if (!dvt) { truong('donVi').classList.add('co-loi'); loi = false; }
        if (!loi) return baoLoi('Vui lòng nhập đủ các ô bắt buộc (*): Mã, Tên, ĐVT.', form.querySelector('.co-loi'));
        if (!/^[A-Z0-9._\-/]{1,50}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 50 ký tự).', truong('ma'));
        if (ds.some(x => x.ma.toUpperCase() === ma && x.id !== id)) return baoLoi(`Mã nguyên vật liệu "${ma}" đã tồn tại.`, truong('ma'));
        if (Number(truong('hanSuDung').value) < 0) return baoLoi('Hạn sử dụng không được âm.', truong('hanSuDung'));
        if (Number(truong('tonToiThieu').value) < 0) return baoLoi('Số lượng tồn tối thiểu không được âm.', truong('tonToiThieu'));
        const daCo = new Set();
        for (const tr of thanCd.rows) {
            const oDv = tr.querySelector('[name=cdDonVi]'), oTl = tr.querySelector('[name=cdTyLe]');
            const dv = oDv.value.trim().toLowerCase();
            if (!dv) return baoLoi(`Dòng ${tr.sectionRowIndex + 1}: chưa nhập đơn vị chuyển đổi.`, oDv);
            if (dv === dvt.toLowerCase()) return baoLoi(`Đơn vị chuyển đổi ${oDv.value.trim()} trùng ĐVT chính.`, oDv);
            if (daCo.has(dv)) return baoLoi(`Đơn vị chuyển đổi ${oDv.value.trim()} bị lặp.`, oDv);
            daCo.add(dv);
            if (!(Number(oTl.value) > 0)) return baoLoi('Tỷ lệ chuyển đổi phải lớn hơn 0.', oTl);
        }
        const daChonNcc = new Set();
        for (const tr of thanNcc.rows) {
            const o = tr.querySelector('[name=nccId]');
            if (!o.value) return baoLoi(`Thẻ Nhà cung cấp, dòng ${tr.sectionRowIndex + 1}: chưa chọn nhà cung cấp.`, o);
            if (daChonNcc.has(o.value)) return baoLoi(`Nhà cung cấp ${o.selectedOptions[0].text} bị chọn lặp.`, o);
            daChonNcc.add(o.value);
        }
        return true;
    }
    form.addEventListener('submit', e => {
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); delete form.dataset.daXacNhan; return; }
        truong('tinhChat').disabled = false; // gửi kèm tính chất (máy chủ vẫn giữ tính chất của bản đồng bộ)
        if (form.dataset.daXacNhan === '1') return;
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi nguyên vật liệu ${ma} - ${ten}` : `Thêm nguyên vật liệu ${ma} - ${ten}`)
            + (thanCd.rows.length || thanNcc.rows.length ? ` (${[thanCd.rows.length ? `${thanCd.rows.length} đơn vị chuyển đổi` : '', thanNcc.rows.length ? `${thanNcc.rows.length} nhà cung cấp` : ''].filter(Boolean).join(', ')})` : '') + `${them}?`;
    });

    const moLai = document.getElementById('mo-lai-nvl');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-nvl-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) luoi.denDong(chon);
})();
