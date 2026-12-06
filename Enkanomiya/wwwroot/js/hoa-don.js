/* ===========================================================================
   ENKANOMIYA - QUẢN LÝ BÁN HÀNG › HÓA ĐƠN (Lab 6 – Bài 1)
   - Lưới: lọc theo cột, phân trang, chọn dòng bật Xem chi tiết / In / Hủy; nháy đúp để xem chi tiết.
   - Popup chi tiết: món, số lượng, đơn giá, thành tiền, tổng tiền, nhân viên, ngày tạo đơn.
   - Hủy: nhập lý do (bắt buộc) → popup xác nhận chung (data-confirm) → gửi máy chủ.
   ======================================================================== */
(() => {
    'use strict';
    const bang = document.getElementById('bang-hd');
    if (!bang) return;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const ds = JSON.parse(document.getElementById('du-lieu-hd')?.textContent || '[]');
    const banGhi = tr => ds.find(x => x.id === Number(tr?.dataset.id));
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = n => vn.format(Number(n) || 0) + ' đ';
    const DA_HUY = 'Đã hủy';

    // ===================== LƯỚI =====================
    const nut = { xem: document.querySelector('[data-hd-xem]'), inHd: document.querySelector('[data-hd-in]'), huy: document.querySelector('[data-hd-huy]') };
    const luoi = window.EnkaLuoiDanhMuc.gan({
        bang, chanPhanTrang: document.querySelector('[data-hd-phan-trang]'), trong: document.querySelector('.nvl-khong-ket-qua'),
        donVi: 'hóa đơn',
        khiChon: tr => {
            const b = banGhi(tr);
            nut.xem.disabled = !b;
            nut.inHd.disabled = !b || b.trangThai !== 'Đã thanh toán';
            nut.huy.disabled = !b || b.trangThai !== 'Đã thanh toán';
        },
        khiMo: tr => moChiTiet(banGhi(tr)),
        khiNap: napLai
    });
    function napLai() { window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'); location.reload(); }
    document.querySelector('[data-hd-nap]').addEventListener('click', napLai);
    document.querySelector('[data-hd-loc]').addEventListener('submit', () => window.EnkaUtil?.hienThiDangTai('Đang lấy dữ liệu...'));
    nut.xem.addEventListener('click', () => moChiTiet(banGhi(luoi.dongChon())));
    nut.inHd.addEventListener('click', () => inHoaDon(banGhi(luoi.dongChon())));
    nut.huy.addEventListener('click', () => moHuy(banGhi(luoi.dongChon())));

    // In: dùng lại phiếu in hóa đơn của Thu ngân (Quản lý có quyền xem).
    function inHoaDon(b) {
        if (!b) return;
        if (b.trangThai !== 'Đã thanh toán') { thongBao('Chỉ in được hóa đơn đã thanh toán.', 'loi'); return; }
        window.open(`/ThuNgan/InHoaDon/${b.donId}`, '_blank', 'noopener');
    }

    // ===================== POPUP CHI TIẾT =====================
    const hopCt = document.getElementById('hop-chi-tiet-hd');
    let dangXem = null;
    function moChiTiet(b) {
        if (!b) return;
        dangXem = b;
        document.getElementById('tieu-de-hop-chi-tiet-hd').textContent = `Chi tiết hóa đơn ${b.so}`;
        const giaTri = {
            ...b, soNguoi: b.soNguoi + ' người', khach: b.khach, phuongThuc: b.phuongThuc || '—',
            tienHang: tien(b.tienHang), giamGia: tien(b.giamGia), phiDichVu: tien(b.phiDichVu), thue: tien(b.thue),
            tienCoc: tien(b.tienCoc), phaiThu: tien(b.phaiThu), daThu: tien(b.daThu)
        };
        hopCt.querySelectorAll('[data-hd-o]').forEach(o => { o.textContent = giaTri[o.dataset.hdO] || '—'; });
        hopCt.querySelector('[data-hd-o="trangThai"]').className = b.trangThai === DA_HUY ? 'hd-chu-huy' : '';
        const huyTt = hopCt.querySelector('[data-hd-huy-thong-tin]');
        huyTt.hidden = b.trangThai !== DA_HUY;
        huyTt.innerHTML = b.trangThai === DA_HUY ? `Đã hủy lúc <b>${esc(b.huyLuc)}</b> bởi <b>${esc(b.nguoiHuy || 'không rõ')}</b>. Lý do: ${esc(b.lyDoHuy)}` : '';
        hopCt.querySelector('[data-hd-mon]').innerHTML = b.mon.length
            ? b.mon.map((m, i) => `<tr><td>${i + 1}</td><td>${esc(m.ten)}${m.ghiChu ? `<small>${esc(m.ghiChu)}</small>` : ''}</td><td>${esc(m.donVi)}</td>
                <td class="so">${vn.format(m.soLuong)}</td><td class="so">${vn.format(m.donGia)}</td><td class="so"><b>${vn.format(m.thanhTien)}</b></td></tr>`).join('')
            : '<tr><td colspan="6" class="hd-trong">Hóa đơn không có món tính tiền.</td></tr>';
        hopCt.querySelector('[data-hd-popup-in]').hidden = b.trangThai !== 'Đã thanh toán';
        hopCt.querySelector('[data-hd-popup-huy]').hidden = b.trangThai !== 'Đã thanh toán';
        window.EnkaPopup.mo('hop-chi-tiet-hd');
    }
    hopCt.querySelector('[data-hd-popup-in]').addEventListener('click', () => inHoaDon(dangXem));
    hopCt.querySelector('[data-hd-popup-huy]').addEventListener('click', () => { const b = dangXem; window.EnkaPopup.dong('hop-chi-tiet-hd'); moHuy(b); });

    // ===================== HỦY HÓA ĐƠN =====================
    const hopHuy = document.getElementById('hop-huy-hd');
    const oLyDo = document.getElementById('hd-ly-do-huy');
    let dangHuy = null;
    function moHuy(b) {
        if (!b) return;
        if (b.trangThai !== 'Đã thanh toán') { thongBao(b.trangThai === DA_HUY ? `${b.so} đã được hủy trước đó.` : 'Chỉ hủy được hóa đơn đã thanh toán.', 'loi'); return; }
        dangHuy = b;
        hopHuy.querySelector('[data-hd-huy-so]').textContent = `${b.so} (order ${b.order})`;
        hopHuy.querySelector('[data-hd-huy-tien]').textContent = tien(b.phaiThu);
        oLyDo.value = '';
        oLyDo.classList.remove('co-loi');
        window.EnkaPopup.mo('hop-huy-hd');
        oLyDo.focus();
    }
    oLyDo.addEventListener('input', () => { if (oLyDo.value.trim().length >= 5) oLyDo.classList.remove('co-loi'); });
    hopHuy.querySelector('[data-hd-xac-nhan-huy]').addEventListener('click', () => {
        const lyDo = oLyDo.value.trim();
        if (lyDo.length < 5) { oLyDo.classList.add('co-loi'); oLyDo.focus(); thongBao('Vui lòng nhập lý do hủy (ít nhất 5 ký tự).', 'loi'); return; }
        const f = document.getElementById('form-huy-hd');
        f.elements.id.value = dangHuy.id;
        f.elements.lyDo.value = lyDo;
        f.dataset.confirm = `Hủy hóa đơn ${dangHuy.so} (${tien(dangHuy.phaiThu)})? Hóa đơn sẽ không còn tính vào doanh thu; nếu hóa đơn đã xuất kho bán hàng, nguyên vật liệu sẽ được nhập lại kho bằng phiếu nhập tự sinh.`;
        window.EnkaPopup.dong('hop-huy-hd');
        f.requestSubmit();
    });
})();
