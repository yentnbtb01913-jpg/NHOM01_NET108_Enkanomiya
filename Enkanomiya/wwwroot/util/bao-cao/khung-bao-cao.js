/* ===========================================================================
   ENKANOMIYA - UTIL › KHUNG BÁO CÁO (kiểu CUKCUK, dùng chung cho mọi báo cáo)
   Đi cùng partial Views/Shared/Util/BaoCao/_KhungBaoCao.cshtml:
   - Kỳ báo cáo đổi → tự điền Từ ngày – Đến ngày (util/ky/ky.js); sửa ngày → kỳ chuyển về "Tùy chọn".
   - Nút Chọn báo cáo: popup ngay dưới nút (Báo cáo cùng nhóm, Kỳ, Từ – Đến, điều kiện riêng); Đồng ý mở báo cáo đã chọn, Hủy bỏ / Esc / bấm ra ngoài để đóng.
   - Lấy dữ liệu: kiểm tra ngày rồi tải lại trang theo điều kiện. In: có data-url thì mở bản in tab mới, không thì in trang.
   - Xuất khẩu: tải Excel qua fetch (lỗi hiện thông báo góc phải, không mở trang trắng).
   - Trang tự vẽ dữ liệu bằng JS gọi EnkaKhungBaoCao.datDuLieu(coDuLieu, urlXuatKhau, urlIn) để bật / tắt In, Xuất khẩu.
   ======================================================================== */
(() => {
    'use strict';
    const khung = document.querySelector('[data-bc-khung]');
    const loc = document.querySelector('[data-bc-loc]');
    if (!khung || !loc) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const hienTai = () => window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
    // Quay lại trang bằng nút Back (trang lấy từ bộ nhớ đệm) thì gỡ lớp đang tải.
    window.addEventListener('pageshow', () => window.EnkaUtil?.anDangTai());

    // ----- Kỳ ↔ ngày (mỗi nhóm: ô kỳ + Từ + Đến nằm chung một form) -----
    function ganKy(goc) {
        const ky = goc.querySelector('[data-bc-ky]'), tu = goc.querySelector('[data-bc-tu]'), den = goc.querySelector('[data-bc-den]');
        ky.addEventListener('change', () => {
            const k = window.EnkaKy?.tinh(ky.value);
            if (k) { tu.value = window.EnkaKy.iso(k[0]); den.value = window.EnkaKy.iso(k[1]); }
        });
        [tu, den].forEach(o => o.addEventListener('change', () => { ky.value = 'TuChon'; }));
        return () => {
            if (!tu.value || !den.value) { thongBao('Vui lòng chọn Từ ngày và Đến ngày.', 'loi'); (tu.value ? den : tu).focus(); return null; }
            if (tu.value > den.value) { thongBao('Từ ngày không được sau Đến ngày.', 'loi'); tu.focus(); return null; }
            return { ky: ky.value, tuNgay: tu.value, denNgay: den.value };
        };
    }
    const docLoc = ganKy(loc);
    loc.addEventListener('submit', e => { if (!docLoc()) { e.preventDefault(); return; } hienTai(); });

    // ----- Popup Chọn báo cáo -----
    const nutChon = khung.querySelector('[data-bc-mo-chon]'), hop = khung.querySelector('[data-bc-chon]');
    const formChon = hop.querySelector('[data-bc-chon-form]');
    const docChon = ganKy(formChon);
    function moChon() {
        // Mở lại luôn lấy điều kiện đang xem (bỏ phần đã sửa mà chưa Đồng ý).
        formChon.reset();
        hop.hidden = false; nutChon.setAttribute('aria-expanded', 'true');
        formChon.querySelector('select')?.focus();
    }
    function dongChon() { hop.hidden = true; nutChon.setAttribute('aria-expanded', 'false'); }
    nutChon.addEventListener('click', () => (hop.hidden ? moChon() : dongChon()));
    hop.querySelector('[data-bc-dong-chon]').addEventListener('click', () => { dongChon(); nutChon.focus(); });
    document.addEventListener('mousedown', e => { if (!hop.hidden && !khung.querySelector('.bc-dau-trai').contains(e.target)) dongChon(); });
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && !hop.hidden) { dongChon(); nutChon.focus(); } });
    formChon.addEventListener('submit', e => {
        e.preventDefault();
        const d = docChon();
        if (!d) return;
        const url = formChon.querySelector('[data-bc-chon-bao-cao]').value;
        const ts = new URLSearchParams(d);
        formChon.querySelectorAll('[data-bc-chon-them]').forEach(o => { if (o.value) ts.set(o.dataset.bcChonThem, o.value); });
        hienTai();
        location.href = url + (url.includes('?') ? '&' : '?') + ts.toString();
    });

    // ----- In / Xuất khẩu -----
    const nutIn = loc.querySelector('[data-bc-in]'), nutXuat = loc.querySelector('[data-bc-xuat]');
    nutIn.addEventListener('click', () => { if (nutIn.dataset.url) window.open(nutIn.dataset.url, '_blank'); else window.print(); });
    nutXuat.addEventListener('click', () => { if (nutXuat.dataset.url) taiTep(nutXuat.dataset.url); });
    async function taiTep(url) {
        window.EnkaUtil?.hienThiDangTai?.('Đang tạo tệp Excel...');
        try {
            const ph = await fetch(url, { credentials: 'same-origin' });
            if (!ph.ok) {
                const kq = await ph.json().catch(() => null);
                thongBao(kq?.thongBao || (await ph.text().catch(() => '')) || 'Không xuất khẩu được.', 'loi');
                return;
            }
            const ten = (/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(ph.headers.get('Content-Disposition') || '') || [])[1] || 'BaoCao.xlsx';
            const a = document.createElement('a');
            a.href = URL.createObjectURL(await ph.blob()); a.download = decodeURIComponent(ten);
            document.body.appendChild(a); a.click(); a.remove();
            setTimeout(() => URL.revokeObjectURL(a.href), 2000);
        } catch { thongBao('Không xuất khẩu được. Kiểm tra kết nối rồi thử lại.', 'loi'); }
        finally { window.EnkaUtil?.anDangTai?.(); }
    }

    window.EnkaKhungBaoCao = {
        taiTep,
        datDuLieu(coDuLieu, urlXuat, urlIn) {
            if (urlXuat !== undefined) nutXuat.dataset.url = urlXuat || '';
            if (urlIn !== undefined) nutIn.dataset.url = urlIn || '';
            nutIn.disabled = !coDuLieu;
            nutXuat.disabled = !coDuLieu || !nutXuat.dataset.url;
        }
    };
})();
