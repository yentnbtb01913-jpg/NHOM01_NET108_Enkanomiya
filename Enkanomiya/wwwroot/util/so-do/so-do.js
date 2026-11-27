/* ===========================================================================
   ENKANOMIYA - SƠ ĐỒ NHÀ HÀNG DÙNG CHUNG
   Một bộ vẽ duy nhất cho Quản lý, Lễ tân, Phục vụ, Thu ngân và popup chọn bàn.
   - Bàn vẽ kèm ghế xung quanh theo số chỗ; 3 màu: trống / đang phục vụ / đặt trước.
   - Phòng (ô tường trong suốt) chứa bàn; cửa vào và cửa thoát hiểm.
   - Chế độ "quan-ly": kéo thả bàn, phòng, cửa; kéo góc phòng để phóng to/thu nhỏ;
     bàn luôn phải nằm trong phòng; thay đổi chỉ lưu khi bấm "Lưu sơ đồ" (có xác nhận).
   API:
     EnkaSoDo.khoiTao('#so-do', { cheDo, khiBamBan(ban) })   // trang sơ đồ
     EnkaSoDo.mo({ cheDo:'chon-ban', luc, boQuaDatChoId, soNguoi, banDangChon, tieuDe, khiDongY(ban) }) // popup
   Tọa độ lưu theo % của mặt bằng chuẩn 1600 x 1000 px.
   ======================================================================== */
