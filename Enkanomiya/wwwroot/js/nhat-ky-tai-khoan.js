/* ===========================================================================
   ENKANOMIYA - THIẾT LẬP HỆ THỐNG › NHẬT KÝ TÀI KHOẢN
   - Thẻ vai trò (Tất cả, Quản lý, Thu ngân...), kỳ, trạng thái, tìm kiếm; danh sách lấy từ /NhatKyTaiKhoan/DuLieu.
   - Bấm tên nhân viên (liên kết xanh) mở popup chi tiết /NhatKyTaiKhoan/ChiTiet: thông tin, tổng hợp, thiết bị,
     thẻ Lịch sử truy cập / Đăng nhập sai / Thay đổi tài khoản / Thao tác.
   ======================================================================== */
(() => {
    'use strict';
    const goc = document.querySelector('.nktk');
    if (!goc) return;
    const $ = (s, g = document) => g.querySelector(s);
    const $$ = (s, g = document) => [...g.querySelectorAll(s)];
    const thongBao = (n, l) => window.EnkaUtil?.thongBao(n, l);
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const tk = window.EnkaTimKiem;
    const hai = n => String(n).padStart(2, '0');
    const iso = d => `${d.getFullYear()}-${hai(d.getMonth() + 1)}-${hai(d.getDate())}`;
    const oKy = $('[data-nktk-ky]'), oTu = $('[data-nktk-tu]'), oDen = $('[data-nktk-den]');
    const oTrangThai = $('[data-nktk-trang-thai]'), oTim = $('[data-nktk-tim]');
    let duLieu = { nhanVien: [], khongXacDinh: [] }, theChon = '';

    function datKy() {
        const nay = new Date(), tu = new Date(nay);
        const v = oKy.value;
        if (v === 'tuychon') { oTu.disabled = oDen.disabled = false; return; }
        oTu.disabled = oDen.disabled = true;
        if (v === 'homnay') { /* hôm nay */ }
        else if (v === 'thang') tu.setDate(1);
        else tu.setDate(nay.getDate() - (Number(v) - 1));
        oTu.value = iso(tu); oDen.value = iso(nay);
    }
    oKy.addEventListener('change', () => { datKy(); if (oKy.value !== 'tuychon') layDuLieu(); });
    datKy();
    const dieuKien = () => `tuNgay=${encodeURIComponent(oTu.value)}&denNgay=${encodeURIComponent(oDen.value)}`;

    async function layDuLieu() {
        if (oTu.value && oDen.value && oTu.value > oDen.value) { thongBao('Từ ngày phải trước hoặc bằng Đến ngày.', 'loi'); return; }
        window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...');
        try {
            const ph = await fetch(`/NhatKyTaiKhoan/DuLieu?${dieuKien()}`, { headers: { Accept: 'application/json' }, credentials: 'same-origin' });
            if (!ph.ok) throw new Error(ph.status === 403 ? 'Bạn không có quyền xem nhật ký tài khoản.' : 'Không lấy được dữ liệu.');
            duLieu = await ph.json();
            ve();
        } catch (e) { thongBao(e.message, 'loi'); }
        finally { window.EnkaUtil?.anDangTai(); }
    }

    const khopNv = n => (!theChon || n.vaiTro.includes(theChon))
        && (oTrangThai.value === '' || String(Number(n.dangLamViec)) === oTrangThai.value)
        && (!oTim.value.trim() || [n.ma, n.ten, n.tenDangNhap].some(x => tk ? tk.khopTuKhoa(x, oTim.value) : x.toLowerCase().includes(oTim.value.toLowerCase())));

    function ve() {
        // Số đếm trên từng thẻ vai trò (theo trạng thái + tìm kiếm hiện tại).
        $$('[data-nktk-dem]').forEach(o => {
            const ma = o.dataset.nktkDem;
            o.textContent = ma === '?' ? duLieu.khongXacDinh.length
                : duLieu.nhanVien.filter(n => (!ma || n.vaiTro.includes(ma)) && (oTrangThai.value === '' || String(Number(n.dangLamViec)) === oTrangThai.value)).length;
        });
        const laLa = theChon === '?';
        $('[data-nktk-bang-nv]').hidden = laLa; $('[data-nktk-bang-la]').hidden = !laLa;
        let so = 0;
        if (laLa) {
            const ds = duLieu.khongXacDinh.filter(x => !oTim.value.trim() || (tk ? tk.khopTuKhoa(x.tenDangNhap, oTim.value) : x.tenDangNhap.includes(oTim.value)));
            so = ds.length;
            $('[data-nktk-than-la]').innerHTML = ds.map((x, i) => `<tr><td class="cot-stt">${i + 1}</td><td class="cot-ngay">${maHoa(x.thoiGian)}</td><td><b>${maHoa(x.tenDangNhap)}</b></td><td>${maHoa(x.ip)}</td><td>${maHoa(x.thietBi)}</td><td class="nktk-do">${maHoa(x.lyDo)}</td></tr>`).join('');
        } else {
            const ds = duLieu.nhanVien.filter(khopNv);
            so = ds.length;
            $('[data-nktk-than-nv]').innerHTML = ds.map((n, i) => `<tr class="${n.dangLamViec ? '' : 'nktk-ngung'}">
                <td class="cot-stt">${i + 1}</td><td class="cot-ma">${maHoa(n.ma)}</td>
                <td><button type="button" class="nktk-lien-ket" data-nktk-mo="${n.id}">${maHoa(n.ten)}</button>${n.dangHoatDong ? ' <span class="nktk-nhan dang">Đang hoạt động</span>' : ''}</td>
                <td>${maHoa(n.tenDangNhap)}</td><td>${maHoa(n.tenVaiTro)}</td><td class="cot-dt">${maHoa(n.dienThoai)}</td>
                <td class="cot-tt"><span class="nktk-nhan ${n.dangLamViec ? 'dung' : 'ngung'}">${n.dangLamViec ? 'Đang làm việc' : 'Ngừng làm việc'}</span></td>
                <td class="cot-ngay">${maHoa(n.lanCuoi) || '<span class="muted">Chưa đăng nhập</span>'}</td><td>${maHoa(n.thietBiCuoi)}</td>
                <td class="cot-so">${n.soDangNhap}</td><td class="cot-so ${n.soSai ? 'nktk-do' : ''}">${n.soSai}</td><td class="cot-so">${n.soThayDoi}</td><td class="cot-so">${maHoa(n.thoiGianSuDung)}</td></tr>`).join('');
        }
        $('[data-nktk-trong]').hidden = so > 0;
        $('[data-nktk-so-dong]').textContent = laLa ? `${so} lần đăng nhập sai` : `${so} nhân viên`;
        $('[data-nktk-ky-hien]').textContent = ` · Kỳ ${oTu.value.split('-').reverse().join('/')} – ${oDen.value.split('-').reverse().join('/')}`;
    }

    $$('[data-nktk-the]').forEach(b => b.addEventListener('click', () => {
        theChon = b.dataset.nktkThe;
        $$('[data-nktk-the]').forEach(x => x.setAttribute('aria-pressed', x === b ? 'true' : 'false'));
        ve();
    }));
    oTrangThai.addEventListener('change', ve);
    oTim.addEventListener('input', ve);
    $('[data-nktk-lay]').addEventListener('click', layDuLieu);
    $('[data-nktk-nap]').addEventListener('click', layDuLieu);
    $('[data-nktk-xuat]').addEventListener('click', () => { window.location.href = `/NhatKyTaiKhoan/XuatExcel?${dieuKien()}`; });

    // ===================== POPUP CHI TIẾT =====================
    const hop = $('[data-nktk-ct]');
    let ct = null, tabChon = 'phien';
    $('[data-nktk-than-nv]').addEventListener('click', e => {
        const b = e.target.closest('[data-nktk-mo]');
        if (b) moChiTiet(Number(b.dataset.nktkMo));
    });

    async function moChiTiet(id) {
        const n = duLieu.nhanVien.find(x => x.id === id);
        $('#tieu-de-hop-nktk').textContent = `Nhật ký tài khoản: ${n ? `${n.ten} (${n.ma})` : ''}`;
        $('[data-nktk-ct-tai]', hop).hidden = false; $('[data-nktk-ct-noi-dung]', hop).hidden = true;
        window.EnkaPopup.mo('hop-nktk');
        try {
            const ph = await fetch(`/NhatKyTaiKhoan/ChiTiet/${id}?${dieuKien()}`, { headers: { Accept: 'application/json' }, credentials: 'same-origin' });
            const kq = await ph.json().catch(() => ({}));
            if (!ph.ok) throw new Error(kq.thongBao || 'Không lấy được chi tiết.');
            ct = kq; tabChon = 'phien';
            veChiTiet();
        } catch (e) { $('[data-nktk-ct-tai]', hop).textContent = e.message; thongBao(e.message, 'loi'); }
    }

    function veChiTiet() {
        const t = ct.thongTin, g = ct.tongHop;
        const muc = (nhan, gt) => `<div><dt>${nhan}</dt><dd>${gt || '<span class="muted">—</span>'}</dd></div>`;
        $('[data-nktk-ct-tt]', hop).innerHTML = [
            muc('Mã nhân viên', maHoa(t.ma)), muc('Họ tên', `<b>${maHoa(t.ten)}</b>`), muc('Tên đăng nhập', maHoa(t.tenDangNhap)),
            muc('Vai trò', maHoa(t.vaiTro)), muc('Trạng thái', `<span class="nktk-nhan ${t.dangLamViec ? 'dung' : 'ngung'}">${t.dangLamViec ? 'Đang làm việc' : 'Ngừng làm việc'}</span>`),
            muc('Giới tính', maHoa(t.gioiTinh)), muc('Ngày sinh', maHoa(t.ngaySinh)), muc('Điện thoại', maHoa(t.dienThoai)), muc('Email', maHoa(t.email)),
            muc('Địa chỉ', maHoa(t.diaChi)), muc('Hồ sơ cập nhật lúc', maHoa(t.capNhatLuc))
        ].join('');
        const the = (nhan, gt, lop = '') => `<div class="nktk-the-so ${lop}"><span>${nhan}</span><b>${gt}</b></div>`;
        $('[data-nktk-ct-tong]', hop).innerHTML = [
            the('Số lần đăng nhập', g.soDangNhap), the('Tổng thời gian sử dụng', maHoa(g.thoiGianSuDung)),
            the('Trung bình mỗi phiên', maHoa(g.trungBinhPhien) || '—'), the('Đăng nhập sai', g.soSai, g.soSai ? 'do' : ''),
            the('Thay đổi tài khoản', g.soThayDoi), the('Số địa chỉ IP', g.soIp),
            the('Lần đăng nhập gần nhất', maHoa(g.lanCuoi) || '—'), the('Hiện tại', g.dangHoatDong ? 'Đang hoạt động' : 'Không trực tuyến', g.dangHoatDong ? 'xanh' : '')
        ].join('');
        $('[data-nktk-ct-thiet-bi]', hop).innerHTML = ct.thietBi.length
            ? `<span class="nktk-ct-nhan">Thiết bị đã dùng:</span> ` + ct.thietBi.map(x => `<span class="nktk-chip" title="Lần cuối ${maHoa(x.lanCuoi)}">${maHoa(x.ten)} <b>×${x.soLan}</b></span>`).join('')
            : '';
        $('[data-nktk-ct-dem="phien"]', hop).textContent = `(${ct.phien.length})`;
        $('[data-nktk-ct-dem="sai"]', hop).textContent = `(${ct.sai.length})`;
        $('[data-nktk-ct-dem="thayDoi"]', hop).textContent = `(${ct.thayDoi.length})`;
        $('[data-nktk-ct-dem="thaoTac"]', hop).textContent = `(${ct.thaoTac.length})`;
        $('[data-nktk-ct-ky]').textContent = `Kỳ ${ct.tu} – ${ct.den}`;
        veBangChiTiet();
        $('[data-nktk-ct-tai]', hop).hidden = true; $('[data-nktk-ct-noi-dung]', hop).hidden = false;
    }

    function veBangChiTiet() {
        $$('[data-nktk-ct-tab]', hop).forEach(b => b.setAttribute('aria-selected', b.dataset.nktkCtTab === tabChon ? 'true' : 'false'));
        const bang = (cot, dong) => dong.length
            ? `<table class="enka-bang nktk-bang-ct"><thead><tr><th class="cot-stt">STT</th>${cot.map(c => `<th>${c}</th>`).join('')}</tr></thead><tbody>${dong.map((d, i) => `<tr><td class="cot-stt">${i + 1}</td>${d.map(o => `<td>${o}</td>`).join('')}</tr>`).join('')}</tbody></table>`
            : '<p class="nktk-trong">Không có dữ liệu trong kỳ.</p>';
        let html = '';
        if (tabChon === 'phien') {
            const lop = s => s === 'Đang hoạt động' ? 'dang' : s === 'Đăng xuất' ? 'dung' : 'canh';
            html = bang(['Đăng nhập lúc', 'Đăng xuất / hoạt động cuối', 'Thời lượng', 'Kết thúc', 'Địa chỉ IP', 'Thiết bị', 'Trình duyệt', 'Hệ điều hành', 'Ghi nhớ', 'Vai trò khi đăng nhập'],
                ct.phien.map(p => [maHoa(p.batDau), maHoa(p.ketThuc || p.hoatDongCuoi), maHoa(p.thoiLuong), `<span class="nktk-nhan ${lop(p.trangThai)}">${maHoa(p.trangThai)}</span>`,
                    maHoa(p.ip), maHoa(p.thietBi), `<span title="${maHoa(p.userAgent)}">${maHoa(p.trinhDuyet)}</span>`, maHoa(p.heDieuHanh), p.ghiNho ? 'Có' : 'Không', maHoa(p.vaiTro.replace(/^Vai trò: /, ''))]));
        } else if (tabChon === 'sai') {
            html = bang(['Thời gian', 'Lý do', 'Địa chỉ IP', 'Thiết bị', 'Trình duyệt', 'Hệ điều hành'],
                ct.sai.map(s => [maHoa(s.thoiGian), `<span class="nktk-do">${maHoa(s.lyDo)}</span>`, maHoa(s.ip), maHoa(s.thietBi), maHoa(s.trinhDuyet), maHoa(s.heDieuHanh)]));
        } else if (tabChon === 'thayDoi') {
            html = bang(['Thời gian', 'Sự kiện', 'Chi tiết', 'Người thực hiện', 'IP người thực hiện', 'Thiết bị người thực hiện'],
                ct.thayDoi.map(s => [maHoa(s.thoiGian), `<b>${maHoa(s.suKien)}</b>`, maHoa(s.chiTiet), maHoa(s.nguoiThucHien), maHoa(s.ip), maHoa(s.thietBi)]));
        } else {
            html = bang(['Thời gian', 'Chức năng', 'Nội dung'], ct.thaoTac.map(s => [maHoa(s.thoiGian), maHoa(s.chucNang), maHoa(s.noiDung)]));
        }
        $('[data-nktk-ct-bang]', hop).innerHTML = html;
    }
    $$('[data-nktk-ct-tab]', hop).forEach(b => b.addEventListener('click', () => { tabChon = b.dataset.nktkCtTab; if (ct) veBangChiTiet(); }));

    layDuLieu();
})();
