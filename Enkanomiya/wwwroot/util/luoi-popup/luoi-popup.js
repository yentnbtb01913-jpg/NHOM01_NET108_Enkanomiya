/* ===========================================================================
   ENKANOMIYA - LƯỚI TRONG POPUP CHUẨN + DẤU "?" GIẢI THÍCH (dùng chung)
   Lưới:
     <div data-luoi-khung>
       <div class="enka-luoi-popup"><table>...<tbody data-luoi-than></tbody></table>
         <p class="enka-luoi-trong" data-luoi-trong>...</p></div>
       <template data-luoi-mau><tr>...<td class="cot-stt"></td>...</tr></template>
       <div class="enka-luoi-popup-nut"><button data-luoi-them>Thêm dòng</button><button data-luoi-xoa>Xóa dòng</button></div>
     </div>
   - Thêm dòng: thêm một dòng trống cuối lưới, đánh lại STT, chọn dòng mới.
   - Bấm vào dòng để chọn; Xóa dòng: hỏi xác nhận rồi xóa dòng đang chọn.
   - EnkaLuoiPopup.themDong(khung) trả về dòng vừa thêm để trang tự điền dữ liệu.
   Dấu "?": <span class="enka-goi-y" tabindex="0" data-goi-y="Nội dung">?</span>
   ======================================================================== */
(() => {
    'use strict';

    // ----- Lưới -----
    const than = khung => khung.querySelector('[data-luoi-than]');

    function capNhat(khung) {
        const dsDong = [...than(khung).rows];
        dsDong.forEach((tr, i) => { const o = tr.querySelector('.cot-stt'); if (o) o.textContent = i + 1; });
        const trong = khung.querySelector('[data-luoi-trong]');
        if (trong) trong.hidden = dsDong.length > 0;
        const nutXoa = khung.querySelector('[data-luoi-xoa]');
        if (nutXoa) nutXoa.disabled = !than(khung).querySelector('tr.dang-chon');
    }

    function chonDong(khung, tr) {
        than(khung).querySelectorAll('tr.dang-chon').forEach(x => x.classList.remove('dang-chon'));
        tr?.classList.add('dang-chon');
        capNhat(khung);
    }

    // Báo cho form biết có thay đổi (popup hỏi lại khi đóng mà chưa lưu).
    function danhDauThayDoi(khung) {
        const form = khung.closest('form');
        if (form) form.dataset.daThayDoi = 'true';
    }

    function themDong(khung) {
        const mau = khung.querySelector('template[data-luoi-mau]');
        const tr = mau.content.firstElementChild.cloneNode(true);
        than(khung).appendChild(tr);
        chonDong(khung, tr);
        return tr;
    }

    function xoaHet(khung) {
        than(khung).innerHTML = '';
        capNhat(khung);
    }

    document.addEventListener('click', e => {
        const khung = e.target.closest('[data-luoi-khung]');
        if (!khung) return;
        if (e.target.closest('[data-luoi-them]')) {
            const tr = themDong(khung);
            danhDauThayDoi(khung);
            tr.querySelector('input:not([type=hidden]), select')?.focus();
            return;
        }
        if (e.target.closest('[data-luoi-xoa]')) {
            const tr = than(khung).querySelector('tr.dang-chon');
            if (!tr) return;
            const xoa = () => { tr.remove(); danhDauThayDoi(khung); capNhat(khung); };
            const cau = `Xóa dòng số ${[...than(khung).rows].indexOf(tr) + 1} khỏi lưới? Thay đổi chỉ được lưu khi bấm Cất.`;
            if (typeof window.moXacNhanNghiepVu === 'function') window.moXacNhanNghiepVu(cau, xoa); else xoa();
            return;
        }
        const tr = e.target.closest('[data-luoi-than] tr');
        if (tr) chonDong(khung, tr);
    });
    // Chọn dòng khi di chuyển bằng bàn phím vào ô nhập.
    document.addEventListener('focusin', e => {
        const tr = e.target.closest('[data-luoi-than] tr');
        const khung = tr?.closest('[data-luoi-khung]');
        if (khung && !tr.classList.contains('dang-chon')) chonDong(khung, tr);
    });

    // ----- Dấu "?" giải thích -----
    let bong = null;
    function hienGoiY(nut) {
        if (!bong) {
            bong = document.createElement('div');
            bong.className = 'enka-bong-goi-y';
            bong.setAttribute('role', 'tooltip');
            document.body.appendChild(bong);
        }
        bong.textContent = nut.dataset.goiY || '';
        bong.hidden = false;
        const r = nut.getBoundingClientRect();
        const rong = bong.offsetWidth, cao = bong.offsetHeight;
        let trai = Math.min(Math.max(8, r.left - 10), window.innerWidth - rong - 8);
        let tren = r.bottom + 6;
        if (tren + cao > window.innerHeight - 8) tren = Math.max(8, r.top - cao - 6);
        bong.style.left = `${trai}px`;
        bong.style.top = `${tren}px`;
    }
    const anGoiY = () => { if (bong) bong.hidden = true; };
    document.addEventListener('mouseover', e => { const n = e.target.closest('.enka-goi-y'); if (n) hienGoiY(n); });
    document.addEventListener('mouseout', e => { if (e.target.closest('.enka-goi-y')) anGoiY(); });
    document.addEventListener('focusin', e => { const n = e.target.closest('.enka-goi-y'); if (n) hienGoiY(n); });
    document.addEventListener('focusout', e => { if (e.target.closest('.enka-goi-y')) anGoiY(); });
    // Bấm vào "?" (điện thoại, máy tính bảng) không làm chọn ô hay gửi form.
    document.addEventListener('click', e => {
        const n = e.target.closest('.enka-goi-y');
        if (!n) return;
        e.preventDefault();
        hienGoiY(n);
    });
    document.addEventListener('scroll', anGoiY, true);

    window.EnkaLuoiPopup = { themDong, xoaHet, capNhat, chonDong };
})();