(() => {
    'use strict';
    if (window.EnkaSoDo) return;

    const RONG = 1600, CAO = 1000, LE_GHE = 14, LAM_MOI_MS = 15000;
    // Bản nháp rỗng: tập mã đã sửa và đã xóa của từng loại.
    const taoBanNhap = () => ({ khu: new Set(), ban: new Set(), vat: new Set(), khuXoa: new Set(), banXoa: new Set(), vatXoa: new Set() });
    const MA_HINH_GUI = { 'vuong': 'Vuong', 'tron': 'Tron', 'chu-nhat': 'ChuNhat' };
    const MA_HINH_VE = { 'Vuong': 'vuong', 'Tron': 'tron', 'ChuNhat': 'chu-nhat' };
    const TI_LE_NHO_NHAT = 0.3, TI_LE_LON_NHAT = 2, BUOC_THU_PHONG = 1.2;
    // Cạnh một ô lưới trên mặt bằng chuẩn (px).
    const O_LUOI = 40;
    const bt = (ten, lop = '') => (window.EnkaBieuTuong ? window.EnkaBieuTuong(ten, lop) : '');
    const thongBao = (noiDung, loai) => window.EnkaThongBao?.hien(noiDung, loai);
    const maHoa = v => String(v ?? '').replace(/[&<>"']/g, k => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[k]));
    const NHAN_TRANG_THAI = { 'trong': 'Bàn trống', 'dang-phuc-vu': 'Đang phục vụ', 'dat-truoc': 'Đã đặt trước' };

    // Kích thước mặt bàn (px) theo hình dạng; khớp với SoDoUtil.KichThuocBan phía máy chủ.
    function kichThuocBan(hinh, soCho) {
        if (hinh === 'tron') { const d = soCho > 6 ? 96 : 80; return { w: d, h: d }; }
        if (hinh === 'chu-nhat') return { w: Math.max(128, 30 * Math.ceil(soCho / 2)), h: 64 };
        return { w: soCho > 4 ? 104 : 88, h: 64 };
    }

    // Vị trí từng ghế quanh mặt bàn (px, tính từ góc trên trái mặt bàn).
    function viTriGhe(hinh, soCho, w, h) {
        const ds = [];
        if (hinh === 'tron') {
            const r = w / 2 + 9;
            for (let i = 0; i < soCho; i++) {
                const goc = (i / soCho) * Math.PI * 2 - Math.PI / 2;
                ds.push({ x: w / 2 + r * Math.cos(goc) - 11, y: h / 2 + r * Math.sin(goc) - 4, w: 22, h: 8, xoay: goc * 180 / Math.PI + 90 });
            }
            return ds;
        }
        // Bàn vuông/chữ nhật: 2 đầu bàn mỗi đầu 1 ghế (từ 4 chỗ), còn lại chia cạnh trên, dưới.
        const daiDien = soCho >= 4 ? 2 : 0;
        const conLai = soCho - daiDien;
        const tren = Math.ceil(conLai / 2), duoi = Math.floor(conLai / 2);
        const raiCanh = (so, y) => { for (let i = 0; i < so; i++) ds.push({ x: (w / (so + 1)) * (i + 1) - 12, y, w: 24, h: 8, xoay: 0 }); };
        raiCanh(tren, -12);
        raiCanh(duoi, h + 4);
        if (daiDien) {
            ds.push({ x: -12, y: h / 2 - 12, w: 8, h: 24, xoay: 0 });
            ds.push({ x: w + 4, y: h / 2 - 12, w: 8, h: 24, xoay: 0 });
        }
        return ds;
    }

    // Khung bao của bàn kể cả ghế, theo %.
    function khungBan(b) {
        const { w, h } = kichThuocBan(b.hinhDang, b.soCho);
        return {
            trai: b.x - (LE_GHE / RONG) * 100, tren: b.y - (LE_GHE / CAO) * 100,
            rong: ((w + LE_GHE * 2) / RONG) * 100, cao: ((h + LE_GHE * 2) / CAO) * 100
        };
    }
    const namTrong = (k, p, saiSo = 0.3) => k.trai >= p.x - saiSo && k.tren >= p.y - saiSo
        && k.trai + k.rong <= p.x + p.rong + saiSo && k.tren + k.cao <= p.y + p.cao + saiSo;

    // Hình vẽ cửa: hai cánh mở hình cung như bản vẽ kiến trúc.
    function hinhCua(loai) {
        const mau = loai === 'CuaThoat' ? '#1f8a4c' : '#2f4352';
        return `<svg viewBox="0 0 72 72" aria-hidden="true"><g fill="none" stroke="${mau}" stroke-width="3">
            <path d="M4 68 V8 H68 V68"/><path d="M8 68 V30 A30 30 0 0 1 36 66" stroke-width="2"/><path d="M64 68 V30 A30 30 0 0 0 36 66" stroke-width="2"/></g>
            ${loai === 'CuaThoat' ? '<rect x="16" y="12" width="40" height="14" rx="2" fill="#1f8a4c"/><text x="36" y="23" text-anchor="middle" font-size="10" font-weight="700" fill="#fff" font-family="Arial">EXIT</text>' : ''}</svg>`;
    }

    // ======================================================================
    class SoDo {
        constructor(goc, tuyChon) {
            this.goc = goc;
            this.tuyChon = { cheDo: goc.dataset.cheDo || 'xem', ...tuyChon };
            this.duLieu = null;
            this.khuId = null;
            this.chon = null;                 // { loai:'ban'|'vat', id }
            // Bản nháp của Quản lý: mã các đối tượng cũ đã sửa / đã xóa. Đối tượng mới mang mã tạm âm.
            this.nhap = taoBanNhap();
            this.maTam = -1;
            this.tiLe = 1;
            // Mức phóng to do người dùng chọn; null = tự vừa bề ngang khung (mặc định).
            const mucDaNho = Number(sessionStorage.getItem('enka-so-do-thu-phong'));
            this.mucThuPhong = this.tuyChon.cheDo !== 'popup' && mucDaNho >= TI_LE_NHO_NHAT && mucDaNho <= TI_LE_LON_NHAT ? mucDaNho : null;
            this.$ = ten => goc.querySelector(`[data-${ten}]`);
            this.ganSuKien();
            // Các popup thêm/sửa của Quản lý chỉ cập nhật bản nháp, không gửi lên máy chủ.
            if (this.tuyChon.cheDo === 'quan-ly') {
                document.querySelectorAll('[data-sd-form]').forEach(form => form.addEventListener('submit', e => {
                    e.preventDefault();
                    this.apDungForm(form.dataset.sdForm, form);
                }));
            }
            window.addEventListener('resize', () => this.canhTiLe());
            if (this.tuyChon.cheDo !== 'popup') {
                this.hen = window.setInterval(() => this.tuLamMoi(), LAM_MOI_MS);
                window.addEventListener('beforeunload', e => { if (this.soThayDoi()) { e.preventDefault(); e.returnValue = ''; } });
            }
        }

        get laQuanLy() { return this.tuyChon.cheDo === 'quan-ly' && this.duLieu?.duocSua; }

        // ----- Nạp dữ liệu -----
        async nap() {
            const thamSo = new URLSearchParams();
            if (this.tuyChon.luc) thamSo.set('luc', this.tuyChon.luc);
            if (this.tuyChon.boQuaDatChoId) thamSo.set('boQuaDatChoId', this.tuyChon.boQuaDatChoId);
            try {
                const phanHoi = await fetch(`/SoDo/TrangThai?${thamSo}`, { credentials: 'same-origin', cache: 'no-store' });
                if (!phanHoi.ok) throw new Error(`mã ${phanHoi.status}`);
                this.duLieu = await phanHoi.json();
            } catch (loi) {
                this.$('sd-tom-tat').textContent = `Không tải được sơ đồ (${loi.message}).`;
                return;
            }
            const dsKhu = this.duLieu.khu;
            // Ưu tiên khu của bàn đang chọn, rồi khu đã xem lần trước, rồi khu đầu tiên.
            const banChon = this.duLieu.ban.find(b => b.id === Number(this.tuyChon.banDangChon));
            const khuNho = Number(sessionStorage.getItem('enka-so-do-khu'));
            this.khuId = (banChon?.khuVucId) ?? (dsKhu.some(k => k.id === this.khuId) ? this.khuId : null)
                ?? (dsKhu.some(k => k.id === khuNho) ? khuNho : dsKhu[0]?.id ?? null);
            if (this.tuyChon.cheDo === 'popup') {
                this.banChon = banChon && banChon.trangThai === 'trong' ? banChon : null;
                const quyTac = this.$('sd-quy-tac');
                // Số phút lấy theo quy định giữ bàn do Quản lý thiết lập, không ghi cứng.
                const qd = this.duLieu.quyDinh || { ten: '', phutDungBan: this.duLieu.phutGiuBan, phutGiuToiDa: 0 };
                if (quyTac) quyTac.innerHTML = `${bt('clock', 'nho')} Đang xem lúc <strong>${maHoa(this.duLieu.luc)}</strong>`
                    + (qd.ten ? ` · quy định <strong>${maHoa(qd.ten)}</strong>` : '')
                    + `. Một lượt dùng bàn <strong>${qd.phutDungBan} phút</strong>, nên bàn đã đặt không nhận khách khác trong ${qd.phutDungBan} phút trước giờ hẹn`
                    + (qd.phutGiuToiDa ? `; khách trễ quá <strong>${qd.phutGiuToiDa} phút</strong> thì bàn được nhả.` : '.');
            }
            this.veTatCa();
        }

        // Tự làm mới trạng thái màu; bỏ qua khi Quản lý đang có thay đổi chưa lưu.
        tuLamMoi() {
            if (document.hidden || this.soThayDoi() || this.dangKeo) return;
            this.nap();
        }

        // ----- Vẽ -----
        veTatCa() {
            if (!this.duLieu) return;
            this.veKhu();
            this.veTomTat();
            this.veMatBang();
            this.capNhatCongCu();
        }

        banCuaKhu(khuId = this.khuId) { return this.duLieu.ban.filter(b => b.khuVucId === khuId); }
        vatCuaKhu(khuId = this.khuId) { return this.duLieu.vatThe.filter(v => v.khuVucId === khuId); }
        khuDangXem() { return this.duLieu.khu.find(k => k.id === this.khuId); }

        veKhu() {
            this.$('sd-ds-khu').innerHTML = this.duLieu.khu.map(k => {
                const ds = this.banCuaKhu(k.id);
                return `<button type="button" class="${k.id === this.khuId ? 'dang-chon' : ''}" data-sd-khu-id="${k.id}" title="Tầng ${k.tang}">
                    <i></i><span>${maHoa(k.ten)}</span><small>(${ds.length})</small></button>`;
            }).join('') || '<p class="sd-rong">Chưa có khu vực.</p>';
        }

        veTomTat() {
            const dem = ds => {
                const trong = ds.filter(b => b.trangThai === 'trong');
                return { trong: trong.length, tong: ds.length, ghe: trong.reduce((t, b) => t + b.soCho, 0), dsTrong: trong };
            };
            const toan = dem(this.duLieu.ban);
            const khu = this.khuDangXem();
            const trongKhu = dem(this.banCuaKhu());
            let html = `<strong>Toàn bộ nhà hàng:</strong> Trống <b class="so">${toan.trong}</b>/${toan.tong} bàn – ${toan.ghe} ghế`;
            if (khu) html += ` <span class="mui-ten">›</span> <strong>${maHoa(khu.ten)}:</strong> Trống <b class="so">${trongKhu.trong}</b>/${trongKhu.tong} bàn – ${trongKhu.ghe} ghế`;
            const soNguoi = Number(this.tuyChon.soNguoi) || 0;
            if (soNguoi > 0) {
                const vua = toan.dsTrong.filter(b => b.soCho >= soNguoi).length;
                html += ` <span class="mui-ten">·</span> <span class="${vua ? 'du' : 'thieu'}">Phù hợp ${soNguoi} người: ${vua} bàn</span>`;
            }
            this.$('sd-tom-tat').innerHTML = html;
        }

        veMatBang() {
            const mat = this.$('sd-mat-bang');
            if (!this.khuId) { mat.innerHTML = '<p class="sd-rong">Chưa có khu vực nào. Quản lý thêm khu vực để bắt đầu vẽ sơ đồ.</p>'; this.canhTiLe(); return; }
            const html = [];
            // Phòng nằm dưới cùng, sau đó cửa, trên cùng là bàn.
            for (const v of this.vatCuaKhu().sort((a, b) => (a.loai === 'Phong' ? 0 : 1) - (b.loai === 'Phong' ? 0 : 1))) html.push(this.htmlVat(v));
            for (const b of this.banCuaKhu()) html.push(this.htmlBan(b));
            mat.innerHTML = html.join('') || '<p class="sd-rong">Khu vực này chưa có bàn.</p>';
            mat.classList.toggle('dang-sua', !!this.laQuanLy);
            // Lưới ô vuông vẽ trên cả vùng hiển thị để khi thu nhỏ vẫn phủ kín, không bị hụt ô.
            this.$('sd-vung').classList.toggle('dang-sua', !!this.laQuanLy);
            this.canhTiLe();
        }

        htmlBan(b) {
            const { w, h } = kichThuocBan(b.hinhDang, b.soCho);
            const lop = ['sd-ban', b.trangThai, b.hinhDang];
            if (this.chon?.loai === 'ban' && this.chon.id === b.id) lop.push('duoc-chon');
            if (this.tuyChon.cheDo === 'popup' && this.banChon?.id === b.id) lop.push('dang-chon');
            const soNguoi = Number(this.tuyChon.soNguoi) || 0;
            if (this.tuyChon.cheDo === 'popup' && soNguoi && b.trangThai === 'trong' && b.soCho >= soNguoi) lop.push('phu-hop');
            if (b.id < 0 || this.nhap.ban.has(b.id)) lop.push('da-doi');
            const ghe = viTriGhe(b.hinhDang, b.soCho, w, h).map(g =>
                `<i class="sd-ghe" style="left:${g.x}px;top:${g.y}px;width:${g.w}px;height:${g.h}px;${g.xoay ? `transform:rotate(${g.xoay}deg)` : ''}"></i>`).join('');
            return `<button type="button" class="${lop.join(' ')}" data-sd-ban="${b.id}" role="option"
                style="left:${(b.x / 100) * RONG}px;top:${(b.y / 100) * CAO}px;width:${w}px;height:${h}px"
                title="Bàn ${b.soBan} · ${b.soCho} chỗ · ${NHAN_TRANG_THAI[b.trangThai]}${b.ghiChu ? ' · ' + maHoa(b.ghiChu) : ''}">
                ${ghe}<span class="sd-mat-ban"><b>${b.soBan}</b><small>${b.soCho} chỗ</small></span></button>`;
        }

        htmlVat(v) {
            const lop = ['sd-vat', v.loai === 'Phong' ? 'sd-phong' : 'sd-cua', v.loai];
            if (v.id < 0 || this.nhap.vat.has(v.id)) lop.push('da-doi');
            if (this.chon?.loai === 'vat' && this.chon.id === v.id) lop.push('duoc-chon');
            const style = `left:${(v.x / 100) * RONG}px;top:${(v.y / 100) * CAO}px;width:${(v.rong / 100) * RONG}px;height:${(v.cao / 100) * CAO}px`;
            if (v.loai === 'Phong') {
                return `<div class="${lop.join(' ')}" data-sd-vat="${v.id}" style="${style}">
                    <span class="sd-ten-phong">${maHoa(v.ten || 'Phòng')}</span>
                    ${this.laQuanLy ? '<span class="sd-tay-keo" data-sd-tay-keo title="Kéo để phóng to, thu nhỏ"></span>' : ''}</div>`;
            }
            return `<div class="${lop.join(' ')}" data-sd-vat="${v.id}" style="${style}" title="${v.loai === 'CuaThoat' ? 'Lối thoát hiểm' : 'Cửa ra vào'}">
                <div class="sd-hinh-cua" style="transform:rotate(${v.xoay}deg)">${hinhCua(v.loai)}</div>
                <small>${maHoa(v.ten || (v.loai === 'CuaThoat' ? 'Thoát hiểm' : 'Cửa vào'))}</small></div>`;
        }

        // Thu phóng mặt bằng 1600 x 1000: mặc định vừa bề ngang vùng hiển thị,
        // hoặc theo mức người dùng chọn bằng nút phóng to / thu nhỏ.
        mucVuaKhung() {
            const rongVung = this.$('sd-vung').clientWidth - 2;
            return Math.max(TI_LE_NHO_NHAT, Math.min(1, rongVung / RONG));
        }
        canhTiLe() {
            const vung = this.$('sd-vung'), khung = this.$('sd-khung'), mat = this.$('sd-mat-bang');
            if (!vung || !khung || !vung.clientWidth) return;
            this.tiLe = this.mucThuPhong ?? Math.max(0.45, this.mucVuaKhung());
            mat.style.transform = `scale(${this.tiLe})`;
            khung.style.width = `${RONG * this.tiLe}px`;
            khung.style.height = `${CAO * this.tiLe}px`;
            // Kích thước ô lưới co giãn theo mức phóng to để luôn khớp tọa độ mặt bằng.
            vung.style.setProperty('--sd-o', `${O_LUOI * this.tiLe}px`);
            const nhan = this.$('sd-ti-le');
            if (nhan) nhan.textContent = `${Math.round(this.tiLe * 100)}%`;
            this.goc.querySelector('[data-sd-thu-phong="-1"]').disabled = this.tiLe <= TI_LE_NHO_NHAT + 0.001;
            this.goc.querySelector('[data-sd-thu-phong="1"]').disabled = this.tiLe >= TI_LE_LON_NHAT - 0.001;
        }

        // Đổi mức phóng to, giữ nguyên điểm đang nhìn (tâm khung hoặc vị trí con trỏ).
        doiThuPhong(mucMoi, diemNeo) {
            const vung = this.$('sd-vung');
            const cu = this.tiLe;
            const moi = mucMoi === null ? null : Math.min(TI_LE_LON_NHAT, Math.max(TI_LE_NHO_NHAT, mucMoi));
            const neo = diemNeo ?? { x: vung.clientWidth / 2, y: vung.clientHeight / 2 };
            // Tọa độ trên mặt bằng chuẩn của điểm neo trước khi đổi mức.
            const xMb = (vung.scrollLeft + neo.x) / cu, yMb = (vung.scrollTop + neo.y) / cu;
            this.mucThuPhong = moi;
            if (this.tuyChon.cheDo !== 'popup') {
                if (moi === null) sessionStorage.removeItem('enka-so-do-thu-phong');
                else sessionStorage.setItem('enka-so-do-thu-phong', moi);
            }
            this.canhTiLe();
            vung.scrollLeft = xMb * this.tiLe - neo.x;
            vung.scrollTop = yMb * this.tiLe - neo.y;
        }

        // ----- Chi tiết, công cụ -----
        hienChiTiet(doiTuong, loai) {
            const o = this.$('sd-chi-tiet');
            if (!o || !doiTuong) return;
            if (loai === 'ban') {
                const b = doiTuong;
                o.innerHTML = `${bt('armchair', 'nho')} <strong>Bàn ${b.soBan}</strong> · ${maHoa(b.khuVuc)} · ${b.soCho} chỗ · `
                    + `<span class="nhan ${b.trangThai}">${NHAN_TRANG_THAI[b.trangThai]}</span>${b.ghiChu ? ` · ${maHoa(b.ghiChu)}` : ''}`;
            } else {
                const ten = doiTuong.loai === 'Phong' ? 'Phòng' : doiTuong.loai === 'CuaThoat' ? 'Cửa thoát hiểm' : 'Cửa vào';
                o.innerHTML = `${bt(doiTuong.loai === 'Phong' ? 'square-dashed' : 'door-open', 'nho')} <strong>${ten}</strong>${doiTuong.ten ? ` · ${maHoa(doiTuong.ten)}` : ''}`;
            }
        }

        // Tổng số thay đổi chưa lưu: sửa + xóa + thêm mới (mã âm).
        soThayDoi() {
            if (!this.duLieu) return 0;
            const n = this.nhap;
            const moi = this.duLieu.khu.filter(x => x.id < 0).length + this.duLieu.ban.filter(x => x.id < 0).length + this.duLieu.vatThe.filter(x => x.id < 0).length;
            return n.khu.size + n.ban.size + n.vat.size + n.khuXoa.size + n.banXoa.size + n.vatXoa.size + moi;
        }

        // Ghi nhận đối tượng cũ (mã dương) đã bị sửa trong bản nháp.
        danhDau(loai, id) { if (id > 0) this.nhap[loai].add(id); }

        capNhatCongCu() {
            if (this.tuyChon.cheDo !== 'quan-ly') return;
            const coChon = !!this.chon;
            const vat = this.chon?.loai === 'vat' ? this.duLieu.vatThe.find(v => v.id === this.chon.id) : null;
            this.goc.querySelector('[data-sd-lenh="sua-chon"]').disabled = !coChon;
            this.goc.querySelector('[data-sd-lenh="xoa-chon"]').disabled = !coChon;
            this.goc.querySelector('[data-sd-lenh="xoay-chon"]').disabled = !(vat && vat.loai !== 'Phong');
            const n = this.soThayDoi();
            this.$('sd-thanh-luu').hidden = n === 0;
            this.$('sd-so-thay-doi').textContent = `${n} thay đổi chưa lưu`;
            this.goc.classList.toggle('co-ban-nhap', n > 0);
            ['sua-khu', 'xoa-khu', 'them-ban', 'them-phong', 'them-cua-vao', 'them-cua-thoat']
                .forEach(l => { this.goc.querySelector(`[data-sd-lenh="${l}"]`).disabled = !this.khuId; });
        }

        // ----- Sự kiện -----
        ganSuKien() {
            this.goc.addEventListener('click', e => {
                const nutKhu = e.target.closest('[data-sd-khu-id]');
                if (nutKhu) {
                    this.khuId = Number(nutKhu.dataset.sdKhuId);
                    sessionStorage.setItem('enka-so-do-khu', this.khuId);
                    this.chon = null;
                    this.veTatCa();
                    return;
                }
                const nutThuPhong = e.target.closest('[data-sd-thu-phong]');
                if (nutThuPhong && !nutThuPhong.disabled) {
                    const lenhThuPhong = nutThuPhong.dataset.sdThuPhong;
                    if (lenhThuPhong === 'vua') this.doiThuPhong(null);
                    else if (lenhThuPhong === '0') this.doiThuPhong(1);
                    else this.doiThuPhong(lenhThuPhong === '1' ? this.tiLe * BUOC_THU_PHONG : this.tiLe / BUOC_THU_PHONG);
                    return;
                }
                const nutCuon = e.target.closest('[data-sd-cuon]');
                if (nutCuon) { this.$('sd-ds-khu').scrollBy({ top: Number(nutCuon.dataset.sdCuon) * 160, behavior: 'smooth' }); return; }
                const lenh = e.target.closest('[data-sd-lenh]');
                if (lenh && !lenh.disabled) { this.thucHienLenh(lenh.dataset.sdLenh); return; }
                if (this.vuaKeo) { this.vuaKeo = false; return; }
                const nutBan = e.target.closest('[data-sd-ban]');
                if (nutBan) { this.bamBan(this.duLieu.ban.find(b => b.id === Number(nutBan.dataset.sdBan))); return; }
                const vat = e.target.closest('[data-sd-vat]');
                if (vat && this.laQuanLy) { this.chonDoiTuong('vat', Number(vat.dataset.sdVat)); return; }
                if (e.target.closest('[data-sd-mat-bang]') && this.chon) { this.chon = null; this.veMatBang(); this.capNhatCongCu(); }
            });
            this.goc.addEventListener('dblclick', e => {
                if (!this.laQuanLy) return;
                const nutBan = e.target.closest('[data-sd-ban]');
                if (nutBan) { this.moPopupBan(this.duLieu.ban.find(b => b.id === Number(nutBan.dataset.sdBan))); return; }
                const vat = e.target.closest('[data-sd-vat]');
                if (vat) this.moPopupVatThe(this.duLieu.vatThe.find(v => v.id === Number(vat.dataset.sdVat)));
            });
            this.goc.addEventListener('mouseover', e => {
                const nutBan = e.target.closest?.('[data-sd-ban]');
                if (nutBan && this.duLieu) this.hienChiTiet(this.duLieu.ban.find(b => b.id === Number(nutBan.dataset.sdBan)), 'ban');
            });
            this.goc.addEventListener('pointerdown', e => this.batDauKeo(e));
            // Ctrl + lăn chuột trên mặt bằng: phóng to / thu nhỏ quanh vị trí con trỏ.
            this.$('sd-vung').addEventListener('wheel', e => {
                if (!e.ctrlKey) return;
                e.preventDefault();
                const r = this.$('sd-vung').getBoundingClientRect();
                const he = e.deltaY < 0 ? BUOC_THU_PHONG : 1 / BUOC_THU_PHONG;
                this.doiThuPhong(this.tiLe * he, { x: e.clientX - r.left, y: e.clientY - r.top });
            }, { passive: false });
        }

        chonDoiTuong(loai, id) {
            // Chọn (không bỏ chọn khi bấm lại) để nhấp đúp vẫn mở được popup sửa.
            this.chon = { loai, id };
            const doiTuong = loai === 'ban' ? this.duLieu.ban.find(b => b.id === id) : this.duLieu.vatThe.find(v => v.id === id);
            this.hienChiTiet(doiTuong, loai);
            // Chỉ đổi viền chọn, không vẽ lại mặt bằng (vẽ lại sẽ làm mất sự kiện nhấp đúp).
            const mat = this.$('sd-mat-bang');
            mat.querySelectorAll('.duoc-chon').forEach(x => x.classList.remove('duoc-chon'));
            mat.querySelector(loai === 'ban' ? `[data-sd-ban="${id}"]` : `[data-sd-vat="${id}"]`)?.classList.add('duoc-chon');
            this.capNhatCongCu();
        }

        // Bấm vào bàn: hành vi theo vai trò.
        bamBan(ban) {
            if (!ban) return;
            this.hienChiTiet(ban, 'ban');
            const cheDo = this.tuyChon.cheDo;
            if (cheDo === 'quan-ly') { if (this.laQuanLy) this.chonDoiTuong('ban', ban.id); return; }
            if (cheDo === 'popup') {
                if (ban.trangThai !== 'trong') { thongBao(`Bàn ${ban.soBan} không trống ở giờ này.`, 'canh-bao'); return; }
                this.banChon = this.banChon?.id === ban.id ? null : ban;
                this.veMatBang();
                document.querySelector('#popup-so-do [data-sd-dong-y]').disabled = !this.banChon;
                return;
            }
            this.tuyChon.khiBamBan?.(ban);
        }

        // ----- Kéo thả (chỉ Quản lý) -----
        batDauKeo(e) {
            if (!this.laQuanLy || e.button !== 0) return;
            const tayKeo = e.target.closest('[data-sd-tay-keo]');
            const nutBan = e.target.closest('[data-sd-ban]');
            const vat = e.target.closest('[data-sd-vat]');
            if (!tayKeo && !nutBan && !vat) return;
            e.preventDefault();
            const mat = this.$('sd-mat-bang');
            const diem = ev => { const r = mat.getBoundingClientRect(); return { x: (ev.clientX - r.left) / this.tiLe, y: (ev.clientY - r.top) / this.tiLe }; };
            const dau = diem(e);
            let keo;
            if (nutBan) {
                const b = this.duLieu.ban.find(x => x.id === Number(nutBan.dataset.sdBan));
                keo = { kieu: 'ban', doiTuong: b, goc: { x: b.x, y: b.y }, phanTu: nutBan };
            } else {
                const v = this.duLieu.vatThe.find(x => x.id === Number(vat.dataset.sdVat));
                keo = { kieu: tayKeo ? 'co-gian' : 'vat', doiTuong: v, goc: { x: v.x, y: v.y, rong: v.rong, cao: v.cao }, phanTu: vat };
                if (v.loai === 'Phong' && !tayKeo) {
                    // Phòng di chuyển kéo theo bàn và cửa nằm trong phòng.
                    const p = { x: v.x, y: v.y, rong: v.rong, cao: v.cao };
                    keo.banTheo = this.banCuaKhu().filter(b => namTrong(khungBan(b), p)).map(b => ({ b, x: b.x, y: b.y }));
                    keo.vatTheo = this.vatCuaKhu().filter(c => c.loai !== 'Phong' && c.x + c.rong / 2 >= p.x - 3 && c.x + c.rong / 2 <= p.x + p.rong + 3
                        && c.y + c.cao / 2 >= p.y - 3 && c.y + c.cao / 2 <= p.y + p.cao + 3).map(c => ({ c, x: c.x, y: c.y }));
                }
                if (tayKeo) {
                    // Không thu nhỏ phòng nhỏ hơn các bàn đang nằm trong phòng.
                    const p = { x: v.x, y: v.y, rong: v.rong, cao: v.cao };
                    const ds = this.banCuaKhu().filter(b => namTrong(khungBan(b), p)).map(khungBan);
                    keo.toiThieu = {
                        rong: Math.max(8, ...ds.map(k => k.trai + k.rong - v.x)),
                        cao: Math.max(10, ...ds.map(k => k.tren + k.cao - v.y))
                    };
                }
            }
            this.dangKeo = true;
            let daDi = false;
            const kepPhanTram = (v, min, max) => Math.min(max, Math.max(min, v));
            const diChuyen = ev => {
                const hien = diem(ev);
                const dx = ((hien.x - dau.x) / RONG) * 100, dy = ((hien.y - dau.y) / CAO) * 100;
                if (!daDi && Math.abs(hien.x - dau.x) + Math.abs(hien.y - dau.y) < 4) return;
                daDi = true;
                const d = keo.doiTuong;
                if (keo.kieu === 'ban') {
                    const k = khungBan({ ...d, x: 0, y: 0 });
                    d.x = kepPhanTram(keo.goc.x + dx, -k.trai, 100 - k.rong - k.trai);
                    d.y = kepPhanTram(keo.goc.y + dy, -k.tren, 100 - k.cao - k.tren);
                    keo.phanTu.style.left = `${(d.x / 100) * RONG}px`;
                    keo.phanTu.style.top = `${(d.y / 100) * CAO}px`;
                } else if (keo.kieu === 'co-gian') {
                    d.rong = kepPhanTram(keo.goc.rong + dx, keo.toiThieu.rong, 100 - d.x);
                    d.cao = kepPhanTram(keo.goc.cao + dy, keo.toiThieu.cao, 100 - d.y);
                    keo.phanTu.style.width = `${(d.rong / 100) * RONG}px`;
                    keo.phanTu.style.height = `${(d.cao / 100) * CAO}px`;
                } else {
                    let nx = kepPhanTram(keo.goc.x + dx, 0, 100 - d.rong);
                    let ny = kepPhanTram(keo.goc.y + dy, 0, 100 - d.cao);
                    const ddx = nx - keo.goc.x, ddy = ny - keo.goc.y;
                    d.x = nx; d.y = ny;
                    keo.phanTu.style.left = `${(d.x / 100) * RONG}px`;
                    keo.phanTu.style.top = `${(d.y / 100) * CAO}px`;
                    for (const t of keo.banTheo || []) {
                        t.b.x = t.x + ddx; t.b.y = t.y + ddy;
                        const el = this.goc.querySelector(`[data-sd-ban="${t.b.id}"]`);
                        if (el) { el.style.left = `${(t.b.x / 100) * RONG}px`; el.style.top = `${(t.b.y / 100) * CAO}px`; }
                    }
                    for (const t of keo.vatTheo || []) {
                        t.c.x = kepPhanTram(t.x + ddx, 0, 100 - t.c.rong); t.c.y = kepPhanTram(t.y + ddy, 0, 100 - t.c.cao);
                        const el = this.goc.querySelector(`[data-sd-vat="${t.c.id}"]`);
                        if (el) { el.style.left = `${(t.c.x / 100) * RONG}px`; el.style.top = `${(t.c.y / 100) * CAO}px`; }
                    }
                }
            };
            const ketThuc = () => {
                document.removeEventListener('pointermove', diChuyen);
                document.removeEventListener('pointerup', ketThuc);
                this.dangKeo = false;
                if (!daDi) return;
                // Chặn cú "click" trình duyệt phát ra ngay sau khi thả chuột; tự hết hiệu lực ở lượt sau.
                this.vuaKeo = true;
                window.setTimeout(() => { this.vuaKeo = false; }, 0);
                const d = keo.doiTuong;
                if (keo.kieu === 'ban') {
                    // Bàn phải nằm trọn trong một phòng (nếu khu đã vẽ phòng).
                    const dsPhong = this.vatCuaKhu().filter(v => v.loai === 'Phong');
                    if (dsPhong.length && !dsPhong.some(p => namTrong(khungBan(d), p))) {
                        d.x = keo.goc.x; d.y = keo.goc.y;
                        thongBao(`Bàn ${d.soBan} phải nằm trọn trong một phòng.`, 'loi');
                        this.veMatBang();
                        return;
                    }
                    this.danhDau('ban', d.id);
                } else {
                    this.danhDau('vat', d.id);
                    for (const t of keo.banTheo || []) this.danhDau('ban', t.b.id);
                    for (const t of keo.vatTheo || []) this.danhDau('vat', t.c.id);
                }
                this.veMatBang();
                this.capNhatCongCu();
            };
            document.addEventListener('pointermove', diChuyen);
            document.addEventListener('pointerup', ketThuc);
        }

        // ----- Lệnh trên thanh công cụ Quản lý (chỉ sửa bản nháp) -----
        thucHienLenh(lenh) {
            const khu = this.khuDangXem();
            switch (lenh) {
                case 'them-khu': this.moPopupKhu(null); break;
                case 'sua-khu': if (khu) this.moPopupKhu(khu); break;
                case 'xoa-khu': if (khu) this.xoaKhu(khu); break;
                case 'them-ban': this.moPopupBan(null); break;
                case 'them-phong': case 'them-cua-vao': case 'them-cua-thoat':
                    if (khu) this.themVatThe({ 'them-phong': 'Phong', 'them-cua-vao': 'CuaVao', 'them-cua-thoat': 'CuaThoat' }[lenh]);
                    break;
                case 'sua-chon':
                    if (!this.chon) break;
                    if (this.chon.loai === 'ban') this.moPopupBan(this.duLieu.ban.find(b => b.id === this.chon.id));
                    else this.moPopupVatThe(this.duLieu.vatThe.find(v => v.id === this.chon.id));
                    break;
                case 'xoay-chon': {
                    const v = this.chon?.loai === 'vat' ? this.duLieu.vatThe.find(x => x.id === this.chon.id) : null;
                    if (!v || v.loai === 'Phong') break;
                    v.xoay = (v.xoay + 90) % 360;
                    this.danhDau('vat', v.id);
                    this.veTatCa();
                    break;
                }
                case 'xoa-chon': this.xoaDangChon(); break;
                case 'hoan-tac':
                    if (!this.soThayDoi()) break;
                    window.moXacNhanNghiepVu(`Bỏ toàn bộ ${this.soThayDoi()} thay đổi chưa lưu và tải lại sơ đồ?`, () => {
                        this.nhap = taoBanNhap();
                        this.chon = null;
                        this.nap();
                        thongBao('Đã hoàn tác các thay đổi chưa lưu.', 'thong-tin');
                    });
                    break;
                case 'luu': this.luuBanNhap(); break;
            }
        }

        // Mã tạm (số âm) cho đối tượng mới trong bản nháp.
        layMaTam() { return this.maTam--; }

        xoaKhu(khu) {
            if (this.banCuaKhu(khu.id).length) { thongBao(`Khu vực "${khu.ten}" còn bàn. Hãy chuyển hoặc xóa bàn trước.`, 'loi'); return; }
            this.duLieu.khu = this.duLieu.khu.filter(k => k.id !== khu.id);
            // Phòng, cửa của khu bị xóa theo; máy chủ tự xóa phần đã lưu.
            this.duLieu.vatThe.filter(v => v.khuVucId === khu.id).forEach(v => this.nhap.vat.delete(v.id));
            this.duLieu.vatThe = this.duLieu.vatThe.filter(v => v.khuVucId !== khu.id);
            if (khu.id > 0) { this.nhap.khuXoa.add(khu.id); this.nhap.khu.delete(khu.id); }
            this.khuId = this.duLieu.khu[0]?.id ?? null;
            this.chon = null;
            this.veTatCa();
            thongBao(`Đã xóa khu vực "${khu.ten}" trong bản nháp.`, 'thong-tin');
        }

        xoaDangChon() {
            if (!this.chon) return;
            if (this.chon.loai === 'ban') {
                const b = this.duLieu.ban.find(x => x.id === this.chon.id);
                if (b.coLichSu) { thongBao(`Bàn ${b.soBan} đã có Order hoặc đặt chỗ nên không xóa được (để giữ lịch sử). Có thể đổi số bàn hoặc chuyển khu.`, 'loi'); return; }
                this.duLieu.ban = this.duLieu.ban.filter(x => x.id !== b.id);
                if (b.id > 0) { this.nhap.banXoa.add(b.id); this.nhap.ban.delete(b.id); }
            } else {
                const v = this.duLieu.vatThe.find(x => x.id === this.chon.id);
                this.duLieu.vatThe = this.duLieu.vatThe.filter(x => x.id !== v.id);
                if (v.id > 0) { this.nhap.vatXoa.add(v.id); this.nhap.vat.delete(v.id); }
            }
            this.chon = null;
            this.veTatCa();
        }

        // Thêm phòng / cửa vào khu đang xem: phòng lệch dần để không chồng, cửa xếp dọc mép trái.
        themVatThe(loai) {
            const dsKhu = this.vatCuaKhu();
            const soPhong = dsKhu.filter(v => v.loai === 'Phong').length;
            const soCua = dsKhu.length - soPhong;
            const v = loai === 'Phong'
                ? { x: Math.min(50, 2 + soPhong * 4), y: Math.min(50, 4 + soPhong * 4), rong: 45, cao: 45, ten: `Phòng ${soPhong + 1}` }
                : { x: 0.5, y: Math.min(88, 4 + soCua * 11), rong: (72 / RONG) * 100, cao: (72 / CAO) * 100, ten: null };
            Object.assign(v, { id: this.layMaTam(), khuVucId: this.khuId, loai, xoay: 0 });
            this.duLieu.vatThe.push(v);
            this.chon = { loai: 'vat', id: v.id };
            this.veTatCa();
            this.hienChiTiet(v, 'vat');
        }

        // Tìm chỗ trống cho bàn trong phòng đầu tiên của khu (hoặc cả mặt bằng nếu chưa có phòng).
        timChoTrong(khuId, hinh, soCho, boQuaId) {
            const { w, h } = kichThuocBan(hinh, soCho);
            const R = px => (px / RONG) * 100, C = px => (px / CAO) * 100;
            const khungBanCo = (x, y, rong, cao) => ({ x: x - R(24), y: y - C(24), w: R(rong + 48), h: C(cao + 48) });
            const daChiem = this.banCuaKhu(khuId).filter(b => b.id !== boQuaId).map(b => { const k = kichThuocBan(b.hinhDang, b.soCho); return khungBanCo(b.x, b.y, k.w, k.h); })
                .concat(this.vatCuaKhu(khuId).filter(v => v.loai !== 'Phong').map(v => ({ x: v.x, y: v.y, w: v.rong, h: v.cao + C(18) })));
            const giao = (a, b) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;
            const phong = this.vatCuaKhu(khuId).find(v => v.loai === 'Phong');
            const vung = phong ? { x: phong.x, y: phong.y, w: phong.rong, h: phong.cao } : { x: 0, y: 0, w: 100, h: 100 };
            for (let y = vung.y + C(30); y + C(h + 30) <= vung.y + vung.h; y += C(h + 50))
                for (let x = vung.x + R(30); x + R(w + 30) <= vung.x + vung.w; x += R(w + 50))
                    if (!daChiem.some(k => giao(khungBanCo(x, y, w, h), k))) return { x, y };
            return { x: vung.x + R(30), y: vung.y + C(30) };
        }

        // Áp dụng dữ liệu từ popup vào bản nháp.
        apDungForm(loai, form) {
            const f = form.elements;
            if (loai === 'khu') {
                const id = Number(f.id.value), ten = f.ten.value.trim().replace(/\s+/g, ' '), tang = Number(f.tang.value);
                if (!ten || tang < 1 || tang > 50) { thongBao('Tên khu vực bắt buộc, tầng từ 1 đến 50.', 'loi'); return; }
                if (this.duLieu.khu.some(k => k.id !== id && k.ten.toLowerCase() === ten.toLowerCase())) { thongBao(`Tên khu vực "${ten}" đã có.`, 'loi'); return; }
                if (id) {
                    const k = this.duLieu.khu.find(x => x.id === id);
                    k.ten = ten; k.tang = tang;
                    this.banCuaKhu(id).forEach(b => { b.khuVuc = ten; b.tang = tang; });
                    this.danhDau('khu', id);
                } else {
                    const k = { id: this.layMaTam(), ten, tang };
                    this.duLieu.khu.push(k);
                    this.khuId = k.id;
                }
                window.EnkaPopup.dong('sd-popup-khu');
            } else if (loai === 'ban') {
                const id = Number(f.id.value), soBan = Number(f.soBan.value), soCho = Number(f.soCho.value);
                const khuVucId = Number(f.khuVucId.value), hinh = MA_HINH_VE[form.querySelector('input[name=hinhDang]:checked').value];
                const khu = this.duLieu.khu.find(k => k.id === khuVucId);
                if (!khu || soBan < 1 || soBan > 9999 || soCho < 1 || soCho > 30) { thongBao('Số bàn 1–9999, số chỗ 1–30 và phải chọn khu vực.', 'loi'); return; }
                if (this.duLieu.ban.some(b => b.id !== id && b.tang === khu.tang && b.soBan === soBan)) { thongBao(`Số bàn ${soBan} đã có ở tầng ${khu.tang}.`, 'loi'); return; }
                let b = this.duLieu.ban.find(x => x.id === id);
                const laMoi = !b;
                if (laMoi) { b = { id: this.layMaTam(), trangThai: 'trong', ghiChu: null, donId: null, coLichSu: false }; this.duLieu.ban.push(b); }
                const doiKhu = laMoi || b.khuVucId !== khuVucId;
                Object.assign(b, { soBan, soCho, hinhDang: hinh, khuVucId, khuVuc: khu.ten, tang: khu.tang });
                // Bàn mới / đổi khu / không còn vừa phòng sau khi đổi kích thước: tìm chỗ trống mới.
                const dsPhong = this.vatCuaKhu(khuVucId).filter(v => v.loai === 'Phong');
                if (doiKhu || (dsPhong.length && !dsPhong.some(p => namTrong(khungBan(b), p)))) Object.assign(b, this.timChoTrong(khuVucId, hinh, soCho, b.id));
                this.danhDau('ban', b.id);
                this.khuId = khuVucId;
                this.chon = { loai: 'ban', id: b.id };
                window.EnkaPopup.dong('sd-popup-ban');
            } else if (loai === 'vat-the') {
                const v = this.duLieu.vatThe.find(x => x.id === Number(f.id.value));
                if (v) { v.ten = f.ten.value.trim().slice(0, 50) || null; this.danhDau('vat', v.id); }
                window.EnkaPopup.dong('sd-popup-vat-the');
            }
            this.veTatCa();
        }

        // Gói bản nháp gửi lên máy chủ.
        taoGoiLuu() {
            const d = this.duLieu, n = this.nhap;
            const khu = k => ({ id: k.id, ten: k.ten, tang: k.tang });
            const ban = b => ({ id: b.id, soBan: b.soBan, soCho: b.soCho, hinhDang: MA_HINH_GUI[b.hinhDang] || 'Vuong', khuVucId: b.khuVucId, x: +b.x.toFixed(3), y: +b.y.toFixed(3) });
            const vat = v => ({ id: v.id, khuVucId: v.khuVucId, loai: v.loai, ten: v.ten, x: +v.x.toFixed(3), y: +v.y.toFixed(3), rong: +v.rong.toFixed(3), cao: +v.cao.toFixed(3), xoay: v.xoay });
            return {
                khu: d.khu.filter(x => n.khu.has(x.id)).map(khu), khuMoi: d.khu.filter(x => x.id < 0).map(khu), khuXoa: [...n.khuXoa],
                ban: d.ban.filter(x => n.ban.has(x.id)).map(ban), banMoi: d.ban.filter(x => x.id < 0).map(ban), banXoa: [...n.banXoa],
                vatThe: d.vatThe.filter(x => n.vat.has(x.id)).map(vat), vatTheMoi: d.vatThe.filter(x => x.id < 0).map(vat), vatTheXoa: [...n.vatXoa]
            };
        }

        // Câu tóm tắt cho popup xác nhận lưu.
        moTaGoi(g) {
            const phan = [];
            const dem = (so, chu) => { if (so) phan.push(`${so} ${chu}`); };
            dem(g.khuMoi.length, 'khu vực thêm mới'); dem(g.khu.length, 'khu vực sửa'); dem(g.khuXoa.length, 'khu vực xóa');
            dem(g.banMoi.length, 'bàn thêm mới'); dem(g.ban.length, 'bàn sửa/di chuyển'); dem(g.banXoa.length, 'bàn xóa');
            dem(g.vatTheMoi.length, 'phòng/cửa thêm mới'); dem(g.vatThe.length, 'phòng/cửa sửa/di chuyển'); dem(g.vatTheXoa.length, 'phòng/cửa xóa');
            return phan.join(', ');
        }

        // Lưu toàn bộ bản nháp một lần, có một popup xác nhận. Lỗi thì giữ nguyên bản nháp.
        luuBanNhap() {
            if (!this.soThayDoi()) { thongBao('Không có thay đổi để lưu.', 'thong-tin'); return; }
            const goi = this.taoGoiLuu();
            window.moXacNhanNghiepVu(`Lưu sơ đồ: ${this.moTaGoi(goi)}?`, async () => {
                const duLieuGui = new FormData();
                duLieuGui.append('duLieu', JSON.stringify(goi));
                duLieuGui.append('__RequestVerificationToken', document.querySelector('input[name="__RequestVerificationToken"]')?.value || '');
                const nutLuu = this.goc.querySelector('[data-sd-lenh="luu"]');
                nutLuu.disabled = true;
                try {
                    const phanHoi = await fetch('/SoDo/LuuBoCuc', { method: 'POST', body: duLieuGui, credentials: 'same-origin' });
                    const kq = await phanHoi.json().catch(() => ({ thongBao: `Máy chủ báo lỗi (mã ${phanHoi.status}).` }));
                    if (!phanHoi.ok || !kq.thanhCong) { thongBao(kq.thongBao || 'Không lưu được sơ đồ.', 'loi'); return; }
                    // Khu đang xem có thể là khu mới (mã tạm): sau khi lưu chọn lại theo tên.
                    const tenKhu = this.khuDangXem()?.ten;
                    this.nhap = taoBanNhap();
                    this.chon = null;
                    await this.nap();
                    const khuSauLuu = this.duLieu?.khu.find(k => k.ten === tenKhu);
                    if (khuSauLuu) { this.khuId = khuSauLuu.id; sessionStorage.setItem('enka-so-do-khu', khuSauLuu.id); this.veTatCa(); }
                    thongBao(kq.thongBao, 'thanh-cong');
                } catch {
                    thongBao('Mất kết nối khi lưu sơ đồ. Bản nháp vẫn còn, hãy thử lại.', 'loi');
                } finally {
                    nutLuu.disabled = false;
                }
            });
        }

        moPopupKhu(khu) {
            const form = document.querySelector('#sd-popup-khu form');
            form.reset();
            form.elements.id.value = khu?.id ?? 0;
            form.elements.ten.value = khu?.ten ?? '';
            form.elements.tang.value = khu?.tang ?? 1;
            document.getElementById('sd-tieu-de-khu').textContent = khu ? `Sửa khu vực ${khu.ten}` : 'Thêm khu vực';
            window.EnkaPopup.mo('sd-popup-khu');
        }

        moPopupBan(ban) {
            if (!this.duLieu.khu.length) { thongBao('Hãy thêm khu vực trước khi thêm bàn.', 'canh-bao'); return; }
            const form = document.querySelector('#sd-popup-ban form');
            form.reset();
            form.querySelector('[data-sd-chon-khu-form]').innerHTML = this.duLieu.khu.map(k => `<option value="${k.id}">${maHoa(k.ten)} (Tầng ${k.tang})</option>`).join('');
            form.elements.id.value = ban?.id ?? 0;
            form.elements.khuVucId.value = ban?.khuVucId ?? this.khuId;
            const tang = this.khuDangXem()?.tang;
            form.elements.soBan.value = ban?.soBan ?? (Math.max(0, ...this.duLieu.ban.filter(b => b.tang === tang).map(b => b.soBan)) + 1);
            form.elements.soCho.value = ban?.soCho ?? 4;
            form.querySelector(`input[name=hinhDang][value=${MA_HINH_GUI[ban?.hinhDang] || 'Vuong'}]`).checked = true;
            document.getElementById('sd-tieu-de-ban').textContent = ban ? `Sửa bàn ${ban.soBan}` : 'Thêm bàn';
            window.EnkaPopup.mo('sd-popup-ban');
        }

        moPopupVatThe(v) {
            if (!v) return;
            const form = document.querySelector('#sd-popup-vat-the form');
            form.elements.id.value = v.id;
            form.elements.ten.value = v.ten || '';
            document.getElementById('sd-tieu-de-vat-the').textContent = v.loai === 'Phong' ? 'Đổi tên phòng' : 'Đổi nhãn cửa';
            window.EnkaPopup.mo('sd-popup-vat-the');
        }
    }

    // Nút tăng/giảm số chỗ trong popup bàn.
    document.addEventListener('click', e => {
        const nut = e.target.closest('[data-sd-buoc]');
        if (!nut) return;
        const o = nut.parentElement.querySelector('input');
        o.value = Math.min(30, Math.max(1, (Number(o.value) || 1) + Number(nut.dataset.sdBuoc)));
    });

    // ======================================================================
    const dsSoDo = new Map();

    // Khởi tạo sơ đồ trên trang.
    function khoiTao(boChon, tuyChon = {}) {
        const goc = typeof boChon === 'string' ? document.querySelector(boChon) : boChon;
        if (!goc) return null;
        const sd = new SoDo(goc, tuyChon);
        dsSoDo.set(goc, sd);
        sd.nap();
        return sd;
    }

    // Popup chọn bàn / xem sơ đồ. Giữ tương thích với cách gọi cũ: cheDo "chon-ban", "mo-order", "xem".
    let sdPopup = null;
    function mo(tuyChon = {}) {
        const hop = document.getElementById('popup-so-do');
        if (!hop) return;
        const goc = hop.querySelector('[data-so-do]');
        const cheDoCu = tuyChon.cheDo || 'xem';
        const laChon = cheDoCu === 'chon-ban';
        if (!sdPopup) sdPopup = new SoDo(goc, {});
        sdPopup.tuyChon = {
            ...tuyChon,
            cheDo: laChon ? 'popup' : 'xem',
            khiBamBan: ban => {
                // Phục vụ: bấm vào bàn để mở hoặc tạo Order.
                if (cheDoCu === 'mo-order') { dong(); tuyChon.khiMoOrder?.(ban); }
            }
        };
        goc.dataset.cheDo = laChon ? 'popup' : 'xem';
        goc.classList.toggle('sd-popup', laChon);
        sdPopup.banChon = null;
        hop.querySelector('.enka-popup-dau h2').textContent = tuyChon.tieuDe || (laChon ? 'Chọn bàn cho khách' : 'Sơ đồ bàn');
        const nutDongY = hop.querySelector('[data-sd-dong-y]');
        nutDongY.hidden = !laChon;
        nutDongY.disabled = true;
        nutDongY.onclick = () => {
            if (!sdPopup.banChon) return;
            const ban = sdPopup.banChon;
            dong();
            tuyChon.khiDongY?.(ban);
        };
        hop.querySelector('.enka-popup-chan [data-dong-popup]').textContent = laChon ? 'Hủy bỏ' : 'Đóng';
        hop.querySelectorAll('[data-sd-quy-tac]').forEach(x => { x.hidden = !laChon; });
        if (window.EnkaPopup) window.EnkaPopup.mo('popup-so-do'); else hop.hidden = false;
        sdPopup.nap().then(() => { nutDongY.disabled = !sdPopup.banChon; });
    }
    function dong() {
        if (window.EnkaPopup) window.EnkaPopup.dong('popup-so-do'); else document.getElementById('popup-so-do').hidden = true;
    }

    window.EnkaSoDo = { khoiTao, mo, dong, kichThuocBan, viTriGhe };
})();
