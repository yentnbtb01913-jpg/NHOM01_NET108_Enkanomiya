/* ===========================================================================
   ENKANOMIYA - POPUP SƠ ĐỒ BÀN DÙNG CHUNG
   Ba chế độ:
   - "chon-ban": Lễ tân chọn một bàn trống cho khách, bấm Đồng ý để trả bàn về trang gọi.
   - "mo-order": Phục vụ nhấp đúp vào bàn để mở hoặc tạo Order.
   - "xem"     : Thu ngân, Quản lý chỉ xem tình trạng bàn.
   Dữ liệu lấy từ SoDo/TrangThai theo thời điểm cần xem (giờ khách đến hoặc hiện tại).
   ======================================================================== */
(() => {
    'use strict';

    const ID_POPUP = 'popup-so-do';
    let tuyChon = {};
    let dsBan = [];
    let khuDangChon = '';
    let banDangChon = null;

    const layHop = () => document.getElementById(ID_POPUP);
    const chon = ten => layHop()?.querySelector(`[data-${ten}]`);

    // Chống chèn mã HTML khi hiển thị tên khách hoặc ghi chú.
    function maHoa(giaTri) {
        return String(giaTri ?? '').replace(/[&<>"']/g, k => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[k]));
    }

    // Khóa nhóm khu vực, ví dụ "Tầng 1 · T1".
    const khoaKhu = ban => `Tầng ${ban.tang} · ${ban.khuVuc}`;

    // Danh sách bàn đang hiển thị theo khu vực đã chọn ở cột trái.
    const banTrongKhu = () => dsBan.filter(b => !khuDangChon || khoaKhu(b) === khuDangChon);

    // Vẽ cột trái: "Tất cả" và từng tầng/khu, kèm số bàn trống.
    function veKhuVuc() {
        const hop = chon('sd-khu');
        const nhom = new Map();
        dsBan.forEach(b => {
            const k = khoaKhu(b);
            if (!nhom.has(k)) nhom.set(k, []);
            nhom.get(k).push(b);
        });
        const mucKhu = (ten, nhan, ds) => {
            const trong = ds.filter(b => b.trangThai === 'trong').length;
            return `<button type="button" class="${ten === khuDangChon ? 'dang-chon' : ''}" data-sd-chon-khu="${maHoa(ten)}">
                <span>${maHoa(nhan)}</span><small>Trống ${trong}/${ds.length}</small></button>`;
        };
        hop.innerHTML = mucKhu('', 'Tất cả', dsBan) + [...nhom.entries()].map(([k, ds]) => mucKhu(k, k, ds)).join('');
    }

    // Dòng tóm tắt: số bàn trống, số ghế trống và số bàn vừa đủ chỗ cho đoàn khách.
    function veTomTat() {
        const ds = banTrongKhu();
        const trong = ds.filter(b => b.trangThai === 'trong');
        const ghe = trong.reduce((t, b) => t + b.soCho, 0);
        let noiDung = `<strong>Trống ${trong.length}/${ds.length} bàn</strong> – ${ghe} ghế`;
        if (tuyChon.soNguoi > 0) {
            const vua = trong.filter(b => b.soCho >= tuyChon.soNguoi).length;
            noiDung += ` · <span class="${vua ? 'du' : 'thieu'}">Phù hợp ${tuyChon.soNguoi} người: ${vua} bàn</span>`;
        }
        chon('sd-tom-tat').innerHTML = noiDung;
    }

    // Vẽ mặt bằng bàn; trên điện thoại CSS tự chuyển thành lưới để dễ chạm.
    function veMatBang() {
        const ds = banTrongKhu();
        const hop = chon('sd-mat-bang');
        if (!ds.length) {
            hop.innerHTML = '<p class="enka-sd-trong-rong">Khu vực này chưa có bàn.</p>';
            return;
        }
        // "Tất cả": các tầng dùng chung tọa độ nên hiện dạng lưới theo từng khu để không chồng bàn.
        hop.classList.toggle('luoi', !khuDangChon);
        if (!khuDangChon) {
            const nhom = new Map();
            ds.forEach(b => { const k = khoaKhu(b); if (!nhom.has(k)) nhom.set(k, []); nhom.get(k).push(b); });
            hop.innerHTML = [...nhom.entries()].map(([k, dsKhu]) =>
                `<section class="enka-sd-nhom"><h3>${maHoa(k)}</h3><div class="enka-sd-nhom-ban">${dsKhu.map(veBan).join('')}</div></section>`).join('');
            return;
        }
        hop.innerHTML = ds.map(veBan).join('');
    }

    // HTML của một bàn.
    function veBan(b) {
        const lop = [b.trangThai, b.hinhDang];
        if (banDangChon?.id === b.id) lop.push('dang-chon');
        if (tuyChon.soNguoi > 0 && b.trangThai === 'trong' && b.soCho >= tuyChon.soNguoi) lop.push('phu-hop');
        const nhan = { 'trong': 'Trống', 'dang-phuc-vu': 'Đang phục vụ', 'dat-truoc': 'Đã giữ' }[b.trangThai];
        return `<button type="button" class="enka-sd-ban ${lop.join(' ')}" role="option"
            aria-selected="${banDangChon?.id === b.id}" data-sd-ban="${b.id}"
            style="left:${Math.min(b.x, 90)}%;top:${Math.min(b.y, 86)}%"
            title="Bàn ${b.soBan} · ${b.soCho} chỗ · ${nhan}${b.ghiChu ? ' · ' + maHoa(b.ghiChu) : ''}">
            <span class="so">${b.soBan}</span><small>${b.soCho} chỗ</small></button>`;
    }

    // Hiện chi tiết một bàn ở dòng dưới mặt bằng.
    function hienChiTiet(ban) {
        const o = chon('sd-chi-tiet');
        if (!ban) { o.textContent = 'Rê chuột hoặc chạm vào bàn để xem chi tiết.'; return; }
        const nhan = { 'trong': 'Trống', 'dang-phuc-vu': 'Đang phục vụ', 'dat-truoc': 'Đã giữ cho khách đặt' }[ban.trangThai];
        o.innerHTML = `<strong>Bàn ${ban.soBan}</strong> · Tầng ${ban.tang} · ${maHoa(ban.khuVuc)} · ${ban.soCho} chỗ · ${nhan}`
            + (ban.ghiChu ? `<br><span>${maHoa(ban.ghiChu)}</span>` : '');
    }

    function veTatCa() {
        veKhuVuc();
        veTomTat();
        veMatBang();
        const nutDongY = chon('sd-dong-y');
        nutDongY.disabled = tuyChon.cheDo === 'chon-ban' && !banDangChon;
    }

    // Nạp trạng thái bàn từ máy chủ theo thời điểm và phiếu đang sửa.
    async function napDuLieu() {
        const thamSo = new URLSearchParams({ cheDo: tuyChon.cheDo });
        if (tuyChon.luc) thamSo.set('luc', tuyChon.luc);
        if (tuyChon.boQuaDatChoId) thamSo.set('boQuaDatChoId', tuyChon.boQuaDatChoId);
        chon('sd-tom-tat').textContent = 'Đang tải sơ đồ...';
        try {
            const phanHoi = await fetch(`/SoDo/TrangThai?${thamSo}`, { credentials: 'same-origin' });
            if (!phanHoi.ok) throw new Error(`mã ${phanHoi.status}`);
            const duLieu = await phanHoi.json();
            dsBan = duLieu.ban || [];
            banDangChon = dsBan.find(b => b.id === Number(tuyChon.banDangChon)) || null;
            // Bàn của chính phiếu đang sửa vẫn được chọn lại dù trạng thái không phải trống.
            if (banDangChon && banDangChon.trangThai !== 'trong') banDangChon = null;
            if (banDangChon) khuDangChon = khoaKhu(banDangChon);
            const quyTac = chon('sd-quy-tac');
            quyTac.hidden = tuyChon.cheDo !== 'chon-ban';
            quyTac.innerHTML = `Đang xem lúc <strong>${maHoa(duLieu.luc)}</strong>. Mỗi đặt chỗ giữ bàn `
                + `<strong>${duLieu.phutGiuBan} phút</strong> trước và sau giờ đến; bàn đang phục vụ chỉ tính bận `
                + `nếu giờ đến nằm trong ${duLieu.phutGiuBan} phút tới.`;
            veTatCa();
            hienChiTiet(banDangChon);
        } catch (loi) {
            chon('sd-tom-tat').textContent = `Không tải được sơ đồ bàn (${loi.message}).`;
        }
    }

    // Mở popup với tùy chọn của trang gọi.
    function mo(tuyChonMoi = {}) {
        const hop = layHop();
        if (!hop) return;
        tuyChon = { cheDo: 'xem', ...tuyChonMoi };
        khuDangChon = '';
        banDangChon = null;
        hop.dataset.cheDo = tuyChon.cheDo;
        hop.querySelector('.enka-popup-dau h2').textContent = tuyChon.tieuDe
            || (tuyChon.cheDo === 'chon-ban' ? 'Chọn bàn cho khách' : 'Sơ đồ bàn');
        chon('sd-dong-y').hidden = tuyChon.cheDo !== 'chon-ban';
        hop.querySelector('.enka-popup-chan [data-dong-popup]').textContent = tuyChon.cheDo === 'chon-ban' ? 'Hủy bỏ' : 'Đóng';
        hop.querySelectorAll('[data-sd-chi-le-tan],[data-sd-chi-chon-ban]').forEach(x => { x.hidden = tuyChon.cheDo !== 'chon-ban'; });
        if (window.EnkaPopup) window.EnkaPopup.mo(ID_POPUP); else hop.hidden = false;
        napDuLieu();
    }

    function dong() {
        if (window.EnkaPopup) window.EnkaPopup.dong(ID_POPUP); else layHop().hidden = true;
    }

    // Chọn bàn trong chế độ chon-ban; bàn bận chỉ hiện lý do, không cho chọn.
    function xuLyChonBan(ban) {
        hienChiTiet(ban);
        if (tuyChon.cheDo !== 'chon-ban') return;
        if (ban.trangThai !== 'trong') {
            window.EnkaUtil?.thongBao(`Bàn ${ban.soBan} không trống ở giờ này.`, 'loi');
            return;
        }
        banDangChon = banDangChon?.id === ban.id ? null : ban;
        veMatBang();
        chon('sd-dong-y').disabled = !banDangChon;
    }

    document.addEventListener('click', e => {
        const hop = layHop();
        if (!hop || hop.hidden || !hop.contains(e.target)) return;
        const nutKhu = e.target.closest('[data-sd-chon-khu]');
        if (nutKhu) { khuDangChon = nutKhu.dataset.sdChonKhu; veTatCa(); return; }
        const nutBan = e.target.closest('[data-sd-ban]');
        if (nutBan) { xuLyChonBan(dsBan.find(b => b.id === Number(nutBan.dataset.sdBan))); return; }
        if (e.target.closest('[data-sd-dong-y]') && banDangChon) {
            const ban = banDangChon;
            dong();
            tuyChon.khiDongY?.(ban);
        }
    });

    // Phục vụ: nhấp đúp vào bàn để mở hoặc tạo Order.
    document.addEventListener('dblclick', e => {
        const hop = layHop();
        if (!hop || hop.hidden || tuyChon.cheDo !== 'mo-order') return;
        const nutBan = e.target.closest('[data-sd-ban]');
        if (!nutBan) return;
        const ban = dsBan.find(b => b.id === Number(nutBan.dataset.sdBan));
        dong();
        tuyChon.khiMoOrder?.(ban);
    });

    // Rê chuột để xem nhanh chi tiết bàn.
    document.addEventListener('mouseover', e => {
        const nutBan = e.target.closest?.('#popup-so-do [data-sd-ban]');
        if (nutBan) hienChiTiet(dsBan.find(b => b.id === Number(nutBan.dataset.sdBan)));
    });

    window.EnkaSoDo = { mo, dong };
})();
