/* ===========================================================================
   ENKANOMIYA - QUỸ TIỀN (Tiền mặt / Tiền gửi)
   - Tab Thu, chi tiền: lưới chứng từ (lọc theo cột, phân trang), chọn dòng → khung Chi tiết; Thêm ▾ Phiếu thu / Phiếu chi,
     Nhân bản, Xem, Sửa, Xóa (phiếu do Thu ngân lập từ tiền cọc chỉ Xem), Xuất khẩu.
   - Tab Sổ chi tiết: số dư đầu kỳ, từng khoản thu / chi, tồn lũy kế, cộng phát sinh, số dư cuối kỳ.
   Mọi thao tác lưu / xóa đều qua popup xác nhận; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-qt]');
    if (!goc) return;
    const dl = JSON.parse(document.getElementById('du-lieu-quy-tien').textContent);
    const maQuy = goc.dataset.qtQuy, tab = goc.dataset.qtTab;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = n => vn.format(Math.round(Number(n) || 0));
    const docSo = s => Number(String(s ?? '').replace(/\D/g, '')) || 0;
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngayGio = s => { const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()} ${hai(d.getHours())}:${hai(d.getMinutes())}`; };
    const ngayIso = s => { const d = new Date(s); return `${d.getFullYear()}-${hai(d.getMonth() + 1)}-${hai(d.getDate())}`; };
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const tk = window.EnkaTimKiem;

    // ===================== LỌC KỲ =====================
    const oKy = $('[data-qt-ky]'), oTu = $('[data-qt-tu]'), oDen = $('[data-qt-den]'), oThe = $('[data-qt-the]');
    function apKy() { const k = window.EnkaKy.tinh(oKy.value); if (k) { oTu.value = window.EnkaKy.iso(k[0]); oDen.value = window.EnkaKy.iso(k[1]); } }
    const ts = new URLSearchParams(location.search);
    if (ts.get('ky')) oKy.value = ts.get('ky');
    if (oKy.value === 'Khac' && ts.get('tuNgay')) { oTu.value = ts.get('tuNgay'); oDen.value = ts.get('denNgay') || ts.get('tuNgay'); } else apKy();
    if (oThe && ts.has('the')) oThe.value = ts.get('the');
    oKy.addEventListener('change', () => { apKy(); lay(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));
    oThe?.addEventListener('change', () => lay());
    const dieuKien = () => new URLSearchParams({ quy: maQuy, tuNgay: oTu.value, denNgay: oDen.value, ...(oThe ? { the: oThe.value } : {}) });
    function kiemTraNgay() {
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return false; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); return false; }
        return true;
    }
    const lay = () => (tab === 'thu-chi' ? layPhieu() : laySo());
    $('[data-qt-lay]').addEventListener('click', () => lay());
    $('[data-qt-nap]')?.addEventListener('click', () => lay());
    $('[data-qt-xuat]').addEventListener('click', () => { if (kiemTraNgay()) location.href = `/QuyTien/XuatExcel?${dieuKien()}&tab=${tab}`; });
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }
    function ghiDiaChi() {
        history.replaceState(null, '', `${location.pathname}?${dieuKien()}&ky=${encodeURIComponent(oKy.value)}${tab === 'so-chi-tiet' ? '&tab=so-chi-tiet' : ''}`);
    }

    // ===================== SỔ CHI TIẾT =====================
    async function laySo() {
        if (!kiemTraNgay()) return;
        ghiDiaChi();
        const than = $('[data-qt-so]'), trong = $('[data-qt-trong]');
        than.innerHTML = ''; trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...';
        try {
            const s = await getJson(`/QuyTien/SoChiTiet?${dieuKien()}`);
            const coTk = dl.laTienGui, soCot = coTk ? 5 : 4;
            const dongTong = (nhan, thu, chi, ton) => `<tr class="qt-dong-tong"><td colspan="${soCot}">${nhan}</td><td class="cot-tien">${thu}</td><td class="cot-tien">${chi}</td><td class="cot-tien">${ton}</td></tr>`;
            than.innerHTML = dongTong('Số dư đầu kỳ', '', '', tien(s.dauKy))
                + s.dong.map(x => `<tr><td class="cot-ngay">${ngayGio(x.ngay)}</td><td class="cot-so-ct">${maHoa(x.soChungTu)}</td><td>${maHoa(x.dienGiai)}</td><td>${maHoa(x.doiTuong)}</td>
                    ${coTk ? `<td>${maHoa(x.taiKhoan)}</td>` : ''}<td class="cot-tien">${x.thu ? tien(x.thu) : ''}</td><td class="cot-tien">${x.chi ? tien(x.chi) : ''}</td>
                    <td class="cot-tien${x.ton < 0 ? ' qt-am' : ''}">${tien(x.ton)}</td></tr>`).join('')
                + dongTong('Cộng phát sinh', tien(s.tongThu), tien(s.tongChi), '') + dongTong('Số dư cuối kỳ', '', '', tien(s.cuoiKy));
            trong.hidden = s.dong.length > 0;
            trong.textContent = 'Không có phát sinh trong kỳ.';
            $('[data-qt-chan-so]').innerHTML = `<span>${s.dong.length} dòng phát sinh</span><span>Đầu kỳ <b>${tien(s.dauKy)}</b></span><span>Thu <b>${tien(s.tongThu)}</b></span><span>Chi <b>${tien(s.tongChi)}</b></span><span>Cuối kỳ <b>${tien(s.cuoiKy)}</b></span>`;
        } catch (loi) { trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }
    if (tab === 'so-chi-tiet') { laySo(); return; }

    // ===================== THU, CHI TIỀN =====================
    const than = $('[data-qt-than]'), trong = $('[data-qt-trong]');
    let dsDong = [], dongChon = null;
    const oLoc = $$('[data-qt-loc-cot]'), oPt = $('[data-qt-loc-pt]');
    let dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-qt-phan-trang]'), { layDong: () => dongKhop, donVi: 'chứng từ', khiNap: () => layPhieu() });

    async function layPhieu(chonKhoa) {
        if (!kiemTraNgay()) return;
        ghiDiaChi();
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            const kq = await getJson(`/QuyTien/DuLieu?${dieuKien()}`);
            dsDong = kq.dong;
            veBang(chonKhoa);
        } catch (loi) { dsDong = []; veBang(); trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }

    function khop(r) {
        return oLoc.every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.qtLocCot;
            if (cot === 'ngay') return ngayIso(r.ngay) === v;
            if (cot === 'loai') return r.loai === v;
            if (cot === 'soTien') {
                const so = docSo(v), gt = Number(r.soTien);
                return oPt.value === 'le' ? gt <= so : oPt.value === 'ge' ? gt >= so : gt === so;
            }
            const chu = String(r[cot] ?? '');
            return tk ? tk.khopTuKhoa(chu, v) : chu.toLowerCase().includes(v.toLowerCase());
        });
    }

    function veBang(chonKhoa) {
        const coTk = dl.laTienGui;
        than.innerHTML = dsDong.map(r => `<tr data-khoa="${r.khoa}" tabindex="0" class="${r.tuDong ? 'qt-tu-dong' : ''}">
            <td class="cot-ngay">${ngayGio(r.ngay)}</td><td class="cot-so-ct">${maHoa(r.soChungTu)}</td><td>${maHoa(r.loaiChungTu)}</td>
            <td class="cot-tien ${r.loai === 'Chi' ? 'qt-chi' : ''}">${r.loai === 'Chi' ? '-' : ''}${tien(r.soTien)}</td><td>${maHoa(r.doiTuong)}</td>
            <td class="cot-ly-do enka-o-gon">${maHoa(r.lyDo)}</td><td>${maHoa(r.nguoiLap)}</td>${coTk ? `<td>${maHoa(r.taiKhoan)}</td>` : ''}</tr>`).join('');
        const tatCa = [...than.rows];
        dongKhop = tatCa.filter(tr => khop(dsDong.find(r => r.khoa === tr.dataset.khoa)));
        tatCa.forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        trong.hidden = dongKhop.length > 0;
        trong.textContent = dsDong.length ? 'Không có chứng từ phù hợp bộ lọc.' : 'Không có chứng từ trong kỳ đã chọn.';
        phanTrang.veLaiTuDau();
        const tr = chonKhoa ? than.querySelector(`tr[data-khoa="${CSS.escape(chonKhoa)}"]`) : null;
        if (tr && dongKhop.includes(tr)) { phanTrang.denDong(tr); chon(tr); tr.scrollIntoView({ block: 'nearest' }); } else chon(null);
    }
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' || o.type === 'date' ? 'change' : 'input', () => veBang(dongChon?.khoa)));
    oPt.addEventListener('change', () => veBang(dongChon?.khoa));

    const nut = s => $(`[data-qt-${s}]`);
    function chon(tr) {
        $$('tr.enka-dong-duoc-chon', than).forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr ? dsDong.find(r => r.khoa === tr.dataset.khoa) : null;
        tr?.classList.add('enka-dong-duoc-chon');
        const thuCong = dongChon && !dongChon.tuDong;
        nut('xem').disabled = !dongChon;
        nut('sua').disabled = nut('xoa').disabled = nut('nhan-ban').disabled = !thuCong;
        // Phiếu chi trả nợ NCC: không nhân bản (trả nợ lập ở Mua hàng › Trả nợ).
        if (dongChon?.loaiPhieu === LOAI_TRA_NO) nut('nhan-ban').disabled = true;
        const ct = $('[data-qt-chi-tiet]');
        if (!dongChon) { ct.innerHTML = '<tr><td colspan="3" class="qt-trong-nho">Chọn một chứng từ để xem chi tiết.</td></tr>'; $('[data-qt-chi-tiet-tong]').textContent = ''; return; }
        ct.innerHTML = dongChon.chiTiet.map(c => `<tr><td>${maHoa(c.dienGiai)}</td><td class="cot-tien">${tien(c.soTien)}</td><td>${maHoa(c.mucThuChi)}</td></tr>`).join('');
        $('[data-qt-chi-tiet-tong]').textContent = tien(dongChon.chiTiet.reduce((s, c) => s + Number(c.soTien), 0));
    }
    than.addEventListener('click', e => { const tr = e.target.closest('tr[data-khoa]'); if (tr) chon(tr); });
    than.addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-khoa]'); if (tr) { chon(tr); moPhieu(dongChon, dongChon.tuDong ? 'xem' : 'sua'); } });
    than.addEventListener('keydown', e => { const tr = e.target.closest('tr[data-khoa]'); if (tr && e.key === 'Enter') { chon(tr); moPhieu(dongChon, 'xem'); } });

    // ===================== POPUP PHIẾU (kiểu CUKCUK) =====================
    const form = $('[data-qt-form]');
    const thanDong = $('[data-qtp-dong]', form);
    const khungDiaChi = $('[data-dia-chi]', form);
    const oNvDt = form.elements.doiTuongNhanVienId, oNvTh = form.elements.nhanVienThucHienId;
    let cheDo = 'them', loaiPhieu = 'Thu', idPhieu = 0, phieuDangMo = null, dongDangChon = null;
    $('#qtp-tai-khoan').innerHTML = (dl.taiKhoan.length ? '<option value="">-- Chọn tài khoản --</option>' : '<option value="">Chưa có tài khoản ngân hàng (khai báo tại Chức năng nhân viên › Thu ngân)</option>')
        + dl.taiKhoan.map(t => `<option value="${t.id}">${maHoa(t.ten)}</option>`).join('');
    $$('[data-qtp-dong-tk]', form).forEach(x => { x.hidden = !dl.laTienGui; });
    const nvTheoId = id => dl.nhanVien.find(n => n.id === Number(id));
    const mucTheoId = id => dl.muc.find(m => m.id === Number(id));

    // Ô chọn nhân viên: chỉ nhân viên đang làm việc, cộng người đang được chọn sẵn trên phiếu cũ (đã nghỉ vẫn hiện đúng).
    function veNhanVien(o, giu, trongDau) {
        const ds = dl.nhanVien.filter(n => n.dangLam || n.id === Number(giu));
        o.innerHTML = (trongDau ? '<option value="">-- Chọn nhân viên --</option>' : '') + ds.map(n => `<option value="${n.id}">${maHoa(n.ma)} · ${maHoa(n.ten)}${n.dangLam ? '' : ' (ngừng làm việc)'}</option>`).join('');
        o.value = giu ? String(giu) : '';
    }
    // Mục thu/chi theo danh mục: đúng loại phiếu, đang dùng (cộng mục đang chọn sẵn).
    function luaChonMuc(giu) {
        return dl.muc.filter(m => m.loai === loaiPhieu && (m.dangDung || m.id === Number(giu)))
            .map(m => `<option value="${m.id}" ${m.id === Number(giu) ? 'selected' : ''}>${maHoa(m.ma)} — ${maHoa(m.ten)}${m.dangDung ? '' : ' (ngừng dùng)'}</option>`).join('');
    }
    const mucMacDinh = () => dl.muc.find(m => m.ma === (loaiPhieu === 'Thu' ? 'TK' : 'CK'))?.id;

    function themDong(d = {}) {
        const tr = document.createElement('tr');
        const giuMuc = d.mucId ?? mucMacDinh();
        tr.innerHTML = `<td class="cot-stt"></td><td><input name="dienGiai" maxlength="250" value="${maHoa(d.dienGiai || '')}" autocomplete="off" /></td>
            <td class="cot-tien"><input name="soTien" inputmode="numeric" value="${d.soTien ? tien(d.soTien) : ''}" autocomplete="off" /></td>
            <td class="cot-muc"><select name="mucThuChiId">${luaChonMuc(giuMuc)}</select></td>
            <td class="cot-x"><button type="button" data-qtp-xoa-dong aria-label="Xóa dòng">×</button></td>`;
        thanDong.appendChild(tr);
        capNhatDong();
        return tr;
    }
    function capNhatDong() {
        [...thanDong.rows].forEach((tr, i) => { tr.cells[0].textContent = i + 1; });
        $('[data-qtp-tong]', form).textContent = tien([...thanDong.rows].reduce((s, tr) => s + docSo(tr.querySelector('[name=soTien]').value), 0));
        $('[data-qtp-xoa-dong-chon]', form).disabled = cheDo === 'xem' || !dongDangChon || !thanDong.contains(dongDangChon);
    }
    function xoaDong(tr) {
        tr.remove();
        if (dongDangChon === tr) dongDangChon = null;
        if (!thanDong.rows.length) themDong();
        capNhatDong(); form.dataset.daThayDoi = 'true';
    }
    thanDong.addEventListener('input', e => {
        if (e.target.name === 'soTien') { const v = docSo(e.target.value); e.target.value = v ? tien(v) : ''; }
        capNhatDong();
    });
    thanDong.addEventListener('focusin', e => {
        const tr = e.target.closest('tr');
        $$('tr.dang-chon', thanDong).forEach(x => x.classList.remove('dang-chon'));
        dongDangChon = tr; tr?.classList.add('dang-chon'); capNhatDong();
    });
    thanDong.addEventListener('click', e => {
        if (!e.target.closest('[data-qtp-xoa-dong]') || cheDo === 'xem') return;
        xoaDong(e.target.closest('tr'));
    });
    $('[data-qtp-them-dong]', form).addEventListener('click', () => {
        // Dòng mới lấy lý do làm diễn giải gợi ý khi chưa có dòng nào có diễn giải.
        const tr = themDong();
        tr.querySelector('input').focus();
    });
    $('[data-qtp-xoa-dong-chon]', form).addEventListener('click', () => { if (dongDangChon && cheDo !== 'xem') xoaDong(dongDangChon); });

    // Lý do → tự ghi vào Diễn giải dòng đầu khi ô đó còn trống hoặc vẫn đang giống lý do cũ.
    let lyDoCu = '';
    form.elements.lyDo.addEventListener('focus', () => { lyDoCu = form.elements.lyDo.value.trim(); });
    form.elements.lyDo.addEventListener('input', () => {
        const o = thanDong.rows[0]?.querySelector('[name=dienGiai]');
        const moi = form.elements.lyDo.value.trim();
        if (o && (!o.value.trim() || o.value.trim() === lyDoCu)) o.value = moi;
        lyDoCu = moi;
    });

    // Đối tượng (nhân viên) → tên + địa chỉ từ hồ sơ (chỉ khi đổi đối tượng; vẫn sửa được trên phiếu).
    oNvDt.addEventListener('change', () => {
        const n = nvTheoId(oNvDt.value);
        $('[data-qtp-ten-doi-tuong]', form).value = n?.ten || '';
        if (n) window.EnkaDiaChi?.dat(khungDiaChi, { maTinh: n.maTinh, maXa: n.maXa, tenXa: n.tenXa, duongPho: n.duongPho });
    });
    oNvTh.addEventListener('change', () => { $('[data-qtp-ten-nv]', form).value = nvTheoId(oNvTh.value)?.ten || ''; });
    form.addEventListener('input', () => { if (cheDo !== 'xem') form.dataset.daThayDoi = 'true'; });

    const homNay = () => { const x = new Date(); return `${x.getFullYear()}-${hai(x.getMonth() + 1)}-${hai(x.getDate())}`; };
    const LOAI_TRA_NO = 'Trả nợ NCC';
    const tenPhieu = l => dl.laTienGui ? (l === 'Thu' ? 'Thu tiền gửi' : 'Chi tiền gửi') : (l === 'Thu' ? 'Phiếu thu' : 'Phiếu chi');

    async function moPhieu(r, che, loai) {
        cheDo = che; loaiPhieu = r?.loai || loai || 'Thu'; phieuDangMo = r || null; dongDangChon = null;
        idPhieu = che === 'sua' && r && !r.tuDong ? Number(r.khoa.slice(1)) : 0;
        const laChi = loaiPhieu === 'Chi', tuDong = !!r?.tuDong;
        // Phiếu chi trả nợ NCC: đối tượng là người nhận (tự do), chỉ sửa thông tin chung, không sửa số tiền / mục chi / tài khoản.
        const traNo = r?.loaiPhieu === LOAI_TRA_NO && che !== 'nhan-ban';
        form.reset(); delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        // Nhãn theo loại phiếu (Chi / Thu).
        $('[data-qtp-ten]', form).textContent = tenPhieu(loaiPhieu);
        $('[data-qtp-nhan-ly-do]', form).textContent = laChi ? 'Lý do chi' : 'Lý do thu';
        $('[data-qtp-nhan-nv]', form).textContent = laChi ? 'Nhân viên chi' : 'Nhân viên thu';
        $('[data-qtp-nhan-so]', form).textContent = laChi ? 'Số phiếu chi' : 'Số phiếu thu';
        $('[data-qtp-nhan-ngay]', form).textContent = laChi ? 'Ngày chi tiền' : 'Ngày thu tiền';
        $('[data-qtp-nhan-muc]', form).textContent = laChi ? 'Mục chi' : 'Mục thu';
        $$('[data-chi-chi]', form).forEach(o => { o.hidden = !laChi; });
        $$('[data-chi-thu]', form).forEach(o => { o.hidden = laChi; });
        // Phiếu chi: đối tượng là nhân viên (bắt buộc). Phiếu thu và chứng từ tự sinh: đối tượng nhập tự do.
        const dtNv = laChi && !tuDong && !traNo;
        $('[data-qtp-dt-nv]', form).hidden = !dtNv;
        $('[data-qtp-dt-tu-do]', form).hidden = dtNv;
        $('[data-qtp-bb-doi-tuong]', form).hidden = !dtNv;
        form.querySelector('[data-goi-y-chi]').hidden = !dtNv;
        veNhanVien(oNvDt, r?.doiTuongNhanVienId, true);
        // Nhân viên chi/thu: mặc định người đang đăng nhập; chỉ Quản lý được đổi.
        const giuTh = che === 'sua' || che === 'xem' ? (r?.nhanVienThucHienId ?? dl.toi) : dl.toi;
        veNhanVien(oNvTh, giuTh, false);
        thanDong.innerHTML = '';
        const tieuDe = che === 'xem' ? `${tenPhieu(loaiPhieu)} ${r.soChungTu}` : che === 'sua' ? `Sửa ${tenPhieu(loaiPhieu).toLowerCase()} ${r.soChungTu}` : `Thêm ${tenPhieu(loaiPhieu).toLowerCase()}`;
        $('#tieu-de-hop-phieu-quy').textContent = tieuDe;
        // Loại phiếu của chứng từ tự sinh (VD Mua hàng) không có trong danh sách chọn: thêm tạm để hiển thị đúng.
        const oLoaiPhieu = form.elements.loaiPhieu;
        $$('option[data-tam]', oLoaiPhieu).forEach(x => x.remove());
        if (r?.loaiPhieu && ![...oLoaiPhieu.options].some(x => x.value === r.loaiPhieu)) { const op = new Option(r.loaiPhieu, r.loaiPhieu); op.dataset.tam = ''; oLoaiPhieu.add(op); }
        oLoaiPhieu.value = r?.loaiPhieu || 'Khác';
        if (r) {
            form.elements.soChungTu.value = che === 'nhan-ban' ? '' : r.soChungTu;
            form.elements.ngay.value = che === 'nhan-ban' ? homNay() : ngayIso(r.ngay);
            form.elements.doiTuong.value = r.doiTuong;
            form.elements.lyDo.value = r.lyDo;
            form.elements.theNganHangId.value = r.theId ?? '';
            r.chiTiet.forEach(c => themDong({ ...c, mucId: c.mucId ?? dl.muc.find(m => m.loai === loaiPhieu && m.ten === c.mucThuChi)?.id }));
        } else {
            form.elements.ngay.value = homNay();
            themDong();
        }
        $('[data-qtp-ten-doi-tuong]', form).value = nvTheoId(oNvDt.value)?.ten || '';
        $('[data-qtp-ten-nv]', form).value = nvTheoId(oNvTh.value)?.ten || '';
        form.elements.ngay.max = homNay();
        window.EnkaPopup.mo('hop-phieu-quy');
        await window.EnkaDiaChi?.dat(khungDiaChi, r ? { maTinh: r.maTinh, maXa: r.maXa, tenXa: r.tenXa, duongPho: r.duongPho } : {});
        if (che === 'them' || che === 'nhan-ban') {
            try { form.elements.soChungTu.value = (await getJson(`/QuyTien/SoMoi?quy=${maQuy}&loai=${loaiPhieu}`)).so; } catch { }
        }
        const xem = che === 'xem';
        form.querySelectorAll('input, select').forEach(o => { o.disabled = xem; });
        $$('[data-qtp-ten-doi-tuong], [data-qtp-ten-nv]', form).forEach(o => { o.disabled = false; });
        oNvTh.disabled = xem || !dl.laQuanLy;
        const oXa = khungDiaChi.querySelector('[data-dc-xa-chu]');
        if (!xem) oXa.disabled = !khungDiaChi.querySelector('[data-dc-tinh]').value;
        $('[data-qtp-them-dong]', form).hidden = $('[data-qtp-xoa-dong-chon]', form).hidden = xem;
        $$('[data-qtp-xoa-dong]', form).forEach(b => { b.hidden = xem; });
        $('[data-qtp-cat]', form).hidden = $('[data-qtp-cat-them]', form).hidden = xem;
        if (traNo) {
            thanDong.querySelectorAll('input, select').forEach(o => { o.disabled = true; });
            $('[data-qtp-them-dong]', form).hidden = $('[data-qtp-xoa-dong-chon]', form).hidden = true;
            $$('[data-qtp-xoa-dong]', form).forEach(b => { b.hidden = true; });
            $('[data-qtp-cat-them]', form).hidden = true;
            form.elements.loaiPhieu.disabled = form.elements.theNganHangId.disabled = true;
        }
        $('[data-qtp-sua]', form).hidden = !(xem && r && !r.tuDong);
        $('[data-qtp-chu-dong]', form).textContent = xem ? 'Đóng' : 'Hủy bỏ';
        const nguoiLap = $('[data-qtp-nguoi-lap]', form);
        nguoiLap.hidden = !(r && (che === 'xem' || che === 'sua') && r.nguoiLap);
        nguoiLap.textContent = r?.nguoiLap ? `Người lập: ${r.nguoiLap}` : '';
        const chuY = $('[data-qtp-chu-y]', form);
        chuY.hidden = !tuDong && !traNo;
        chuY.textContent = traNo
            ? `Phiếu chi trả nợ NCC${r.traNoCho ? ` cho ${r.traNoCho}` : ''}${r.diaChiTuDo ? `; địa chỉ: ${r.diaChiTuDo}` : ''}. Chỉ sửa được thông tin chung; muốn đổi số tiền hãy xóa phiếu rồi trả nợ lại ở Mua hàng › Trả nợ.`
            : !tuDong ? '' : r?.loaiPhieu === 'Mua hàng'
            ? 'Phiếu chi sinh từ phiếu nhập hàng (thanh toán ngay) nên chỉ xem được ở đây. Sửa / xóa tại Mua hàng › Nhập hàng.'
            : 'Chứng từ do Thu ngân lập khi thu / hoàn tiền đặt cọc nên chỉ xem được ở đây.';
        capNhatDong();
        if (!xem) setTimeout(() => (dtNv && !oNvDt.value ? oNvDt : form.elements.lyDo).focus(), 60);
    }
    $('[data-qtp-sua]', form).addEventListener('click', () => { if (dongChon) moPhieu(dongChon, 'sua'); });

    // Menu Thêm ▾
    const menuThem = $('[data-qt-menu-them]');
    $$('[data-qt-them]').forEach(b => b.addEventListener('click', () => { menuThem.open = false; moPhieu(null, 'them', b.dataset.qtThem); }));
    document.addEventListener('click', e => { if (menuThem.open && !e.target.closest('[data-qt-menu-them]')) menuThem.open = false; });
    nut('xem').addEventListener('click', () => dongChon && moPhieu(dongChon, 'xem'));
    nut('sua').addEventListener('click', () => dongChon && !dongChon.tuDong && moPhieu(dongChon, 'sua'));
    nut('nhan-ban').addEventListener('click', () => dongChon && !dongChon.tuDong && moPhieu(dongChon, 'nhan-ban'));
    nut('xoa').addEventListener('click', () => {
        if (!dongChon || dongChon.tuDong) return;
        const r = dongChon;
        const canhBaoTraNo = r.loaiPhieu === LOAI_TRA_NO && r.traNoCho ? ` Nợ nhà cung cấp của ${r.traNoCho} sẽ được cộng lại.` : '';
        window.moXacNhanNghiepVu(`Xóa ${tenPhieu(r.loai).toLowerCase()} ${r.soChungTu} (${tien(r.soTien)}đ)?${canhBaoTraNo}`, async () => {
            const fd = new FormData();
            fd.append('id', r.khoa.slice(1));
            fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
            const ph = await fetch('/QuyTien/Xoa', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) { thongBao(kq.thongBao || 'Không xóa được phiếu.', 'loi'); return; }
            thongBao(kq.thongBao, 'thanh-cong');
            layPhieu();
        });
    });

    function baoLoi(nd, o) { thongBao(nd, 'loi'); if (o) { o.classList.add('co-loi'); o.focus(); } return null; }
    function docPhieu() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const laChi = loaiPhieu === 'Chi';
        const so = form.elements.soChungTu.value.trim().toUpperCase();
        if (!so) return baoLoi(`Số phiếu ${laChi ? 'chi' : 'thu'} là bắt buộc.`, form.elements.soChungTu);
        if (!/^[A-Z0-9_./-]{1,20}$/.test(so)) return baoLoi('Số chứng từ chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', form.elements.soChungTu);
        if (!form.elements.ngay.value) return baoLoi(`Ngày ${laChi ? 'chi' : 'thu'} tiền là bắt buộc.`, form.elements.ngay);
        if (form.elements.ngay.value > homNay()) return baoLoi(`Ngày ${laChi ? 'chi' : 'thu'} tiền không được ở tương lai.`, form.elements.ngay);
        const dtNv = !$('[data-qtp-dt-nv]', form).hidden;
        if (dtNv && !oNvDt.value) return baoLoi('Phiếu chi cần chọn Đối tượng (nhân viên nhận tiền).', oNvDt);
        const loiDc = window.EnkaDiaChi?.kiemTra(khungDiaChi, false);
        if (loiDc) return baoLoi(loiDc, khungDiaChi.querySelector('.co-loi'));
        if (!form.elements.lyDo.value.trim()) return baoLoi(`Lý do ${laChi ? 'chi' : 'thu'} là bắt buộc.`, form.elements.lyDo);
        if (!oNvTh.value) return baoLoi(`Hãy chọn nhân viên ${laChi ? 'chi' : 'thu'}.`, oNvTh);
        if (dl.laTienGui && !form.elements.theNganHangId.value) return baoLoi('Hãy chọn tài khoản ngân hàng.', form.elements.theNganHangId);
        const dong = [];
        for (const [i, tr] of [...thanDong.rows].entries()) {
            const dg = tr.querySelector('[name=dienGiai]'), st = tr.querySelector('[name=soTien]'), muc = tr.querySelector('[name=mucThuChiId]');
            if (!dg.value.trim() && !docSo(st.value)) continue;
            if (!dg.value.trim()) return baoLoi(`Dòng ${i + 1}: diễn giải là bắt buộc.`, dg);
            if (docSo(st.value) <= 0) return baoLoi(`Dòng ${i + 1}: số tiền phải lớn hơn 0.`, st);
            if (!muc.value) return baoLoi(`Dòng ${i + 1}: chọn mục ${laChi ? 'chi' : 'thu'}.`, muc);
            dong.push({ dienGiai: dg.value.trim(), soTien: docSo(st.value), mucThuChiId: Number(muc.value) });
        }
        if (!dong.length) return baoLoi('Phiếu cần ít nhất một dòng chi tiết.', thanDong.querySelector('[name=dienGiai]'));
        const dc = window.EnkaDiaChi?.giaTri(khungDiaChi) || {};
        return {
            id: idPhieu, quy: maQuy, loai: loaiPhieu, loaiPhieu: form.elements.loaiPhieu.value, ngay: form.elements.ngay.value, soChungTu: so,
            doiTuongNhanVienId: dtNv ? Number(oNvDt.value) : null, doiTuong: dtNv ? '' : form.elements.doiTuong.value.trim(),
            diaChiMaTinh: dc.maTinh, diaChiMaXa: dc.maXa, diaChiDuongPho: dc.duongPho,
            lyDo: form.elements.lyDo.value.trim(), nhanVienThucHienId: Number(oNvTh.value),
            theNganHangId: dl.laTienGui ? Number(form.elements.theNganHangId.value) : null, dong
        };
    }
    form.addEventListener('submit', e => {
        e.preventDefault();
        if (cheDo === 'xem') return;
        const p = docPhieu();
        if (!p) return;
        const vaThem = e.submitter?.value === 'true';
        const tong = p.dong.reduce((s, d) => s + d.soTien, 0);
        const nguoi = nvTheoId(p.nhanVienThucHienId)?.ten || '';
        const dt = p.doiTuongNhanVienId ? nvTheoId(p.doiTuongNhanVienId)?.ten : p.doiTuong;
        window.moXacNhanNghiepVu(`${idPhieu ? 'Lưu thay đổi' : 'Thêm'} ${tenPhieu(loaiPhieu).toLowerCase()} ${p.soChungTu}: ${tien(tong)}đ`
            + `${dt ? `, đối tượng ${dt}` : ''}, nhân viên ${loaiPhieu === 'Chi' ? 'chi' : 'thu'} ${nguoi}${vaThem ? ' rồi thêm phiếu tiếp theo' : ''}?`, async () => {
            const fd = new FormData();
            fd.append('duLieu', JSON.stringify(p));
            fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
            const ph = await fetch('/QuyTien/Luu', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) { thongBao(kq.thongBao || 'Không lưu được phiếu.', 'loi'); return; }
            delete form.dataset.daThayDoi;
            thongBao(kq.thongBao, 'thanh-cong');
            window.EnkaPopup.dong('hop-phieu-quy');
            await layPhieu(kq.khoa);
            if (vaThem) moPhieu(null, 'them', loaiPhieu);
        });
    });

    layPhieu();
})();
