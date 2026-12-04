/* ===========================================================================
   ENKANOMIYA - DANH MỤC › KHÁCH HÀNG (kiểu CUKCUK, không có thẻ thành viên)
   - Lưới: lọc theo cột (ngày sinh, giới tính, nghề nghiệp...), phân trang, chọn dòng bật Nhân bản / Sửa / Xóa, nháy đúp để sửa.
   - Popup Thêm/Sửa: Nhóm khách hàng (+), nghề nghiệp gợi ý + gõ tự do; đóng khi đã sửa thì hỏi có cất không.
   - Gộp khách hàng: tick các khách trùng, chọn khách giữ lại.
   ======================================================================== */
(() => {
    'use strict';
    const trang = document.querySelector('.dt-kh[data-kh-ma-goi-y]');
    const bang = document.getElementById('bang-kh');
    const form = document.getElementById('form-kh');
    if (!trang || !bang || !form) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const ds = JSON.parse(document.getElementById('du-lieu-kh')?.textContent || '[]');
    const dm = JSON.parse(document.getElementById('danh-muc-kh')?.textContent || '{"nhom":[],"ngheNghiep":[]}');
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const boDau = s => window.EnkaTimKiem?.boDau ? window.EnkaTimKiem.boDau(s) : String(s || '').toLowerCase();
    const chuanSdt = s => String(s || '').replace(/[\s.\-()]/g, '');

    // ===================== LƯỚI =====================
    const nut = { nhanBan: document.querySelector('[data-kh-nhan-ban]'), sua: document.querySelector('[data-kh-sua]'), xoa: document.querySelector('[data-kh-xoa]') };
    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-kh-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'),
        donVi: 'khách hàng',
        khiChon: tr => Object.values(nut).forEach(b => { b.disabled = !tr; }),
        khiMo: tr => moPopup(banGhi(tr)),
        khiNap: napLai
    });
    function napLai() { window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; }
    document.querySelector('[data-kh-nap]').addEventListener('click', napLai);
    document.querySelector('[data-kh-them]').addEventListener('click', () => moPopup(null));
    nut.sua.addEventListener('click', () => { const b = banGhi(luoi.dongChon()); if (b) moPopup(b); });
    // Nhân bản: chép thông tin sang khách mới; mã gợi ý mới, để trống điện thoại / CCCD / hộ chiếu (thông tin riêng từng người).
    nut.nhanBan.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (b) moPopup({ ...b, id: 0, ma: trang.dataset.khMaGoiY || '', dienThoai: '', cccd: '', soHoChieu: '', email: '' }, false, true);
    });
    nut.xoa.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (!b) return;
        if (b.phatSinh > 0) { thongBao(`${b.ma} - ${b.ten} đã phát sinh ${b.phatSinh} đặt bàn / đơn hàng / phiếu thu nên không xóa được. Nếu bị trùng, hãy dùng Gộp khách hàng.`, 'loi'); return; }
        const f = document.getElementById('form-xoa-kh');
        f.elements.id.value = b.id;
        f.dataset.confirm = `Xóa khách hàng ${b.ma} - ${b.ten}?`;
        f.requestSubmit();
    });

    // ===================== POPUP THÊM / SỬA =====================
    const truong = ten => form.elements[ten];
    let dangSua = null;
    function veNhom(giu) {
        const o = truong('nhomKhachHangId');
        const cu = giu ?? o.value;
        o.innerHTML = '<option value=""></option>' + dm.nhom.filter(x => !x.ngung || String(x.id) === String(cu))
            .map(x => `<option value="${x.id}">${esc(x.ten)}</option>`).join('');
        o.value = cu ?? '';
    }
    document.getElementById("ds-nghe-kh").innerHTML = [...new Set([...dm.ngheNghiep, ...ds.map(x => x.ngheNghiep).filter(Boolean)])]
        .map(x => `<option value="${esc(x)}"></option>`).join('');

    function moPopup(k, tuDuLieuGui, laNhanBan) {
        form.reset();
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = k?.id ? ds.find(x => x.id === k.id) || null : null;
        const g = k || { ma: trang.dataset.khMaGoiY || '' };
        document.getElementById('tieu-de-hop-kh').textContent = dangSua ? `Sửa khách hàng: ${dangSua.ten}` : laNhanBan ? 'Nhân bản khách hàng' : 'Thêm khách hàng';
        veNhom(g.nhomId ?? '');
        truong('id').value = k?.id || 0;
        ['ma', 'ten', 'cccd', 'soHoChieu', 'dienThoai', 'ngaySinh', 'gioiTinh', 'ngheNghiep', 'tenCongTy', 'maSoThue', 'maDonViQhns', 'email', 'diaChi', 'ghiChu']
            .forEach(t => { truong(t).value = g[t] ?? ''; });
        truong('ngaySinh').max = new Date().toISOString().slice(0, 10);
        window.EnkaPopup.mo('hop-kh');
        form.dataset.daThayDoi = tuDuLieuGui || laNhanBan ? 'true' : 'false';
        (dangSua ? truong('ten') : truong('ma')).focus();
    }
    truong('ma').addEventListener('input', () => { const o = truong('ma'), v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
    form.addEventListener('input', e => { form.dataset.daThayDoi = 'true'; if (e.target.value?.trim?.()) e.target.classList.remove('co-loi'); });
    form.addEventListener('change', () => { form.dataset.daThayDoi = 'true'; });

    form.querySelector('[data-dt-them-nhanh="nhom-kh"]').addEventListener('click', () => window.EnkaThemNhanh.mo({
        loai: 'nhom-kh', tenDanhMuc: 'nhóm khách hàng', tienTo: 'NKH', dsMa: dm.nhom.map(x => x.ma),
        khiXong: kq => { dm.nhom.push({ id: kq.id, ma: kq.ma, ten: kq.ten, ngung: false }); veNhom(String(kq.id)); form.dataset.daThayDoi = 'true'; }
    }));

    function baoLoi(nd, o) { thongBao(nd, 'loi'); if (o) { o.classList.add('co-loi'); o.focus(); } return false; }
    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim(), dt = chuanSdt(truong('dienThoai').value.trim());
        let du = true;
        [['ma', ma], ['ten', ten], ['dienThoai', dt]].forEach(([t, v]) => { if (!v) { truong(t).classList.add('co-loi'); du = false; } });
        if (!du) return baoLoi('Vui lòng nhập đủ các ô bắt buộc (*): Mã khách hàng, Tên khách hàng, ĐT di động.', form.querySelector('.co-loi'));
        if (!/^[A-Z0-9._\-/]{1,30}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).', truong('ma'));
        if (ds.some(x => x.ma.toUpperCase() === ma && x.id !== id)) return baoLoi(`Mã khách hàng "${ma}" đã tồn tại.`, truong('ma'));
        if (!/^\+?\d{8,15}$/.test(dt)) return baoLoi('ĐT di động gồm 8 đến 15 chữ số.', truong('dienThoai'));
        const trung = ds.find(x => chuanSdt(x.dienThoai) === dt && x.id !== id);
        if (trung) return baoLoi(`ĐT ${dt} đã dùng cho khách ${trung.ma} - ${trung.ten}. Có thể dùng Gộp khách hàng nếu là cùng một người.`, truong('dienThoai'));
        const cccd = truong('cccd').value.trim();
        if (cccd && !/^(\d{9}|\d{12})$/.test(cccd)) return baoLoi('Số CCCD gồm 9 hoặc 12 chữ số.', truong('cccd'));
        const ns = truong('ngaySinh').value;
        if (ns && (ns > new Date().toISOString().slice(0, 10) || ns < '1900-01-01')) return baoLoi('Ngày sinh không hợp lệ.', truong('ngaySinh'));
        const mst = truong('maSoThue').value.trim().replace(/\s/g, '');
        if (mst && !/^\d{10}(-?\d{3})?$/.test(mst)) return baoLoi('Mã số thuế gồm 10 hoặc 13 chữ số.', truong('maSoThue'));
        const qhns = truong('maDonViQhns').value.trim();
        if (qhns && !/^\d{7}$/.test(qhns)) return baoLoi('Mã số ĐVCQHVNS gồm 7 chữ số.', truong('maDonViQhns'));
        const email = truong('email').value.trim();
        if (email && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) return baoLoi('Email không hợp lệ.', truong('email'));
        return true;
    }
    form.addEventListener('submit', e => {
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); delete form.dataset.daXacNhan; return; }
        if (form.dataset.daXacNhan === '1') return;
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi khách hàng ${ma} - ${ten}` : `Thêm khách hàng ${ma} - ${ten}`) + `${them}?`;
    });

    // ===================== GỘP KHÁCH HÀNG =====================
    const formGop = document.getElementById('form-gop-kh');
    const thanGop = formGop.querySelector('[data-gop-than]');
    const chonGiu = formGop.elements.giuLaiId;
    const timGop = formGop.querySelector('[data-gop-tim]');
    let daTick = new Set();
    function veGop() {
        const tk = timGop.value.trim();
        const khop = x => !tk || (window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(`${x.ma} ${x.ten} ${x.dienThoai}`, tk) : `${x.ma} ${x.ten} ${x.dienThoai}`.toLowerCase().includes(tk.toLowerCase()));
        // Khách đã tick luôn hiện ở đầu để dễ xem lại.
        const dsHien = [...ds.filter(x => daTick.has(x.id)), ...ds.filter(x => !daTick.has(x.id) && khop(x)).slice(0, 300)];
        thanGop.innerHTML = dsHien.map(x => `<tr class="${daTick.has(x.id) ? 'enka-dong-duoc-chon' : ''}"><td class="cot-chon"><input type="checkbox" value="${x.id}" ${daTick.has(x.id) ? 'checked' : ''} aria-label="Chọn ${esc(x.ten)}" /></td>
            <td>${esc(x.ma)}</td><td>${esc(x.ten)}</td><td>${esc(x.dienThoai)}</td><td>${esc(x.diaChi)}</td><td class="cot-so">${x.phatSinh}</td></tr>`).join('')
            || '<tr><td colspan="6" class="nvl-bang-so-trong">Không có khách hàng phù hợp.</td></tr>';
        const giu = chonGiu.value;
        const dsTick = ds.filter(x => daTick.has(x.id));
        chonGiu.innerHTML = dsTick.map(x => `<option value="${x.id}">${esc(x.ma)} - ${esc(x.ten)}${x.dienThoai ? ' (' + esc(x.dienThoai) + ')' : ''}</option>`).join('');
        if (dsTick.some(x => String(x.id) === giu)) chonGiu.value = giu;
        else if (dsTick.length) chonGiu.value = String([...dsTick].sort((a, b) => b.phatSinh - a.phatSinh)[0].id);
        formGop.querySelector('[data-gop-dem]').textContent = dsTick.length ? `Đã chọn ${dsTick.length} khách hàng.` : 'Chưa chọn khách hàng nào.';
    }
    thanGop.addEventListener('change', e => {
        if (e.target.type !== 'checkbox') return;
        const id = Number(e.target.value);
        if (e.target.checked) daTick.add(id); else daTick.delete(id);
        veGop();
    });
    thanGop.addEventListener('click', e => {
        const tr = e.target.closest('tr');
        if (!tr || e.target.type === 'checkbox') return;
        const o = tr.querySelector('input[type=checkbox]');
        if (o) { o.checked = !o.checked; o.dispatchEvent(new Event('change', { bubbles: true })); }
    });
    timGop.addEventListener('input', veGop);
    document.querySelector('[data-kh-gop]').addEventListener('click', () => {
        daTick = new Set();
        const b = banGhi(luoi.dongChon());
        if (b) {
            daTick.add(b.id);
            // Gợi ý: tick sẵn khách trùng tên hoặc trùng điện thoại với khách đang chọn.
            ds.filter(x => x.id !== b.id && ((x.dienThoai && chuanSdt(x.dienThoai) === chuanSdt(b.dienThoai)) || boDau(x.ten) === boDau(b.ten))).forEach(x => daTick.add(x.id));
        }
        timGop.value = '';
        veGop();
        window.EnkaPopup.mo('hop-gop-kh');
        timGop.focus();
    });
    formGop.addEventListener('submit', e => {
        const dsTick = ds.filter(x => daTick.has(x.id));
        if (dsTick.length < 2) { e.preventDefault(); e.stopImmediatePropagation(); delete formGop.dataset.daXacNhan; thongBao('Chọn ít nhất 2 khách hàng để gộp (khách giữ lại và khách bị gộp).', 'loi'); return; }
        const an = formGop.querySelector('[data-gop-an]');
        an.innerHTML = dsTick.map(x => `<input type="hidden" name="gopIds" value="${x.id}" />`).join('');
        if (formGop.dataset.daXacNhan === '1') return;
        const giu = dsTick.find(x => String(x.id) === chonGiu.value);
        const bi = dsTick.filter(x => x !== giu);
        const chungTu = bi.reduce((t, x) => t + x.phatSinh, 0);
        formGop.dataset.confirm = `Gộp ${bi.length} khách hàng (${bi.map(x => x.ma).join(', ')}) vào ${giu.ma} - ${giu.ten}?`
            + (chungTu ? ` ${chungTu} đặt bàn / đơn hàng / phiếu thu sẽ chuyển sang khách giữ lại.` : '') + ' Khách bị gộp sẽ bị xóa, không hoàn tác được.';
    });

    const moLai = document.getElementById('mo-lai-kh');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-kh-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) luoi.denDong(chon);
})();
