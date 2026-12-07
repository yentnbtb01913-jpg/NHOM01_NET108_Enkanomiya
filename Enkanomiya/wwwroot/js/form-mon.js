/* ===========================================================================
   ENKANOMIYA - POPUP THÊM / SỬA MÓN (Danh mục › Thực đơn): mã món, mã vạch, đơn vị tính, giá bán
   - Mã món: món mới tự điền mã tiếp theo (MON033); gõ tới đâu kiểm tra trùng tới đó, báo ngay dưới ô.
   - Mã vạch: món thường tự sinh EAN-13 khi lưu (ô chỉ để xem); Đồ uống đóng chai / Mặt hàng khác
     được quét hoặc nhập mã in trên bao bì (kiểm tra đúng chuẩn và không trùng).
   - Đơn vị tính: bấm vào ô hiện bảng chọn các đơn vị đang có (vẫn gõ được đơn vị mới).
   - Giá bán: hiện 149.000 khi gõ, gửi về máy chủ số thô 149000 qua ô ẩn name="gia".
   Mã còn lỗi hoặc đang chờ kiểm tra thì chặn gửi form, nên không mất dữ liệu đã nhập.
   Gọi EnkaFormMon.napLai(laMoi) sau khi quan-ly.js mở popup (Thêm / Sửa).
   ======================================================================== */
