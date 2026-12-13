/* ===========================================================================
   ENKANOMIYA - MÀN HÌNH LỄ TÂN
   - Chọn dòng: bật nút Thay đổi / Hủy / In, hiện chi tiết Bàn, Món, Yêu cầu.
   - Popup Đặt chỗ (thêm, thay đổi), Xem thực đơn, Ghi chú nhanh, Hủy đặt chỗ.
   - Xếp bàn bằng popup sơ đồ dùng chung (EnkaSoDo, chế độ "chon-ban").
   Mọi thao tác ghi dữ liệu đều qua popup xác nhận nội bộ (data-confirm).
   ======================================================================== */
(() => {
    'use strict';

    const vn = new Intl.NumberFormat('vi-VN');
    const tien = so => `${vn.format(Number(so) || 0)} đ`;
    const tk = window.EnkaTimKiem;
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);
    // Số phút giữ bàn không ghi cứng: lấy theo quy định Quản lý thiết lập (server trả về).

    function maHoa(giaTri) {
        return String(giaTri ?? '').replace(/[&<>"']/g, k => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[k]));
    }

    // Đọc dữ liệu phiếu đã gắn trên dòng bảng.
    const docDong = hang => JSON.parse(hang.dataset.ltDong || '{}');

    // Gửi một biểu mẫu ẩn sau khi người dùng xác nhận trong popup nội bộ.
    function guiForm(idForm, giaTri, cauXacNhan) {
        const form = document.getElementById(idForm);
        Object.entries(giaTri).forEach(([ten, v]) => { form.elements[ten].value = v ?? ''; });
        form.dataset.confirm = cauXacNhan;
        form.requestSubmit();
    }

    // ===================== CHỌN DÒNG VÀ CHI TIẾT =====================
    const bang = document.querySelector('.lt-bang');
    const chiTiet = ten => document.querySelector(`[data-lt-ct="${ten}"]`);
    let dongDangChon = null;

    function moTaMon(d) {
        if (d.mon?.length) return d.mon.map(m => `${m.ten} × ${m.soLuong}${m.ghiChu ? ` (${m.ghiChu})` : ''}`).join(', ');
        return d.monCu || 'Chưa có món đặt trước.';
    }

    function chonDong(hang) {
        if (!hang) return;
        bang.querySelectorAll('tr.dang-chon').forEach(x => x.classList.remove('dang-chon'));
        hang.classList.add('dang-chon');
        dongDangChon = hang;
        const d = docDong(hang);
        chiTiet('ban').textContent = d.ban ? `${d.ban} · giữ bàn ${d.giuBan}` : 'Chưa xếp bàn.';
        chiTiet('mon').textContent = moTaMon(d) + (d.daGuiBep ? ' · Đã gửi Bếp/Bar' : '');
        chiTiet('yeu-cau').textContent = [d.yeuCau, d.lyDoHuy ? `Lý do hủy: ${d.lyDoHuy}` : '', d.xuLyCoc ? `Tiền cọc: ${d.xuLyCoc}` : '']
            .filter(Boolean).join(' · ') || 'Không có yêu cầu khác.';
        const dong = d.trangThai === 'Đã hủy' || d.trangThai === 'Đã nhận bàn';
        document.querySelectorAll('[data-lt-can-chon]').forEach(nut => {
            nut.disabled = nut.dataset.ltCanChon !== 'in' && dong;
        });
    }

    bang?.addEventListener('click', e => {
        const hang = e.target.closest('tr[data-dat-cho-id]');
        if (!hang) return;
        chonDong(hang);
        const nut = e.target.closest('[data-lt-thao-tac]');
        if (nut && !nut.disabled) xuLyThaoTac(nut.dataset.ltThaoTac, docDong(hang));
    });
    // Nhấp đúp vào dòng để mở Thay đổi nhanh.
    bang?.addEventListener('dblclick', e => {
        const hang = e.target.closest('tr[data-dat-cho-id]');
        if (!hang || e.target.closest('button') || document.querySelector('.lt-chi-xem')) return;
        const d = docDong(hang);
        if (d.trangThai !== 'Đã hủy' && d.trangThai !== 'Đã nhận bàn') moPopupDatCho(d);
    });

    // Tìm nhanh trên bảng khi đang gõ (không dấu, chữ cái đầu); bấm Tìm để lọc ở máy chủ.
    document.querySelector('[data-lt-tim-nhanh]')?.addEventListener('input', e => {
        let dem = 0;
        bang.querySelectorAll('tr[data-dat-cho-id]').forEach(hang => {
            const hien = tk.khopTuKhoa(hang.dataset.tim, e.target.value);
            hang.hidden = !hien;
            if (hien) dem += 1;
        });
        document.querySelector('[data-lt-dem]').textContent = dem;
        bang.querySelector('.lt-khong-ket-qua').hidden = dem > 0;
    });

    // ===================== THAO TÁC TRÊN DÒNG =====================
    function xuLyThaoTac(loai, d) {
        if (loai === 'xep') {
            window.EnkaSoDo.mo({
                cheDo: 'chon-ban', luc: d.gioDen, boQuaDatChoId: d.id, soNguoi: d.soNguoi, banDangChon: d.banId,
                tieuDe: `Xếp bàn cho ${d.khach} · ${d.soNguoi} người · ${d.hienThiGio}`,
                khiDongY: ban => guiForm('lt-form-xep-ban', { id: d.id, banId: ban.id },
                    `Xếp bàn ${ban.soBan} (${ban.soCho} chỗ) cho khách ${d.khach} lúc ${d.hienThiGio}?${d.giuBan ? ` Bàn ${d.giuBan}.` : ''}`)
            });
        } else if (loai === 'mon') {
            moThucDon(d.mon || [], `Đặt món trước · ${d.khach}`, ds => guiForm('lt-form-luu-mon',
                { id: d.id, monJson: JSON.stringify(ds.map(m => ({ monId: m.monId, soLuong: m.soLuong, ghiChu: m.ghiChu }))) },
                ds.length ? `Lưu ${ds.length} món đặt trước cho khách ${d.khach}?` : `Xóa toàn bộ món đặt trước của khách ${d.khach}?`));
        } else if (loai === 'nhan') {
            nhanBan(d);
        } else if (loai === 'gui-bep') {
            guiForm('lt-form-gui-bep', { id: d.id }, `Gửi ${d.mon.length} món đặt trước của khách ${d.khach} vào Bếp/Bar? Sau khi gửi không sửa món được nữa.`);
        } else if (loai === 'huy') {
            moPopupHuy(d);
        }
    }

    // Nhận bàn. Nếu khách đến sau khi bàn đã nhả và bàn cũ không còn trống,
    // mở sơ đồ ở thời điểm hiện tại để Lễ tân chọn bàn khác rồi nhận bàn luôn.
    async function nhanBan(d) {
        const tenBan = d.ban.split(' · ').slice(0, 1).join('') || 'bàn';
        const nhanThuong = () => guiForm('lt-form-nhan-ban', { id: d.id, banMoiId: '' },
            `Xác nhận khách ${d.khach} (${d.soNguoi} người) đã đến và nhận ${tenBan}? Hệ thống sẽ mở Order phục vụ.`);
        if (!d.daNha) { nhanThuong(); return; }
        // Không gửi giờ của trình duyệt: máy chủ tự lấy thời điểm hiện tại.
        let banCu = null;
        try {
            const kq = await (await fetch(`/SoDo/TrangThai?${new URLSearchParams({ boQuaDatChoId: d.id })}`, { credentials: 'same-origin' })).json();
            banCu = kq.ban.find(b => b.id === Number(d.banId));
        } catch { /* Không tải được thì để server kiểm tra lại khi nhận bàn. */ }
        if (!banCu || banCu.trangThai === 'trong') { nhanThuong(); return; }
        thongBao(`Bàn ${banCu.soBan} đã được nhả và hiện không còn trống. Hãy chọn bàn khác cho khách ${d.khach}.`, 'canh-bao');
        window.EnkaSoDo.mo({
            cheDo: 'chon-ban', boQuaDatChoId: d.id, soNguoi: d.soNguoi,
            tieuDe: `Chọn bàn khác để nhận khách ${d.khach} · ${d.soNguoi} người`,
            khiDongY: ban => guiForm('lt-form-nhan-ban', { id: d.id, banMoiId: ban.id },
                `Khách ${d.khach} (${d.soNguoi} người) nhận bàn ${ban.soBan} thay cho ${tenBan}? Hệ thống sẽ mở Order phục vụ.`)
        });
    }

    // Thanh công cụ: Đặt chỗ, Thay đổi, Hủy, In, Xem sơ đồ.
    document.querySelector('[data-lt-dat-cho-moi]')?.addEventListener('click', () => moPopupDatCho(null));
    document.querySelectorAll('[data-lt-can-chon]').forEach(nut => nut.addEventListener('click', () => {
        if (!dongDangChon) return;
        const d = docDong(dongDangChon);
        if (nut.dataset.ltCanChon === 'sua') moPopupDatCho(d);
        if (nut.dataset.ltCanChon === 'huy') moPopupHuy(d);
        // In: mở trang xem trước riêng, không in thẳng.
        if (nut.dataset.ltCanChon === 'in') window.open(`/LeTan/In/${d.id}`, '_blank', 'noopener');
    }));
    // Xem sơ đồ hiện tại; chọn một bàn trống rồi Đồng ý để đặt chỗ ngay cho bàn đó.
    const chiXem = !!document.querySelector('.lt-chi-xem');
    document.querySelector('[data-lt-xem-so-do]')?.addEventListener('click', () => chiXem ? window.EnkaSoDo.mo({ cheDo: 'xem' }) : window.EnkaSoDo.mo({
        cheDo: 'chon-ban', tieuDe: 'Sơ đồ bàn hiện tại · chọn bàn trống để đặt chỗ',
        khiDongY: ban => moPopupDatCho(null, ban)
    }));

    // ===================== POPUP ĐẶT CHỖ =====================
    const formDat = document.getElementById('lt-form-dat-cho');
    const truong = ten => formDat.elements[ten];
    let monForm = [];
    let datDangSua = null;

    function ngayGioForm() {
        const ngay = truong('ngay').value, gio = truong('gio').value;
        return ngay && gio ? `${ngay}T${gio}` : '';
    }

    function hienBanDaChon(nhan) {
        formDat.querySelector('[data-lt-ban-chon]').textContent = nhan || 'Chưa xếp bàn';
        formDat.querySelector('[data-lt-bo-ban]').hidden = !nhan;
    }

    function hienMonForm() {
        const o = formDat.querySelector('[data-lt-mon-tom-tat]');
        if (!monForm.length) {
            o.innerHTML = datDangSua?.monCu ? `<span class="lt-mo">${maHoa(datDangSua.monCu)}</span>` : 'Chưa có món đặt trước.';
            return;
        }
        const tong = monForm.reduce((t, m) => t + m.gia * m.soLuong, 0);
        o.innerHTML = `<ul>${monForm.map(m => `<li><span>${maHoa(m.ten)} × ${m.soLuong}${m.ghiChu ? ` <em>(${maHoa(m.ghiChu)})</em>` : ''}</span><span>${tien(m.gia * m.soLuong)}</span></li>`).join('')}</ul>`
            + `<div class="lt-mon-tong">Tạm tính <strong>${tien(tong)}</strong></div>`;
    }

    // Dòng tóm tắt bàn trống theo đúng giờ khách đến (khung giữ bàn theo quy định của Quản lý).
    let henTomTat = 0;
    function capNhatTomTat() {
        clearTimeout(henTomTat);
        henTomTat = setTimeout(async () => {
            const o = formDat.querySelector('[data-lt-tom-tat-ban]');
            const luc = ngayGioForm();
            if (!luc) { o.textContent = 'Chọn ngày và giờ để xem bàn trống.'; return; }
            const soNguoi = Number(truong('soNguoi').value) || 0;
            const thamSo = new URLSearchParams({ luc, cheDo: 'chon-ban' });
            if (truong('id').value) thamSo.set('boQuaDatChoId', truong('id').value);
            try {
                const kq = await (await fetch(`/SoDo/TrangThai?${thamSo}`, { credentials: 'same-origin' })).json();
                const trong = kq.ban.filter(b => b.trangThai === 'trong');
                const ghe = trong.reduce((t, b) => t + b.soCho, 0);
                const vua = trong.filter(b => b.soCho >= soNguoi).length;
                const [ngay, gio] = luc.split('T');
                const [hh, mm] = gio.split(':').map(Number);
                const phut = hh * 60 + mm;
                const dinhDang = p => `${String(Math.floor(((p % 1440) + 1440) % 1440 / 60)).padStart(2, '0')}:${String(((p % 60) + 60) % 60).padStart(2, '0')}`;
                let canhBao = '';
                const banId = Number(truong('banId').value);
                if (banId) {
                    const ban = kq.ban.find(b => b.id === banId);
                    if (ban && ban.trangThai !== 'trong') canhBao = `<span class="lt-canh-bao">Bàn ${ban.soBan} không còn trống ở giờ này. Hãy chọn bàn khác.</span>`;
                    else if (ban && ban.soCho < soNguoi) canhBao = `<span class="lt-canh-bao vang">Bàn ${ban.soBan} chỉ có ${ban.soCho} chỗ cho ${soNguoi} người.</span>`;
                }
                o.innerHTML = `<strong>Trống ${trong.length}/${kq.ban.length} bàn</strong> – ${ghe} ghế · `
                    + `<span class="${vua ? 'du' : 'thieu'}">Phù hợp ${soNguoi} người: ${vua} bàn</span>`
                    + (kq.quyDinh ? `<span class="lt-khung-giu">Quy định "${maHoa(kq.quyDinh.ten)}": không nhận khách khác từ ${dinhDang(phut - kq.quyDinh.phutDungBan)} · giữ tối đa đến ${dinhDang(phut + kq.quyDinh.phutGiuToiDa)} nếu khách trễ · ngày ${ngay.split('-').reverse().join('/')}</span>` : '')
                    + canhBao;
            } catch {
                o.textContent = 'Không tải được tình trạng bàn.';
            }
        }, 250);
    }

    // Mở popup ở chế độ thêm mới (d = null) hoặc thay đổi (d = dữ liệu dòng).
    function moPopupDatCho(d, banChonSan) {
        formDat.reset();
        delete formDat.dataset.daThayDoi;
        datDangSua = d;
        document.getElementById('lt-tieu-de-dat-cho').textContent = d ? `Thay đổi đặt chỗ · ${d.khach}` : 'Đặt chỗ mới';
        truong('id').value = d?.id ?? '';
        if (d) {
            truong('ngay').value = d.ngay; truong('gio').value = d.gio;
            truong('khach').value = d.khach; truong('sdt').value = d.sdt;
            truong('soNguoi').value = d.soNguoi; truong('yeuCau').value = d.yeuCau || '';
            truong('tienCocYeuCau').value = d.tienCocYeuCau || 0;
            truong('banId').value = d.banId ?? '';
            hienBanDaChon(d.ban);
            monForm = (d.mon || []).map(m => ({ ...m }));
        } else {
            // Mặc định: hôm nay, giờ tròn 30 phút kế tiếp sau 1 giờ nữa.
            const t = new Date(Date.now() + 60 * 60000);
            t.setMinutes(t.getMinutes() < 30 ? 30 : 60, 0, 0);
            truong('ngay').value = `${t.getFullYear()}-${String(t.getMonth() + 1).padStart(2, '0')}-${String(t.getDate()).padStart(2, '0')}`;
            truong('gio').value = `${String(t.getHours()).padStart(2, '0')}:${String(t.getMinutes()).padStart(2, '0')}`;
            truong('banId').value = banChonSan?.id ?? '';
            hienBanDaChon(banChonSan ? `Bàn ${banChonSan.soBan} · Tầng ${banChonSan.tang} · ${banChonSan.soCho} chỗ` : '');
            monForm = [];
        }
        // Món đã gửi Bếp/Bar thì khóa nút Xem thực đơn.
        const nutThucDon = formDat.querySelector('[data-lt-xem-thuc-don]');
        nutThucDon.disabled = !!d?.daGuiBep;
        nutThucDon.title = d?.daGuiBep ? 'Món đã gửi Bếp/Bar, không thể sửa' : '';
        formDat.querySelector('[data-lt-da-coc]').textContent = d?.tienCoc > 0
            ? `Thu ngân đã thu ${tien(d.tienCoc)}.`
            : 'Lễ tân chỉ ghi số cần cọc, Thu ngân thu tiền thực tế.';
        hienMonForm();
        capNhatTomTat();
        window.EnkaPopup.mo('lt-popup-dat-cho');
        truong(d ? 'gio' : 'khach').focus();
    }

    formDat?.addEventListener('input', () => { formDat.dataset.daThayDoi = 'true'; });
    ['ngay', 'gio', 'soNguoi'].forEach(ten => truong(ten)?.addEventListener('change', capNhatTomTat));
    formDat?.querySelector('[data-lt-giam]').addEventListener('click', () => doiSoNguoi(-1));
    formDat?.querySelector('[data-lt-tang]').addEventListener('click', () => doiSoNguoi(1));
    function doiSoNguoi(buoc) {
        truong('soNguoi').value = Math.min(500, Math.max(1, (Number(truong('soNguoi').value) || 1) + buoc));
        formDat.dataset.daThayDoi = 'true';
        capNhatTomTat();
    }

    formDat?.querySelector('[data-lt-chon-ban-form]').addEventListener('click', () => {
        const luc = ngayGioForm();
        if (!luc) { thongBao('Chọn ngày và giờ đến trước khi xem sơ đồ.', 'loi'); return; }
        window.EnkaSoDo.mo({
            cheDo: 'chon-ban', luc, boQuaDatChoId: truong('id').value || null,
            soNguoi: Number(truong('soNguoi').value) || 0, banDangChon: truong('banId').value,
            tieuDe: `Chọn bàn lúc ${truong('gio').value} ${truong('ngay').value.split('-').reverse().join('/')}`,
            khiDongY: ban => {
                truong('banId').value = ban.id;
                hienBanDaChon(`Bàn ${ban.soBan} · Tầng ${ban.tang} · ${ban.soCho} chỗ`);
                formDat.dataset.daThayDoi = 'true';
                capNhatTomTat();
            }
        });
    });
    formDat?.querySelector('[data-lt-bo-ban]').addEventListener('click', () => {
        truong('banId').value = '';
        hienBanDaChon('');
        formDat.dataset.daThayDoi = 'true';
        capNhatTomTat();
    });
    formDat?.querySelector('[data-lt-xem-thuc-don]').addEventListener('click', () => {
        moThucDon(monForm, 'Thực đơn · yêu cầu đặt món', ds => {
            monForm = ds;
            formDat.dataset.daThayDoi = 'true';
            hienMonForm();
        });
    });
    // Trước khi gửi: đóng gói món thành JSON và viết câu xác nhận cụ thể.
    formDat?.addEventListener('submit', () => {
        truong('monJson').value = JSON.stringify(monForm.map(m => ({ monId: m.monId, soLuong: m.soLuong, ghiChu: m.ghiChu })));
        const ban = formDat.querySelector('[data-lt-ban-chon]').textContent;
        formDat.dataset.confirm = `${truong('id').value ? 'Lưu thay đổi' : 'Thêm đặt chỗ'} cho ${truong('khach').value.trim()} – ${truong('soNguoi').value} người, `
            + `${truong('gio').value} ngày ${truong('ngay').value.split('-').reverse().join('/')}, ${ban}${monForm.length ? `, ${monForm.length} món đặt trước` : ''}?`;
    }, true);

    // Gợi ý khách cũ theo tên hoặc SĐT; chọn gợi ý điền cả hai ô.
    const hopGoiY = formDat?.querySelector('[data-lt-danh-sach-goi-y]');
    let henGoiY = 0;
    formDat?.querySelectorAll('[data-lt-goi-y]').forEach(o => o.addEventListener('input', () => {
        clearTimeout(henGoiY);
        henGoiY = setTimeout(async () => {
            if (o.value.trim().length < 2) { hopGoiY.hidden = true; return; }
            try {
                const ds = await (await fetch(`/LeTan/GoiYKhach?tim=${encodeURIComponent(o.value)}`, { credentials: 'same-origin' })).json();
                hopGoiY.innerHTML = ds.map(k => `<button type="button" data-ten="${maHoa(k.ten)}" data-sdt="${maHoa(k.sdt)}"><strong>${maHoa(k.ten)}</strong><small>${maHoa(k.sdt)}</small></button>`).join('');
                hopGoiY.hidden = ds.length === 0;
            } catch { hopGoiY.hidden = true; }
        }, 250);
    }));
    hopGoiY?.addEventListener('mousedown', e => {
        const nut = e.target.closest('button');
        if (!nut) return;
        e.preventDefault();
        truong('khach').value = nut.dataset.ten;
        truong('sdt').value = nut.dataset.sdt;
        hopGoiY.hidden = true;
        formDat.dataset.daThayDoi = 'true';
    });
    formDat?.addEventListener('focusout', e => { if (e.target.matches('[data-lt-goi-y]')) setTimeout(() => { hopGoiY.hidden = true; }, 150); });

    // ===================== POPUP XEM THỰC ĐƠN =====================
    const thucDon = JSON.parse(document.getElementById('lt-du-lieu-thuc-don')?.textContent || '[]');
    const popupTd = document.getElementById('lt-popup-thuc-don');
    const tdChon = ten => popupTd.querySelector(`[data-${ten}]`);
    let monTam = [];
    let khiDongYThucDon = null;
    let viTriGhiChu = -1;

    // Đổ danh sách nhóm một lần, theo thứ tự xuất hiện trong thực đơn.
    [...new Set(thucDon.map(m => m.nhom))].forEach(nhom => tdChon('lt-td-nhom').insertAdjacentHTML('beforeend', `<option>${maHoa(nhom)}</option>`));

    function veDanhSachMon() {
        const nhom = tdChon('lt-td-nhom').value;
        const tim = tdChon('lt-td-tim').value;
        const ds = tk.locDanhSach(thucDon.filter(m => !nhom || m.nhom === nhom), tim, m => m.ten);
        tdChon('lt-td-ds').innerHTML = ds.map(m => `<tr class="${m.het ? 'het' : ''}">
            <td>${maHoa(m.ten)}${m.het ? ' <small>Hết món</small>' : ''}</td><td class="so">${vn.format(m.gia)}</td>
            <td class="nut"><button type="button" class="lt-nut-them" data-lt-td-them="${m.id}" ${m.het ? 'disabled' : ''} aria-label="Thêm ${maHoa(m.ten)}">+</button></td></tr>`).join('')
            || '<tr><td colspan="3" class="lt-td-rong">Không tìm thấy món phù hợp.</td></tr>';
    }

    function veMonDaChon() {
        tdChon('lt-td-chon').innerHTML = monTam.map((m, i) => `<tr data-lt-td-dong="${i}">
            <td>${maHoa(m.ten)}${m.ghiChu ? `<small class="lt-ghi-chu">✎ ${maHoa(m.ghiChu)}</small>` : ''}</td>
            <td class="sl"><span class="lt-tang-giam nho"><button type="button" data-lt-td-giam="${i}" aria-label="Giảm">−</button><input type="number" min="1" max="999" value="${m.soLuong}" data-lt-td-sl="${i}" aria-label="Số lượng"><button type="button" data-lt-td-tang="${i}" aria-label="Tăng">+</button></span></td>
            <td class="nut"><button type="button" class="lt-nut-xoa" data-lt-td-xoa="${i}" aria-label="Bỏ món">✕</button></td></tr>`).join('')
            || '<tr><td colspan="3" class="lt-td-rong">Chưa chọn món. Bấm + ở danh sách bên trái.</td></tr>';
        tdChon('lt-td-tong').textContent = tien(monTam.reduce((t, m) => t + m.gia * m.soLuong, 0));
    }

    function moThucDon(dsBanDau, tieuDe, khiDongY) {
        monTam = dsBanDau.map(m => ({ ...m }));
        khiDongYThucDon = khiDongY;
        document.getElementById('lt-tieu-de-thuc-don').textContent = tieuDe;
        tdChon('lt-td-tim').value = '';
        veDanhSachMon();
        veMonDaChon();
        window.EnkaPopup.mo('lt-popup-thuc-don');
        tdChon('lt-td-tim').focus();
    }

    tdChon('lt-td-nhom')?.addEventListener('change', veDanhSachMon);
    tdChon('lt-td-tim')?.addEventListener('input', veDanhSachMon);
    popupTd?.addEventListener('click', e => {
        const them = e.target.closest('[data-lt-td-them]');
        if (them) {
            const mon = thucDon.find(m => m.id === Number(them.dataset.ltTdThem));
            const daCo = monTam.find(m => m.monId === mon.id && !m.ghiChu);
            if (daCo) daCo.soLuong = Math.min(999, daCo.soLuong + 1);
            else monTam.push({ monId: mon.id, ten: mon.ten, gia: mon.gia, soLuong: 1, ghiChu: '' });
            veMonDaChon();
            return;
        }
        const giam = e.target.closest('[data-lt-td-giam]');
        if (giam) { const m = monTam[giam.dataset.ltTdGiam]; m.soLuong = Math.max(1, m.soLuong - 1); veMonDaChon(); return; }
        const tang = e.target.closest('[data-lt-td-tang]');
        if (tang) { const m = monTam[tang.dataset.ltTdTang]; m.soLuong = Math.min(999, m.soLuong + 1); veMonDaChon(); return; }
        const xoa = e.target.closest('[data-lt-td-xoa]');
        if (xoa) { monTam.splice(Number(xoa.dataset.ltTdXoa), 1); veMonDaChon(); return; }
        if (e.target.closest('[data-lt-td-dong-y]')) {
            window.EnkaPopup.dong('lt-popup-thuc-don');
            khiDongYThucDon?.(monTam.map(m => ({ ...m })));
        }
    });
    popupTd?.addEventListener('change', e => {
        const o = e.target.closest('[data-lt-td-sl]');
        if (!o) return;
        monTam[o.dataset.ltTdSl].soLuong = Math.min(999, Math.max(1, Number(o.value) || 1));
        veMonDaChon();
    });

    // Chuột phải / giữ lâu trên món đã chọn: menu chỉ có "Ghi chú nhanh".
    const menuPhai = document.querySelector('[data-lt-menu-phai]');
    function moMenuPhai(x, y, viTri) {
        viTriGhiChu = viTri;
        menuPhai.style.left = `${Math.min(x, window.innerWidth - 180)}px`;
        menuPhai.style.top = `${Math.min(y, window.innerHeight - 60)}px`;
        menuPhai.hidden = false;
        menuPhai.querySelector('button').focus();
    }
    tdChon('lt-td-chon')?.addEventListener('contextmenu', e => {
        const dong = e.target.closest('[data-lt-td-dong]');
        if (!dong) return;
        e.preventDefault();
        moMenuPhai(e.clientX, e.clientY, Number(dong.dataset.ltTdDong));
    });
    let henGiuLau = 0;
    tdChon('lt-td-chon')?.addEventListener('touchstart', e => {
        const dong = e.target.closest('[data-lt-td-dong]');
        if (!dong || e.target.closest('button,input')) return;
        const cham = e.touches[0];
        henGiuLau = setTimeout(() => moMenuPhai(cham.clientX, cham.clientY, Number(dong.dataset.ltTdDong)), 550);
    }, { passive: true });
    ['touchend', 'touchmove'].forEach(ten => tdChon('lt-td-chon')?.addEventListener(ten, () => clearTimeout(henGiuLau)));
    document.addEventListener('click', e => { if (!e.target.closest('[data-lt-menu-phai]')) menuPhai.hidden = true; });
    document.addEventListener('keydown', e => { if (e.key === 'Escape') menuPhai.hidden = true; });

    // Popup Ghi chú nhanh.
    const popupGc = document.getElementById('lt-popup-ghi-chu');
    const oGhiChu = popupGc?.querySelector('[data-lt-gc-noi-dung]');
    menuPhai?.querySelector('[data-lt-mo-ghi-chu]').addEventListener('click', () => {
        menuPhai.hidden = true;
        const mon = monTam[viTriGhiChu];
        if (!mon) return;
        popupGc.querySelector('[data-lt-gc-mon]').textContent = `Món: ${mon.ten} × ${mon.soLuong}`;
        oGhiChu.value = mon.ghiChu || '';
        window.EnkaPopup.mo('lt-popup-ghi-chu');
        oGhiChu.focus();
    });
    popupGc?.addEventListener('click', e => {
        const goiY = e.target.closest('[data-lt-gc-them]');
        if (goiY) {
            const cu = oGhiChu.value.trim();
            if (!cu.toLowerCase().includes(goiY.dataset.ltGcThem.toLowerCase()))
                oGhiChu.value = (cu ? `${cu}, ` : '') + goiY.dataset.ltGcThem;
            oGhiChu.focus();
            return;
        }
        if (e.target.closest('[data-lt-gc-dong-y]')) {
            if (monTam[viTriGhiChu]) monTam[viTriGhiChu].ghiChu = oGhiChu.value.trim().slice(0, 250);
            window.EnkaPopup.dong('lt-popup-ghi-chu');
            veMonDaChon();
        }
    });

    // ===================== POPUP HỦY ĐẶT CHỖ =====================
    const popupHuy = document.getElementById('lt-popup-huy');
    function moPopupHuy(d) {
        const form = popupHuy.querySelector('form');
        form.reset();
        form.elements.id.value = d.id;
        popupHuy.querySelector('[data-lt-huy-thong-tin]').innerHTML =
            `Đặt chỗ của <strong>${maHoa(d.khach)}</strong> (${d.soNguoi} người) lúc <strong>${maHoa(d.hienThiGio)}</strong>${d.ban ? `, ${maHoa(d.ban)}` : ''} sẽ chuyển sang trạng thái Đã hủy.`
            + (d.daGuiBep ? ' Món đã gửi Bếp/Bar mà chưa làm xong sẽ được hủy theo.' : '');
        const coCoc = Number(d.tienCoc) > 0;
        popupHuy.querySelector('[data-lt-xu-ly-coc]').hidden = !coCoc;
        popupHuy.querySelector('[data-lt-huy-coc]').textContent = tien(d.tienCoc);
        form.dataset.confirm = coCoc
            ? `Hủy đặt chỗ của ${d.khach}? Tiền cọc ${tien(d.tienCoc)} sẽ được xử lý theo lựa chọn của bạn.`
            : `Hủy đặt chỗ của ${d.khach}?`;
        window.EnkaPopup.mo('lt-popup-huy');
    }
    // Khi đổi lựa chọn cọc, câu xác nhận nói rõ hậu quả.
    popupHuy?.addEventListener('change', e => {
        if (e.target.name !== 'xuLyCoc') return;
        const form = popupHuy.querySelector('form');
        const coc = popupHuy.querySelector('[data-lt-huy-coc]').textContent;
        form.dataset.confirm = e.target.value === 'Hoàn cọc'
            ? `Hủy đặt chỗ và yêu cầu Thu ngân hoàn ${coc} cho khách? (Cần Quản lý đồng ý)`
            : `Hủy đặt chỗ và giữ ${coc} tiền cọc theo chính sách?`;
    });

    // Lưu Đặt chỗ bị máy chủ từ chối (sai SĐT, giờ đã qua, bàn bận…): mở lại popup với đúng dữ liệu vừa nhập
    // để Lễ tân sửa chỗ sai rồi lưu tiếp. Câu báo lỗi vẫn hiện ở góc phải như các thao tác khác.
    const theNhapLai = document.getElementById('lt-nhap-lai-dat-cho');
    if (theNhapLai && formDat) {
        const n = JSON.parse(theNhapLai.textContent || '{}');
        const hang = n.id ? document.querySelector(`tr[data-dat-cho-id="${CSS.escape(String(n.id))}"]`) : null;
        moPopupDatCho(hang ? docDong(hang) : null);
        truong('id').value = n.id || '';
        ['khach', 'sdt', 'ngay', 'gio', 'soNguoi', 'yeuCau', 'tienCocYeuCau', 'banId'].forEach(ten => {
            if (n[ten] != null && truong(ten)) truong(ten).value = n[ten];
        });
        hienBanDaChon(n.ban || '');
        let dsMon = [];
        try { dsMon = JSON.parse(n.monJson || '[]'); } catch { dsMon = []; }
        monForm = dsMon.map(m => {
            const td = thucDon.find(x => x.id === m.monId);
            return td ? { monId: m.monId, ten: td.ten, gia: td.gia, soLuong: m.soLuong, ghiChu: m.ghiChu || '' } : null;
        }).filter(Boolean);
        hienMonForm();
        capNhatTomTat();
        formDat.dataset.daThayDoi = 'true';   // đóng popup sẽ được hỏi lại, tránh mất dữ liệu đang sửa
    }

    // Tự chọn dòng đầu tiên trên điện thoại để vùng chi tiết không trống.
    if (bang && window.matchMedia('(min-width: 761px)').matches === false) {
        const dau = bang.querySelector('tr[data-dat-cho-id]');
        if (dau) chonDong(dau);
    }
})();
