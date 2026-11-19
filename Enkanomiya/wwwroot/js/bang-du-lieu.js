// Lưới dữ liệu dùng chung: mỗi khung tự quản lý bộ lọc và phân trang của chính nó.
(() => {
    function chuanHoa(giaTri) {
        return (giaTri || '').trim().toLocaleLowerCase('vi');
    }

    function khoiTaoBang(khung) {
        const bang = khung.querySelector('table');
        if (!bang) return;

        const cacDong = [...bang.querySelectorAll('tbody tr')];
        const cacOloc = [...khung.querySelectorAll('[data-loc-cot]')];
        const oTrang = khung.querySelector('[data-trang-hien-tai]');
        const oTongTrang = khung.querySelector('[data-tong-trang]');
        const oKetQua = khung.querySelector('[data-ket-qua-bang]');
        const kichThuoc = Number(khung.dataset.kichThuocTrang) || 100;
        let trang = 1;

        function layDongDaLoc() {
            return cacDong.filter(dong => cacOloc.every(oLoc => {
                const cot = Number(oLoc.dataset.locCot);
                const giaTri = chuanHoa(oLoc.value);
                return !giaTri || chuanHoa(dong.cells[cot]?.textContent).includes(giaTri);
            }));
        }

        function veBang() {
            const cacDongDaLoc = layDongDaLoc();
            const tongKetQua = cacDongDaLoc.length;
            const tongTrang = Math.max(1, Math.ceil(tongKetQua / kichThuoc));
            trang = Math.min(Math.max(1, trang), tongTrang);
            const batDau = (trang - 1) * kichThuoc;
            const ketThuc = Math.min(batDau + kichThuoc, tongKetQua);

            cacDong.forEach(dong => {
                const viTri = cacDongDaLoc.indexOf(dong);
                dong.hidden = viTri < batDau || viTri >= ketThuc;
            });
            if (oTrang) oTrang.textContent = String(trang);
            if (oTongTrang) oTongTrang.textContent = String(tongTrang);
            if (oKetQua) {
                oKetQua.textContent = tongKetQua === 0
                    ? 'Không có dữ liệu'
                    : `Hiển thị ${batDau + 1} - ${ketThuc} trên ${tongKetQua} kết quả`;
            }
            khung.querySelectorAll('[data-chuyen-trang]').forEach(nut => {
                const huong = nut.dataset.chuyenTrang;
                nut.disabled = tongKetQua === 0 || (trang === 1 && (huong === 'dau' || huong === 'truoc')) ||
                    (trang === tongTrang && (huong === 'sau' || huong === 'cuoi'));
            });
        }

        cacOloc.forEach(oLoc => {
            const suKien = oLoc.tagName === 'SELECT' ? 'change' : 'input';
            oLoc.addEventListener(suKien, () => { trang = 1; veBang(); });
        });
        khung.querySelectorAll('[data-chuyen-trang]').forEach(nut => nut.addEventListener('click', () => {
            const huong = nut.dataset.chuyenTrang;
            const tongTrang = Number(oTongTrang?.textContent) || 1;
            if (huong === 'dau') trang = 1;
            if (huong === 'truoc') trang -= 1;
            if (huong === 'sau') trang += 1;
            if (huong === 'cuoi') trang = tongTrang;
            veBang();
        }));
        veBang();
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-bang-du-lieu]').forEach(khoiTaoBang);
    });
})();
