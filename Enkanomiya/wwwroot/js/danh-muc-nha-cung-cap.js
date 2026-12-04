/* ===========================================================================
   ENKANOMIYA - DANH MỤC › NHÀ CUNG CẤP (kiểu CUKCUK)
   - Lọc nhanh Tổ chức / Cá nhân / Cả hai, lọc theo cột, phân trang, Nhân bản / Sửa / Xóa.
   - Popup Thêm / Sửa / Nhân bản dùng chung ở util/nha-cung-cap/popup-ncc.js (Mua hàng cũng dùng).
   ======================================================================== */
(() => {
    'use strict';
    const trang = document.querySelector('.dt-ncc[data-ncc-ma-goi-y]');
    const bang = document.getElementById('bang-ncc');
    const form = document.getElementById('form-ncc');
    if (!trang || !bang || !form) return;
    const ds = JSON.parse(document.getElementById('du-lieu-ncc')?.textContent || '[]');
    const dm = JSON.parse(document.getElementById('danh-muc-ncc')?.textContent || '{"nhom":[]}');
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));

    // ===================== LƯỚI =====================
    const nut = { nhanBan: document.querySelector('[data-ncc-nhan-ban]'), sua: document.querySelector('[data-ncc-sua]'), xoa: document.querySelector('[data-ncc-xoa]') };
    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-ncc-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'),
        donVi: 'nhà cung cấp',
        khiChon: tr => Object.values(nut).forEach(b => { b.disabled = !tr; }),
        khiMo: tr => moPopup(banGhi(tr)),
        khiNap: napLai
    });
    function napLai() { window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; }
    // Ô chọn Tổ chức / Cá nhân / Cả hai điều khiển bộ lọc cột Loại (và ngược lại).
    const locLoai = bang.querySelector('[data-ncc-loc-loai]');
    const radioLoai = [...document.querySelectorAll('input[name=loc-loai-ncc]')];
    radioLoai.forEach(r => r.addEventListener('change', () => { locLoai.value = r.value; locLoai.dispatchEvent(new Event('change')); }));
    locLoai.addEventListener('change', () => radioLoai.forEach(r => { r.checked = r.value === locLoai.value; }));
    const loaiDangLoc = () => locLoai.value === 'Cá nhân';

    document.querySelector('[data-ncc-nap]').addEventListener('click', napLai);
    document.querySelector('[data-ncc-them]').addEventListener('click', () => moPopup(null));
    nut.sua.addEventListener('click', () => { const b = banGhi(luoi.dongChon()); if (b) moPopup(b); });
    nut.nhanBan.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (b) moPopup({ ...b, id: 0, ma: trang.dataset.nccMaGoiY || '', ngungTheoDoi: false }, false, true);
    });
    nut.xoa.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (!b) return;
        const f = document.getElementById('form-xoa-ncc');
        f.elements.id.value = b.id;
        f.dataset.confirm = `Xóa nhà cung cấp ${b.ma} - ${b.ten}?` + (b.soNvl ? ` Nhà cung cấp đang gắn với ${b.soNvl} nguyên vật liệu, sẽ được bỏ khỏi các nguyên vật liệu đó.` : '');
        f.requestSubmit();
    });

    // ===================== POPUP (util/nha-cung-cap/popup-ncc.js) =====================
    const popup = window.EnkaPopupNcc.gan({ form, layDs: () => ds, maGoiY: () => trang.dataset.nccMaGoiY || '', loaiMacDinh: loaiDangLoc, dmNhom: dm.nhom });
    const moPopup = popup.mo;

    const moLai = document.getElementById('mo-lai-ncc');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else { const t = document.querySelector('[data-ncc-mo-lai-them]'); if (t) moPopup(null, false, false, t.dataset.nccMoLaiThem); }
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) luoi.denDong(chon);
})();
