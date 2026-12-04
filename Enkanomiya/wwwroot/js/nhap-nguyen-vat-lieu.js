/* ===========================================================================
   ENKANOMIYA - NHẬP KHẨU NGUYÊN VẬT LIỆU (3 bước như CUKCUK)
   Bước 1: Chọn tệp nguồn (+ khi gặp mã đã có: Cập nhật / Ghi đè / Bỏ qua).
   Bước 2: Kiểm tra dữ liệu – "x/y dòng hợp lệ", "z/y dòng không hợp lệ", bảng có cột Tình trạng từng dòng.
   Bước 3: Kết quả nhập khẩu – số dòng thành công / không thành công, tải tệp kết quả.
   ======================================================================== */
(() => {
    'use strict';
    const hop = document.getElementById('hop-nhap-nvl');
    const form = hop?.querySelector('[data-nnvl-form]');
    if (!hop || !form) return;
    const $ = s => hop.querySelector(s);
    const oTep = form.querySelector('input[type=file]');
    const nut = { quayLai: $('[data-nnvl-quay-lai]'), tiepTuc: $('[data-nnvl-tiep-tuc]'), thucHien: $('[data-nnvl-thuc-hien]'), huy: $('[data-nnvl-huy]'), dong: $('[data-nnvl-dong]') };
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai, 5200);
    const token = () => form.querySelector('input[name="__RequestVerificationToken"]').value;
    const cheDo = () => form.querySelector('input[name=khiTrung]:checked')?.value || '';
    let ketQua = null, maPhien = '', daLuu = false;

    document.querySelector('[data-nvl-nhap-khau]')?.addEventListener('click', () => { datLai(); window.EnkaPopup.mo('hop-nhap-nvl'); });

    function denBuoc(so) {
        hop.querySelectorAll('[data-nnvl-pane]').forEach(p => { p.hidden = Number(p.dataset.nnvlPane) !== so; });
        hop.querySelectorAll('[data-nnvl-buoc]').forEach(li => {
            const b = Number(li.dataset.nnvlBuoc);
            li.classList.toggle('dang-o', b === so); li.classList.toggle('da-xong', b < so);
        });
        nut.quayLai.hidden = so !== 2; nut.tiepTuc.hidden = so !== 1; nut.thucHien.hidden = so !== 2;
        nut.huy.hidden = so === 3; nut.dong.hidden = so !== 3;
    }
    function datLai() {
        form.reset(); ketQua = null; maPhien = ''; daLuu = false;
        $('[data-nnvl-ten-tep]').value = ''; $('[data-nnvl-loi-tep]').hidden = true;
        nut.tiepTuc.disabled = true;
        hienGiaiThich();
        denBuoc(1);
    }
    function hienGiaiThich() { hop.querySelectorAll('[data-nnvl-giai-thich]').forEach(li => { li.hidden = li.dataset.nnvlGiaiThich !== cheDo(); }); }
    form.querySelectorAll('input[name=khiTrung]').forEach(o => o.addEventListener('change', hienGiaiThich));
    oTep.addEventListener('change', () => {
        $('[data-nnvl-ten-tep]').value = oTep.files[0]?.name || '';
        $('[data-nnvl-loi-tep]').hidden = true;
        nut.tiepTuc.disabled = !oTep.files.length;
    });

    nut.tiepTuc.addEventListener('click', async () => {
        if (!oTep.files.length) return;
        nut.tiepTuc.disabled = true;
        window.EnkaUtil?.hienThiDangTai('Đang kiểm tra dữ liệu...');
        try {
            const kq = await (await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin' })).json();
            if (!kq.thanhCong) { const o = $('[data-nnvl-loi-tep]'); o.textContent = kq.thongBao; o.hidden = false; return; }
            ketQua = kq; maPhien = kq.token;
            veBang();
            denBuoc(2);
        } catch { thongBao('Không gửi được tệp lên máy chủ, vui lòng thử lại.', 'loi'); }
        finally { window.EnkaUtil?.anDangTai(); nut.tiepTuc.disabled = !oTep.files.length; }
    });

    function veBang() {
        const kq = ketQua;
        $('[data-nnvl-so-hop-le]').textContent = `${kq.soHopLe}/${kq.tong} dòng hợp lệ.`;
        $('[data-nnvl-so-loi]').textContent = `${kq.soLoi}/${kq.tong} dòng không hợp lệ.`;
        const loc = hop.querySelector('input[name=nnvl-loc]:checked')?.value || 'tat-ca';
        const dong = kq.dong.filter(d => loc === 'tat-ca' || (loc === 'loi' ? d.loai === 'loi' : d.loai !== 'loi'));
        const lop = d => d.loai === 'loi' ? 'tt-loi' : d.loai === 'bo-qua' ? 'tt-bo-qua' : 'tt-hop-le';
        $('[data-nnvl-luoi]').innerHTML = `<table class="ntd-bang-keo nnvl-bang"><thead><tr><th>Dòng</th>${kq.cot.map(c => `<th>${esc(c)}</th>`).join('')}<th>Tình trạng</th></tr></thead>
            <tbody>${dong.map(d => `<tr class="${d.loai === 'loi' ? 'tt-loi' : ''}"><td class="so">${d.soDong}</td>${d.giaTri.map((g, i) => `<td class="${i === 10 ? 'so' : ''}" title="${esc(g)}">${esc(g)}</td>`).join('')}
            <td class="${lop(d)}" title="${esc(d.tinhTrang)}">${esc(d.tinhTrang)}</td></tr>`).join('') || `<tr><td colspan="${kq.cot.length + 2}">Không có dòng nào.</td></tr>`}</tbody></table>`;
        nut.thucHien.disabled = kq.soHopLe === 0;
    }
    hop.querySelectorAll('input[name=nnvl-loc]').forEach(o => o.addEventListener('change', () => ketQua && veBang()));
    nut.quayLai.addEventListener('click', () => denBuoc(1));

    nut.thucHien.addEventListener('click', () => {
        if (!ketQua || daLuu) return;
        const cau = `Nhập khẩu ${ketQua.soHopLe} dòng hợp lệ vào danh mục nguyên vật liệu?` + (ketQua.soLoi ? ` ${ketQua.soLoi} dòng không hợp lệ sẽ bị bỏ qua.` : '');
        window.moXacNhanNghiepVu(cau, thucHien);
    });
    async function thucHien() {
        nut.thucHien.disabled = true;
        window.EnkaUtil?.hienThiDangTai('Đang nhập khẩu...');
        try {
            const fd = new FormData();
            fd.append('__RequestVerificationToken', token()); fd.append('token', maPhien); fd.append('khiTrung', cheDo());
            const kq = await (await fetch('/NguyenVatLieu/ThucHienNhap', { method: 'POST', body: fd, credentials: 'same-origin' })).json();
            if (!kq.thanhCong) { thongBao(kq.thongBao, 'loi'); if (kq.hetHan) datLai(); return; }
            daLuu = true;
            $('[data-nnvl-ket-qua]').innerHTML = `<h3>Kết quả nhập khẩu</h3>
                <p>Tải về tập tin chứa kết quả nhập khẩu <a href="/NguyenVatLieu/TaiKetQuaNhap?token=${encodeURIComponent(maPhien)}">tại đây</a>.</p>
                <ul><li>Số dòng nhập khẩu thành công: <b>${kq.soThanhCong}</b></li>
                <li>Số dòng nhập khẩu không thành công: <b>${kq.soLoi + kq.soBoQua}</b>${kq.soBoQua ? ` (trong đó ${kq.soBoQua} dòng bỏ qua vì mã đã có)` : ''}</li></ul>`;
            denBuoc(3);
        } catch { thongBao('Không kết nối được máy chủ, vui lòng thử lại.', 'loi'); nut.thucHien.disabled = false; }
        finally { window.EnkaUtil?.anDangTai(); }
    }
    nut.huy.addEventListener('click', () => window.EnkaPopup.dong('hop-nhap-nvl'));
    // Đóng sau khi đã nhập: nạp lại lưới để thấy dữ liệu mới.
    nut.dong.addEventListener('click', () => { window.EnkaPopup.dong('hop-nhap-nvl'); window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; });
})();
