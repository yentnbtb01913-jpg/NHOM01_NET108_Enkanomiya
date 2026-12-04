/* ===========================================================================
   ENKANOMIYA - MUA HÀNG › TRẢ NỢ (kiểu CUKCUK)
   1. Danh sách nhà cung cấp đang nợ (lọc cột, phân trang, dòng tổng) – nút $ Trả nợ ở mỗi dòng; Nạp để tải lại.
   2. Popup Trả nợ: Tiền mặt / Tiền gửi, nhà cung cấp, ngày trả + Lấy dữ liệu, Số trả (tự chia phiếu cũ trước),
      lưới phiếu nhập còn nợ (tích = trả hết; sửa Số trả từng dòng). Trả tiền → bước 3.
   3. Popup Phiếu chi tiền loại Trả nợ (chưa lưu): người nhận, lý do, nhân viên chi, tài khoản, số phiếu → Cất (xác nhận)
      lưu phiếu chi + phần trả từng phiếu nhập; danh sách nợ tự tải lại.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-tn]');
    if (!goc) return;
    const dm = JSON.parse(document.getElementById('du-lieu-tra-no').textContent).dm;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vnTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = n => vnTien.format(Math.round(Number(n) || 0));
    // Số tiền kiểu Việt Nam "1.250.000"; ô trống = 0, sai định dạng = NaN.
    function docSo(s) {
        const t = String(s ?? '').replace(/[\s.]/g, '').replace(',', '.');
        if (!t) return 0;
        return /^-?\d*\.?\d+$/.test(t) ? Number(t) : NaN;
    }
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngayVn = s => { const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()}`; };
    const ngayIso = d => `${d.getFullYear()}-${hai(d.getMonth() + 1)}-${hai(d.getDate())}`;
    const homNay = () => ngayIso(new Date());
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const tk = window.EnkaTimKiem;
    const nccTheoId = id => dm.ncc.find(x => x.id === Number(id));
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }

    // ===================== DANH SÁCH NHÀ CUNG CẤP ĐANG NỢ =====================
    const than = $('[data-tn-than]'), trong = $('[data-tn-trong]');
    const bieuTuongTraNo = $('template[data-tn-bieu-tuong]').innerHTML;
    const oLoc = $$('[data-tn-loc]'), oPt = $('[data-tn-loc-pt]');
    let dsNo = [], dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-tn-phan-trang]'), { layDong: () => dongKhop, donVi: 'nhà cung cấp', khiNap: () => layDs() });
    async function layDs() {
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try { dsNo = (await getJson('/MuaHang/DuLieuTraNo')).dong; }
        catch (loi) { dsNo = []; thongBao(loi.message, 'loi'); }
        veBang();
    }
    function khop(r) {
        return oLoc.every(o => {
            const v = o.value.trim();
            if (!v) return true;
            if (o.dataset.tnLoc === 'conNo') {
                const s = docSo(v), g = Number(r.conNo);
                return oPt.value === 'le' ? g <= s : oPt.value === 'ge' ? g >= s : g === s;
            }
            const chu = String(r[o.dataset.tnLoc] ?? '');
            return tk ? tk.khopTuKhoa(chu, v) : chu.toLowerCase().includes(v.toLowerCase());
        });
    }
    function veBang() {
        than.innerHTML = dsNo.map(r => `<tr data-id="${r.id}">
            <td class="mh-cot-nut-tn"><button type="button" class="mh-nut-tra-no" data-tn-tra="${r.id}">
                ${bieuTuongTraNo} Trả nợ</button></td>
            <td class="mh-cot-ma">${maHoa(r.ma)}</td><td>${maHoa(r.ten)}</td><td class="mh-cot-so-phieu">${r.soPhieu}</td><td class="cot-tien">${tien(r.conNo)}</td></tr>`).join('');
        const tatCa = [...than.rows];
        dongKhop = tatCa.filter(tr => khop(dsNo.find(r => r.id === Number(tr.dataset.id))));
        tatCa.forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        trong.hidden = dongKhop.length > 0;
        trong.textContent = dsNo.length ? 'Không có nhà cung cấp phù hợp bộ lọc.' : 'Không còn nhà cung cấp nào đang nợ.';
        const khopDs = dongKhop.map(tr => dsNo.find(r => r.id === Number(tr.dataset.id)));
        $('[data-tn-dem]').textContent = `${khopDs.length} nhà cung cấp`;
        $('[data-tn-tong]').textContent = tien(khopDs.reduce((s, r) => s + Number(r.conNo), 0));
        phanTrang.veLaiTuDau();
    }
    oLoc.forEach(o => o.addEventListener('input', veBang));
    oPt.addEventListener('change', veBang);
    $('[data-tn-nap]').addEventListener('click', async () => {
        try { Object.assign(dm, await getJson('/MuaHang/DanhMuc')); } catch { }
        await layDs();
        thongBao('Đã tải lại danh sách công nợ.', 'thanh-cong');
    });
    than.addEventListener('click', e => {
        const b = e.target.closest('[data-tn-tra]');
        if (b) moTraNo(Number(b.dataset.tnTra));
    });

    // ===================== POPUP TRẢ NỢ =====================
    const form = $('[data-tn-form]');
    const thanPhieu = $('[data-tn-dong]', form);
    const oMa = $('[data-tn-ncc-ma]', form), oTen = $('[data-tn-ncc-ten]', form), oSoTra = $('[data-tn-so-tra]', form);
    let nccId = null, dsPhieu = [];
    const maQuy = () => form.querySelector('input[name=quy]:checked').value;
    window.EnkaOChon.gan(oMa, {
        layDs: () => dm.ncc.filter(n => !n.ngung || n.id === nccId),
        cot: [{ ten: 'Mã', lay: n => n.ma, rong: '120px' }, { ten: 'Tên nhà cung cấp', lay: n => n.ten }, { ten: 'Còn nợ', lay: n => tien(n.conNo), rong: '110px' }],
        chuoi: n => n.ma, rongToiThieu: 520,
        khiChon: n => { if (n.id !== nccId) { chonNcc(n); layPhieuNo(); } },
        khiKhongKhop: chu => {
            if (!chu) { if (nccId) { chonNcc(null); veLuoi(); } return; }
            chonNcc(null); oMa.value = chu; oMa.classList.add('co-loi'); veLuoi();
            thongBao(`Không có nhà cung cấp mã "${chu}".`, 'loi');
        }
    });
    function chonNcc(n) {
        nccId = n?.id ?? null; oMa.value = n?.ma ?? ''; oTen.value = n?.ten ?? ''; oMa.classList.remove('co-loi');
        dsPhieu = [];
    }
    async function moTraNo(id) {
        form.reset();
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        form.elements.ngay.value = homNay(); form.elements.ngay.max = homNay();
        chonNcc(nccTheoId(id) ?? null);
        veLuoi();
        window.EnkaPopup.mo('hop-tra-no');
        await layPhieuNo();
        setTimeout(() => oSoTra.focus(), 60);
    }
    async function layPhieuNo() {
        if (!nccId) { dsPhieu = []; veLuoi(); return; }
        if (!form.elements.ngay.value || form.elements.ngay.value > homNay()) { thongBao('Ngày trả tiền không hợp lệ (không được ở tương lai).', 'loi'); return; }
        try { dsPhieu = (await getJson(`/MuaHang/PhieuNo?nccId=${nccId}&ngay=${form.elements.ngay.value}`)).dong.map(x => ({ ...x, soTra: 0 })); }
        catch (loi) { dsPhieu = []; thongBao(loi.message, 'loi'); }
        veLuoi();
    }
    $('[data-tn-lay]', form).addEventListener('click', layPhieuNo);
    form.elements.ngay.addEventListener('change', layPhieuNo);

    function veLuoi() {
        thanPhieu.innerHTML = dsPhieu.length ? dsPhieu.map((p, i) => `<tr data-i="${i}">
            <td class="mh-c-chon"><input type="checkbox" data-tn-chon aria-label="Trả phiếu ${maHoa(p.so)}" /></td>
            <td>${ngayVn(p.ngay)}</td><td>${maHoa(p.so)}</td><td class="mh-c-tien">${tien(p.phaiTra)}</td><td class="mh-c-tien">${tien(p.chuaTra)}</td>
            <td class="mh-c-tien"><input data-tn-tra-dong inputmode="numeric" aria-label="Số trả phiếu ${maHoa(p.so)}" /></td></tr>`).join('')
            : `<tr><td colspan="6" class="qt-trong-nho">${nccId ? 'Nhà cung cấp không còn phiếu nhập nợ đến ngày đã chọn.' : 'Chọn nhà cung cấp để lấy danh sách phiếu nhập còn nợ.'}</td></tr>`;
        $('[data-tn-dem-phieu]', form).textContent = dsPhieu.length ? `${dsPhieu.length} phiếu nhập còn nợ` : '';
        $('[data-tn-tong-phai]', form).textContent = tien(dsPhieu.reduce((s, p) => s + Number(p.phaiTra), 0));
        $('[data-tn-tong-chua]', form).textContent = tien(dsPhieu.reduce((s, p) => s + Number(p.chuaTra), 0));
        dongBo(true);
    }
    // Đồng bộ ô chọn, ô Số trả từng dòng, dòng tổng và (khi cần) ô Số trả tổng.
    function dongBo(capNhatTong) {
        [...thanPhieu.querySelectorAll('tr[data-i]')].forEach(tr => {
            const p = dsPhieu[Number(tr.dataset.i)];
            tr.querySelector('[data-tn-chon]').checked = p.soTra > 0;
            const o = tr.querySelector('[data-tn-tra-dong]');
            if (document.activeElement !== o) o.value = tien(p.soTra);
            tr.classList.toggle('dang-chon', p.soTra > 0);
        });
        const tong = dsPhieu.reduce((s, p) => s + p.soTra, 0);
        $('[data-tn-tong-tra]', form).textContent = tien(tong);
        const tatCa = $('[data-tn-chon-het]', form);
        tatCa.checked = dsPhieu.length > 0 && dsPhieu.every(p => p.soTra > 0);
        tatCa.indeterminate = !tatCa.checked && dsPhieu.some(p => p.soTra > 0);
        if (capNhatTong && document.activeElement !== oSoTra) { oSoTra.value = tien(tong); oSoTra.classList.remove('co-loi'); }
    }
    thanPhieu.addEventListener('change', e => {
        if (!e.target.matches('[data-tn-chon]')) return;
        const p = dsPhieu[Number(e.target.closest('tr').dataset.i)];
        p.soTra = e.target.checked ? Number(p.chuaTra) : 0;
        dongBo(true);
    });
    thanPhieu.addEventListener('input', e => {
        if (!e.target.matches('[data-tn-tra-dong]')) return;
        const p = dsPhieu[Number(e.target.closest('tr').dataset.i)];
        const v = docSo(e.target.value);
        e.target.classList.toggle('co-loi', Number.isNaN(v) || v < 0 || v > Number(p.chuaTra));
        p.soTra = Number.isNaN(v) || v < 0 ? 0 : Math.round(v);
        dongBo(true);
    });
    thanPhieu.addEventListener('focusout', e => { if (e.target.matches('[data-tn-tra-dong]') && !e.target.classList.contains('co-loi')) dongBo(true); });
    $('[data-tn-chon-het]', form).addEventListener('change', e => {
        dsPhieu.forEach(p => { p.soTra = e.target.checked ? Number(p.chuaTra) : 0; });
        thanPhieu.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dongBo(true);
    });
    // Gõ Số trả tổng → chia vào phiếu cũ trước, mỗi phiếu không vượt số chưa trả.
    oSoTra.addEventListener('input', () => {
        const v = docSo(oSoTra.value);
        const tongChua = dsPhieu.reduce((s, p) => s + Number(p.chuaTra), 0);
        oSoTra.classList.toggle('co-loi', Number.isNaN(v) || v < 0 || v > tongChua);
        let con = Number.isNaN(v) || v < 0 ? 0 : Math.round(v);
        thanPhieu.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dsPhieu.forEach(p => { const tra = Math.min(con, Number(p.chuaTra)); p.soTra = tra; con -= tra; });
        dongBo(false);
    });
    oSoTra.addEventListener('focusout', () => { if (!oSoTra.classList.contains('co-loi')) oSoTra.value = tien(dsPhieu.reduce((s, p) => s + p.soTra, 0)); });
    form.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches('input') && e.target !== oMa) e.preventDefault(); });

    function baoLoi(nd, o) { thongBao(nd, 'loi'); if (o) { o.classList.add('co-loi'); o.focus(); } return false; }
    form.addEventListener('submit', async e => {
        e.preventDefault();
        if (!nccId) return baoLoi('Chọn nhà cung cấp.', oMa);
        if (!form.elements.ngay.value || form.elements.ngay.value > homNay()) return baoLoi('Ngày trả tiền không hợp lệ (không được ở tương lai).', form.elements.ngay);
        const tongChua = dsPhieu.reduce((s, p) => s + Number(p.chuaTra), 0);
        const tongGo = docSo(oSoTra.value);
        if (oSoTra.classList.contains('co-loi')) return baoLoi(Number.isNaN(tongGo) || tongGo < 0 ? 'Số trả không hợp lệ.' : `Số trả vượt tổng số chưa trả ${tien(tongChua)}đ.`, oSoTra);
        for (const [i, p] of dsPhieu.entries()) {
            if (p.soTra > Number(p.chuaTra)) return baoLoi(`Số trả phiếu ${p.so} vượt số chưa trả ${tien(p.chuaTra)}đ.`, thanPhieu.rows[i].querySelector('[data-tn-tra-dong]'));
        }
        const phanBo = dsPhieu.filter(p => p.soTra > 0);
        if (!phanBo.length) return baoLoi('Tích phiếu nhập cần trả hoặc nhập Số trả.', oSoTra);
        await moPhieuChi(phanBo);
    });

    // ===================== POPUP PHIẾU CHI TIỀN (TRẢ NỢ) =====================
    const formChi = $('[data-tnc-form]');
    const fc = ten => formChi.elements[ten];
    let traNo = null;
    async function moPhieuChi(phanBo) {
        const n = nccTheoId(nccId), tg = maQuy() === 'TienGui', tong = phanBo.reduce((s, p) => s + p.soTra, 0);
        traNo = { nccId, quy: maQuy(), ngay: form.elements.ngay.value, phanBo: phanBo.map(p => ({ ...p })), tong };
        formChi.reset();
        formChi.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        $('[data-tnc-ten]', formChi).textContent = tg ? 'Ủy nhiệm chi' : 'Phiếu chi tiền';
        $('#tieu-de-hop-chi-tra-no').textContent = tg ? 'Thêm ủy nhiệm chi' : 'Thêm phiếu chi tiền';
        $('[data-tnc-nhan-so]', formChi).textContent = tg ? 'Số ủy nhiệm chi' : 'Số phiếu chi';
        $$('[data-tnc-chi-tg]', formChi).forEach(x => { x.hidden = !tg; });
        $('[data-tnc-ncc-ma]', formChi).value = n.ma; $('[data-tnc-ncc-ten]', formChi).value = n.ten;
        $('[data-tnc-dia-chi]', formChi).value = n.diaChi || '';
        fc('nguoiNhan').value = n.ten;
        fc('lyDo').value = `Trả nợ cho ${n.ten}`;
        $('[data-tnc-ngay]', formChi).value = traNo.ngay;
        fc('nhanVienChiId').innerHTML = dm.nhanVien.filter(x => x.dangLam).map(x => `<option value="${x.id}">${maHoa(x.ma)} · ${maHoa(x.ten)}</option>`).join('');
        fc('nhanVienChiId').value = String(dm.toi);
        const dsTk = dm.taiKhoan.filter(t => t.dangDung);
        fc('theId').innerHTML = (dsTk.length ? '<option value="">-- Chọn tài khoản --</option>' : '<option value="">Chưa có tài khoản ngân hàng (khai báo tại Chức năng nhân viên › Thu ngân)</option>')
            + dsTk.map(t => `<option value="${t.id}">${maHoa(t.ten)}</option>`).join('');
        if (dsTk.length === 1) fc('theId').value = String(dsTk[0].id);
        $('[data-tnc-so-tien]', formChi).textContent = $('[data-tnc-tong]', formChi).textContent = tien(tong);
        $('[data-tnc-chung-tu]', formChi).innerHTML = traNo.phanBo.map(p => `<tr><td>${ngayVn(p.ngay)}</td><td>${maHoa(p.so)}</td>
            <td class="cot-tien">${tien(p.phaiTra)}</td><td class="cot-tien">${tien(p.chuaTra)}</td><td class="cot-tien">${tien(p.soTra)}</td></tr>`).join('');
        dienGiai();
        chonTheChi('chi-tiet');
        try { fc('soChi').value = (await getJson(`/MuaHang/SoMoi?quy=${traNo.quy}`)).soChi; } catch { }
        window.EnkaPopup.dong('hop-tra-no');
        window.EnkaPopup.mo('hop-chi-tra-no');
        delete formChi.dataset.daThayDoi;
        setTimeout(() => fc('nguoiNhan').focus(), 60);
    }
    const dienGiai = () => { $('[data-tnc-dien-giai]', formChi).textContent = fc('lyDo').value.trim(); };
    fc('lyDo').addEventListener('input', dienGiai);
    function chonTheChi(ten) {
        $$('[data-tnc-the]', formChi).forEach(b => b.classList.toggle('dang-chon', b.dataset.tncThe === ten));
        $$('[data-tnc-trang]', formChi).forEach(t => { t.hidden = t.dataset.tncTrang !== ten; });
    }
    $$('[data-tnc-the]', formChi).forEach(b => b.addEventListener('click', () => chonTheChi(b.dataset.tncThe)));
    formChi.addEventListener('input', () => { formChi.dataset.daThayDoi = 'true'; });
    formChi.addEventListener('change', () => { formChi.dataset.daThayDoi = 'true'; });
    formChi.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches('input')) e.preventDefault(); });
    // Quay lại popup Trả nợ (giữ nguyên lựa chọn) để đổi số trả.
    $('[data-tnc-quay-lai]', formChi).addEventListener('click', () => {
        delete formChi.dataset.daThayDoi;
        window.EnkaPopup.dong('hop-chi-tra-no');
        window.EnkaPopup.mo('hop-tra-no');
    });

    function docPhieuChi() {
        formChi.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const tg = traNo.quy === 'TienGui';
        const so = fc('soChi').value.trim().toUpperCase();
        if (!so) return baoLoi(`Số ${tg ? 'ủy nhiệm chi' : 'phiếu chi'} là bắt buộc.`, fc('soChi'));
        if (!/^[A-Z0-9_./-]{1,20}$/.test(so)) return baoLoi('Số phiếu chi chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', fc('soChi'));
        if (!fc('lyDo').value.trim()) return baoLoi('Lý do chi là bắt buộc.', fc('lyDo'));
        if (!fc('nhanVienChiId').value) return baoLoi('Chọn nhân viên chi.', fc('nhanVienChiId'));
        if (tg && !fc('theId').value) return baoLoi('Chọn tài khoản chi (tiền gửi).', fc('theId'));
        return {
            nccId: traNo.nccId, quy: traNo.quy, ngay: traNo.ngay, soChi: so, nguoiNhan: fc('nguoiNhan').value.trim(), lyDo: fc('lyDo').value.trim(),
            nhanVienChiId: Number(fc('nhanVienChiId').value), theId: tg ? Number(fc('theId').value) : null,
            phanBo: traNo.phanBo.map(p => ({ phieuId: p.id, soTien: p.soTra }))
        };
    }
    async function guiPhieuChi(p) {
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify(p));
        fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
        const ph = await fetch('/MuaHang/LuuTraNo', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) { thongBao(kq.thongBao || 'Không lưu được phiếu chi trả nợ.', 'loi'); return; }
        delete formChi.dataset.daThayDoi;
        thongBao(kq.thongBao, 'thanh-cong');
        window.EnkaPopup.dong('hop-chi-tra-no');
        // Q1 đã chốt: tự tải lại danh sách công nợ sau khi cất (vẫn giữ nút Nạp).
        try { Object.assign(dm, await getJson('/MuaHang/DanhMuc')); } catch { }
        await layDs();
    }
    formChi.addEventListener('submit', e => {
        e.preventDefault();
        const daXacNhan = formChi.dataset.daXacNhan === '1';
        delete formChi.dataset.daXacNhan;
        if (!traNo) return;
        const p = docPhieuChi();
        if (!p) return;
        if (daXacNhan) { guiPhieuChi(p); return; }
        const n = nccTheoId(p.nccId), tg = p.quy === 'TienGui';
        window.moXacNhanNghiepVu(`Cất ${tg ? 'ủy nhiệm chi' : 'phiếu chi'} ${p.soChi}: ${tien(traNo.tong)}đ trả nợ ${n.ma} - ${n.ten} cho `
            + traNo.phanBo.map(x => `${x.so} (${tien(x.soTra)}đ)`).join(', ') + '?', () => guiPhieuChi(p));
    });

    layDs();
})();
