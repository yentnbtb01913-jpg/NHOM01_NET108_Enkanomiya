/* ===========================================================================
   ENKANOMIYA - THU NGÂN › TÍNH TIỀN (bố cục CUKCUK)
   - Trái: Thẻ thành viên (tìm mã KH / số điện thoại, chọn tên, thêm nhanh), Chương trình khuyến mại (tick 1 CTKM).
   - Giữa: danh sách món, nút quà để giảm tiền / giảm % / mời món; dòng giảm hiện in nghiêng dưới món.
   - Tổng: Thành tiền, Giảm giá, Phí dịch vụ, Thuế GTGT, Trừ cọc, Tổng thanh toán, Còn phải thu (xem trước tại trình duyệt;
     máy chủ tính lại theo cùng công thức khi Lưu tạm HĐ / Thu tiền).
   - Popup Thu tiền: nhiều hình thức trong một lần thu, mệnh giá, gợi ý tiền mặt, ảnh QR, F8 / F9 / Esc.
   ======================================================================== */
(() => {
    'use strict';

    const goc = document.querySelector('[data-tt]');
    if (!goc) return;
    const dl = JSON.parse(document.getElementById('du-lieu-tinh-tien').textContent);
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = n => vn.format(Math.round(Number(n) || 0));
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    // Số tiền hiển thị kiểu vi-VN (1.234.567): chỉ giữ chữ số. Phần trăm cho phép số thập phân (7,5 hoặc 7.5).
    const docSo = s => Number(String(s ?? '').replace(/\D/g, '')) || 0;
    const docThapPhan = s => Number(String(s ?? '').replace(',', '.').replace(/[^\d.]/g, '')) || 0;
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const xacNhan = (n, f) => window.moXacNhanNghiepVu(n, f);
    const ch = dl.cauHinh;
    const khoaSua = dl.daThanhToan || dl.khoaSua;

    // ===================== TRẠNG THÁI =====================
    const st = {
        khachHangId: dl.hd.khachHangId ?? null,
        khuyenMaiId: dl.hd.khuyenMaiId ?? null,
        tienGiamTay: Number(dl.hd.tienGiamTay) || 0,
        coPhiDichVu: !!dl.hd.coPhiDichVu,
        layHoaDonGtgt: !!dl.hd.layHoaDonGtgt,
        dong: dl.dong.map(d => ({ ...d, donGia: Number(d.donGia), giaTri: Number(d.giaTri) }))
    };
    let thayDoi = false;
    const danhDau = () => { thayDoi = true; ve(); };

    function tienGiamDong(d) {
        const tt = d.donGia * d.soLuong;
        if (d.kieuGiam === 'Tiền') return Math.min(tt, Math.max(0, d.giaTri));
        if (d.kieuGiam === '%') return Math.min(tt, Math.round(tt * Math.min(100, Math.max(0, d.giaTri)) / 100));
        if (d.kieuGiam === 'Mời') return Math.min(tt, d.donGia * Math.max(0, Math.min(d.soLuong, Math.floor(d.giaTri))));
        return 0;
    }
    // Cùng công thức với TinhTienUtil.Tinh ở máy chủ.
    function tinh() {
        const tienHang = st.dong.reduce((s, d) => s + d.donGia * d.soLuong, 0);
        const giamMon = st.dong.reduce((s, d) => s + tienGiamDong(d), 0);
        const sauGiamMon = Math.max(0, tienHang - giamMon);
        const km = dl.khuyenMai.find(k => k.id === st.khuyenMaiId);
        let giamHd = Math.round(sauGiamMon * (km ? Number(km.tyLe) : 0) / 100) + Math.max(0, st.tienGiamTay);
        giamHd = Math.min(giamHd, sauGiamMon);
        const conLai = sauGiamMon - giamHd;
        const phi = st.coPhiDichVu ? Math.round(conLai * Number(ch.phiDichVu) / 100) : 0;
        const thue = st.layHoaDonGtgt ? Math.round((conLai + phi) * Number(ch.thueGtgt) / 100) : 0;
        const coc = Number(dl.hd.tienCoc) || 0;
        const tong = conLai + phi + thue;
        const phaiThu = Math.max(0, tong - coc);
        return { tienHang, giamMon, giamHd, km, phi, thue, coc, tong, phaiThu, sauGiamMon, conPhaiThu: Math.max(0, phaiThu - (Number(dl.hd.daThu) || 0)) };
    }

    // ===================== DANH SÁCH MÓN =====================
    const than = $('[data-tt-than]');
    function moTaGiam(d) {
        const ly = d.lyDo ? ` (${maHoa(d.lyDo)})` : '';
        if (d.kieuGiam === 'Tiền') return `Giảm giá ${tien(d.giaTri)}đ${ly}`;
        if (d.kieuGiam === '%') return `Giảm ${Number(d.giaTri)}%${ly}`;
        if (d.kieuGiam === 'Mời') return `Món mời${ly}`;
        return '';
    }
    function veMon() {
        than.innerHTML = st.dong.map(d => {
            let html = `<tr class="tt-dong-mon" data-id="${d.id}"><td>${maHoa(d.ten)}${d.ghiChu ? `<small>${maHoa(d.ghiChu)}</small>` : ''}</td>
                <td class="cot-sl"><span class="tt-sl">${d.soLuong}</span></td><td class="cot-tien">${tien(d.donGia)}</td>
                <td class="cot-tien">${tien(d.donGia * d.soLuong)}</td>
                <td class="cot-nut">${dl.thietLap?.choKm === false ? '' : `<button type="button" class="tt-nut-qua" data-tt-qua="${d.id}" aria-label="Khuyến mại món ${maHoa(d.ten)}" title="Khuyến mại món" ${khoaSua ? 'disabled' : ''}><svg class="bt" aria-hidden="true"><use href="/util/bieu-tuong/bieu-tuong.svg?v=8#gift"></use></svg></button>`}</td></tr>`;
            if (d.kieuGiam) {
                const laMoi = d.kieuGiam === 'Mời';
                html += `<tr class="tt-dong-giam"><td>${moTaGiam(d)}</td><td class="cot-sl">${laMoi ? Math.floor(d.giaTri) : ''}</td>
                    <td class="cot-tien">${laMoi ? tien(d.donGia) : ''}</td><td class="cot-tien">(${tien(tienGiamDong(d))})</td>
                    <td class="cot-nut"><button type="button" class="tt-nut-x" data-tt-bo-giam="${d.id}" aria-label="Bỏ khuyến mại" ${khoaSua ? 'disabled' : ''}><svg class="bt" aria-hidden="true"><use href="/util/bieu-tuong/bieu-tuong.svg?v=8#x"></use></svg></button></td></tr>`;
            }
            return html;
        }).join('') || '<tr><td colspan="5" class="tt-trong">Order chưa có món tính tiền.</td></tr>';
    }

    // ===================== KHỐI TỔNG =====================
    function veTong() {
        const k = tinh();
        $('[data-tt-tien-hang]').textContent = tien(k.tienHang - k.giamMon);
        const coGiam = k.giamHd > 0;
        $('[data-tt-dong-giam]').hidden = !coGiam;
        $('[data-tt-nhan-giam]').textContent = k.km ? `Giảm giá ${Number(k.km.tyLe)}%` + (st.tienGiamTay > 0 ? ' + giảm khác' : '') : 'Giảm giá khác';
        $('[data-tt-giam-hd]').textContent = tien(k.giamHd);
        $('[data-tt-dong-phi]').hidden = !st.coPhiDichVu;
        $('[data-tt-phi]').textContent = tien(k.phi);
        $('[data-tt-dong-thue]').hidden = !st.layHoaDonGtgt;
        $('[data-tt-thue]').textContent = tien(k.thue);
        $('[data-tt-dong-coc]').hidden = !k.coc;
        $('[data-tt-coc]').textContent = '-' + tien(k.coc);
        $('[data-tt-tong-tt]').textContent = tien(k.tong);
        const daThu = Number(dl.hd.daThu) || 0;
        $('[data-tt-dong-da-thu]').hidden = !daThu;
        $('[data-tt-da-thu]').textContent = tien(daThu);
        $('[data-tt-con-phai-thu]').textContent = tien(k.conPhaiThu);
        $('[data-tt-ten-km]').innerHTML = k.km ? `<svg class="bt" aria-hidden="true"><use href="/util/bieu-tuong/bieu-tuong.svg?v=8#receipt"></use></svg> ${maHoa(k.km.ten.toUpperCase())}` : '';
        $$('[data-tt-pt-phi],[data-tt-pt-phi-2]').forEach(x => { x.textContent = `${Number(ch.phiDichVu)}%`; });
        $('[data-tt-gtgt]').checked = st.layHoaDonGtgt;
        $('[data-tt-phi-dv]').checked = st.coPhiDichVu;
        // Chi tiết cách tính.
        const dong = [['Tiền hàng', tien(k.tienHang)], ['Khuyến mại theo món', '-' + tien(k.giamMon)],
            [k.km ? `Chương trình KM: ${maHoa(k.km.ten)} (${Number(k.km.tyLe)}%)` : 'Chương trình KM', '-' + tien(k.giamHd - Math.min(st.tienGiamTay, k.giamHd))],
            ['Khuyến mại khác (giảm tay)', '-' + tien(Math.min(st.tienGiamTay, k.giamHd))],
            [`Phí dịch vụ ${Number(ch.phiDichVu)}%`, tien(k.phi)], [`Thuế GTGT ${Number(ch.thueGtgt)}%`, tien(k.thue)],
            ['Tổng thanh toán', tien(k.tong)], ['Trừ tiền cọc', '-' + tien(k.coc)], ['Đã thu', tien(daThu)], ['Còn phải thu', tien(k.conPhaiThu)]];
        $('[data-tt-chi-tiet]').innerHTML = dong.map(([a, b], i) => `<div class="${i === dong.length - 1 || i === 6 ? 'dam' : ''}"><dt>${a}</dt><dd>${b}</dd></div>`).join('');
        return k;
    }

    // ===================== KHÁCH HÀNG =====================
    const oKhach = $('[data-tt-khach]');
    const oTimKhach = $('[data-tt-tim-khach]');
    function veKhach() {
        oKhach.innerHTML = '<option value="">Khách lẻ</option>' + dl.khach.map(k => `<option value="${k.id}">${maHoa(k.ten)}${k.dienThoai ? ' - ' + maHoa(k.dienThoai) : ''}</option>`).join('');
        oKhach.value = st.khachHangId ?? '';
        const k = dl.khach.find(x => x.id === st.khachHangId);
        oTimKhach.value = k ? k.ma : '';
        $('[data-tt-thong-tin-khach]').innerHTML = k ? `${maHoa(k.ma)}${k.dienThoai ? ' · ' + maHoa(k.dienThoai) : ''}${k.vip ? ' · <b>VIP</b>' : ''}` : '';
    }
    oKhach.addEventListener('change', () => { st.khachHangId = oKhach.value ? Number(oKhach.value) : null; veKhach(); danhDau(); });
    function timKhach() {
        const q = oTimKhach.value.trim().toUpperCase().replace(/\s+/g, '');
        if (!q) return;
        const k = dl.khach.find(x => x.ma.toUpperCase() === q || x.dienThoai.replace(/\s+/g, '') === q || String(x.id) === q.replace(/^KH0*/, ''));
        if (!k) { thongBao(`Không tìm thấy khách hàng "${oTimKhach.value.trim()}". Bấm + để thêm mới.`, 'canh-bao'); return; }
        st.khachHangId = k.id; veKhach(); danhDau();
    }
    $('[data-tt-nut-tim-khach]').addEventListener('click', timKhach);
    oTimKhach.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); timKhach(); } });

    const formKhach = $('[data-ttkh-form]');
    formKhach.addEventListener('submit', e => {
        e.preventDefault();
        const ten = formKhach.elements.ten.value.trim();
        if (!ten) { thongBao('Tên khách hàng là bắt buộc.', 'loi'); formKhach.elements.ten.focus(); return; }
        xacNhan(`Thêm khách hàng "${ten}"?`, async () => {
            const fd = new FormData(formKhach);
            fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
            const ph = await fetch('/ThuNgan/ThemKhachNhanh', { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) { thongBao(kq.thongBao || 'Không thêm được khách hàng.', 'loi'); return; }
            dl.khach.push({ id: kq.id, ten: kq.ten, dienThoai: kq.dienThoai, ma: kq.ma, vip: false });
            st.khachHangId = kq.id; veKhach(); danhDau();
            formKhach.reset(); delete formKhach.dataset.daThayDoi;
            window.EnkaPopup.dong('hop-tt-khach');
            thongBao(kq.thongBao, 'thanh-cong');
        });
    });

    // ===================== CHƯƠNG TRÌNH KHUYẾN MẠI =====================
    const dsKm = $('[data-tt-ds-km]');
    function veKm() {
        const q = $('[data-tt-tim-km]').value.trim();
        const tk = window.EnkaTimKiem;
        const ds = dl.khuyenMai.filter(k => !q || (tk ? tk.khopTuKhoa(k.ten, q) : k.ten.toLowerCase().includes(q.toLowerCase())));
        dsKm.innerHTML = ds.map(k => `<li class="${k.id === st.khuyenMaiId ? 'dang-chon' : ''}"><label><input type="checkbox" data-tt-km="${k.id}" ${k.id === st.khuyenMaiId ? 'checked' : ''} ${khoaSua ? 'disabled' : ''} />
            <span>${maHoa(k.ten)}</span></label><span class="enka-goi-y tt-i" tabindex="0" data-goi-y="Giảm ${Number(k.tyLe)}% trên tiền hàng sau khuyến mại món.">i</span></li>`).join('')
            || '<li class="tt-trong">Không có chương trình khuyến mại đang áp dụng.</li>';
    }
    dsKm.addEventListener('change', e => {
        const o = e.target.closest('[data-tt-km]');
        if (!o) return;
        st.khuyenMaiId = o.checked ? Number(o.dataset.ttKm) : null; // chỉ áp dụng một chương trình cho hóa đơn
        veKm(); danhDau();
    });
    $('[data-tt-tim-km]').addEventListener('input', veKm);
    $('[data-tt-bo-giam-hd]').addEventListener('click', () => {
        if (khoaSua) return;
        st.khuyenMaiId = null; st.tienGiamTay = 0; veKm(); danhDau();
    });

    // Khuyến mại khác: giảm tay cho cả hóa đơn.
    const oGiamHd = $('[data-ttg-gia-tri]');
    document.addEventListener('click', e => {
        if (e.target.closest('[data-mo-popup="hop-tt-giam-hd"]')) {
            oGiamHd.value = st.tienGiamTay ? tien(st.tienGiamTay) : '';
            $('[data-ttg-toi-da]').textContent = `Tối đa ${tien(tinh().sauGiamMon)}đ.`;
            setTimeout(() => oGiamHd.focus(), 50);
        }
    }, true);
    $('[data-ttg-dong-y]').addEventListener('click', () => {
        const v = docSo(oGiamHd.value);
        if (v > tinh().sauGiamMon) { thongBao('Số tiền giảm vượt tiền hàng còn lại.', 'loi'); return; }
        st.tienGiamTay = v; window.EnkaPopup.dong('hop-tt-giam-hd'); danhDau();
    });
    $('[data-ttg-bo]').addEventListener('click', () => { st.tienGiamTay = 0; window.EnkaPopup.dong('hop-tt-giam-hd'); danhDau(); });

    // ===================== KHUYẾN MẠI MÓN (nút quà) =====================
    let monDangSua = null;
    const oGiaTri = $('[data-ttk-gia-tri]'), oLyDo = $('[data-ttk-ly-do]');
    const kieuChon = () => $('input[name="ttk-kieu"]:checked').value;
    function capNhatNhanKm() {
        const kieu = kieuChon();
        $('[data-ttk-nhan-gia-tri]').textContent = kieu === 'Tiền' ? 'Số tiền giảm (đ)' : kieu === '%' ? 'Phần trăm giảm (%)' : `Số lượng mời (tối đa ${monDangSua?.soLuong ?? 0})`;
        const tam = { ...monDangSua, kieuGiam: kieu, giaTri: kieu === '%' ? docThapPhan(oGiaTri.value) : docSo(oGiaTri.value) };
        $('[data-ttk-xem]').textContent = monDangSua ? `Thành tiền ${tien(monDangSua.donGia * monDangSua.soLuong)}đ → giảm ${tien(tienGiamDong(tam))}đ` : '';
    }
    than.addEventListener('click', e => {
        const q = e.target.closest('[data-tt-qua]');
        if (q) {
            monDangSua = st.dong.find(d => d.id === Number(q.dataset.ttQua));
            if (!monDangSua) return;
            $('[data-ttk-mon]').innerHTML = `<b>${maHoa(monDangSua.ten)}</b> · SL ${monDangSua.soLuong} × ${tien(monDangSua.donGia)} = ${tien(monDangSua.donGia * monDangSua.soLuong)}đ`;
            $(`input[name="ttk-kieu"][value="${monDangSua.kieuGiam || 'Tiền'}"]`).checked = true;
            oGiaTri.value = monDangSua.kieuGiam ? (monDangSua.kieuGiam === 'Tiền' ? tien(monDangSua.giaTri) : monDangSua.giaTri) : '';
            oLyDo.value = monDangSua.lyDo || '';
            capNhatNhanKm();
            window.EnkaPopup.mo('hop-tt-km-mon');
            setTimeout(() => oGiaTri.focus(), 50);
            return;
        }
        const b = e.target.closest('[data-tt-bo-giam]');
        if (b) {
            const d = st.dong.find(x => x.id === Number(b.dataset.ttBoGiam));
            if (d) { d.kieuGiam = ''; d.giaTri = 0; d.lyDo = ''; danhDau(); }
        }
    });
    $$('input[name="ttk-kieu"]').forEach(o => o.addEventListener('change', () => { oGiaTri.value = ''; capNhatNhanKm(); oGiaTri.focus(); }));
    oGiaTri.addEventListener('input', capNhatNhanKm);
    $('[data-ttk-goi-y]').addEventListener('click', e => { const b = e.target.closest('button'); if (b) oLyDo.value = b.textContent; });
    $('[data-ttk-dong-y]').addEventListener('click', () => {
        if (!monDangSua) return;
        const kieu = kieuChon(), v = kieu === '%' ? docThapPhan(oGiaTri.value) : docSo(oGiaTri.value), tt = monDangSua.donGia * monDangSua.soLuong;
        if (v <= 0) { thongBao('Hãy nhập giá trị khuyến mại lớn hơn 0.', 'loi'); oGiaTri.focus(); return; }
        if (kieu === 'Tiền' && v > tt) { thongBao(`Số tiền giảm không được vượt thành tiền ${tien(tt)}đ.`, 'loi'); return; }
        if (kieu === '%' && v > 100) { thongBao('Phần trăm giảm tối đa 100%.', 'loi'); return; }
        if (kieu === 'Mời' && (v !== Math.floor(v) || v > monDangSua.soLuong)) { thongBao(`Số lượng mời là số nguyên, tối đa ${monDangSua.soLuong}.`, 'loi'); return; }
        monDangSua.kieuGiam = kieu; monDangSua.giaTri = v; monDangSua.lyDo = oLyDo.value.trim();
        window.EnkaPopup.dong('hop-tt-km-mon'); danhDau();
    });
    $('[data-ttk-bo]').addEventListener('click', () => {
        if (!monDangSua) return;
        monDangSua.kieuGiam = ''; monDangSua.giaTri = 0; monDangSua.lyDo = '';
        window.EnkaPopup.dong('hop-tt-km-mon'); danhDau();
    });

    // ===================== PHÍ DỊCH VỤ / GTGT =====================
    $('[data-tt-gtgt]').addEventListener('change', e => { st.layHoaDonGtgt = e.target.checked; danhDau(); });
    $('[data-tt-phi-dv]').addEventListener('change', e => { st.coPhiDichVu = e.target.checked; danhDau(); });
    if (khoaSua) $$('[data-tt-gtgt],[data-tt-phi-dv],[data-tt-khach],[data-tt-tim-khach]').forEach(x => { x.disabled = true; });

    // ===================== CUỘN DANH SÁCH, ĐỒNG HỒ =====================
    $$('[data-tt-cuon]').forEach(b => b.addEventListener('click', () => $('[data-tt-luoi]').scrollBy({ top: Number(b.dataset.ttCuon) * 160, behavior: 'smooth' })));
    const dongHo = $('[data-tt-dong-ho]');
    const hai = n => String(n).padStart(2, '0');
    const capNhatGio = () => { const d = new Date(); dongHo.textContent = `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()} ${hai(d.getHours())}:${hai(d.getMinutes())}`; };
    capNhatGio(); setInterval(capNhatGio, 15000);

    // ===================== TÁCH HĐ =====================
    const formTach = $('[data-tt-form-tach]');
    formTach.elements.id.value = dl.don.id;
    const oTachMon = $('[data-tt-tach-mon]'), oTachSl = $('[data-tt-tach-sl]');
    oTachMon.innerHTML = st.dong.map(d => `<option value="${d.id}" data-sl="${d.soLuong}">${maHoa(d.ten)} (SL ${d.soLuong})</option>`).join('');
    const capNhatTach = () => { oTachSl.max = oTachMon.selectedOptions[0]?.dataset.sl || 1; };
    oTachMon.addEventListener('change', capNhatTach); capNhatTach();
    formTach.addEventListener('submit', e => {
        if (formTach.dataset.daXacNhan === '1') return;
        const sl = Number(oTachSl.value), max = Number(oTachSl.max);
        if (!(sl >= 1 && sl <= max)) { e.preventDefault(); e.stopImmediatePropagation(); thongBao(`Số lượng tách từ 1 đến ${max}.`, 'loi'); return; }
        formTach.dataset.confirm = `Tách ${sl} "${oTachMon.selectedOptions[0].textContent.replace(/ \(SL \d+\)$/, '')}" sang Order thanh toán riêng?` + (thayDoi ? ' Các thay đổi chưa lưu trên hóa đơn này sẽ bị bỏ.' : '');
        thayDoi = false;
    });

    // ===================== LƯU TẠM HĐ =====================
    function goiLuuTam() {
        return {
            khachHangId: st.khachHangId, khuyenMaiId: st.khuyenMaiId, tienGiamTay: st.tienGiamTay, coPhiDichVu: st.coPhiDichVu,
            layHoaDonGtgt: st.layHoaDonGtgt, dong: st.dong.map(d => ({ id: d.id, kieuGiam: d.kieuGiam || null, giaTri: d.giaTri, lyDo: d.lyDo }))
        };
    }
    async function luuTam(imLang) {
        const fd = new FormData();
        fd.append('duLieu', JSON.stringify(goiLuuTam()));
        fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
        const ph = await fetch(`/ThuNgan/LuuTamHoaDon?id=${dl.don.id}`, { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
        const kq = await ph.json().catch(() => ({}));
        if (!ph.ok) throw new Error(kq.thongBao || 'Không lưu được hóa đơn.');
        thayDoi = false;
        dl.hd.phaiThu = kq.phaiThu; dl.hd.daThu = kq.daThu;
        if (!imLang) thongBao(kq.thongBao, 'thanh-cong');
        return kq;
    }
    const nutLuu = $('[data-tt-luu-tam]');
    nutLuu?.addEventListener('click', () => {
        if (khoaSua) return;
        xacNhan(`Lưu tạm hóa đơn ${dl.don.ma}? Phải thu ${tien(tinh().phaiThu)}đ.`, async () => {
            try { window.EnkaUtil.hienThiDangTai('Đang lưu...'); await luuTam(); }
            catch (loi) { thongBao(loi.message, 'loi'); }
            finally { window.EnkaUtil.anDangTai(); }
        });
    });
    // Rời trang khi còn thay đổi chưa lưu: hỏi trước.
    $$('[data-tt-quay-lai],[data-tt-in-tam-tinh]').forEach(a => a.addEventListener('click', e => {
        if (!thayDoi) return;
        e.preventDefault();
        xacNhan('Hóa đơn có thay đổi chưa lưu. Lưu tạm rồi tiếp tục?', async () => {
            try { await luuTam(true); location.href = a.href; } catch (loi) { thongBao(loi.message, 'loi'); }
        });
    }));
    window.addEventListener('beforeunload', e => { if (thayDoi) { e.preventDefault(); e.returnValue = ''; } });

    // ===================== POPUP THU TIỀN =====================
    const hopThu = document.getElementById('hop-thu-tien');
    const oNhap = $('[data-tht-nhap]', hopThu), oBot = $('[data-tht-bot]', hopThu);
    const thanDong = $('[data-tht-than]', hopThu), vungHt = $('[data-tht-hinh-thuc]', hopThu);
    const vungQr = $('[data-tht-qr]', hopThu);
    let dsThu = [], dongChon = -1, canThuGoc = 0;
    const htTheoKhoa = k => dl.hinhThuc.find(h => h.khoa === k);
    const tongThu = () => dsThu.reduce((s, x) => s + x.soTien, 0);
    const tienKhongMat = () => dsThu.filter(x => x.phuongThuc !== 'Tiền mặt').reduce((s, x) => s + x.soTien, 0);
    const canThu = () => Math.max(0, canThuGoc - docSo(oBot.value));
    const dinhDangNhap = o => { const v = docSo(o.value); o.value = v ? tien(v) : '0'; };

    // Mệnh giá (nghìn đồng) + phím 0 / 000 / ⌫.
    $('[data-tht-ban-phim]', hopThu).innerHTML = ch.menhGia.map(m => `<button type="button" data-tht-menh-gia="${m}">${tien(m)}</button>`).join('')
        + '<button type="button" data-tht-phim="0">0</button><button type="button" data-tht-phim="000">000</button><button type="button" data-tht-phim="xoa" aria-label="Xóa một số">⌫</button>';
    $('[data-tht-ban-phim]', hopThu).addEventListener('click', e => {
        const b = e.target.closest('button');
        if (!b) return;
        let v = docSo(oNhap.value);
        if (b.dataset.thtMenhGia) v += Number(b.dataset.thtMenhGia) * 1000;
        else if (b.dataset.thtPhim === 'xoa') v = Math.floor(v / 10);
        else v = Number(String(v) + b.dataset.thtPhim);
        oNhap.value = tien(Math.min(v, 999999999999));
    });
    $('[data-tht-xoa-nhap]', hopThu).addEventListener('click', () => { oNhap.value = '0'; oNhap.focus(); });
    oNhap.addEventListener('input', () => { const v = docSo(oNhap.value); oNhap.value = v ? tien(v) : ''; });
    oBot.addEventListener('input', () => { const v = docSo(oBot.value); oBot.value = v ? tien(v) : ''; veThu(); });

    function veGoiY() {
        const vung = $('[data-tht-vung-goi-y]', hopThu);
        vung.hidden = !ch.goiY;
        // Gợi ý theo phần tiền mặt còn phải trả (sau thẻ / chuyển khoản đã chọn).
        const c = Math.max(0, canThu() - tienKhongMat()), ds = [c];
        [1000, 5000, 10000, 20000, 50000, 100000, 200000, 500000, 1000000].forEach(b => ds.push(Math.ceil(c / b) * b));
        const goiY = [...new Set(ds.filter(x => x > 0))].sort((a, b) => a - b).slice(0, Math.min(8, Math.max(1, ch.soGoiY)));
        $('[data-tht-goi-y]', hopThu).innerHTML = goiY.map(x => `<button type="button" data-tht-goi-y-so="${x}">${tien(x)}</button>`).join('');
    }
    // Gợi ý tiền mặt: đặt luôn dòng Tiền mặt bằng số khách đưa.
    $('[data-tht-goi-y]', hopThu).addEventListener('click', e => {
        const b = e.target.closest('[data-tht-goi-y-so]');
        if (b) themDong('tien-mat', Number(b.dataset.thtGoiYSo), true);
    });

    function veHinhThuc() {
        const n = Math.max(1, ch.soHinhThuc);
        const nut = h => `<button type="button" class="tht-ht" data-tht-ht="${h.khoa}"><span class="tht-ht-bt ${h.phuongThuc === 'Tiền mặt' ? 'mat' : h.phuongThuc === 'Thẻ' ? 'the' : 'ck'}" aria-hidden="true">
            <svg class="bt"><use href="/util/bieu-tuong/bieu-tuong.svg?v=8#${h.phuongThuc === 'Tiền mặt' ? 'banknote' : h.phuongThuc === 'Thẻ' ? 'credit-card' : 'arrow-left-right'}"></use></svg></span><span>${maHoa(h.phuongThuc === 'Tiền mặt' ? 'TIỀN MẶT' : h.ten)}</span></button>`;
        const chinh = dl.hinhThuc.slice(0, n), khac = dl.hinhThuc.slice(n);
        vungHt.innerHTML = chinh.map(nut).join('') + (khac.length ? `<details class="tht-khac"><summary>Khác</summary><div>${khac.map(nut).join('')}</div></details>` : '');
    }
    vungHt.addEventListener('click', e => {
        const b = e.target.closest('[data-tht-ht]');
        if (!b) return;
        const v = docSo(oNhap.value);
        themDong(b.dataset.thtHt, v > 0 ? v : null, v > 0);
        b.closest('details')?.removeAttribute('open');
    });

    // Thêm / cập nhật một hình thức. soTien = null → lấy phần còn thiếu.
    function themDong(khoa, soTien, laNhap) {
        const ht = htTheoKhoa(khoa);
        if (!ht) return;
        // Dòng Tiền mặt tự điền lúc mở popup được thay khi chọn hình thức khác.
        dsThu = dsThu.filter(x => !(x.tuDong && x.khoa !== khoa));
        const idx = dsThu.findIndex(x => x.khoa === khoa);
        const daCo = dsThu.reduce((s, x, i) => s + (i === idx ? 0 : x.soTien), 0);
        let v = soTien ?? Math.max(0, canThu() - daCo);
        if (v <= 0) { thongBao('Đã đủ số tiền cần thu. Hãy xóa hoặc sửa dòng khác trước.', 'canh-bao'); return; }
        if (ht.phuongThuc !== 'Tiền mặt') {
            const khongMatKhac = dsThu.filter((x, i) => i !== idx && x.phuongThuc !== 'Tiền mặt').reduce((s, x) => s + x.soTien, 0);
            const toiDa = Math.max(0, canThu() - khongMatKhac);
            if (v > toiDa) {
                if (toiDa <= 0) { thongBao('Thẻ / chuyển khoản không được vượt số còn phải thu.', 'loi'); return; }
                v = toiDa;
                thongBao(`Thẻ / chuyển khoản tối đa ${tien(toiDa)}đ (không trả lại tiền thừa).`, 'canh-bao');
            }
        }
        const dong = { khoa, ten: ht.phuongThuc === 'Tiền mặt' ? 'Tiền mặt' : ht.ten, phuongThuc: ht.phuongThuc, theId: ht.theId, soTien: v, tuDong: false };
        if (idx >= 0) dsThu[idx] = dong; else dsThu.push(dong);
        dongChon = dsThu.indexOf(dong);
        if (laNhap) oNhap.value = '0';
        veThu();
        if (ht.phuongThuc === 'QR/chuyển khoản') moQr(ht, v);
        else vungQr.hidden = true;
    }

    function moQr(ht, soTien) {
        vungQr.innerHTML = `<div class="tht-qr-dau"><b>${maHoa(ht.ten)}</b><button type="button" data-tht-dong-qr aria-label="Đóng mã QR">×</button></div>
            ${ht.anhQr ? `<img src="${maHoa(ht.anhQr)}" alt="Mã QR ${maHoa(ht.ten)}" />` : '<p class="tht-qr-trong">Tài khoản chưa có ảnh mã QR. Đọc số tài khoản cho khách chuyển khoản.</p>'}
            <dl>${ht.nganHang ? `<div><dt>Ngân hàng</dt><dd>${maHoa(ht.nganHang)}</dd></div>` : ''}${ht.soTaiKhoan ? `<div><dt>Số tài khoản</dt><dd>${maHoa(ht.soTaiKhoan)}</dd></div>` : ''}
            ${ht.chuTaiKhoan ? `<div><dt>Chủ tài khoản</dt><dd>${maHoa(ht.chuTaiKhoan)}</dd></div>` : ''}<div><dt>Số tiền</dt><dd><b>${tien(soTien)}</b></dd></div>
            <div><dt>Nội dung</dt><dd>${maHoa(dl.don.ma)}</dd></div></dl>`;
        vungQr.hidden = false;
    }
    vungQr.addEventListener('click', e => { if (e.target.closest('[data-tht-dong-qr]')) vungQr.hidden = true; });

    function veThu() {
        const c = canThu(), tong = tongThu(), khongMat = tienKhongMat();
        $('[data-tht-can-thu]', hopThu).textContent = tien(c);
        thanDong.innerHTML = dsThu.map((x, i) => `<tr class="${i === dongChon ? 'dang-chon' : ''}" data-tht-chon="${i}"><td>${maHoa(x.ten)}</td>
            <td class="cot-tien">${tien(x.soTien)}</td><td class="cot-x"><button type="button" data-tht-bo="${i}" aria-label="Xóa ${maHoa(x.ten)}">×</button></td></tr>`).join('')
            || '<tr><td colspan="3" class="tht-trong">Chọn hình thức thanh toán.</td></tr>';
        const traLai = Math.max(0, tong - c);
        $('[data-tht-tra-lai]', hopThu).textContent = tien(traLai);
        $('[data-tht-vung-kiem-tra]', hopThu).hidden = khongMat <= 0;
        $('[data-tht-vung-khong-lay]', hopThu).hidden = traLai <= 0;
        let loi = '';
        if (khongMat > c) loi = `Thẻ / chuyển khoản (${tien(khongMat)}) vượt số còn phải thu.`;
        else if (tong < c) loi = `Còn thiếu ${tien(c - tong)}đ.`;
        else if (dsThu.some(x => x.phuongThuc === 'Tiền mặt') && khongMat >= c) loi = 'Thẻ / chuyển khoản đã đủ, hãy xóa dòng Tiền mặt.';
        $('[data-tht-loi]', hopThu).textContent = loi;
        $('[data-tht-dong]', hopThu).disabled = $('[data-tht-in]', hopThu).disabled = !!loi || !dsThu.length;
        veGoiY();
    }
    thanDong.addEventListener('click', e => {
        const bo = e.target.closest('[data-tht-bo]');
        if (bo) { dsThu.splice(Number(bo.dataset.thtBo), 1); dongChon = -1; vungQr.hidden = true; veThu(); return; }
        const tr = e.target.closest('[data-tht-chon]');
        if (tr) {
            dongChon = Number(tr.dataset.thtChon);
            const x = dsThu[dongChon];
            oNhap.value = tien(x.soTien); oNhap.focus(); oNhap.select();
            veThu();
            const ht = htTheoKhoa(x.khoa);
            if (ht?.phuongThuc === 'QR/chuyển khoản') moQr(ht, x.soTien);
        }
    });

    async function moThuTien() {
        if (dl.daThanhToan) return;
        if (!dl.coCa) { thongBao('Phải mở ca trước khi thu tiền (Thu ngân › Mở / đóng ca).', 'loi'); return; }
        if (!khoaSua && thayDoi) {
            try { window.EnkaUtil.hienThiDangTai('Đang lưu hóa đơn...'); await luuTam(true); }
            catch (loi) { thongBao(loi.message, 'loi'); return; }
            finally { window.EnkaUtil.anDangTai(); }
        }
        canThuGoc = Math.max(0, (Number(dl.hd.phaiThu) || 0) - (Number(dl.hd.daThu) || 0));
        if (canThuGoc <= 0) { thongBao('Hóa đơn không còn số tiền phải thu.', 'canh-bao'); return; }
        dsThu = [{ khoa: 'tien-mat', ten: 'Tiền mặt', phuongThuc: 'Tiền mặt', theId: null, soTien: canThuGoc, tuDong: true }];
        dongChon = 0;
        oNhap.value = '0'; oBot.value = '0';
        $('[data-tht-vung-bot]', hopThu).hidden = !ch.choBot;
        $('[data-tht-khong-lay]', hopThu).checked = false;
        $('[data-tht-kiem-tra]', hopThu).checked = false;
        vungQr.hidden = true;
        veHinhThuc(); veThu();
        window.EnkaPopup.mo('hop-thu-tien');
        setTimeout(() => { oNhap.focus(); oNhap.select(); }, 60);
    }
    $('[data-tt-thu-tien]')?.addEventListener('click', moThuTien);

    function guiThu(inHoaDon) {
        if (dl.thietLap?.batBuocIn) inHoaDon = true; // Thiết lập hệ thống: bắt buộc in hóa đơn khi thu tiền.
        const c = canThu(), tong = tongThu(), khongMat = tienKhongMat();
        if ($('[data-tht-loi]', hopThu).textContent) { thongBao($('[data-tht-loi]', hopThu).textContent, 'loi'); return; }
        if (docSo(oBot.value) > Math.min(Number(ch.botToiDa), canThuGoc)) { thongBao(`Bớt tiền lẻ tối đa ${tien(Math.min(Number(ch.botToiDa), canThuGoc))}đ.`, 'loi'); return; }
        const kiemTra = $('[data-tht-kiem-tra]', hopThu).checked;
        if (khongMat > 0 && ch.batBuocKiemTra && !kiemTra) { thongBao('Hãy tick "Đã kiểm tra giao dịch" sau khi xác nhận tiền thẻ / chuyển khoản đã về.', 'loi'); return; }
        const traLai = Math.max(0, tong - c), khongLay = $('[data-tht-khong-lay]', hopThu).checked;
        const cau = `Thu ${tien(c)}đ cho ${dl.don.ma} (${dsThu.map(x => `${x.ten} ${tien(x.soTien)}`).join(', ')})`
            + (traLai > 0 ? (khongLay ? `, khách không lấy ${tien(traLai)}đ tiền thừa` : `, trả lại khách ${tien(traLai)}đ`) : '') + (inHoaDon ? ' và in hóa đơn?' : '?');
        xacNhan(cau, async () => {
            const fd = new FormData();
            fd.append('duLieu', JSON.stringify({
                dong: dsThu.map(x => ({ phuongThuc: x.phuongThuc, theId: x.theId, soTien: x.soTien })),
                botTienLe: docSo(oBot.value), khachKhongLayTienThua: khongLay, daKiemTra: kiemTra, inHoaDon
            }));
            fd.append('__RequestVerificationToken', window.EnkaUtil.layToken());
            window.EnkaUtil.hienThiDangTai('Đang ghi nhận thu tiền...');
            try {
                const ph = await fetch(`/ThuNgan/ThuTienNhieu?id=${dl.don.id}`, { method: 'POST', body: fd, credentials: 'same-origin', headers: { Accept: 'application/json' } });
                const kq = await ph.json().catch(() => ({}));
                if (!ph.ok) throw new Error(kq.thongBao || 'Không ghi nhận được thu tiền.');
                thayDoi = false;
                location.href = kq.chuyenDen;
            } catch (loi) {
                window.EnkaUtil.anDangTai();
                thongBao(loi.message, 'loi');
            }
        });
    }
    $('[data-tht-dong]', hopThu).addEventListener('click', () => guiThu(false));
    $('[data-tht-in]', hopThu).addEventListener('click', () => guiThu(true));
    oNhap.addEventListener('keydown', e => {
        if (e.key !== 'Enter') return;
        e.preventDefault();
        const v = docSo(oNhap.value);
        if (v > 0) themDong(dongChon >= 0 && dsThu[dongChon] ? dsThu[dongChon].khoa : 'tien-mat', v, true);
        else guiThu(ch.nutMacDinh === 'In & Đóng');
    });

    // ===================== PHÍM TẮT =====================
    document.addEventListener('keydown', e => {
        const moThu = !hopThu.hidden;
        if (moThu && e.key === 'F8') { e.preventDefault(); if (!$('[data-tht-dong]', hopThu).disabled) guiThu(false); }
        else if (moThu && e.key === 'F9') { e.preventDefault(); if (!$('[data-tht-in]', hopThu).disabled) guiThu(true); }
        else if (!moThu && e.key === 'F2') { e.preventDefault(); moThuTien(); }
        else if (!moThu && e.key === 'F3') { e.preventDefault(); oTimKhach.focus(); oTimKhach.select(); }
        else if (!moThu && (e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') { e.preventDefault(); nutLuu?.click(); }
    });

    function ve() { veMon(); veTong(); }
    veKhach(); veKm(); ve();
})();
