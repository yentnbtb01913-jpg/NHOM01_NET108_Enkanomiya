/* ===========================================================================
   ENKANOMIYA - KHO (Mục 3, kiểu CUKCUK)
   - Một trang, các thẻ: Nhập kho · Xuất kho · Chuyển kho · (Kiểm kê kho) · Tổng hợp tồn kho · (Tổng hợp xuất kho bán hàng).
     Bấm thẻ chỉ tải dữ liệu của thẻ đó (AJAX), đổi ?the=... trên thanh địa chỉ.
   - Thẻ phiếu: lọc kỳ, lưới có hàng lọc theo cột + dòng tổng + phân trang, khung Chi tiết.
   - Popup phiếu xuất kho / chuyển kho: Trước/Sau · Thêm · Sửa · Cất▾ · Xóa · Hoãn · Nhập khẩu · Xuất khẩu · In · Giúp · Đóng;
     Xuất kho bán hàng có "Chọn món đã bán" (2 bước); Hủy nguyên vật liệu có lý do hủy; lưới chi tiết với ô chọn dạng bảng.
   - Cất: máy chủ kiểm tra tồn tại kho xuất đến ngày giờ phiếu; thiếu tồn + bật cảnh báo → trả câu hỏi Có/Không (chưa lưu), Có thì gửi lại.
   Mọi thao tác lưu / xóa đều qua popup xác nhận; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-kho]');
    if (!goc) return;
    const dl = JSON.parse(document.getElementById('du-lieu-kho').textContent);
    const dm = dl.dm;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vnTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const vnSo = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 });
    const vnGia = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
    const tien = n => vnTien.format(Math.round(Number(n) || 0));
    const so = n => vnSo.format(Number(n) || 0);
    const gia = n => vnGia.format(Number(n) || 0);
    function docSo(s) {
        let t = String(s ?? '').replace(/\s/g, '');
        if (!t) return 0;
        if (t.includes(',')) t = t.replace(/\./g, '').replace(',', '.');
        else if (/^\d{1,3}(\.\d{3})+$/.test(t)) t = t.replace(/\./g, '');
        return /^-?\d*\.?\d+$/.test(t) ? Number(t) : NaN;
    }
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngayVn = s => { if (!s) return ''; const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()}`; };
    const ngayIso = s => { if (!s) return ''; const d = new Date(s); return `${d.getFullYear()}-${hai(d.getMonth() + 1)}-${hai(d.getDate())}`; };
    const gioIso = s => { const d = s ? new Date(s) : new Date(); return `${hai(d.getHours())}:${hai(d.getMinutes())}`; };
    const homNay = () => ngayIso(new Date());
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const tk = window.EnkaTimKiem;
    const khopChu = (chu, v) => tk ? tk.khopTuKhoa(chu, v) : String(chu ?? '').toLowerCase().includes(v.toLowerCase());
    const nvlTheoId = id => dm.nvl.find(x => x.id === Number(id));
    const khoTheoId = id => dm.kho.find(x => x.id === Number(id));
    const nvTheoId = id => dm.nhanVien.find(x => x.id === Number(id));
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }
    async function postForm(url, fd) {
        fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
        const ph = await fetch(url, { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
        return { ph, kq: await ph.json().catch(() => ({})) };
    }
    const anDangTai = () => { const lop = document.getElementById('lop-tai-du-lieu'); if (lop) lop.hidden = true; };
    async function napDanhMuc() { try { Object.assign(dm, await getJson('/Kho/DanhMuc')); } catch (loi) { thongBao(loi.message, 'loi'); } }
    // Số lượng theo đơn vị bất kỳ → ĐVT chính ("*": 1 đơn vị = tỷ lệ × ĐVT chính; "/": 1 đơn vị = ĐVT chính ÷ tỷ lệ).
    function veChinh(sl, donVi, nvl) {
        if (!nvl || !donVi || donVi === nvl.donVi) return sl;
        const cd = nvl.chuyenDoi.find(c => c.donVi.toLowerCase() === donVi.toLowerCase());
        if (!cd || !cd.tyLe) return sl;
        return cd.phepTinh === '/' ? sl / cd.tyLe : sl * cd.tyLe;
    }

    // ===================== THẺ =====================
    const CAU_HINH = {
        nhap: {
            ten: 'Nhập kho', donVi: 'phiếu nhập',
            cot: [['ngay', 'Ngày', 'ngay'], ['so', 'Số phiếu nhập', 'chu'], ['tongTien', 'Tổng tiền', 'tien'], ['dienGiai', 'Diễn giải', 'chu'], ['doiTuong', 'Đối tượng', 'chu'], ['loaiChungTu', 'Loại chứng từ', 'chon']],
            ct: [['ma', 'Mã NVL'], ['ten', 'Nguyên vật liệu'], ['kho', 'Kho'], ['donVi', 'ĐVT'], ['soLuong', 'Số lượng', 'so'], ['donGia', 'Đơn giá', 'gia'], ['thanhTien', 'Giá trị nhập', 'tien'], ['hanSuDung', 'Hạn sử dụng', 'ngay'], ['ghiChu', 'Ghi chú']]
        },
        xuat: {
            ten: 'Xuất kho', donVi: 'phiếu xuất',
            cot: [['ngay', 'Ngày', 'ngay'], ['so', 'Số phiếu xuất', 'chu'], ['tongTien', 'Tổng tiền', 'tien'], ['dienGiai', 'Diễn giải', 'chu'], ['doiTuong', 'Đối tượng nhận', 'chu'], ['loaiChungTu', 'Loại chứng từ', 'chon']],
            ct: [['ma', 'Mã NVL'], ['ten', 'Nguyên vật liệu'], ['kho', 'Kho'], ['donVi', 'ĐVT'], ['soLuong', 'Số lượng', 'so'], ['donGia', 'Đơn giá', 'gia'], ['thanhTien', 'Giá trị xuất', 'tien'], ['ghiChu', 'Ghi chú']]
        },
        chuyen: {
            ten: 'Chuyển kho', donVi: 'phiếu chuyển',
            cot: [['ngay', 'Ngày chuyển', 'ngay'], ['so', 'Số phiếu', 'chu'], ['nguoiVanChuyen', 'Người vận chuyển', 'chu'], ['tongTien', 'Tổng tiền', 'tien'], ['dienGiai', 'Diễn giải', 'chu']],
            ct: [['ma', 'Mã NVL'], ['ten', 'Nguyên vật liệu'], ['kho', 'Xuất tại kho'], ['khoNhap', 'Nhập tại kho'], ['donVi', 'ĐVT'], ['soLuong', 'Số lượng', 'so'], ['donGia', 'Đơn giá', 'gia'], ['thanhTien', 'Thành tiền', 'tien'], ['hanSuDung', 'Hạn sử dụng', 'ngay'], ['ghiChu', 'Ghi chú']]
        }
    };
    let the = goc.dataset.the || 'nhap';
    const trangPhieu = $('[data-kho-trang="phieu"]'), trangTon = $('[data-kho-trang="ton-kho"]'), trangKiemKe = $('[data-kho-trang="kiem-ke"]');
    // Thẻ không phải phiếu: Tổng hợp tồn kho (ton-kho.js), Kiểm kê kho (kiem-ke-kho.js) – tự tải khi nghe sự kiện "kho:the".
    const THE_RIENG = { 'ton-kho': 'Tổng hợp tồn kho', 'kiem-ke': 'Kiểm kê kho' };
    function chonThe(moi, ghiLichSu) {
        the = moi;
        $$('.enka-the-muc-con a[data-the]').forEach(a => a.classList.toggle('dang-chon', a.dataset.the === the));
        trangPhieu.hidden = the in THE_RIENG;
        trangTon.hidden = the !== 'ton-kho';
        if (trangKiemKe) trangKiemKe.hidden = the !== 'kiem-ke';
        if (ghiLichSu) history.pushState({ the }, '', `${location.pathname}?the=${the}`);
        document.title = `Kho › ${THE_RIENG[the] ?? CAU_HINH[the].ten} | Enkanomiya`;
        document.dispatchEvent(new CustomEvent('kho:the', { detail: { the } }));
        if (!(the in THE_RIENG)) { veDauBang(); layPhieu(); }
    }
    $$('.enka-the-muc-con a[data-the]').forEach(a => a.addEventListener('click', e => { e.preventDefault(); if (a.dataset.the !== the) chonThe(a.dataset.the, true); }));
    $$('.enka-the-muc-con .the-chua-ap-dung').forEach(s => s.addEventListener('click', () => thongBao(`${s.textContent.replace('(chưa áp dụng)', '').trim()}: sẽ làm ở đợt sau.`, 'thong-tin')));
    window.addEventListener('popstate', () => { const t = new URLSearchParams(location.search).get('the'); chonThe(['xuat', 'chuyen', 'kiem-ke', 'ton-kho'].includes(t) ? t : 'nhap', false); });

    // ===================== LỌC KỲ + DANH SÁCH PHIẾU =====================
    const oKy = $('[data-kho-ky]'), oTu = $('[data-kho-tu]'), oDen = $('[data-kho-den]');
    function apKy() { const k = window.EnkaKy.tinh(oKy.value); if (k) { oTu.value = window.EnkaKy.iso(k[0]); oDen.value = window.EnkaKy.iso(k[1]); } }
    apKy();
    oKy.addEventListener('change', () => { apKy(); layPhieu(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));
    const dieuKien = () => new URLSearchParams({ the, tuNgay: oTu.value, denNgay: oDen.value });
    function kiemTraNgay() {
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return false; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); return false; }
        return true;
    }
    $('[data-kho-lay]').addEventListener('click', () => layPhieu());
    $('[data-kho-nap]').addEventListener('click', async () => { await napDanhMuc(); layPhieu(dongChon?.id); });
    $('[data-kho-xuat]').addEventListener('click', () => { if (kiemTraNgay()) location.href = `/Kho/XuatExcel?${dieuKien()}`; });

    const dauBang = $('[data-kho-dau]'), than = $('[data-kho-than]'), chan = $('[data-kho-chan]'), trong = $('[data-kho-trong]');
    let dsPhieu = [], dongChon = null, dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-kho-phan-trang]'), { layDong: () => dongKhop, donVi: 'phiếu', khiNap: () => layPhieu() });
    // Tiêu đề + hàng lọc theo cột của thẻ hiện tại.
    function veDauBang() {
        const ch = CAU_HINH[the];
        dauBang.innerHTML = `<tr>${ch.cot.map(([k, t, l]) => `<th class="${l === 'ngay' ? 'cot-ngay' : l === 'tien' ? 'cot-tien' : k === 'so' ? 'cot-so-ct' : k === 'dienGiai' ? 'cot-ly-do' : ''}">${t}</th>`).join('')}</tr>
            <tr class="enka-hang-loc">${ch.cot.map(([k, t, l]) => `<th>${l === 'ngay' ? `<input type="date" data-loc="${k}" aria-label="Lọc ${t}" />`
            : l === 'tien' ? `<span class="qt-loc-so"><select data-loc-pt aria-label="Phép so sánh"><option value="le">≤</option><option value="ge">≥</option><option value="eq">=</option></select><input type="search" data-loc="${k}" inputmode="numeric" aria-label="Lọc ${t}" /></span>`
            : l === 'chon' ? `<select data-loc="${k}" aria-label="Lọc ${t}"><option value="">Tất cả</option></select>`
            : `<input type="search" data-loc="${k}" aria-label="Lọc ${t}" />`}</th>`).join('')}</tr>`;
        $$('[data-loc], [data-loc-pt]', dauBang).forEach(o => o.addEventListener(o.tagName === 'SELECT' || o.type === 'date' ? 'change' : 'input', () => veBang(dongChon?.id)));
        $('[data-kho-ct-dau]').innerHTML = `<tr>${ch.ct.map(([k, t, l]) => `<th class="${l && l !== 'ngay' ? 'cot-tien' : ''}">${t}</th>`).join('')}</tr>`;
        // Nhập kho chỉ xem: phiếu nhập kho lập ở Mua hàng › Nhập hàng (tự sinh), Số dư ban đầu, hủy hóa đơn.
        const nhap = the === 'nhap';
        nut('them').disabled = nhap;
        nut('them').title = nhap ? 'Nhập kho qua Mua hàng › Nhập hàng (phiếu nhập kho tự sinh).' : '';
        $('[data-kho-goi-y-the]').textContent = nhap ? 'Nhập kho qua Mua hàng › Nhập hàng – phiếu nhập kho tự sinh, ở đây chỉ xem.' : '';
    }
    async function layPhieu(chonId) {
        if (the in THE_RIENG || !kiemTraNgay()) return;
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            dsPhieu = (await getJson(`/Kho/DuLieu?${dieuKien()}`)).dong;
            const oLoai = $('[data-loc="loaiChungTu"]', dauBang);
            if (oLoai) {
                const giu = oLoai.value;
                oLoai.innerHTML = '<option value="">Tất cả</option>' + [...new Set(dsPhieu.map(r => r.loaiChungTu))].sort().map(x => `<option>${maHoa(x)}</option>`).join('');
                oLoai.value = [...oLoai.options].some(o => o.value === giu) ? giu : '';
            }
            veBang(chonId);
        } catch (loi) { dsPhieu = []; veBang(); trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }
    function khop(r) {
        const pt = $('[data-loc-pt]', dauBang)?.value || 'le';
        return $$('[data-loc]', dauBang).every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.loc;
            if (cot === 'ngay') return ngayIso(r.ngay) === v;
            if (cot === 'loaiChungTu') return r.loaiChungTu === v;
            if (cot === 'tongTien') { const s = docSo(v), g = Number(r.tongTien); return pt === 'le' ? g <= s : pt === 'ge' ? g >= s : g === s; }
            return khopChu(String(r[cot] ?? ''), v);
        });
    }
    function o_(r, k, l) {
        const v = r[k];
        if (l === 'ngay') return ngayVn(v);
        if (l === 'tien') return tien(v);
        if (l === 'so') return so(v);
        if (l === 'gia') return gia(v);
        return maHoa(v);
    }
    function veBang(chonId) {
        const ch = CAU_HINH[the];
        than.innerHTML = dsPhieu.map(r => `<tr data-id="${r.id}" tabindex="0" class="${r.chiXem ? 'kho-chi-xem' : ''}">${ch.cot.map(([k, , l]) =>
            `<td class="${l === 'ngay' ? 'cot-ngay' : l === 'tien' ? 'cot-tien' : k === 'so' ? 'cot-so-ct' : k === 'dienGiai' ? 'cot-ly-do enka-o-gon' : ''}">${k === 'loaiChungTu'
                ? `<span class="kho-nhan-ct">${maHoa(r[k])}</span>${r.tuDong ? ' <i class="kho-tu-dong">tự động</i>' : ''}` : o_(r, k, l)}</td>`).join('')}</tr>`).join('');
        const tatCa = [...than.rows];
        dongKhop = tatCa.filter(tr => khop(dsPhieu.find(r => r.id === Number(tr.dataset.id))));
        tatCa.forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        trong.hidden = dongKhop.length > 0;
        trong.textContent = dsPhieu.length ? `Không có ${ch.donVi} phù hợp bộ lọc.` : `Không có ${ch.donVi} trong kỳ đã chọn.`;
        const khopDs = dongKhop.map(tr => dsPhieu.find(r => r.id === Number(tr.dataset.id)));
        const viTriTong = ch.cot.findIndex(([k]) => k === 'tongTien');
        chan.innerHTML = `<tr class="qt-dong-tong">${ch.cot.map(([k], i) => i === 0 ? `<td>${khopDs.length} ${ch.donVi}</td>` : i === viTriTong ? `<td class="cot-tien">${tien(khopDs.reduce((s, r) => s + Number(r.tongTien), 0))}</td>` : '<td></td>').join('')}</tr>`;
        phanTrang.veLaiTuDau();
        const tr = chonId ? than.querySelector(`tr[data-id="${chonId}"]`) : null;
        if (tr && dongKhop.includes(tr)) { phanTrang.denDong(tr); chon(tr); tr.scrollIntoView({ block: 'nearest' }); } else chon(null);
    }
    const nut = s => $(`[data-kho-${s}]`);
    function chon(tr) {
        $$('tr.enka-dong-duoc-chon', than).forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr ? dsPhieu.find(r => r.id === Number(tr.dataset.id)) : null;
        tr?.classList.add('enka-dong-duoc-chon');
        const coThe = the !== 'nhap';
        nut('xem').disabled = nut('in').disabled = !dongChon;
        nut('nhan-ban').disabled = !dongChon || !coThe || !!dongChon.tuDong || dongChon.nguon === 'Kiểm kê';
        nut('sua').disabled = !dongChon || dongChon.chiXem;
        nut('xoa').disabled = !dongChon || !dongChon.coTheXoa;
        const tieuDeKhoa = dongChon?.chiXem ? `Phiếu ${dongChon.so} chỉ xem ở đây; sửa / xóa tại ${dongChon.noiSua || 'nơi lập phiếu'}.` : '';
        nut('sua').title = nut('xoa').title = tieuDeKhoa;
        const ct = $('[data-kho-ct]'), ch = CAU_HINH[the];
        if (!dongChon) {
            ct.innerHTML = `<tr><td colspan="${ch.ct.length}" class="qt-trong-nho">Chọn một phiếu để xem chi tiết.</td></tr>`;
            $('[data-kho-ct-chan]').innerHTML = '';
            return;
        }
        ct.innerHTML = dongChon.chiTiet.map(c => `<tr>${ch.ct.map(([k, , l]) => `<td class="${l && l !== 'ngay' ? 'cot-tien' : ''}">${o_(c, k, l)}</td>`).join('')}</tr>`).join('')
            || `<tr><td colspan="${ch.ct.length}" class="qt-trong-nho">Phiếu không có dòng chi tiết.</td></tr>`;
        $('[data-kho-ct-chan]').innerHTML = `<tr>${ch.ct.map(([k]) => k === 'soLuong' ? `<td class="cot-tien">${so(dongChon.chiTiet.reduce((s, c) => s + Number(c.soLuong), 0))}</td>`
            : k === 'thanhTien' ? `<td class="cot-tien">${tien(dongChon.tongTien)}</td>` : '<td></td>').join('')}</tr>`;
    }
    than.addEventListener('click', e => { const tr = e.target.closest('tr[data-id]'); if (tr) chon(tr); });
    than.addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-id]'); if (tr) { chon(tr); moPhieu(dongChon, 'xem'); } });
    than.addEventListener('keydown', e => { const tr = e.target.closest('tr[data-id]'); if (tr && e.key === 'Enter') { chon(tr); moPhieu(dongChon, 'xem'); } });
    nut('them').addEventListener('click', () => moPhieu(null, 'them'));
    nut('nhan-ban').addEventListener('click', () => dongChon && moPhieu(dongChon, 'nhan-ban'));
    nut('xem').addEventListener('click', () => dongChon && moPhieu(dongChon, 'xem'));
    nut('sua').addEventListener('click', () => dongChon && moPhieu(dongChon, 'sua'));
    nut('xoa').addEventListener('click', () => dongChon && xoaPhieu(dongChon));
    nut('in').addEventListener('click', () => dongChon && window.open(`/Kho/In/${dongChon.id}`, '_blank'));

    function xoaPhieu(r, sauKhiXoa) {
        if (!r.coTheXoa) { thongBao(`Phiếu ${r.so} chỉ xem ở đây; xóa tại ${r.noiSua || 'nơi lập phiếu'}.`, 'loi'); return; }
        const ten = r.loai === 'Chuyển' ? 'phiếu chuyển kho' : r.loai === 'Nhập' ? 'phiếu nhập kho' : 'phiếu xuất kho';
        let cau = `Xóa ${ten} ${r.so} (${tien(r.tongTien)}đ, ${r.chiTiet.length} dòng)?`;
        // Phiếu xử lý kiểm kê: câu hỏi như CUKCUK; xóa xong biên bản kiểm kê về "Chưa xử lý" để sửa lại.
        if (r.nguon === 'Kiểm kê') cau = `Bạn có chắc chắn muốn xóa Phiếu ${r.loai === 'Nhập' ? 'nhập' : 'xuất'} kiểm kê <<${r.so}>> không? Biên bản kiểm kê ${r.thamChieu} sẽ trở về "Chưa xử lý" để sửa lại rồi Xử lý lại.`;
        if (r.tep.length) cau += ` Sẽ xóa luôn ${r.tep.length} tài liệu đính kèm.`;
        if (r.soDongMon > 0) cau += ' Các món đã bán của phiếu sẽ trở lại "chưa xuất kho" (chọn lại được ở Chọn món đã bán).';
        if (r.loai === 'Chuyển') cau += ' Tồn kho xuất được cộng lại, kho nhập bị trừ tương ứng.';
        window.moXacNhanNghiepVu(cau, async () => {
            const fd = new FormData(); fd.append('id', r.id);
            const { ph, kq } = await postForm('/Kho/Xoa', fd);
            if (!ph.ok) { thongBao(kq.thongBao || 'Không xóa được phiếu.', 'loi'); return; }
            thongBao(kq.thongBao, 'thanh-cong');
            sauKhiXoa?.();
            await napDanhMuc();
            layPhieu();
        });
    }

    // ===================== POPUP PHIẾU =====================
    const tenHop = 'hop-phieu-kho';
    const form = $('[data-khp-form]');
    const thanDong = $('[data-khp-dong]', form);
    const f = ten => form.elements[ten];
    let cheDo = 'xem', phieu = null, loai = 'Xuất', dongDangChon = null, tepMoi = [], tepXoa = [];
    let dt = null, vcId = null, chiTietDonIds = [], soGoiY = '';
    const laSua = () => cheDo === 'them' || cheDo === 'sua' || cheDo === 'nhan-ban';
    const laBanHang = () => loai === 'Xuất' && f('loaiChungTu').value === 'Xuất kho bán hàng';
    f('lyDo').innerHTML = dm.lyDoHuy.map(x => `<option>${maHoa(x)}</option>`).join('');

    // ----- Đối tượng nhận (bảng Loại | Mã | Tên | Địa chỉ) -----
    const oDtMa = $('[data-khp-dt-ma]', form), oDtTen = $('[data-khp-dt-ten]', form);
    window.EnkaOChon.gan(oDtMa, {
        layDs: () => dm.doiTuong,
        cot: [{ ten: 'Loại', lay: x => x.tenLoai, rong: '110px' }, { ten: 'Mã', lay: x => x.ma, rong: '110px' }, { ten: 'Tên', lay: x => x.ten }, { ten: 'Địa chỉ', lay: x => x.diaChi }],
        chuoi: x => x.ma, rongToiThieu: 640,
        khiChon: x => { if (!dt || dt.loai !== x.loai || dt.id !== x.id) chonDoiTuong(x); },
        khiKhongKhop: chu => { if (!chu) { if (dt) chonDoiTuong(null); return; } chonDoiTuong(null); oDtMa.value = chu; oDtMa.classList.add('co-loi'); thongBao(`Không có đối tượng mã "${chu}". Chọn trong danh sách hoặc để trống và gõ tên tự do.`, 'loi'); }
    });
    function chonDoiTuong(x) {
        dt = x ? { loai: x.loai, id: x.id } : null;
        oDtMa.value = x?.ma ?? ''; oDtMa.classList.remove('co-loi');
        oDtTen.value = x?.ten ?? (x === null ? oDtTen.value : '');
        if (x) f('diaChi').value = x.diaChi || f('diaChi').value;
        oDtTen.readOnly = !!x;
        if (laSua()) form.dataset.daThayDoi = 'true';
    }
    // ----- Người vận chuyển -----
    const oVcMa = $('[data-khp-vc-ma]', form), oVcTen = $('[data-khp-vc-ten]', form);
    window.EnkaOChon.gan(oVcMa, {
        layDs: () => dm.nhanVien.filter(n => n.dangLam || n.id === phieu?.nguoiVanChuyenId),
        cot: [{ ten: 'Mã NV', lay: x => x.ma, rong: '110px' }, { ten: 'Họ tên', lay: x => x.ten }],
        chuoi: x => x.ma, rongToiThieu: 420,
        khiChon: x => { if (x.id !== vcId) chonVc(x); },
        khiKhongKhop: chu => { if (!chu) { if (vcId) chonVc(null); return; } chonVc(null); oVcMa.value = chu; oVcMa.classList.add('co-loi'); thongBao(`Không có nhân viên mã "${chu}".`, 'loi'); }
    });
    function chonVc(x) { vcId = x?.id ?? null; oVcMa.value = x?.ma ?? ''; oVcTen.value = x?.ten ?? ''; oVcMa.classList.remove('co-loi'); if (laSua()) form.dataset.daThayDoi = 'true'; }

    // ----- Loại phiếu xuất / lý do hủy -----
    function apLoai() {
        const xuat = loai === 'Xuất', chuyen = loai === 'Chuyển', nhap = loai === 'Nhập';
        $$('[data-khp-chi-xuat]', form).forEach(x => { x.hidden = !(xuat || nhap); });
        $('select[data-khp-chi-xuat]', form).hidden = !xuat;
        $$('[data-khp-chi-chuyen]', form).forEach(x => { x.hidden = !chuyen; });
        const huy = xuat && f('loaiChungTu').value === 'Hủy nguyên vật liệu';
        f('lyDo').hidden = !huy;
        $('[data-khp-chon-mon]', form).hidden = !laBanHang() || !laSua();
        $('[data-khp-ten-phieu]', form).textContent = nhap ? 'Phiếu nhập kho' : chuyen ? 'Phiếu chuyển kho' : 'Phiếu xuất kho';
        $('[data-khp-nhan-so]', form).textContent = nhap ? 'Số phiếu nhập' : chuyen ? 'Số phiếu' : 'Số phiếu xuất';
        $('[data-khp-nhan-ngay]', form).textContent = nhap ? 'Ngày nhập' : chuyen ? 'Ngày chuyển' : 'Ngày xuất';
        $('[data-khp-nhan-dt]', form).textContent = nhap ? 'Đối tượng' : 'Đối tượng nhận';
        $('[data-khp-nhap-khau]', form).hidden = $('[data-khp-xuat-khau]', form).hidden = nhap;
    }
    f('loaiChungTu').addEventListener('change', () => {
        // Đổi sang Hủy NVL: bỏ liên kết món đã bán (nếu có) vì phiếu hủy không gắn hóa đơn.
        if (!laBanHang() && chiTietDonIds.length) { chiTietDonIds = []; thongBao('Đã bỏ liên kết với các món đã bán vì phiếu không còn là Xuất kho bán hàng.', 'thong-tin'); }
        apLoai(); veChuY();
    });

    // ----- Lưới chi tiết -----
    const COT_LUOI = {
        'Xuất': [['stt', '#'], ['ma', 'Mã NVL', 1], ['ten', 'Nguyên vật liệu'], ['kho', 'Kho', 1], ['dvt', 'ĐVT'], ['sl', 'Số lượng', 1], ['ton', 'Tồn kho'], ['dg', 'Đơn giá'], ['tt', 'Thành tiền'], ['gc', 'Ghi chú'], ['x', '']],
        'Chuyển': [['stt', '#'], ['ma', 'Mã NVL', 1], ['ten', 'Nguyên vật liệu'], ['kho', 'Xuất tại kho', 1], ['khoNhap', 'Nhập tại kho', 1], ['dvt', 'ĐVT'], ['sl', 'Số lượng', 1], ['ton', 'Tồn kho xuất'], ['dg', 'Đơn giá'], ['tt', 'Thành tiền'], ['hsd', 'Hạn sử dụng'], ['gc', 'Ghi chú'], ['x', '']],
        'Nhập': [['stt', '#'], ['ma', 'Mã NVL'], ['ten', 'Nguyên vật liệu'], ['kho', 'Kho'], ['dvt', 'ĐVT'], ['sl', 'Số lượng'], ['dg', 'Đơn giá'], ['tt', 'Giá trị nhập'], ['hsd', 'Hạn sử dụng'], ['gc', 'Ghi chú']]
    };
    const LOP = { stt: 'cot-stt', ma: 'mh-c-ma', ten: 'mh-c-ten', kho: 'mh-c-kho', khoNhap: 'mh-c-kho', dvt: 'mh-c-dvt', sl: 'mh-c-so', ton: 'mh-c-so khp-c-ton', dg: 'mh-c-so', tt: 'mh-c-tien', hsd: 'mh-c-hsd', gc: 'mh-c-gc', x: 'cot-x' };
    function veDauLuoi() {
        $('[data-khp-dau-luoi]', form).innerHTML = COT_LUOI[loai].map(([k, t, bb]) => `<th class="${LOP[k]}">${t}${bb ? ' <b class="enka-bat-buoc">(*)</b>' : ''}</th>`).join('');
    }
    const o = (tr, ten) => tr.querySelector(`[data-o="${ten}"]`);
    function ganKho(oKho, tr, khoa) {
        window.EnkaOChon.gan(oKho, {
            layDs: () => dm.kho.filter(k => !k.ngung || k.id === Number(tr.dataset[khoa + 'Goc'])),
            cot: [{ ten: 'Mã', lay: k => k.ma, rong: '100px' }, { ten: 'Tên', lay: k => k.ten }],
            chuoi: k => k.ten, rongToiThieu: 320,
            khiChon: k => { tr.dataset[khoa] = k.id; oKho.value = k.ten; oKho.classList.remove('co-loi'); capNhatDong(tr); form.dataset.daThayDoi = 'true'; },
            khiKhongKhop: chu => {
                const k = dm.kho.find(x => x.ten.toLowerCase() === chu.toLowerCase() || x.ma.toLowerCase() === chu.toLowerCase());
                if (k) { tr.dataset[khoa] = k.id; oKho.value = k.ten; oKho.classList.remove('co-loi'); capNhatDong(tr); return; }
                delete tr.dataset[khoa];
                if (chu) { oKho.classList.add('co-loi'); thongBao(`Không có kho "${chu}". Chọn trong danh sách.`, 'loi'); }
                capNhatDong(tr);
            }
        });
    }
    function datKho(tr, khoa, id) {
        const k = khoTheoId(id);
        if (k) tr.dataset[khoa] = k.id; else delete tr.dataset[khoa];
        const oK = o(tr, khoa === 'khoId' ? 'kho' : 'khoNhap');
        if (oK) oK.value = k?.ten ?? '';
    }
    function veDvt(oD, nvl, giu) {
        const ds = nvl ? [nvl.donVi, ...nvl.chuyenDoi.map(c => c.donVi)] : [];
        if (giu && !ds.includes(giu)) ds.push(giu);
        oD.innerHTML = ds.map(d => `<option>${maHoa(d)}</option>`).join('');
        oD.value = giu || nvl?.donVi || '';
    }
    function apNvl(tr, nvl) {
        tr.dataset.nvlId = nvl?.id ?? '';
        o(tr, 'ma').value = nvl?.ma ?? '';
        o(tr, 'ten').value = nvl?.ten ?? '';
        o(tr, 'ma').classList.remove('co-loi');
        veDvt(o(tr, 'dvt'), nvl, nvl?.donVi);
        if (nvl && !tr.dataset.khoId) datKho(tr, 'khoId', nvl.khoId ?? dm.khoMacDinh);
        capNhatDong(tr);
    }
    function themDong(d = {}) {
        const tr = document.createElement('tr');
        const ro = loai === 'Nhập';
        tr.innerHTML = COT_LUOI[loai].map(([k]) => {
            const lop = LOP[k];
            switch (k) {
                case 'stt': return `<td class="${lop}"></td>`;
                case 'ma': return `<td class="${lop}"><input data-o="ma" maxlength="50" placeholder="Gõ mã hoặc tên" ${ro ? 'readonly' : ''} /></td>`;
                case 'ten': return `<td class="${lop}"><input data-o="ten" readonly tabindex="-1" aria-label="Tên nguyên vật liệu" /></td>`;
                case 'kho': return `<td class="${lop}"><input data-o="kho" placeholder="Chọn kho" aria-label="Kho" ${ro ? 'readonly' : ''} /></td>`;
                case 'khoNhap': return `<td class="${lop}"><input data-o="khoNhap" placeholder="Chọn kho" aria-label="Nhập tại kho" /></td>`;
                case 'dvt': return `<td class="${lop}"><select data-o="dvt" aria-label="Đơn vị tính"></select></td>`;
                case 'sl': return `<td class="${lop}"><input data-o="sl" inputmode="decimal" aria-label="Số lượng" ${ro ? 'readonly' : ''} /></td>`;
                case 'ton': return `<td class="${lop}"><span data-o="ton" title="Tồn hiện tại của kho xuất (ĐVT chính)"></span></td>`;
                case 'dg': return `<td class="${lop}"><input data-o="dg" readonly tabindex="-1" aria-label="Đơn giá" /></td>`;
                case 'tt': return `<td class="${lop}"><input data-o="tt" readonly tabindex="-1" aria-label="Thành tiền" /></td>`;
                case 'hsd': return `<td class="${lop}"><input data-o="hsd" type="date" aria-label="Hạn sử dụng" ${ro ? 'readonly' : ''} /></td>`;
                case 'gc': return `<td class="${lop}"><input data-o="gc" maxlength="250" aria-label="Ghi chú" ${ro ? 'readonly' : ''} /></td>`;
                default: return `<td class="${lop}"><button type="button" data-khp-xoa-1 aria-label="Xóa dòng">×</button></td>`;
            }
        }).join('');
        thanDong.appendChild(tr);
        if (!ro) {
            window.EnkaOChon.gan(o(tr, 'ma'), {
                layDs: () => dm.nvl.filter(n => !n.ngung || n.id === Number(tr.dataset.nvlGoc)),
                cot: [{ ten: 'Mã NVL', lay: n => n.ma, rong: '110px' }, { ten: 'Tên nguyên vật liệu', lay: n => n.ten }, { ten: 'ĐVT', lay: n => n.donVi, rong: '70px' }, { ten: 'Nhóm', lay: n => n.nhom, rong: '130px' }],
                chuoi: n => n.ma, rongToiThieu: 560,
                khiChon: (n, tuRoi) => { if (Number(tr.dataset.nvlId) !== n.id) apNvl(tr, n); if (!tuRoi) setTimeout(() => o(tr, 'sl').focus(), 0); form.dataset.daThayDoi = 'true'; },
                khiKhongKhop: chu => {
                    if (!chu) { if (tr.dataset.nvlId) apNvl(tr, null); return; }
                    if (tr.dataset.nvlId && nvlTheoId(tr.dataset.nvlId)?.ma === chu) return;
                    apNvl(tr, null); o(tr, 'ma').value = chu; o(tr, 'ma').classList.add('co-loi');
                    thongBao(`Không có nguyên vật liệu mã "${chu}". Chọn trong danh sách gợi ý.`, 'loi');
                }
            });
            ganKho(o(tr, 'kho'), tr, 'khoId');
            if (o(tr, 'khoNhap')) ganKho(o(tr, 'khoNhap'), tr, 'khoNhapId');
        }
        const nvl = nvlTheoId(d.nvlId);
        tr.dataset.nvlGoc = d.nvlId ?? '';
        tr.dataset.khoIdGoc = d.khoId ?? ''; tr.dataset.khoNhapIdGoc = d.khoNhapId ?? '';
        if (nvl) {
            tr.dataset.nvlId = nvl.id;
            o(tr, 'ma').value = nvl.ma; o(tr, 'ten').value = nvl.ten;
            veDvt(o(tr, 'dvt'), nvl, d.donVi);
            datKho(tr, 'khoId', d.khoId ?? nvl.khoId ?? dm.khoMacDinh);
            if (o(tr, 'khoNhap')) datKho(tr, 'khoNhapId', d.khoNhapId);
            o(tr, 'sl').value = d.soLuong ? so(d.soLuong) : '';
            if (o(tr, 'hsd')) o(tr, 'hsd').value = ngayIso(d.hanSuDung);
            o(tr, 'gc').value = d.ghiChu ?? '';
            if (d.donGia != null) { tr.dataset.dgLuu = d.donGia; tr.dataset.ttLuu = d.thanhTien; }
        } else veDvt(o(tr, 'dvt'), null, '');
        capNhatDong(tr);
        return tr;
    }
    // Tồn kho xuất, đơn giá ước tính (giá vốn bình quân hiện tại × hệ số ĐVT) và thành tiền của một dòng.
    function capNhatDong(tr) {
        const nvl = nvlTheoId(tr.dataset.nvlId);
        const oTon = o(tr, 'ton');
        if (oTon) {
            const t = nvl && tr.dataset.khoId ? Number(nvl.ton?.[tr.dataset.khoId] ?? 0) : null;
            oTon.textContent = t == null ? '' : `${so(t)} ${nvl.donVi}`;
            const slChinh = nvl ? veChinh(docSo(o(tr, 'sl').value) || 0, o(tr, 'dvt').value, nvl) : 0;
            oTon.classList.toggle('kho-am', t != null && t < slChinh);
        }
        if (!nvl) { o(tr, 'dg').value = ''; o(tr, 'tt').value = ''; capNhatTong(); return; }
        const sl = docSo(o(tr, 'sl').value) || 0;
        if (cheDo === 'xem' && tr.dataset.dgLuu != null) { o(tr, 'dg').value = gia(tr.dataset.dgLuu); o(tr, 'tt').value = tien(tr.dataset.ttLuu); }
        else {
            const heSo = veChinh(1, o(tr, 'dvt').value, nvl);
            o(tr, 'dg').value = gia(Number(nvl.giaVon) * heSo);
            o(tr, 'tt').value = tien(veChinh(sl, o(tr, 'dvt').value, nvl) * Number(nvl.giaVon));
        }
        capNhatTong();
    }
    function capNhatTong() {
        [...thanDong.rows].forEach((tr, i) => { tr.cells[0].textContent = i + 1; });
        const coHang = [...thanDong.rows].filter(tr => tr.dataset.nvlId);
        const tongSl = coHang.reduce((s, tr) => s + (docSo(o(tr, 'sl').value) || 0), 0);
        const tongTt = coHang.reduce((s, tr) => s + (docSo(o(tr, 'tt').value) || 0), 0);
        $('[data-khp-chan-luoi]', form).innerHTML = COT_LUOI[loai].map(([k]) => k === 'ma' ? `<td class="khp-dem">${coHang.length} dòng</td>`
            : k === 'sl' ? `<td class="mh-c-so">${so(tongSl)}</td>` : k === 'tt' ? `<td class="mh-c-tien">${tien(tongTt)}</td>` : '<td></td>').join('');
        $('[data-khp-xoa-dong]', form).disabled = !laSua() || !dongDangChon || !thanDong.contains(dongDangChon);
    }
    function xoaDong(tr) {
        tr.remove();
        if (dongDangChon === tr) dongDangChon = null;
        if (!thanDong.rows.length) themDong();
        capNhatTong(); form.dataset.daThayDoi = 'true';
    }
    thanDong.addEventListener('input', e => { const tr = e.target.closest('tr'); if (e.target.dataset.o === 'sl') capNhatDong(tr); });
    thanDong.addEventListener('change', e => { const tr = e.target.closest('tr'); if (e.target.dataset.o === 'dvt') capNhatDong(tr); });
    thanDong.addEventListener('focusout', e => {
        if (e.target.dataset?.o !== 'sl' || !e.target.value.trim()) return;
        const v = docSo(e.target.value);
        if (Number.isNaN(v) || v <= 0) { e.target.classList.add('co-loi'); return; }
        e.target.classList.remove('co-loi'); e.target.value = so(v);
    });
    thanDong.addEventListener('focusin', e => {
        const tr = e.target.closest('tr');
        $$('tr.dang-chon', thanDong).forEach(x => x.classList.remove('dang-chon'));
        dongDangChon = tr; tr?.classList.add('dang-chon'); capNhatTong();
    });
    thanDong.addEventListener('click', e => { if (e.target.closest('[data-khp-xoa-1]') && laSua()) xoaDong(e.target.closest('tr')); });
    thanDong.addEventListener('keydown', e => {
        if (e.key !== 'Enter' || !laSua()) return;
        e.preventDefault();
        const tr = e.target.closest('tr');
        const cacO = $$('input:not([readonly]), select', tr);
        const i = cacO.indexOf(e.target);
        if (i >= 0 && i < cacO.length - 1) { cacO[i + 1].focus(); return; }
        const sau = tr.nextElementSibling || (tr.dataset.nvlId ? themDong() : null);
        if (!sau) { thongBao('Chọn nguyên vật liệu cho dòng này trước khi thêm dòng mới.', 'loi'); o(tr, 'ma').focus(); return; }
        o(sau, 'ma').focus();
    });
    $('[data-khp-them-dong]', form).addEventListener('click', () => { const tr = themDong(); o(tr, 'ma').focus(); form.dataset.daThayDoi = 'true'; });
    $('[data-khp-xoa-dong]', form).addEventListener('click', () => { if (dongDangChon && laSua()) xoaDong(dongDangChon); });

    // ----- Tài liệu đính kèm -----
    const oTep = $('[data-khp-tep]', form);
    function veTep() {
        const cu = (phieu && cheDo !== 'nhan-ban' ? phieu.tep : []).filter(t => !tepXoa.includes(t.id));
        const kb = n => n >= 1048576 ? `${(n / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(n / 1024))} KB`;
        $('[data-khp-ds-tep]', form).innerHTML = cu.map(t => `<li><a href="/Kho/Tep/${t.id}" target="_blank" rel="noopener">${maHoa(t.ten)}</a> <small>${kb(t.kichThuoc)}</small>
                ${laSua() ? `<button type="button" data-xoa-tep-cu="${t.id}" aria-label="Bỏ tệp">×</button>` : ''}</li>`).join('')
            + tepMoi.map((t, i) => `<li class="mh-tep-moi">${maHoa(t.name)} <small>${kb(t.size)} · chưa cất</small><button type="button" data-xoa-tep-moi="${i}" aria-label="Bỏ tệp">×</button></li>`).join('')
            || (laSua() ? '' : '<li class="mh-tep-trong">Không có tài liệu đính kèm.</li>');
        $('[data-khp-chon-tep]', form).hidden = !laSua() || cu.length + tepMoi.length >= dl.soTepToiDa;
    }
    oTep.addEventListener('change', () => {
        const coSan = (phieu && cheDo !== 'nhan-ban' ? phieu.tep : []).filter(t => !tepXoa.includes(t.id)).length;
        for (const t of oTep.files) {
            if (coSan + tepMoi.length >= dl.soTepToiDa) { thongBao(`Tối đa ${dl.soTepToiDa} tài liệu đính kèm.`, 'loi'); break; }
            if (!/\.(jpe?g|png|webp|pdf)$/i.test(t.name)) { thongBao(`"${t.name}": chỉ nhận ảnh JPG, PNG, WEBP hoặc PDF.`, 'loi'); continue; }
            if (t.size > 5 * 1024 * 1024) { thongBao(`"${t.name}" lớn hơn 5 MB.`, 'loi'); continue; }
            tepMoi.push(t);
        }
        oTep.value = ''; form.dataset.daThayDoi = 'true'; veTep();
    });
    $('[data-khp-ds-tep]', form).addEventListener('click', e => {
        const cu = e.target.closest('[data-xoa-tep-cu]'), moi = e.target.closest('[data-xoa-tep-moi]');
        if (cu) tepXoa.push(Number(cu.dataset.xoaTepCu));
        else if (moi) tepMoi.splice(Number(moi.dataset.xoaTepMoi), 1);
        else return;
        form.dataset.daThayDoi = 'true'; veTep();
    });

    // ----- Mở phiếu / chế độ -----
    async function moPhieu(r, che) {
        cheDo = che; phieu = r || null; dongDangChon = null; tepMoi = []; tepXoa = []; dt = null; vcId = null;
        loai = r?.loai ?? (the === 'chuyen' ? 'Chuyển' : 'Xuất');
        $$('option[data-tam]', f('loaiChungTu')).forEach(x => x.remove());
        form.reset(); delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const nhanBan = che === 'nhan-ban';
        chiTietDonIds = [];
        veDauLuoi();
        thanDong.innerHTML = '';
        f('lyDo').innerHTML = dm.lyDoHuy.map(x => `<option>${maHoa(x)}</option>`).join('');
        if (r) {
            if (loai === 'Xuất') {
                const loaiCt = r.loaiChungTuGoc || 'Xuất kho bán hàng';
                // Loại chỉ xem (VD "Xuất kho kiểm kê", "Xuất kho khác") không có trong danh sách chọn: thêm tạm để hiện đúng.
                if (![...f('loaiChungTu').options].some(o => o.value === loaiCt)) { const tam = new Option(loaiCt, loaiCt); tam.dataset.tam = '1'; f('loaiChungTu').add(tam); }
                f('loaiChungTu').value = loaiCt;
            }
            if (r.lyDo && loai === 'Xuất') f('lyDo').value = r.lyDo;
            f('ngay').value = nhanBan ? homNay() : ngayIso(r.ngay);
            f('gio').value = nhanBan ? gioIso() : gioIso(r.ngay);
            f('soPhieu').value = nhanBan ? '' : r.so;
            f('dienGiai').value = r.dienGiai; f('thamChieu').value = nhanBan ? '' : r.thamChieu;
            const x = r.doiTuongId ? dm.doiTuong.find(d => d.loai === r.doiTuongLoai && d.id === r.doiTuongId) : null;
            if (x) chonDoiTuong(x); else { oDtMa.value = ''; oDtTen.value = r.doiTuong || ''; oDtTen.readOnly = false; }
            f('diaChi').value = r.diaChi || f('diaChi').value;
            chonVc(nvTheoId(r.nguoiVanChuyenId) ?? null);
            r.chiTiet.forEach(c => themDong(nhanBan ? { ...c, donGia: undefined, thanhTien: undefined } : c));
        } else {
            f('ngay').value = homNay(); f('gio').value = gioIso();
            chonDoiTuong(null); oDtTen.value = ''; chonVc(null);
            themDong();
        }
        if (!thanDong.rows.length) themDong();
        f('ngay').max = homNay();
        apCheDo();
        window.EnkaPopup.mo(tenHop);
        delete form.dataset.daThayDoi;
        if (che === 'them' || nhanBan) {
            try { soGoiY = (await getJson(`/Kho/SoMoi?loai=${encodeURIComponent(loai)}`)).soPhieu; f('soPhieu').value = soGoiY; } catch { }
            delete form.dataset.daThayDoi;
            if (nhanBan) form.dataset.daThayDoi = 'true';
        }
        if (laSua()) setTimeout(() => o(thanDong.rows[0], 'ma').focus(), 60);
    }
    function apCheDo() {
        const sua = laSua(), xem = !sua;
        const tenLoai = loai === 'Nhập' ? 'phiếu nhập kho' : loai === 'Chuyển' ? 'phiếu chuyển kho' : 'phiếu xuất kho';
        $('#tieu-de-' + tenHop).textContent = cheDo === 'xem' ? `${tenLoai[0].toUpperCase()}${tenLoai.slice(1)} ${phieu?.so ?? ''}` : cheDo === 'sua' ? `Sửa ${tenLoai} ${phieu.so}` : `Thêm ${tenLoai}`;
        form.querySelectorAll('input, select').forEach(x => { if (!x.closest('.mh-thanh-cong-cu') && x.type !== 'file') x.disabled = xem; });
        $$('[data-khp-vc-ten], tbody [data-o="ten"], tbody [data-o="dg"], tbody [data-o="tt"]', form).forEach(x => { x.disabled = false; });
        // Phiếu xuất kho bán hàng tự động: không đổi loại.
        if (sua && phieu?.tuDong && cheDo === 'sua') f('loaiChungTu').disabled = true;
        const vt = viTriDanhSach();
        $('[data-khp-truoc]', form).disabled = !xem || vt <= 0;
        $('[data-khp-sau]', form).disabled = !xem || vt < 0 || vt >= dongKhop.length - 1;
        $('[data-khp-them]', form).disabled = sua || loai === 'Nhập';
        $('[data-khp-sua]', form).disabled = sua || !phieu || phieu.chiXem;
        $('[data-khp-cat]', form).disabled = xem;
        $('[data-khp-cat-menu] summary', form).classList.toggle('mh-tat', xem);
        $('[data-khp-cat-menu]', form).open = false;
        $('[data-khp-xoa]', form).disabled = sua || !phieu || !phieu.coTheXoa;
        $('[data-khp-hoan]', form).disabled = xem;
        $('[data-khp-in]', form).disabled = sua || !phieu;
        $('[data-khp-nhap-khau]', form).disabled = xem;
        $('[data-khp-xuat-khau]', form).disabled = !phieu || cheDo === 'nhan-ban';
        $('[data-khp-them-dong]', form).hidden = $('[data-khp-xoa-dong]', form).hidden = xem;
        $$('[data-khp-goi-y-sua]', form).forEach(x => { x.hidden = xem; });
        $$('[data-khp-xoa-1]', form).forEach(b => { b.hidden = xem; });
        $('[data-khp-tu-dong]', form).hidden = !phieu?.tuDong || cheDo === 'nhan-ban';
        const nguoiLap = $('[data-khp-nguoi-lap]', form);
        nguoiLap.hidden = !(phieu && (cheDo === 'xem' || cheDo === 'sua') && phieu.nguoiLap);
        nguoiLap.textContent = phieu?.nguoiLap ? `Người lập: ${phieu.nguoiLap}` : '';
        apLoai(); veTep(); veChuY();
        [...thanDong.rows].forEach(capNhatDong);
    }
    function veChuY() {
        const p = $('[data-khp-chu-y]', form), ds = [];
        if (phieu?.chiXem && cheDo === 'xem') ds.push(`Phiếu chỉ xem ở đây; sửa / xóa tại ${phieu.noiSua || 'nơi lập phiếu'}.`);
        if (phieu?.soDongMon > 0 && cheDo !== 'nhan-ban') ds.push(`Phiếu gắn với ${phieu.soDongMon} dòng món đã bán; xóa phiếu thì các món trở lại "chưa xuất kho".`);
        if (laSua() && chiTietDonIds.length) ds.push(`Phiếu sẽ đánh dấu ${chiTietDonIds.length} dòng món đã bán là đã xuất kho.`);
        if (laSua() && loai !== 'Nhập') ds.push('Đơn giá, thành tiền là giá vốn bình quân tạm tính; khi cất hệ thống tính lại theo ngày giờ phiếu.');
        p.hidden = !ds.length; p.textContent = ds.join(' ');
    }
    const viTriDanhSach = () => phieu && cheDo === 'xem' ? dongKhop.findIndex(tr => Number(tr.dataset.id) === phieu.id) : -1;
    function chuyenPhieu(buoc) {
        const tr = dongKhop[viTriDanhSach() + buoc];
        if (!tr) return;
        phanTrang.denDong(tr); chon(tr);
        moPhieu(dongChon, 'xem');
    }
    $('[data-khp-truoc]', form).addEventListener('click', () => chuyenPhieu(-1));
    $('[data-khp-sau]', form).addEventListener('click', () => chuyenPhieu(1));
    $('[data-khp-them]', form).addEventListener('click', () => moPhieu(null, 'them'));
    $('[data-khp-sua]', form).addEventListener('click', () => { if (phieu && !phieu.chiXem) moPhieu(phieu, 'sua'); });
    $('[data-khp-xoa]', form).addEventListener('click', () => { if (phieu) xoaPhieu(phieu, () => { delete form.dataset.daThayDoi; window.EnkaPopup.dong(tenHop); }); });
    $('[data-khp-in]', form).addEventListener('click', () => { if (phieu) window.open(`/Kho/In/${phieu.id}`, '_blank'); });
    $('[data-khp-xuat-khau]', form).addEventListener('click', () => {
        if (!phieu) { thongBao('Cất phiếu trước khi xuất khẩu.', 'loi'); return; }
        const d = ngayIso(phieu.ngay);
        location.href = `/Kho/XuatExcel?the=${loai === 'Chuyển' ? 'chuyen' : loai === 'Nhập' ? 'nhap' : 'xuat'}&tuNgay=${d}&denNgay=${d}`;
    });
    $('[data-khp-hoan]', form).addEventListener('click', () => {
        const lam = () => { delete form.dataset.daThayDoi; if (phieu && cheDo === 'sua') moPhieu(phieu, 'xem'); else window.EnkaPopup.dong(tenHop); };
        if (form.dataset.daThayDoi === 'true') window.moXacNhanNghiepVu('Bỏ các thay đổi chưa cất của phiếu này?', lam); else lam();
    });
    document.addEventListener('click', e => { const m = $('[data-khp-cat-menu]', form); if (m.open && !e.target.closest('[data-khp-cat-menu]')) m.open = false; });
    $('[data-khp-cat-menu] summary', form).addEventListener('click', e => { if (!laSua()) e.preventDefault(); });
    form.addEventListener('input', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    form.addEventListener('change', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    form.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches('input') && !thanDong.contains(e.target)) e.preventDefault(); });

    // ----- Kiểm tra + cất -----
    function baoLoi(nd, oLoi) {
        thongBao(nd, 'loi');
        if (oLoi) { oLoi.classList.add('co-loi'); oLoi.focus(); }
        return null;
    }
    function docPhieu() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const chuyen = loai === 'Chuyển';
        if (!f('ngay').value) return baoLoi(`Ngày ${chuyen ? 'chuyển' : 'xuất'} là bắt buộc.`, f('ngay'));
        if (!f('gio').value) return baoLoi('Giờ của phiếu là bắt buộc.', f('gio'));
        const ngay = `${f('ngay').value}T${f('gio').value}:00`;
        if (new Date(ngay) > new Date(Date.now() + 5 * 60000)) return baoLoi(`Ngày giờ ${chuyen ? 'chuyển' : 'xuất'} không được ở tương lai.`, f('gio'));
        const soPhieu = f('soPhieu').value.trim().toUpperCase();
        if (!soPhieu) return baoLoi('Số phiếu là bắt buộc.', f('soPhieu'));
        if (!(cheDo === 'sua' && soPhieu === phieu?.so) && !/^[A-Z0-9_./-]{1,20}$/.test(soPhieu)) return baoLoi('Số phiếu chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', f('soPhieu'));
        if (!chuyen && oDtMa.value.trim() && !dt) return baoLoi(`Không có đối tượng mã "${oDtMa.value.trim()}".`, oDtMa);
        if (chuyen && oVcMa.value.trim() && !vcId) return baoLoi(`Không có nhân viên mã "${oVcMa.value.trim()}".`, oVcMa);
        const huy = !chuyen && f('loaiChungTu').value === 'Hủy nguyên vật liệu';
        if (huy && !f('lyDo').value) return baoLoi('Hủy nguyên vật liệu: chọn lý do hủy.', f('lyDo'));
        const dong = [];
        for (const [i, tr] of [...thanDong.rows].entries()) {
            const ma = o(tr, 'ma').value.trim(), id = Number(tr.dataset.nvlId);
            const sl = docSo(o(tr, 'sl').value);
            if (!ma && !id && !sl) continue;
            if (!id) return baoLoi(`Dòng ${i + 1}: chọn nguyên vật liệu trong danh sách gợi ý.`, o(tr, 'ma'));
            if (!tr.dataset.khoId) return baoLoi(`Dòng ${i + 1}: chọn ${chuyen ? 'kho xuất' : 'kho'}.`, o(tr, 'kho'));
            if (chuyen && !tr.dataset.khoNhapId) return baoLoi(`Dòng ${i + 1}: chọn kho nhập.`, o(tr, 'khoNhap'));
            if (chuyen && tr.dataset.khoNhapId === tr.dataset.khoId) return baoLoi(`Dòng ${i + 1}: kho nhập phải khác kho xuất.`, o(tr, 'khoNhap'));
            if (Number.isNaN(sl) || sl <= 0) return baoLoi(`Dòng ${i + 1}: số lượng phải lớn hơn 0.`, o(tr, 'sl'));
            dong.push({ nvlId: id, khoId: Number(tr.dataset.khoId), khoNhapId: chuyen ? Number(tr.dataset.khoNhapId) : null, donVi: o(tr, 'dvt').value, soLuong: sl,
                hanSuDung: o(tr, 'hsd')?.value || null, ghiChu: o(tr, 'gc').value.trim() });
        }
        if (!dong.length) return baoLoi(`${chuyen ? 'Phiếu chuyển kho' : 'Phiếu xuất kho'} cần ít nhất một dòng nguyên vật liệu.`, o(thanDong.rows[0], 'ma'));
        return {
            id: cheDo === 'sua' ? phieu.id : 0, loai, loaiChungTu: chuyen ? null : f('loaiChungTu').value, lyDo: huy ? f('lyDo').value : null,
            ngay, soPhieu, doiTuongLoai: dt?.loai ?? null, doiTuongId: dt?.id ?? null, doiTuong: chuyen ? null : oDtTen.value.trim(),
            diaChi: chuyen ? null : f('diaChi').value.trim(), dienGiai: f('dienGiai').value.trim(), thamChieu: f('thamChieu').value.trim(),
            nguoiVanChuyenId: chuyen ? vcId : null, dong, chiTietDonIds: laBanHang() ? chiTietDonIds : [], tepXoa, dongYThieuTon: false
        };
    }
    async function guiPhieu(p, vaThem) {
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify(p));
        tepMoi.forEach(t => fd.append('tep', t, t.name));
        window.EnkaUtil?.hienThiDangTai?.('Đang cất phiếu...');
        let ph, kq;
        try { ({ ph, kq } = await postForm('/Kho/Luu', fd)); } finally { anDangTai(); }
        // Thiếu tồn + bật cảnh báo: máy chủ chưa lưu, trả câu hỏi Có/Không; Có thì gửi lại kèm đồng ý.
        if (ph.ok && kq.xacNhan) { window.moXacNhanNghiepVu(kq.thongBao, () => guiPhieu({ ...p, dongYThieuTon: true }, vaThem)); return; }
        if (!ph.ok) { thongBao(kq.thongBao || 'Không cất được phiếu.', 'loi'); return; }
        delete form.dataset.daThayDoi;
        thongBao(kq.thongBao, 'thanh-cong');
        window.EnkaPopup.dong(tenHop);
        await napDanhMuc();
        await layPhieu(kq.id);
        if (vaThem) moPhieu(null, 'them');
    }
    form.addEventListener('submit', e => {
        e.preventDefault();
        const daXacNhan = form.dataset.daXacNhan === '1';
        delete form.dataset.daXacNhan;
        $('[data-khp-cat-menu]', form).open = false;
        if (!laSua()) return;
        const p = docPhieu();
        if (!p) return;
        const vaThem = e.submitter?.value === 'true';
        if (daXacNhan) { guiPhieu(p, vaThem); return; }
        const ten = loai === 'Chuyển' ? 'phiếu chuyển kho' : 'phiếu xuất kho';
        let cau = `${p.id ? 'Lưu thay đổi' : 'Thêm'} ${ten} ${p.soPhieu}`;
        if (loai === 'Xuất') cau += ` (${p.loaiChungTu}${p.lyDo ? ' – ' + p.lyDo : ''})`;
        cau += `: ${p.dong.length} dòng nguyên vật liệu`;
        if (p.chiTietDonIds.length) cau += `, đánh dấu ${p.chiTietDonIds.length} dòng món đã bán là đã xuất kho`;
        cau += (vaThem ? ' rồi thêm phiếu tiếp theo' : '') + '?';
        window.moXacNhanNghiepVu(cau, () => guiPhieu(p, vaThem));
    });

    // ===================== CHỌN MÓN ĐÃ BÁN (2 bước) =====================
    const hopCm = document.getElementById('hop-chon-mon');
    const kcm = $('[data-kcm]', hopCm);
    const kcmKy = $('[data-kcm-ky]', kcm), kcmTu = $('[data-kcm-tu]', kcm), kcmDen = $('[data-kcm-den]', kcm);
    let dsMon = [], ketQuaNvl = null;
    function kcmApKy() { const k = window.EnkaKy.tinh(kcmKy.value); if (k) { kcmTu.value = window.EnkaKy.iso(k[0]); kcmDen.value = window.EnkaKy.iso(k[1]); } }
    kcmKy.addEventListener('change', () => { kcmApKy(); kcmLay(); });
    [kcmTu, kcmDen].forEach(x => x.addEventListener('change', () => { kcmKy.value = 'Khac'; }));
    function kcmBuoc(n) {
        $$('[data-kcm-buoc]', kcm).forEach(li => li.classList.toggle('dang-chon', Number(li.dataset.kcmBuoc) === n));
        $$('[data-kcm-trang]', kcm).forEach(t => { t.hidden = Number(t.dataset.kcmTrang) !== n; });
        $('[data-kcm-quay-lai]', kcm).hidden = $('[data-kcm-dong-y]', kcm).hidden = n === 1;
        $('[data-kcm-tiep]', kcm).hidden = n === 2;
    }
    async function kcmLay() {
        if (!kcmTu.value || !kcmDen.value || kcmTu.value > kcmDen.value) { thongBao('Chọn Từ ngày – Đến ngày hợp lệ.', 'loi'); return; }
        const than = $('[data-kcm-mon]', kcm);
        than.innerHTML = '<tr><td colspan="5" class="qt-trong-nho">Đang lấy dữ liệu...</td></tr>';
        try {
            dsMon = (await getJson(`/Kho/MonDaBan?tuNgay=${kcmTu.value}&denNgay=${kcmDen.value}`)).dong;
            than.innerHTML = dsMon.map(m => `<tr><td class="cot-x"><input type="checkbox" data-kcm-chon="${maHoa(m.khoa)}" checked aria-label="Chọn ${maHoa(m.ten)}" /></td>
                <td class="cot-ngay">${ngayVn(m.ngay)}</td><td>${maHoa(m.ten)}</td><td>${maHoa(m.donVi)}</td><td class="cot-tien">${so(m.soLuong)}</td></tr>`).join('')
                || '<tr><td colspan="5" class="qt-trong-nho">Không có món đã bán chưa xuất kho trong kỳ đã chọn.</td></tr>';
            $('[data-kcm-tat-ca]', kcm).checked = dsMon.length > 0;
        } catch (loi) { than.innerHTML = `<tr><td colspan="5" class="qt-trong-nho">${maHoa(loi.message)}</td></tr>`; thongBao(loi.message, 'loi'); }
    }
    $('[data-kcm-lay]', kcm).addEventListener('click', kcmLay);
    $('[data-kcm-tat-ca]', kcm).addEventListener('change', e => $$('[data-kcm-chon]', kcm).forEach(x => { x.checked = e.target.checked; }));
    $('[data-kcm-mon]', kcm).addEventListener('change', () => { const ds = $$('[data-kcm-chon]', kcm); $('[data-kcm-tat-ca]', kcm).checked = ds.length > 0 && ds.every(x => x.checked); });
    $('[data-kcm-tiep]', kcm).addEventListener('click', async () => {
        const khoa = $$('[data-kcm-chon]:checked', kcm).map(x => x.dataset.kcmChon);
        if (!khoa.length) { thongBao('Hãy chọn ít nhất một món đã bán.', 'loi'); return; }
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify({ tuNgay: kcmTu.value, denNgay: kcmDen.value, khoa }));
        const { ph, kq } = await postForm('/Kho/TinhNvl', fd);
        if (!ph.ok) { thongBao(kq.thongBao || 'Không tính được nguyên vật liệu.', 'loi'); return; }
        ketQuaNvl = kq;
        $('[data-kcm-nvl]', kcm).innerHTML = kq.dong.map(n => `<tr><td class="cot-so-ct">${maHoa(n.ma)}</td><td>${maHoa(n.ten)}</td><td>${maHoa(n.donVi)}</td><td class="cot-tien">${so(n.soLuong)}</td></tr>`).join('')
            || '<tr><td colspan="4" class="qt-trong-nho">Không có nguyên vật liệu.</td></tr>';
        const chuY = $('[data-kcm-chu-y]', kcm);
        chuY.hidden = !kq.soMonKhongDinhLuong;
        chuY.textContent = kq.soMonKhongDinhLuong ? `${kq.soMonKhongDinhLuong} món chưa có định lượng nguyên vật liệu nên không tính được (khai báo ở Danh mục › Thực đơn › Định lượng).` : '';
        kcmBuoc(2);
    });
    $('[data-kcm-quay-lai]', kcm).addEventListener('click', () => kcmBuoc(1));
    $('[data-kcm-dong-y]', kcm).addEventListener('click', () => {
        if (!ketQuaNvl || !ketQuaNvl.dong.length) {
            window.moXacNhanNghiepVu('Không có nguyên vật liệu.', () => { });
            return;
        }
        // Thay các dòng trống / toàn bộ lưới bằng nguyên vật liệu tính được (như CUKCUK), kho = kho ngầm định của NVL.
        const coDong = [...thanDong.rows].some(tr => tr.dataset.nvlId);
        const lam = () => {
            thanDong.innerHTML = '';
            ketQuaNvl.dong.forEach(n => themDong({ nvlId: n.nvlId, soLuong: n.soLuong }));
            chiTietDonIds = ketQuaNvl.chiTietDonIds;
            form.dataset.daThayDoi = 'true';
            if (!f('dienGiai').value.trim()) f('dienGiai').value = `Xuất kho bán hàng từ ${ngayVn(kcmTu.value)} đến ${ngayVn(kcmDen.value)}`;
            window.EnkaPopup.dong('hop-chon-mon');
            veChuY();
            thongBao(`Đã đưa ${ketQuaNvl.dong.length} nguyên vật liệu vào phiếu. Bấm Cất để trừ kho.`, 'thanh-cong');
        };
        if (coDong) window.moXacNhanNghiepVu('Thay các dòng chi tiết hiện có bằng nguyên vật liệu tính từ món đã bán?', lam); else lam();
    });
    $('[data-khp-chon-mon]', form).addEventListener('click', () => {
        if (!laSua()) return;
        kcmKy.value = 'HomNay'; kcmApKy(); kcmBuoc(1); ketQuaNvl = null;
        $('[data-kcm-mon]', kcm).innerHTML = '<tr><td colspan="5" class="qt-trong-nho">Chọn kỳ rồi bấm Lấy dữ liệu.</td></tr>';
        window.EnkaPopup.mo('hop-chon-mon');
    });

    // ===================== NHẬP KHẨU CHI TIẾT =====================
    const knk = $('[data-knk-form]');
    $('[data-knk-mau]', knk).addEventListener('click', e => { e.preventDefault(); location.href = `/Kho/MauNhapKhau?loai=${encodeURIComponent(loai)}`; });
    $('[data-knk-tep]', knk).addEventListener('change', e => { $('[data-knk-ten-tep]', knk).textContent = e.target.files[0]?.name || 'Chưa chọn tệp.'; });
    $('[data-khp-nhap-khau]', form).addEventListener('click', () => {
        if (!laSua()) return;
        $('[data-knk-tep]', knk).value = ''; $('[data-knk-ten-tep]', knk).textContent = 'Chưa chọn tệp.';
        $('[data-knk-loi]', knk).hidden = true;
        document.getElementById('tieu-de-hop-nhap-khau-kho').textContent = loai === 'Chuyển' ? 'Nhập khẩu chi tiết phiếu chuyển kho' : 'Nhập khẩu chi tiết phiếu xuất kho';
        window.EnkaPopup.mo('hop-nhap-khau-kho');
    });
    $('[data-knk-doc]', knk).addEventListener('click', async () => {
        const tepX = $('[data-knk-tep]', knk).files[0];
        if (!tepX) { thongBao('Chọn tệp Excel trước.', 'loi'); return; }
        const fd = new FormData(); fd.append('tepExcel', tepX); fd.append('loai', loai);
        window.EnkaUtil?.hienThiDangTai?.('Đang đọc tệp...');
        let ph, kq;
        try { ({ ph, kq } = await postForm('/Kho/NhapKhau', fd)); } finally { anDangTai(); }
        if (!ph.ok) { thongBao(kq.thongBao || 'Không đọc được tệp.', 'loi'); return; }
        const ul = $('[data-knk-loi]', knk);
        ul.hidden = !kq.soLoi;
        ul.innerHTML = (kq.loi || []).map(x => `<li>${maHoa(x)}</li>`).join('') + (kq.soLoi > 20 ? `<li>… và ${kq.soLoi - 20} lỗi khác.</li>` : '');
        if (!kq.dong.length) { thongBao('Không có dòng hợp lệ để thêm vào phiếu.', 'loi'); return; }
        if ($('[data-knk-thay]', knk).checked) thanDong.innerHTML = '';
        else [...thanDong.rows].filter(tr => !tr.dataset.nvlId && !o(tr, 'ma').value.trim()).forEach(tr => tr.remove());
        kq.dong.forEach(d => themDong(d));
        form.dataset.daThayDoi = 'true';
        thongBao(`Đã thêm ${kq.dong.length} dòng vào phiếu${kq.soLoi ? `, ${kq.soLoi} dòng lỗi (xem danh sách)` : ''}.`, kq.soLoi ? 'thong-tin' : 'thanh-cong');
        if (!kq.soLoi) window.EnkaPopup.dong('hop-nhap-khau-kho');
    });

    // ===================== KHỞI ĐỘNG =====================
    chonThe(the, false);
})();
