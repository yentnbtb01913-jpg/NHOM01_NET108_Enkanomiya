/* ===========================================================================
   ENKANOMIYA - UTIL › POPUP CHỨNG TỪ (dùng chung)
   EnkaChungTu.moHoaDon(hoaDonId)  : hóa đơn bán hàng chi tiết (số, ngày, giờ vào - thanh toán, thu ngân, bàn,
                                     khách, danh sách món, tổng tiền, khách trả theo từng phương thức).
   EnkaChungTu.moPhieuThu(thuTienId): phiếu thu / chi tiền đặt cọc.
   Cần trên trang: popup khung chuẩn id "hop-chung-tu-tien-gui" (hoặc truyền idPopup khi khởi tạo) chứa
   [data-ct-than] và nút [data-ct-xuat]. Dữ liệu lấy từ /TienGui/HoaDon và /TienGui/PhieuThu.
   ======================================================================== */
(() => {
    'use strict';

    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = s => vn.format(Number(s) || 0);
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const hai = n => String(n).padStart(2, '0');
    const ngay = s => { if (!s) return ''; const d = new Date(s); return `${hai(d.getDate())}/${hai(d.getMonth() + 1)}/${d.getFullYear()}`; };
    const gio = s => { if (!s) return '--:--'; const d = new Date(s); return `${hai(d.getHours())}:${hai(d.getMinutes())}`; };
    const ngayGio = s => s ? `${ngay(s)} ${gio(s)}` : '';
    let idPopup = 'hop-chung-tu-tien-gui';
    let lanTai = 0;

    const popup = () => document.getElementById(idPopup);
    const than = () => popup()?.querySelector('[data-ct-than]');
    const nutXuat = () => popup()?.querySelector('[data-ct-xuat]');

    function datTieuDe(chu) {
        const h = document.getElementById('tieu-de-' + idPopup);
        if (h) h.textContent = chu;
    }

    async function tai(url, tieuDe) {
        const lan = ++lanTai;
        datTieuDe(tieuDe);
        than().innerHTML = '<p class="ct-dang-tai">Đang tải chứng từ...</p>';
        nutXuat().hidden = true;
        window.EnkaPopup.mo(idPopup);
        try {
            const ph = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const dl = await ph.json().catch(() => ({}));
            if (!ph.ok) throw new Error(dl.thongBao || 'Không tải được chứng từ.');
            return lan === lanTai ? dl : null;
        } catch (loi) {
            if (lan === lanTai) than().innerHTML = `<p class="ct-loi">${maHoa(loi.message)}</p>`;
            return null;
        }
    }

    const dongTT = (nhan, giaTri, lop = '') => `<div class="ct-dong-tong ${lop}"><span>${nhan}</span><strong>${giaTri}</strong></div>`;

    async function moHoaDon(id) {
        const hd = await tai(`/TienGui/HoaDon?id=${encodeURIComponent(id)}`, 'Hóa đơn');
        if (!hd) return;
        datTieuDe(`Hóa đơn ${hd.so}`);
        const dong = hd.dong.map(d => `<tr><td class="cot-stt">${d.stt}</td><td>${maHoa(d.ten)}${d.ghiChu ? `<small>${maHoa(d.ghiChu)}</small>` : ''}</td>
            <td class="cot-sl">${d.soLuong}</td><td class="cot-tien">${tien(d.donGia)}</td><td class="cot-tien">${tien(d.tienHang)}</td>
            <td class="cot-tien">${tien(d.tienKm)}</td><td class="cot-tien">${tien(d.thanhTien)}</td></tr>`).join('')
            || '<tr><td colspan="7" class="ct-trong">Hóa đơn không có món tính tiền.</td></tr>';
        const tongSl = hd.dong.reduce((s, d) => s + d.soLuong, 0);
        let tong = dongTT('Tổng tiền hàng', tien(hd.tienHang));
        if (hd.giamGia) tong += dongTT('Giảm giá / khuyến mãi', '-' + tien(hd.giamGia));
        if (hd.phiDichVu) tong += dongTT('Phí dịch vụ', tien(hd.phiDichVu));
        if (hd.thue) tong += dongTT('Thuế', tien(hd.thue));
        if (hd.tienCoc) tong += dongTT('Trừ tiền cọc', '-' + tien(hd.tienCoc));
        tong += dongTT('Tổng thanh toán', tien(hd.phaiThu), 'ct-chinh');
        const tra = hd.khachTra.map(k => dongTT(`Khách trả - ${maHoa(k.phuongThuc)}${k.daDoiChieu ? ' <em class="ct-da-dc">Đã đối chiếu</em>' : ''}`, tien(k.soTien))
            + (k.tienTraLai ? dongTT('Tiền trả lại khách', tien(k.tienTraLai), 'ct-phu') : '')).join('');
        than().innerHTML = `
            <div class="ct-dau">
                <dl>
                    <div><dt>Số hóa đơn</dt><dd><strong>${maHoa(hd.so)}</strong> <span class="ct-nhat">(Order ${maHoa(hd.maOrder)})</span></dd></div>
                    <div><dt>Ngày</dt><dd>${ngay(hd.gioVao)} <span class="ct-nhat">Giờ vào ${gio(hd.gioVao)} - Thanh toán ${gio(hd.thanhToanLuc)}</span></dd></div>
                    <div><dt>Thu ngân</dt><dd>${maHoa(hd.thuNgan) || '--'}</dd></div>
                    <div><dt>Phục vụ</dt><dd>${maHoa(hd.phucVu) || '--'}</dd></div>
                    <div><dt>Bàn / khu vực</dt><dd>${maHoa(hd.ban) || '--'} <span class="ct-nhat">· ${hd.soNguoi} khách</span></dd></div>
                    <div><dt>Khách hàng</dt><dd>${maHoa(hd.khach)}${hd.dienThoai ? ` <span class="ct-nhat">· ${maHoa(hd.dienThoai)}</span>` : ''}</dd></div>
                    <div><dt>Trạng thái</dt><dd>${maHoa(hd.trangThai)}</dd></div>
                </dl>
            </div>
            <div class="ct-luoi">
                <table>
                    <thead><tr><th class="cot-stt">STT</th><th>Tên món</th><th class="cot-sl">SL</th><th class="cot-tien">Đơn giá</th>
                        <th class="cot-tien">Tiền hàng</th><th class="cot-tien">Tiền KM</th><th class="cot-tien">Thành tiền</th></tr></thead>
                    <tbody>${dong}</tbody>
                    <tfoot><tr><td></td><td>Cộng</td><td class="cot-sl">${tongSl}</td><td></td><td class="cot-tien">${tien(hd.tienHang)}</td><td></td>
                        <td class="cot-tien">${tien(hd.dong.reduce((s, d) => s + d.thanhTien, 0))}</td></tr></tfoot>
                </table>
            </div>
            <div class="ct-tong">${tong}${tra}</div>`;
        const xuat = nutXuat();
        xuat.href = `/TienGui/XuatHoaDon?id=${encodeURIComponent(id)}`;
        xuat.hidden = false;
    }

    async function moPhieuThu(id) {
        const pt = await tai(`/TienGui/PhieuThu?id=${encodeURIComponent(id)}`, 'Phiếu thu');
        if (!pt) return;
        const laChi = Number(pt.soTien) < 0;
        datTieuDe(`${laChi ? 'Phiếu chi' : 'Phiếu thu'} ${pt.so}`);
        than().innerHTML = `
            <div class="ct-dau">
                <dl>
                    <div><dt>Số chứng từ</dt><dd><strong>${maHoa(pt.so)}</strong></dd></div>
                    <div><dt>Ngày giờ</dt><dd>${ngayGio(pt.luc)}</dd></div>
                    <div><dt>Loại giao dịch</dt><dd>${maHoa(pt.loaiGiaoDich)}</dd></div>
                    <div><dt>Người ${laChi ? 'chi' : 'thu'}</dt><dd>${maHoa(pt.nguoiThu) || '--'}</dd></div>
                    <div><dt>Khách hàng</dt><dd>${maHoa(pt.khach)}${pt.dienThoai ? ` <span class="ct-nhat">· ${maHoa(pt.dienThoai)}</span>` : ''}</dd></div>
                    <div><dt>Đặt chỗ</dt><dd>${maHoa(pt.maDatCho) || '--'}${pt.gioDen ? ` <span class="ct-nhat">· Đến ${ngayGio(pt.gioDen)}, ${pt.soNguoi} khách${pt.ban ? ', ' + maHoa(pt.ban) : ''}</span>` : ''}</dd></div>
                    <div><dt>Diễn giải</dt><dd>${maHoa(pt.dienGiai)}</dd></div>
                    <div><dt>Hình thức</dt><dd>${maHoa(pt.the)}</dd></div>
                    <div><dt>Đối chiếu</dt><dd>${pt.daDoiChieu ? `Đã đối chiếu <span class="ct-nhat">· ${maHoa(pt.nguoiDoiChieu || '')} ${ngayGio(pt.doiChieuLuc)}</span>` : 'Chưa đối chiếu'}</dd></div>
                </dl>
            </div>
            <div class="ct-tong">${dongTT(laChi ? 'Số tiền chi' : 'Số tiền thu', tien(Math.abs(pt.soTien)), 'ct-chinh')}</div>`;
    }

    window.EnkaChungTu = {
        moHoaDon, moPhieuThu,
        datPopup: id => { idPopup = id; }
    };
})();
