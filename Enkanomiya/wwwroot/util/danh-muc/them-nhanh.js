/* ===========================================================================
   ENKANOMIYA - UTIL › THÊM NHANH DANH MỤC MÃ + TÊN (nút + trong popup)
   Cần: partial Views/Shared/Util/PopUp/_ThemNhanhDanhMuc.cshtml và form #form-them-nhanh-dmk (token chống giả mạo).
   Cách dùng:
     EnkaThemNhanh.mo({ loai: 'nhom-kh', tenDanhMuc: 'nhóm khách hàng', tienTo: 'NKH', dsMa: ['VIP', 'NKH01'],
                        khiXong: kq => { ... kq.id, kq.ma, kq.ten ... } });
   ======================================================================== */
(() => {
    'use strict';
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    let cauHinh = null;
    const hop = () => document.getElementById('hop-them-nhanh-dm');

    function maGoiY(tienTo, dsMa) {
        const lon = Math.max(0, ...dsMa.map(m => Number((String(m).match(new RegExp(`^${tienTo}(\\d+)$`, 'i')) || [])[1] || 0)));
        return `${tienTo}${String(lon + 1).padStart(2, '0')}`;
    }

    function mo(tc) {
        const h = hop();
        if (!h) return;
        cauHinh = tc;
        document.getElementById('tieu-de-them-nhanh-dm').textContent = `Thêm nhanh ${tc.tenDanhMuc}`;
        document.getElementById('tn-dm-ma').value = maGoiY(tc.tienTo, tc.dsMa || []);
        document.getElementById('tn-dm-ten').value = '';
        h.hidden = false;
        document.getElementById('tn-dm-ten').focus();
    }

    async function cat() {
        const oMa = document.getElementById('tn-dm-ma'), oTen = document.getElementById('tn-dm-ten');
        const ma = oMa.value.trim().toUpperCase(), ten = oTen.value.trim();
        if (!ma) { thongBao('Mã là bắt buộc.', 'loi'); oMa.focus(); return; }
        if (!ten) { thongBao('Tên là bắt buộc.', 'loi'); oTen.focus(); return; }
        const fd = new FormData(document.getElementById('form-them-nhanh-dmk'));
        fd.append('loai', cauHinh.loai); fd.append('ma', ma); fd.append('ten', ten);
        try {
            const kq = await (await fetch('/DanhMucKho/ThemNhanh', { method: 'POST', body: fd, credentials: 'same-origin' })).json();
            if (!kq.thanhCong) { thongBao(kq.thongBao || 'Không thêm được.', 'loi'); return; }
            hop().hidden = true;
            cauHinh.khiXong?.(kq);
            thongBao(`Đã thêm ${cauHinh.tenDanhMuc} ${kq.ten}.`);
        } catch { thongBao('Không kết nối được máy chủ, vui lòng thử lại.', 'loi'); }
    }

    document.addEventListener('DOMContentLoaded', () => {
        const h = hop();
        if (!h) return;
        h.querySelectorAll('[data-tn-dong]').forEach(b => b.addEventListener('click', () => { h.hidden = true; }));
        h.querySelector('[data-tn-cat]').addEventListener('click', cat);
        h.addEventListener('keydown', e => {
            if (e.key === 'Enter') { e.preventDefault(); cat(); }
            if (e.key === 'Escape') { e.stopPropagation(); h.hidden = true; }
        });
        document.getElementById('tn-dm-ma').addEventListener('input', e => { const o = e.target, v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
    });

    window.EnkaThemNhanh = { mo };
})();
