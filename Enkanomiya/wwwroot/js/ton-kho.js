/* ===========================================================================
   ENKANOMIYA - KHO › TỔNG HỢP TỒN KHO (kiểu CUKCUK)
   - Thẻ "Tổng hợp tồn kho" của trang Kho (Báo cáo › Tổng hợp tồn kho cũng mở vào đây).
   - Lọc (giống CUKCUK, Yên chốt 06/12): Kỳ, Từ / Đến ngày; Kho (bảng Mã | Tên), Nhóm NVL, ĐVT, ô NVL, Lấy dữ liệu.
     Không có In / Xuất khẩu / Nạp / Tính cả chuyển kho / Chỉ hiện tồn âm (CukCuk không có).
   - Lưới: Xem chi tiết · Nguyên vật liệu (sắp xếp tên tăng dần) · Nhóm · ĐVT · SL tồn · Tồn đầu kỳ · SL nhập · SL xuất;
     số lượng hiện 2 số lẻ (8,00), số âm màu đỏ, phân trang.
   - Popup Chi tiết nhập – xuất – tồn: dòng Tồn đầu kỳ, mỗi chứng từ trong kỳ, tồn cộng dồn, dòng Cộng; Xuất khẩu, Phóng to.
   - Số liệu do máy chủ tính (TongHopTonKhoUtil).
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-tk]');
    if (!goc) return;
    const dm = JSON.parse(document.getElementById('du-lieu-kho').textContent).dm;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vnTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const vnSo = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 });
    const tien = n => vnTien.format(Math.round(Number(n) || 0));
    const so = n => vnSo.format(Number(n) || 0);
    // Lưới tổng hợp: số lượng 2 số lẻ như CUKCUK (8,00 · 1.000,00 · -32,00), số 0 vẫn hiện 0,00.
    const vnSo2 = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const so2 = n => vnSo2.format(Number(n) || 0);
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngayVn = s => { if (!s) return ''; const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()}`; };
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const tk = window.EnkaTimKiem;
    const khopChu = (chu, v) => tk ? tk.khopTuKhoa(chu, v) : String(chu ?? '').toLowerCase().includes(v.toLowerCase());
    // Ô số: âm → đỏ (lớp tk-am); 0 hiện trống cho bảng đỡ rối (như CUKCUK), trừ cột tồn.
    const oSo = (v, dang, giuSo0 = false) => {
        const n = Number(v) || 0;
        return `<td class="cot-tien${n < 0 ? ' tk-am' : ''}">${n === 0 && !giuSo0 ? '' : dang(n)}</td>`;
    };
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }

    // ===================== ĐIỀU KIỆN LỌC =====================
    const oKy = $('[data-tk-ky]'), oTu = $('[data-tk-tu]'), oDen = $('[data-tk-den]'), oKho = $('[data-tk-kho]');
    // Ô Kho dạng bảng Mã | Tên (giống CUKCUK): bấm vào hiện tất cả kho, dòng đầu "--Tất cả--"; gõ để lọc.
    const TAT_CA = { id: '', ma: '', ten: '--Tất cả--' };
    let khoId = '';
    function datKho(k) {
        const moi = String(k?.id ?? '');
        oKho.value = (k || TAT_CA).ten;
        oKho.classList.remove('co-loi');
        if (moi === khoId) return;
        khoId = moi; layDs();
    }
    window.EnkaOChon.gan(oKho, {
        layDs: () => [TAT_CA, ...(dm.kho || [])],
        cot: [{ ten: 'Mã', lay: k => k.ma, rong: '110px' }, { ten: 'Tên', lay: k => k.ten }],
        chuoi: k => k.ten, rongToiThieu: 320, moKhiBam: true,
        khiChon: k => datKho(k.id ? k : null),
        khiKhongKhop: chu => {
            const k = chu && (dm.kho || []).find(x => x.ma.toLowerCase() === chu.toLowerCase());
            if (k || !chu) { datKho(k || null); return; }
            oKho.value = (dm.kho || []).find(x => String(x.id) === khoId)?.ten ?? TAT_CA.ten;
            thongBao(`Không có kho "${chu}". Chọn trong danh sách.`, 'loi');
        }
    });
    function apKy() { const k = window.EnkaKy.tinh(oKy.value); if (k) { oTu.value = window.EnkaKy.iso(k[0]); oDen.value = window.EnkaKy.iso(k[1]); } }
    apKy();
    oKy.addEventListener('change', () => { apKy(); layDs(); });
    [oTu, oDen].forEach(o => o.addEventListener('change', () => { oKy.value = 'Khac'; }));

    // Điều kiện của lần Lấy dữ liệu gần nhất – Chi tiết dùng đúng điều kiện đang hiển thị.
    // Xem Tất cả kho: phiếu chuyển kho không tính vào Nhập / Xuất (hàng chỉ đổi chỗ trong nhà hàng).
    let dk = null;
    function docDieuKien() {
        if (!oTu.value || !oDen.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); return null; }
        if (oTu.value > oDen.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); return null; }
        return { tuNgay: oTu.value, denNgay: oDen.value, khoId, tinhChuyen: false };
    }
    const chuoi = (d, them = {}) => new URLSearchParams({ tuNgay: d.tuNgay, denNgay: d.denNgay, ...(d.khoId ? { khoId: d.khoId } : {}), tinhChuyen: d.tinhChuyen, ...them }).toString();

    // ===================== BẢNG TỔNG HỢP =====================
    const than = $('[data-tk-than]'), trong = $('[data-tk-trong]');
    let ds = [], dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-tk-phan-trang]'), { layDong: () => dongKhop, donVi: 'nguyên vật liệu', khiNap: () => layDs() });

    async function layDs() {
        const d = docDieuKien();
        if (!d) return;
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            const kq = await getJson(`/TongHopTonKho/DuLieu?${chuoi(d)}`);
            ds = kq.dong; dk = d;
            // Dòng mô tả bộ lọc đã bỏ khỏi màn hình (Yên chốt 06/12); bản In / Excel vẫn ghi điều kiện lọc.
            napLoc('nhom'); napLoc('donVi');
            veBang();
        } catch (loi) { ds = []; dk = null; veBang(); trong.textContent = loi.message; thongBao(loi.message, 'loi'); }
    }
    function napLoc(cot) {
        const o = $(`[data-tk-loc="${cot}"]`), giu = o.value;
        o.innerHTML = '<option value="">--Tất cả--</option>' + [...new Set(ds.map(r => r[cot]).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'vi'))
            .map(x => `<option>${maHoa(x)}</option>`).join('');
        o.value = [...o.options].some(x => x.value === giu) ? giu : '';
    }
    const duoiToiThieu = r => Number(r.toiThieu) > 0 && Number(r.slCuoi) < Number(r.toiThieu);
    function khop(r) {
        return $$('[data-tk-loc]').every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.tkLoc;
            if (o.tagName === 'SELECT') return r[cot] === v;
            // Ô NVL: khớp tên (hoặc mã) nguyên vật liệu, không phân biệt dấu.
            return khopChu(String(r.ten ?? ''), v) || khopChu(String(r.ma ?? ''), v);
        });
    }
    const ssTen = new Intl.Collator('vi', { sensitivity: 'base' });
    function veBang() {
        const loc = ds.filter(khop).sort((x, y) => ssTen.compare(x.ten ?? '', y.ten ?? ''));
        than.innerHTML = loc.map(r => `<tr data-nvl="${r.nvlId}" class="${duoiToiThieu(r) ? 'kho-duoi-toi-thieu' : ''}" title="${duoiToiThieu(r) ? `Tồn cuối dưới tồn tối thiểu (${so(r.toiThieu)} ${maHoa(r.donVi)})` : ''}">
            <td class="tk-xem"><a href="#" class="tk-ten" data-tk-ct="${r.nvlId}" title="Xem chi tiết nhập – xuất – tồn">${window.EnkaBieuTuong ? window.EnkaBieuTuong('file-pen') : ''}Xem chi tiết</a></td>
            <td class="tk-c-ten">${maHoa(r.ten)}</td><td>${maHoa(r.nhom)}</td><td class="tk-c-dvt">${maHoa(r.donVi)}</td>
            ${oSo(r.slCuoi, so2, true)}${oSo(r.slDau, so2, true)}${oSo(r.slNhap, so2, true)}${oSo(r.slXuat, so2, true)}</tr>`).join('');
        dongKhop = [...than.rows];
        trong.hidden = loc.length > 0;
        trong.textContent = ds.length ? 'Không có nguyên vật liệu phù hợp bộ lọc.' : 'Không có phát sinh nhập – xuất – tồn trong kỳ đã chọn.';
        phanTrang.veLaiTuDau();
    }
    $$('[data-tk-loc]').forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', veBang));
    $('[data-tk-lay]').addEventListener('click', layDs);

    // Xuất khẩu Excel của popup Chi tiết: tải tệp qua fetch để lỗi điều kiện hiện bằng toast (không mở trang trắng).
    async function taiTep(url) {
        window.EnkaUtil?.hienThiDangTai?.('Đang tạo tệp Excel...');
        try {
            const ph = await fetch(url, { credentials: 'same-origin' });
            if (!ph.ok) { const kq = await ph.json().catch(() => ({})); thongBao(kq.thongBao || 'Không xuất khẩu được.', 'loi'); return; }
            const ten = (/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(ph.headers.get('Content-Disposition') || '') || [])[1] || 'TongHopTonKho.xlsx';
            const a = document.createElement('a');
            a.href = URL.createObjectURL(await ph.blob()); a.download = decodeURIComponent(ten);
            document.body.appendChild(a); a.click(); a.remove();
            setTimeout(() => URL.revokeObjectURL(a.href), 2000);
        } catch { thongBao('Không xuất khẩu được. Kiểm tra kết nối rồi thử lại.', 'loi'); }
        finally { window.EnkaUtil?.anDangTai?.(); }
    }

    // ===================== CHI TIẾT NHẬP – XUẤT – TỒN =====================
    const hop = 'hop-ct-ton', cuaSo = $(`#${hop} .enka-popup-cua-so`);
    const thanCt = $('[data-tkc-than]'), chanCt = $('[data-tkc-chan]'), trongCt = $('[data-tkc-trong]');
    let ctDangMo = null;
    than.addEventListener('click', e => {
        const a = e.target.closest('[data-tk-ct]');
        if (!a) return;
        e.preventDefault();
        moChiTiet(Number(a.dataset.tkCt));
    });
    async function moChiTiet(nvlId) {
        const d = dk || docDieuKien();
        if (!d) return;
        window.EnkaUtil?.hienThiDangTai?.('Đang lấy chi tiết...');
        let kq;
        try { kq = await getJson(`/TongHopTonKho/ChiTiet?${chuoi(d, { nvlId })}`); }
        catch (loi) { thongBao(loi.message, 'loi'); return; }
        finally { window.EnkaUtil?.anDangTai?.(); }
        ctDangMo = { nvlId, d };
        $(`#tieu-de-${hop}`).textContent = `Chi tiết nhập xuất tồn – ${kq.nvl.ten}`;
        $('[data-tkc-nvl]').textContent = `${kq.nvl.ma} – ${kq.nvl.ten}`;
        $('[data-tkc-mo-ta]').textContent = `${kq.moTa} · ĐVT: ${kq.nvl.donVi}${kq.nvl.nhom ? ` · Nhóm: ${kq.nvl.nhom}` : ''}`;
        thanCt.innerHTML = kq.dong.map(r => r.dauKy
            ? `<tr class="tk-dau-ky"><td>${maHoa(r.loaiChungTu)}</td><td></td><td></td><td class="tk-dien-giai">${maHoa(r.dienGiai)}</td><td>${maHoa(r.donVi)}</td>
                <td></td><td></td><td></td><td></td>${oSo(r.slTon, so, true)}${oSo(r.gtTon, tien, true)}<td class="tk-ghi-chu"></td></tr>`
            : `<tr><td>${maHoa(r.loaiChungTu)}</td><td class="cot-ngay">${ngayVn(r.ngay)}</td>
                <td class="cot-so-ct"><a href="/Kho/In/${r.phieuId}" target="_blank" rel="noopener" title="Xem / in phiếu ${maHoa(r.so)}">${maHoa(r.so)}</a></td>
                <td class="tk-dien-giai">${maHoa(r.dienGiai)}</td><td>${maHoa(r.donVi)}</td>
                ${oSo(r.slNhap, so)}${oSo(r.gtNhap, tien)}${oSo(r.slXuat, so)}${oSo(r.gtXuat, tien)}${oSo(r.slTon, so, true)}${oSo(r.gtTon, tien, true)}
                <td class="tk-ghi-chu">${maHoa(r.ghiChu)}</td></tr>`).join('');
        const ps = kq.dong.filter(r => !r.dauKy), cuoi = kq.dong[kq.dong.length - 1];
        const cong = c => ps.reduce((s, r) => s + Number(r[c] || 0), 0);
        chanCt.innerHTML = `<tr class="qt-dong-tong"><td colspan="5">Cộng (${ps.length} chứng từ)</td>
            ${oSo(cong('slNhap'), so, true)}${oSo(cong('gtNhap'), tien, true)}${oSo(cong('slXuat'), so, true)}${oSo(cong('gtXuat'), tien, true)}
            ${oSo(cuoi.slTon, so, true)}${oSo(cuoi.gtTon, tien, true)}<td></td></tr>`;
        trongCt.hidden = ps.length > 0;
        trongCt.textContent = 'Không có chứng từ nhập / xuất trong kỳ.';
        window.EnkaPopup.mo(hop);
    }
    $('[data-tkc-xuat]').addEventListener('click', () => { if (ctDangMo) taiTep(`/TongHopTonKho/XuatExcelChiTiet?${chuoi(ctDangMo.d, { nvlId: ctDangMo.nvlId })}`); });
    const nutPhongTo = $('[data-tkc-phong-to]');
    nutPhongTo.addEventListener('click', () => {
        const to = cuaSo.classList.toggle('tk-phong-to');
        nutPhongTo.setAttribute('aria-pressed', String(to));
        nutPhongTo.querySelector('span').textContent = to ? 'Thu nhỏ' : 'Phóng to';
    });

    // Chọn thẻ Tổng hợp tồn kho (kho.js phát sự kiện) → tải lại (số liệu đổi khi lập / xóa phiếu ở thẻ khác).
    document.addEventListener('kho:the', e => { if (e.detail.the === 'ton-kho') layDs(); });
    if (!goc.hidden) layDs();
})();
