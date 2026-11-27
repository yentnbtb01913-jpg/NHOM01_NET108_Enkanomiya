(() => {
    'use strict';

    // Khởi tạo trạng thái nháp chỉ cho màn hình POS Phục vụ.
    const gocPhucVu = document.querySelector('.phuc-vu-cukcuk');
    if (!gocPhucVu) return;
    const dangNhapMoi = gocPhucVu.dataset.dangNhapMoi === 'true';
    const khoaNhap = 'enka-phuc-vu-nhap';
    const luoiMon = document.getElementById('phuc-vu-luoi-mon');
    const danhSachDong = document.getElementById('phuc-vu-danh-sach-dong');
    const formTao = document.getElementById('phuc-vu-form-tao');
    const dinhDangTien = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    // Định dạng giống máy bán hàng: đơn giá 125.000,00 · số lượng 2,00 · thành tiền 250.000,0.
    const soHai = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const soMot = new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
    const bieuTuong = (ten, lop) => window.EnkaBieuTuong ? window.EnkaBieuTuong(ten, lop) : '';
    let chiSoChon = -1;
    let cacDongNhap = [];
    let banNhap = '';
    let soNguoiNhap = 0;
    let mangVeNhap = false;

    // Đọc nháp trong phiên trình duyệt để không mất món khi người dùng đổi tab nội bộ.
    function docNhap() {
        if (!dangNhapMoi) return;
        if (gocPhucVu.dataset.taoMoi === 'true') {
            sessionStorage.removeItem(khoaNhap);
            return;
        }
        try {
            const duLieu = JSON.parse(sessionStorage.getItem(khoaNhap) || '{}');
            cacDongNhap = Array.isArray(duLieu.cacDongNhap) ? duLieu.cacDongNhap : [];
            banNhap = duLieu.banNhap || '';
            soNguoiNhap = Number(duLieu.soNguoiNhap || 0);
            mangVeNhap = duLieu.mangVeNhap === true;
        } catch {
            cacDongNhap = [];
        }
    }

    // Lưu nháp cục bộ; máy chủ chỉ nhận dữ liệu khi nhân viên xác nhận Cất hoặc Gửi Bếp/Bar.
    function luuNhap() {
        if (!dangNhapMoi) return;
        sessionStorage.setItem(khoaNhap, JSON.stringify({ cacDongNhap, banNhap, soNguoiNhap, mangVeNhap }));
    }

    // Đóng hộp thoại nghiệp vụ theo cách dùng chung của hệ thống.
    function dongHop(id) {
        const hop = document.getElementById(id);
        if (!hop) return;
        if (typeof window.dongPanelNghiepVu === 'function') window.dongPanelNghiepVu(hop);
        else {
            hop.classList.add('hidden');
            hop.classList.remove('enka-modal-thao-tac');
        }
    }

    // Tính tổng tiền của nháp không bao gồm các dòng đã xóa.
    function tongNhap() {
        return cacDongNhap.reduce((tong, dong) => tong + Number(dong.gia || 0) * Number(dong.soLuong || 0), 0);
    }

    // Hiển thị lại các dòng món nháp, số lượng và tổng tiền ở nửa phải POS.
    // Dòng đang chọn (tô xanh) có ô sửa số lượng và nút X xóa dòng, giống CUKCUK.
    function veNhap() {
        if (!dangNhapMoi || !danhSachDong) return;
        if (chiSoChon >= cacDongNhap.length) chiSoChon = -1;
        if (!cacDongNhap.length) {
            danhSachDong.innerHTML = '<div class="pv-o-trong" id="phuc-vu-nhap-trong">Chưa có món nào được chọn.</div>';
        } else {
            danhSachDong.innerHTML = cacDongNhap.map((dong, chiSo) => {
                const chon = chiSo === chiSoChon;
                return `
                <div class="pv-dong ${chon ? 'dang-chon' : ''}" data-pv-chon="${chiSo}" data-pv-dong-tim="${maHoa(dong.ten)}">
                    <span class="pv-dong-icon chua-gui" title="Chưa lưu">${bieuTuong('pencil')}</span>
                    <span class="pv-dong-ten">${maHoa(dong.ten)} (${soHai.format(Number(dong.gia))}/${maHoa(dong.donVi || 'Suất')})${dong.ghiChu ? `<small>${maHoa(dong.ghiChu)}</small>` : ''}</span>
                    <span class="pv-dong-sl">${chon
                        ? `<input type="number" min="1" max="99" value="${dong.soLuong}" data-pv-sl="${chiSo}" aria-label="Số lượng ${maHoa(dong.ten)}">`
                        : soHai.format(Number(dong.soLuong))}</span>
                    <span class="pv-dong-tt">${soMot.format(Number(dong.gia) * Number(dong.soLuong))}</span>
                    ${chon
                        ? `<button type="button" class="pv-dong-xoa" data-phuc-vu-xoa="${chiSo}" aria-label="Xóa món">${bieuTuong('x', 'lon')}</button>`
                        : `<span class="pv-dong-menu-gia" aria-hidden="true">${bieuTuong('ellipsis-vertical', 'lon')}</span>`}
                </div>`;
            }).join('');
        }
        const tong = tongNhap();
        const tongNhan = document.getElementById('phuc-vu-tong-tien');
        const trungBinh = document.getElementById('phuc-vu-trung-binh');
        if (tongNhan) tongNhan.textContent = soMot.format(tong);
        if (trungBinh) trungBinh.title = soNguoiNhap > 0 ? `Bình quân ${dinhDangTien.format(Math.round(tong / soNguoiNhap))} đ / khách` : 'Chưa nhập số khách';
        capNhatTheMon();
        luuNhap();
    }

    // Mã hóa dữ liệu nháp trước khi đưa vào HTML do người dùng có thể nhập món khác.
    function maHoa(giaTri) {
        return String(giaTri ?? '').replace(/[&<>'"]/g, kyTu => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[kyTu]));
    }

    // Đánh dấu các thẻ món đang có trong nháp để nhân viên nhận biết số lượng đã chọn.
    function capNhatTheMon() {
        if (!dangNhapMoi) return;
        luoiMon?.querySelectorAll('[data-phuc-vu-mon]').forEach(theMon => {
            const monId = Number(theMon.dataset.phucVuMon);
            const soLuong = cacDongNhap.filter(dong => Number(dong.monId) === monId).reduce((tong, dong) => tong + Number(dong.soLuong), 0);
            theMon.classList.toggle('da-chon', soLuong > 0);
            theMon.dataset.phucVuSoLuong = soLuong > 0 ? String(soLuong) : '';
        });
    }

    // Thêm món thường vào nháp; chọn nhiều lần sẽ tăng số lượng của cùng một món.
    function themMonNhap(theMon) {
        const monId = Number(theMon.dataset.phucVuMon);
        const dongCu = cacDongNhap.find(dong => Number(dong.monId) === monId && !dong.ghiChu);
        if (dongCu) { dongCu.soLuong += 1; chiSoChon = cacDongNhap.indexOf(dongCu); }
        else {
            cacDongNhap.push({
                monId,
                ten: theMon.dataset.phucVuTen || 'Món ăn',
                donVi: theMon.dataset.phucVuDonVi || 'Suất',
                gia: Number(theMon.dataset.phucVuGia || 0),
                soLuong: 1,
                ghiChu: ''
            });
            chiSoChon = cacDongNhap.length - 1;
        }
        veNhap();
    }

    // Lọc nhanh danh sách món theo tab và theo từ khóa, không tải lại màn hình POS.
    function locMon() {
        const loai = document.querySelector('.phuc-vu-tab-mon button.dang-chon')?.dataset.phucVuLoai || 'tatca';
        const tuKhoa = document.getElementById('phuc-vu-tim-mon')?.value || '';
        const cacThe = [...(luoiMon?.querySelectorAll('[data-phuc-vu-mon]') || [])];
        cacThe.forEach(theMon => {
            // "Đặc trưng" lấy theo cờ món đặc trưng do Quản lý đánh dấu trong thực đơn.
            const duocTheoLoai = loai === 'tatca' || (loai === 'dac-trung' ? theMon.dataset.phucVuDacTrung === '1' : theMon.dataset.phucVuLoaiMon === loai);
            const chuoiTim = theMon.dataset.phucVuTim || theMon.dataset.phucVuTen || '';
            const duocTheoTuKhoa = window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(chuoiTim, tuKhoa) : chuoiTim.toLowerCase().includes(tuKhoa.trim().toLowerCase());
            theMon.hidden = !(duocTheoLoai && duocTheoTuKhoa);
        });
    }

    // Đặt các dòng nháp thành trường biểu mẫu để máy chủ kiểm tra và lưu Order thật.
    function datDuLieuGui() {
        if (!formTao) return false;
        formTao.querySelectorAll('[data-phuc-vu-dong-gui]').forEach(o => o.remove());
        if (!cacDongNhap.length) {
            window.EnkaUtil?.thongBao('Hãy chọn ít nhất một món trước khi cất Order.', 'loi');
            return false;
        }
        if (!mangVeNhap && !banNhap) {
            window.EnkaUtil?.thongBao('Hãy chọn bàn hoặc đổi hình thức sang mang về.', 'loi');
            return false;
        }
        cacDongNhap.forEach((dong, chiSo) => {
            const giaTri = {
                MonId: dong.monId || '',
                TenMon: dong.monId ? '' : dong.ten,
                DonGia: dong.gia,
                SoLuong: dong.soLuong,
                GhiChu: dong.ghiChu || ''
            };
            Object.entries(giaTri).forEach(([ten, giaTriDong]) => {
                const input = document.createElement('input');
                input.type = 'hidden';
                input.name = `danhSachMon[${chiSo}].${ten}`;
                input.value = String(giaTriDong);
                input.dataset.phucVuDongGui = '1';
                formTao.appendChild(input);
            });
        });
        document.getElementById('phuc-vu-ban-id').value = banNhap;
        document.getElementById('phuc-vu-so-nguoi').value = String(Math.max(1, soNguoiNhap));
        document.getElementById('phuc-vu-mang-ve').value = String(mangVeNhap);
        return true;
    }

    // Đồng bộ nhãn bàn trên đầu phiếu với thông tin nháp vừa được xác nhận.
    function capNhatThongTinNhap() {
        const nhanBan = document.getElementById('phuc-vu-nhan-ban');
        const nutKhach = document.getElementById('phuc-vu-nut-khach');
        const hinhThuc = document.getElementById('pv-hinh-thuc');
        const chonBan = document.getElementById('phuc-vu-ban-chon');
        if (hinhThuc) hinhThuc.textContent = mangVeNhap ? 'Mang về' : 'Tại bàn';
        if (nhanBan) nhanBan.textContent = mangVeNhap ? '—' : (chonBan?.selectedOptions[0]?.dataset.soBan || '');
        if (nutKhach) nutKhach.textContent = String(soNguoiNhap);
        veNhap();
    }

    // Cài đặt các tương tác chỉ có trên nháp POS khi chưa có Order trong cơ sở dữ liệu.
    if (dangNhapMoi) {
        docNhap();
        // Mở Order mới từ sơ đồ: chọn sẵn bàn vừa bấm.
        if (gocPhucVu.dataset.banChon) {
            banNhap = gocPhucVu.dataset.banChon;
            mangVeNhap = false;
            if (!soNguoiNhap) soNguoiNhap = 1;
        }
        const chonBan = document.getElementById('phuc-vu-ban-chon');
        const loaiPhucVu = document.getElementById('phuc-vu-loai-phuc-vu');
        const soKhach = document.getElementById('phuc-vu-khach-chon');
        if (chonBan) chonBan.value = banNhap;
        if (loaiPhucVu) loaiPhucVu.value = mangVeNhap ? 'mang-ve' : 'tai-ban';
        if (soKhach) soKhach.value = String(Math.max(1, soNguoiNhap || 1));
        capNhatThongTinNhap();
        veNhap();

        document.getElementById('phuc-vu-form-thong-tin')?.addEventListener('submit', suKien => {
            suKien.preventDefault();
            mangVeNhap = loaiPhucVu?.value === 'mang-ve';
            banNhap = mangVeNhap ? '' : (chonBan?.value || '');
            soNguoiNhap = Math.max(1, Math.min(99, Number(soKhach?.value || 1)));
            if (!mangVeNhap && !banNhap) {
                window.EnkaUtil?.thongBao('Hãy chọn bàn trống hoặc chọn mang về.', 'loi');
                return;
            }
            dongHop('phuc-vu-thong-tin');
            capNhatThongTinNhap();
            window.EnkaUtil?.thongBao('Đã cập nhật thông tin phục vụ.', 'thanh-cong');
        });

        document.getElementById('phuc-vu-form-mon-khac')?.addEventListener('submit', suKien => {
            suKien.preventDefault();
            const ten = document.getElementById('phuc-vu-ten-khac')?.value.trim() || '';
            const gia = Number(document.getElementById('phuc-vu-gia-khac')?.value || -1);
            const soLuong = Number(document.getElementById('phuc-vu-sl-khac')?.value || 0);
            const ghiChu = document.getElementById('phuc-vu-ghi-chu-khac')?.value.trim() || '';
            if (!ten || gia < 0 || !Number.isInteger(soLuong) || soLuong < 1 || soLuong > 99) {
                window.EnkaUtil?.thongBao('Nhập tên món, đơn giá và số lượng hợp lệ.', 'loi');
                return;
            }
            cacDongNhap.push({ monId: null, ten, gia, soLuong, ghiChu });
            suKien.currentTarget.reset();
            dongHop('phuc-vu-mon-khac');
            veNhap();
        });

        // Hủy bỏ Order nháp: hỏi xác nhận, xóa nháp rồi quay về danh sách Order.
        document.getElementById('phuc-vu-huy-nhap')?.addEventListener('click', () => {
            const huy = () => {
                sessionStorage.removeItem(khoaNhap);
                window.location.href = '/PhucVu/Index';
            };
            if (!cacDongNhap.length) { huy(); return; }
            if (typeof window.moXacNhanNghiepVu === 'function') window.moXacNhanNghiepVu('Hủy bỏ Order đang ghi? Các món chưa cất sẽ mất.', huy);
            else huy();
        });

        formTao?.addEventListener('submit', suKien => {
            if (!datDuLieuGui()) suKien.preventDefault();
        });
        document.querySelectorAll('[data-phuc-vu-luu]').forEach(nut => nut.addEventListener('click', () => {
            document.getElementById('phuc-vu-gui-bep').value = nut.dataset.phucVuLuu === 'gui' ? 'true' : 'false';
            document.getElementById('phuc-vu-tao-moi').value = nut.dataset.phucVuLuu === 'cat-them' ? 'true' : 'false';
        }));
    }

    // Xử lý các nút món, tab và dòng nháp bằng một điểm lắng nghe để tránh bỏ sót món mới.
    document.addEventListener('click', suKien => {
        const theMon = suKien.target.closest('[data-phuc-vu-mon]');
        if (theMon && !theMon.disabled) {
            if (dangNhapMoi) themMonNhap(theMon);
            else {
                const hop = document.getElementById('phuc-vu-them-mon');
                const truongMon = document.getElementById('phuc-vu-mon-id');
                const nhanMon = document.getElementById('phuc-vu-ten-mon-chon');
                if (hop && truongMon && nhanMon) {
                    truongMon.value = theMon.dataset.phucVuMon || '';
                    nhanMon.textContent = theMon.dataset.phucVuTen || '';
                    hop.classList.remove('hidden');
                    hop.classList.add('enka-modal-thao-tac');
                    hop.querySelector('[name="soLuong"]')?.focus();
                }
            }
            return;
        }
        const nutLoai = suKien.target.closest('[data-phuc-vu-loai]');
        if (nutLoai) {
            document.querySelectorAll('[data-phuc-vu-loai]').forEach(nut => nut.classList.toggle('dang-chon', nut === nutLoai));
            locMon();
            return;
        }
        if (!dangNhapMoi) return;
        const nutXoa = suKien.target.closest('[data-phuc-vu-xoa]');
        if (nutXoa) {
            const chiSo = Number(nutXoa.dataset.phucVuXoa);
            const xoa = () => { cacDongNhap.splice(chiSo, 1); chiSoChon = -1; veNhap(); };
            if (typeof window.moXacNhanNghiepVu === 'function') window.moXacNhanNghiepVu(`Xóa món "${cacDongNhap[chiSo].ten}" khỏi Order?`, xoa);
            else xoa();
            return;
        }
        if (suKien.target.closest('[data-pv-sl]')) return;
        const dongChon = suKien.target.closest('[data-pv-chon]');
        if (dongChon) {
            const chiSo = Number(dongChon.dataset.pvChon);
            chiSoChon = chiSoChon === chiSo ? -1 : chiSo;
            veNhap();
            danhSachDong.querySelector('[data-pv-sl]')?.select();
        }
    });

    // Sửa số lượng ngay trên dòng đang chọn (1–99).
    danhSachDong?.addEventListener('change', suKien => {
        const o = suKien.target.closest('[data-pv-sl]');
        if (!o || !dangNhapMoi) return;
        const soLuong = Math.round(Number(o.value));
        if (!Number.isInteger(soLuong) || soLuong < 1 || soLuong > 99) {
            window.EnkaUtil?.thongBao('Số lượng món phải từ 1 đến 99.', 'loi');
            veNhap();
            return;
        }
        cacDongNhap[Number(o.dataset.pvSl)].soLuong = soLuong;
        veNhap();
    });

    // Tìm món trong phiếu Order đang mở.
    document.getElementById('pv-tim-dong')?.addEventListener('input', suKien => {
        const tuKhoa = suKien.target.value;
        danhSachDong?.querySelectorAll('[data-pv-dong-tim]').forEach(dong => {
            dong.hidden = !(window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(dong.dataset.pvDongTim, tuKhoa) : true);
        });
    });

    // Nút mũi tên lên/xuống cuộn lưới món hoặc danh sách món của phiếu.
    document.addEventListener('click', suKien => {
        const nut = suKien.target.closest('[data-pv-cuon]');
        if (nut) {
            const vung = document.getElementById(nut.dataset.pvCuon);
            vung?.scrollBy({ top: Number(nut.dataset.huong) * vung.clientHeight * 0.8, behavior: 'smooth' });
        }
        // Đóng menu ⋮ của dòng món khi bấm ra ngoài hoặc chọn một thao tác.
        document.querySelectorAll('.pv-dong-menu[open]').forEach(menu => {
            if (!menu.contains(suKien.target) || suKien.target.closest('nav button')) menu.removeAttribute('open');
        });
    });

    // Lọc món ngay khi nhập để thao tác gọi món không bị gián đoạn.
    document.getElementById('phuc-vu-tim-mon')?.addEventListener('input', locMon);
    locMon();
})();
