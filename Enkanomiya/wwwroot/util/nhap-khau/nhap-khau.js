/* ===========================================================================
   ENKANOMIYA - UTIL › NHẬP KHẨU EXCEL 3 BƯỚC (dùng chung cho Khách hàng, Nhà cung cấp...)
   Bước 1: Chọn tệp nguồn (+ khi gặp mã đã có: Cập nhật / Ghi đè / Bỏ qua).
   Bước 2: Kiểm tra dữ liệu – "x/y dòng hợp lệ", "z/y dòng không hợp lệ", bảng có cột Tình trạng từng dòng.
   Bước 3: Kết quả nhập khẩu – số dòng thành công / không thành công, tải tệp kết quả.
   Cách dùng: popup chứa partial Views/Shared/Util/NhapKhau/_NoiDungNhapKhau.cshtml; nút mở đặt data-nk-mo="id-popup".
   ======================================================================== */
(() => {
    'use strict';
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai, 5200);

    function gan(khung) {
        const idPopup = khung.dataset.nkPopup;
        const hop = document.getElementById(idPopup);
        const form = khung.querySelector('[data-nk-form]');
        if (!hop || !form) return;
        const $ = s => hop.querySelector(s);
        const oTep = form.querySelector('input[type=file]');
        const nut = { quayLai: $('[data-nk-quay-lai]'), tiepTuc: $('[data-nk-tiep-tuc]'), thucHien: $('[data-nk-thuc-hien]'), huy: $('[data-nk-huy]'), dong: $('[data-nk-dong]') };
        const token = () => form.querySelector('input[name="__RequestVerificationToken"]').value;
        const cheDo = () => form.querySelector('input[name=khiTrung]:checked')?.value || '';
        const ten = khung.dataset.nkTen;
        let bang = null, maPhien = '', daLuu = false;

        document.querySelectorAll(`[data-nk-mo="${idPopup}"]`).forEach(b => b.addEventListener('click', () => { datLai(); window.EnkaPopup.mo(idPopup); }));

        function denBuoc(so) {
            hop.querySelectorAll('[data-nk-pane]').forEach(p => { p.hidden = Number(p.dataset.nkPane) !== so; });
            hop.querySelectorAll('[data-nk-buoc]').forEach(li => {
                const b = Number(li.dataset.nkBuoc);
                li.classList.toggle('dang-o', b === so); li.classList.toggle('da-xong', b < so);
            });
            nut.quayLai.hidden = so !== 2; nut.tiepTuc.hidden = so !== 1; nut.thucHien.hidden = so !== 2;
            nut.huy.hidden = so === 3; nut.dong.hidden = so !== 3;
        }
        function datLai() {
            form.reset(); bang = null; maPhien = ''; daLuu = false;
            $('[data-nk-ten-tep]').value = ''; $('[data-nk-loi-tep]').hidden = true;
            nut.tiepTuc.disabled = true;
            hienGiaiThich();
            denBuoc(1);
        }
        function hienGiaiThich() { hop.querySelectorAll('[data-nk-giai-thich]').forEach(li => { li.hidden = li.dataset.nkGiaiThich !== cheDo(); }); }
        form.querySelectorAll('input[name=khiTrung]').forEach(o => o.addEventListener('change', hienGiaiThich));
        oTep.addEventListener('change', () => {
            $('[data-nk-ten-tep]').value = oTep.files[0]?.name || '';
            $('[data-nk-loi-tep]').hidden = true;
            nut.tiepTuc.disabled = !oTep.files.length;
        });

        nut.tiepTuc.addEventListener('click', async () => {
            if (!oTep.files.length) return;
            nut.tiepTuc.disabled = true;
            window.EnkaUtil?.hienThiDangTai('Đang kiểm tra dữ liệu...');
            try {
                const kq = await (await fetch(form.action, { method: 'POST', body: new FormData(form), credentials: 'same-origin' })).json();
                if (!kq.thanhCong) { const o = $('[data-nk-loi-tep]'); o.textContent = kq.thongBao; o.hidden = false; return; }
                bang = kq.bang; maPhien = kq.token;
                veBang();
                denBuoc(2);
            } catch { thongBao('Không gửi được tệp lên máy chủ, vui lòng thử lại.', 'loi'); }
            finally { window.EnkaUtil?.anDangTai(); nut.tiepTuc.disabled = !oTep.files.length; }
        });

        function veBang() {
            const kq = bang;
            $('[data-nk-so-hop-le]').textContent = `${kq.soHopLe}/${kq.tong} dòng hợp lệ.`;
            $('[data-nk-so-loi]').textContent = `${kq.soLoi}/${kq.tong} dòng không hợp lệ.`;
            const loc = hop.querySelector(`input[name="nk-loc-${idPopup}"]:checked`)?.value || 'tat-ca';
            const dong = kq.dong.filter(d => loc === 'tat-ca' || (loc === 'loi' ? d.loai === 'loi' : d.loai !== 'loi'));
            const lop = d => d.loai === 'loi' ? 'tt-loi' : d.loai === 'bo-qua' ? 'tt-bo-qua' : 'tt-hop-le';
            const phai = new Set(kq.canhPhai || []);
            $('[data-nk-luoi]').innerHTML = `<table class="ntd-bang-keo nnvl-bang"><thead><tr><th>Dòng</th>${kq.cot.map(c => `<th>${esc(c)}</th>`).join('')}<th>Tình trạng</th></tr></thead>
                <tbody>${dong.map(d => `<tr class="${d.loai === 'loi' ? 'tt-loi' : ''}"><td class="so">${d.soDong}</td>${d.giaTri.map((g, i) => `<td class="${phai.has(i) ? 'so' : ''}" title="${esc(g)}">${esc(g)}</td>`).join('')}
                <td class="${lop(d)}" title="${esc(d.tinhTrang)}">${esc(d.tinhTrang)}</td></tr>`).join('') || `<tr><td colspan="${kq.cot.length + 2}">Không có dòng nào.</td></tr>`}</tbody></table>`;
            nut.thucHien.disabled = kq.soHopLe === 0;
        }
        hop.querySelectorAll(`input[name="nk-loc-${idPopup}"]`).forEach(o => o.addEventListener('change', () => bang && veBang()));
        nut.quayLai.addEventListener('click', () => denBuoc(1));

        nut.thucHien.addEventListener('click', () => {
            if (!bang || daLuu) return;
            const cau = `Nhập khẩu ${bang.soHopLe} dòng hợp lệ vào danh mục ${ten}?` + (bang.soLoi ? ` ${bang.soLoi} dòng không hợp lệ sẽ bị bỏ qua.` : '');
            window.moXacNhanNghiepVu(cau, thucHien);
        });
        async function thucHien() {
            nut.thucHien.disabled = true;
            window.EnkaUtil?.hienThiDangTai('Đang nhập khẩu...');
            try {
                const fd = new FormData();
                fd.append('__RequestVerificationToken', token()); fd.append('token', maPhien); fd.append('khiTrung', cheDo());
                const kq = await (await fetch(khung.dataset.nkUrlThucHien, { method: 'POST', body: fd, credentials: 'same-origin' })).json();
                if (!kq.thanhCong) { thongBao(kq.thongBao, 'loi'); if (kq.hetHan) datLai(); return; }
                daLuu = true;
                $('[data-nk-ket-qua]').innerHTML = `<h3>Kết quả nhập khẩu</h3>
                    <p>Tải về tập tin chứa kết quả nhập khẩu <a href="${khung.dataset.nkUrlKetQua}?token=${encodeURIComponent(maPhien)}">tại đây</a>.</p>
                    <ul><li>Số dòng nhập khẩu thành công: <b>${kq.soThanhCong}</b></li>
                    <li>Số dòng nhập khẩu không thành công: <b>${kq.soLoi + kq.soBoQua}</b>${kq.soBoQua ? ` (trong đó ${kq.soBoQua} dòng bỏ qua vì mã đã có)` : ''}</li></ul>`;
                denBuoc(3);
            } catch { thongBao('Không kết nối được máy chủ, vui lòng thử lại.', 'loi'); nut.thucHien.disabled = false; }
            finally { window.EnkaUtil?.anDangTai(); }
        }
        nut.huy.addEventListener('click', () => window.EnkaPopup.dong(idPopup));
        // Đóng sau khi đã nhập: nạp lại lưới để thấy dữ liệu mới.
        nut.dong.addEventListener('click', () => { window.EnkaPopup.dong(idPopup); window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; });
    }

    document.querySelectorAll('[data-nk-khung]').forEach(gan);
})();
