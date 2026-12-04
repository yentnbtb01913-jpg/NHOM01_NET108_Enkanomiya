/* ===========================================================================
   ENKANOMIYA - THỰC ĐƠN › SỬA MÓN › ĐỊNH LƯỢNG NGUYÊN VẬT LIỆU (kiểu CUKCUK)
   Lưới: Mã NVL | Nguyên vật liệu (gõ mã hoặc tên) | Đơn vị tính (ĐVT chính + đơn vị chuyển đổi, ví dụ Gram/Kg)
         | Số lượng | Giá vốn | Thành tiền. Thêm dòng / Xóa dòng; Enter ở ô cuối của dòng cuối để thêm dòng.
   Máy chủ quy số lượng về ĐVT chính khi Cất; giá vốn món tự cập nhật theo giá vốn các nguyên vật liệu.
   ======================================================================== */
(() => {
    'use strict';
    const form = document.getElementById('form-mon');
    const khung = form?.querySelector('[data-dlm-khung]');
    if (!form || !khung) return;
    const than = khung.querySelector('[data-luoi-than]');
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const tien = v => new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 }).format(Math.round(Number(v) || 0));
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    let dsNvl = [];
    let dangTai = null;

    // Tải danh mục nguyên vật liệu một lần (kèm đơn vị chuyển đổi và giá vốn theo ĐVT chính).
    function taiNvl() {
        dangTai ??= fetch('/NguyenVatLieu/DuLieuDinhLuong', { credentials: 'same-origin' })
            .then(r => { if (!r.ok) throw new Error(); return r.json(); })
            .then(ds => {
                dsNvl = ds;
                document.getElementById('ds-ma-nvl-dlm').innerHTML = ds.map(n => `<option value="${esc(n.ma)}">${esc(n.ten)}</option>`).join('');
                document.getElementById('ds-ten-nvl-dlm').innerHTML = ds.map(n => `<option value="${esc(n.ten)}">${esc(n.ma)}</option>`).join('');
            })
            .catch(() => { dangTai = null; thongBao('Không tải được danh mục nguyên vật liệu.', 'loi'); });
        return dangTai;
    }
    const timNvl = id => dsNvl.find(n => n.id === Number(id));
    // Số lượng theo ĐVT chính của 1 đơn vị đang chọn.
    function heSo(n, donVi) {
        if (!n || !donVi || donVi.toLowerCase() === n.donVi.toLowerCase()) return 1;
        const c = n.chuyenDoi.find(x => x.donVi.toLowerCase() === donVi.toLowerCase());
        if (!c || !(c.tyLe > 0)) return 1;
        return c.phepTinh === '/' ? 1 / c.tyLe : c.tyLe;
    }

    function ganNvl(tr, n, donVi) {
        tr.querySelector('[name=nguyenLieuId]').value = n ? n.id : '';
        tr.querySelector('[data-dlm-ma]').value = n ? n.ma : tr.querySelector('[data-dlm-ma]').value;
        tr.querySelector('[data-dlm-ten]').value = n ? n.ten : tr.querySelector('[data-dlm-ten]').value;
        const chon = tr.querySelector('[name=donViDinhLuong]');
        chon.innerHTML = n ? [n.donVi, ...n.chuyenDoi.map(c => c.donVi)].map(d => `<option>${esc(d)}</option>`).join('') : '';
        if (n) chon.value = donVi && [...chon.options].some(o => o.value.toLowerCase() === donVi.toLowerCase())
            ? [...chon.options].find(o => o.value.toLowerCase() === donVi.toLowerCase()).value : n.donVi;
        tinh(tr);
    }
    function tinh(tr) {
        const n = timNvl(tr.querySelector('[name=nguyenLieuId]').value);
        const giaDv = n ? n.giaVon * heSo(n, tr.querySelector('[name=donViDinhLuong]').value) : 0;
        const sl = Number(tr.querySelector('[name=soLuongDinhLuong]').value) || 0;
        tr.querySelector('[data-dlm-gia-von]').textContent = n ? tien(giaDv) : '';
        tr.querySelector('[data-dlm-thanh-tien]').textContent = n ? tien(giaDv * sl) : '';
        tr.dataset.thanhTien = String(giaDv * sl);
        tong();
    }
    function tong() {
        khung.querySelector('[data-dlm-tong]').textContent = tien([...than.rows].reduce((t, tr) => t + (Number(tr.dataset.thanhTien) || 0), 0));
    }
    function capNhatTenMon() {
        form.querySelector('[data-dlm-ten-mon]').textContent = form.elements.namedItem('ten').value.trim();
        const loai = form.elements.namedItem('loaiMon').value;
        form.querySelector('[data-dlm-loai]').textContent = loai === 'Đồ uống' ? 'Đồ uống' : 'Món ăn';
    }

    // Gõ mã hoặc tên: khớp đúng thì gán nguyên vật liệu, đổi danh sách đơn vị tính.
    than.addEventListener('input', e => {
        const tr = e.target.closest('tr');
        if (!tr) return;
        if (e.target.matches('[data-dlm-ma], [data-dlm-ten]')) {
            const go = e.target.value.trim().toLowerCase();
            const n = dsNvl.find(x => (e.target.matches('[data-dlm-ma]') ? x.ma : x.ten).toLowerCase() === go);
            if (n) ganNvl(tr, n);
            else { tr.querySelector('[name=nguyenLieuId]').value = ''; tr.querySelector('[name=donViDinhLuong]').innerHTML = ''; tinh(tr); }
        } else tinh(tr);
    });
    than.addEventListener('change', e => { const tr = e.target.closest('tr'); if (tr) tinh(tr); });
    than.addEventListener('focusout', e => {
        // Rời ô mà chưa khớp: thử khớp không phân biệt dấu (một kết quả duy nhất).
        if (!e.target.matches('[data-dlm-ma], [data-dlm-ten]')) return;
        const tr = e.target.closest('tr');
        if (tr.querySelector('[name=nguyenLieuId]').value || !e.target.value.trim()) return;
        const tk = window.EnkaTimKiem;
        const kq = dsNvl.filter(x => tk ? tk.khopTuKhoa(`${x.ma} ${x.ten}`, e.target.value) : `${x.ma} ${x.ten}`.toLowerCase().includes(e.target.value.toLowerCase()));
        if (kq.length === 1) ganNvl(tr, kq[0]);
    });
    // Enter: sang ô kế tiếp; ở ô cuối của dòng cuối thì thêm dòng mới.
    than.addEventListener('keydown', e => {
        if (e.key !== 'Enter') return;
        const tr = e.target.closest('tr');
        if (!tr) return;
        e.preventDefault();
        const o = [...tr.querySelectorAll('input:not([type=hidden]), select')];
        const i = o.indexOf(e.target);
        if (i < o.length - 1) { o[i + 1].focus(); return; }
        if (tr === than.rows[than.rows.length - 1]) themDong().querySelector('[data-dlm-ma]').focus();
        else than.rows[tr.sectionRowIndex + 1].querySelector('[data-dlm-ma]').focus();
    });
    function themDong() {
        const tr = window.EnkaLuoiPopup.themDong(khung);
        form.dataset.daThayDoi = 'true';
        tong();
        return tr;
    }
    khung.addEventListener('click', e => { if (e.target.closest('[data-luoi-them]')) taiNvl(); });
    // Xóa dòng (luoi-popup) xong thì tính lại tổng.
    new MutationObserver(() => { tong(); window.EnkaLuoiPopup?.capNhat(khung); }).observe(than, { childList: true });
    form.querySelector('[data-the="mon-dinh-luong"]')?.addEventListener('click', () => { capNhatTenMon(); taiNvl(); });
    form.elements.namedItem('ten')?.addEventListener('input', capNhatTenMon);

    // Mở Sửa món: nạp các dòng định lượng đã lưu (đơn vị và số lượng theo đơn vị người dùng đã chọn).
    async function nap(dsDinhLuong) {
        than.innerHTML = '';
        capNhatTenMon();
        if (!dsDinhLuong.length) { window.EnkaLuoiPopup.capNhat(khung); tong(); return; }
        await taiNvl();
        dsDinhLuong.forEach(x => {
            const tr = window.EnkaLuoiPopup.themDong(khung);
            const n = timNvl(x.nguyenVatLieuId);
            tr.querySelector('[name=soLuongDinhLuong]').value = x.soLuongNhap ?? x.soLuong;
            if (n) ganNvl(tr, n, x.donViNhap || n.donVi);
            else { tr.querySelector('[name=nguyenLieuId]').value = x.nguyenVatLieuId; tr.querySelector('[data-dlm-ten]').value = '(nguyên vật liệu đã ngừng theo dõi)'; }
        });
        window.EnkaLuoiPopup.chonDong(khung, null);
        tong();
    }

    // Trước khi gửi: bỏ dòng trống hoàn toàn, chặn dòng thiếu nguyên vật liệu / số lượng hoặc trùng nguyên vật liệu.
    form.addEventListener('submit', e => {
        const tab = form.querySelector('[data-the="mon-dinh-luong"]');
        if (tab?.hidden) return;
        [...than.rows].forEach(tr => {
            const trong = !tr.querySelector('[name=nguyenLieuId]').value && !tr.querySelector('[data-dlm-ma]').value.trim()
                && !tr.querySelector('[data-dlm-ten]').value.trim() && !tr.querySelector('[name=soLuongDinhLuong]').value;
            if (trong) tr.remove();
        });
        const daCo = new Set();
        for (const tr of than.rows) {
            const id = tr.querySelector('[name=nguyenLieuId]').value;
            const oSl = tr.querySelector('[name=soLuongDinhLuong]');
            let loi = '', o = null;
            if (!id) { loi = `Dòng ${tr.sectionRowIndex + 1} định lượng: chưa chọn nguyên vật liệu có trong danh mục.`; o = tr.querySelector('[data-dlm-ten]'); }
            else if (daCo.has(id)) { loi = `Nguyên vật liệu ${tr.querySelector('[data-dlm-ten]').value} bị lặp trong định lượng.`; o = tr.querySelector('[data-dlm-ten]'); }
            else if (!(Number(oSl.value) > 0)) { loi = `Dòng ${tr.sectionRowIndex + 1} định lượng: số lượng phải lớn hơn 0.`; o = oSl; }
            daCo.add(id);
            if (loi) {
                e.preventDefault(); e.stopImmediatePropagation();
                delete form.dataset.daXacNhan;
                tab?.click();
                window.EnkaLuoiPopup.chonDong(khung, tr);
                o?.focus();
                thongBao(loi, 'loi');
                return;
            }
        }
    }, true);

    window.EnkaDinhLuongMon = { nap, taiNvl };
})();
