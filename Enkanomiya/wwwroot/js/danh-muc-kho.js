/* ===========================================================================
   ENKANOMIYA - DANH MỤC › KHO / NHÓM NVL / ĐƠN VỊ TÍNH / NHÓM KHÁCH HÀNG / NHÓM NHÀ CUNG CẤP
   Lưới chung (util/danh-muc/luoi-danh-muc.js) + popup Thêm/Sửa. Mọi thao tác lưu, xóa đều qua popup xác nhận.
   ======================================================================== */
(() => {
    'use strict';
    const trang = document.querySelector('[data-dmk-loai]');
    const bang = document.getElementById('bang-dmk');
    const form = document.getElementById('form-dmk');
    if (!trang || !bang || !form) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const ds = JSON.parse(document.getElementById('du-lieu-dmk')?.textContent || '[]');
    const donVi = trang.dataset.dmkDonVi;
    const coMa = trang.dataset.dmkCoMa === 'true';
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));
    const nutSua = document.querySelector('[data-dmk-sua]'), nutXoa = document.querySelector('[data-dmk-xoa]');

    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-dmk-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'), donVi,
        khiChon: tr => { nutSua.disabled = nutXoa.disabled = !tr; },
        khiMo: tr => moPopup(banGhi(tr)),
        khiNap: napLai
    });
    // Nạp lại giữ thẻ đang xem (Thiết lập hệ thống › Kho dùng ?tab=kho).
    function napLai() {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        const tab = new URLSearchParams(location.search).get('tab');
        location.href = location.pathname + (tab ? '?tab=' + encodeURIComponent(tab) : '');
    }
    document.querySelector('[data-dmk-nap]').addEventListener('click', napLai);
    document.querySelector('[data-dmk-them]').addEventListener('click', () => moPopup(null));
    nutSua.addEventListener('click', () => { const b = banGhi(luoi.dongChon()); if (b) moPopup(b); });
    nutXoa.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (!b) return;
        if (trang.dataset.dmkLoai === 'nhom-kh' && b.ma.toUpperCase() === 'VIP') { thongBao('Nhóm Khách VIP là nhóm hệ thống, không xóa được. Có thể chọn Ngừng theo dõi.', 'loi'); return; }
        if (b.macDinh) { thongBao(`Kho ${b.ten} đang là kho mặc định, không xóa được. Chọn kho mặc định khác ở Thiết lập hệ thống › Kho trước.`, 'loi'); return; }
        if (b.soNvl > 0) { thongBao(`${b.ten} đang được ${b.soNvl} ${trang.dataset.dmkDoiTuong} sử dụng nên không xóa được. Có thể chọn Ngừng theo dõi.`, 'loi'); return; }
        const f = document.getElementById('form-xoa-dmk');
        f.elements.id.value = b.id;
        f.dataset.confirm = `Xóa ${donVi} ${coMa ? b.ma + ' - ' : ''}${b.ten}?`;
        f.requestSubmit();
    });

    const truong = ten => form.elements[ten];
    const oNgung = form.querySelector('input[type=checkbox][name=ngungTheoDoi]');
    function moPopup(b, tuDuLieuGui) {
        form.reset();
        form.dataset.daThayDoi = 'false';
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        truong('id').value = b?.id || 0;
        if (coMa) {
            truong('ma').value = b?.ma ?? trang.dataset.dmkMaGoiY ?? '';
            // Mã nhóm VIP cố định (Thu ngân nhận biết khách VIP theo mã này).
            truong('ma').readOnly = trang.dataset.dmkLoai === 'nhom-kh' && !!b?.id && String(b.ma).toUpperCase() === 'VIP';
        }
        truong('ten').value = b?.ten || '';
        truong('ghiChu').value = b?.ghiChu || '';
        oNgung.checked = !!b?.ngungTheoDoi;
        document.getElementById('tieu-de-hop-dmk').textContent = b?.id ? `Sửa ${donVi}: ${b.ten}` : `Thêm ${donVi}`;
        window.EnkaPopup.mo('hop-dmk');
        if (tuDuLieuGui) form.dataset.daThayDoi = 'true';
        (coMa && !b?.id ? truong('ma') : truong('ten')).focus();
    }
    if (coMa) truong('ma').addEventListener('input', () => { const o = truong('ma'), v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
    form.addEventListener('input', e => { form.dataset.daThayDoi = 'true'; if (e.target.value?.trim?.()) e.target.classList.remove('co-loi'); });

    function baoLoi(nd, o) { thongBao(nd, 'loi'); o?.classList.add('co-loi'); o?.focus(); return false; }
    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        if (coMa) {
            const ma = truong('ma').value.trim().toUpperCase();
            if (!ma) return baoLoi(`Mã ${donVi} là bắt buộc.`, truong('ma'));
            if (!/^[A-Z0-9._-]{1,20}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và . _ - (tối đa 20 ký tự).', truong('ma'));
            if (ds.some(x => x.ma.toUpperCase() === ma && x.id !== id)) return baoLoi(`Mã "${ma}" đã tồn tại.`, truong('ma'));
        }
        const ten = truong('ten').value.trim();
        if (!ten) return baoLoi(`Tên ${donVi} là bắt buộc.`, truong('ten'));
        if (!coMa && ds.some(x => x.ten.toLowerCase() === ten.toLowerCase() && x.id !== id)) return baoLoi(`Đơn vị "${ten}" đã có trong danh mục.`, truong('ten'));
        return true;
    }
    form.addEventListener('submit', e => {
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); delete form.dataset.daXacNhan; return; }
        if (form.dataset.daXacNhan === '1') return;
        const ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi ${donVi} ${ten}` : `Thêm ${donVi} ${ten}`) + `${them}?`;
    });

    const moLai = document.getElementById('mo-lai-dmk');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-dmk-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) luoi.denDong(chon);
})();
