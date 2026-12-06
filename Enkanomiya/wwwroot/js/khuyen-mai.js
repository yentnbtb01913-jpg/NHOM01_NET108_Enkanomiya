/* ===========================================================================
   ENKANOMIYA - QUẢN LÝ BÁN HÀNG › KHUYẾN MẠI (giao diện như Danh mục › Thực đơn)
   - Lưới: lọc theo cột, phân trang, chọn dòng bật Nhân bản / Sửa / Xóa / Tạm dừng, nháy đúp hoặc nút Sửa ở cột Thao tác để sửa.
   - Popup Thêm / Nhân bản / Sửa: kiểm tra ngay trên trình duyệt (máy chủ kiểm tra lại), đóng khi đã sửa thì hỏi có cất không.
   - Xóa: chặn khi đã dùng ở hóa đơn; Tạm dừng / Áp dụng: hỏi xác nhận rồi gửi form.
   ======================================================================== */
(() => {
    'use strict';
    const trang = document.querySelector('.km-trang[data-km-ma-goi-y]');
    const bang = document.getElementById('bang-km');
    const form = document.getElementById('form-km');
    if (!trang || !bang || !form) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const ds = JSON.parse(document.getElementById('du-lieu-km')?.textContent || '[]');
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));
    const homNay = () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
    const ngayVn = s => s ? s.split('-').reverse().join('/') : '';
    // Đọc tỷ lệ kiểu Việt Nam (12,5) hoặc kiểu máy (12.5).
    const docTyLe = s => { const t = String(s ?? '').trim().replace(/\s/g, '').replace(',', '.'); return /^\d+(\.\d+)?$/.test(t) ? Number(t) : NaN; };

    // ===================== LƯỚI =====================
    const nut = {
        nhanBan: document.querySelector('[data-km-nhan-ban]'), sua: document.querySelector('[data-km-sua]'),
        xoa: document.querySelector('[data-km-xoa]'), doi: document.querySelector('[data-km-doi]')
    };
    function capNhatNut(tr) {
        const b = banGhi(tr);
        Object.values(nut).forEach(x => { x.disabled = !b; });
        nut.doi.querySelector('span').textContent = b && !b.dangApDung ? 'Áp dụng' : 'Tạm dừng';
        nut.xoa.title = b?.soHoaDon ? `Đã dùng ở ${b.soHoaDon} hóa đơn – không xóa được, hãy Tạm dừng.` : '';
    }
    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-km-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'),
        donVi: 'chương trình', khiChon: capNhatNut, khiMo: tr => moPopup(banGhi(tr)), khiNap: napLai
    });
    function napLai() { window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.href = location.pathname; }
    document.querySelector('[data-km-nap]').addEventListener('click', napLai);
    document.querySelector('[data-km-them]').addEventListener('click', () => moPopup(null));
    nut.sua.addEventListener('click', () => { const b = banGhi(luoi.dongChon()); if (b) moPopup(b); });
    // Nhân bản: chép thông tin sang chương trình mới với mã gợi ý mới; tên thêm "(bản sao)" vì tên không được trùng.
    nut.nhanBan.addEventListener('click', () => {
        const b = banGhi(luoi.dongChon());
        if (b) moPopup({ ...b, id: 0, ma: trang.dataset.kmMaGoiY || '', ten: `${b.ten} (bản sao)`, soHoaDon: 0 }, false, true);
    });
    nut.xoa.addEventListener('click', () => xoa(banGhi(luoi.dongChon())));
    nut.doi.addEventListener('click', () => doiTrangThai(banGhi(luoi.dongChon())));
    // Cột Thao tác: nút trên từng dòng (chọn dòng trước rồi làm).
    bang.tBodies[0].addEventListener('click', e => {
        const tr = e.target.closest('tr[data-id]');
        if (!tr) return;
        if (e.target.closest('[data-km-sua-dong]')) { luoi.chonDong(tr); moPopup(banGhi(tr)); }
        else if (e.target.closest('[data-km-doi-dong]')) { luoi.chonDong(tr); doiTrangThai(banGhi(tr)); }
    });

    function xoa(b) {
        if (!b) return;
        if (b.soHoaDon > 0) { thongBao(`Khuyến mại ${b.ma} - ${b.ten} đã dùng ở ${b.soHoaDon} hóa đơn nên không xóa được (hóa đơn cũ cần giữ thông tin khuyến mại). Hãy bấm Tạm dừng để ngừng áp dụng.`, 'loi'); return; }
        const f = document.getElementById('form-xoa-km');
        f.elements.id.value = b.id;
        f.dataset.confirm = `Bạn có chắc chắn muốn xóa khuyến mại <<${b.ma} - ${b.ten}>> không?`;
        f.requestSubmit();
    }
    function doiTrangThai(b) {
        if (!b) return;
        const f = document.getElementById('form-doi-km');
        f.elements.id.value = b.id;
        f.dataset.confirm = b.dangApDung
            ? `Tạm dừng khuyến mại ${b.ma} - ${b.ten}? Thu ngân sẽ không chọn được chương trình này cho đến khi áp dụng lại.`
            : `Áp dụng lại khuyến mại ${b.ma} - ${b.ten} (giảm ${b.tyLe}%)?`
              + (b.denNgay && b.denNgay < homNay() ? ` Lưu ý: chương trình đã hết hạn từ ${ngayVn(b.denNgay)}, cần sửa Thời gian áp dụng thì Thu ngân mới chọn được.` : '')
              + (b.tuNgay && b.tuNgay > homNay() ? ` Chương trình bắt đầu từ ${ngayVn(b.tuNgay)}.` : '');
        f.requestSubmit();
    }

    // ===================== POPUP THÊM / SỬA =====================
    const truong = ten => form.elements[ten];
    const oApDung = truong('dangApDung');
    const goiYTt = form.querySelector('[data-km-goi-y-tt]');
    const canhBaoHd = form.querySelector('[data-km-canh-bao-hd]');
    let dangSua = null;
    // Gợi ý trạng thái sẽ có sau khi cất (theo ô Đang áp dụng + thời gian áp dụng).
    function veGoiYTrangThai() {
        const tu = truong('tuNgay').value, den = truong('denNgay').value, hn = homNay();
        let t = '';
        if (!oApDung.checked) t = 'Tạm dừng – Thu ngân không chọn được.';
        else if (tu && tu > hn) t = `Chưa đến ngày – Thu ngân chọn được từ ${ngayVn(tu)}.`;
        else if (den && den < hn) t = 'Hết hạn – đã qua "Đến ngày", Thu ngân không chọn được.';
        else t = 'Đang áp dụng – Thu ngân chọn được khi tính tiền.';
        goiYTt.textContent = t;
        goiYTt.classList.toggle('km-goi-y-tat', !t.startsWith('Đang'));
    }
    function moPopup(k, tuDuLieuGui, laNhanBan) {
        form.reset();
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = k?.id ? ds.find(x => x.id === Number(k.id)) || null : null;
        const g = k || { ma: trang.dataset.kmMaGoiY || '', dangApDung: true };
        document.getElementById('tieu-de-hop-km').textContent = dangSua ? `Sửa khuyến mại: ${dangSua.ten}` : laNhanBan ? 'Nhân bản khuyến mại' : 'Thêm khuyến mại';
        truong('id').value = k?.id || 0;
        ['ma', 'ten', 'tyLe', 'tuNgay', 'denNgay', 'ghiChu'].forEach(t => { truong(t).value = g[t] ?? ''; });
        oApDung.checked = g.dangApDung !== false && g.dangApDung !== 'false';
        canhBaoHd.hidden = !dangSua?.soHoaDon;
        canhBaoHd.textContent = dangSua?.soHoaDon
            ? `Chương trình đã dùng ở ${dangSua.soHoaDon} hóa đơn. Đổi tỷ lệ giảm: hóa đơn đã thanh toán giữ nguyên số tiền giảm, hóa đơn chưa thanh toán đang chọn chương trình này sẽ tính theo tỷ lệ mới.` : '';
        veGoiYTrangThai();
        window.EnkaPopup.mo('hop-km');
        form.dataset.daThayDoi = tuDuLieuGui || laNhanBan ? 'true' : 'false';
        (dangSua ? truong('ten') : truong('ma')).focus();
    }
    truong('ma').addEventListener('input', () => { const o = truong('ma'), v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
    form.addEventListener('input', e => { form.dataset.daThayDoi = 'true'; if (e.target.value?.trim?.()) e.target.classList.remove('co-loi'); veGoiYTrangThai(); });
    form.addEventListener('change', () => { form.dataset.daThayDoi = 'true'; veGoiYTrangThai(); });

    function baoLoi(nd, o) { thongBao(nd, 'loi'); if (o) { o.classList.add('co-loi'); o.focus(); } return false; }
    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim().replace(/\s+/g, ' '), tlChu = truong('tyLe').value.trim();
        let du = true;
        [['ma', ma], ['ten', ten], ['tyLe', tlChu]].forEach(([t, v]) => { if (!v) { truong(t).classList.add('co-loi'); du = false; } });
        if (!du) return baoLoi('Vui lòng nhập đủ các ô bắt buộc (*): Mã khuyến mại, Tên chương trình, Tỷ lệ giảm.', form.querySelector('.co-loi'));
        if (!/^[A-Z0-9._\-/]{1,30}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).', truong('ma'));
        if (ds.some(x => x.ma.toUpperCase() === ma && x.id !== id)) return baoLoi(`Mã khuyến mại "${ma}" đã tồn tại.`, truong('ma'));
        const trung = ds.find(x => x.ten.trim().toLowerCase() === ten.toLowerCase() && x.id !== id);
        if (trung) return baoLoi(`Tên chương trình đã dùng cho ${trung.ma} – ${trung.ten}.`, truong('ten'));
        const tl = docTyLe(tlChu);
        if (Number.isNaN(tl)) return baoLoi('Tỷ lệ giảm phải là số, VD 10 hoặc 12,5.', truong('tyLe'));
        if (tl <= 0 || tl > 100) return baoLoi('Tỷ lệ giảm phải lớn hơn 0 và không quá 100%.', truong('tyLe'));
        if (!/^\d+([.,]\d{1,2})?$/.test(tlChu.replace(/\s/g, ''))) return baoLoi('Tỷ lệ giảm tối đa 2 chữ số thập phân.', truong('tyLe'));
        const tu = truong('tuNgay').value, den = truong('denNgay').value;
        if (tu && den && tu > den) return baoLoi('Áp dụng từ ngày không được sau đến ngày.', truong('denNgay'));
        return true;
    }
    form.addEventListener('submit', e => {
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); delete form.dataset.daXacNhan; return; }
        if (form.dataset.daXacNhan === '1') return;
        const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        const tlMoi = docTyLe(truong('tyLe').value), doiTyLe = dangSua && dangSua.soHoaDon > 0 && docTyLe(dangSua.tyLe) !== tlMoi;
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi khuyến mại ${ma} - ${ten}` : `Thêm khuyến mại ${ma} - ${ten}`) + `${them}?`
            + (doiTyLe ? ` Tỷ lệ giảm đổi từ ${dangSua.tyLe}% sang ${String(tlMoi).replace('.', ',')}%: chỉ ảnh hưởng hóa đơn chưa thanh toán.` : '');
    });

    const moLai = document.getElementById('mo-lai-km');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-km-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) luoi.denDong(chon);
})();
