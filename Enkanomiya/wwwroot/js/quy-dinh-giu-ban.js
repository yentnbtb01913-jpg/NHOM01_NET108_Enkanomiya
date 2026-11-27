/* ===========================================================================
   ENKANOMIYA - DANH MỤC › CHỨC NĂNG NHÂN VIÊN › LỄ TÂN › QUY ĐỊNH GIỮ BÀN
   - Lưới danh sách: chọn dòng để bật Sửa/Xóa, nháy đúp để sửa, lọc theo cột, Nạp lại.
   - Popup Thêm/Sửa: điền dữ liệu, ví dụ cập nhật theo số phút, lưới khung giờ (Thêm dòng/Xóa dòng).
   - Kiểm tra trước khi gửi: bắt buộc, thứ tự 3 mốc phút, khung giờ hợp lệ và không trùng.
     Máy chủ vẫn kiểm tra lại toàn bộ; mọi thao tác lưu/xóa đều qua popup xác nhận.
   ======================================================================== */
(() => {
    'use strict';

    const bang = document.getElementById('bang-quy-dinh-giu-ban');
    if (!bang) return;
    const form = document.getElementById('form-quy-dinh-giu-ban');
    const luoi = form.querySelector('[data-qd-luoi]');
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    const tk = window.EnkaTimKiem;
    const dsQuyDinh = JSON.parse(document.getElementById('du-lieu-quy-dinh-giu-ban')?.textContent || '[]');
    const MA_THU = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];
    let dangSua = null;

    // ===================== LƯỚI DANH SÁCH =====================
    const nutSua = document.querySelector('[data-qd-sua]');
    const nutXoa = document.querySelector('[data-qd-xoa]');
    const dongDuLieu = () => [...bang.tBodies[0].rows].filter(tr => tr.dataset.qdId);
    let dongChon = null;

    function chonDong(tr) {
        dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr;
        tr?.classList.add('enka-dong-duoc-chon');
        nutSua.disabled = !tr;
        // Quy định mặc định không xóa được.
        nutXoa.disabled = !tr || tr.dataset.qdMacDinh === 'true';
        nutXoa.title = tr?.dataset.qdMacDinh === 'true' ? 'Quy định mặc định không xóa được, chỉ sửa số phút.' : '';
    }
    const quyDinhCuaDong = tr => dsQuyDinh.find(q => q.id === Number(tr?.dataset.qdId));

    bang.tBodies[0].addEventListener('click', e => { const tr = e.target.closest('tr[data-qd-id]'); if (tr) chonDong(tr); });
    bang.tBodies[0].addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-qd-id]'); if (tr) { chonDong(tr); moPopup(quyDinhCuaDong(tr)); } });
    bang.tBodies[0].addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-qd-id]');
        if (tr && e.key === 'Enter') { chonDong(tr); moPopup(quyDinhCuaDong(tr)); }
    });

    // Lọc theo từng cột (không dấu).
    const oLoc = [...document.querySelectorAll('[data-qd-loc]')];
    function locBang() {
        let dem = 0;
        dongDuLieu().forEach(tr => {
            const hien = oLoc.every(o => {
                const giaTri = o.value.trim();
                if (!giaTri) return true;
                const chu = tr.cells[Number(o.dataset.qdLoc)]?.textContent || '';
                return o.tagName === 'SELECT' ? chu.trim() === giaTri : (tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase()));
            });
            tr.hidden = !hien;
            if (hien) dem++;
        });
        bang.querySelector('.cnnv-khong-ket-qua').hidden = dem > 0;
        document.querySelector('[data-qd-ket-qua]').textContent = `Hiển thị ${dem} trên ${dsQuyDinh.length} quy định`;
    }
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', locBang));

    document.querySelector('[data-qd-them]').addEventListener('click', () => moPopup(null));
    nutSua.addEventListener('click', () => dongChon && moPopup(quyDinhCuaDong(dongChon)));
    nutXoa.addEventListener('click', () => {
        const q = quyDinhCuaDong(dongChon);
        if (!q || q.laMacDinh) return;
        const fx = document.getElementById('form-xoa-quy-dinh-giu-ban');
        fx.elements.id.value = q.id;
        fx.dataset.confirm = `Xóa quy định giữ bàn "${q.ten}"? Các giờ hẹn thuộc khung giờ của quy định này sẽ dùng quy định mặc định.`;
        fx.requestSubmit();
    });
    document.querySelector('[data-qd-nap]').addEventListener('click', () => {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        window.location.reload();
    });

    // ===================== POPUP THÊM / SỬA =====================
    const truong = ten => form.elements[ten];
    const viDu = form.querySelector('[data-qd-vi-du]');

    function themDongKhung(k) {
        const tr = window.EnkaLuoiPopup.themDong(luoi);
        const tap = new Set((k?.thu || '').split(',').filter(Boolean));
        tr.querySelectorAll('[data-qd-thu]').forEach(o => { o.checked = tap.has(o.value); });
        tr.querySelector('[name=khungTu]').value = k?.tu || '';
        tr.querySelector('[name=khungDen]').value = k?.den || '';
        ghiThu(tr);
        return tr;
    }
    // Gom các thứ được chọn vào ô ẩn "khungThu" của dòng (gửi lên máy chủ).
    function ghiThu(tr) {
        tr.querySelector('[name=khungThu]').value = [...tr.querySelectorAll('[data-qd-thu]:checked')].map(o => o.value).join(',');
    }
    luoi.addEventListener('change', e => { if (e.target.matches('[data-qd-thu]')) ghiThu(e.target.closest('tr')); });

    function moPopup(q, tuDuLieuGui) {
        form.reset();
        delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = q?.id ? dsQuyDinh.find(x => x.id === q.id) || q : null;
        const laMacDinh = !!dangSua?.laMacDinh;
        const macDinh = dsQuyDinh.find(x => x.laMacDinh);
        // Thêm mới: điền sẵn số phút của quy định mặc định để Quản lý chỉ cần sửa.
        const nguon = q || { ten: '', phutDungBan: macDinh?.phutDungBan ?? '', phutChoBao: macDinh?.phutChoBao ?? '', phutGiuToiDa: macDinh?.phutGiuToiDa ?? '', dangApDung: true, ghiChu: '', khung: [] };
        document.getElementById('tieu-de-hop-quy-dinh-giu-ban').textContent = dangSua
            ? (laMacDinh ? 'Sửa quy định mặc định' : 'Sửa quy định giữ bàn') : 'Thêm quy định giữ bàn';
        truong('id').value = q?.id || 0;
        truong('ten').value = nguon.ten || '';
        truong('phutDungBan').value = nguon.phutDungBan ?? '';
        truong('phutChoBao').value = nguon.phutChoBao ?? '';
        truong('phutGiuToiDa').value = nguon.phutGiuToiDa ?? '';
        truong('dangApDung').checked = nguon.dangApDung !== false;
        truong('dangApDung').disabled = laMacDinh;
        truong('ghiChu').value = nguon.ghiChu || '';
        // Quy định mặc định không có khung giờ.
        luoi.hidden = laMacDinh;
        form.querySelector('[data-qd-ghi-chu-mac-dinh]').hidden = !laMacDinh;
        window.EnkaLuoiPopup.xoaHet(luoi);
        if (!laMacDinh) {
            (nguon.khung || []).forEach(themDongKhung);
            if (!(nguon.khung || []).length) themDongKhung({ thu: 'T2,T3,T4,T5,T6,T7,CN', tu: '', den: '' });
            window.EnkaLuoiPopup.chonDong(luoi, null);
        }
        capNhatViDu();
        if (tuDuLieuGui) form.dataset.daThayDoi = 'true';
        window.EnkaPopup.mo('hop-quy-dinh-giu-ban');
        truong('ten').focus();
    }

    // Ví dụ minh họa theo số phút đang nhập: khách hẹn 18:00.
    function capNhatViDu() {
        const d = Number(truong('phutDungBan').value), c = Number(truong('phutChoBao').value), g = Number(truong('phutGiuToiDa').value);
        if (!(d > 0 && c > 0 && g > 0)) { viDu.textContent = 'Nhập đủ 3 mốc thời gian để xem ví dụ.'; return; }
        const gio = p => { const x = ((p % 1440) + 1440) % 1440; return `${String(Math.floor(x / 60)).padStart(2, '0')}:${String(x % 60).padStart(2, '0')}`; };
        const hen = 18 * 60;
        viDu.innerHTML = `<strong>Ví dụ khách hẹn 18:00:</strong> từ <strong>${gio(hen - d)}</strong> bàn không nhận khách khác · `
            + `<strong>${gio(hen + c)}</strong> chưa đến thì tô đỏ nhắc gọi khách · <strong>${gio(hen + g)}</strong> vẫn chưa đến thì nhả bàn · `
            + `khách đến thì bàn bận đến <strong>${gio(hen + d)}</strong>.`;
    }
    ['phutDungBan', 'phutChoBao', 'phutGiuToiDa'].forEach(t => truong(t).addEventListener('input', capNhatViDu));
    form.addEventListener('input', () => { form.dataset.daThayDoi = 'true'; });
    form.addEventListener('change', () => { form.dataset.daThayDoi = 'true'; });

    // ===================== KIỂM TRA TRƯỚC KHI GỬI =====================
    const sangPhut = gio => { const [h, m] = String(gio).split(':').map(Number); return h * 60 + m; };
    const moTaKhung = k => `${k.thu.split(',').join(', ')} ${k.tu}–${k.den}`;
    const trungNhau = (a, b) => a.thu.split(',').some(t => b.thu.split(',').includes(t))
        && sangPhut(a.tu) < sangPhut(b.den) && sangPhut(b.tu) < sangPhut(a.den);

    function baoLoi(noiDung, phanTu) {
        thongBao(noiDung, 'loi');
        if (phanTu) { phanTu.classList.add('co-loi'); phanTu.focus?.(); }
        return false;
    }

    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const ten = truong('ten').value.trim();
        if (!ten) return baoLoi('Tên quy định là bắt buộc.', truong('ten'));
        if (dsQuyDinh.some(q => q.ten.toLowerCase() === ten.toLowerCase() && q.id !== Number(truong('id').value)))
            return baoLoi(`Đã có quy định tên "${ten}". Hãy đặt tên khác.`, truong('ten'));
        const d = Number(truong('phutDungBan').value), c = Number(truong('phutChoBao').value), g = Number(truong('phutGiuToiDa').value);
        for (const [ten2, so] of [['phutDungBan', d], ['phutChoBao', c], ['phutGiuToiDa', g]])
            if (!Number.isInteger(so) || so <= 0) return baoLoi('Các mốc thời gian phải là số phút nguyên lớn hơn 0.', truong(ten2));
        if (d > 1440) return baoLoi('Thời gian dùng bàn tối đa 1440 phút (24 giờ).', truong('phutDungBan'));
        if (c >= g) return baoLoi('Thời gian chờ trước khi báo phải nhỏ hơn thời gian giữ bàn tối đa.', truong('phutChoBao'));
        if (g >= d) return baoLoi('Thời gian giữ bàn tối đa phải nhỏ hơn thời gian dùng bàn.', truong('phutGiuToiDa'));
        if (luoi.hidden) return true;

        const dsDong = [...luoi.querySelector('[data-luoi-than]').rows];
        if (!dsDong.length) return baoLoi('Hãy thêm ít nhất một dòng khung giờ áp dụng (bấm Thêm dòng).');
        const dsKhung = [];
        for (const [i, tr] of dsDong.entries()) {
            ghiThu(tr);
            const k = { thu: tr.querySelector('[name=khungThu]').value, tu: tr.querySelector('[name=khungTu]').value, den: tr.querySelector('[name=khungDen]').value };
            if (!k.thu) return baoLoi(`Khung giờ dòng ${i + 1}: hãy chọn ít nhất một thứ trong tuần.`, tr);
            if (!k.tu || !k.den) return baoLoi(`Khung giờ dòng ${i + 1}: hãy nhập đủ Từ giờ và Đến giờ.`, tr);
            if (sangPhut(k.tu) >= sangPhut(k.den)) return baoLoi(`Khung giờ dòng ${i + 1}: Từ giờ phải trước Đến giờ (khung qua nửa đêm thì tách thành 2 dòng).`, tr);
            dsKhung.push(k);
        }
        for (let i = 0; i < dsKhung.length; i++)
            for (let j = i + 1; j < dsKhung.length; j++)
                if (trungNhau(dsKhung[i], dsKhung[j])) return baoLoi(`Khung giờ dòng ${i + 1} và dòng ${j + 1} bị trùng nhau.`, dsDong[j]);
        if (truong('dangApDung').checked) {
            const id = Number(truong('id').value);
            for (const [i, k] of dsKhung.entries())
                for (const q of dsQuyDinh.filter(x => !x.laMacDinh && x.dangApDung && x.id !== id))
                    for (const k2 of q.khung)
                        if (trungNhau(k, k2)) return baoLoi(`Khung giờ dòng ${i + 1} trùng với quy định "${q.ten}" (${moTaKhung(k2)}). Mỗi giờ hẹn chỉ được thuộc một quy định.`, dsDong[i]);
        }
        return true;
    }

    // Chạy trước bộ xác nhận chung (giao-dien.js): dữ liệu sai thì chặn, đúng thì đặt câu xác nhận.
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') return;
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        const ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm quy định tiếp theo' : '';
        form.dataset.confirm = Number(truong('id').value) ? `Lưu thay đổi quy định giữ bàn "${ten}"${them}?` : `Thêm quy định giữ bàn "${ten}"${them}?`;
    });

    // ===================== MỞ LẠI SAU KHI LƯU =====================
    const moLai = document.getElementById('mo-lai-quy-dinh-giu-ban');
    if (moLai) {
        // Máy chủ báo lỗi: mở lại popup với đúng dữ liệu vừa nhập.
        const q = JSON.parse(moLai.textContent);
        moPopup({ ...q, laMacDinh: dsQuyDinh.find(x => x.id === q.id)?.laMacDinh }, true);
    } else if (document.querySelector('[data-qd-mo-lai-them]')) {
        moPopup(null);
    }
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) chonDong(bang.querySelector(`tr[data-qd-id="${CSS.escape(chon)}"]`));
})();