(() => {
    'use strict';
    const form = document.getElementById('form-mon');
    if (!form) return;
    const o = ten => form.elements.namedItem(ten);
    const oMa = o('maMon'), oVach = o('maVach'), oDvt = o('donVi'), oGia = o('gia');
    const oGiaHienThi = form.querySelector('[data-gia-hien-thi]');
    const baoMa = form.querySelector('[data-bao-ma-mon]'), baoVach = form.querySelector('[data-bao-ma-vach]');
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const hopLeVach = ma => window.EnkaMaVach ? window.EnkaMaVach.hopLe(ma) : /^\d{8}$|^\d{12,13}$/.test(ma);
    const LOI_DINH_DANG_VACH = 'Mã vạch phải là EAN-8, UPC-A hoặc EAN-13 (8, 12 hoặc 13 chữ số, đúng số kiểm tra).';

    // ===================== GIÁ BÁN =====================
    function hienGia() { if (oGiaHienThi) oGiaHienThi.value = vn.format(Number(oGia.value) || 0); }
    oGiaHienThi?.addEventListener('input', () => {
        const tuCuoi = oGiaHienThi.value.length - (oGiaHienThi.selectionEnd ?? oGiaHienThi.value.length);
        const so = oGiaHienThi.value.replace(/\D/g, '').replace(/^0+(?=\d)/, '').slice(0, 13);
        oGia.value = so || '0';
        oGiaHienThi.value = so ? vn.format(Number(so)) : '';
        // Giữ con trỏ đúng chỗ (tính từ cuối) sau khi chèn dấu chấm.
        const viTri = Math.max(0, oGiaHienThi.value.length - tuCuoi);
        oGiaHienThi.setSelectionRange(viTri, viTri);
    });
    oGiaHienThi?.addEventListener('focus', () => oGiaHienThi.select());
    oGiaHienThi?.addEventListener('blur', () => { if (!oGiaHienThi.value.trim()) { oGia.value = '0'; hienGia(); } });

    // ===================== ĐƠN VỊ TÍNH =====================
    let dsDonVi = [];
    try { dsDonVi = JSON.parse(oDvt?.dataset.dsDonVi || '[]'); } catch { dsDonVi = []; }
    if (oDvt && window.EnkaOChon) {
        window.EnkaOChon.gan(oDvt, {
            layDs: () => dsDonVi.map(ten => ({ ten })),
            cot: [{ ten: 'Đơn vị tính đang có', lay: x => x.ten }],
            chuoi: x => x.ten,
            khiChon: () => { form.dataset.daThayDoi = 'true'; },
            khiKhongKhop: () => { }, // gõ đơn vị mới: giữ nguyên chữ đã gõ
            moKhiBam: true, rongToiThieu: 200, toiDa: 200
        });
    }

    // ===================== MÃ VẠCH =====================
    // Mã đang lưu của món (khi Sửa) để trả lại khi đổi loại món qua lại.
    let maVachDangLuu = '', maMonDangLuu = '';
    const choNhapVach = () => {
        const loai = o('loaiMon').value;
        return loai === 'Khác' || (loai === 'Đồ uống' && o('loaiDoUong')?.value === 'Đóng chai');
    };
    const laMaNoiBo = ma => /^20\d{11}$/.test(ma) && hopLeVach(ma);
    function capNhatOVach() {
        const nhap = choNhapVach();
        oVach.readOnly = !nhap;
        oVach.placeholder = nhap ? 'Quét hoặc nhập mã in trên bao bì (để trống: tự sinh)' : 'Tự sinh khi lưu (EAN-13)';
        oVach.title = nhap ? '' : 'Món chế biến tại nhà hàng dùng mã vạch hệ thống tự sinh (EAN-13, đầu 20).';
        // Món không được nhập tay: chỉ hiện mã nội bộ đang có (mã nhập tay cũ sẽ được thay bằng mã tự sinh khi lưu).
        if (!nhap) oVach.value = laMaNoiBo(maVachDangLuu) ? maVachDangLuu : '';
        else if (!oVach.value && maVachDangLuu) oVach.value = maVachDangLuu;
    }

    // ===================== KIỂM TRA TRÙNG (máy chủ) =====================
    let hen = 0, phien = 0, choKetQua = false;
    function datBao(bao, oNhap, loi, ok) {
        oNhap.setCustomValidity(loi || '');
        oNhap.classList.toggle('co-loi', !!loi);
        if (!bao) return;
        bao.textContent = loi || ok || '';
        bao.classList.toggle('loi', !!loi);
        bao.hidden = !(loi || ok);
    }
    async function kiemTra() {
        const ma = oMa.value.trim();
        const vach = oVach.readOnly ? '' : oVach.value.trim();
        const loiDinhDang = vach && !hopLeVach(vach) ? LOI_DINH_DANG_VACH : '';
        const lan = ++phien;
        const thamSo = new URLSearchParams({
            id: o('id').value || '0', maMon: ma, maVach: loiDinhDang ? '' : vach,
            loaiMon: o('loaiMon').value, loaiDoUong: o('loaiDoUong')?.value || ''
        });
        try {
            const phanHoi = await fetch('/QuanLyMoRong/KiemTraMaMon?' + thamSo, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            if (!phanHoi.ok) throw new Error();
            const kq = await phanHoi.json();
            if (lan !== phien) return;
            // Sửa món mà giữ nguyên mã của chính món đó thì không cần báo "chưa có món nào dùng".
            const maCuaMon = ma.toLowerCase() === maMonDangLuu.toLowerCase();
            datBao(baoMa, oMa, kq.maMon, ma && !kq.maMon && !maCuaMon ? '✓ Mã chưa có món nào dùng.' : '');
            datBao(baoVach, oVach, loiDinhDang || kq.maVach, '');
        } catch {
            // Mất kết nối: không chặn người dùng, máy chủ vẫn kiểm tra lại khi lưu.
            if (lan !== phien) return;
            datBao(baoMa, oMa, '', '');
            datBao(baoVach, oVach, loiDinhDang, '');
        }
    }
    function henKiemTra(ngay = false) {
        window.clearTimeout(hen);
        choKetQua = true;
        hen = window.setTimeout(() => kiemTra().finally(() => { choKetQua = false; }), ngay ? 0 : 300);
    }
    form.addEventListener('input', e => { if (e.target === oMa || e.target === oVach) henKiemTra(); });
    form.addEventListener('change', e => {
        if (e.target.name === 'loaiMon' || e.target.name === 'loaiDoUong') { capNhatOVach(); henKiemTra(true); }
    });

    // Bấm Cất / Cất & Thêm: đang chờ kết quả kiểm tra thì đợi xong rồi mới gửi; mã lỗi thì quay về thẻ Thông tin chung để sửa.
    document.addEventListener('submit', e => {
        if (e.target !== form || form.dataset.daXacNhan === '1') return;
        if (choKetQua) {
            e.preventDefault(); e.stopImmediatePropagation();
            const nut = e.submitter;
            window.clearTimeout(hen);
            kiemTra().finally(() => { choKetQua = false; form.requestSubmit(nut || undefined); });
            return;
        }
        if (!oMa.checkValidity() || !oVach.checkValidity()) form.querySelector('[data-the="mon-chung"]')?.click();
    }, true);

    // ===================== MỞ POPUP =====================
    window.EnkaFormMon = {
        async napLai(laMoi) {
            maVachDangLuu = laMoi ? '' : oVach.value.trim();
            maMonDangLuu = laMoi ? '' : oMa.value.trim();
            hienGia();
            datBao(baoMa, oMa, '', '');
            datBao(baoVach, oVach, '', '');
            capNhatOVach();
            if (laMoi && !oMa.value.trim()) {
                try {
                    const phanHoi = await fetch('/QuanLyMoRong/MaMonTiepTheo', { credentials: 'same-origin', headers: { Accept: 'application/json' } });
                    const kq = phanHoi.ok ? await phanHoi.json() : null;
                    if (kq?.ma && !oMa.value.trim()) oMa.value = kq.ma;
                } catch { /* không có gợi ý thì người dùng tự nhập */ }
            }
            if (oMa.value.trim() || oVach.value.trim()) henKiemTra(true);
        }
    };
})();
