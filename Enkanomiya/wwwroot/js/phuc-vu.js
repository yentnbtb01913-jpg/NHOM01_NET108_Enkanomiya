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

    // Cột nhóm món bên trái lưới món (Danh mục › Nhóm món). Tên nhóm so khớp không phân biệt hoa thường.
    const vungMon = document.querySelector('[data-pv-vung-mon]');
    const chuThuong = s => String(s || '').trim().toLocaleLowerCase('vi');
    const cacNutNhom = () => [...document.querySelectorAll('[data-pv-nhom]')];
    function chonNhom(nutNhom) {
        cacNutNhom().forEach(nut => {
            const dangChon = nut === nutNhom;
            nut.classList.toggle('dang-chon', dangChon);
            nut.setAttribute('aria-pressed', dangChon ? 'true' : 'false');
        });
    }

    // Lọc nhanh danh sách món theo tab, theo nhóm và theo từ khóa, không tải lại màn hình POS.
    function locMon() {
        const loai = document.querySelector('.phuc-vu-tab-mon button.dang-chon')?.dataset.phucVuLoai || 'tatca';
        const tuKhoa = document.getElementById('phuc-vu-tim-mon')?.value || '';
        const cacThe = [...(luoiMon?.querySelectorAll('[data-phuc-vu-mon]') || [])];
        // "Đặc trưng" lấy theo cờ món đặc trưng do Quản lý đánh dấu trong thực đơn.
        const duocTheoLoai = theMon => loai === 'tatca' || (loai === 'dac-trung' ? theMon.dataset.phucVuDacTrung === '1' : theMon.dataset.phucVuLoaiMon === loai);
        // Cột nhóm chỉ hiện các nhóm có món thuộc tab đang chọn; nhóm đang chọn bị ẩn thì quay về "Tất cả".
        const nhomTrongTab = new Set(cacThe.filter(duocTheoLoai).map(theMon => chuThuong(theMon.dataset.phucVuNhom)));
        cacNutNhom().forEach(nut => { if (nut.dataset.pvNhom) nut.hidden = !nhomTrongTab.has(chuThuong(nut.dataset.pvNhom)); });
        let nutNhom = document.querySelector('[data-pv-nhom].dang-chon');
        if (!nutNhom || nutNhom.hidden) { nutNhom = document.querySelector('[data-pv-nhom=""]'); chonNhom(nutNhom); }
        const nhom = chuThuong(nutNhom?.dataset.pvNhom);
        cacThe.forEach(theMon => {
            const chuoiTim = theMon.dataset.phucVuTim || theMon.dataset.phucVuTen || '';
            const duocTheoTuKhoa = window.EnkaTimKiem ? window.EnkaTimKiem.khopTuKhoa(chuoiTim, tuKhoa) : chuoiTim.toLowerCase().includes(tuKhoa.trim().toLowerCase());
            const duocTheoNhom = !nhom || chuThuong(theMon.dataset.phucVuNhom) === nhom;
            theMon.hidden = !(duocTheoLoai(theMon) && duocTheoNhom && duocTheoTuKhoa);
        });
    }

    // Thu gọn / mở cột nhóm; trình duyệt nhớ lựa chọn cho lần mở sau.
    const nutThuGonNhom = document.querySelector('[data-pv-thu-gon-nhom]');
    const khoaThuGonNhom = 'enka-phuc-vu-thu-gon-nhom';
    function datThuGonNhom(thuGon) {
        if (!vungMon || !nutThuGonNhom) return;
        vungMon.classList.toggle('pv-an-nhom', thuGon);
        nutThuGonNhom.setAttribute('aria-expanded', thuGon ? 'false' : 'true');
        const nhan = thuGon ? 'Mở cột nhóm món' : 'Thu gọn cột nhóm món';
        nutThuGonNhom.title = nhan;
        nutThuGonNhom.setAttribute('aria-label', nhan);
        nutThuGonNhom.innerHTML = bieuTuong(thuGon ? 'chevrons-right' : 'chevrons-left', 'lon');
    }
    nutThuGonNhom?.addEventListener('click', () => {
        const thuGon = !vungMon.classList.contains('pv-an-nhom');
        datThuGonNhom(thuGon);
        try { localStorage.setItem(khoaThuGonNhom, thuGon ? '1' : '0'); } catch { /* Trình duyệt chặn lưu trữ: chỉ áp dụng cho lần này. */ }
    });
    try { if (localStorage.getItem(khoaThuGonNhom) === '1') datThuGonNhom(true); } catch { /* Bỏ qua khi không đọc được. */ }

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

    // ===== Popup "Thêm món vào Order" (Order đã lưu): chọn số lượng, ghi chú rồi xác nhận thêm =====
    const formThemMon = document.getElementById('pv-form-them-mon');
    const oSoLuongThem = formThemMon?.elements.soLuong;
    const docSoLuongThem = () => {
        const so = Number(oSoLuongThem.value);
        return Number.isInteger(so) && so >= 1 && so <= 99 ? so : 0;
    };
    function capNhatThanhTienThem() {
        const so = docSoLuongThem();
        formThemMon.querySelector('[data-pv-tm-thanh-tien]').textContent = so
            ? dinhDangTien.format(so * Number(formThemMon.dataset.gia || 0)) + ' đ' : '—';
    }
    function moPopupThemMon(theMon) {
        if (!formThemMon) return;
        formThemMon.reset();
        formThemMon.elements.monId.value = theMon.dataset.phucVuMon || '';
        formThemMon.dataset.gia = theMon.dataset.phucVuGia || '0';
        formThemMon.dataset.ten = theMon.dataset.phucVuTen || '';
        formThemMon.querySelector('[data-pv-tm-ten]').textContent = theMon.dataset.phucVuTen || '';
        formThemMon.querySelector('[data-pv-tm-gia]').textContent =
            `${dinhDangTien.format(Number(theMon.dataset.phucVuGia || 0))} đ / ${theMon.dataset.phucVuDonVi || 'Suất'}`;
        // Dùng lại ảnh của thẻ món; món chưa có ảnh thì giữ biểu tượng mặc định.
        const oAnh = formThemMon.querySelector('[data-pv-tm-anh]');
        const anh = theMon.querySelector('.pv-mon-anh img');
        oAnh.innerHTML = anh ? `<img src="${anh.getAttribute('src')}" alt="">` : bieuTuong('utensils-crossed', 'lon');
        capNhatThanhTienThem();
        window.EnkaPopup?.mo('phuc-vu-them-mon');
        oSoLuongThem.focus();
        oSoLuongThem.select();
    }
    if (formThemMon) {
        formThemMon.addEventListener('click', suKien => {
            const nut = suKien.target.closest('[data-pv-tm-buoc]');
            if (!nut) return;
            const so = Math.min(99, Math.max(1, (docSoLuongThem() || 1) + Number(nut.dataset.pvTmBuoc)));
            oSoLuongThem.value = so;
            capNhatThanhTienThem();
        });
        oSoLuongThem.addEventListener('input', capNhatThanhTienThem);
        // Chạy trước hộp xác nhận chung (giao-dien.js): số lượng sai thì chặn, đúng thì đặt câu hỏi xác nhận.
        formThemMon.addEventListener('submit', suKien => {
            if (formThemMon.dataset.daXacNhan === '1') return;
            const so = docSoLuongThem();
            if (!so) {
                suKien.preventDefault();
                suKien.stopImmediatePropagation();
                window.EnkaUtil?.thongBao('Số lượng phải là số nguyên từ 1 đến 99.', 'loi');
                oSoLuongThem.focus();
                return;
            }
            const ghiChu = formThemMon.elements.ghiChu.value.trim();
            formThemMon.dataset.confirm = `Thêm ${so} × ${formThemMon.dataset.ten} vào Order${ghiChu ? ` (ghi chú: ${ghiChu})` : ''}?`;
        });
    }

    // Xử lý các nút món, tab và dòng nháp bằng một điểm lắng nghe để tránh bỏ sót món mới.
    document.addEventListener('click', suKien => {
        const theMon = suKien.target.closest('[data-phuc-vu-mon]');
        if (theMon && !theMon.disabled) {
            if (dangNhapMoi) themMonNhap(theMon);
            else moPopupThemMon(theMon);
            return;
        }
        const nutLoai = suKien.target.closest('[data-phuc-vu-loai]');
        if (nutLoai) {
            document.querySelectorAll('[data-phuc-vu-loai]').forEach(nut => nut.classList.toggle('dang-chon', nut === nutLoai));
            locMon();
            return;
        }
        const nutNhom = suKien.target.closest('[data-pv-nhom]');
        if (nutNhom) {
            chonNhom(nutNhom);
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
    // Đang tìm theo tên/mã thì tìm trong mọi nhóm của tab: bỏ chọn nhóm để không sót món.
    document.getElementById('phuc-vu-tim-mon')?.addEventListener('input', suKien => {
        if (suKien.target.value.trim()) chonNhom(document.querySelector('[data-pv-nhom=""]'));
        locMon();
    });
    locMon();

    // ===================== QUÉT MÃ VẠCH (util/quet-ma) =====================
    // Máy quét USB, gõ mã vạch rồi Enter ở ô tìm món, hoặc camera → thêm món giống như bấm vào thẻ món:
    // Order mới: cộng ngay 1 suất vào phiếu nháp; Order đang phục vụ: mở popup Thêm món (quét tiếp cùng món thì tăng số lượng).
    const oTimMon = document.getElementById('phuc-vu-tim-mon');
    const thongBaoQuet = (nd, loai) => window.EnkaUtil?.thongBao(nd, loai);
    const popupKhacDangMo = () => [...document.querySelectorAll('.enka-popup-chuan, .enka-modal')]
        .some(hop => !hop.hidden && hop.id !== 'phuc-vu-them-mon' && !hop.classList.contains('enka-quet-camera'));
    function themTheoMaVach(ma) {
        const theMon = luoiMon?.querySelector(`[data-phuc-vu-ma-vach="${CSS.escape(ma)}"]`);
        if (!theMon) { thongBaoQuet(`Không có món nào mang mã vạch ${ma} trong thực đơn đang bán.`, 'loi'); return; }
        const ten = theMon.dataset.phucVuTen || 'Món';
        if (theMon.disabled) { thongBaoQuet(`${ten}: đang hết món hoặc Order này không thêm món được nữa.`, 'loi'); return; }
        if (dangNhapMoi) {
            themMonNhap(theMon);
            thongBaoQuet(`Đã thêm 1 × ${ten} vào phiếu Order.`, 'thanh-cong');
            return;
        }
        const hopThem = document.getElementById('phuc-vu-them-mon');
        if (hopThem && !hopThem.hidden && formThemMon?.elements.monId.value === theMon.dataset.phucVuMon) {
            oSoLuongThem.value = Math.min(99, (docSoLuongThem() || 0) + 1);
            capNhatThanhTienThem();
            thongBaoQuet(`${ten}: số lượng ${oSoLuongThem.value}.`, 'thanh-cong');
        } else moPopupThemMon(theMon);
    }
    window.EnkaQuetMa?.lang({ dangBat: () => !popupKhacDangMo(), khiQuet: themTheoMaVach });
    // Gõ (hoặc dán) đủ mã vạch vào ô tìm món rồi Enter: thêm món, xóa ô tìm để lưới hiện lại đầy đủ.
    oTimMon?.addEventListener('keydown', suKien => {
        if (suKien.key !== 'Enter') return;
        const ma = oTimMon.value.trim();
        if (!window.EnkaQuetMa?.hopLe(ma)) return;
        suKien.preventDefault();
        oTimMon.value = '';
        locMon();
        themTheoMaVach(ma);
    });
    document.querySelector('[data-pv-quet-camera]')?.addEventListener('click', suKien => {
        suKien.preventDefault();
        window.EnkaQuetMa?.moCamera({ khiQuet: themTheoMaVach, lienTuc: dangNhapMoi });
    });
})();

// Đếm ngược thời gian còn được hủy món đã gửi Bếp/Bar (số phút đặt tại Chức năng nhân viên › Phục vụ).
// Hết giờ thì khóa nút Hủy món; máy chủ (HuyMonUtil) vẫn kiểm tra lại khi gửi.
(() => {
    'use strict';
    const dsDem = [...document.querySelectorAll('[data-pv-con-giay]')];
    if (!dsDem.length) return;
    const batDau = Date.now();
    const hai = n => String(n).padStart(2, '0');
    function capNhat() {
        const daQua = Math.floor((Date.now() - batDau) / 1000);
        dsDem.forEach(o => {
            const nut = o.closest('button');
            const con = Number(o.dataset.pvConGiay) - daQua;
            if (con > 0) {
                o.textContent = ` (còn ${hai(Math.floor(con / 60))}:${hai(con % 60)})`;
                return;
            }
            if (nut.disabled) return;
            nut.disabled = true;
            nut.title = `Đã quá ${nut.dataset.pvPhutHuy} phút kể từ lúc gửi Bếp/Bar, không được hủy món.`;
            o.textContent = ' (hết thời gian hủy)';
            // Popup Hủy món đang mở thì đóng lại để tránh gửi yêu cầu chắc chắn bị từ chối.
            const hop = document.getElementById(nut.dataset.toggle);
            if (hop && !hop.classList.contains('hidden')) {
                hop.classList.add('hidden');
                hop.classList.remove('enka-modal-thao-tac');
                window.EnkaUtil?.thongBao(nut.title, 'loi');
            }
        });
    }
    capNhat();
    setInterval(capNhat, 1000);
})();
