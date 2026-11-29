/* ===========================================================================
   ENKANOMIYA - TỔNG QUAN (Quản lý)
   - Vẽ số liệu của 4 khối từ JSON nhúng sẵn; nút làm mới / đổi kỳ tải lại riêng khối đó.
   - Thanh tìm kiếm: liệt kê mọi phần của trang, gõ không dấu để lọc, chọn để cuộn tới phần đó.
   - Biểu đồ SVG tự vẽ (không thư viện ngoài), chữ dưới cột nằm nghiêng như biểu đồ báo cáo.
   ======================================================================== */
(() => {
    'use strict';

    const trang = document.getElementById('tong-quan');
    if (!trang) return;
    const vn = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const tien = n => vn.format(Number(n) || 0);
    const maHoa = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const bieuTuong = (ten, lop) => window.EnkaBieuTuong ? window.EnkaBieuTuong(ten, lop) : '';
    const lay = (obj, duongDan) => duongDan.split('.').reduce((o, k) => (o == null ? undefined : o[k]), obj);
    // Số trên trục: rút gọn cho dễ đọc (1,2 tr; 3 tỷ); số đầy đủ nằm trong chú thích khi rê chuột.
    function rutGon(n) {
        const a = Math.abs(n);
        if (a >= 1e9) return (n / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tỷ';
        if (a >= 1e6) return (n / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tr';
        if (a >= 1e3) return (n / 1e3).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' k';
        return vn.format(n);
    }

    // ===================== GHI SỐ VÀO KHỐI =====================
    function ghiSo(khoi, duLieu) {
        khoi.querySelectorAll('[data-tq]').forEach(o => {
            const giaTri = lay(duLieu, o.dataset.tq);
            if (giaTri === undefined) return;
            o.textContent = o.dataset.tqKieu === 'so' || typeof giaTri !== 'number' ? (typeof giaTri === 'number' ? vn.format(giaTri) : giaTri) : tien(giaTri);
        });
    }

    // Huy hiệu % so với kỳ trước. Kỳ trước bằng 0 thì ghi rõ là chưa có dữ liệu thay vì 100%.
    // data-tq-nguoc: chỉ số tăng là xấu (chi phí) nên đảo màu.
    function veHuyHieu(o, chiSo) {
        if (!o || !chiSo) return;
        const p = chiSo.phanTram;
        const nguoc = o.hasAttribute('data-tq-nguoc');
        if (p === null || p === undefined) {
            o.className = 'tq-huy-hieu tq-trung-tinh';
            o.innerHTML = 'Kỳ trước chưa có dữ liệu';
            return;
        }
        const tang = p >= 0;
        const tot = nguoc ? !tang : tang;
        o.className = 'tq-huy-hieu ' + (p === 0 ? 'tq-trung-tinh' : tot ? 'tq-tot' : 'tq-xau');
        o.innerHTML = bieuTuong(tang ? 'trending-up' : 'trending-down') + ' ' + Math.abs(p).toLocaleString('vi-VN') + '%';
        o.title = `Kỳ trước: ${vn.format(chiSo.kyTruoc)}`;
    }

    // ===================== CÁC BIỂU ĐỒ SVG =====================
    const MAU = { xanh: '#197eb9', cam: '#ef8a2d', xanhLa: '#5aa832', duong: '#a7b345', diem: '#758b2b' };

    // Khung chung: trục, lưới, nhãn trục Y; trả về hàm đổi giá trị sang tọa độ.
    // Chiều rộng hình theo ô chứa để chữ không bị thu nhỏ quá mức ở ô hẹp (biểu đồ nửa trang, điện thoại).
    // Bước chia trục "đẹp" (1, 2, 5 × 10^n) để nhãn trục tròn số; số đếm (món) thì bước tối thiểu là 1.
    function buocDep(x, soNguyen) {
        if (!(x > 0)) return 1;
        const mu = Math.pow(10, Math.floor(Math.log10(x))), f = x / mu;
        const buoc = (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * mu;
        return soNguyen ? Math.max(1, Math.round(buoc)) : buoc;
    }

    function khung(o, soDiem, giaTriMin, giaTriMax, soNguyen = false) {
        const w = Math.round(Math.max(420, Math.min(1100, o.clientWidth || 940))), h = w < 700 ? 300 : 330, l = 62, r = 18, top = 16, bottom = 70;
        const plotW = w - l - r, plotH = h - top - bottom;
        const buoc = buocDep((Math.max(giaTriMax, 0) - Math.min(giaTriMin, 0)) / 4 || 1, soNguyen);
        const max = Math.max(buoc, Math.ceil(Math.max(giaTriMax, 0) / buoc) * buoc), min = Math.floor(Math.min(giaTriMin, 0) / buoc) * buoc;
        const y = v => top + plotH * (max - v) / (max - min || 1);
        const phan = [];
        for (let v = max; v >= min - buoc / 2; v -= buoc) {
            const yy = y(v);
            phan.push(`<line x1="${l}" y1="${yy}" x2="${w - r}" y2="${yy}" stroke="#dfe5e8"/>`);
            phan.push(`<text x="${l - 8}" y="${yy + 4}" text-anchor="end" fill="#647983" font-size="12">${rutGon(Math.round(v * 100) / 100)}</text>`);
        }
        return { w, h, l, r, top, bottom, plotW, plotH, y, phan, buoc: plotW / Math.max(1, soDiem) };
    }

    // Nhãn dưới cột: nằm nghiêng như biểu đồ báo cáo hiện tại.
    function nhanNghieng(k, dsNhan) {
        const day = k.top + k.plotH;
        // Ô hẹp (điện thoại, kỳ nhiều ngày) thì cách vài mốc mới ghi nhãn để chữ không chồng lên nhau.
        const cach = Math.max(1, Math.ceil(26 / k.buoc));
        dsNhan.forEach((nhan, i) => {
            if (i % cach !== 0 && i !== dsNhan.length - 1) return;
            const x = k.l + k.buoc * (i + 0.5), ngan = nhan.length > 19 ? nhan.slice(0, 17) + '…' : nhan;
            k.phan.push(`<text x="${x}" y="${day + 17}" text-anchor="end" transform="rotate(-35 ${x} ${day + 17})" fill="#65727a" font-size="11">${maHoa(ngan)}</text>`);
        });
    }

    function boc(k, nhan) {
        return `<svg viewBox="0 0 ${k.w} ${k.h}" role="img" aria-label="${maHoa(nhan)}">${k.phan.join('')}</svg>`;
    }

    const rong = '<p class="tq-trong">Chưa có dữ liệu trong kỳ đã chọn.</p>';
    const coDuLieu = (ds, ...truong) => ds.some(d => truong.some(t => Number(d[t]) !== 0));

    // Biểu đồ cột nhóm: mỗi mốc thời gian 3 cột Doanh thu / Chi phí / Lợi nhuận (lợi nhuận âm vẽ xuống dưới trục).
    function veCotNhom(o, ds) {
        if (!ds.length || !coDuLieu(ds, 'doanhThu', 'chiPhi')) { o.innerHTML = rong; return; }
        const tatCa = ds.flatMap(d => [d.doanhThu, d.chiPhi, d.loiNhuan]);
        const k = khung(o, ds.length, Math.min(...tatCa), Math.max(...tatCa));
        const bw = Math.min(26, k.buoc * 0.26), y0 = k.y(0);
        const loai = [['doanhThu', MAU.xanh, 'Doanh thu'], ['chiPhi', MAU.cam, 'Chi phí'], ['loiNhuan', MAU.xanhLa, 'Lợi nhuận']];
        ds.forEach((d, i) => {
            const giua = k.l + k.buoc * (i + 0.5);
            loai.forEach(([truong, mau, ten], j) => {
                const v = Number(d[truong]) || 0, x = giua + (j - 1.5) * bw, yy = k.y(Math.max(v, 0)), cao = Math.abs(k.y(v) - y0);
                k.phan.push(`<rect x="${x}" y="${v >= 0 ? yy : y0}" width="${bw - 2}" height="${Math.max(cao, v ? 1 : 0)}" fill="${mau}"><title>${maHoa(d.nhan)} · ${ten}: ${tien(v)}</title></rect>`);
            });
        });
        k.phan.push(`<line x1="${k.l}" y1="${y0}" x2="${k.w - k.r}" y2="${y0}" stroke="#6a7c87"/>`);
        nhanNghieng(k, ds.map(d => d.nhan));
        o.innerHTML = boc(k, 'Biểu đồ doanh thu, chi phí, lợi nhuận');
    }

    function veDuong(o, ds, nhan) {
        if (!ds.length || !coDuLieu(ds, 'giaTri')) { o.innerHTML = rong; return; }
        const k = khung(o, ds.length, 0, Math.max(...ds.map(d => d.giaTri)));
        const diem = ds.map((d, i) => [k.l + k.buoc * (i + 0.5), k.y(d.giaTri)]);
        k.phan.push(`<polyline points="${diem.map(p => p.join(',')).join(' ')}" fill="none" stroke="${MAU.duong}" stroke-width="3"/>`);
        diem.forEach((p, i) => k.phan.push(`<circle cx="${p[0]}" cy="${p[1]}" r="3.4" fill="${MAU.diem}"><title>${maHoa(ds[i].nhan)}: ${tien(ds[i].giaTri)}</title></circle>`));
        k.phan.push(`<line x1="${k.l}" y1="${k.y(0)}" x2="${k.w - k.r}" y2="${k.y(0)}" stroke="#6a7c87"/>`);
        nhanNghieng(k, ds.map(d => d.nhan));
        o.innerHTML = boc(k, nhan);
    }

    function veCot(o, ds, nhan) {
        if (!ds.length) { o.innerHTML = rong; return; }
        const k = khung(o, ds.length, 0, Math.max(...ds.map(d => d.giaTri)), true);
        const bw = Math.min(70, k.buoc * 0.6);
        ds.forEach((d, i) => {
            const x = k.l + k.buoc * i + (k.buoc - bw) / 2, yy = k.y(d.giaTri);
            k.phan.push(`<rect x="${x}" y="${yy}" width="${bw}" height="${k.y(0) - yy}" fill="${MAU.xanh}"><title>${maHoa(d.nhan)}: ${vn.format(d.giaTri)}</title></rect>`);
        });
        k.phan.push(`<line x1="${k.l}" y1="${k.y(0)}" x2="${k.w - k.r}" y2="${k.y(0)}" stroke="#6a7c87"/>`);
        nhanNghieng(k, ds.map(d => d.nhan));
        o.innerHTML = boc(k, nhan);
    }

    // Đường doanh thu nhỏ có vùng tô (khối Tổng quan doanh thu), không trục.
    function veDuongNho(o, ds) {
        if (!o) return;
        const w = 360, h = 90, max = Math.max(1, ...ds.map(d => d.giaTri));
        if (ds.length < 2) { o.innerHTML = ''; return; }
        const diem = ds.map((d, i) => [w * i / (ds.length - 1), h - 6 - (h - 14) * d.giaTri / max]);
        const duong = diem.map((p, i) => (i ? 'L' : 'M') + p[0].toFixed(1) + ' ' + p[1].toFixed(1)).join(' ');
        o.innerHTML = `<svg viewBox="0 0 ${w} ${h}" preserveAspectRatio="none" aria-hidden="true">
            <defs><linearGradient id="tq-to-duong" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3fb16b" stop-opacity=".35"/><stop offset="1" stop-color="#3fb16b" stop-opacity="0"/></linearGradient></defs>
            <path d="${duong} L ${w} ${h} L 0 ${h} Z" fill="url(#tq-to-duong)"/>
            <path d="${duong}" fill="none" stroke="#2e9e5b" stroke-width="2.2" vector-effect="non-scaling-stroke"/></svg>`;
    }

    // Đồng hồ bán nguyệt cho công suất phục vụ.
    function veDongHo(o, phanTram) {
        const p = Math.max(0, Math.min(100, Number(phanTram) || 0));
        const r = 80, cx = 100, cy = 96, goc = Math.PI * (1 - p / 100);
        const x = cx + r * Math.cos(goc), y = cy - r * Math.sin(goc);
        const cung = p <= 0 ? '' : `<path d="M ${cx - r} ${cy} A ${r} ${r} 0 0 1 ${x.toFixed(2)} ${y.toFixed(2)}" fill="none" stroke="#e0532a" stroke-width="16" stroke-linecap="round"/>`;
        o.innerHTML = `<svg viewBox="0 0 200 110" role="img" aria-label="Công suất phục vụ ${p}%">
            <path d="M ${cx - r} ${cy} A ${r} ${r} 0 0 1 ${cx + r} ${cy}" fill="none" stroke="#dcdfe2" stroke-width="16" stroke-linecap="round"/>${cung}
            <text x="${cx}" y="${cy - 22}" text-anchor="middle" font-size="22" font-weight="700" fill="#d0392b">${p}%</text></svg>`;
    }

    // ===================== VẼ TỪNG KHỐI =====================
    const ve = {
        'hoat-dong'(khoi, d) {
            ghiSo(khoi, d);
            khoi.querySelector('[data-tq-luc]').textContent = `(${d.luc})`;
            veDongHo(khoi.querySelector('[data-tq-dong-ho]'), d.congSuat);
            khoi.querySelector('[data-tq-goi-y-cong-suat]').dataset.goiY =
                `Số khách đang ngồi tại bàn (${vn.format(d.khachDangNgoi)}) chia cho tổng số chỗ ngồi của tất cả các bàn (${vn.format(d.tongSoCho)}). Không tính order mang về.`;
            // Liên kết xem chi tiết: báo cáo trong ngày hôm nay.
            const ngay = encodeURIComponent(d.ngay);
            khoi.querySelectorAll('[data-tq-link="baocao-doanh-thu"]').forEach(a => { a.href = `/QuanLy/BaoCao?loai=DoanhThuThoiGian&ky=TuChon&tuNgay=${ngay}&denNgay=${ngay}`; });
            khoi.querySelectorAll('[data-tq-link="baocao-thu"]').forEach(a => { a.href = `/QuanLy/BaoCao?loai=ThuTheoPhuongThuc&ky=TuChon&tuNgay=${ngay}&denNgay=${ngay}`; });
        },
        'doanh-thu'(khoi, d) {
            ghiSo(khoi, d);
            ['doanhThu', 'hoaDon', 'soKhach', 'chiPhi'].forEach(t => veHuyHieu(khoi.querySelector(`[data-tq-huy-hieu="${t}"]`), d[t]));
            khoi.querySelector('[data-tq-ky-truoc]').dataset.goiY = `So với cùng khoảng thời gian của kỳ trước: ${d.moTaKyTruoc}.`;
            veDuongNho(khoi.querySelector('[data-tq-duong]'), d.duong || []);
        },
        'thu-chi'(khoi, d) {
            ghiSo(khoi, d);
            veCotNhom(khoi.querySelector('[data-tq-bieu-do-thu-chi]'), d.cot || []);
        },
        'bieu-do'(khoi, d) {
            veDuong(khoi.querySelector('[data-tq-bieu-do-doanh-thu]'), d.doanhThu || [], 'Biểu đồ doanh thu theo thời gian');
            veCot(khoi.querySelector('[data-tq-bieu-do-mat-hang]'), d.matHang || [], 'Biểu đồ các mặt hàng bán chạy');
        }
    };

    const tenKhoa = { 'hoat-dong': 'hoatDong', 'doanh-thu': 'doanhThu', 'thu-chi': 'thuChi', 'bieu-do': 'bieuDo' };
    const duLieuHienTai = {};
    const duLieuBanDau = JSON.parse(document.getElementById('du-lieu-tong-quan')?.textContent || '{}');
    trang.querySelectorAll('[data-tq-khoi]').forEach(khoi => {
        const d = duLieuBanDau[tenKhoa[khoi.dataset.tqKhoi]];
        if (d) { duLieuHienTai[khoi.dataset.tqKhoi] = d; ve[khoi.dataset.tqKhoi](khoi, d); }
    });

    // Đổi kích thước cửa sổ thì vẽ lại biểu đồ theo bề ngang mới (dùng số liệu đã có).
    let henVeLai;
    window.addEventListener('resize', () => {
        clearTimeout(henVeLai);
        henVeLai = setTimeout(() => Object.entries(duLieuHienTai).forEach(([khoi, d]) => {
            if (khoi !== 'hoat-dong') ve[khoi](document.querySelector(`[data-tq-khoi="${khoi}"]`), d);
        }), 200);
    });

    // Tải lại một khối từ máy chủ (nút làm mới hoặc đổi kỳ).
    async function taiLai(khoi) {
        const nut = khoi.querySelector('[data-tq-lam-moi]');
        const ky = khoi.querySelector('[data-tq-ky]')?.value || '';
        nut?.classList.add('dang-tai');
        khoi.setAttribute('aria-busy', 'true');
        try {
            const phanHoi = await fetch(`/QuanLy/DuLieuTongQuan?khoi=${encodeURIComponent(khoi.dataset.tqKhoi)}&ky=${encodeURIComponent(ky)}`,
                { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            if (!phanHoi.ok) throw new Error();
            const d = await phanHoi.json();
            duLieuHienTai[khoi.dataset.tqKhoi] = d;
            ve[khoi.dataset.tqKhoi](khoi, d);
        } catch {
            window.EnkaUtil?.thongBao('Không tải được số liệu. Vui lòng thử lại.', 'loi');
        } finally {
            nut?.classList.remove('dang-tai');
            khoi.removeAttribute('aria-busy');
        }
    }
    trang.addEventListener('click', e => {
        const nut = e.target.closest('[data-tq-lam-moi]');
        if (nut) taiLai(nut.closest('[data-tq-khoi]'));
    });
    trang.addEventListener('change', e => {
        if (e.target.matches('[data-tq-ky]')) taiLai(e.target.closest('[data-tq-khoi]'));
    });
    // Hoạt động trong ngày tự cập nhật mỗi 2 phút khi đang mở trang.
    setInterval(() => { if (!document.hidden) taiLai(document.getElementById('tq-hoat-dong')); }, 120000);

    // ===================== THANH TÌM KIẾM PHẦN =====================
    const oTim = trang.querySelector('[data-tq-o-tim]');
    const ds = document.getElementById('tq-ds-tim');
    const cacMuc = [...trang.querySelectorAll('[data-tq-muc]')].map(el => ({ el, ten: el.dataset.tqMuc, cha: el.closest('section')?.dataset.tqMuc }));
    let viTri = -1;

    // Chấm điểm độ khớp (không dấu) để phần đúng nhất đứng đầu:
    // 3 = chứa nguyên cụm, 2 = mọi từ đều khớp đầu từ, 1 = khớp một vài từ, 0,5 = chỉ khớp tên khối chứa nó.
    const boDau = s => window.EnkaTimKiem ? window.EnkaTimKiem.boDau(s) : String(s).toLowerCase();
    function diemKhop(m, tuKhoa) {
        const ten = boDau(m.ten), tu = boDau(tuKhoa).split(' ').filter(Boolean);
        if (!tu.length) return 1;
        if (ten.replace(/ /g, '').includes(tu.join(''))) return 3;
        const cacTu = ten.split(' ');
        const soKhop = tu.filter(t => cacTu.some(x => x.startsWith(t))).length;
        if (soKhop === tu.length) return 2;
        if (soKhop > 0 && tu.some(t => t.length >= 3 && cacTu.some(x => x.startsWith(t)))) return 1;
        return m.cha && boDau(m.cha).replace(/ /g, '').includes(tu.join('')) ? 0.5 : 0;
    }

    function veDanhSach() {
        const tuKhoa = oTim.value.trim();
        const khop = cacMuc.map(m => ({ m, diem: diemKhop(m, tuKhoa) })).filter(x => x.diem > 0)
            .sort((a, b) => tuKhoa ? b.diem - a.diem : 0).map(x => x.m);
        viTri = khop.length ? 0 : -1;
        ds.innerHTML = khop.length
            ? khop.map((m, i) => `<li role="option" data-chi-so="${cacMuc.indexOf(m)}" class="${i === 0 ? 'dang-chon' : ''}${m.el.tagName === 'SECTION' ? ' tq-muc-chinh' : ''}">
                ${m.el.tagName === 'SECTION' ? bieuTuong('layout-dashboard') : bieuTuong('chevron-right')}<span>${maHoa(m.ten)}</span>
                ${m.el.tagName !== 'SECTION' && m.cha ? `<small>${maHoa(m.cha)}</small>` : ''}</li>`).join('')
            : '<li class="tq-khong-thay">Không có phần nào khớp.</li>';
        ds.hidden = false;
        oTim.setAttribute('aria-expanded', 'true');
    }
    function dongDanhSach() { ds.hidden = true; oTim.setAttribute('aria-expanded', 'false'); }
    function denMuc(chiSo) {
        const m = cacMuc[chiSo];
        if (!m) return;
        dongDanhSach();
        oTim.value = '';
        oTim.blur();
        m.el.scrollIntoView({ behavior: 'smooth', block: m.el.tagName === 'SECTION' ? 'start' : 'center' });
        // Nháy sáng để người dùng nhận ra phần vừa tới.
        m.el.classList.remove('tq-nhay');
        void m.el.offsetWidth;
        m.el.classList.add('tq-nhay');
        setTimeout(() => m.el.classList.remove('tq-nhay'), 1800);
    }
    oTim.addEventListener('focus', veDanhSach);
    oTim.addEventListener('input', veDanhSach);
    oTim.addEventListener('keydown', e => {
        const dong = [...ds.querySelectorAll('li[data-chi-so]')];
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            if (!dong.length) return;
            viTri = (viTri + (e.key === 'ArrowDown' ? 1 : -1) + dong.length) % dong.length;
            dong.forEach((li, i) => li.classList.toggle('dang-chon', i === viTri));
            dong[viTri].scrollIntoView({ block: 'nearest' });
        } else if (e.key === 'Enter') {
            e.preventDefault();
            if (dong[viTri]) denMuc(Number(dong[viTri].dataset.chiSo));
        } else if (e.key === 'Escape') {
            dongDanhSach();
            oTim.blur();
        }
    });
    ds.addEventListener('mousedown', e => {
        const li = e.target.closest('li[data-chi-so]');
        if (!li) return;
        e.preventDefault();
        denMuc(Number(li.dataset.chiSo));
    });
    document.addEventListener('click', e => { if (!e.target.closest('[data-tq-tim]')) dongDanhSach(); });
})();
