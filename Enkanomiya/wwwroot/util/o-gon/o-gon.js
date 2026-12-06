/* ===========================================================================
   ENKANOMIYA - Ô CHỮ DÀI THU GỌN TRONG LƯỚI (Yên chốt 05/12)
   Ô <td class="enka-o-gon"> trong lưới trang Quản lý: chữ bọc trong khung rộng ~12 ký tự, mờ dần ở cuối.
   Chữ dài hơn khung thì tô xanh dương; bấm (hoặc Enter) mở popup chuẩn xem đầy đủ nội dung.
   Tự nhận dòng mới khi lưới vẽ lại (MutationObserver) và tự đo lại khi lưới hiện ra (ResizeObserver).
   ======================================================================== */
(() => {
    'use strict';
    const ID_POPUP = 'hop-o-gon';
    const vung = () => document.querySelector('.enka-vung-quan-ly');

    // Đo lại: chữ tràn khỏi khung thì là ô bị cắt.
    const theoDoiKichThuoc = new ResizeObserver(ds => ds.forEach(d => danhDau(d.target)));

    function danhDau(chu) {
        const biCat = chu.scrollWidth > chu.clientWidth + 1;
        chu.classList.toggle('bi-cat', biCat);
        if (biCat) {
            chu.tabIndex = 0;
            chu.setAttribute('role', 'button');
            chu.title = 'Bấm để xem đầy đủ';
        } else {
            chu.removeAttribute('tabindex');
            chu.removeAttribute('role');
            chu.removeAttribute('title');
        }
    }

    // Bọc chữ của ô vào khung thu gọn (mỗi ô chỉ bọc một lần).
    function bocO(o) {
        if (o.querySelector(':scope > .enka-o-gon-chu')) return;
        const noiDung = o.textContent.trim();
        if (!noiDung) return;
        const chu = document.createElement('span');
        chu.className = 'enka-o-gon-chu';
        chu.textContent = noiDung;
        o.replaceChildren(chu);
        theoDoiKichThuoc.observe(chu);
    }

    function quet(goc) {
        goc.querySelectorAll?.('td.enka-o-gon').forEach(bocO);
    }

    // Tên cột của ô (theo dòng tiêu đề đầu tiên của bảng).
    function tenCot(o) {
        const dau = o.closest('table')?.tHead?.rows[0];
        return dau?.cells[o.cellIndex]?.textContent.trim() || 'Chi tiết';
    }

    // Dòng phụ cho biết đang xem dòng nào: ưu tiên cột số chứng từ, không có thì lấy ô đầu tiên.
    function moTaDong(o) {
        const dong = o.closest('tr');
        const oNhanDien = dong?.querySelector('td.cot-so-ct') || dong?.cells[0];
        if (!oNhanDien || oNhanDien === o) return '';
        const giaTri = oNhanDien.textContent.trim();
        return giaTri ? `${tenCot(oNhanDien)}: ${giaTri}` : '';
    }

    function layPopup() {
        let hop = document.getElementById(ID_POPUP);
        if (hop) return hop;
        const veIcon = window.EnkaBieuTuong || (() => '');
        hop = document.createElement('div');
        hop.className = 'enka-popup-chuan';
        hop.id = ID_POPUP;
        hop.hidden = true;
        hop.innerHTML = `<div class="enka-popup-cua-so nho" role="dialog" aria-modal="true" aria-labelledby="tieu-de-${ID_POPUP}">
            <div class="enka-popup-dau"><h2 id="tieu-de-${ID_POPUP}"></h2><button type="button" class="enka-popup-dong" data-dong-popup="${ID_POPUP}" aria-label="Đóng">×</button></div>
            <div class="enka-popup-than"><p class="enka-o-gon-dong-phu" data-o-gon-phu></p><div class="enka-o-gon-noi-dung" data-o-gon-noi-dung></div></div>
            <div class="enka-popup-chan"><button type="button" class="enka-nut" data-dong-popup="${ID_POPUP}">${veIcon('circle-x')} Đóng</button></div>
        </div>`;
        document.body.appendChild(hop);
        return hop;
    }

    function moChiTiet(chu) {
        const o = chu.closest('td');
        const hop = layPopup();
        hop.querySelector('h2').textContent = tenCot(o);
        const phu = hop.querySelector('[data-o-gon-phu]');
        phu.textContent = moTaDong(o);
        phu.hidden = !phu.textContent;
        hop.querySelector('[data-o-gon-noi-dung]').textContent = chu.textContent;
        window.EnkaPopup ? window.EnkaPopup.mo(ID_POPUP) : (hop.hidden = false);
    }

    document.addEventListener('click', e => {
        const chu = e.target.closest?.('.enka-o-gon-chu.bi-cat');
        if (chu) moChiTiet(chu);
    });
    document.addEventListener('keydown', e => {
        const chu = e.target.closest?.('.enka-o-gon-chu.bi-cat');
        if (chu && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); e.stopPropagation(); moChiTiet(chu); }
    }, true);
    // Nháy đúp lên chữ xanh chỉ để xem chi tiết, không mở thêm popup Sửa của dòng.
    document.addEventListener('dblclick', e => {
        if (e.target.closest?.('.enka-o-gon-chu.bi-cat')) e.stopPropagation();
    }, true);

    function batDau() {
        const goc = vung();
        if (!goc) return;
        quet(goc);
        new MutationObserver(ds => ds.forEach(d => d.addedNodes.forEach(n => {
            if (n.nodeType !== 1) return;
            if (n.matches?.('td.enka-o-gon')) bocO(n); else quet(n);
        }))).observe(goc, { childList: true, subtree: true });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', batDau);
    else batDau();
})();
