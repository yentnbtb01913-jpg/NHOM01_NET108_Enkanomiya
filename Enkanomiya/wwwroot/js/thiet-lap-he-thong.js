/* ===========================================================================
   ENKANOMIYA - THIẾT LẬP HỆ THỐNG › THIẾT LẬP CHUNG
   - Mục thu/chi: lưới chọn dòng (Sửa / Ngừng dùng / Xóa), nháy đúp để sửa, lọc cột, phân trang, Nạp; popup Thêm/Sửa.
   - Mọi thao tác lưu đều qua popup xác nhận chung (data-confirm); máy chủ kiểm tra lại toàn bộ.
   ======================================================================== */
(() => {
    'use strict';
    const thongBao = (noiDung, loai) => window.EnkaUtil?.thongBao(noiDung, loai);

    // ===================== MỤC THU/CHI =====================
    const bang = document.getElementById('bang-muc-thu-chi');
    if (!bang) return;
    const form = document.getElementById('form-muc-thu-chi');
    const tk = window.EnkaTimKiem;
    const dsMuc = JSON.parse(document.getElementById('du-lieu-muc-thu-chi')?.textContent || '[]');
    const nutSua = document.querySelector('[data-tlh-sua]');
    const nutXoa = document.querySelector('[data-tlh-xoa]');
    const nutTrangThai = document.querySelector('[data-tlh-trang-thai]');
    const chuTrangThai = document.querySelector('[data-tlh-chu-trang-thai]');
    const dongDuLieu = () => [...bang.tBodies[0].rows].filter(tr => tr.dataset.tlhId);
    const mucCuaDong = tr => dsMuc.find(n => n.id === Number(tr?.dataset.tlhId));
    let dongChon = null;

    function chonDong(tr) {
        dongDuLieu().forEach(x => x.classList.remove('enka-dong-duoc-chon'));
        dongChon = tr || null;
        tr?.classList.add('enka-dong-duoc-chon');
        nutSua.disabled = nutXoa.disabled = nutTrangThai.disabled = !tr;
        const m = mucCuaDong(tr);
        chuTrangThai.textContent = m && !m.dangDung ? 'Dùng lại' : 'Ngừng dùng';
    }
    bang.tBodies[0].addEventListener('click', e => { const tr = e.target.closest('tr[data-tlh-id]'); if (tr) chonDong(tr); });
    bang.tBodies[0].addEventListener('dblclick', e => { const tr = e.target.closest('tr[data-tlh-id]'); if (tr) { chonDong(tr); moPopup(mucCuaDong(tr)); } });
    bang.tBodies[0].addEventListener('keydown', e => {
        const tr = e.target.closest('tr[data-tlh-id]');
        if (tr && e.key === 'Enter') { chonDong(tr); moPopup(mucCuaDong(tr)); }
    });

    // Lọc theo cột (không phân biệt dấu), ô chọn lọc đúng giá trị; phân trang ở chân lưới.
    const oLoc = [...document.querySelectorAll('[data-tlh-loc]')];
    let dongKhop = dongDuLieu();
    const phanTrang = window.EnkaPhanTrang.gan(document.querySelector('[data-tlh-phan-trang]'),
        { layDong: () => dongKhop, donVi: 'mục', khiNap: () => napLai() });
    function locBang() {
        dongKhop = dongDuLieu().filter(tr => oLoc.every(o => {
            const giaTri = o.value.trim();
            if (!giaTri) return true;
            const o2 = tr.cells[Number(o.dataset.tlhLoc)];
            const chu = (o2?.dataset.locGiaTri ?? o2?.textContent ?? '').trim();
            if (o.tagName === 'SELECT') return chu === giaTri;
            return tk ? tk.khopTuKhoa(chu, giaTri) : chu.toLowerCase().includes(giaTri.toLowerCase());
        }));
        dongDuLieu().forEach(tr => { if (!dongKhop.includes(tr)) tr.hidden = true; });
        const trong = document.querySelector('.tlh-khong-ket-qua');
        if (dsMuc.length) trong.hidden = dongKhop.length > 0;
        phanTrang.veLaiTuDau();
        if (dongChon?.hidden) chonDong(null);
    }
    phanTrang.ve();
    oLoc.forEach(o => o.addEventListener(o.tagName === 'SELECT' ? 'change' : 'input', locBang));

    function napLai() {
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        window.location.href = location.pathname + '?tab=muc-thu-chi';
    }
    document.querySelector('[data-tlh-nap]').addEventListener('click', napLai);
    document.querySelector('[data-tlh-them]').addEventListener('click', () => moPopup(null));
    nutSua.addEventListener('click', () => dongChon && moPopup(mucCuaDong(dongChon)));
    nutTrangThai.addEventListener('click', () => {
        const m = mucCuaDong(dongChon);
        if (!m) return;
        if (m.macDinh && m.dangDung) { thongBao(`"${m.ten}" là mục mặc định của hệ thống nên không ngừng dùng được.`, 'loi'); return; }
        const f = document.getElementById('form-trang-thai-muc-thu-chi');
        f.elements.id.value = m.id;
        f.dataset.confirm = m.dangDung ? `Ngừng dùng mục "${m.ten}"? Phiếu mới sẽ không chọn được mục này; phiếu cũ vẫn giữ.` : `Dùng lại mục "${m.ten}"?`;
        f.requestSubmit();
    });
    nutXoa.addEventListener('click', () => {
        const m = mucCuaDong(dongChon);
        if (!m) return;
        if (m.macDinh) { thongBao(`"${m.ten}" là mục mặc định của hệ thống nên không xóa được.`, 'loi'); return; }
        if (m.soLanDung > 0) { thongBao(`Không xóa được "${m.ten}" vì đã dùng trên ${m.soLanDung} dòng phiếu. Hãy dùng Ngừng dùng.`, 'loi'); return; }
        const f = document.getElementById('form-xoa-muc-thu-chi');
        f.elements.id.value = m.id;
        f.dataset.confirm = `Xóa mục ${m.loai.toLowerCase()} "${m.ten}" (${m.ma})?`;
        f.requestSubmit();
    });

    // ===================== POPUP THÊM / SỬA =====================
    const truong = ten => form.elements[ten];
    const oDangDung = form.querySelector('input[type=checkbox][name=dangDung]');
    const ghiChuMacDinh = form.querySelector('[data-tlh-ghi-chu-mac-dinh]');
    let dangSua = null;

    function moPopup(m, tuDuLieuGui) {
        form.reset();
        delete form.dataset.daThayDoi;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        dangSua = m?.id ? dsMuc.find(x => x.id === m.id) || null : null;
        const nguon = m || { ma: '', ten: '', loai: 'Chi', dienGiai: '', dangDung: true };
        document.getElementById('tieu-de-hop-muc-thu-chi').textContent = dangSua ? `Sửa mục thu/chi: ${dangSua.ten}` : 'Thêm mục thu/chi';
        truong('id').value = m?.id || 0;
        truong('ma').value = nguon.ma || '';
        truong('ten').value = nguon.ten || '';
        truong('loai').value = nguon.loai || 'Chi';
        truong('dienGiai').value = nguon.dienGiai || '';
        oDangDung.checked = nguon.dangDung !== false;
        // Mục mặc định (CK, TK): khóa mã, loại, trạng thái. Mục đã dùng: khóa loại.
        const macDinh = !!dangSua?.macDinh;
        truong('ma').readOnly = macDinh;
        truong('loai').disabled = macDinh || (dangSua?.soLanDung > 0);
        oDangDung.disabled = macDinh;
        ghiChuMacDinh.hidden = !macDinh;
        if (tuDuLieuGui) form.dataset.daThayDoi = 'true';
        window.EnkaPopup.mo('hop-muc-thu-chi');
        (dangSua ? truong('ten') : truong('ma')).focus();
    }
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
        if (!ma) return baoLoi('Mã mục thu/chi là bắt buộc.', truong('ma'));
        if (!/^[A-Z0-9._-]{1,30}$/.test(ma)) return baoLoi('Mã chỉ gồm chữ không dấu, chữ số và dấu . _ - (tối đa 30 ký tự).', truong('ma'));
        if (dsMuc.some(n => n.ma.toUpperCase() === ma && n.id !== id)) return baoLoi(`Mã "${ma}" đã tồn tại.`, truong('ma'));
        if (!ten) return baoLoi('Tên mục thu/chi là bắt buộc.', truong('ten'));
        if (dsMuc.some(n => n.loai === truong('loai').value && n.ten.toLowerCase() === ten.toLowerCase() && n.id !== id))
            return baoLoi(`Đã có mục ${truong('loai').value.toLowerCase()} tên "${ten}".`, truong('ten'));
        return true;
    }
    // Chạy trước bộ xác nhận chung: sai thì chặn, đúng thì đặt câu xác nhận. Ô bị khóa vẫn gửi giá trị.
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') { truong('loai').disabled = false; oDangDung.disabled = false; return; }
        if (!kiemTra()) { e.preventDefault(); e.stopImmediatePropagation(); return; }
        const ten = truong('ten').value.trim();
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm tiếp' : '';
        form.dataset.confirm = Number(truong('id').value) ? `Lưu thay đổi mục "${ten}"${them}?` : `Thêm mục ${truong('loai').value.toLowerCase()} "${ten}"${them}?`;
    });

    const moLai = document.getElementById('mo-lai-muc-thu-chi');
    if (moLai) moPopup(JSON.parse(moLai.textContent), true);
    else if (document.querySelector('[data-tlh-mo-lai-them]')) moPopup(null);
    const chon = new URLSearchParams(location.search).get('chon');
    if (chon) {
        const tr = bang.querySelector(`tr[data-tlh-id="${CSS.escape(chon)}"]`);
        if (tr) { phanTrang.denDong(tr); chonDong(tr); tr.scrollIntoView({ block: 'nearest' }); }
    }
})();

