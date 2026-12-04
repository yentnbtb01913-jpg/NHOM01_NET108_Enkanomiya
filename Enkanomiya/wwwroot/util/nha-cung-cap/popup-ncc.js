/* ===========================================================================
   ENKANOMIYA - POPUP THÊM / SỬA NHÀ CUNG CẤP (dùng chung)
   Dùng ở Danh mục › Nhà cung cấp (gửi form thường, popup xác nhận chung) và ở Mua hàng › Nhập hàng
   (nút + cạnh ô Nhà cung cấp, gửi AJAX rồi chọn luôn nhà cung cấp vừa thêm).
   Popup theo loại như CUKCUK: Tổ chức có Fax + Thông tin người liên hệ; Cá nhân có Xưng hô, Số CCCD, Ngày cấp, Nơi cấp.
   Thứ tự ô và nhãn đổi theo loại bằng lớp dt-ncc-ca-nhan trên form (xem doi-tac.css). Ngừng theo dõi chỉ hiện khi Sửa.

   EnkaPopupNcc.gan({ form, layDs, maGoiY, loaiMacDinh, dmNhom, ajax, khiLuu }) → { mo(n, tuDuLieuGui, laNhanBan, loaiThem) }
     layDs()        : danh sách nhà cung cấp hiện có [{id, ma, ...}] để kiểm tra trùng mã
     maGoiY()       : mã gợi ý cho nhà cung cấp mới
     loaiMacDinh()  : true = mặc định Cá nhân khi Thêm
     dmNhom         : [{id, ma, ten, ngung}] nhóm nhà cung cấp
     ajax + khiLuu  : gửi AJAX (Accept JSON), gọi khiLuu(kq) khi lưu xong
   ======================================================================== */
