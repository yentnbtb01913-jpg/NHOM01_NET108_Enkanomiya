/* ===========================================================================
   ENKANOMIYA - UTIL › PHÂN TRANG LƯỚI (dùng chung, giống chân lưới Danh mục › Thực đơn / CUKCUK)
   Cách dùng:
     const pt = EnkaPhanTrang.gan(chanLuoi, { layDong: () => [...các tr đang khớp bộ lọc], donVi: 'bản ghi', soBanGhi: 25 });
     pt.ve();          // gọi lại sau mỗi lần lọc / vẽ lại lưới
     pt.denDong(tr);   // chuyển tới trang chứa dòng tr
   Chân lưới tự sinh: |< < Trang [n] trên N > >| ⟳  Số bản ghi [25]  Hiển thị a - b trên n kết quả.
   Dòng không thuộc trang hiện tại được ẩn bằng thuộc tính hidden.
   ======================================================================== */
(() => {
    'use strict';

    const svg = d => `<svg class="enka-bieu-tuong-trang" viewBox="0 0 16 16" aria-hidden="true"><path d="${d}" /></svg>`;

    function gan(chan, tuyChon) {
        const tc = Object.assign({ soBanGhi: 25, donVi: 'kết quả', khiNap: null, cacMuc: [25, 50, 100, 200] }, tuyChon);
        let trang = 1, soBanGhi = tc.soBanGhi;
        chan.classList.add('enka-phan-trang', 'enka-phan-trang-thuc-don', 'enka-phan-trang-chung');
        chan.innerHTML = `
            <button type="button" data-pt="dau" aria-label="Trang đầu" title="Trang đầu">${svg('M6 3 2 8l4 5M13 3 9 8l4 5M2 3v10')}</button>
            <button type="button" data-pt="truoc" aria-label="Trang trước" title="Trang trước">${svg('m10 3-5 5 5 5')}</button>
            <span class="pt-vach" aria-hidden="true"></span>
            <span>Trang</span><input type="number" min="1" value="1" class="pt-so-trang" aria-label="Trang hiện tại" data-pt-trang />
            <span>trên <strong data-pt-tong>1</strong></span>
            <span class="pt-vach" aria-hidden="true"></span>
            <button type="button" data-pt="sau" aria-label="Trang sau" title="Trang sau">${svg('m6 3 5 5-5 5')}</button>
            <button type="button" data-pt="cuoi" aria-label="Trang cuối" title="Trang cuối">${svg('m3 3 4 5-4 5M10 3l4 5-4 5M14 3v10')}</button>
            ${tc.khiNap ? `<button type="button" data-pt="nap" aria-label="Nạp" title="Nạp">${svg('M13 7a5 5 0 10.1 2M13 3v4H9')}</button>` : ''}
            <span class="pt-vach" aria-hidden="true"></span>
            <label class="pt-so-ban-ghi"><span>Số bản ghi</span><select data-pt-so>${tc.cacMuc.map(n => `<option${n === soBanGhi ? ' selected' : ''}>${n}</option>`).join('')}</select></label>
            <output class="enka-ket-qua-thuc-don pt-ket-qua" data-pt-ket-qua></output>`;
        const oTrang = chan.querySelector('[data-pt-trang]');

        function ve() {
            const ds = tc.layDong();
            const tong = Math.max(1, Math.ceil(ds.length / soBanGhi));
            trang = Math.min(Math.max(1, trang), tong);
            const dau = (trang - 1) * soBanGhi;
            const tapHien = new Set(ds.slice(dau, dau + soBanGhi));
            ds.forEach(tr => { tr.hidden = !tapHien.has(tr); });
            oTrang.value = trang; oTrang.max = tong;
            chan.querySelector('[data-pt-tong]').textContent = tong;
            chan.querySelector('[data-pt="dau"]').disabled = chan.querySelector('[data-pt="truoc"]').disabled = trang <= 1;
            chan.querySelector('[data-pt="sau"]').disabled = chan.querySelector('[data-pt="cuoi"]').disabled = trang >= tong;
            chan.querySelector('[data-pt-ket-qua]').textContent = ds.length
                ? `Hiển thị ${dau + 1} - ${Math.min(dau + soBanGhi, ds.length)} trên ${ds.length} ${tc.donVi}` : 'Không có dữ liệu';
        }

        chan.addEventListener('click', e => {
            const nut = e.target.closest('[data-pt]');
            if (!nut || nut.disabled) return;
            const loai = nut.dataset.pt;
            if (loai === 'nap') { tc.khiNap?.(); return; }
            if (loai === 'dau') trang = 1;
            else if (loai === 'truoc') trang--;
            else if (loai === 'sau') trang++;
            else if (loai === 'cuoi') trang = Number.MAX_SAFE_INTEGER;
            ve();
        });
        oTrang.addEventListener('change', () => { trang = Number(oTrang.value) || 1; ve(); });
        chan.querySelector('[data-pt-so]').addEventListener('change', e => { soBanGhi = Number(e.target.value) || 25; trang = 1; ve(); });

        return {
            ve,
            veLaiTuDau() { trang = 1; ve(); },
            denDong(tr) {
                const ds = tc.layDong();
                const i = ds.indexOf(tr);
                if (i >= 0) { trang = Math.floor(i / soBanGhi) + 1; ve(); }
            }
        };
    }

    window.EnkaPhanTrang = { gan };
})();