/* ===================== KHỐI THIẾT LẬP: Sửa | Cất | Hoãn (CUKCUK) =====================
   Mặc định chỉ đọc; Sửa mở khóa các ô; Hoãn trả về giá trị đã lưu; Cất gửi form qua popup xác nhận chung. */
(() => {
    'use strict';
    document.querySelectorAll('[data-tlh-khoi]').forEach(khoi => {
        const truong = khoi.querySelector('[data-tlh-khoi-truong]');
        const nSua = khoi.querySelector('[data-tlh-khoi-sua]'), nCat = khoi.querySelector('[data-tlh-khoi-cat]'), nHoan = khoi.querySelector('[data-tlh-khoi-hoan]');
        const dat = sua => {
            truong.disabled = !sua; nSua.disabled = sua; nCat.disabled = nHoan.disabled = !sua;
            khoi.classList.toggle('dang-sua', sua);
            if (!sua) delete khoi.dataset.daThayDoi;
        };
        nSua.addEventListener('click', () => { dat(true); truong.querySelector('input:not([type=hidden]), select, textarea')?.focus(); });
        nHoan.addEventListener('click', () => {
            // Khối có ô địa chỉ / ô thẻ: tải lại để trả đúng giá trị đã lưu.
            if (khoi.querySelector('[data-dia-chi], [data-tlh-the], [data-kho-moc]')) { delete khoi.dataset.daThayDoi; window.EnkaUtil?.hienThiDangTai('Đang hoàn tác...'); location.reload(); return; }
            khoi.reset(); dat(false); khoi.dispatchEvent(new Event('tlh-hoan'));
        });
        khoi.addEventListener('input', () => { if (!truong.disabled) khoi.dataset.daThayDoi = 'true'; });
        window.addEventListener('beforeunload', e => { if (khoi.dataset.daThayDoi && !khoi.dataset.daXacNhan) { e.preventDefault(); e.returnValue = ''; } });
    });

    // Ô thẻ (Loại hình nhà hàng, Phong cách ẩm thực, Theo dõi tại...): Enter hoặc dấu phẩy để thêm, × để bỏ.
    document.querySelectorAll('[data-tlh-the]').forEach(khung => {
        const an = khung.querySelector('[data-tlh-the-gia-tri]'), o = khung.querySelector('[data-tlh-the-o]');
        const ds = () => an.value.split(',').map(x => x.trim()).filter(Boolean);
        const esc = x => x.replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
        function ve() {
            khung.querySelectorAll('.tlh-the-chip').forEach(x => x.remove());
            ds().forEach(t => o.insertAdjacentHTML('beforebegin', `<span class="tlh-the-chip">${esc(t)}<button type="button" data-bo="${esc(t)}" aria-label="Bỏ ${esc(t)}">×</button></span>`));
        }
        function them() {
            const t = o.value.replace(/,/g, ' ').trim();
            if (!t) return;
            if (!ds().some(x => x.toLowerCase() === t.toLowerCase())) an.value = [...ds(), t].join(',');
            o.value = ''; ve(); khung.closest('form')?.dispatchEvent(new Event('input'));
        }
        o.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ',') { e.preventDefault(); them(); } else if (e.key === 'Backspace' && !o.value && ds().length) { an.value = ds().slice(0, -1).join(','); ve(); } });
        o.addEventListener('blur', them);
        khung.addEventListener('click', e => {
            const b = e.target.closest('[data-bo]');
            if (b) { an.value = ds().filter(x => x !== b.dataset.bo).join(','); ve(); khung.closest('form')?.dispatchEvent(new Event('input')); }
            else o.focus();
        });
        ve();
    });

    // Mục con chỉ dùng được khi mục cha được chọn (ví dụ "Áp dụng chính sách giá bán" → các kiểu chính sách).
    document.querySelectorAll('[data-tlh-con-cua]').forEach(con => {
        const cha = document.querySelector(`[data-tlh-muc="${CSS.escape(con.dataset.tlhConCua)}"] > label input[type=checkbox]`);
        if (!cha) return;
        const capNhat = () => con.classList.toggle('tlh-mo', !cha.checked);
        cha.addEventListener('change', capNhat); capNhat();
        cha.closest('form')?.addEventListener('tlh-hoan', capNhat);
    });

    // Doanh thu trong ngày: "đến" = giờ bắt đầu trừ 1 phút.
    const oGio = document.querySelector('[name="BH.DoanhThuTuGio"]'), oDen = document.querySelector('[data-tlh-den-gio]');
    if (oGio && oDen) {
        const ve = () => { const [h, m] = (oGio.value || '00:00').split(':').map(Number); const t = (h * 60 + m + 1439) % 1440; oDen.textContent = `đến ${String(Math.floor(t / 60)).padStart(2, '0')}:${String(t % 60).padStart(2, '0')}`; };
        oGio.addEventListener('input', ve); ve();
    }

    // Bán hàng: menu con Chung | Ghi order | Tính tiền/Thu tiền cuộn tới mục, tô mục đang xem.
    const cuon = document.querySelector('[data-tlh-bh-cuon]');
    const cacMuc = [...document.querySelectorAll('[data-tlh-bh-muc]')];
    if (cuon && cacMuc.length) {
        cacMuc.forEach(a => a.addEventListener('click', e => {
            e.preventDefault();
            const dich = cuon.querySelector(a.getAttribute('href'));
            cuon.scrollTo({ top: dich.offsetTop - cuon.offsetTop - 4, behavior: 'smooth' });
            daChon = a; cacMuc.forEach(x => x.classList.toggle('dang-chon', x === a));
        }));
        let daChon = null;
        cuon.addEventListener('scroll', () => {
            let hien = cacMuc[0];
            cacMuc.forEach(a => { if (cuon.querySelector(a.getAttribute('href')).offsetTop - cuon.offsetTop - 30 <= cuon.scrollTop) hien = a; });
            // Cuộn tới cuối (mục cuối ngắn): giữ mục vừa bấm hoặc mục cuối.
            if (cuon.scrollTop + cuon.clientHeight >= cuon.scrollHeight - 2) hien = daChon || cacMuc[cacMuc.length - 1];
            cacMuc.forEach(a => a.classList.toggle('dang-chon', a === hien));
        }, { passive: true });
    }

    // Thông tin chung: kiểm tra trước khi gửi.
    const formTtc = document.querySelector('[data-tlh-khoi-ttc]');
    if (formTtc) {
        const khungDc = formTtc.querySelector('[data-dia-chi]');
        formTtc.addEventListener('submit', e => {
            if (formTtc.dataset.daXacNhan === '1') return;
            const bao = (nd, o) => { e.preventDefault(); e.stopImmediatePropagation(); window.EnkaUtil?.thongBao(nd, 'loi'); o?.classList.add('co-loi'); o?.focus(); };
            formTtc.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
            const ten = formTtc.elements.ten;
            if (!ten.value.trim()) return bao('Tên nhà hàng là bắt buộc.', ten);
            const loiDc = window.EnkaDiaChi?.kiemTra(khungDc, true);
            if (loiDc) return bao(loiDc, khungDc.querySelector('.co-loi'));
        });
    }

    // Quy tắc đánh số: ví dụ số kế tiếp, cảnh báo khi số tiếp theo không lớn hơn số đã dùng.
    const dongQt = [...document.querySelectorAll('[data-tlh-quy-tac]')];
    if (!dongQt.length) return;
    function veViDu() {
        dongQt.forEach(tr => {
            const tt = tr.querySelector('[data-tlh-so-tien-to]'), dd = tr.querySelector('[data-tlh-so-do-dai]'), so = tr.querySelector('[data-tlh-so-tiep]');
            tt.value = tt.value.toUpperCase();
            const daDung = Number(tr.querySelector('[data-tlh-so-da-dung]').dataset.tlhSoDaDung || 0);
            const tiep = Math.max(Number(so.value) || 1, daDung + 1);
            const doDai = Math.min(10, Math.max(1, Number(dd.value) || 6));
            const o = tr.querySelector('[data-tlh-so-vi-du]');
            o.textContent = tt.value + String(tiep).padStart(doDai, '0');
            o.classList.toggle('canh-bao', Number(so.value) <= daDung);
            o.title = Number(so.value) <= daDung ? `Số tiếp theo nhỏ hơn số đã dùng (${daDung}); khi lập phiếu hệ thống tự lấy ${daDung + 1}.` : '';
        });
    }
    dongQt.forEach(tr => tr.addEventListener('input', veViDu));
    dongQt[0].closest('form').addEventListener('tlh-hoan', veViDu);
    veViDu();
    const form = dongQt[0].closest('form');
    form.addEventListener('submit', e => {
        if (form.dataset.daXacNhan === '1') return;
        form.querySelectorAll('.co-loi').forEach(x => x.classList.remove('co-loi'));
        const dsTt = [];
        for (const tr of dongQt) {
            const tt = tr.querySelector('[data-tlh-so-tien-to]'), dd = tr.querySelector('[data-tlh-so-do-dai]'), so = tr.querySelector('[data-tlh-so-tiep]');
            const ten = tr.cells[0].textContent.trim();
            let loi = null, o = null;
            if (!/^[A-Z0-9]{1,10}$/.test(tt.value)) { loi = `${ten}: tiền tố gồm 1–10 chữ cái không dấu hoặc chữ số.`; o = tt; }
            else if (['PTK', 'PCK', 'NTTK', 'HD'].includes(tt.value)) { loi = `${ten}: tiền tố ${tt.value} dành cho chứng từ hệ thống tự sinh.`; o = tt; }
            else if (dsTt.includes(tt.value)) { loi = `Tiền tố ${tt.value} bị trùng giữa các loại chứng từ.`; o = tt; }
            else if (!(Number(dd.value) >= 3 && Number(dd.value) <= 10)) { loi = `${ten}: độ dài phần số từ 3 đến 10.`; o = dd; }
            else if (!(Number(so.value) >= 1 && String(Math.trunc(Number(so.value))).length <= Number(dd.value))) { loi = `${ten}: số tiếp theo phải từ 1 và vừa với ${dd.value} chữ số.`; o = so; }
            if (loi) { e.preventDefault(); e.stopImmediatePropagation(); window.EnkaUtil?.thongBao(loi, 'loi'); o.classList.add('co-loi'); o.focus(); return; }
            dsTt.push(tt.value);
        }
    });
})();

