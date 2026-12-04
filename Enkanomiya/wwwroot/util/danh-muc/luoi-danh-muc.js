/* ===========================================================================
   ENKANOMIYA - UTIL › LƯỚI DANH MỤC (dùng chung cho các trang Danh mục kiểu CUKCUK)
   Cách dùng:
     const luoi = EnkaLuoiDanhMuc.gan({
         bang,                       // <table> có tbody chứa các <tr data-id>
         chanPhanTrang,              // <footer> rỗng để EnkaPhanTrang vẽ chân lưới
         trong,                      // phần tử báo "Không có dòng phù hợp" (tùy chọn)
         donVi: 'nguyên vật liệu',   // chữ ở chân lưới
         khiChon: tr => {},          // bật/tắt nút Sửa, Xóa...
         khiMo: tr => {},            // nháy đúp hoặc Enter trên dòng
         khiNap: () => {}            // nút Nạp ở chân lưới
     });
   Ô lọc: <input|select data-loc-cot="chỉ số cột">. Ô cần giá trị lọc khác chữ hiển thị thì đặt data-loc-gia-tri trên <td>.
   ======================================================================== */
(() => {
    'use strict';

    function gan(tc) {
        const bang = tc.bang;
        const than = bang.tBodies[0];
        const oLoc = [...bang.querySelectorAll('[data-loc-cot]')];
        const tk = window.EnkaTimKiem;
        const dongDuLieu = () => [...than.rows].filter(tr => tr.dataset.id);
        let dongChon = null;
        let dongKhop = dongDuLieu();

        function chonDong(tr) {
            dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
            dongChon = tr || null;
            tr?.classList.add('enka-dong-duoc-chon');
            tc.khiChon?.(dongChon);
        }
        than.addEventListener('click', e => { const tr = e.target.closest('tr[data-id]'); if (tr) chonDong(tr); });
        than.addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-id]'); if (tr) { chonDong(tr); tc.khiMo?.(tr); } });
        than.addEventListener('keydown', e => {
            const tr = e.target.closest('tr[data-id]');
            if (!tr) return;
            if (e.key === 'Enter') { e.preventDefault(); chonDong(tr); tc.khiMo?.(tr); }
            if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
                e.preventDefault();
                const ds = dongKhop.filter(x => !x.hidden);
                const tiep = ds[ds.indexOf(tr) + (e.key === 'ArrowDown' ? 1 : -1)];
                if (tiep) { chonDong(tiep); tiep.focus(); }
            }
        });

        const phanTrang = window.EnkaPhanTrang.gan(tc.chanPhanTrang, {
            layDong: () => dongKhop, donVi: tc.donVi || 'kết quả', soBanGhi: 100, cacMuc: [25, 50, 100, 200], khiNap: tc.khiNap
        });

        function giaTriO(tr, cot) {
            const o = tr.cells[cot];
            return (o?.dataset.locGiaTri ?? o?.textContent ?? '').trim();
        }
        function locBang() {
            dongKhop = dongDuLieu().filter(tr => oLoc.every(o => {
                const giaTri = o.value.trim();
                if (!giaTri) return true;
                const chu = giaTriO(tr, Number(o.dataset.locCot));
                if (o.tagName === 'SELECT') return chu === giaTri;
                return tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase());
            }));
            dongDuLieu().forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
            if (tc.trong) tc.trong.hidden = dongKhop.length > 0;
            phanTrang.veLaiTuDau ? phanTrang.veLaiTuDau() : phanTrang.ve();
            if (dongChon?.hidden) chonDong(null);
        }
        oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', locBang));
        locBang();

        function denDong(id) {
            const tr = than.querySelector(`tr[data-id="${CSS.escape(String(id))}"]`);
            if (!tr) return;
            if (!dongKhop.includes(tr)) { oLoc.forEach(o => { o.value = ''; }); locBang(); }
            phanTrang.denDong?.(tr);
            chonDong(tr);
            tr.scrollIntoView({ block: 'nearest' });
        }

        return { chonDong, dongChon: () => dongChon, locBang, denDong };
    }

    window.EnkaLuoiDanhMuc = { gan };
})();
