/* ===========================================================================
   ENKANOMIYA - DANH MỤC › NHÂN VIÊN
   - Lưới: chọn dòng bật Nhân bản / Sửa / Ngừng làm việc / Xóa; nháy đúp để sửa; lọc theo cột; phân trang; Nạp.
   - Popup chia thẻ (Thông tin chung | Liên hệ & địa chỉ | Giấy tờ | Tài khoản & phân quyền); lỗi ở thẻ nào thì mở thẻ đó.
   - Mọi thao tác lưu đều qua popup xác nhận chung; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';
    const bang = document.getElementById('bang-nhan-vien');
    if (!bang) return;
    const trang = document.querySelector('.dmnv');
    const form = document.getElementById('form-nhan-vien');
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    const tk = window.EnkaTimKiem;
    const dsNv = JSON.parse(document.getElementById('du-lieu-nhan-vien')?.textContent || '[]');
    const toi = Number(trang.dataset.dmnvToi || 0);
    const TEN_VAI_TRO = { QuanLy: 'Quản lý', ThuNgan: 'Thu ngân', LeTan: 'Lễ tân', PhucVu: 'Phục vụ', Bep: 'Bếp/Bar', ChayBan: 'Chạy bàn' };

    // ===================== LƯỚI =====================
    const nut = {
        nhanBan: document.querySelector('[data-dmnv-nhan-ban]'), sua: document.querySelector('[data-dmnv-sua]'),
        trangThai: document.querySelector('[data-dmnv-trang-thai]'), xoa: document.querySelector('[data-dmnv-xoa]')
    };
    const chuTrangThai = document.querySelector('[data-dmnv-chu-trang-thai]');
    const dongDuLieu = () => [...bang.tBodies[0].rows].filter(tr => tr.dataset.dmnvId);
    const nvCuaDong = tr => dsNv.find(n => n.id === Number(tr?.dataset.dmnvId));
    let dongChon = null;

    function chonDong(tr) {
        dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr || null;
        tr?.classList.add('enka-dong-duoc-chon');
        Object.values(nut).forEach(b => { b.disabled = !tr; });
        const n = nvCuaDong(tr);
        chuTrangThai.textContent = n && !n.dangLamViec ? 'Làm việc lại' : 'Ngừng làm việc';
    }
    bang.tBodies[0].addEventListener('click', e => { const tr = e.target.closest('tr[data-dmnv-id]'); if (tr) chonDong(tr); });
    bang.tBodies[0].addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-dmnv-id]'); if (tr) { chonDong(tr); moPopup(nvCuaDong(tr)); } });
    bang.tBodies[0].addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-dmnv-id]');
        if (tr && e.key === 'Enter') { chonDong(tr); moPopup(nvCuaDong(tr)); }
    });

    // Lọc theo cột (không phân biệt dấu). Ô vai trò lọc "có chứa" vì một nhân viên có thể nhiều vai trò.
    const oLoc = [...document.querySelectorAll('[data-dmnv-loc]')];
    let dongKhop = dongDuLieu();
    const phanTrang = window.EnkaPhanTrang.gan(document.querySelector('[data-dmnv-phan-trang]'),
        { layDong: () => dongKhop, donVi: 'nhân viên', khiNap: () => napLai() });
    function locBang() {
        dongKhop = dongDuLieu().filter(tr => oLoc.every(o => {
            const giaTri = o.value.trim();
            if (!giaTri) return true;
            const o2 = tr.cells[Number(o.dataset.dmnvLoc)];
            const chu = (o2?.dataset.locGiaTri ?? o2?.textContent ?? '').trim();
            if (o.tagName === 'SELECT') return o.hasAttribute('data-dmnv-loc-chua') ? chu.split(', ').includes(giaTri) : chu === giaTri;
            return tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase());
        }));
        dongDuLieu().forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        const trong = document.querySelector('.dmnv-khong-ket-qua');
        if (dsNv.length) trong.hidden = dongKhop.length > 0;
        phanTrang.veLaiTuDau();
        if (dongChon?.hidden) chonDong(null);
    }
    phanTrang.ve();
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', locBang));

    function napLai() {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        window.location.href = location.pathname;
    }
    document.querySelector('[data-dmnv-nap]').addEventListener('click', napLai);
    document.querySelector('[data-dmnv-them]').addEventListener('click', () => moPopup(null));
    nut.sua.addEventListener('click', () => dongChon && moPopup(nvCuaDong(dongChon)));
    // Nhân bản: chép hồ sơ (vai trò, địa chỉ...), để trống mã mới, tài khoản, mật khẩu và giấy tờ.
    nut.nhanBan.addEventListener('click', () => {
        const n = nvCuaDong(dongChon);
        if (!n) return;
        moPopup({ ...n, id: 0, maNhanVien: trang.dataset.dmnvMaGoiY || '', tenDangNhap: '', soCccd: '', ngayCapCccd: '', noiCapCccd: '', dangLamViec: true }, false, true);
    });
    nut.trangThai.addEventListener('click', () => {
        const n = nvCuaDong(dongChon);
        if (!n) return;
        if (n.id === toi) { thongBao('Không được ngừng tài khoản đang đăng nhập.', 'loi'); return; }
        const f = document.getElementById('form-trang-thai-nhan-vien');
        f.elements.id.value = n.id;
        f.dataset.confirm = n.dangLamViec
            ? `Chuyển ${n.hoTen} (${n.maNhanVien}) sang Ngừng làm việc? Nhân viên sẽ không đăng nhập được và không được chọn trên phiếu mới; dữ liệu cũ vẫn giữ.`
            : `Cho ${n.hoTen} (${n.maNhanVien}) làm việc trở lại?`;
        f.requestSubmit();
    });
    nut.xoa.addEventListener('click', () => {
        const n = nvCuaDong(dongChon);
        if (!n) return;
        if (n.id === toi) { thongBao('Không được xóa tài khoản đang đăng nhập.', 'loi'); return; }
        const f = document.getElementById('form-xoa-nhan-vien');
        f.elements.id.value = n.id;
        f.dataset.confirm = `Xóa nhân viên ${n.hoTen} (${n.maNhanVien})? Nhân viên đã có order, phiếu thu/chi hoặc nhật ký sẽ không xóa được (chỉ ngừng làm việc).`;
        f.requestSubmit();
    });

    // ===================== POPUP =====================
    const truong = ten => form.elements[ten];
    const khungDiaChi = form.querySelector('[data-dia-chi]');
    const cacThe = [...form.querySelectorAll('[data-dmnv-the]')];
    const oDangLam = form.querySelector('input[type=checkbox][name=dangLamViec]');
    let dangSua = null;

    function moThe(ten) {
        cacThe.forEach(b => b.setAttribute('aria-selected', b.dataset.dmnvThe === ten ? 'true' : 'false'));
        form.querySelectorAll('[data-dmnv-pane]').forEach(p => { p.hidden = p.dataset.dmnvPane !== ten; });
    }
    cacThe.forEach(b => b.addEventListener('click', () => moThe(b.dataset.dmnvThe)));

    async function moPopup(n, tuDuLieuGui, laNhanBan) {
        form.reset();
        delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = n?.id ? dsNv.find(x => x.id === n.id) || null : null;
        const nguon = n || { maNhanVien: trang.dataset.dmnvMaGoiY || '', vaiTros: [], dangLamViec: true };
        document.getElementById('tieu-de-hop-nhan-vien').textContent = dangSua ? `Sửa nhân viên: ${dangSua.hoTen}` : laNhanBan ? 'Nhân bản nhân viên' : 'Thêm nhân viên';
        truong('id').value = n?.id || 0;
        truong('maNhanVien').value = nguon.maNhanVien || '';
        truong('hoTen').value = nguon.hoTen || '';
        truong('gioiTinh').value = nguon.gioiTinh || '';
        truong('ngaySinh').value = nguon.ngaySinh || '';
        truong('dienThoai').value = nguon.dienThoai || '';
        truong('email').value = nguon.email || '';
        truong('soCccd').value = nguon.soCccd || '';
        truong('ngayCapCccd').value = nguon.ngayCapCccd || '';
        truong('noiCapCccd').value = nguon.noiCapCccd || '';
        truong('tenDangNhap').value = nguon.tenDangNhap || '';
        truong('matKhau').value = '';
        form.querySelectorAll('input[name=vaiTros]').forEach(o => { o.checked = (nguon.vaiTros || []).includes(o.value); });
        oDangLam.checked = nguon.dangLamViec !== false;
        oDangLam.disabled = !!dangSua && dangSua.id === toi;
        form.querySelector('[data-dmnv-mk-bat-buoc]').hidden = !!dangSua;
        form.querySelector('[data-dmnv-goi-y-mk]').hidden = !dangSua;
        truong('ngaySinh').max = new Date(Date.now() - 15 * 365.25 * 864e5).toISOString().slice(0, 10);
        truong('ngayCapCccd').max = new Date().toISOString().slice(0, 10);
        moThe(nguon.the || 'chung');
        window.EnkaPopup.mo('hop-nhan-vien');
        await window.EnkaDiaChi?.dat(khungDiaChi, { maTinh: nguon.maTinh, maXa: nguon.maXa, tenXa: nguon.tenXa, duongPho: nguon.duongPho });
        if (tuDuLieuGui || laNhanBan) form.dataset.daThayDoi = 'true';
        const oDau = nguon.the ? form.querySelector(`[data-dmnv-pane="${nguon.the}"] input:not([type=hidden]), [data-dmnv-pane="${nguon.the}"] select`) : truong(dangSua ? 'hoTen' : 'maNhanVien');
        oDau?.focus();
    }
    truong('maNhanVien').addEventListener('input', () => {
        const o = truong('maNhanVien'), viTri = o.selectionStart;
        o.value = o.value.toUpperCase();
        o.setSelectionRange(viTri, viTri);
    });
    truong('soCccd').addEventListener('input', () => { truong('soCccd').value = truong('soCccd').value.replace(/\D/g, ''); });
    form.addEventListener('input', () => { form.dataset.daThayDoi = 'true'; });

    function baoLoi(noiDung, phanTu) {
        thongBao(noiDung, 'loi');
        if (phanTu) {
            const pane = phanTu.closest('[data-dmnv-pane]');
            if (pane) moThe(pane.dataset.dmnvPane);
            phanTu.classList.add('co-loi'); phanTu.focus?.();
        }
        return false;
    }
    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('maNhanVien').value.trim().toUpperCase();
        const tkDn = truong('tenDangNhap').value.trim();
        const mk = truong('matKhau').value;
        const cccd = truong('soCccd').value.trim();
        const email = truong('email').value.trim();
        const dt = truong('dienThoai').value.trim();
        if (!ma) return baoLoi('Mã nhân viên là bắt buộc.', truong('maNhanVien'));
        if (!/^[A-Z0-9._-]{1,20}$/.test(ma)) return baoLoi('Mã nhân viên chỉ gồm chữ không dấu, chữ số và dấu . _ - (tối đa 20 ký tự).', truong('maNhanVien'));
        if (dsNv.some(n => (n.maNhanVien || '').toUpperCase() === ma && n.id !== id)) return baoLoi(`Mã nhân viên "${ma}" đã tồn tại.`, truong('maNhanVien'));
        if (!truong('hoTen').value.trim()) return baoLoi('Họ và tên là bắt buộc.', truong('hoTen'));
        if (truong('ngaySinh').value && truong('ngaySinh').value > truong('ngaySinh').max) return baoLoi('Ngày sinh không hợp lệ: nhân viên phải từ đủ 15 tuổi.', truong('ngaySinh'));
        if (dt && !/^\+?[0-9 .-]{9,20}$/.test(dt)) return baoLoi('Số điện thoại không hợp lệ.', truong('dienThoai'));
        if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return baoLoi('Email không hợp lệ.', truong('email'));
        // Email nhận mã khi quên mật khẩu nên không được trùng: báo ngay ai đang dùng, trước khi gửi lên máy chủ
        // (nếu để máy chủ chặn thì cả lần lưu bị hủy – kể cả mật khẩu mới – dễ tưởng là đã lưu).
        const trungEmail = email && dsNv.find(n => n.id !== id && (n.email || '').trim().toLowerCase() === email.toLowerCase());
        if (trungEmail) return baoLoi(`Email ${email} đang dùng cho ${trungEmail.maNhanVien} - ${trungEmail.hoTen}. Mỗi nhân viên một email riêng (dùng nhận mã khi quên mật khẩu). Chưa lưu gì${mk ? ', kể cả mật khẩu mới' : ''}.`, truong('email'));
        const loiDc = window.EnkaDiaChi?.kiemTra(khungDiaChi, false);
        if (loiDc) return baoLoi(loiDc, khungDiaChi.querySelector('.co-loi') || khungDiaChi.querySelector('[data-dc-xa-chu]'));
        if (cccd && !/^(\d{9}|\d{12})$/.test(cccd)) return baoLoi('Số CCCD gồm 12 chữ số (CMND cũ 9 chữ số).', truong('soCccd'));
        if (truong('ngayCapCccd').value && truong('ngaySinh').value && truong('ngayCapCccd').value <= truong('ngaySinh').value)
            return baoLoi('Ngày cấp phải sau ngày sinh.', truong('ngayCapCccd'));
        if (!tkDn) return baoLoi('Tên đăng nhập là bắt buộc.', truong('tenDangNhap'));
        if (!/^[A-Za-z0-9._@-]{3,60}$/.test(tkDn)) return baoLoi('Tên đăng nhập gồm 3–60 ký tự: chữ không dấu, chữ số và . _ @ -.', truong('tenDangNhap'));
        if (dsNv.some(n => n.tenDangNhap.toLowerCase() === tkDn.toLowerCase() && n.id !== id)) return baoLoi(`Tên đăng nhập "${tkDn}" đã được sử dụng.`, truong('tenDangNhap'));
        if (!id && mk.length < 10) return baoLoi('Mật khẩu tối thiểu 10 ký tự.', truong('matKhau'));
        if (id && mk && mk.length < 10) return baoLoi('Mật khẩu mới tối thiểu 10 ký tự (để trống nếu giữ mật khẩu cũ).', truong('matKhau'));
        const vaiTro = [...form.querySelectorAll('input[name=vaiTros]:checked')].map(o => o.value);
        if (!vaiTro.length) return baoLoi('Chọn ít nhất một vai trò.', form.querySelector('input[name=vaiTros]'));
        if (id === toi && !vaiTro.includes('QuanLy')) return baoLoi('Không được bỏ quyền Quản lý của tài khoản đang đăng nhập.', form.querySelector('input[value=QuanLy]'));
        return true;
    }
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') { oDangLam.disabled = false; return; }
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        const ten = truong('hoTen').value.trim(), ma = truong('maNhanVien').value.trim().toUpperCase();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        const vaiTro = [...form.querySelectorAll('input[name=vaiTros]:checked')].map(o => TEN_VAI_TRO[o.value]).join(', ');
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi nhân viên ${ma} - ${ten}` : `Thêm nhân viên ${ma} - ${ten}`)
            + ` (vai trò: ${vaiTro})${truong('matKhau').value && Number(truong('id').value) ? ', đặt lại mật khẩu' : ''}${them}?`;
    });

    const moLai = document.getElementById('mo-lai-nhan-vien');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-dmnv-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) {
        const tr = bang.querySelector(`tr[data-dmnv-id="${CSS.escape(chon)}"]`);
        if (tr) { phanTrang.denDong(tr); chonDong(tr); tr.scrollIntoView({ block: 'nearest' }); }
    }
})();