/* ===================== KHỐI KHO: mốc giờ xuất kho tự động =====================
   Mốc giờ hiện dạng thẻ (20:00 ×, 23:55 ×); chọn thêm trong danh sách; chỉ dùng khi chọn "Xuất kho tại thời điểm cụ thể trong ngày".
   Cất kiểm tra: chọn theo mốc giờ thì phải có ít nhất một mốc. */
(() => {
    'use strict';
    const khoi = document.querySelector('[data-tlh-khoi-kho]');
    if (!khoi) return;
    const an = khoi.querySelector('[data-kho-moc-gia-tri]'), khung = khoi.querySelector('[data-kho-moc-khung]'), chon = khoi.querySelector('[data-kho-moc-chon]');
    const ds = () => an.value.split(',').map(x => x.trim()).filter(Boolean);
    function ve() {
        khung.querySelectorAll('.tlh-the-chip').forEach(x => x.remove());
        ds().sort().forEach(t => chon.insertAdjacentHTML('beforebegin', `<span class="tlh-the-chip">${t}<button type="button" data-bo="${t}" aria-label="Bỏ mốc ${t}">×</button></span>`));
        [...chon.options].forEach(o => { if (o.value) o.disabled = ds().includes(o.value); });
    }
    chon.addEventListener('change', () => {
        if (chon.value && !ds().includes(chon.value)) an.value = [...ds(), chon.value].sort().join(',');
        chon.value = ''; ve(); khoi.dispatchEvent(new Event('input'));
    });
    khung.addEventListener('click', e => {
        const b = e.target.closest('[data-bo]');
        if (!b || khoi.querySelector('[data-tlh-khoi-truong]').disabled) return;
        an.value = ds().filter(x => x !== b.dataset.bo).join(','); ve(); khoi.dispatchEvent(new Event('input'));
    });
    // Mốc giờ chỉ bật khi chọn cách "tại thời điểm cụ thể".
    const cach = [...khoi.querySelectorAll('[data-kho-cach]')];
    const apCach = () => { const theoMoc = cach.find(r => r.checked)?.value?.includes('thời điểm'); khoi.querySelector('[data-kho-moc]').classList.toggle('tlh-mo', !theoMoc); chon.disabled = !theoMoc; };
    cach.forEach(r => r.addEventListener('change', apCach));
    khoi.querySelector('[data-tlh-khoi-sua]').addEventListener('click', () => setTimeout(apCach, 0));
    khoi.addEventListener('submit', e => {
        if (khoi.dataset.daXacNhan === '1') return;
        const bat = khoi.querySelector('input[type=checkbox][name="KHO.TuDongXuat"]').checked;
        const theoMoc = cach.find(r => r.checked)?.value?.includes('thời điểm');
        if (bat && theoMoc && !ds().length) { e.preventDefault(); e.stopImmediatePropagation(); window.EnkaUtil?.thongBao('Xuất kho tại thời điểm cụ thể trong ngày: chọn ít nhất một mốc giờ.', 'loi'); chon.focus(); }
    }, true);
    ve(); apCach();
})();