(() => {
    'use strict';
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const CAC_O = ['ma', 'ten', 'diaChi', 'maSoThue', 'dienThoai', 'fax', 'email', 'soNoToiDa', 'hanNo', 'soTaiKhoan', 'nganHang',
        'nguoiLienHe', 'chucDanh', 'diaChiLienHe', 'diDongLienHe', 'emailLienHe', 'ghiChu', 'ngayCap', 'noiCap'];

    function gan(cfg) {
        const form = cfg.form;
        const idHop = form.closest('.enka-popup-chuan')?.id || 'hop-ncc';
        const dmNhom = cfg.dmNhom || [];
        const truong = ten => form.elements[ten];
        const caNhan = () => form.querySelector('input[name=laCaNhan]:checked')?.value === 'true';
        function apLoai() {
            const cn = caNhan();
            form.classList.toggle('dt-ncc-ca-nhan', cn);
            truong('maSoThue').maxLength = cn ? 12 : 14;
        }
        form.querySelectorAll('input[name=laCaNhan]').forEach(r => r.addEventListener('change', () => { apLoai(); form.dataset.daThayDoi = 'true'; }));
        function veNhom(giu) {
            const o = truong('nhomNhaCungCapId');
            const cu = giu ?? o.value;
            o.innerHTML = '<option value=""></option>' + dmNhom.filter(x => !x.ngung || String(x.id) === String(cu))
                .map(x => `<option value="${x.id}">${esc(x.ten)}</option>`).join('');
            o.value = cu ?? '';
        }
        // Xưng hô: Tổ chức = của người liên hệ, Cá nhân = của chính nhà cung cấp (cùng một cột dữ liệu). Giá trị cũ ngoài danh sách vẫn giữ.
        function datXungHo(o, v) {
            if (v && ![...o.options].some(x => x.value === v)) o.add(new Option(v, v));
            o.value = v || '';
        }
        function mo(n, tuDuLieuGui, laNhanBan, loaiThem) {
            form.reset();
            form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
            const dangSua = n?.id ? cfg.layDs().find(x => x.id === n.id) || null : null;
            const g = n || { ma: cfg.maGoiY() || '', soNoToiDa: 0, hanNo: 0, laCaNhan: loaiThem ? loaiThem === 'ca-nhan' : !!cfg.loaiMacDinh?.() };
            const tieuDe = document.getElementById('tieu-de-' + idHop);
            if (tieuDe) tieuDe.textContent = dangSua ? `Sửa nhà cung cấp: ${dangSua.ten}` : laNhanBan ? 'Nhân bản nhà cung cấp' : 'Thêm nhà cung cấp';
            veNhom(g.nhomId ?? '');
            truong('id').value = n?.id || 0;
            CAC_O.forEach(t => { truong(t).value = g[t] ?? ''; });
            datXungHo(truong('xungHo'), g.laCaNhan ? '' : g.xungHo);
            datXungHo(truong('xungHoCaNhan'), g.laCaNhan ? g.xungHo : '');
            form.classList.toggle('dt-ncc-dang-sua', !!dangSua);
            truong('soNoToiDa').value = g.soNoToiDa ?? 0; truong('hanNo').value = g.hanNo ?? 0;
            form.querySelector(`input[name=laCaNhan][value="${g.laCaNhan ? 'true' : 'false'}"]`).checked = true;
            form.querySelector('input[type=checkbox][name=ngungTheoDoi]').checked = !!g.ngungTheoDoi;
            apLoai();
            window.EnkaPopup.mo(idHop);
            form.dataset.daThayDoi = tuDuLieuGui || laNhanBan ? 'true' : 'false';
            (dangSua ? truong('ten') : truong('ma')).focus();
        }
        truong('ma').addEventListener('input', () => { const o = truong('ma'), v = o.selectionStart; o.value = o.value.toUpperCase(); o.setSelectionRange(v, v); });
        form.addEventListener('input', e => { form.dataset.daThayDoi = 'true'; if (e.target.value?.trim?.()) e.target.classList.remove('co-loi'); });
        form.addEventListener('change', () => { form.dataset.daThayDoi = 'true'; });
        form.querySelector('[data-dt-them-nhanh="nhom-ncc"]')?.addEventListener('click', () => window.EnkaThemNhanh?.mo({
            loai: 'nhom-ncc', tenDanhMuc: 'nhóm nhà cung cấp', tienTo: 'NNCC', dsMa: dmNhom.map(x => x.ma),
            khiXong: kq => { dmNhom.push({ id: kq.id, ma: kq.ma, ten: kq.ten, ngung: false }); veNhom(String(kq.id)); form.dataset.daThayDoi = 'true'; }
        }));

        function baoLoi(nd, o) { thongBao(nd, 'loi'); if (o) { o.classList.add('co-loi'); o.focus(); } return false; }
        const laSdt = s => /^\+?[\d\s.\-()]{8,20}$/.test(s);
        const laEmail = s => /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(s);
        function kiemTra() {
            form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
            const id = Number(truong('id').value), cn = caNhan();
            const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim();
            let du = true;
            [['ma', ma], ['ten', ten]].forEach(([t, v]) => { if (!v) { truong(t).classList.add('co-loi'); du = false; } });
            if (!du) return baoLoi(`Vui lòng nhập đủ các ô bắt buộc (*): Mã, ${cn ? 'Họ và tên' : 'Tên'}.`, form.querySelector('.co-loi'));
            if (!/^[A-Z0-9._\-/]{1,30}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và . _ - / (tối đa 30 ký tự).', truong('ma'));
            if (cfg.layDs().some(x => x.ma.toUpperCase() === ma && x.id !== id)) return baoLoi(`Mã nhà cung cấp "${ma}" đã tồn tại.`, truong('ma'));
            const mst = truong('maSoThue').value.trim().replace(/\s/g, '');
            if (mst && cn && !/^\d{12}$/.test(mst)) return baoLoi('Số CCCD gồm 12 chữ số.', truong('maSoThue'));
            const nc = truong('ngayCap').value;
            if (cn && nc && (nc > truong('ngayCap').max || nc < '1900-01-01')) return baoLoi('Ngày cấp CCCD không hợp lệ (không được sau hôm nay).', truong('ngayCap'));
            if (mst && !cn && !/^(\d{10}(-?\d{3})?|\d{12})$/.test(mst)) return baoLoi('MST/CCCD: mã số thuế 10 hoặc 13 chữ số, hoặc CCCD 12 chữ số.', truong('maSoThue'));
            const kiem = [['dienThoai', laSdt, cn ? 'ĐT di động không hợp lệ.' : 'Điện thoại không hợp lệ.'], ['email', laEmail, 'Email không hợp lệ.']];
            if (!cn) kiem.push(['fax', laSdt, 'Fax không hợp lệ.'], ['diDongLienHe', laSdt, 'ĐT di động người liên hệ không hợp lệ.'], ['emailLienHe', laEmail, 'Email người liên hệ không hợp lệ.']);
            for (const [t, ham, nd] of kiem) { const v = truong(t).value.trim(); if (v && !ham(v)) return baoLoi(nd, truong(t)); }
            if (Number(truong('soNoToiDa').value) < 0) return baoLoi('Số nợ tối đa không được âm.', truong('soNoToiDa'));
            const hn = Number(truong('hanNo').value);
            if (!Number.isInteger(hn) || hn < 0 || hn > 3650) return baoLoi('Hạn nợ từ 0 đến 3650 ngày.', truong('hanNo'));
            const stk = truong('soTaiKhoan').value.trim();
            if (stk && !/^[0-9A-Za-z\-. ]{4,30}$/.test(stk)) return baoLoi('Số tài khoản không hợp lệ.', truong('soTaiKhoan'));
            return true;
        }
        const cauXacNhan = vaThem => {
            const ma = truong('ma').value.trim().toUpperCase(), ten = truong('ten').value.trim();
            return (Number(truong('id').value) ? `Lưu thay đổi nhà cung cấp ${ma} - ${ten}` : `Thêm nhà cung cấp (${caNhan() ? 'cá nhân' : 'tổ chức'}) ${ma} - ${ten}`)
                + `${vaThem ? ' rồi mở popup để thêm tiếp' : ''}?`;
        };

        async function guiAjax(submitter) {
            const fd = new FormData(form);
            fd.set('luuVaThem', submitter?.value === 'true' ? 'true' : 'false');
            const ph = await fetch(form.action, { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) { thongBao(kq.thongBao || 'Không lưu được nhà cung cấp.', 'loi'); return; }
            form.dataset.daThayDoi = 'false';
            thongBao(kq.thongBao, 'thanh-cong');
            cfg.khiLuu?.(kq);
            if (submitter?.value === 'true') mo(null, false, false, caNhan() ? 'ca-nhan' : 'to-chuc');
            else window.EnkaPopup.dong(idHop);
        }

        form.addEventListener('submit', e => {
            if (!truong('soNoToiDa').value) truong('soNoToiDa').value = 0;
            if (!truong('hanNo').value) truong('hanNo').value = 0;
            if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); delete form.dataset.daXacNhan; return; }
            const vaThem = e.submitter?.value === 'true';
            if (cfg.ajax) {
                // AJAX: tự hỏi xác nhận (trừ khi đã bấm "Có" ở hộp Dữ liệu đã thay đổi) rồi gửi, không chuyển trang.
                e.preventDefault();
                const daXacNhan = form.dataset.daXacNhan === '1';
                delete form.dataset.daXacNhan;
                if (daXacNhan) guiAjax(e.submitter);
                else window.moXacNhanNghiepVu(cauXacNhan(vaThem), () => guiAjax(e.submitter));
                return;
            }
            if (form.dataset.daXacNhan === '1') return;
            form.dataset.confirm = cauXacNhan(vaThem);
        });
        return { mo };
    }

    window.EnkaPopupNcc = { gan };
})();
