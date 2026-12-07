/* ===========================================================================
   ENKANOMIYA - CHỨC NĂNG NHÂN VIÊN › THU NGÂN
   - Tab "Hình thức thanh toán" / "Thiết lập thu tiền" (giữ tab trên địa chỉ trang).
   - Lưới thẻ & tài khoản: chọn dòng để bật Sửa / Ngừng dùng / Xóa, nháy đúp để sửa, lọc theo cột, phân trang, Nạp.
   - Popup Thêm/Sửa: loại QR/Chuyển khoản bắt buộc Ngân hàng + Số tài khoản, có ảnh mã QR (xem trước, xóa).
   - Mọi thao tác lưu / ngừng dùng / xóa đều qua popup xác nhận; máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';

    // ===================== TAB =====================
    const cacTab = [...document.querySelectorAll('[data-tnh-tab]')];
    function moTab(ten) {
        cacTab.forEach(b => b.setAttribute('aria-selected', b.dataset.tnhTab === ten ? 'true' : 'false'));
        document.querySelectorAll('[data-tnh-noi-dung]').forEach(x => { x.hidden = x.dataset.tnhNoiDung !== ten; });
        const u = new URL(location.href);
        if (ten === 'thiet-lap' || ten === 'ca') u.searchParams.set('tab', ten); else u.searchParams.delete('tab');
        history.replaceState(null, '', u);
    }
    cacTab.forEach(b => b.addEventListener('click', () => moTab(b.dataset.tnhTab)));

    // ===================== CA LÀM VIỆC =====================
    // Thêm / xóa dòng ca, đánh lại số thứ tự; kiểm tra nhanh trước khi gửi (máy chủ kiểm tra lại toàn bộ).
    const formCa = document.getElementById('form-ca-lam-viec');
    const thanCa = formCa?.querySelector('[data-ca-than]');
    const mauCa = document.querySelector('[data-ca-mau]');
    const loiCa = formCa?.querySelector('[data-ca-loi]');
    const SO_CA_TOI_DA = 10;
    function danhSoCa() { thanCa.querySelectorAll('[data-ca-stt]').forEach((o, i) => { o.textContent = i + 1; }); }
    function baoLoiCa(noiDung, o) {
        loiCa.textContent = noiDung; loiCa.hidden = !noiDung;
        if (o) { o.classList.add('co-loi'); o.focus(); }
    }
    if (formCa && thanCa && mauCa) {
        formCa.querySelector('[data-ca-them]').addEventListener('click', () => {
            if (thanCa.rows.length >= SO_CA_TOI_DA) { baoLoiCa(`Tối đa ${SO_CA_TOI_DA} ca làm việc.`); return; }
            thanCa.append(mauCa.content.cloneNode(true));
            danhSoCa();
            thanCa.lastElementChild.querySelector('input[name=ten]').focus();
            formCa.dispatchEvent(new Event('input', { bubbles: true }));
        });
        thanCa.addEventListener('click', e => {
            const nut = e.target.closest('[data-ca-xoa]');
            if (!nut) return;
            if (thanCa.rows.length <= 1) { baoLoiCa('Phải có ít nhất một ca.'); return; }
            nut.closest('tr').remove();
            danhSoCa();
            formCa.dispatchEvent(new Event('input', { bubbles: true }));
        });
        formCa.addEventListener('input', e => { e.target.classList?.remove('co-loi'); baoLoiCa(''); });
        formCa.addEventListener('reset', () => setTimeout(() => location.reload(), 0));
        formCa.addEventListener('submit', e => {
            if (formCa.dataset.daXacNhan === '1') return;
            formCa.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
            const cacTen = [];
            for (const dong of thanCa.rows) {
                const ten = dong.querySelector('input[name=ten]'), tu = dong.querySelector('input[name=tu]'), den = dong.querySelector('input[name=den]');
                const t = ten.value.trim();
                if (!t) { e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa('Hãy nhập tên ca.', ten); return; }
                if (cacTen.includes(t.toLowerCase())) { e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa(`Tên ca "${t}" bị trùng.`, ten); return; }
                cacTen.push(t.toLowerCase());
                if (!tu.value) { e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa('Hãy nhập giờ bắt đầu.', tu); return; }
                if (!den.value) { e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa('Hãy nhập giờ kết thúc.', den); return; }
                if (tu.value === den.value) { e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa('Giờ bắt đầu và kết thúc phải khác nhau.', den); return; }
            }
            if (![...thanCa.querySelectorAll('select[name=dangDung]')].some(x => x.value === 'true')) {
                e.preventDefault(); e.stopImmediatePropagation(); baoLoiCa('Phải có ít nhất một ca đang dùng.');
            }
        }, true);
    }

    // Thiết lập thu tiền: kiểm tra mệnh giá trước khi gửi (máy chủ kiểm tra lại).
    const formTl = document.getElementById('form-thiet-lap-thu-ngan');
    formTl?.addEventListener('submit', e => {
        if (formTl.dataset.daXacNhan === '1') return;
        const o = formTl.querySelector('[data-tl-menh-gia]');
        const ds = o.value.split(/[,; ]+/).filter(Boolean);
        const loi = !ds.length || ds.some(x => !/^\d+$/.test(x) || Number(x) < 1 || Number(x) > 100000);
        o.classList.toggle('co-loi', loi);
        const loiSo = [...formTl.querySelectorAll('input[type=number]')].find(x => !x.checkValidity());
        if (loi || loiSo) {
            e.preventDefault(); e.stopImmediatePropagation();
            window.EnkaUtil?.thongBao(loi ? 'Mệnh giá nhập nhanh là các số nguyên (nghìn đồng) cách nhau dấu phẩy, ví dụ: 500,200,100,50.' : `Giá trị "${loiSo.closest('label')?.querySelector('.tl-nhan')?.textContent.trim() || ''}" không hợp lệ.`, 'loi');
            (loi ? o : loiSo).focus();
        }
    });
    formTl?.addEventListener('input', () => { formTl.dataset.daThayDoi = 'true'; });
    formTl?.addEventListener('reset', () => { delete formTl.dataset.daThayDoi; });

    const bang = document.getElementById('bang-the-ngan-hang');
    if (!bang) return;
    const trang = document.querySelector('section.tnh');
    const form = document.getElementById('form-the-ngan-hang');
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    const tk = window.EnkaTimKiem;
    const dsThe = JSON.parse(document.getElementById('du-lieu-the-ngan-hang')?.textContent || '[]');

    // ===================== LƯỚI DANH SÁCH =====================
    const nutSua = document.querySelector('[data-tnh-sua]');
    const nutXoa = document.querySelector('[data-tnh-xoa]');
    const nutTrangThai = document.querySelector('[data-tnh-doi-trang-thai]');
    const chuTrangThai = document.querySelector('[data-tnh-chu-trang-thai]');
    const dongDuLieu = () => [...bang.tBodies[0].rows].filter(tr => tr.dataset.tnhId);
    const theCuaDong = tr => dsThe.find(n => n.id === Number(tr?.dataset.tnhId));
    let dongChon = null;

    function chonDong(tr) {
        dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr || null;
        tr?.classList.add('enka-dong-duoc-chon');
        nutSua.disabled = nutXoa.disabled = nutTrangThai.disabled = !tr;
        const t = theCuaDong(tr);
        chuTrangThai.textContent = t && !t.dangDung ? 'Dùng lại' : 'Ngừng dùng';
    }

    bang.tBodies[0].addEventListener('click', e => { const tr = e.target.closest('tr[data-tnh-id]'); if (tr) chonDong(tr); });
    bang.tBodies[0].addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-tnh-id]'); if (tr) { chonDong(tr); moPopup(theCuaDong(tr)); } });
    bang.tBodies[0].addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-tnh-id]');
        if (tr && e.key === 'Enter') { chonDong(tr); moPopup(theCuaDong(tr)); }
    });

    // Lọc theo cột (không phân biệt dấu); ô chọn lọc đúng giá trị. Dòng khớp được phân trang ở chân lưới.
    const oLoc = [...document.querySelectorAll('[data-tnh-loc]')];
    let dongKhop = dongDuLieu();
    const phanTrang = window.EnkaPhanTrang.gan(document.querySelector('[data-tnh-phan-trang]'),
        { layDong: () => dongKhop, donVi: 'thẻ/tài khoản', khiNap: () => napLai() });
    function locBang() {
        dongKhop = dongDuLieu().filter(tr => oLoc.every(o => {
            const giaTri = o.value.trim();
            if (!giaTri) return true;
            const o2 = tr.cells[Number(o.dataset.tnhLoc)];
            const chu = (o2?.dataset.locGiaTri ?? o2?.textContent ?? '').trim();
            if (o.tagName === 'SELECT') return chu === giaTri;
            return tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase());
        }));
        dongDuLieu().forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        const trong = document.querySelector('.tnh-khong-ket-qua');
        if (dsThe.length) trong.hidden = dongKhop.length > 0;
        phanTrang.veLaiTuDau();
        if (dongChon?.hidden) chonDong(null);
    }
    phanTrang.ve();
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', locBang));

    document.querySelector('[data-tnh-them]').addEventListener('click', () => moPopup(null));
    nutSua.addEventListener('click', () => dongChon && moPopup(theCuaDong(dongChon)));
    nutTrangThai.addEventListener('click', () => {
        const t = theCuaDong(dongChon);
        if (!t) return;
        const f = document.getElementById('form-trang-thai-the-ngan-hang');
        f.elements.id.value = t.id;
        f.dataset.confirm = t.dangDung
            ? `Ngừng dùng "${t.ten}"? Thu ngân sẽ không chọn được thẻ/tài khoản này khi thu tiền; giao dịch cũ vẫn giữ để đối chiếu.`
            : `Dùng lại "${t.ten}"?`;
        f.requestSubmit();
    });
    nutXoa.addEventListener('click', () => {
        const t = theCuaDong(dongChon);
        if (!t) return;
        if (t.soGiaoDich > 0) {
            thongBao(`Không xóa được "${t.ten}" vì đã có ${t.soGiaoDich} giao dịch. Hãy dùng Ngừng dùng để ẩn khỏi màn hình thu tiền.`, 'loi');
            return;
        }
        const f = document.getElementById('form-xoa-the-ngan-hang');
        f.elements.id.value = t.id;
        f.dataset.confirm = `Xóa thẻ/tài khoản "${t.ten}" (${t.ma})?`;
        f.requestSubmit();
    });
    function napLai() {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        window.location.href = location.pathname + '?vaiTro=ThuNgan';
    }
    document.querySelector('[data-tnh-nap]').addEventListener('click', napLai);
    document.querySelector('[data-tnh-danh-lai]')?.addEventListener('click', () => document.getElementById('form-danh-lai-the-ngan-hang').requestSubmit());

    // ===================== POPUP THÊM / SỬA =====================
    const truong = ten => form.elements[ten];
    const oDangDung = form.querySelector('input[type=checkbox][name=dangDung]');
    let dangSua = null;

    function capNhatTheoLoai() {
        const laQr = truong('loai').value === 'QR/Chuyển khoản';
        form.querySelectorAll('.tnh-bat-buoc-qr').forEach(x => { x.hidden = !laQr; });
        form.querySelectorAll('.tnh-dong-qr').forEach(x => { x.hidden = !laQr; });
    }

    // Ảnh mã QR: xem trước ảnh mới chọn, hoặc ảnh đang lưu; nút Xóa ảnh.
    const oTepQr = form.querySelector('[data-tnh-qr-tep]');
    const khungQr = form.querySelector('[data-tnh-qr-xem]');
    const nutXoaQr = form.querySelector('[data-tnh-qr-xoa]');
    const coXoaQr = form.querySelector('[data-tnh-qr-co-xoa]');
    let urlTam = null;
    function veQr(src) {
        khungQr.innerHTML = src ? `<img src="${src}" alt="Ảnh mã QR" />` : '<span>Chưa có ảnh</span>';
        nutXoaQr.hidden = !src;
    }
    oTepQr.addEventListener('change', () => {
        const f = oTepQr.files[0];
        if (!f) return;
        if (!/^image\/(png|jpeg|webp)$/.test(f.type)) { thongBao('Ảnh mã QR chỉ nhận PNG, JPG hoặc WEBP.', 'loi'); oTepQr.value = ''; return; }
        if (f.size > 3 * 1024 * 1024) { thongBao('Ảnh mã QR phải nhỏ hơn 3 MB.', 'loi'); oTepQr.value = ''; return; }
        if (urlTam) URL.revokeObjectURL(urlTam);
        urlTam = URL.createObjectURL(f);
        coXoaQr.value = 'false';
        veQr(urlTam);
        form.dataset.daThayDoi = 'true';
    });
    nutXoaQr.addEventListener('click', () => {
        oTepQr.value = '';
        coXoaQr.value = 'true';
        veQr(null);
        form.dataset.daThayDoi = 'true';
    });
    truong('loai').addEventListener('change', capNhatTheoLoai);

    function moPopup(t, tuDuLieuGui) {
        form.reset();
        delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = t?.id ? dsThe.find(x => x.id === t.id) || null : null;
        const nguon = t || { ma: trang.dataset.tnhMaGoiY || '', ten: '', loai: 'Thẻ', thuTu: Number(trang.dataset.tnhThuTuGoiY || 1), dangDung: true };
        document.getElementById('tieu-de-hop-the-ngan-hang').textContent = dangSua ? `Sửa thẻ / tài khoản: ${dangSua.ten}` : 'Thêm thẻ / tài khoản ngân hàng';
        truong('id').value = t?.id || 0;
        truong('ma').value = nguon.ma || '';
        truong('ten').value = nguon.ten || '';
        truong('loai').value = nguon.loai || 'Thẻ';
        truong('nganHang').value = nguon.nganHang || '';
        truong('soTaiKhoan').value = nguon.soTaiKhoan || '';
        truong('chuTaiKhoan').value = nguon.chuTaiKhoan || '';
        truong('thuTu').value = nguon.thuTu ?? '';
        truong('ghiChu').value = nguon.ghiChu || '';
        oDangDung.checked = nguon.dangDung !== false;
        oTepQr.value = ''; coXoaQr.value = 'false';
        veQr(dangSua?.anhQr || null);
        capNhatTheoLoai();
        capNhatGoiYThuTu();
        if (tuDuLieuGui) form.dataset.daThayDoi = 'true';
        window.EnkaPopup.mo('hop-the-ngan-hang');
        (dangSua ? truong('ten') : truong('ma')).focus();
    }

    // Thứ tự không trùng: báo ngay dưới ô khi số đã có dòng dùng (máy chủ sẽ dời các dòng đó xuống 1).
    const goiYThuTu = form.querySelector('[data-goi-y-thu-tu]');
    const xemTruocThuTu = () => window.EnkaThuTu?.xemTruoc(dsThe.map(t => ({ id: t.id, ten: t.ten, thuTu: t.thuTu })),
        Number(truong('id').value), Number(truong('thuTu').value), truong('ten').value.trim() || 'Dòng đang nhập') || [];
    function capNhatGoiYThuTu() {
        const doi = truong('thuTu').value === '' ? [] : xemTruocThuTu();
        goiYThuTu.hidden = !doi.length;
        goiYThuTu.textContent = doi.length ? `Số này đã có dòng dùng. Khi lưu sẽ dời: ${window.EnkaThuTu.moTa(doi, 3)}.` : '';
    }
    truong('thuTu').addEventListener('input', capNhatGoiYThuTu);
    truong('ma').addEventListener('input', () => {
        const o = truong('ma'), viTri = o.selectionStart;
        o.value = o.value.toUpperCase();
        o.setSelectionRange(viTri, viTri);
    });
    form.addEventListener('input', () => { form.dataset.daThayDoi = 'true'; });

    function baoLoi(noiDung, phanTu) {
        thongBao(noiDung, 'loi');
        if (phanTu) { phanTu.classList.add('co-loi'); phanTu.focus?.(); }
        return false;
    }

    function kiemTra() {
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const id = Number(truong('id').value);
        const ma = truong('ma').value.trim().toUpperCase();
        const ten = truong('ten').value.trim().replace(/\s+/g, ' ');
        const laQr = truong('loai').value === 'QR/Chuyển khoản';
        const soTk = truong('soTaiKhoan').value.replace(/\s+/g, '');
        const thuTu = truong('thuTu').value.trim();
        if (!ma) return baoLoi('Mã là bắt buộc.', truong('ma'));
        if (!/^[A-Z0-9_-]{1,20}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số, dấu gạch ngang hoặc gạch dưới (tối đa 20 ký tự).', truong('ma'));
        if (dsThe.some(n => n.ma.toUpperCase() === ma && n.id !== id)) return baoLoi(`Mã "${ma}" đã tồn tại. Hãy nhập mã khác.`, truong('ma'));
        if (!ten) return baoLoi('Tên hiển thị là bắt buộc.', truong('ten'));
        if (dsThe.some(n => n.ten.toLowerCase() === ten.toLowerCase() && n.id !== id)) return baoLoi(`Đã có thẻ/tài khoản tên "${ten}". Hãy đặt tên khác.`, truong('ten'));
        if (!/^\d+$/.test(thuTu) || Number(thuTu) > 9999) return baoLoi('Thứ tự hiển thị là số nguyên từ 0 đến 9999.', truong('thuTu'));
        if (laQr && !truong('nganHang').value.trim()) return baoLoi('Tài khoản nhận QR/chuyển khoản cần có Ngân hàng.', truong('nganHang'));
        if (laQr && !soTk) return baoLoi('Tài khoản nhận QR/chuyển khoản cần có Số tài khoản.', truong('soTaiKhoan'));
        if (soTk && !/^[0-9A-Za-z-]{4,30}$/.test(soTk)) return baoLoi('Số tài khoản chỉ gồm chữ số (có thể có chữ cái, dấu -), từ 4 đến 30 ký tự.', truong('soTaiKhoan'));
        return true;
    }

    // Chạy trước bộ xác nhận chung (giao-dien.js): sai thì chặn, đúng thì đặt câu xác nhận.
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') return;
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        const ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        const doi = xemTruocThuTu();
        form.dataset.confirm = (Number(truong('id').value) ? `Lưu thay đổi "${ten}"${them}?` : `Thêm thẻ/tài khoản "${ten}"${them}?`)
            + (window.EnkaThuTu?.cauXacNhan(doi) || '');
    });

    // ===================== MỞ LẠI SAU KHI LƯU =====================
    const moLai = document.getElementById('mo-lai-the-ngan-hang');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-tnh-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) {
        const tr = bang.querySelector(`tr[data-tnh-id="${CSS.escape(chon)}"]`);
        if (tr) { phanTrang.denDong(tr); chonDong(tr); tr.scrollIntoView({ block: 'nearest' }); }
    }
})();
