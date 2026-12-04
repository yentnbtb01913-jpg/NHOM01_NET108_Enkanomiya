/* ===========================================================================
   ENKANOMIYA - TIỆN ÍCH BIỂU ĐỒ (Lab 6 – Bài 3)
   - Vẽ biểu đồ cột / đường bằng SVG tự viết, không dùng thư viện ngoài (Chart.js...).
   - Cách dùng: <div data-bieu-do></div> + <script type="application/json" data-bieu-do-du-lieu>{...}</script>
     Dữ liệu: { kieu: "cot" | "duong", tieuDe, phuDe, donVi, diem: [{ nhan, giaTri, chu }] }
   - Tự vẽ lại khi đổi kích thước cửa sổ để chữ không bị nhỏ trên điện thoại.
   ======================================================================== */
(() => {
    'use strict';

    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const MAU = { cot: '#197eb9', cotDau: '#0f5f8f', duong: '#2e9e5b', vung: '#3fb16b', luoi: '#dfe5e8', truc: '#6a7c87', chu: '#647983' };

    // Số trên trục rút gọn (1,2 tr; 3 tỷ); số đầy đủ nằm trong chú thích khi rê chuột.
    function rutGon(n) {
        const a = Math.abs(n);
        if (a >= 1e9) return (n / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tỷ';
        if (a >= 1e6) return (n / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tr';
        if (a >= 1e3) return (n / 1e3).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' k';
        return vn.format(n);
    }

    // Bước chia trục "đẹp" (1, 2, 5 × 10^n) để nhãn trục là số tròn.
    function buocDep(x, soNguyen) {
        if (!(x > 0)) return 1;
        const mu = Math.pow(10, Math.floor(Math.log10(x))), f = x / mu;
        const buoc = (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * mu;
        return soNguyen ? Math.max(1, Math.round(buoc)) : buoc;
    }

    // Khung chung: lưới ngang, nhãn trục Y; trả về hàm đổi giá trị sang tọa độ.
    function khung(o, soDiem, giaTriMax, soNguyen) {
        const w = Math.round(Math.max(360, Math.min(1100, o.clientWidth || 940)));
        const h = w < 600 ? 280 : 320, l = 60, r = 16, top = 28, bottom = 72;
        const plotW = w - l - r, plotH = h - top - bottom;
        const buoc = buocDep(Math.max(giaTriMax, 0) / 4 || 1, soNguyen);
        const max = Math.max(buoc, Math.ceil(Math.max(giaTriMax, 0) / buoc) * buoc);
        const y = v => top + plotH * (max - v) / max;
        const phan = [];
        for (let v = max; v >= -buoc / 2; v -= buoc) {
            const yy = y(v);
            phan.push(`<line x1="${l}" y1="${yy}" x2="${w - r}" y2="${yy}" stroke="${MAU.luoi}"/>`);
            phan.push(`<text x="${l - 8}" y="${yy + 4}" text-anchor="end" fill="${MAU.chu}" font-size="12">${rutGon(Math.round(v * 100) / 100)}</text>`);
        }
        return { w, h, l, r, top, plotW, plotH, y, phan, buoc: plotW / Math.max(1, soDiem) };
    }

    // Nhãn dưới trục X nằm nghiêng; ô hẹp thì cách vài mốc mới ghi để chữ không chồng lên nhau.
    function nhanTrucX(k, dsNhan, nghieng) {
        // Nhãn nghiêng (ngày): ô hẹp thì cách vài mốc; nhãn ngang (tên món, ít cột) luôn ghi đủ và tự xuống dòng.
        const day = k.top + k.plotH, cach = nghieng ? Math.max(1, Math.ceil(26 / k.buoc)) : 1;
        dsNhan.forEach((nhan, i) => {
            if (i % cach !== 0 && i !== dsNhan.length - 1) return;
            const x = k.l + k.buoc * (i + 0.5);
            if (nghieng) {
                k.phan.push(`<text x="${x}" y="${day + 17}" text-anchor="end" transform="rotate(-35 ${x} ${day + 17})" fill="#65727a" font-size="11">${maHoa(nhan)}</text>`);
            } else {
                // Tên món: ngắt tối đa 2 dòng, dài quá thì cắt bớt và thêm "…".
                const tu = String(nhan).split(' '), dong = [''];
                const toiDa = Math.max(6, Math.floor(k.buoc / 7));
                tu.forEach(t => { const cuoi = dong.length - 1; if ((dong[cuoi] + ' ' + t).trim().length > toiDa && dong[cuoi]) dong.push(t); else dong[cuoi] = (dong[cuoi] + ' ' + t).trim(); });
                if (dong.length > 2) { dong.length = 2; dong[1] = dong[1].slice(0, toiDa - 1) + '…'; }
                dong.forEach((d, j) => k.phan.push(`<text x="${x}" y="${day + 18 + j * 15}" text-anchor="middle" fill="#3f4e57" font-size="12">${maHoa(d)}</text>`));
            }
        });
    }

    const boc = (k, nhan) => `<svg viewBox="0 0 ${k.w} ${k.h}" role="img" aria-label="${maHoa(nhan)}">${k.phan.join('')}</svg>`;

    // Biểu đồ cột: số liệu ghi trên đầu cột, cột cao nhất tô đậm hơn.
    function veCot(o, cauHinh) {
        const ds = cauHinh.diem;
        const lon = Math.max(...ds.map(d => Number(d.giaTri) || 0));
        const k = khung(o, ds.length, lon, true);
        const bw = Math.min(86, k.buoc * 0.56);
        ds.forEach((d, i) => {
            const v = Number(d.giaTri) || 0, x = k.l + k.buoc * i + (k.buoc - bw) / 2, yy = k.y(v);
            k.phan.push(`<rect x="${x}" y="${yy}" width="${bw}" height="${k.y(0) - yy}" rx="3" fill="${v === lon ? MAU.cotDau : MAU.cot}"><title>${maHoa(d.nhan)}: ${maHoa(d.chu || vn.format(v))}</title></rect>`);
            k.phan.push(`<text x="${x + bw / 2}" y="${yy - 7}" text-anchor="middle" fill="#1f2d35" font-size="13" font-weight="700">${vn.format(v)}</text>`);
        });
        k.phan.push(`<line x1="${k.l}" y1="${k.y(0)}" x2="${k.w - k.r}" y2="${k.y(0)}" stroke="${MAU.truc}"/>`);
        nhanTrucX(k, ds.map(d => d.nhan), false);
        o.innerHTML = boc(k, cauHinh.tieuDe);
    }

    // Biểu đồ đường có vùng tô; mỗi điểm có chú thích khi rê chuột.
    function veDuong(o, cauHinh) {
        const ds = cauHinh.diem;
        const k = khung(o, ds.length, Math.max(...ds.map(d => Number(d.giaTri) || 0)), false);
        const diem = ds.map((d, i) => [k.l + k.buoc * (i + 0.5), k.y(Number(d.giaTri) || 0)]);
        const duong = diem.map((p, i) => (i ? 'L' : 'M') + p[0].toFixed(1) + ' ' + p[1].toFixed(1)).join(' ');
        const day = k.y(0).toFixed(1);
        k.phan.push(`<defs><linearGradient id="enka-bd-vung" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${MAU.vung}" stop-opacity=".32"/><stop offset="1" stop-color="${MAU.vung}" stop-opacity="0"/></linearGradient></defs>`);
        if (diem.length > 1) k.phan.push(`<path d="${duong} L ${diem[diem.length - 1][0].toFixed(1)} ${day} L ${diem[0][0].toFixed(1)} ${day} Z" fill="url(#enka-bd-vung)"/>`);
        k.phan.push(`<path d="${duong}" fill="none" stroke="${MAU.duong}" stroke-width="2.6" stroke-linejoin="round"/>`);
        diem.forEach((p, i) => k.phan.push(`<circle cx="${p[0]}" cy="${p[1]}" r="${ds[i].giaTri > 0 ? 3.6 : 2.2}" fill="${ds[i].giaTri > 0 ? MAU.duong : '#b8c4ca'}"><title>${maHoa(ds[i].chu || ds[i].nhan + ': ' + vn.format(ds[i].giaTri))}</title></circle>`));
        k.phan.push(`<line x1="${k.l}" y1="${k.y(0)}" x2="${k.w - k.r}" y2="${k.y(0)}" stroke="${MAU.truc}"/>`);
        nhanTrucX(k, ds.map(d => d.nhan), true);
        o.innerHTML = boc(k, cauHinh.tieuDe);
    }

    function ve(o, cauHinh) {
        if (!cauHinh || !Array.isArray(cauHinh.diem) || !cauHinh.diem.some(d => Number(d.giaTri) > 0)) {
            o.innerHTML = '<p class="enka-bd-trong">Chưa có số liệu trong khoảng ngày đã chọn.</p>';
            return;
        }
        (cauHinh.kieu === 'duong' ? veDuong : veCot)(o, cauHinh);
    }

    function khoiTao() {
        document.querySelectorAll('[data-bieu-do]').forEach(o => {
            const nguon = o.parentElement.querySelector('[data-bieu-do-du-lieu]');
            let cauHinh = null;
            try { cauHinh = JSON.parse(nguon?.textContent || 'null'); } catch { cauHinh = null; }
            o._enkaBieuDo = cauHinh;
            ve(o, cauHinh);
        });
    }

    let hen = 0;
    window.addEventListener('resize', () => {
        clearTimeout(hen);
        hen = setTimeout(() => document.querySelectorAll('[data-bieu-do]').forEach(o => ve(o, o._enkaBieuDo)), 150);
    });

    window.EnkaBieuDo = { ve, khoiTao };
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', khoiTao); else khoiTao();
})();
