/* ===========================================================================
   ENKANOMIYA - BÁO CÁO › TỔNG HỢP NHẬP - XUẤT - TỒN KHO (giống CUKCUK)
   - Điều kiện (kỳ, Từ – Đến, Kho, Nhóm NVL, ĐVT) do máy chủ chuẩn hóa, ghi ở data-* của trang; đổi bằng Chọn báo cáo / Lấy dữ liệu
     (util/bao-cao/khung-bao-cao.js). Số liệu lấy từ /TongHopTonKho/DuLieu (TongHopTonKhoUtil).
   - Lưới: STT · Mã NVL · Tên NVL (chữ xanh, bấm mở chi tiết) · Nhóm NVL · ĐVT · Tồn đầu kỳ / Nhập / Xuất / Tồn cuối kỳ (SL + Giá trị).
     Hàng lọc: chữ thì chứa (không phân biệt dấu), số thì ≤ / ≥ / =. Dòng tổng chỉ cộng giá trị. SL 2 số lẻ (8,00), giá trị số nguyên.
   - Popup Chi tiết nhập – xuất – tồn dùng chung với Kho › Tổng hợp tồn kho (_NoiDungChiTietTonKho).
   ======================================================================== */
(() => {
    'use strict';
    const goc = document.querySelector('[data-nxt]');
    if (!goc) return;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const vnSl = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const vnGt = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const vnSo = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 3 });
    const sl = n => vnSl.format(Number(n) || 0);
    const gt = n => vnGt.format(Math.round(Number(n) || 0));
    const so = n => vnSo.format(Number(n) || 0);
    const hai = n => String(n).padStart(2, '0');
    const ngayVn = s => { if (!s) return ''; const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()}`; };
    const tk = window.EnkaTimKiem;
    const khopChu = (chu, v) => tk ? tk.khopTuKhoa(chu, v) : String(chu ?? '').toLowerCase().includes(v.toLowerCase());
    // Chi tiết (popup) giữ cách hiển thị cũ: số âm đỏ, số 0 để trống trừ cột tồn.
    const oSoCt = (v, dang, giuSo0 = false) => { const n = Number(v) || 0; return `<td class="cot-tien${n < 0 ? ' tk-am' : ''}">${n === 0 && !giuSo0 ? '' : dang(n)}</td>`; };
    async function getJson(url) {
        const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được dữ liệu.');
        return kq;
    }

    // ===================== ĐIỀU KIỆN (từ máy chủ) =====================
    const dk = { tuNgay: goc.dataset.tu, denNgay: goc.dataset.den, khoId: goc.dataset.kho || '', nhom: goc.dataset.nhom || '', donVi: goc.dataset.donVi || '' };
    const chuoi = (them = {}) => {
        const ts = new URLSearchParams({ tuNgay: dk.tuNgay, denNgay: dk.denNgay, tinhChuyen: 'false', ...them });
        ['khoId', 'nhom', 'donVi'].forEach(k => { if (dk[k]) ts.set(k, dk[k]); });
        return ts.toString();
    };

    // ===================== LƯỚI =====================
    const than = $('[data-nxt-than]'), trong = $('[data-nxt-trong]');
    let ds = [], dongKhop = [];
    const phanTrang = window.EnkaPhanTrang.gan($('[data-nxt-phan-trang]'), { layDong: () => dongKhop, donVi: 'kết quả', khiNap: () => layDs() });
    const SO = ['slDau', 'gtDau', 'slNhap', 'gtNhap', 'slXuat', 'gtXuat', 'slCuoi', 'gtCuoi'];
    const docSo = v => Number(String(v).replace(/\./g, '').replace(',', '.'));

    async function layDs() {
        trong.hidden = false; trong.textContent = 'Đang lấy dữ liệu...'; than.innerHTML = '';
        try {
            ds = (await getJson(`/TongHopTonKho/DuLieu?${chuoi()}`)).dong;
        } catch (loi) { ds = []; thongBao(loi.message, 'loi'); }
        veBang();
        window.EnkaKhungBaoCao?.datDuLieu(ds.length > 0, `/TongHopTonKho/XuatExcel?${chuoi()}`, `/TongHopTonKho/In?${chuoi()}`);
    }
    function khop(r) {
        return $$('[data-nxt-loc]').every(o => {
            const v = o.value.trim();
            if (!v) return true;
            const cot = o.dataset.nxtLoc;
            if (!SO.includes(cot)) return khopChu(String(r[cot] ?? ''), v);
            const so = docSo(v);
            if (Number.isNaN(so)) return true;
            const g = Number(r[cot]) || 0, pt = $(`[data-nxt-pt="${cot}"]`).value;
            return pt === 'ge' ? g >= so : pt === 'eq' ? g === so : g <= so;
        });
    }
    function veBang() {
        const loc = ds.filter(khop);
        than.innerHTML = loc.map((r, i) => `<tr data-nvl="${r.nvlId}">
            <td class="tk-stt">${i + 1}</td><td class="nxt-ma">${maHoa(r.ma)}</td>
            <td class="nxt-ten"><a href="#" class="tk-ten" data-nxt-ct="${r.nvlId}" title="Xem chi tiết nhập – xuất – tồn">${maHoa(r.ten)}</a></td>
            <td>${maHoa(r.nhom)}</td><td>${maHoa(r.donVi)}</td>
            ${[['slDau', sl], ['gtDau', gt], ['slNhap', sl], ['gtNhap', gt], ['slXuat', sl], ['gtXuat', gt], ['slCuoi', sl], ['gtCuoi', gt]]
                .map(([c, f]) => `<td class="cot-tien">${f(r[c])}</td>`).join('')}</tr>`).join('');
        dongKhop = [...than.rows];
        trong.hidden = loc.length > 0;
        trong.textContent = ds.length ? 'Không có nguyên vật liệu phù hợp bộ lọc.' : 'Không có phát sinh nhập – xuất – tồn trong kỳ đã chọn.';
        ['gtDau', 'gtNhap', 'gtXuat', 'gtCuoi'].forEach(c => { $(`[data-nxt-tong="${c}"]`).textContent = gt(loc.reduce((s, r) => s + Number(r[c] || 0), 0)); });
        phanTrang.veLaiTuDau();
    }
    $$('[data-nxt-loc]').forEach(o => o.addEventListener('input', veBang));
    $$('[data-nxt-pt]').forEach(o => o.addEventListener('change', veBang));

    // ===================== CHI TIẾT NHẬP – XUẤT – TỒN =====================
    const hop = 'hop-ct-ton', cuaSo = $(`#${hop} .enka-popup-cua-so`);
    const thanCt = $('[data-tkc-than]'), chanCt = $('[data-tkc-chan]'), trongCt = $('[data-tkc-trong]');
    let ctDangMo = null;
    than.addEventListener('click', e => {
        const a = e.target.closest('[data-nxt-ct]');
        if (!a) return;
        e.preventDefault();
        moChiTiet(Number(a.dataset.nxtCt));
    });
    async function moChiTiet(nvlId) {
        window.EnkaUtil?.hienThiDangTai?.('Đang lấy chi tiết...');
        let kq;
        try { kq = await getJson(`/TongHopTonKho/ChiTiet?${chuoi({ nvlId })}`); }
        catch (loi) { thongBao(loi.message, 'loi'); return; }
        finally { window.EnkaUtil?.anDangTai?.(); }
        ctDangMo = nvlId;
        $(`#tieu-de-${hop}`).textContent = `Chi tiết nhập xuất tồn – ${kq.nvl.ten}`;
        $('[data-tkc-nvl]').textContent = `${kq.nvl.ma} – ${kq.nvl.ten}`;
        $('[data-tkc-mo-ta]').textContent = `${kq.moTa} · ĐVT: ${kq.nvl.donVi}${kq.nvl.nhom ? ` · Nhóm: ${kq.nvl.nhom}` : ''}`;
        thanCt.innerHTML = kq.dong.map(r => r.dauKy
            ? `<tr class="tk-dau-ky"><td>${maHoa(r.loaiChungTu)}</td><td></td><td></td><td class="tk-dien-giai">${maHoa(r.dienGiai)}</td><td>${maHoa(r.donVi)}</td>
                <td></td><td></td><td></td><td></td>${oSoCt(r.slTon, so, true)}${oSoCt(r.gtTon, gt, true)}<td class="tk-ghi-chu"></td></tr>`
            : `<tr><td>${maHoa(r.loaiChungTu)}</td><td class="cot-ngay">${ngayVn(r.ngay)}</td>
                <td class="cot-so-ct"><a href="/Kho/In/${r.phieuId}" target="_blank" rel="noopener" title="Xem / in phiếu ${maHoa(r.so)}">${maHoa(r.so)}</a></td>
                <td class="tk-dien-giai">${maHoa(r.dienGiai)}</td><td>${maHoa(r.donVi)}</td>
                ${oSoCt(r.slNhap, so)}${oSoCt(r.gtNhap, gt)}${oSoCt(r.slXuat, so)}${oSoCt(r.gtXuat, gt)}${oSoCt(r.slTon, so, true)}${oSoCt(r.gtTon, gt, true)}
                <td class="tk-ghi-chu">${maHoa(r.ghiChu)}</td></tr>`).join('');
        const ps = kq.dong.filter(r => !r.dauKy), cuoi = kq.dong[kq.dong.length - 1];
        const cong = c => ps.reduce((s, r) => s + Number(r[c] || 0), 0);
        chanCt.innerHTML = `<tr class="qt-dong-tong"><td colspan="5">Cộng (${ps.length} chứng từ)</td>
            ${oSoCt(cong('slNhap'), so, true)}${oSoCt(cong('gtNhap'), gt, true)}${oSoCt(cong('slXuat'), so, true)}${oSoCt(cong('gtXuat'), gt, true)}
            ${oSoCt(cuoi.slTon, so, true)}${oSoCt(cuoi.gtTon, gt, true)}<td></td></tr>`;
        trongCt.hidden = ps.length > 0;
        trongCt.textContent = 'Không có chứng từ nhập / xuất trong kỳ.';
        window.EnkaPopup.mo(hop);
    }
    $('[data-tkc-xuat]').addEventListener('click', () => { if (ctDangMo) window.EnkaKhungBaoCao?.taiTep(`/TongHopTonKho/XuatExcelChiTiet?${chuoi({ nvlId: ctDangMo })}`); });
    const nutPhongTo = $('[data-tkc-phong-to]');
    nutPhongTo.addEventListener('click', () => {
        const to = cuaSo.classList.toggle('tk-phong-to');
        nutPhongTo.setAttribute('aria-pressed', String(to));
        nutPhongTo.querySelector('span').textContent = to ? 'Thu nhỏ' : 'Phóng to';
    });

    layDs();
})();
