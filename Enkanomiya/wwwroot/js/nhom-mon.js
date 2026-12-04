/* ===========================================================================
   ENKANOMIYA - DANH MỤC › NHÓM MÓN
   - Lưới danh sách: chọn dòng để bật Sửa/Xóa (hoặc Xem với nhân viên), nháy đúp để mở, lọc theo cột, Nạp lại.
   - Popup Thêm/Sửa/Xem: điền dữ liệu, tải danh sách món của nhóm (ChiTiet), báo trước khi đổi tên nhóm có món.
   - Kiểm tra trước khi gửi: bắt buộc, mã hợp lệ, không trùng mã/tên. Máy chủ vẫn kiểm tra lại toàn bộ;
     mọi thao tác lưu/xóa đều qua popup xác nhận.
   ======================================================================== */
(() => {
    'use strict';

    const bang = document.getElementById('bang-nhom-mon');
    if (!bang) return;
    const trang = document.querySelector('.nm');
    const laQuanLy = trang.dataset.nmQuanLy === 'true';
    const form = document.getElementById('form-nhom-mon');
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    const tk = window.EnkaTimKiem;
    const dsNhom = JSON.parse(document.getElementById('du-lieu-nhom-mon')?.textContent || '[]');
    const vn = new Intl.NumberFormat('vi-VN');
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    // ===================== LƯỚI DANH SÁCH =====================
    const nutSua = document.querySelector('[data-nm-sua]');
    const nutXoa = document.querySelector('[data-nm-xoa]');
    const nutXem = document.querySelector('[data-nm-xem]');
    const dongDuLieu = () => [...bang.tBodies[0].rows].filter(tr => tr.dataset.nmId);
    const nhomCuaDong = tr => dsNhom.find(n => n.id === Number(tr?.dataset.nmId));
    let dongChon = null;

    function chonDong(tr) {
        dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr || null;
        tr?.classList.add('enka-dong-duoc-chon');
        if (nutSua) nutSua.disabled = !tr;
        if (nutXoa) nutXoa.disabled = !tr;
        if (nutXem) nutXem.disabled = !tr;
    }

    bang.tBodies[0].addEventListener('click', e => { const tr = e.target.closest('tr[data-nm-id]'); if (tr) chonDong(tr); });
    bang.tBodies[0].addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-nm-id]'); if (tr) { chonDong(tr); moPopup(nhomCuaDong(tr)); } });
    bang.tBodies[0].addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-nm-id]');
        if (tr && e.key === 'Enter') { chonDong(tr); moPopup(nhomCuaDong(tr)); }
    });

    // Lọc theo từng cột (không phân biệt dấu).
    const oLoc = [...document.querySelectorAll('[data-nm-loc]')];
    function locBang() {
        let dem = 0;
        dongDuLieu().forEach(tr => {
            const hien = oLoc.every(o => {
                const giaTri = o.value.trim();
                if (!giaTri) return true;
                const chu = tr.cells[Number(o.dataset.nmLoc)]?.textContent || '';
                return tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase());
            });
            tr.hidden = !hien;
            if (hien) dem++;
        });
        const trong = bang.querySelector('.nm-khong-ket-qua');
        if (dsNhom.length) trong.hidden = dem > 0;
        document.querySelector('[data-nm-ket-qua]').textContent = `Hiển thị ${dem} trên ${dsNhom.length} nhóm món`;
        if (dongChon?.hidden) chonDong(null);
    }
    oLoc.forEach(o => o.addEventListener('input', locBang));

    document.querySelector('[data-nm-them]')?.addEventListener('click', () => moPopup(null));
    nutSua?.addEventListener('click', () => dongChon && moPopup(nhomCuaDong(dongChon)));
    nutXem?.addEventListener('click', () => dongChon && moPopup(nhomCuaDong(dongChon)));
    nutXoa?.addEventListener('click', () => {
        const n = nhomCuaDong(dongChon);
        if (!n) return;
        // Chặn sớm ở trình duyệt; máy chủ vẫn kiểm tra lại số món đang bán khi xóa.
        if (n.soMon > 0) {
            thongBao(`Không xóa được nhóm "${n.tenNhom}" vì còn ${n.soMon} món đang bán. Hãy chuyển các món này sang nhóm khác tại Danh mục › Thực đơn trước.`, 'loi');
            return;
        }
        const fx = document.getElementById('form-xoa-nhom-mon');
        fx.elements.id.value = n.id;
        fx.dataset.confirm = `Xóa nhóm món "${n.tenNhom}" (${n.maNhom})?`;
        fx.requestSubmit();
    });
    document.querySelector('[data-nm-danh-lai]')?.addEventListener('click', () => document.getElementById('form-danh-lai-nhom-mon').requestSubmit());
    document.querySelector('[data-nm-nap]').addEventListener('click', () => {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        window.location.reload();
    });

    // ===================== POPUP THÊM / SỬA / XEM =====================
    const truong = ten => form.elements[ten];
    const canhBaoDoiTen = form.querySelector('[data-nm-canh-bao-doi-ten]');
    const thanMon = form.querySelector('[data-nm-ds-mon]');
    const monTrong = form.querySelector('[data-nm-mon-trong]');
    let dangSua = null;
    let lanTai = 0;

    function veDanhSachMon(dsMon, thongDiep) {
        thanMon.innerHTML = (dsMon || []).map((m, i) => `<tr${m.hetMon ? ' class="nm-het-mon"' : ''}>
            <td class="cot-stt">${i + 1}</td><td>${maHoa(m.maMon || '')}</td>
            <td>${maHoa(m.ten)}${m.hetMon ? ' <span class="nm-nhan-het">Hết món</span>' : ''}</td>
            <td>${maHoa(m.loaiMon)}</td><td class="cot-tien">${vn.format(m.gia)}</td></tr>`).join('');
        monTrong.textContent = thongDiep || 'Nhóm chưa có món đang bán.';
        monTrong.hidden = (dsMon || []).length > 0;
    }

    // Tải chi tiết nhóm (danh sách món) từ máy chủ mỗi lần mở để luôn đúng dữ liệu mới nhất.
    async function taiChiTiet(id) {
        const lan = ++lanTai;
        veDanhSachMon([], 'Đang tải danh sách món...');
        try {
            const phanHoi = await fetch(`/NhomMon/ChiTiet?id=${encodeURIComponent(id)}`, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const duLieu = await phanHoi.json().catch(() => ({}));
            if (!phanHoi.ok) throw new Error(duLieu.thongBao || 'Không tải được danh sách món của nhóm.');
            if (lan === lanTai) veDanhSachMon(duLieu.mon);
        } catch (loi) {
            if (lan === lanTai) veDanhSachMon([], loi.message);
        }
    }

    function moPopup(n, tuDuLieuGui) {
        form.reset();
        delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = n?.id ? dsNhom.find(x => x.id === n.id) || null : null;
        const nguon = n || { maNhom: trang.dataset.nmMaGoiY || '', tenNhom: '', thuTu: Number(trang.dataset.nmThuTuGoiY || 1), ghiChu: '' };
        document.getElementById('tieu-de-hop-nhom-mon').textContent = !laQuanLy
            ? `Chi tiết nhóm món: ${nguon.tenNhom}` : dangSua ? `Sửa nhóm món: ${dangSua.tenNhom}` : 'Thêm nhóm món';
        truong('id').value = n?.id || 0;
        truong('maNhom').value = nguon.maNhom || '';
        truong('tenNhom').value = nguon.tenNhom || '';
        truong('thuTu').value = nguon.thuTu ?? '';
        truong('ghiChu').value = nguon.ghiChu || '';
        // Website khách hàng: tên tiếng Anh, ảnh bìa (ô chọn ảnh dùng chung), trạng thái trên web.
        truong('tenTiengAnh').value = nguon.tenTiengAnh ?? dangSua?.tenTiengAnh ?? '';
        const anhBia = dangSua?.anhBia || '';
        const khungBia = document.getElementById('nm-anh-bia');
        if (khungBia) window.EnkaChonAnh?.dat(khungBia, anhBia);
        const xemBia = form.querySelector('[data-nm-anh-bia-xem]');
        if (xemBia) { xemBia.hidden = !anhBia; if (anhBia) xemBia.src = anhBia; form.querySelector('[data-nm-anh-bia-trong]').hidden = !!anhBia; }
        const ttWeb = form.querySelector('[data-nm-trang-thai-web]');
        if (ttWeb) ttWeb.textContent = !dangSua ? 'Nhóm mới chưa lên website; bật tại Thiết lập chung › Website khách hàng.'
            : dangSua.web ? 'Nhóm đang hiện trên website.' : 'Nhóm chưa lên website; bật tại Thiết lập chung › Website khách hàng.';
        // Nhân viên không phải Quản lý chỉ xem.
        form.querySelectorAll('input:not([type=hidden]), textarea').forEach(o => { o.readOnly = !laQuanLy; });
        capNhatCanhBaoDoiTen();
        capNhatGoiYThuTu();
        if (dangSua) taiChiTiet(dangSua.id);
        else veDanhSachMon([], 'Nhóm mới chưa có món. Sau khi cất, chọn nhóm này cho món tại Danh mục › Thực đơn.');
        if (tuDuLieuGui) form.dataset.daThayDoi = 'true';
        window.EnkaPopup.mo('hop-nhom-mon');
        if (laQuanLy) (dangSua ? truong('tenNhom') : truong('maNhom')).focus();
    }

    // Đổi tên nhóm đang có món: báo trước số món sẽ đổi theo.
    function capNhatCanhBaoDoiTen() {
        const tenMoi = truong('tenNhom').value.trim();
        const doiTen = laQuanLy && dangSua && dangSua.soMon > 0 && tenMoi && tenMoi !== dangSua.tenNhom;
        canhBaoDoiTen.hidden = !doiTen;
        if (doiTen) canhBaoDoiTen.textContent = `Đổi tên nhóm "${dangSua.tenNhom}" thành "${tenMoi}": ${dangSua.soMon} món đang bán trong nhóm sẽ tự chuyển sang tên mới.`;
    }
    truong('tenNhom').addEventListener('input', capNhatCanhBaoDoiTen);
    // Thứ tự không trùng: báo ngay dưới ô khi số đã có nhóm dùng (máy chủ sẽ dời các nhóm đó xuống 1).
    const goiYThuTu = form.querySelector('[data-goi-y-thu-tu]');
    const xemTruocThuTu = () => window.EnkaThuTu?.xemTruoc(dsNhom.map(n => ({ id: n.id, ten: n.tenNhom, thuTu: n.thuTu })),
        Number(truong('id').value), Number(truong('thuTu').value), truong('tenNhom').value.trim() || 'Nhóm đang nhập') || [];
    function capNhatGoiYThuTu() {
        const doi = !laQuanLy || truong('thuTu').value === '' ? [] : xemTruocThuTu();
        goiYThuTu.hidden = !doi.length;
        goiYThuTu.textContent = doi.length ? `Số này đã có nhóm dùng. Khi lưu sẽ dời: ${window.EnkaThuTu.moTa(doi, 3)}.` : '';
    }
    truong('thuTu').addEventListener('input', capNhatGoiYThuTu);
    // Mã nhóm luôn viết hoa, giống cách máy chủ lưu.
    truong('maNhom').addEventListener('input', () => {
        const o = truong('maNhom'), viTri = o.selectionStart;
        o.value = o.value.toUpperCase();
        o.setSelectionRange(viTri, viTri);
    });
    form.addEventListener('input', () => { if (laQuanLy) form.dataset.daThayDoi = 'true'; });
    form.addEventListener('ca:doi', () => { if (laQuanLy && window.EnkaChonAnh?.daDoi(document.getElementById('nm-anh-bia'))) form.dataset.daThayDoi = 'true'; });

    // ===================== KIỂM TRA TRƯỚC KHI GỬI =====================
    function baoLoi(noiDung, phanTu) {
        thongBao(noiDung, 'loi');
        if (phanTu) { phanTu.classList.add('co-loi'); phanTu.focus?.(); }
        return false;
    }

    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('maNhom').value.trim().toUpperCase();
        const ten = truong('tenNhom').value.trim().replace(/\s+/g, ' ');
        const thuTu = truong('thuTu').value.trim();
        if (!ma) return baoLoi('Mã nhóm là bắt buộc.', truong('maNhom'));
        if (!/^[A-Z0-9_-]{1,20}$/.test(ma)) return baoLoi('Mã nhóm chỉ gồm chữ không dấu, chữ số, dấu gạch ngang hoặc gạch dưới (tối đa 20 ký tự).', truong('maNhom'));
        if (dsNhom.some(n => n.maNhom.toUpperCase() === ma && n.id !== id)) return baoLoi(`Mã nhóm "${ma}" đã tồn tại. Hãy nhập mã khác.`, truong('maNhom'));
        if (!ten) return baoLoi('Tên nhóm là bắt buộc.', truong('tenNhom'));
        if (dsNhom.some(n => n.tenNhom.toLowerCase() === ten.toLowerCase() && n.id !== id)) return baoLoi(`Đã có nhóm món tên "${ten}". Hãy đặt tên khác.`, truong('tenNhom'));
        if (!/^\d+$/.test(thuTu) || Number(thuTu) > 9999) return baoLoi('Thứ tự hiển thị là số nguyên từ 0 đến 9999.', truong('thuTu'));
        return true;
    }

    // Chạy trước bộ xác nhận chung (giao-dien.js): dữ liệu sai thì chặn, đúng thì đặt câu xác nhận.
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') return;
        if (!laQuanLy || !kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        const ten = truong('tenNhom').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm nhóm tiếp theo' : '';
        const doiTen = !canhBaoDoiTen.hidden ? ` ${dangSua.soMon} món trong nhóm sẽ chuyển sang tên mới.` : '';
        form.dataset.confirm = (Number(truong('id').value)
            ? `Lưu thay đổi nhóm món "${ten}"${them}?${doiTen}` : `Thêm nhóm món "${ten}"${them}?`) + (window.EnkaThuTu?.cauXacNhan(xemTruocThuTu()) || '');
    });

    // ===================== MỞ LẠI SAU KHI LƯU =====================
    const moLai = document.getElementById('mo-lai-nhom-mon');
    if (moLai) {
        // Máy chủ báo lỗi: mở lại popup với đúng dữ liệu vừa nhập.
        moPopup(JSON.parse(moLai.textContent), true);
    } else if (document.querySelector('[data-nm-mo-lai-them]')) {
        moPopup(null);
    }
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) {
        const tr = bang.querySelector(`tr[data-nm-id="${CSS.escape(chon)}"]`);
        chonDong(tr);
        tr?.scrollIntoView({ block: 'nearest' });
    }
})();
