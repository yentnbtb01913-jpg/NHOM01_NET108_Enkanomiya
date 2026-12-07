/* ===========================================================================
   ENKANOMIYA - MUA HÀNG › NHẬP HÀNG (kiểu CUKCUK)
   - Danh sách phiếu nhập theo kỳ (lọc theo cột, phân trang, dòng tổng), chọn phiếu → khung Chi tiết.
   - Popup phiếu nhập: thanh công cụ Trước/Sau · Thêm · Sửa · Cất▾ · Xóa · Hoãn · In · Giúp · Đóng; Chưa thanh toán / Thanh toán ngay
     (Tiền mặt / Tiền gửi → thẻ Phiếu chi); Nhận kèm hóa đơn (thẻ Hóa đơn); lưới hàng tiền với ô Mã NVL chọn dạng bảng;
     tài liệu đính kèm. Nút + cạnh Nhà cung cấp mở popup thêm nhà cung cấp dùng chung (util/nha-cung-cap/popup-ncc.js).
   Mọi thao tác lưu / xóa đều qua popup xác nhận; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-mh]');
    if (!goc) return;
    const dl = JSON.parse(document.getElementById('du-lieu-mua-hang').textContent);
    const dm = dl.dm;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vnTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const vnSo = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 });
    const vnGia = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
    const tien = n => vnTien.format(Math.round(Number(n) || 0));
    const so = n => vnSo.format(Number(n) || 0);
    const gia = n => vnGia.format(Number(n) || 0);
    // Số kiểu Việt Nam: "1.250.000" (nghìn) hoặc "1,5" (thập phân). Ô trống = 0, sai định dạng = NaN.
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
    const homNay = () => ngayIso(new Date());
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const tk = window.EnkaTimKiem;
    const nvlTheoId = id => dm.nvl.find(x => x.id === Number(id));
    const nccTheoId = id => dm.ncc.find(x => x.id === Number(id));
    const khoTheoId = id => dm.kho.find(x => x.id === Number(id));
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }

    // ===================== LỌC KỲ + DANH SÁCH =====================
    const oKy = $('[data-mh-ky]'), oTu = $('[data-mh-tu]'), oDen = $('[data-mh-den]');
    function apKy() { const k = window.EnkaKy.tinh(oKy.value); if (k) { oTu.value = window.EnkaKy.iso(k[0]); oDen.value = window.EnkaKy.iso(k[1]); } }
    const ts = new URLSearchParams(location.search);
    if (ts.get('ky')) oKy.value = ts.get('ky');
    if (oKy.value === 'Khac' && ts.get('tuNgay')) { oTu.value = ts.get('tuNgay'); oDen.value = ts.get('denNgay') || ts.get('tuNgay'); } else apKy();
    oKy.addEventListener('change', () => { apKy(); layPhieu(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));
    const dieuKien = () => new URLSearchParams({ tuNgay: oTu.value, denNgay: oDen.value });
    function kiemTraNgay() {
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return false; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); return false; }
        return true;
    }
    $('[data-mh-lay]').addEventListener('click', () => layPhieu());
    $('[data-mh-nap]').addEventListener('click', async () => { await napDanhMuc(); layPhieu(dongChon?.id); });
    $('[data-mh-xuat]').addEventListener('click', () => { if (kiemTraNgay()) location.href = `/MuaHang/XuatExcel?${dieuKien()}`; });
    async function napDanhMuc() {
        try { Object.assign(dm, await getJson('/MuaHang/DanhMuc')); } catch (loi) { thongBao(loi.message, 'loi'); }
    }

    const than = $('[data-mh-than]'), trong = $('[data-mh-trong]');
    let dsPhieu = [], dongChon = null, dongKhop = [];
    const oLoc = $$('[data-mh-loc]'), oPt = $('[data-mh-loc-pt]');
    const phanTrang = window.EnkaPhanTrang.gan($('[data-mh-phan-trang]'), { layDong: () => dongKhop, donVi: 'phiếu nhập', khiNap: () => layPhieu() });

    async function layPhieu(chonId) {
        if (!kiemTraNgay()) return;
        history.replaceState(null, '', `${location.pathname}?${dieuKien()}&ky=${encodeURIComponent(oKy.value)}`);
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            dsPhieu = (await getJson(`/MuaHang/DuLieu?${dieuKien()}`)).dong;
            veBang(chonId);
        } catch (loi) { dsPhieu = []; veBang(); trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }
    function khop(r) {
        return oLoc.every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.mhLoc;
            if (cot === 'ngay') return ngayIso(r.ngay) === v;
            if (cot === 'hinhThuc') return r.hinhThuc === v;
            if (cot === 'tongTien') {
                const s = docSo(v), g = Number(r.tongTien);
                return oPt.value === 'le' ? g <= s : oPt.value === 'ge' ? g >= s : g === s;
            }
            const chu = cot === 'ncc' ? `${r.nccMa} ${r.ncc}` : String(r[cot] ?? '');
            return tk ? tk.khopTuKhoa(chu, v) : chu.toLowerCase().includes(v.toLowerCase());
        });
    }
    function veBang(chonId) {
        than.innerHTML = dsPhieu.map(r => `<tr data-id="${r.id}" tabindex="0">
            <td class="cot-ngay">${ngayVn(r.ngay)}</td><td class="cot-so-ct">${maHoa(r.so)}</td><td>${maHoa(r.ncc)}</td>
            <td class="mh-cot-ht"><span class="mh-nhan-ht ${r.hinhThuc === 'Ghi nợ' ? 'mh-no' : ''}">${maHoa(r.hinhThuc)}</span></td>
            <td class="cot-tien">${tien(r.tongTien)}</td><td class="cot-ly-do enka-o-gon">${maHoa(r.dienGiai)}</td></tr>`).join('');
        const tatCa = [...than.rows];
        dongKhop = tatCa.filter(tr => khop(dsPhieu.find(r => r.id === Number(tr.dataset.id))));
        tatCa.forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        trong.hidden = dongKhop.length > 0;
        trong.textContent = dsPhieu.length ? 'Không có phiếu nhập phù hợp bộ lọc.' : 'Không có phiếu nhập trong kỳ đã chọn.';
        const khopDs = dongKhop.map(tr => dsPhieu.find(r => r.id === Number(tr.dataset.id)));
        $('[data-mh-dem]').textContent = `${khopDs.length} phiếu nhập`;
        $('[data-mh-tong]').textContent = tien(khopDs.reduce((s, r) => s + Number(r.tongTien), 0));
        phanTrang.veLaiTuDau();
        const tr = chonId ? than.querySelector(`tr[data-id="${chonId}"]`) : null;
        if (tr && dongKhop.includes(tr)) { phanTrang.denDong(tr); chon(tr); tr.scrollIntoView({ block: 'nearest' }); } else chon(null);
    }
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' || o.type === 'date' ? 'change' : 'input', () => veBang(dongChon?.id)));
    oPt.addEventListener('change', () => veBang(dongChon?.id));

    const nut = s => $(`[data-mh-${s}]`);
    function chon(tr) {
        $$('tr.enka-dong-duoc-chon', than).forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr ? dsPhieu.find(r => r.id === Number(tr.dataset.id)) : null;
        tr?.classList.add('enka-dong-duoc-chon');
        ['nhan-ban', 'xem', 'sua', 'xoa', 'in'].forEach(k => { nut(k).disabled = !dongChon; });
        const ct = $('[data-mh-chi-tiet]');
        if (!dongChon) {
            ct.innerHTML = '<tr><td colspan="9" class="qt-trong-nho">Chọn một phiếu nhập để xem chi tiết.</td></tr>';
            $('[data-mh-ct-sl]').textContent = $('[data-mh-ct-tong]').textContent = '';
            return;
        }
        ct.innerHTML = dongChon.chiTiet.map(c => `<tr><td>${maHoa(c.ma)}</td><td>${maHoa(c.ten)}</td><td>${maHoa(c.kho)}</td><td>${maHoa(c.donVi)}</td>
            <td class="cot-tien">${so(c.soLuong)}</td><td class="cot-tien">${gia(c.donGia)}</td><td class="cot-tien">${tien(c.thanhTien)}</td>
            <td>${ngayVn(c.hanSuDung)}</td><td>${maHoa(c.ghiChu)}</td></tr>`).join('');
        $('[data-mh-ct-sl]').textContent = so(dongChon.chiTiet.reduce((s, c) => s + Number(c.soLuong), 0));
        $('[data-mh-ct-tong]').textContent = tien(dongChon.tongTien);
    }
    than.addEventListener('click', e => { const tr = e.target.closest('tr[data-id]'); if (tr) chon(tr); });
    than.addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-id]'); if (tr) { chon(tr); moPhieu(dongChon, 'xem'); } });
    than.addEventListener('keydown', e => { const tr = e.target.closest('tr[data-id]'); if (tr && e.key === 'Enter') { chon(tr); moPhieu(dongChon, 'xem'); } });

    nut('them').addEventListener('click', () => moPhieu(null, 'them'));
    nut('nhan-ban').addEventListener('click', () => dongChon && moPhieu(dongChon, 'nhan-ban'));
    nut('xem').addEventListener('click', () => dongChon && moPhieu(dongChon, 'xem'));
    nut('sua').addEventListener('click', () => dongChon && moPhieu(dongChon, 'sua'));
    nut('xoa').addEventListener('click', () => dongChon && xoaPhieu(dongChon));
    nut('in').addEventListener('click', () => dongChon && window.open(`/MuaHang/In/${dongChon.id}`, '_blank'));

    function xoaPhieu(r, sauKhiXoa) {
        if (Number(r.daTra) > 0) { thongBao(`Phiếu ${r.so} đã trả nợ ${tien(r.daTra)}đ, không xóa được. Hãy xóa phiếu trả nợ trước.`, 'loi'); return; }
        const kem = [`phiếu nhập kho ${r.so}`];
        if (r.phieuChi) kem.push(`${r.quy === 'Tiền gửi' ? 'ủy nhiệm chi' : 'phiếu chi'} ${r.phieuChi.so}`);
        if (r.tep.length) kem.push(`${r.tep.length} tài liệu đính kèm`);
        window.moXacNhanNghiepVu(`Xóa phiếu nhập hàng ${r.so} (${tien(r.tongTien)}đ)? Sẽ xóa luôn ${kem.join(', ')}.`, async () => {
            const fd = new FormData();
            fd.append('id', r.id);
            fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
            const ph = await fetch('/MuaHang/Xoa', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) { thongBao(kq.thongBao || 'Không xóa được phiếu nhập.', 'loi'); return; }
            thongBao(kq.thongBao, 'thanh-cong');
            sauKhiXoa?.();
            await napDanhMuc();
            layPhieu();
        });
    }

    // ===================== POPUP PHIẾU NHẬP =====================
    const form = $('[data-mh-form]');
    const thanDong = $('[data-mhp-dong]', form);
    const f = ten => form.elements[ten];
    const oNccMa = $('[data-mhp-ncc-ma]', form), oNccTen = $('[data-mhp-ncc-ten]', form);
    let cheDo = 'xem', phieu = null, nccId = null, dongDangChon = null;
    let tepMoi = [], tepXoa = [], lyDoTuDong = '', soChiGoiY = {}, nguoiNhanTuDong = '';
    const hinhThuc = () => form.querySelector('input[name=hinhThuc]:checked').value;
    const thanhToanNgay = () => hinhThuc() === 'Thanh toán ngay';
    const maQuy = () => form.querySelector('input[name=quy]:checked').value;
    const laSua = () => cheDo === 'them' || cheDo === 'sua' || cheDo === 'nhan-ban';

    // ----- Ô chọn Nhà cung cấp (bảng Mã | Tên | Địa chỉ) -----
    window.EnkaOChon.gan(oNccMa, {
        layDs: () => dm.ncc.filter(n => !n.ngung || n.id === phieu?.nccId),
        cot: [{ ten: 'Mã', lay: n => n.ma, rong: '120px' }, { ten: 'Tên nhà cung cấp', lay: n => n.ten }, { ten: 'Địa chỉ', lay: n => n.diaChi }],
        chuoi: n => n.ma, rongToiThieu: 560,
        khiChon: n => { if (n.id !== nccId) chonNcc(n); },
        khiKhongKhop: chu => {
            if (!chu) { if (nccId) chonNcc(null); return; }
            chonNcc(null); oNccMa.value = chu;
            oNccMa.classList.add('co-loi');
            thongBao(`Không có nhà cung cấp mã "${chu}". Chọn trong danh sách hoặc bấm + để thêm mới.`, 'loi');
        }
    });
    function chonNcc(n) {
        const cu = nccTheoId(nccId);
        nccId = n?.id ?? null;
        oNccMa.value = n?.ma ?? '';
        oNccTen.value = n?.ten ?? '';
        oNccMa.classList.remove('co-loi');
        $('[data-mhp-chi-doi-tuong]', form).value = n?.ten ?? '';
        $('[data-mhp-chi-dia-chi]', form).value = n?.diaChi ?? '';
        // Người nhận mặc định là tên nhà cung cấp (khi còn trống hoặc vẫn là tên nhà cung cấp cũ).
        const nn = f('nguoiNhan');
        if (!nn.value.trim() || nn.value.trim() === (cu?.ten ?? nguoiNhanTuDong)) nn.value = n?.ten ?? '';
        nguoiNhanTuDong = n?.ten ?? '';
        if (laSua()) form.dataset.daThayDoi = 'true';
        canhBaoNcc();
    }
    // Cảnh báo vượt số nợ tối đa / còn nợ quá hạn (vẫn cho cất).
    function loiCanhBaoNcc() {
        const n = nccTheoId(nccId);
        if (!n || thanhToanNgay()) return [];
        const tong = tongTien();
        // Công nợ hiện tại trừ phần còn nợ của chính phiếu đang sửa.
        const cuaPhieu = phieu && cheDo === 'sua' && phieu.nccId === n.id && phieu.hinhThuc === 'Ghi nợ' ? Number(phieu.tongTien) - Number(phieu.daTra) : 0;
        const noSau = Number(n.conNo) - cuaPhieu + tong;
        const ds = [];
        if (Number(n.soNoToiDa) > 0 && noSau > Number(n.soNoToiDa)) ds.push(`Công nợ sau phiếu này ${tien(noSau)}đ vượt số nợ tối đa ${tien(n.soNoToiDa)}đ của ${n.ten}.`);
        if (Number(n.quaHan) > 0) ds.push(`${n.ten} đang còn ${tien(n.quaHan)}đ nợ quá hạn (hạn nợ ${n.hanNo} ngày).`);
        return ds;
    }
    function canhBaoNcc() {
        const p = $('[data-mhp-canh-bao-ncc]', form), ds = loiCanhBaoNcc();
        p.hidden = !ds.length || cheDo === 'xem';
        p.textContent = ds.join(' ');
    }
    $('[data-mhp-them-ncc]', form).addEventListener('click', () => { if (laSua()) popupNcc.mo(null); });

    // Popup thêm nhà cung cấp dùng chung (AJAX), chọn luôn nhà cung cấp vừa thêm.
    const formNcc = document.getElementById('form-ncc');
    let maGoiYNcc = dl.maGoiYNcc;
    const popupNcc = window.EnkaPopupNcc.gan({
        form: formNcc, layDs: () => dm.ncc, maGoiY: () => maGoiYNcc, loaiMacDinh: () => false, dmNhom: dl.nhomNcc, ajax: true,
        khiLuu: kq => {
            maGoiYNcc = kq.maGoiY || maGoiYNcc;
            const cu = dm.ncc.findIndex(x => x.id === kq.ncc.id);
            if (cu >= 0) dm.ncc[cu] = { ...dm.ncc[cu], ...kq.ncc }; else dm.ncc.push(kq.ncc);
            if (!kq.ncc.ngung) chonNcc(kq.ncc);
        }
    });

    // ----- Hình thức / quỹ / hóa đơn / thẻ -----
    function apHinhThuc() {
        const ttn = thanhToanNgay(), tg = maQuy() === 'TienGui';
        $$('[data-mhp-chi-ttn]', form).forEach(x => { x.hidden = !ttn; });
        $$('[data-mhp-chi-tg]', form).forEach(x => { x.hidden = !tg; });
        $('[data-mhp-chi-hd]', form).hidden = !f('nhanKemHoaDon').checked;
        $('[data-mhp-bb-ncc]', form).hidden = ttn;
        $('[data-mhp-ten-chi]', form).textContent = tg ? 'Ủy nhiệm chi' : 'Phiếu chi';
        $('[data-mhp-nhan-so-chi]', form).textContent = tg ? 'Số ủy nhiệm chi' : 'Số phiếu chi';
        const dangXem = $('[data-mhp-the].dang-chon', form)?.dataset.mhpThe;
        if ((dangXem === 'chi' && !ttn) || (dangXem === 'hoa-don' && !f('nhanKemHoaDon').checked)) chonThe('nhap');
        canhBaoNcc();
    }
    function chonThe(ten) {
        $$('[data-mhp-the]', form).forEach(b => b.classList.toggle('dang-chon', b.dataset.mhpThe === ten));
        $$('[data-mhp-trang]', form).forEach(t => { t.hidden = t.dataset.mhpTrang !== ten; });
    }
    $$('[data-mhp-the]', form).forEach(b => b.addEventListener('click', () => chonThe(b.dataset.mhpThe)));
    form.querySelectorAll('input[name=hinhThuc]').forEach(r => r.addEventListener('change', async () => {
        apHinhThuc();
        if (thanhToanNgay()) {
            if (!f('lyDoChi').value.trim()) { f('lyDoChi').value = lyDoMacDinh(); lyDoTuDong = f('lyDoChi').value; }
            await goiYSoChi(); chonThe('chi');
        }
    }));
    form.querySelectorAll('input[name=quy]').forEach(r => r.addEventListener('change', async () => { apHinhThuc(); await goiYSoChi(); }));
    f('nhanKemHoaDon').addEventListener('change', () => { apHinhThuc(); if (f('nhanKemHoaDon').checked) chonThe('hoa-don'); });
    // Số phiếu chi gợi ý theo quỹ; chỉ thay khi ô đang trống hoặc vẫn là số gợi ý cũ.
    async function goiYSoChi() {
        if (!laSua() || !thanhToanNgay()) return;
        const q = maQuy();
        const daCo = phieu?.phieuChi && cheDo === 'sua' && (phieu.quy === 'Tiền gửi') === (q === 'TienGui') ? phieu.phieuChi.so : null;
        try {
            if (!daCo && !soChiGoiY[q]) soChiGoiY[q] = (await getJson(`/MuaHang/SoMoi?quy=${q}`)).soChi;
        } catch { return; }
        const o = f('soChi'), cacGoiY = Object.values(soChiGoiY).concat(phieu?.phieuChi?.so ?? []);
        if (!o.value.trim() || cacGoiY.includes(o.value.trim())) o.value = daCo || soChiGoiY[q] || '';
    }
    // Lý do chi mặc định theo số phiếu nhập.
    const lyDoMacDinh = () => `Chi mua hàng theo phiếu nhập ${f('soPhieu').value.trim().toUpperCase()}`;
    f('soPhieu').addEventListener('input', () => {
        const o = f('lyDoChi');
        if (!o.value.trim() || o.value === lyDoTuDong) { o.value = lyDoMacDinh(); lyDoTuDong = o.value; }
    });
    f('ngay').addEventListener('change', () => { $('[data-mhp-ngay-chi]', form).value = f('ngay').value; });

    function veTaiKhoan(giu) {
        const ds = dm.taiKhoan.filter(t => t.dangDung || t.id === Number(giu));
        f('theId').innerHTML = (ds.length ? '<option value="">-- Chọn tài khoản --</option>' : '<option value="">Chưa có tài khoản ngân hàng (khai báo tại Chức năng nhân viên › Thu ngân)</option>')
            + ds.map(t => `<option value="${t.id}">${maHoa(t.ten)}</option>`).join('');
        f('theId').value = giu ? String(giu) : '';
    }
    function veNhanVien(giu) {
        const ds = dm.nhanVien.filter(n => n.dangLam || n.id === Number(giu));
        f('nvMuaHangId').innerHTML = ds.map(n => `<option value="${n.id}">${maHoa(n.ma)} · ${maHoa(n.ten)}${n.dangLam ? '' : ' (ngừng làm việc)'}</option>`).join('');
        f('nvMuaHangId').value = String(giu ?? dm.toi);
    }

    // ----- Lưới hàng tiền -----
    function veKho(o, giu) {
        o.innerHTML = '<option value=""></option>' + dm.kho.filter(k => !k.ngung || k.id === Number(giu))
            .map(k => `<option value="${k.id}">${maHoa(k.ten)}</option>`).join('');
        o.value = giu ? String(giu) : '';
    }
    function veDvt(o, nvl, giu) {
        const ds = nvl ? [nvl.donVi, ...nvl.chuyenDoi.map(c => c.donVi)] : [];
        if (giu && !ds.includes(giu)) ds.push(giu);
        o.innerHTML = ds.map(d => `<option>${maHoa(d)}</option>`).join('');
        o.value = giu || nvl?.donVi || '';
    }
    function hanGoiY(nvl) {
        if (!nvl || !nvl.hanSuDung || !f('ngay').value) return '';
        const d = new Date(f('ngay').value + 'T00:00:00');
        if (nvl.donViHan === 'Tháng') d.setMonth(d.getMonth() + nvl.hanSuDung);
        else if (nvl.donViHan === 'Năm') d.setFullYear(d.getFullYear() + nvl.hanSuDung);
        else d.setDate(d.getDate() + nvl.hanSuDung);
        return ngayIso(d);
    }
    const o = (tr, ten) => tr.querySelector(`[data-o="${ten}"]`);
    function apNvl(tr, nvl) {
        tr.dataset.nvlId = nvl?.id ?? '';
        o(tr, 'ma').value = nvl?.ma ?? '';
        o(tr, 'ten').value = nvl?.ten ?? '';
        o(tr, 'ma').classList.remove('co-loi');
        veDvt(o(tr, 'dvt'), nvl, nvl?.donVi);
        if (nvl) {
            veKho(o(tr, 'kho'), nvl.khoId ?? dm.khoMacDinh);
            if (!o(tr, 'kho').value) o(tr, 'kho').value = String(dm.khoMacDinh ?? '');
            o(tr, 'hsd').value = hanGoiY(nvl);
        }
        capNhatTong();
    }
    function themDong(d = {}) {
        const tr = document.createElement('tr');
        tr.innerHTML = `<td class="cot-stt"></td>
            <td class="mh-c-ma"><input data-o="ma" maxlength="30" placeholder="Gõ mã hoặc tên" /></td>
            <td class="mh-c-ten"><input data-o="ten" readonly tabindex="-1" aria-label="Tên nguyên vật liệu" /></td>
            <td class="mh-c-kho"><select data-o="kho" aria-label="Kho"></select></td>
            <td class="mh-c-dvt"><select data-o="dvt" aria-label="Đơn vị tính"></select></td>
            <td class="mh-c-so"><input data-o="sl" inputmode="decimal" aria-label="Số lượng" /></td>
            <td class="mh-c-so"><input data-o="dg" inputmode="decimal" aria-label="Đơn giá" /></td>
            <td class="mh-c-tien"><input data-o="tt" inputmode="numeric" aria-label="Thành tiền" /></td>
            <td class="mh-c-hsd"><input data-o="hsd" type="date" aria-label="Hạn sử dụng" /></td>
            <td class="mh-c-gc"><input data-o="gc" maxlength="250" aria-label="Ghi chú" /></td>
            <td class="cot-x"><button type="button" data-mhp-xoa-1 aria-label="Xóa dòng">×</button></td>`;
        thanDong.appendChild(tr);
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
        const nvl = nvlTheoId(d.nvlId);
        tr.dataset.nvlGoc = d.nvlId ?? '';
        if (nvl) {
            tr.dataset.nvlId = nvl.id;
            o(tr, 'ma').value = nvl.ma; o(tr, 'ten').value = nvl.ten;
            veDvt(o(tr, 'dvt'), nvl, d.donVi);
            veKho(o(tr, 'kho'), d.khoId ?? nvl.khoId ?? dm.khoMacDinh);
            o(tr, 'sl').value = d.soLuong ? so(d.soLuong) : '';
            o(tr, 'dg').value = d.donGia != null ? gia(d.donGia) : '';
            o(tr, 'tt').value = d.thanhTien != null ? tien(d.thanhTien) : '';
            o(tr, 'hsd').value = d.hanSuDung === undefined ? hanGoiY(nvl) : ngayIso(d.hanSuDung);
            o(tr, 'gc').value = d.ghiChu ?? '';
        } else { veKho(o(tr, 'kho'), ''); veDvt(o(tr, 'dvt'), null, ''); }
        capNhatTong();
        return tr;
    }
    // SL hoặc Đơn giá đổi → Thành tiền = SL × Đơn giá; gõ Thành tiền → Đơn giá = Thành tiền ÷ SL.
    function tinh(tr, tu) {
        const sl = docSo(o(tr, 'sl').value), dg = docSo(o(tr, 'dg').value), tt = docSo(o(tr, 'tt').value);
        if (tu === 'tt') { if (sl > 0 && !Number.isNaN(tt)) o(tr, 'dg').value = gia(Math.round(tt / sl * 100) / 100); }
        else if (!Number.isNaN(sl) && !Number.isNaN(dg)) o(tr, 'tt').value = sl && dg ? tien(Math.round(sl * dg)) : (sl ? '0' : '');
        capNhatTong();
    }
    const tongTien = () => [...thanDong.rows].reduce((s, tr) => s + (docSo(o(tr, 'tt').value) || 0), 0);
    function capNhatTong() {
        [...thanDong.rows].forEach((tr, i) => { tr.cells[0].textContent = i + 1; });
        const coHang = [...thanDong.rows].filter(tr => tr.dataset.nvlId);
        $('[data-mhp-dem]', form).textContent = `${coHang.length} mặt hàng`;
        $('[data-mhp-tong-sl]', form).textContent = so(coHang.reduce((s, tr) => s + (docSo(o(tr, 'sl').value) || 0), 0));
        $('[data-mhp-tong]', form).textContent = tien(tongTien());
        $('[data-mhp-xoa-dong]', form).disabled = !laSua() || !dongDangChon || !thanDong.contains(dongDangChon);
        canhBaoNcc();
    }
    function xoaDong(tr) {
        tr.remove();
        if (dongDangChon === tr) dongDangChon = null;
        if (!thanDong.rows.length) themDong();
        capNhatTong(); form.dataset.daThayDoi = 'true';
    }
    thanDong.addEventListener('input', e => {
        const tr = e.target.closest('tr'), ten = e.target.dataset.o;
        if (ten === 'sl' || ten === 'dg' || ten === 'tt') tinh(tr, ten);
    });
    // Định dạng lại số khi rời ô.
    thanDong.addEventListener('focusout', e => {
        const ten = e.target.dataset?.o, v = docSo(e.target.value);
        if (!['sl', 'dg', 'tt'].includes(ten) || !e.target.value.trim()) return;
        if (Number.isNaN(v) || v < 0) { e.target.classList.add('co-loi'); return; }
        e.target.classList.remove('co-loi');
        e.target.value = ten === 'sl' ? so(v) : ten === 'dg' ? gia(v) : tien(v);
    });
    thanDong.addEventListener('focusin', e => {
        const tr = e.target.closest('tr');
        $$('tr.dang-chon', thanDong).forEach(x => x.classList.remove('dang-chon'));
        dongDangChon = tr; tr?.classList.add('dang-chon'); capNhatTong();
    });
    thanDong.addEventListener('click', e => { if (e.target.closest('[data-mhp-xoa-1]') && laSua()) xoaDong(e.target.closest('tr')); });
    // Enter: sang ô kế tiếp; ở ô cuối của dòng cuối thì thêm dòng mới.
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
    $('[data-mhp-them-dong]', form).addEventListener('click', () => { const tr = themDong(); o(tr, 'ma').focus(); form.dataset.daThayDoi = 'true'; });

    // ----- Quét mã vạch (util/quet-ma): thêm dòng NVL số lượng 1, hoặc cộng thêm 1 vào dòng cùng NVL đang tính theo ĐVT chính -----
    // Chỉ NVL đồng bộ từ Thực đơn (đồ uống đóng chai, mặt hàng khác) mới có mã vạch (lấy theo mã vạch của món).
    function quetMaNhapHang(ma) {
        const n = dm.nvl.find(x => x.maVach === ma && !x.ngung);
        if (!n) { thongBao(`Không có nguyên vật liệu mang mã vạch ${ma}. Chỉ đồ uống đóng chai / mặt hàng khác đồng bộ từ Thực đơn mới có mã vạch.`, 'loi'); return; }
        let tr = [...thanDong.rows].find(k => Number(k.dataset.nvlId) === n.id && o(k, 'dvt').value === n.donVi);
        if (tr) o(tr, 'sl').value = so((docSo(o(tr, 'sl').value) || 0) + 1);
        else {
            tr = [...thanDong.rows].find(k => !k.dataset.nvlId && !o(k, 'ma').value.trim()) ?? themDong();
            apNvl(tr, n);
            o(tr, 'sl').value = so(1);
        }
        tinh(tr, 'sl');
        form.dataset.daThayDoi = 'true';
        tr.scrollIntoView({ block: 'nearest' });
        thongBao(`${n.ma} - ${n.ten}: số lượng ${o(tr, 'sl').value} ${n.donVi}.`, 'thanh-cong');
    }
    window.EnkaQuetMa?.lang({ dangBat: () => laSua() && !document.getElementById(tenHop)?.hidden, khiQuet: quetMaNhapHang });
    $('[data-mhp-quet-ma]', form)?.addEventListener('click', () => { if (laSua()) window.EnkaQuetMa?.moCamera({ khiQuet: quetMaNhapHang, lienTuc: true }); });
    $('[data-mhp-xoa-dong]', form).addEventListener('click', () => { if (dongDangChon && laSua()) xoaDong(dongDangChon); });
    // Ngày nhập đổi → hạn sử dụng gợi ý của các dòng chưa sửa tay tính lại.
    let ngayCu = '';
    f('ngay').addEventListener('focus', () => { ngayCu = f('ngay').value; });
    f('ngay').addEventListener('change', () => {
        [...thanDong.rows].forEach(tr => {
            const nvl = nvlTheoId(tr.dataset.nvlId);
            if (!nvl || !nvl.hanSuDung) return;
            const giaTriCu = (() => { const t = f('ngay').value; f('ngay').value = ngayCu; const h = hanGoiY(nvl); f('ngay').value = t; return h; })();
            if (!o(tr, 'hsd').value || o(tr, 'hsd').value === giaTriCu) o(tr, 'hsd').value = hanGoiY(nvl);
        });
        ngayCu = f('ngay').value;
    });

    // ----- Tài liệu đính kèm -----
    const oTep = $('[data-mhp-tep]', form);
    function veTep() {
        const cu = (phieu && cheDo !== 'nhan-ban' ? phieu.tep : []).filter(t => !tepXoa.includes(t.id));
        const kb = n => n >= 1048576 ? `${(n / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(n / 1024))} KB`;
        $('[data-mhp-ds-tep]', form).innerHTML = cu.map(t => `<li><a href="/MuaHang/Tep/${t.id}" target="_blank" rel="noopener">${maHoa(t.ten)}</a> <small>${kb(t.kichThuoc)}</small>
                ${laSua() ? `<button type="button" data-xoa-tep-cu="${t.id}" aria-label="Bỏ tệp">×</button>` : ''}</li>`).join('')
            + tepMoi.map((t, i) => `<li class="mh-tep-moi">${maHoa(t.name)} <small>${kb(t.size)} · chưa cất</small><button type="button" data-xoa-tep-moi="${i}" aria-label="Bỏ tệp">×</button></li>`).join('')
            || (laSua() ? '' : '<li class="mh-tep-trong">Không có tài liệu đính kèm.</li>');
        $('[data-mhp-chon-tep]', form).hidden = !laSua() || cu.length + tepMoi.length >= dl.soTepToiDa;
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
    $('[data-mhp-ds-tep]', form).addEventListener('click', e => {
        const cu = e.target.closest('[data-xoa-tep-cu]'), moi = e.target.closest('[data-xoa-tep-moi]');
        if (cu) tepXoa.push(Number(cu.dataset.xoaTepCu));
        else if (moi) tepMoi.splice(Number(moi.dataset.xoaTepMoi), 1);
        else return;
        form.dataset.daThayDoi = 'true'; veTep();
    });

    // ----- Mở phiếu / chế độ -----
    const tenHop = 'hop-phieu-nhap';
    async function moPhieu(r, che) {
        cheDo = che; phieu = r || null; dongDangChon = null; tepMoi = []; tepXoa = []; soChiGoiY = {};
        form.reset(); delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        thanDong.innerHTML = '';
        const nhanBan = che === 'nhan-ban';
        if (r) {
            form.querySelector(`input[name=hinhThuc][value="${r.hinhThuc}"]`).checked = true;
            form.querySelector(`input[name=quy][value="${r.quy === 'Tiền gửi' ? 'TienGui' : 'TienMat'}"]`).checked = true;
            f('ngay').value = nhanBan ? homNay() : ngayIso(r.ngay);
            f('soPhieu').value = nhanBan ? '' : r.so;
            f('nguoiGiao').value = r.nguoiGiao; f('dienGiai').value = r.dienGiai; f('thamChieu').value = r.thamChieu;
            f('nhanKemHoaDon').checked = !nhanBan && r.nhanKemHoaDon;
            f('kyHieuHoaDon').value = nhanBan ? '' : r.kyHieuHoaDon; f('soHoaDon').value = nhanBan ? '' : r.soHoaDon; f('ngayHoaDon').value = nhanBan ? '' : ngayIso(r.ngayHoaDon);
            veNhanVien(nhanBan ? dm.toi : r.nvMuaHangId);
            veTaiKhoan(r.theId);
            nguoiNhanTuDong = '';
            chonNcc(nccTheoId(r.nccId) ?? null);
            f('nguoiNhan').value = r.phieuChi?.nguoiNhan ?? f('nguoiNhan').value;
            f('lyDoChi').value = nhanBan ? '' : r.phieuChi?.lyDo ?? '';
            f('soChi').value = nhanBan ? '' : r.phieuChi?.so ?? '';
            r.chiTiet.forEach(c => themDong(nhanBan ? { ...c, hanSuDung: undefined } : c));
        } else {
            f('ngay').value = homNay();
            veNhanVien(dm.toi); veTaiKhoan(null);
            nguoiNhanTuDong = '';
            chonNcc(null);
            themDong();
        }
        if (!thanDong.rows.length) themDong();
        $('[data-mhp-ngay-chi]', form).value = f('ngay').value;
        f('ngay').max = homNay(); f('ngayHoaDon').max = homNay();
        lyDoTuDong = f('lyDoChi').value;
        chonThe('nhap');
        apCheDo();
        window.EnkaPopup.mo(tenHop);
        delete form.dataset.daThayDoi;
        if (che === 'them' || nhanBan) {
            try {
                f('soPhieu').value = (await getJson('/MuaHang/SoMoi?quy=TienMat')).soPhieu;
                if (!f('lyDoChi').value.trim()) { f('lyDoChi').value = lyDoMacDinh(); lyDoTuDong = f('lyDoChi').value; }
            } catch { }
            await goiYSoChi();
            delete form.dataset.daThayDoi;
            if (nhanBan) form.dataset.daThayDoi = 'true';
        }
        if (laSua()) setTimeout(() => (nccId ? o(thanDong.rows[0], 'ma') : oNccMa).focus(), 60);
    }
    // Trạng thái nút và ô theo chế độ Xem / Thêm / Sửa (như CUKCUK).
    function apCheDo() {
        const sua = laSua(), xem = !sua;
        const tieuDe = cheDo === 'xem' ? `Phiếu nhập hàng ${phieu?.so ?? ''}` : cheDo === 'sua' ? `Sửa phiếu nhập hàng ${phieu.so}` : 'Thêm phiếu nhập hàng';
        $('#tieu-de-' + tenHop).textContent = tieuDe;
        form.querySelectorAll('input, select').forEach(x => {
            if (x.closest('.mh-thanh-cong-cu') || x.type === 'file') return;
            x.disabled = xem;
        });
        $$('[data-mhp-ncc-ten], [data-mhp-chi-doi-tuong], [data-mhp-chi-dia-chi], [data-mhp-ngay-chi]', form).forEach(x => { x.disabled = false; });
        $$('tbody [data-o="ten"]', form).forEach(x => { x.disabled = false; });
        const vt = viTriDanhSach();
        $('[data-mhp-truoc]', form).disabled = !xem || vt <= 0;
        $('[data-mhp-sau]', form).disabled = !xem || vt < 0 || vt >= dongKhop.length - 1;
        $('[data-mhp-them]', form).disabled = sua;
        $('[data-mhp-sua]', form).disabled = sua || !phieu;
        $('[data-mhp-cat]', form).disabled = xem;
        $('[data-mhp-cat-menu] summary', form).classList.toggle('mh-tat', xem);
        $('[data-mhp-cat-menu]', form).open = false;
        $('[data-mhp-xoa]', form).disabled = sua || !phieu;
        $('[data-mhp-hoan]', form).disabled = xem;
        $('[data-mhp-in]', form).disabled = sua || !phieu;
        $('[data-mhp-them-ncc]', form).hidden = xem;
        $('[data-mhp-them-dong]', form).hidden = $('[data-mhp-xoa-dong]', form).hidden = xem;
        if ($('[data-mhp-quet-ma]', form)) $('[data-mhp-quet-ma]', form).hidden = xem;
        $$('[data-mhp-xoa-1]', form).forEach(b => { b.hidden = xem; });
        const nguoiLap = $('[data-mhp-nguoi-lap]', form);
        nguoiLap.hidden = !(phieu && (cheDo === 'xem' || cheDo === 'sua') && phieu.nguoiLap);
        nguoiLap.textContent = phieu?.nguoiLap ? `Người lập: ${phieu.nguoiLap}` : '';
        const chuY = $('[data-mhp-chu-y]', form);
        const daTra = Number(phieu?.daTra || 0);
        chuY.hidden = !(phieu && cheDo !== 'nhan-ban' && (daTra > 0 || cheDo === 'sua'));
        chuY.textContent = daTra > 0 && cheDo !== 'nhan-ban'
            ? `Phiếu đã trả nợ ${tien(daTra)}đ: không đổi nhà cung cấp, không chuyển sang Thanh toán ngay, tổng tiền không được nhỏ hơn số đã trả và không xóa được.`
            : cheDo === 'sua' ? `Cất sẽ cập nhật luôn phiếu nhập kho ${phieu?.so ?? ''}${phieu?.phieuChi ? ` và phiếu chi ${phieu.phieuChi.so}` : ''}.` : '';
        apHinhThuc();
        veTep();
        capNhatTong();
    }
    const viTriDanhSach = () => phieu && cheDo === 'xem' ? dongKhop.findIndex(tr => Number(tr.dataset.id) === phieu.id) : -1;
    function chuyenPhieu(buoc) {
        const vt = viTriDanhSach() + buoc;
        const tr = dongKhop[vt];
        if (!tr) return;
        phanTrang.denDong(tr); chon(tr);
        moPhieu(dongChon, 'xem');
    }
    $('[data-mhp-truoc]', form).addEventListener('click', () => chuyenPhieu(-1));
    $('[data-mhp-sau]', form).addEventListener('click', () => chuyenPhieu(1));
    $('[data-mhp-them]', form).addEventListener('click', () => moPhieu(null, 'them'));
    $('[data-mhp-sua]', form).addEventListener('click', () => { if (phieu) moPhieu(phieu, 'sua'); });
    $('[data-mhp-xoa]', form).addEventListener('click', () => { if (phieu) xoaPhieu(phieu, () => { delete form.dataset.daThayDoi; window.EnkaPopup.dong(tenHop); }); });
    $('[data-mhp-in]', form).addEventListener('click', () => { if (phieu) window.open(`/MuaHang/In/${phieu.id}`, '_blank'); });
    // Hoãn: bỏ thay đổi chưa cất (phiếu đã có → về chế độ Xem; phiếu mới → đóng).
    $('[data-mhp-hoan]', form).addEventListener('click', () => {
        const lam = () => { delete form.dataset.daThayDoi; if (phieu && cheDo === 'sua') moPhieu(phieu, 'xem'); else window.EnkaPopup.dong(tenHop); };
        if (form.dataset.daThayDoi === 'true') window.moXacNhanNghiepVu('Bỏ các thay đổi chưa cất của phiếu nhập này?', lam); else lam();
    });
    document.addEventListener('click', e => { const m = $('[data-mhp-cat-menu]', form); if (m.open && !e.target.closest('[data-mhp-cat-menu]')) m.open = false; });
    $('[data-mhp-cat-menu] summary', form).addEventListener('click', e => { if (!laSua()) e.preventDefault(); });
    form.addEventListener('input', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    form.addEventListener('change', () => { if (laSua()) form.dataset.daThayDoi = 'true'; });
    // Enter trong các ô ngoài lưới không gửi form (tránh cất nhầm).
    form.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.matches('input') && !thanDong.contains(e.target)) e.preventDefault(); });

    // ----- Kiểm tra + cất -----
    function baoLoi(nd, oLoi, the) {
        if (the) chonThe(the);
        thongBao(nd, 'loi');
        if (oLoi) { oLoi.classList.add('co-loi'); oLoi.focus(); }
        return null;
    }
    function docPhieu() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const ttn = thanhToanNgay(), tg = maQuy() === 'TienGui';
        if (!f('ngay').value) return baoLoi('Ngày nhập là bắt buộc.', f('ngay'), 'nhap');
        if (f('ngay').value > homNay()) return baoLoi('Ngày nhập không được ở tương lai.', f('ngay'), 'nhap');
        const soPhieu = f('soPhieu').value.trim().toUpperCase();
        if (!soPhieu) return baoLoi('Số phiếu nhập là bắt buộc.', f('soPhieu'), 'nhap');
        if (!/^[A-Z0-9_./-]{1,20}$/.test(soPhieu)) return baoLoi('Số phiếu nhập chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', f('soPhieu'), 'nhap');
        if (oNccMa.value.trim() && !nccId) return baoLoi(`Không có nhà cung cấp mã "${oNccMa.value.trim()}".`, oNccMa, 'nhap');
        if (!ttn && !nccId) return baoLoi('Phiếu chưa thanh toán (ghi nợ) cần chọn Nhà cung cấp.', oNccMa, 'nhap');
        if (f('nhanKemHoaDon').checked) {
            if (!f('soHoaDon').value.trim()) return baoLoi('Nhận kèm hóa đơn: nhập Số hóa đơn.', f('soHoaDon'), 'hoa-don');
            if (!f('ngayHoaDon').value || f('ngayHoaDon').value > homNay()) return baoLoi('Nhận kèm hóa đơn: Ngày hóa đơn không hợp lệ (không được ở tương lai).', f('ngayHoaDon'), 'hoa-don');
        }
        const dong = [];
        for (const [i, tr] of [...thanDong.rows].entries()) {
            const ma = o(tr, 'ma').value.trim(), id = Number(tr.dataset.nvlId);
            const sl = docSo(o(tr, 'sl').value), dg = docSo(o(tr, 'dg').value), tt = docSo(o(tr, 'tt').value);
            if (!ma && !id && !sl && !dg && !tt) continue;
            if (!id) return baoLoi(`Dòng ${i + 1}: chọn nguyên vật liệu trong danh sách gợi ý.`, o(tr, 'ma'));
            if (!o(tr, 'kho').value) return baoLoi(`Dòng ${i + 1}: chọn kho nhập.`, o(tr, 'kho'));
            if (Number.isNaN(sl) || sl <= 0) return baoLoi(`Dòng ${i + 1}: số lượng phải lớn hơn 0.`, o(tr, 'sl'));
            if (Number.isNaN(dg) || dg < 0) return baoLoi(`Dòng ${i + 1}: đơn giá không hợp lệ.`, o(tr, 'dg'));
            if (Number.isNaN(tt) || tt < 0) return baoLoi(`Dòng ${i + 1}: thành tiền không hợp lệ.`, o(tr, 'tt'));
            if (o(tr, 'hsd').value && o(tr, 'hsd').value < f('ngay').value) return baoLoi(`Dòng ${i + 1}: hạn sử dụng không được trước ngày nhập.`, o(tr, 'hsd'));
            dong.push({ nvlId: id, donVi: o(tr, 'dvt').value, khoId: Number(o(tr, 'kho').value), soLuong: sl, donGia: dg, thanhTien: Math.round(tt),
                hanSuDung: o(tr, 'hsd').value || null, ghiChu: o(tr, 'gc').value.trim() });
        }
        if (!dong.length) return baoLoi('Phiếu nhập cần ít nhất một dòng hàng.', o(thanDong.rows[0], 'ma'));
        const tong = dong.reduce((s, d) => s + d.thanhTien, 0);
        if (ttn && tong <= 0) return baoLoi('Thanh toán ngay cần tổng tiền lớn hơn 0.', null);
        const daTra = cheDo === 'sua' ? Number(phieu?.daTra || 0) : 0;
        if (daTra > 0 && ttn) return baoLoi(`Phiếu đã trả nợ ${tien(daTra)}đ, không chuyển sang Thanh toán ngay được.`, null);
        if (daTra > 0 && nccId !== phieu.nccId) return baoLoi(`Phiếu đã trả nợ ${tien(daTra)}đ, không đổi nhà cung cấp được.`, oNccMa, 'nhap');
        if (daTra > tong) return baoLoi(`Phiếu đã trả nợ ${tien(daTra)}đ nên tổng tiền không được nhỏ hơn số đã trả.`, null);
        let phieuChi = null;
        if (ttn) {
            const soChi = f('soChi').value.trim().toUpperCase();
            if (!soChi) return baoLoi(`Số ${tg ? 'ủy nhiệm chi' : 'phiếu chi'} là bắt buộc.`, f('soChi'), 'chi');
            if (!/^[A-Z0-9_./-]{1,20}$/.test(soChi)) return baoLoi('Số phiếu chi chỉ gồm chữ không dấu, chữ số và - _ . / (tối đa 20 ký tự).', f('soChi'), 'chi');
            if (!f('lyDoChi').value.trim()) return baoLoi('Lý do chi là bắt buộc.', f('lyDoChi'), 'chi');
            if (tg && !f('theId').value) return baoLoi('Chọn tài khoản chi (tiền gửi).', f('theId'), 'chi');
            phieuChi = { so: soChi, nguoiNhan: f('nguoiNhan').value.trim(), lyDo: f('lyDoChi').value.trim() };
        }
        return {
            id: cheDo === 'sua' ? phieu.id : 0, ngay: f('ngay').value, soPhieu, nccId, nguoiGiao: f('nguoiGiao').value.trim(), dienGiai: f('dienGiai').value.trim(),
            nvMuaHangId: Number(f('nvMuaHangId').value) || null, thamChieu: f('thamChieu').value.trim(), hinhThuc: hinhThuc(), quy: maQuy(),
            theId: ttn && tg ? Number(f('theId').value) : null,
            nhanKemHoaDon: f('nhanKemHoaDon').checked, kyHieuHoaDon: f('kyHieuHoaDon').value.trim(), soHoaDon: f('soHoaDon').value.trim(), ngayHoaDon: f('ngayHoaDon').value || null,
            phieuChi, dong, tepXoa, tong
        };
    }
    async function guiPhieu(p, vaThem) {
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify(p));
        tepMoi.forEach(t => fd.append('tep', t, t.name));
        fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
        window.EnkaUtil?.hienThiDangTai?.('Đang cất phiếu nhập...');
        let ph, kq;
        try {
            ph = await fetch('/MuaHang/Luu', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            kq = await ph.json().catch(() => ({}));
        } finally { const lop = document.getElementById('lop-tai-du-lieu'); if (lop) lop.hidden = true; }
        if (!ph.ok) { thongBao(kq.thongBao || 'Không cất được phiếu nhập.', 'loi'); return; }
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
        $('[data-mhp-cat-menu]', form).open = false;
        if (!laSua()) return;
        const p = docPhieu();
        if (!p) return;
        const vaThem = e.submitter?.value === 'true';
        if (daXacNhan) { guiPhieu(p, vaThem); return; }
        const n = nccTheoId(p.nccId);
        const tg = p.quy === 'TienGui';
        const phan = [`${p.id ? 'Lưu thay đổi' : 'Thêm'} phiếu nhập hàng ${p.soPhieu}: ${tien(p.tong)}đ, ${p.dong.length} mặt hàng`];
        if (n) phan.push(`nhà cung cấp ${n.ma} - ${n.ten}`);
        phan.push(p.phieuChi ? `thanh toán ngay bằng ${tg ? 'tiền gửi' : 'tiền mặt'} (${tg ? 'ủy nhiệm chi' : 'phiếu chi'} ${p.phieuChi.so})` : 'chưa thanh toán (ghi nợ)');
        let cau = phan.join(', ') + (vaThem ? ' rồi thêm phiếu tiếp theo' : '') + '?';
        if (p.id && phieu?.phieuChi && !p.phieuChi) cau += ` Phiếu chi ${phieu.phieuChi.so} sẽ bị xóa.`;
        if (p.id && phieu?.phieuChi && p.phieuChi && (phieu.quy === 'Tiền gửi') !== tg) cau += ` Phiếu chi cũ ${phieu.phieuChi.so} sẽ được thay bằng ${p.phieuChi.so}.`;
        const canhBao = loiCanhBaoNcc();
        if (canhBao.length) cau += ' Lưu ý: ' + canhBao.join(' ');
        window.moXacNhanNghiepVu(cau, () => guiPhieu(p, vaThem));
    });

    layPhieu();
})();
