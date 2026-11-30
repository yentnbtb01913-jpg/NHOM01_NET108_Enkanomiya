/* ===========================================================================
   ENKANOMIYA - NHẬP KHẨU THỰC ĐƠN TỪ EXCEL (3 bước như CUKCUK)
   Bước 1: Chọn tệp nguồn (+ khi gặp món đã có: Cập nhật / Bỏ qua).
   Bước 2: Kiểm tra dữ liệu – bảng kéo ngang, mỗi dòng tệp là một dòng bảng; tải tệp các dòng lỗi.
   Bước 3: Kết quả nhập khẩu – chỉ món hợp lệ được lưu (nhập một phần).
   ======================================================================== */
(() => {
    'use strict';

    const hop = document.getElementById('hop-nhap-excel');
    const form = hop?.querySelector('[data-nhap-thuc-don-excel]');
    if (!hop || !form) return;
    const $ = s => hop.querySelector(s);
    const oTep = form.querySelector('input[type=file]');
    const nut = {
        huy: $('[data-ntd-huy]'), quayLai: $('[data-ntd-quay-lai]'), tiepTuc: $('[data-ntd-tiep-tuc]'),
        thucHien: $('[data-ntd-thuc-hien]'), dong: $('[data-ntd-dong]')
    };
    const tomTat = $('[data-ntd-tom-tat]');
    const url = { tinhLai: '/QuanLyMoRong/TinhLaiNhapThucDon', xacNhan: '/QuanLyMoRong/XacNhanNhapThucDon', fileLoi: '/QuanLyMoRong/TaiFileLoiNhapThucDon' };

    let buoc = 1, keHoach = null, daLuu = false, boLoc = 'tatCa';
    const capNhatDaChon = new Set();
    const luaChon = { loai: {}, nhom: {} };

    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const bt = (ten, lop = 'nho') => window.EnkaBieuTuong ? window.EnkaBieuTuong(ten, lop) : '';
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai, 5200);
    const token = () => form.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
    const dangTai = (bat, chu) => bat ? window.EnkaUtil?.hienThiDangTai(chu) : window.EnkaUtil?.anDangTai();

    // ----- Nút ? (hướng dẫn) và phóng to trên đầu popup, như cửa sổ CUKCUK -----
    const dau = hop.querySelector('.enka-popup-dau');
    const nutDongX = dau?.querySelector('.enka-popup-dong');
    if (dau && nutDongX && !dau.querySelector('[data-ntd-giup]')) {
        const nhom = document.createElement('div');
        nhom.className = 'ntd-nut-dau';
        nhom.innerHTML = `<button type="button" data-ntd-giup title="Hướng dẫn" aria-label="Hướng dẫn">${bt('circle-help')}</button>` +
            `<button type="button" data-ntd-phong-to title="Phóng to" aria-label="Phóng to">${bt('maximize')}</button>`;
        nutDongX.before(nhom);
        nhom.querySelector('[data-ntd-giup]').addEventListener('click', () => { const h = $('[data-ntd-huong-dan]'); h.hidden = !h.hidden; });
        nhom.querySelector('[data-ntd-phong-to]').addEventListener('click', () => hop.querySelector('.enka-popup-cua-so').classList.toggle('ntd-phong-to'));
    }

    // ----- Chuyển bước -----
    function denBuoc(so) {
        buoc = so;
        hop.querySelectorAll('[data-ntd-pane]').forEach(p => { p.hidden = Number(p.dataset.ntdPane) !== so; });
        hop.querySelectorAll('[data-ntd-buoc]').forEach(li => {
            const b = Number(li.dataset.ntdBuoc);
            li.classList.toggle('dang-o', b === so);
            li.classList.toggle('da-xong', b < so);
        });
        nut.huy.hidden = so === 3;
        nut.quayLai.hidden = so !== 2;
        nut.tiepTuc.hidden = so !== 1;
        nut.thucHien.hidden = so !== 2;
        nut.dong.hidden = so !== 3;
        if (so !== 2) tomTat.textContent = '';
    }

    function datLai() {
        keHoach = null; daLuu = false; boLoc = 'tatCa';
        capNhatDaChon.clear(); luaChon.loai = {}; luaChon.nhom = {};
        form.reset(); veGiaiThich();
        $('[data-ntd-ten-tep]').value = '';
        $('[data-ntd-loi-tep]').hidden = true;
        nut.tiepTuc.disabled = true;
        hop.querySelector('.enka-popup-cua-so')?.classList.remove('ntd-phong-to');
        denBuoc(1);
    }

    document.addEventListener('click', e => { if (e.target.closest('[data-mo-popup="hop-nhap-excel"]')) datLai(); }, true);
    // Đã lưu mà đóng popup (nút ×, Esc, bấm nền) thì tải lại lưới Thực đơn.
    new MutationObserver(() => { if (hop.hidden && daLuu) window.location.reload(); }).observe(hop, { attributes: true, attributeFilter: ['hidden'] });

    oTep.addEventListener('change', () => {
        const tep = oTep.files?.[0];
        $('[data-ntd-ten-tep]').value = tep ? `${tep.name} (${Math.max(1, Math.round(tep.size / 1024))} KB)` : '';
        $('[data-ntd-loi-tep]').hidden = true;
        nut.tiepTuc.disabled = !tep;
    });
    nut.huy.addEventListener('click', () => window.EnkaPopup?.dong('hop-nhap-excel'));
    nut.quayLai.addEventListener('click', () => denBuoc(1));
    nut.dong.addEventListener('click', () => { dangTai(true, 'Đang tải lại thực đơn...'); window.location.reload(); });

    // ----- Bước 1 → 2: gửi tệp để máy chủ đọc và kiểm tra (chưa lưu) -----
    async function guiTep() {
        if (!oTep.files?.length) return;
        dangTai(true, 'Đang đọc và kiểm tra tệp...');
        try {
            const kq = await docJson(await fetch(form.action, { method: 'POST', body: new FormData(form), headers: { 'X-Requested-With': 'XMLHttpRequest' } }));
            if (!kq.thanhCong) {
                const loi = $('[data-ntd-loi-tep]');
                loi.innerHTML = bt('triangle-alert') + ' ' + esc(kq.thongBao || 'Không đọc được tệp.');
                loi.hidden = false;
                return;
            }
            keHoach = kq.keHoach;
            capNhatDaChon.clear(); luaChon.loai = {}; luaChon.nhom = {}; boLoc = 'tatCa';
            // Chế độ ở bước 1 (máy chủ trả lại trong keHoach.cheDo): Bỏ qua thì không tick món đã có nào.
            if (keHoach.cheDo !== 'boQua') keHoach.capNhat.forEach(x => capNhatDaChon.add(x.ma));
            denBuoc(2);
            ve();
        } catch {
            thongBao('Không gửi được tệp lên máy chủ. Vui lòng thử lại.', 'loi');
        } finally {
            dangTai(false);
        }
    }
    nut.tiepTuc.addEventListener('click', guiTep);
    form.addEventListener('submit', e => { e.preventDefault(); guiTep(); }, true);

    async function docJson(phanHoi) {
        if (phanHoi.redirected && /DangNhap/i.test(phanHoi.url)) return { thanhCong: false, thongBao: 'Phiên đăng nhập đã hết, vui lòng đăng nhập lại.' };
        if (!phanHoi.ok) return { thanhCong: false, thongBao: phanHoi.status === 413 ? 'Tệp quá lớn.' : 'Máy chủ không xử lý được yêu cầu (mã ' + phanHoi.status + ').' };
        try { return await phanHoi.json(); } catch { return { thanhCong: false, thongBao: 'Máy chủ trả dữ liệu không hợp lệ.' }; }
    }

    // ----- Bước 2: vẽ thống kê, phần cần chọn, bộ lọc và bảng kéo ngang -----
    const TEN_TT = { moi: 'Thêm mới', capNhat: 'Cập nhật', khongDoi: 'Không đổi', loi: 'Không hợp lệ', boQua: 'Bỏ qua' };
    const TEN_CHE_DO = { capNhat: 'Cập nhật', ghiDe: 'Ghi đè', boQua: 'Bỏ qua' };
    const laGhiDe = () => keHoach?.cheDo === 'ghiDe';
    // Nhãn món đã có sẽ được sửa: "Ghi đè" khi chọn chế độ Ghi đè, còn lại "Cập nhật".
    const tenSua = () => laGhiDe() ? 'Ghi đè' : 'Cập nhật';
    const nhanTt = tt => tt === 'capNhat' ? `<span class="ntd-nhan ${laGhiDe() ? 'ghiDe' : tt}">${tenSua()}</span>` : `<span class="ntd-nhan ${tt}">${TEN_TT[tt]}</span>`;

    // Hiện giải thích của chế độ đang chọn ở bước 1.
    function veGiaiThich() {
        const v = form.querySelector('input[name=khiTrung]:checked')?.value;
        form.querySelectorAll('[data-ntd-giai-thich]').forEach(li => li.classList.toggle('dang-chon', li.dataset.ntdGiaiThich === v));
    }
    form.addEventListener('change', e => { if (e.target.name === 'khiTrung') veGiaiThich(); });

    function trangThaiHien(d) {
        return d.trangThai === 'capNhat' && !capNhatDaChon.has(d.ma) ? 'boQua' : d.trangThai;
    }

    function ve() {
        const kh = keHoach;
        kh.chonLoai.forEach(x => { if (!(x.khoa in luaChon.loai)) luaChon.loai[x.khoa] = x.goiY; });
        kh.chonNhom.forEach(x => { if (!(x.khoa in luaChon.nhom)) luaChon.nhom[x.khoa] = x.goiY; });
        const tong = kh.soMonHopLe + kh.soMonLoi;
        $('[data-ntd-thong-ke]').innerHTML =
            `<span class="ntd-so-hop-le"><b>${kh.soMonHopLe}</b>/${tong} món hợp lệ.</span>` +
            `<span class="ntd-so-loi"><b>${kh.soMonLoi}</b>/${tong} không hợp lệ.</span>` +
            `<span class="ntd-che-do-nhan">Khi trùng: <b class="ntd-nhan ${kh.cheDo === 'capNhat' ? 'capNhat' : kh.cheDo}">${TEN_CHE_DO[kh.cheDo] || 'Cập nhật'}</b></span>` +
            `<span class="ntd-nguon">${bt('scroll-text')} ${esc(kh.tenFile)} · ${esc(String(kh.dinhDang).toUpperCase())} · trang “${esc(kh.tenTrang)}” · ${kh.soDongDoc} dòng</span>`;

        // Loại / nhóm lạ: thanh nhỏ phía trên bảng.
        let chon = '';
        kh.chonLoai.forEach(x => {
            chon += `<div class="ntd-dong-chon">${bt('circle-alert')}<span>Loại <b>“${esc(x.giaTri)}”</b> hệ thống chưa có (dòng ${x.cacDong.join(', ')}) → ghi nhận thành</span>
                <select data-ntd-chon-loai="${esc(x.khoa)}">${kh.dsLoai.map(l => `<option ${l === luaChon.loai[x.khoa] ? 'selected' : ''}>${esc(l)}</option>`).join('')}</select></div>`;
        });
        kh.chonNhom.forEach(x => {
            const hienTai = luaChon.nhom[x.khoa] ?? '';
            chon += `<div class="ntd-dong-chon">${bt('circle-alert')}<span>Nhóm <b>“${esc(x.ten)}”</b> (${x.soMon} món): ${esc(x.lyDo)} →</span>
                <select data-ntd-chon-nhom="${esc(x.khoa)}"><option value="" ${hienTai === '' ? 'selected' : ''}>＋ Tạo nhóm mới “${esc(x.ten)}”</option>
                ${kh.dsNhom.map(n => `<option value="${esc(n)}" ${n === hienTai ? 'selected' : ''}>Gộp vào nhóm “${esc(n)}”</option>`).join('')}</select></div>`;
        });
        $('[data-ntd-can-chon]').innerHTML = chon;
        $('[data-ntd-tai-loi]').hidden = kh.soMonLoi === 0;
        veLuoi();
        capNhatTomTat();
    }

    function veLoc() {
        const dem = { tatCa: 0, moi: 0, capNhat: 0, boQua: 0, khongDoi: 0, loi: 0, ghiChu: 0 };
        keHoach.dong.forEach(d => { dem.tatCa++; dem[trangThaiHien(d)]++; if (d.ghiChu.length && d.trangThai !== 'loi') dem.ghiChu++; });
        const the = (khoa, chu) => `<button type="button" class="ntd-the ${khoa} ${boLoc === khoa ? 'dang-chon' : ''}" data-ntd-loc-theo="${khoa}" ${dem[khoa] || khoa === 'tatCa' ? '' : 'disabled'}>${chu} <b>${dem[khoa]}</b></button>`;
        $('[data-ntd-loc]').innerHTML = the('tatCa', 'Tất cả dòng') + the('moi', 'Thêm mới') + the('capNhat', tenSua()) + the('boQua', 'Bỏ qua')
            + the('khongDoi', 'Không đổi') + the('loi', 'Không hợp lệ') + the('ghiChu', 'Có cảnh báo');
    }

    function veLuoi() {
        veLoc();
        const kh = keHoach;
        const dsDong = kh.dong.filter(d => boLoc === 'tatCa' || (boLoc === 'ghiChu' ? d.ghiChu.length && d.trangThai !== 'loi' : trangThaiHien(d) === boLoc));
        let html = `<table class="ntd-bang-keo"><thead><tr><th class="cd c0">Dòng</th><th class="cd c1">Trạng thái</th><th class="cd c2">Mã món</th>`;
        kh.cot.forEach(c => { html += `<th class="${c.canPhai ? 'so' : ''}">${esc(c.tieuDe)}</th>`; });
        html += `<th class="ntd-cot-ghi-chu">Nguyên nhân / Ghi chú</th></tr></thead><tbody>`;
        if (!dsDong.length) html += `<tr><td class="ntd-trong-bang" colspan="${kh.cot.length + 4}">Không có dòng nào.</td></tr>`;
        dsDong.forEach(d => {
            const tt = trangThaiHien(d);
            let oTt;
            if (d.laChiTiet) oTt = `<span class="ntd-chi-tiet">↳ chi tiết</span>`;
            // Chế độ Bỏ qua: món đã có không được sửa nên không có ô tick.
            else if (d.trangThai === 'capNhat' && keHoach.cheDo !== 'boQua') oTt = `<label class="ntd-tick"><input type="checkbox" data-ntd-cap-nhat="${esc(d.ma)}" ${capNhatDaChon.has(d.ma) ? 'checked' : ''}/>${nhanTt(tt)}</label>`;
            else oTt = nhanTt(tt);
            const matDl = d.matDinhLuong && tt === 'capNhat';
            html += `<tr class="tt-${tt}${d.laChiTiet ? ' chi-tiet' : ''}${matDl ? ' ntd-mat-dinh-luong' : ''}" ${matDl ? 'title="Ghi đè sẽ bỏ định lượng NVL đang có nhưng không có trong tệp"' : ''}><td class="cd c0 so">${d.soDong}</td><td class="cd c1">${oTt}</td><td class="cd c2 ${d.loi.MA ? 'o-loi' : ''}" ${d.loi.MA ? `title="${esc(d.loi.MA)}"` : ''}>${esc(d.ma)}</td>`;
            kh.cot.forEach(c => {
                const gt = d.gt[c.ma] ?? '';
                const loi = d.loi[c.ma], doi = d.doi[c.ma];
                const lop = [c.canPhai ? 'so' : '', loi ? 'o-loi' : '', doi && tt === 'capNhat' ? 'o-doi' : ''].filter(Boolean).join(' ');
                const tieuDe = loi || (doi ? `Thay đổi: ${doi}` : (gt.length > 28 ? gt : ''));
                html += `<td class="${lop}" ${tieuDe ? `title="${esc(tieuDe)}"` : ''}>${esc(gt)}</td>`;
            });
            const ghiChu = [...(tt === 'capNhat' ? d.moTaDoi || [] : []), ...d.ghiChu].join(' • ');
            html += `<td class="ntd-cot-ghi-chu ${d.trangThai === 'loi' ? 'chu-loi' : ''}" ${ghiChu ? `title="${esc(ghiChu)}"` : ''}>${esc(ghiChu)}</td></tr>`;
        });
        html += `</tbody></table>`;
        const luoi = $('[data-ntd-luoi]');
        const viTri = [luoi.scrollLeft, luoi.scrollTop];
        luoi.innerHTML = html;
        // Cột đứng yên: vị trí bên trái tính theo bề rộng thật của các cột trước (nội dung có thể làm cột rộng hơn dự kiến).
        const dau = luoi.querySelector('thead tr');
        if (dau) {
            const w0 = dau.cells[0].offsetWidth, w1 = dau.cells[1].offsetWidth;
            luoi.querySelectorAll('.c1').forEach(o => { o.style.left = w0 + 'px'; });
            luoi.querySelectorAll('.c2').forEach(o => { o.style.left = (w0 + w1) + 'px'; });
        }
        [luoi.scrollLeft, luoi.scrollTop] = viTri;
    }

    function soCapNhatChon() { return keHoach.capNhat.filter(x => capNhatDaChon.has(x.ma)).length; }

    function capNhatTomTat() {
        const kh = keHoach;
        const soNhomMoi = kh.chonNhom.filter(x => (luaChon.nhom[x.khoa] ?? '') === '').length;
        const soCn = soCapNhatChon();
        tomTat.textContent = `Sẽ thêm ${kh.moi.length} món, ${tenSua().toLowerCase()} ${soCn} món` + (soNhomMoi ? `, tạo ${soNhomMoi} nhóm mới` : '') +
            (kh.soMonLoi ? `; bỏ qua ${kh.soMonLoi} không hợp lệ.` : '.');
        nut.thucHien.disabled = kh.moi.length + soCn === 0;
    }

    const chuoiLuaChon = () => JSON.stringify({ cheDo: keHoach?.cheDo || 'capNhat', capNhat: [...capNhatDaChon], loai: luaChon.loai, nhom: luaChon.nhom });

    hop.addEventListener('click', e => {
        const loc = e.target.closest('[data-ntd-loc-theo]');
        if (loc) { boLoc = loc.dataset.ntdLocTheo; veLuoi(); return; }
        const linkLoi = e.target.closest('[data-ntd-link-loi]');
        if (linkLoi && keHoach) {
            e.preventDefault();
            window.location.href = `${url.fileLoi}?token=${encodeURIComponent(keHoach.token)}&luaChon=${encodeURIComponent(chuoiLuaChon())}`;
        }
    });

    hop.addEventListener('change', async e => {
        const o = e.target;
        if (o.matches('[data-ntd-cap-nhat]')) {
            if (o.checked) capNhatDaChon.add(o.dataset.ntdCapNhat); else capNhatDaChon.delete(o.dataset.ntdCapNhat);
            veLuoi(); capNhatTomTat();
            return;
        }
        // Đổi loại/nhóm có thể đổi kết quả kiểm tra (ví dụ loại không có định lượng) nên tính lại ở máy chủ.
        if (o.matches('[data-ntd-chon-loai]')) luaChon.loai[o.dataset.ntdChonLoai] = o.value;
        else if (o.matches('[data-ntd-chon-nhom]')) luaChon.nhom[o.dataset.ntdChonNhom] = o.value;
        else return;
        await gui(url.tinhLai, false);
    });

    async function gui(dich, laLuu) {
        const du = new FormData();
        du.append('__RequestVerificationToken', token());
        du.append('token', keHoach.token);
        du.append('luaChon', chuoiLuaChon());
        dangTai(true, laLuu ? 'Đang nhập khẩu thực đơn...' : 'Đang kiểm tra lại...');
        try {
            const kq = await docJson(await fetch(dich, { method: 'POST', body: du, headers: { 'X-Requested-With': 'XMLHttpRequest' } }));
            if (kq.hetHan) { thongBao(kq.thongBao, 'loi'); datLai(); return; }
            if (laLuu && kq.thanhCong) { daLuu = true; veKetQua(kq); denBuoc(3); return; }
            if (kq.keHoach) { keHoach = kq.keHoach; ve(); }
            if (!kq.thanhCong) thongBao(kq.thongBao || 'Không xử lý được yêu cầu.', 'loi');
        } catch {
            thongBao('Mất kết nối với máy chủ. Vui lòng thử lại.', 'loi');
        } finally {
            dangTai(false);
        }
    }

    nut.thucHien.addEventListener('click', () => {
        if (!keHoach || nut.thucHien.disabled) return;
        const soCn = soCapNhatChon();
        const soNhomMoi = keHoach.chonNhom.filter(x => (luaChon.nhom[x.khoa] ?? '') === '').length;
        const soMatDl = keHoach.capNhat.filter(x => x.matDinhLuong && capNhatDaChon.has(x.ma)).length;
        const noiDung = `Nhập khẩu vào thực đơn (chế độ ${TEN_CHE_DO[keHoach.cheDo] || 'Cập nhật'} khi trùng): thêm ${keHoach.moi.length} món mới, ${tenSua().toLowerCase()} ${soCn} món` +
            (soMatDl ? `; ${soMatDl} món sẽ bị bỏ bớt định lượng NVL không có trong tệp` : '') +
            (soNhomMoi ? `, tạo ${soNhomMoi} nhóm mới` : '') + (keHoach.soMonLoi ? `; bỏ qua ${keHoach.soMonLoi} không hợp lệ` : '') + '. Bạn có chắc chắn?';
        const lam = () => gui(url.xacNhan, true);
        if (typeof window.moXacNhanNghiepVu === 'function') window.moXacNhanNghiepVu(noiDung, lam); else lam();
    });

    // ----- Bước 3: kết quả -----
    function veKetQua(kq) {
        const the = (lop, bieuTuong, so, chu) => `<div class="ntd-kq ${lop}">${bt(bieuTuong, 'lon')}<b>${so}</b><span>${chu}</span></div>`;
        $('[data-ntd-ket-qua]').innerHTML =
            `<p class="ntd-kq-dong">${bt('circle-check')} ${esc(kq.thongBao)}</p>
             <div class="ntd-kq-luoi">
                ${the('moi', 'plus', kq.soMoi, 'món đã thêm mới')}
                ${the('cap-nhat', 'pencil', kq.soCapNhat, laGhiDe() ? 'món đã ghi đè' : 'món đã cập nhật')}
                ${the('bo-qua', 'minus', kq.soBoQua, 'món bỏ qua (đã có, không cập nhật hoặc không đổi)')}
                ${the('loi', 'circle-x', kq.soLoi, 'không hợp lệ, không được nhập')}
             </div>` +
            (kq.soNhomMoi ? `<p class="ntd-ghi-chu">Đã tạo ${kq.soNhomMoi} nhóm mới tại Danh mục › Nhóm món.</p>` : '') +
            (kq.coFileLoi ? `<p class="ntd-tai-loi">Tải về tập tin chứa các món nhập khẩu không thành công <a data-ntd-link-loi>${bt('cloud-download')} tại đây</a> <span>Sửa theo cột “Nguyên nhân lỗi” rồi nhập lại tệp đó.</span></p>` : '') +
            `<p class="ntd-ghi-chu">Bấm Đóng để xem thực đơn đã cập nhật.</p>`;
    }

    veGiaiThich();
    denBuoc(1);
})();
