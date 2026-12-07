/* ===========================================================================
   ENKANOMIYA - KHO › KIỂM KÊ KHO (kiểu CUKCUK)
   - Thẻ "Kiểm kê kho" của trang Kho: lọc kỳ, lưới (Ngày · Số phiếu KK · Kiểm kê kho · Diễn giải · Trạng thái) có hàng lọc,
     phân trang, khung Chi tiết (Số lượng / Giá trị theo sổ – kiểm kê – chênh lệch, Nguyên nhân, Xử lý).
   - Thêm: popup nhỏ chọn Kiểm kê kho (ô chọn dạng bảng Mã | Tên) + Kiểm kê đến ngày → Đồng ý mở biên bản.
   - Biên bản: chọn NVL thì Theo sổ tự điền (tồn của kho đến hết ngày), Kiểm kê mặc định = Theo sổ, người kiểm sửa theo số đếm;
     Chênh lệch, Giá trị, hướng Xử lý (thiếu → Xuất kho, thừa → Nhập kho) tự tính. Thẻ Thành viên tham gia. Xuất / Nhập khẩu Excel.
   - Cất xong bấm Xử lý: máy chủ sinh phiếu "Xuất kho kiểm kê" / "Nhập kho kiểm kê", biên bản hiện mộc ĐÃ XỬ LÝ.
     Đã xử lý thì không sửa / xóa: phải xóa phiếu xử lý ở thẻ Xuất kho / Nhập kho trước (thông báo ghi rõ phiếu nào).
   Mọi thao tác lưu / xóa / xử lý đều qua popup xác nhận; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-kk]');
    if (!goc) return;
    const dl = JSON.parse(document.getElementById('du-lieu-kho').textContent);
    const dm = dl.dm;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vnTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const vnSo = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 3 });
    const tien = n => vnTien.format(Math.round(Number(n) || 0));
    const so = n => vnSo.format(Number(n) || 0);
    function docSo(s) {
        let t = String(s ?? '').replace(/\s/g, '');
        if (!t) return NaN;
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
    const anDangTai = () => { if (window.EnkaUtil?.anDangTai) window.EnkaUtil.anDangTai(); else { const lop = document.getElementById('lop-tai-du-lieu'); if (lop) lop.hidden = true; } };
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
    async function napDanhMuc() { try { Object.assign(dm, await getJson('/Kho/DanhMuc')); } catch (loi) { thongBao(loi.message, 'loi'); } }
    const lopTrangThai = t => t === 'Đã xử lý' ? 'kk-tt-da' : t === 'Chưa xử lý' ? 'kk-tt-chua' : 'kk-tt-khong';
    const lopAm = n => Number(n) < 0 ? ' kk-am' : '';
    // Câu chặn sửa / xóa biên bản đã xử lý (giống máy chủ – KiemKeKhoUtil.CauDaXuLy).
    const cauDaXuLy = (r, viec) => `Phiếu kiểm kê ${r.so} đã xử lý. Hãy xóa ${r.phieuXuLy.map(p => `phiếu ${p.loai === 'Nhập' ? 'nhập' : 'xuất'} kho ${p.so} (Kho › ${p.loai === 'Nhập' ? 'Nhập kho' : 'Xuất kho'})`).join(' và ')} trước rồi mới ${viec} được.`;

    // ===================== DANH SÁCH =====================
    const oKy = $('[data-kk-ky]'), oTu = $('[data-kk-tu]'), oDen = $('[data-kk-den]');
    function apKy() { const k = window.EnkaKy.tinh(oKy.value); if (k) { oTu.value = window.EnkaKy.iso(k[0]); oDen.value = window.EnkaKy.iso(k[1]); } }
    apKy();
    oKy.addEventListener('change', () => { apKy(); layDs(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));
    const than = $('[data-kk-than]'), trong = $('[data-kk-trong]');
    let ds = [], dongChon = null, dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-kk-phan-trang]'), { layDong: () => dongKhop, donVi: 'biên bản', khiNap: () => layDs() });
    const nut = s => $(`[data-kk-${s}]`);

    async function layDs(chonId) {
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); return; }
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            ds = (await getJson(`/KiemKeKho/DuLieu?tuNgay=${oTu.value}&denNgay=${oDen.value}`)).dong;
            const oKho = $('[data-kk-loc="kho"]'), giu = oKho.value;
            oKho.innerHTML = '<option value="">Tất cả</option>' + [...new Set(ds.map(r => r.kho))].sort().map(x => `<option>${maHoa(x)}</option>`).join('');
            oKho.value = [...oKho.options].some(o => o.value === giu) ? giu : '';
            veBang(chonId);
        } catch (loi) { ds = []; veBang(); trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }
    function khop(r) {
        return $$('[data-kk-loc]').every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.kkLoc;
            if (cot === 'ngay') return ngayIso(r.ngay) === v;
            if (cot === 'kho' || cot === 'trangThai') return r[cot] === v;
            return khopChu(String(r[cot] ?? ''), v);
        });
    }
    function veBang(chonId) {
        than.innerHTML = ds.map(r => `<tr data-id="${r.id}" tabindex="0">
            <td class="cot-ngay">${ngayVn(r.ngay)}</td><td class="cot-so-ct">${maHoa(r.so)}</td><td>${maHoa(r.kho)}</td>
            <td class="cot-ly-do enka-o-gon">${maHoa(r.mucDich)}</td><td><span class="kk-tt ${lopTrangThai(r.trangThai)}">${maHoa(r.trangThai)}</span></td></tr>`).join('');
        const tatCa = [...than.rows];
        dongKhop = tatCa.filter(tr => khop(ds.find(r => r.id === Number(tr.dataset.id))));
        tatCa.forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        trong.hidden = dongKhop.length > 0;
        trong.textContent = ds.length ? 'Không có biên bản phù hợp bộ lọc.' : 'Không có biên bản kiểm kê trong kỳ đã chọn.';
        $('[data-kk-dem]').textContent = `${dongKhop.length} biên bản`;
        phanTrang.veLaiTuDau();
        const tr = chonId ? than.querySelector(`tr[data-id="${chonId}"]`) : null;
        if (tr && dongKhop.includes(tr)) { phanTrang.denDong(tr); chon(tr); tr.scrollIntoView({ block: 'nearest' }); } else chon(null);
    }
    $$('[data-kk-loc]').forEach(o => o.addEventListener(o.tagName === 'SELECT' || o.type === 'date' ? 'change' : 'input', () => veBang(dongChon?.id)));
    function chon(tr) {
        $$('tr.enka-dong-duoc-chon', than).forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr ? ds.find(r => r.id === Number(tr.dataset.id)) : null;
        tr?.classList.add('enka-dong-duoc-chon');
        nut('xem').disabled = nut('in').disabled = nut('sua').disabled = nut('xoa').disabled = !dongChon;
        nut('sua').title = nut('xoa').title = dongChon?.daXuLy ? 'Đã xử lý: xóa phiếu xử lý ở thẻ Xuất kho / Nhập kho trước rồi mới sửa / xóa.' : '';
        const ct = $('[data-kk-ct]');
        if (!dongChon) { ct.innerHTML = '<tr><td colspan="12" class="qt-trong-nho">Chọn một biên bản để xem chi tiết.</td></tr>'; return; }
        ct.innerHTML = dongChon.chiTiet.map(c => `<tr><td>${maHoa(c.ma)}</td><td>${maHoa(c.ten)}</td><td>${maHoa(c.nhom)}</td><td>${maHoa(c.donVi)}</td>
            <td class="cot-tien${lopAm(c.theoSo)}">${so(c.theoSo)}</td><td class="cot-tien">${so(c.kiemKe)}</td><td class="cot-tien${lopAm(c.chenhLech)}">${so(c.chenhLech)}</td>
            <td class="cot-tien${lopAm(c.giaTriTheoSo)}">${tien(c.giaTriTheoSo)}</td><td class="cot-tien">${tien(c.giaTriKiemKe)}</td><td class="cot-tien${lopAm(c.giaTriChenhLech)}">${tien(c.giaTriChenhLech)}</td>
            <td>${maHoa(c.nguyenNhan)}</td><td>${maHoa(c.xuLy)}</td></tr>`).join('')
            || '<tr><td colspan="12" class="qt-trong-nho">Biên bản chưa có dòng nào.</td></tr>';
    }
    than.addEventListener('click', e => { const tr = e.target.closest('tr[data-id]'); if (tr) chon(tr); });
    than.addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-id]'); if (tr) { chon(tr); moBienBan(dongChon, 'xem'); } });
    than.addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-id]');
        if (!tr) return;
        if (e.key === 'Enter') { chon(tr); moBienBan(dongChon, 'xem'); }
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            const i = dongKhop.indexOf(tr), k = dongKhop[i + (e.key === 'ArrowDown' ? 1 : -1)];
            if (k) { phanTrang.denDong(k); chon(k); k.focus(); }
        }
    });
    nut('lay').addEventListener('click', () => layDs(dongChon?.id));
    nut('nap').addEventListener('click', async () => { await napDanhMuc(); layDs(dongChon?.id); });
    nut('them').addEventListener('click', () => moChonKho());
    nut('xem').addEventListener('click', () => dongChon && moBienBan(dongChon, 'xem'));
    nut('sua').addEventListener('click', () => {
        if (!dongChon) return;
        if (dongChon.daXuLy) { thongBao(cauDaXuLy(dongChon, 'sửa'), 'loi'); return; }
        moBienBan(dongChon, 'sua');
    });
    nut('xoa').addEventListener('click', () => dongChon && xoaBienBan(dongChon));
    nut('in').addEventListener('click', () => dongChon && window.open(`/KiemKeKho/In/${dongChon.id}`, '_blank'));

    function xoaBienBan(r, sauKhiXoa) {
        if (r.daXuLy) { thongBao(cauDaXuLy(r, 'xóa'), 'loi'); return; }
        let cau = `Bạn có chắc chắn muốn xóa biên bản kiểm kê <<${r.so}>> (kho ${r.kho}, ${r.chiTiet.length} nguyên vật liệu) không?`;
        if (r.tep.length) cau += ` Sẽ xóa luôn ${r.tep.length} tài liệu đính kèm.`;
        window.moXacNhanNghiepVu(cau, async () => {
            const fd = new FormData(); fd.append('id', r.id);
            const { ph, kq } = await postForm('/KiemKeKho/Xoa', fd);
            if (!ph.ok) { thongBao(kq.thongBao || 'Không xóa được biên bản kiểm kê.', 'loi'); return; }
            thongBao(kq.thongBao, 'thanh-cong');
            sauKhiXoa?.();
            layDs();
        });
    }

    // Chọn thẻ Kiểm kê (kho.js phát sự kiện) → tải lại: trạng thái đổi khi xóa phiếu xử lý ở thẻ Xuất kho / Nhập kho.
    document.addEventListener('kho:the', e => { if (e.detail.the === 'kiem-ke') layDs(dongChon?.id); });
    if (!goc.hidden) layDs();

    // ===================== BƯỚC 1: CHỌN KHO + KIỂM KÊ ĐẾN NGÀY =====================
    const formChon = $('[data-kkc-form]'), oChonKho = $('[data-kkc-kho]'), oChonNgay = $('[data-kkc-den-ngay]');
    let khoChon = null;
    window.EnkaOChon.gan(oChonKho, {
        layDs: () => dm.kho.filter(x => !x.ngung),
        cot: [{ ten: 'Mã', lay: x => x.ma, rong: '110px' }, { ten: 'Tên', lay: x => x.ten, rong: '220px' }],
        chuoi: x => x.ten,
        khiChon: x => { khoChon = x; oChonKho.classList.remove('co-loi'); },
        khiKhongKhop: () => { khoChon = null; }
    });
    oChonKho.addEventListener('input', () => { if (khoChon && oChonKho.value !== khoChon.ten) khoChon = null; });
    function moChonKho() {
        formChon.reset();
        const macDinh = dm.kho.find(x => x.id === dm.khoMacDinh && !x.ngung) ?? dm.kho.find(x => !x.ngung);
        khoChon = macDinh ?? null; oChonKho.value = macDinh?.ten ?? '';
        oChonNgay.value = homNay(); oChonNgay.max = homNay();
        window.EnkaPopup.mo('hop-kk-chon-kho');
        setTimeout(() => { oChonKho.focus(); oChonKho.select(); }, 60);
    }
    formChon.addEventListener('submit', async e => {
        e.preventDefault();
        if (!khoChon) { thongBao('Chọn kho kiểm kê trong danh sách gợi ý.', 'loi'); oChonKho.classList.add('co-loi'); oChonKho.focus(); return; }
        if (!oChonNgay.value) { thongBao('Chọn Kiểm kê đến ngày.', 'loi'); oChonNgay.focus(); return; }
        if (oChonNgay.value > homNay()) { thongBao('Kiểm kê đến ngày không được ở tương lai.', 'loi'); oChonNgay.focus(); return; }
        window.EnkaPopup.dong('hop-kk-chon-kho');
        await moBienBan(null, 'them', { khoId: khoChon.id, kho: khoChon.ten, denNgay: oChonNgay.value });
    });

    // ===================== BIÊN BẢN =====================
    const tenHop = 'hop-kiem-ke';
    const form = $('[data-kk-form]');
    const f = ten => form.elements[ten];
    const thanDong = $('[data-kkp-dong]'), thanTv = $('[data-kkp-tv]');
    let bb = null, cheDo = 'xem', moi = null, theoSo = new Map(), tepMoi = [], tepXoa = [], dongDangChon = null;
    const laSua = () => cheDo === 'them' || cheDo === 'sua';
    const o = (tr, k) => tr.querySelector(`[data-o="${k}"]`);

    async function layTheoSo(khoId, denNgay) {
        theoSo = new Map();
        try { (await getJson(`/KiemKeKho/TheoSo?khoId=${khoId}&denNgay=${denNgay}`)).forEach(x => theoSo.set(x.nvlId, x)); }
        catch (loi) { thongBao(loi.message, 'loi'); }
    }

    // ----- Lưới nguyên vật liệu -----
    function themDong(c) {
        const tr = document.createElement('tr');
        tr.innerHTML = `<td class="kk-c-ma"><input data-o="ma" maxlength="40" aria-label="Mã NVL" autocomplete="off" /></td>
            <td data-o="ten"></td><td data-o="nhom"></td><td data-o="dvt" class="kk-giua"></td>
            <td data-o="ts" class="kk-so"></td><td class="kk-c-so"><input data-o="kk" inputmode="decimal" aria-label="Kiểm kê" /></td><td data-o="cl" class="kk-so"></td>
            <td data-o="gts" class="kk-so"></td><td data-o="gkk" class="kk-so"></td><td data-o="gcl" class="kk-so"></td>
            <td class="kk-c-nn"><input data-o="nn" maxlength="250" aria-label="Nguyên nhân" /></td><td data-o="xl" class="kk-giua"></td>
            <td class="kk-c-x"><button type="button" data-kkp-xoa-1 aria-label="Xóa dòng">×</button></td>`;
        thanDong.appendChild(tr);
        window.EnkaOChon.gan(o(tr, 'ma'), {
            layDs: () => dm.nvl.filter(x => !x.ngung),
            cot: [{ ten: 'Mã', lay: x => x.ma, rong: '110px' }, { ten: 'Tên', lay: x => x.ten, rong: '220px' }, { ten: 'ĐVT', lay: x => x.donVi, rong: '70px' },
                { ten: 'Theo sổ', lay: x => so(theoSo.get(x.id)?.ton ?? 0), rong: '90px' }],
            chuoi: x => x.ma,
            khiChon: x => chonNvl(tr, x),
            khiKhongKhop: chu => { if (chu.trim()) { thongBao(`Không có nguyên vật liệu mã "${chu.trim()}".`, 'loi'); o(tr, 'ma').classList.add('co-loi'); } }
        });
        if (c) {
            tr.dataset.nvlId = c.nvlId; o(tr, 'ma').value = c.ma;
            tr.dataset.theoSo = c.theoSo; tr.dataset.donGia = c.donGia;
            o(tr, 'ten').textContent = c.ten; o(tr, 'nhom').textContent = c.nhom; o(tr, 'dvt').textContent = c.donVi;
            o(tr, 'kk').value = so(c.kiemKe); o(tr, 'nn').value = c.nguyenNhan ?? '';
        }
        tinhDong(tr);
        return tr;
    }
    function chonNvl(tr, x) {
        const trung = [...thanDong.rows].find(k => k !== tr && Number(k.dataset.nvlId) === x.id);
        if (trung) { thongBao(`${x.ma} - ${x.ten} đã có ở dòng ${[...thanDong.rows].indexOf(trung) + 1}.`, 'loi'); o(tr, 'ma').value = tr.dataset.nvlId ? nvlTheoId(tr.dataset.nvlId)?.ma ?? '' : ''; return; }
        const ts = theoSo.get(x.id) ?? { ton: 0, donGia: x.giaVon ?? 0 };
        const doi = Number(tr.dataset.nvlId) !== x.id;
        tr.dataset.nvlId = x.id; tr.dataset.theoSo = ts.ton; tr.dataset.donGia = ts.donGia;
        o(tr, 'ma').classList.remove('co-loi');
        o(tr, 'ten').textContent = x.ten; o(tr, 'nhom').textContent = x.nhom; o(tr, 'dvt').textContent = x.donVi;
        // Kiểm kê mặc định bằng Theo sổ (như CUKCUK), người kiểm sửa lại theo số đếm thực tế.
        if (doi || !o(tr, 'kk').value) o(tr, 'kk').value = so(ts.ton);
        form.dataset.daThayDoi = 'true';
        tinhDong(tr);
        setTimeout(() => { o(tr, 'kk').focus(); o(tr, 'kk').select(); }, 0);
    }
    function tinhDong(tr) {
        const coNvl = !!tr.dataset.nvlId;
        const ts = Number(tr.dataset.theoSo) || 0, dg = Number(tr.dataset.donGia) || 0;
        const kk = docSo(o(tr, 'kk').value);
        const kkHopLe = !Number.isNaN(kk);
        const cl = kkHopLe ? kk - ts : 0;
        const gts = Math.round(ts * dg), gkk = kkHopLe ? Math.round(kk * dg) : 0;
        o(tr, 'ts').textContent = coNvl ? so(ts) : ''; o(tr, 'ts').className = 'kk-so' + lopAm(ts);
        o(tr, 'cl').textContent = coNvl && kkHopLe ? so(cl) : ''; o(tr, 'cl').className = 'kk-so' + lopAm(cl);
        o(tr, 'gts').textContent = coNvl ? tien(gts) : ''; o(tr, 'gts').className = 'kk-so' + lopAm(gts);
        o(tr, 'gkk').textContent = coNvl && kkHopLe ? tien(gkk) : '';
        o(tr, 'gcl').textContent = coNvl && kkHopLe ? tien(gkk - gts) : ''; o(tr, 'gcl').className = 'kk-so' + lopAm(gkk - gts);
        o(tr, 'xl').textContent = coNvl && kkHopLe ? (cl < 0 ? 'Xuất kho' : cl > 0 ? 'Nhập kho' : '') : '';
        veChan();
    }
    function veChan() {
        let ts = 0, kk = 0, gts = 0, gkk = 0;
        [...thanDong.rows].forEach(tr => {
            if (!tr.dataset.nvlId) return;
            const a = Number(tr.dataset.theoSo) || 0, dg = Number(tr.dataset.donGia) || 0, b = docSo(o(tr, 'kk').value);
            ts += a; gts += Math.round(a * dg);
            if (!Number.isNaN(b)) { kk += b; gkk += Math.round(b * dg); }
        });
        $('[data-kkp-chan]').innerHTML = `<td colspan="4">${thanDong.rows.length} dòng</td><td class="kk-so">${so(ts)}</td><td class="kk-so">${so(kk)}</td>
            <td class="kk-so${lopAm(kk - ts)}">${so(kk - ts)}</td><td class="kk-so">${tien(gts)}</td><td class="kk-so">${tien(gkk)}</td><td class="kk-so${lopAm(gkk - gts)}">${tien(gkk - gts)}</td><td colspan="3"></td>`;
    }
    function xoaDong(tr) {
        tr.remove(); dongDangChon = null; form.dataset.daThayDoi = 'true';
        if (!thanDong.rows.length) themDong();
        veChan(); capNhatNutDong();
    }
    function capNhatNutDong() { $('[data-kkp-xoa-dong]', form).disabled = !laSua() || !dongDangChon || !thanDong.contains(dongDangChon); }
    // Ô thông tin chung (mục đích, kết luận, số, ngày…) đổi khi đang thêm/sửa → đóng cửa sổ sẽ hỏi cất (như CUKCUK).
    form.addEventListener('input', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    form.addEventListener('change', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    thanDong.addEventListener('input', e => { const tr = e.target.closest('tr'); if (tr) { form.dataset.daThayDoi = 'true'; if (e.target.dataset.o === 'kk') tinhDong(tr); } });
    thanDong.addEventListener('focusin', e => {
        const tr = e.target.closest('tr');
        $$('tr.kk-dong-chon', thanDong).forEach(x => x.classList.remove('kk-dong-chon'));
        if (tr) { dongDangChon = tr; tr.classList.add('kk-dong-chon'); } capNhatNutDong();
    });
    thanDong.addEventListener('click', e => { if (e.target.closest('[data-kkp-xoa-1]') && laSua()) xoaDong(e.target.closest('tr')); });
    thanDong.addEventListener('focusout', e => {
        if (e.target.dataset.o !== 'kk') return;
        const v = docSo(e.target.value);
        if (e.target.value.trim() && !Number.isNaN(v)) e.target.value = so(v);
    });
    // Enter ở ô Nguyên nhân của dòng cuối thêm dòng mới.
    thanDong.addEventListener('keydown', e => {
        if (e.key !== 'Enter' || e.target.dataset.o !== 'nn' || !laSua()) return;
        e.preventDefault();
        const tr = e.target.closest('tr');
        if (tr === thanDong.rows[thanDong.rows.length - 1]) { const moiTr = themDong(); o(moiTr, 'ma').focus(); }
        else o(tr.nextElementSibling, 'ma')?.focus();
    });
    $('[data-kkp-them-dong]', form).addEventListener('click', () => { const tr = themDong(); o(tr, 'ma').focus(); });

    // ----- Quét mã vạch (util/quet-ma): máy quét USB hoặc camera; mỗi lần quét = đếm thêm 1 đơn vị -----
    // Lần quét đầu của một nguyên vật liệu đặt Kiểm kê = 1 (bắt đầu đếm thực tế, không cộng vào số Theo sổ điền sẵn); các lần sau +1.
    // Chỉ NVL đồng bộ từ Thực đơn (đồ uống đóng chai, mặt hàng khác) mới có mã vạch (lấy theo mã vạch của món).
    function quetMaKiemKe(ma) {
        const x = dm.nvl.find(n => n.maVach === ma && !n.ngung);
        if (!x) { thongBao(`Không có nguyên vật liệu mang mã vạch ${ma}. Chỉ đồ uống đóng chai / mặt hàng khác đồng bộ từ Thực đơn mới có mã vạch.`, 'loi'); return; }
        chonTheBb('nvl');
        let tr = [...thanDong.rows].find(k => Number(k.dataset.nvlId) === x.id);
        if (!tr) {
            tr = [...thanDong.rows].find(k => !k.dataset.nvlId && !o(k, 'ma').value.trim()) ?? themDong();
            o(tr, 'ma').value = x.ma;
            chonNvl(tr, x);
        }
        const dem = tr.dataset.demQuet === '1' ? (docSo(o(tr, 'kk').value) || 0) + 1 : 1;
        tr.dataset.demQuet = '1';
        o(tr, 'kk').value = so(dem);
        tinhDong(tr);
        form.dataset.daThayDoi = 'true';
        tr.scrollIntoView({ block: 'nearest' });
        thongBao(`${x.ma} - ${x.ten}: đã đếm ${so(dem)} ${x.donVi}.`, 'thanh-cong');
    }
    window.EnkaQuetMa?.lang({ dangBat: () => laSua() && !document.getElementById(tenHop)?.hidden, khiQuet: quetMaKiemKe });
    $('[data-kkp-quet-ma]', form)?.addEventListener('click', () => { if (laSua()) window.EnkaQuetMa?.moCamera({ khiQuet: quetMaKiemKe, lienTuc: true }); });
    $('[data-kkp-xoa-dong]', form).addEventListener('click', () => { if (dongDangChon && laSua()) xoaDong(dongDangChon); });

    // ----- Thành viên tham gia -----
    function themTv(t) {
        const tr = document.createElement('tr');
        tr.innerHTML = `<td class="kk-c-stt kk-giua"></td><td><input data-o="ten" maxlength="100" aria-label="Họ và tên" placeholder="Mã / tên nhân viên hoặc họ tên" autocomplete="off" /></td>
            <td><input data-o="cd" maxlength="100" aria-label="Chức danh" /></td><td><input data-o="dd" maxlength="150" aria-label="Đại diện" placeholder="VD Bộ phận kho, Bếp" /></td>
            <td class="kk-c-x"><button type="button" data-kkp-xoa-tv aria-label="Xóa thành viên">×</button></td>`;
        thanTv.appendChild(tr);
        window.EnkaOChon.gan(o(tr, 'ten'), {
            layDs: () => dm.nhanVien.filter(x => x.dangLam),
            cot: [{ ten: 'Mã', lay: x => x.ma, rong: '100px' }, { ten: 'Họ và tên', lay: x => x.ten, rong: '200px' }],
            chuoi: x => x.ten,
            khiChon: x => { tr.dataset.nvId = x.id; form.dataset.daThayDoi = 'true'; },
            khiKhongKhop: () => { delete tr.dataset.nvId; }
        });
        if (t) { o(tr, 'ten').value = t.hoTen; o(tr, 'cd').value = t.chucDanh; o(tr, 'dd').value = t.daiDien; if (t.nhanVienId) tr.dataset.nvId = t.nhanVienId; }
        danhSoTv();
        return tr;
    }
    const danhSoTv = () => [...thanTv.rows].forEach((tr, i) => { tr.cells[0].textContent = i + 1; });
    thanTv.addEventListener('input', e => {
        form.dataset.daThayDoi = 'true';
        const tr = e.target.closest('tr');
        if (e.target.dataset.o === 'ten' && tr?.dataset.nvId && dm.nhanVien.find(x => x.id === Number(tr.dataset.nvId))?.ten !== e.target.value) delete tr.dataset.nvId;
    });
    thanTv.addEventListener('click', e => { if (e.target.closest('[data-kkp-xoa-tv]') && laSua()) { e.target.closest('tr').remove(); danhSoTv(); form.dataset.daThayDoi = 'true'; } });
    $('[data-kkp-them-tv]', form).addEventListener('click', () => { const tr = themTv(); o(tr, 'ten').focus(); });

    // ----- Thẻ Nguyên vật liệu / Thành viên tham gia -----
    function chonTheBb(ten) {
        $$('[data-kkp-the]', form).forEach(b => b.classList.toggle('dang-chon', b.dataset.kkpThe === ten));
        $$('[data-kkp-trang]', form).forEach(t => { t.hidden = t.dataset.kkpTrang !== ten; });
    }
    $$('[data-kkp-the]', form).forEach(b => b.addEventListener('click', () => chonTheBb(b.dataset.kkpThe)));

    // ----- Tài liệu đính kèm -----
    const oTep = $('[data-kkp-tep]', form);
    function veTep() {
        const cu = (bb ? bb.tep : []).filter(t => !tepXoa.includes(t.id));
        const kb = n => n >= 1048576 ? `${(n / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(n / 1024))} KB`;
        $('[data-kkp-ds-tep]', form).innerHTML = cu.map(t => `<li><a href="/KiemKeKho/Tep/${t.id}" target="_blank" rel="noopener">${maHoa(t.ten)}</a> <small>${kb(t.kichThuoc)}</small>
                ${laSua() ? `<button type="button" data-xoa-tep-cu="${t.id}" aria-label="Bỏ tệp">×</button>` : ''}</li>`).join('')
            + tepMoi.map((t, i) => `<li class="mh-tep-moi">${maHoa(t.name)} <small>${kb(t.size)} · chưa cất</small><button type="button" data-xoa-tep-moi="${i}" aria-label="Bỏ tệp">×</button></li>`).join('')
            || (laSua() ? '' : '<li class="mh-tep-trong">Không có tài liệu đính kèm.</li>');
        $('[data-kkp-chon-tep]', form).hidden = !laSua() || cu.length + tepMoi.length >= dl.soTepToiDa;
    }
    oTep.addEventListener('change', () => {
        const coSan = (bb ? bb.tep : []).filter(t => !tepXoa.includes(t.id)).length;
        for (const t of oTep.files) {
            if (coSan + tepMoi.length >= dl.soTepToiDa) { thongBao(`Tối đa ${dl.soTepToiDa} tài liệu đính kèm.`, 'loi'); break; }
            if (!/\.(jpe?g|png|webp|pdf)$/i.test(t.name)) { thongBao(`"${t.name}": chỉ nhận ảnh JPG, PNG, WEBP hoặc PDF.`, 'loi'); continue; }
            if (t.size > 5 * 1024 * 1024) { thongBao(`"${t.name}" lớn hơn 5 MB.`, 'loi'); continue; }
            tepMoi.push(t);
        }
        oTep.value = ''; form.dataset.daThayDoi = 'true'; veTep();
    });
    $('[data-kkp-ds-tep]', form).addEventListener('click', e => {
        const cu = e.target.closest('[data-xoa-tep-cu]'), mo = e.target.closest('[data-xoa-tep-moi]');
        if (cu) tepXoa.push(Number(cu.dataset.xoaTepCu));
        else if (mo) tepMoi.splice(Number(mo.dataset.xoaTepMoi), 1);
        else return;
        form.dataset.daThayDoi = 'true'; veTep();
    });

    // ----- Mở biên bản / chế độ -----
    // r: biên bản có sẵn (xem / sửa); khoi: { khoId, kho, denNgay } khi thêm mới.
    async function moBienBan(r, che, khoi) {
        cheDo = che; bb = r || null; moi = khoi || null; tepMoi = []; tepXoa = []; dongDangChon = null;
        form.reset(); delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        thanDong.innerHTML = ''; thanTv.innerHTML = '';
        chonTheBb('nvl');
        const khoId = bb?.khoId ?? moi.khoId, denNgay = bb ? ngayIso(bb.denNgay) : moi.denNgay;
        $('[data-kkp-kho]', form).value = bb?.kho ?? moi.kho;
        $('[data-kkp-den-ngay]', form).value = ngayVn(denNgay);
        if (laSua()) { window.EnkaUtil?.hienThiDangTai?.('Đang lấy số theo sổ...'); try { await layTheoSo(khoId, denNgay); } finally { anDangTai(); } }
        if (bb) {
            f('mucDich').value = bb.mucDich; f('soPhieu').value = bb.so; f('ngay').value = ngayIso(bb.ngay); f('gio').value = gioIso(bb.ngay);
            f('ketLuan').value = bb.ketLuan;
            bb.chiTiet.forEach(c => {
                // Sửa: Theo sổ lấy lại theo dữ liệu hiện tại (máy chủ cũng tính lại khi cất).
                const ts = che === 'sua' ? theoSo.get(c.nvlId) : null;
                themDong(ts ? { ...c, theoSo: ts.ton, donGia: ts.donGia } : c);
            });
            bb.thanhVien.forEach(t => themTv(t));
        } else {
            f('ngay').value = homNay(); f('gio').value = gioIso();
            themDong();
        }
        if (!thanDong.rows.length) themDong();
        f('ngay').min = denNgay; f('ngay').max = homNay();
        apCheDo();
        window.EnkaPopup.mo(tenHop);
        delete form.dataset.daThayDoi;
        if (che === 'them') {
            try { f('soPhieu').value = (await getJson('/KiemKeKho/SoMoi')).soPhieu; } catch { }
            delete form.dataset.daThayDoi;
            setTimeout(() => f('mucDich').focus(), 60);
        }
    }
    function apCheDo() {
        const sua = laSua(), xem = !sua;
        $('#tieu-de-' + tenHop).textContent = cheDo === 'them' ? 'Thêm kiểm kê kho' : cheDo === 'sua' ? `Sửa kiểm kê kho ${bb.so}` : `Kiểm kê kho ${bb?.so ?? ''}`;
        form.querySelectorAll('input, select, textarea').forEach(x => {
            if (x.closest('.mh-thanh-cong-cu') || x.type === 'file' || x.type === 'checkbox' || x.readOnly) return;
            x.disabled = xem;
        });
        const vt = viTri();
        $('[data-kkp-truoc]', form).disabled = !xem || vt <= 0;
        $('[data-kkp-sau]', form).disabled = !xem || vt < 0 || vt >= dongKhop.length - 1;
        $('[data-kkp-them]', form).disabled = sua;
        $('[data-kkp-sua]', form).disabled = sua || !bb;
        $('[data-kkp-cat]', form).disabled = xem;
        $('[data-kkp-xoa]', form).disabled = sua || !bb;
        $('[data-kkp-hoan]', form).disabled = xem;
        $('[data-kkp-in]', form).disabled = sua || !bb;
        $('[data-kkp-xuat-khau]', form).disabled = sua || !bb;
        $('[data-kkp-nhap-khau]', form).classList.toggle('mh-tat', xem);
        $('[data-kkp-nhap-khau] input', form).disabled = xem;
        $('[data-kkp-them-dong]', form).hidden = $('[data-kkp-xoa-dong]', form).hidden = $('[data-kkp-them-tv]', form).hidden = xem;
        if ($('[data-kkp-quet-ma]', form)) $('[data-kkp-quet-ma]', form).hidden = xem;
        $$('[data-kkp-goi-y-sua]', form).forEach(x => { x.hidden = xem; });
        $$('[data-kkp-xoa-1], [data-kkp-xoa-tv]', form).forEach(b => { b.hidden = xem; });
        // Mộc ĐÃ XỬ LÝ + tham chiếu phiếu xử lý; nút Xử lý chỉ bấm được khi đã cất, có chênh lệch, chưa xử lý.
        const daXuLy = !!bb?.daXuLy;
        $('[data-kkp-moc]', form).hidden = !(xem && daXuLy);
        $('[data-kkp-tham-chieu]', form).innerHTML = bb?.phieuXuLy?.length
            ? bb.phieuXuLy.map(p => `<a href="/Kho/In/${p.id}" target="_blank" rel="noopener" title="Xem phiếu ${p.loai === 'Nhập' ? 'nhập' : 'xuất'} kho">${maHoa(p.so)}</a>`).join(', ')
            : '<span class="kk-nhat">Chưa có (sinh khi bấm Xử lý)</span>';
        const xl = $('[data-kkp-xu-ly]', form);
        xl.disabled = !xem || !bb || daXuLy || bb.trangThai !== 'Chưa xử lý';
        xl.title = !bb ? 'Cất biên bản trước rồi mới Xử lý.' : daXuLy ? 'Biên bản đã xử lý.' : bb.trangThai !== 'Chưa xử lý' ? 'Không có chênh lệch, không cần xử lý.' : sua ? 'Cất trước rồi mới Xử lý.' : '';
        const nl = $('[data-kkp-nguoi-lap]', form);
        nl.hidden = !bb; nl.textContent = bb ? `Người lập: ${bb.nguoiLap} · ${bb.trangThai}` : '';
        veTep(); capNhatNutDong();
    }
    const viTri = () => bb && cheDo === 'xem' ? dongKhop.findIndex(tr => Number(tr.dataset.id) === bb.id) : -1;
    function diChuyen(buoc) {
        const tr = dongKhop[viTri() + buoc];
        if (!tr) return;
        phanTrang.denDong(tr); chon(tr);
        moBienBan(dongChon, 'xem');
    }
    $('[data-kkp-truoc]', form).addEventListener('click', () => diChuyen(-1));
    $('[data-kkp-sau]', form).addEventListener('click', () => diChuyen(1));
    $('[data-kkp-them]', form).addEventListener('click', () => { window.EnkaPopup.dong(tenHop); moChonKho(); });
    $('[data-kkp-sua]', form).addEventListener('click', () => {
        if (!bb) return;
        if (bb.daXuLy) { thongBao(cauDaXuLy(bb, 'sửa'), 'loi'); return; }
        moBienBan(bb, 'sua');
    });
    $('[data-kkp-xoa]', form).addEventListener('click', () => { if (bb) xoaBienBan(bb, () => { delete form.dataset.daThayDoi; window.EnkaPopup.dong(tenHop); }); });
    $('[data-kkp-hoan]', form).addEventListener('click', () => {
        const lam = () => { if (bb) moBienBan(bb, 'xem'); else { delete form.dataset.daThayDoi; window.EnkaPopup.dong(tenHop); } };
        if (form.dataset.daThayDoi === 'true') window.moXacNhanNghiepVu('Bỏ các thay đổi chưa cất?', lam); else lam();
    });
    $('[data-kkp-in]', form).addEventListener('click', () => bb && window.open(`/KiemKeKho/In/${bb.id}`, '_blank'));
    $('[data-kkp-xuat-khau]', form).addEventListener('click', () => { if (bb) location.href = `/KiemKeKho/XuatExcel?id=${bb.id}`; });
    $('[data-kkp-xuat-nvl]', form).addEventListener('click', () => {
        const khoId = bb?.khoId ?? moi?.khoId, denNgay = bb ? ngayIso(bb.denNgay) : moi?.denNgay;
        if (khoId) location.href = `/KiemKeKho/XuatExcel?khoId=${khoId}&denNgay=${denNgay}`;
    });

    // ----- Nhập khẩu: đổ số Kiểm kê (+ Nguyên nhân) theo Mã NVL vào lưới; NVL chưa có dòng thì thêm dòng. -----
    $('[data-kkp-tep-excel]', form).addEventListener('change', async e => {
        const tep = e.target.files[0];
        e.target.value = '';
        if (!tep || !laSua()) return;
        const fd = new FormData(); fd.append('tepExcel', tep, tep.name);
        window.EnkaUtil?.hienThiDangTai?.('Đang đọc tệp...');
        let ph, kq;
        try { ({ ph, kq } = await postForm('/KiemKeKho/NhapKhau', fd)); } finally { anDangTai(); }
        if (!ph.ok) { thongBao(kq.thongBao || 'Không đọc được tệp.', 'loi'); return; }
        let soDong = 0;
        for (const d of kq.dong) {
            const x = nvlTheoId(d.nvlId);
            if (!x) continue;
            let tr = [...thanDong.rows].find(k => Number(k.dataset.nvlId) === d.nvlId);
            if (!tr) {
                tr = [...thanDong.rows].find(k => !k.dataset.nvlId && !o(k, 'ma').value.trim()) ?? themDong();
                o(tr, 'ma').value = x.ma; chonNvl(tr, x);
            }
            o(tr, 'kk').value = so(d.kiemKe);
            if (d.nguyenNhan) o(tr, 'nn').value = d.nguyenNhan;
            tinhDong(tr); soDong++;
        }
        form.dataset.daThayDoi = 'true';
        if (kq.loi.length) thongBao(`Đã đổ ${soDong} dòng. ${kq.loi.length} lỗi: ${kq.loi.slice(0, 3).join(' ')}${kq.loi.length > 3 ? ' …' : ''}`, 'loi');
        else thongBao(`Đã đổ số kiểm kê của ${soDong} nguyên vật liệu từ tệp.`, 'thanh-cong');
    });

    // ----- Cất -----
    function baoLoi(nd, oLoi) { thongBao(nd, 'loi'); if (oLoi) { chonTheBb(oLoi.closest('[data-kkp-trang]')?.dataset.kkpTrang ?? 'nvl'); oLoi.classList.add('co-loi'); oLoi.focus(); } return null; }
    function docBienBan() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        if (!f('ngay').value) return baoLoi('Ngày kiểm kê là bắt buộc.', f('ngay'));
        if (!f('gio').value) return baoLoi('Giờ kiểm kê là bắt buộc.', f('gio'));
        const ngay = `${f('ngay').value}T${f('gio').value}:00`;
        if (new Date(ngay) > new Date(Date.now() + 5 * 60000)) return baoLoi('Ngày giờ kiểm kê không được ở tương lai.', f('gio'));
        const denNgay = bb ? ngayIso(bb.denNgay) : moi.denNgay;
        if (f('ngay').value < denNgay) return baoLoi(`Ngày kiểm kê phải từ ngày ${ngayVn(denNgay)} (Kiểm kê đến ngày) trở đi.`, f('ngay'));
        const soPhieu = f('soPhieu').value.trim().toUpperCase();
        if (!soPhieu) return baoLoi('Số phiếu KK là bắt buộc.', f('soPhieu'));
        if (!(cheDo === 'sua' && soPhieu === bb?.so) && !/^[A-Z0-9_./-]{1,20}$/.test(soPhieu)) return baoLoi('Số phiếu chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', f('soPhieu'));
        const dong = [];
        for (const [i, tr] of [...thanDong.rows].entries()) {
            const ma = o(tr, 'ma').value.trim(), id = Number(tr.dataset.nvlId);
            if (!ma && !id) continue;
            if (!id) return baoLoi(`Dòng ${i + 1}: chọn nguyên vật liệu trong danh sách gợi ý.`, o(tr, 'ma'));
            const kk = docSo(o(tr, 'kk').value);
            if (Number.isNaN(kk) || kk < 0) return baoLoi(`Dòng ${i + 1}: nhập số lượng Kiểm kê (đếm thực tế, từ 0 trở lên).`, o(tr, 'kk'));
            dong.push({ nvlId: id, kiemKe: kk, nguyenNhan: o(tr, 'nn').value.trim() });
        }
        if (!dong.length) return baoLoi('Biên bản cần ít nhất một nguyên vật liệu kiểm kê.', o(thanDong.rows[0], 'ma'));
        const thanhVien = [...thanTv.rows].map(tr => ({ nhanVienId: tr.dataset.nvId ? Number(tr.dataset.nvId) : null, hoTen: o(tr, 'ten').value.trim(),
            chucDanh: o(tr, 'cd').value.trim(), daiDien: o(tr, 'dd').value.trim() })).filter(t => t.hoTen);
        return {
            id: cheDo === 'sua' ? bb.id : 0, khoId: bb?.khoId ?? moi.khoId, denNgay, ngay, soPhieu,
            mucDich: f('mucDich').value.trim(), ketLuan: f('ketLuan').value.trim(), dong, thanhVien, tepXoa
        };
    }
    async function guiBienBan(p) {
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify(p));
        tepMoi.forEach(t => fd.append('tep', t, t.name));
        window.EnkaUtil?.hienThiDangTai?.('Đang cất biên bản kiểm kê...');
        let ph, kq;
        try { ({ ph, kq } = await postForm('/KiemKeKho/Luu', fd)); } finally { anDangTai(); }
        if (!ph.ok) { thongBao(kq.thongBao || 'Không cất được biên bản kiểm kê.', 'loi'); return; }
        delete form.dataset.daThayDoi;
        thongBao(kq.thongBao, 'thanh-cong');
        // Cất xong: hiện biên bản ở chế độ xem để bấm Xử lý (như CUKCUK).
        await layDs(kq.id);
        try { await moBienBan(await getJson(`/KiemKeKho/Mot?id=${kq.id}`), 'xem'); } catch (loi) { thongBao(loi.message, 'loi'); }
    }
    form.addEventListener('submit', e => {
        e.preventDefault();
        const daXacNhan = form.dataset.daXacNhan === '1';
        delete form.dataset.daXacNhan;
        if (!laSua()) return;
        const p = docBienBan();
        if (!p) return;
        if (daXacNhan) { guiBienBan(p); return; }
        const soLech = p.dong.filter((d, i) => {
            const tr = [...thanDong.rows].find(k => Number(k.dataset.nvlId) === d.nvlId);
            return tr && Math.abs(d.kiemKe - (Number(tr.dataset.theoSo) || 0)) > 1e-9;
        }).length;
        window.moXacNhanNghiepVu(`Cất biên bản kiểm kê ${p.soPhieu} (${p.dong.length} nguyên vật liệu, ${soLech} dòng chênh lệch)?`, () => guiBienBan(p));
    });

    // ----- Xử lý chênh lệch -----
    $('[data-kkp-xu-ly]', form).addEventListener('click', () => {
        if (!bb || bb.daXuLy || laSua()) return;
        const thieu = bb.chiTiet.filter(c => c.chenhLech < 0).length, thua = bb.chiTiet.filter(c => c.chenhLech > 0).length;
        const viec = [thieu ? `phiếu xuất kho cho ${thieu} nguyên vật liệu thiếu` : '', thua ? `phiếu nhập kho cho ${thua} nguyên vật liệu thừa` : ''].filter(Boolean).join(' và ');
        window.moXacNhanNghiepVu(`Xử lý chênh lệch theo biên bản kiểm kê ${bb.so}? Phần mềm sẽ tự sinh ${viec} tại kho ${bb.kho}, ngày ${ngayVn(bb.ngay)} ${gioIso(bb.ngay)}.`, async () => {
            const fd = new FormData(); fd.append('id', bb.id);
            window.EnkaUtil?.hienThiDangTai?.('Đang xử lý chênh lệch...');
            let ph, kq;
            try { ({ ph, kq } = await postForm('/KiemKeKho/XuLy', fd)); } finally { anDangTai(); }
            if (!ph.ok) { thongBao(kq.thongBao || 'Không xử lý được biên bản kiểm kê.', 'loi'); return; }
            thongBao(kq.thongBao, 'thanh-cong');
            await napDanhMuc();
            await layDs(bb.id);
            try { await moBienBan(await getJson(`/KiemKeKho/Mot?id=${bb.id}`), 'xem'); } catch (loi) { thongBao(loi.message, 'loi'); }
        });
    });
})();
