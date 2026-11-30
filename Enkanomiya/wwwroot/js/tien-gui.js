/* ===========================================================================
   ENKANOMIYA - QUỸ TIỀN › TIỀN GỬI › ĐỐI CHIẾU
   - Lọc: Kỳ (tự tính Từ/Đến ngày), Loại thẻ / Tài khoản, Trạng thái; lọc thêm theo cột trên lưới.
   - Ô "Đối chiếu" thể hiện trạng thái mong muốn: tick dòng chưa đối chiếu = sẽ xác nhận;
     bỏ tick dòng đã đối chiếu = sẽ bỏ đối chiếu (chỉ Quản lý). Bấm Xác nhận để lưu, có popup xác nhận.
   - Bấm số chứng từ màu xanh: hóa đơn chi tiết / phiếu thu cọc (util/chung-tu).
   ======================================================================== */
(() => {
    'use strict';

    const trang = document.querySelector('.tg');
    if (!trang) return;
    const laQuanLy = trang.dataset.tgQuanLy === 'true';
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    const tk = window.EnkaTimKiem;
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngayGio = s => { if (!s) return ''; const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()} ${hai(d.getHours())}:${hai(d.getMinutes())}`; };
    const isoNgay = d => `${d.getFullYear()}-${hai(d.getMonth() + 1)}-${hai(d.getDate())}`;
    const $ = s => document.querySelector(s);

    const oKy = $('[data-tg-ky]'), oTu = $('[data-tg-tu]'), oDen = $('[data-tg-den]');
    const oThe = $('[data-tg-the]'), oTrangThai = $('[data-tg-trang-thai]');
    const than = $('[data-tg-than]'), trong = $('[data-tg-trong]');
    const oChonTatCa = $('[data-tg-chon-tat-ca]');
    const nutXacNhan = $('[data-tg-xac-nhan]');
    const oLocCot = [...document.querySelectorAll('[data-tg-loc-cot]')];
    let dsDong = [];
    // id -> trạng thái mong muốn (true = đã đối chiếu) khi khác dữ liệu gốc.
    const thayDoi = new Map();

    // ===================== KỲ =====================
    function tinhKy(ky) {
        const nay = new Date(); nay.setHours(0, 0, 0, 0);
        const d = (y, m, n) => new Date(y, m, n);
        const y = nay.getFullYear(), m = nay.getMonth();
        const thu = (nay.getDay() + 6) % 7; // Thứ hai = 0
        const dauTuan = d(y, m, nay.getDate() - thu);
        const quy = Math.floor(m / 3);
        switch (ky) {
            case 'HomNay': return [nay, nay];
            case 'HomQua': { const h = d(y, m, nay.getDate() - 1); return [h, h]; }
            case 'TuanNay': return [dauTuan, d(dauTuan.getFullYear(), dauTuan.getMonth(), dauTuan.getDate() + 6)];
            case 'TuanTruoc': { const t = d(dauTuan.getFullYear(), dauTuan.getMonth(), dauTuan.getDate() - 7); return [t, d(t.getFullYear(), t.getMonth(), t.getDate() + 6)]; }
            case 'ThangNay': return [d(y, m, 1), d(y, m + 1, 0)];
            case 'ThangTruoc': return [d(y, m - 1, 1), d(y, m, 0)];
            case 'QuyNay': return [d(y, quy * 3, 1), d(y, quy * 3 + 3, 0)];
            case 'QuyTruoc': return [d(y, quy * 3 - 3, 1), d(y, quy * 3, 0)];
            case 'SauThangTruoc': return [d(y, m - 6, 1), d(y, m, 0)];
            case 'NamNay': return [d(y, 0, 1), d(y, 11, 31)];
            case 'NamTruoc': return [d(y - 1, 0, 1), d(y - 1, 11, 31)];
            default: return null;
        }
    }
    function apKy() {
        const k = tinhKy(oKy.value);
        if (!k) return;
        oTu.value = isoNgay(k[0]);
        oDen.value = isoNgay(k[1]);
    }
    oKy.addEventListener('change', () => { apKy(); layDuLieu(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));
    [oThe, oTrangThai].forEach(o => o.addEventListener('change', () => layDuLieu()));

    // Giữ bộ lọc trên địa chỉ trang để Nạp lại / quay lại vẫn đúng.
    const thamSo = new URLSearchParams(location.search);
    if (thamSo.get('ky')) oKy.value = thamSo.get('ky');
    if (oKy.value === 'Khac' && thamSo.get('tuNgay')) { oTu.value = thamSo.get('tuNgay'); oDen.value = thamSo.get('denNgay') || thamSo.get('tuNgay'); }
    else apKy();
    if (thamSo.has('the')) oThe.value = thamSo.get('the');
    if (thamSo.get('trangThai')) oTrangThai.value = thamSo.get('trangThai');

    function dieuKien() {
        return new URLSearchParams({ tuNgay: oTu.value, denNgay: oDen.value, the: oThe.value, trangThai: oTrangThai.value });
    }

    // ===================== LẤY DỮ LIỆU =====================
    let lanTai = 0;
    async function layDuLieu(boQuaHoi) {
        if (!boQuaHoi && thayDoi.size) {
            window.moXacNhanNghiepVu(`Bạn có ${thayDoi.size} dòng đã tick nhưng chưa bấm Xác nhận. Bỏ các thay đổi này và lấy dữ liệu mới?`, () => { thayDoi.clear(); layDuLieu(true); });
            return;
        }
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); oTu.focus(); return; }
        const lan = ++lanTai;
        thayDoi.clear();
        const dk = dieuKien();
        history.replaceState(null, '', `${location.pathname}?ky=${encodeURIComponent(oKy.value)}&${dk}`);
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...';
        than.innerHTML = '';
        try {
            const ph = await fetch(`/TienGui/DuLieu?${dk}`, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const dl = await ph.json().catch(() => ({}));
            if (!ph.ok) throw new Error(dl.thongBao || 'Không lấy được dữ liệu đối chiếu.');
            if (lan !== lanTai) return;
            dsDong = dl.dong || [];
            veBang();
        } catch (loi) {
            if (lan !== lanTai) return;
            dsDong = [];
            veBang();
            trong.textContent = loi.message;
            thongBao(loi.message, 'loi');
        }
    }

    // ===================== LƯỚI =====================
    const hienCotDa = () => oTrangThai.value !== 'chua';
    const giaTriChon = r => thayDoi.has(r.id) ? thayDoi.get(r.id) : r.daDoiChieu;
    const choSua = r => !r.daDoiChieu || laQuanLy;

    function khopLoc(r) {
        return oLocCot.every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.tgLocCot;
            const chu = cot === 'soTien' ? `${r.soTien} ${vn.format(r.soTien)}` : String(r[cot] ?? '');
            return tk ? tk.khopTuKhoa(chu, v) : chu.toLowerCase().includes(v.toLowerCase());
        });
    }

    function veBang() {
        document.querySelectorAll('.tg-cot-da').forEach(x => { x.hidden = !hienCotDa(); });
        const hien = dsDong.filter(khopLoc);
        than.innerHTML = hien.map((r, i) => {
            const chon = giaTriChon(r);
            const doi = thayDoi.has(r.id);
            return `<tr data-tg-id="${r.id}" class="${chon ? 'tg-da' : ''}${doi ? ' tg-doi' : ''}">
                <td class="cot-stt">${i + 1}</td>
                <td class="cot-ct"><button type="button" class="tg-lien-ket" data-tg-mo="${r.id}">${maHoa(r.soChungTu)}</button></td>
                <td>${maHoa(r.loaiGiaoDich)}</td>
                <td>${maHoa(r.the)}</td>
                <td class="cot-ngay">${ngayGio(r.ngayGio)}</td>
                <td class="cot-tien${r.soTien < 0 ? ' tg-am' : ''}">${vn.format(r.soTien)}</td>
                ${hienCotDa() ? `<td>${maHoa(r.nguoiDoiChieu || '')}</td><td class="cot-ngay">${ngayGio(r.doiChieuLuc)}</td>` : ''}
                <td class="cot-chon"><input type="checkbox" data-tg-chon="${r.id}" ${chon ? 'checked' : ''} ${choSua(r) ? '' : 'disabled title="Chỉ Quản lý được bỏ đối chiếu"'} aria-label="Đối chiếu ${maHoa(r.soChungTu)}" /></td>
            </tr>`;
        }).join('');
        trong.hidden = hien.length > 0;
        if (!hien.length) trong.textContent = dsDong.length ? 'Không có dòng phù hợp bộ lọc cột.' : 'Không có giao dịch thẻ / QR nào trong điều kiện đã chọn.';
        const tong = hien.reduce((s, r) => s + Number(r.soTien), 0);
        $('[data-tg-tong]').textContent = vn.format(tong);
        $('[data-tg-so-dong]').textContent = `${hien.length} giao dịch` + (hien.length !== dsDong.length ? ` (lọc từ ${dsDong.length})` : '');
        capNhatChan(hien);
    }

    function capNhatChan(hien = dsDong.filter(khopLoc)) {
        const sua = hien.filter(choSua);
        oChonTatCa.disabled = sua.length === 0;
        const soChon = sua.filter(giaTriChon).length;
        oChonTatCa.checked = sua.length > 0 && soChon === sua.length;
        oChonTatCa.indeterminate = soChon > 0 && soChon < sua.length;
        const xacNhan = dsDong.filter(r => thayDoi.get(r.id) === true);
        const bo = dsDong.filter(r => thayDoi.get(r.id) === false);
        const o = $('[data-tg-da-chon]');
        const phan = [];
        if (xacNhan.length) phan.push(`Xác nhận <strong>${xacNhan.length}</strong> giao dịch - <strong>${vn.format(xacNhan.reduce((s, r) => s + Number(r.soTien), 0))}</strong>`);
        if (bo.length) phan.push(`Bỏ đối chiếu <strong>${bo.length}</strong> giao dịch`);
        o.innerHTML = phan.join(' · ');
        o.hidden = phan.length === 0;
        nutXacNhan.disabled = thayDoi.size === 0;
    }

    function datChon(r, chon) {
        if (!choSua(r)) return;
        if (chon === r.daDoiChieu) thayDoi.delete(r.id); else thayDoi.set(r.id, chon);
    }

    than.addEventListener('change', e => {
        const o = e.target.closest('[data-tg-chon]');
        if (!o) return;
        const r = dsDong.find(x => x.id === Number(o.dataset.tgChon));
        if (!r) return;
        datChon(r, o.checked);
        const tr = o.closest('tr');
        tr.classList.toggle('tg-da', o.checked);
        tr.classList.toggle('tg-doi', thayDoi.has(r.id));
        capNhatChan();
    });
    oChonTatCa.addEventListener('change', () => {
        dsDong.filter(khopLoc).forEach(r => datChon(r, oChonTatCa.checked));
        veBang();
    });
    // Bấm vào dòng (ngoài ô tick và số chứng từ) cũng đổi ô tick, giống lưới CUKCUK.
    than.addEventListener('click', e => {
        const mo = e.target.closest('[data-tg-mo]');
        if (mo) {
            const r = dsDong.find(x => x.id === Number(mo.dataset.tgMo));
            if (r?.hoaDonId) window.EnkaChungTu?.moHoaDon(r.hoaDonId);
            else if (r) window.EnkaChungTu?.moPhieuThu(r.id);
            return;
        }
        if (e.target.closest('input')) return;
        const tr = e.target.closest('tr[data-tg-id]');
        const o = tr?.querySelector('[data-tg-chon]');
        if (o && !o.disabled) { o.checked = !o.checked; o.dispatchEvent(new Event('change', { bubbles: true })); }
    });
    oLocCot.forEach(o => o.addEventListener('input', veBang));

    // ===================== XÁC NHẬN =====================
    async function gui(url, ids) {
        const fd = new FormData();
        ids.forEach(id => fd.append('ids', id));
        fd.append('__RequestVerificationToken', window.EnkaUtil?.layToken() || '');
        const ph = await fetch(url, { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const dl = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(dl.thongBao || (ph.status === 403 ? 'Bạn không có quyền thực hiện thao tác này.' : 'Không lưu được đối chiếu.'));
        return dl;
    }

    nutXacNhan.addEventListener('click', () => {
        const xacNhan = dsDong.filter(r => thayDoi.get(r.id) === true);
        const bo = dsDong.filter(r => thayDoi.get(r.id) === false);
        if (!xacNhan.length && !bo.length) { thongBao('Hãy tick chọn ít nhất một giao dịch cần đối chiếu.', 'loi'); return; }
        const cau = [];
        if (xacNhan.length) cau.push(`xác nhận đã đối chiếu ${xacNhan.length} giao dịch, tổng ${vn.format(xacNhan.reduce((s, r) => s + Number(r.soTien), 0))} đ`);
        if (bo.length) cau.push(`bỏ đối chiếu ${bo.length} giao dịch`);
        window.moXacNhanNghiepVu(`Bạn chắc chắn muốn ${cau.join(' và ')}?`, async () => {
            window.EnkaUtil?.hienThiDangTai('Đang lưu đối chiếu...');
            const kq = [];
            try {
                if (xacNhan.length) kq.push((await gui('/TienGui/XacNhan', xacNhan.map(r => r.id))).thongBao);
                if (bo.length) kq.push((await gui('/TienGui/BoDoiChieu', bo.map(r => r.id))).thongBao);
                thongBao(kq.join(' '), 'thanh-cong');
            } catch (loi) {
                if (kq.length) thongBao(kq.join(' '), 'thanh-cong');
                thongBao(loi.message, 'loi');
            } finally {
                window.EnkaUtil?.anDangTai();
                thayDoi.clear();
                layDuLieu(true);
            }
        });
    });

    // ===================== CÔNG CỤ =====================
    $('[data-tg-lay]').addEventListener('click', () => layDuLieu());
    $('[data-tg-nap]').addEventListener('click', () => layDuLieu());
    $('[data-tg-xuat]').addEventListener('click', () => {
        if (!dsDong.length) { thongBao('Không có dữ liệu để xuất khẩu.', 'canh-bao'); return; }
        window.location.href = `/TienGui/XuatExcel?${dieuKien()}`;
    });
    window.addEventListener('beforeunload', e => { if (thayDoi.size) { e.preventDefault(); e.returnValue = ''; } });

    layDuLieu(true);
})();
