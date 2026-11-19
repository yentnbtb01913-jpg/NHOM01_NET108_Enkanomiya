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
    function veNhap() {
        if (!dangNhapMoi || !danhSachDong) return;
        if (!cacDongNhap.length) {
            danhSachDong.innerHTML = '<div class="phuc-vu-trong" id="phuc-vu-nhap-trong">Chưa có món nào được chọn.</div>';
        } else {
            danhSachDong.innerHTML = cacDongNhap.map((dong, chiSo) => `
                <div class="phuc-vu-dong-order">
                    <button type="button" class="phuc-vu-ten-dong" data-phuc-vu-giam="${chiSo}"><strong>${maHoa(dong.ten)}</strong><small>${dong.ghiChu ? maHoa(dong.ghiChu) : 'Chưa lưu'}</small></button>
                    <span class="phuc-vu-dieu-chinh-sl"><button type="button" data-phuc-vu-giam="${chiSo}">-</button><b>${dong.soLuong}</b><button type="button" data-phuc-vu-tang="${chiSo}">+</button></span>
                    <strong class="phuc-vu-thanh-tien">${dinhDangTien.format(Number(dong.gia) * Number(dong.soLuong))}</strong>
                    <button type="button" class="phuc-vu-xoa-dong" data-phuc-vu-xoa="${chiSo}">Hủy</button>
                </div>`).join('');
        }
        const tong = tongNhap();
        const tongNhan = document.getElementById('phuc-vu-tong-tien');
        const trungBinh = document.getElementById('phuc-vu-trung-binh');
        if (tongNhan) tongNhan.textContent = dinhDangTien.format(tong);
        if (trungBinh) trungBinh.textContent = soNguoiNhap > 0 ? `TB ${dinhDangTien.format(Math.round(tong / soNguoiNhap))} đ / khách` : '';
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
        if (dongCu) dongCu.soLuong += 1;
        else {
            cacDongNhap.push({
                monId,
                ten: theMon.dataset.phucVuTen || 'Món ăn',
                gia: Number(theMon.dataset.phucVuGia || 0),
                soLuong: 1,
                ghiChu: ''
            });
        }
        veNhap();
    }

    // Lọc nhanh danh sách món theo tab và theo từ khóa, không tải lại màn hình POS.
    function locMon() {
        const loai = document.querySelector('.phuc-vu-tab-mon button.dang-chon')?.dataset.phucVuLoai || 'tatca';
        const tuKhoa = document.getElementById('phuc-vu-tim-mon')?.value.trim().toLocaleLowerCase('vi') || '';
        const cacThe = [...(luoiMon?.querySelectorAll('[data-phuc-vu-mon]') || [])];
        cacThe.forEach((theMon, chiSo) => {
            const duocTheoLoai = loai === 'tatca' || (loai === 'dac-trung' ? chiSo < 8 : theMon.dataset.phucVuLoaiMon === loai);
            const duocTheoTuKhoa = !tuKhoa || (theMon.dataset.phucVuTen || '').toLocaleLowerCase('vi').includes(tuKhoa);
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
        const chonBan = document.getElementById('phuc-vu-ban-chon');
        if (nhanBan) nhanBan.textContent = mangVeNhap ? 'Mang về' : (chonBan?.selectedOptions[0]?.text || 'Chọn bàn');
        if (nutKhach) nutKhach.textContent = `${soNguoiNhap} khách`;
        veNhap();
    }

    // Cài đặt các tương tác chỉ có trên nháp POS khi chưa có Order trong cơ sở dữ liệu.
    if (dangNhapMoi) {
        docNhap();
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

        document.getElementById('phuc-vu-huy-nhap')?.addEventListener('click', () => {
            cacDongNhap = [];
            banNhap = '';
            soNguoiNhap = 0;
            mangVeNhap = false;
            sessionStorage.removeItem(khoaNhap);
            capNhatThongTinNhap();
            window.EnkaUtil?.thongBao('Đã hủy nháp Order.');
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
        const nutTang = suKien.target.closest('[data-phuc-vu-tang]');
        const nutGiam = suKien.target.closest('[data-phuc-vu-giam]');
        const nutXoa = suKien.target.closest('[data-phuc-vu-xoa]');
        if (nutTang) {
            cacDongNhap[Number(nutTang.dataset.phucVuTang)].soLuong += 1;
            veNhap();
        } else if (nutGiam) {
            const chiSo = Number(nutGiam.dataset.phucVuGiam);
            cacDongNhap[chiSo].soLuong -= 1;
            if (cacDongNhap[chiSo].soLuong < 1) cacDongNhap.splice(chiSo, 1);
            veNhap();
        } else if (nutXoa) {
            cacDongNhap.splice(Number(nutXoa.dataset.phucVuXoa), 1);
            veNhap();
        }
    });

    // Lọc món ngay khi nhập để thao tác gọi món không bị gián đoạn.
    document.getElementById('phuc-vu-tim-mon')?.addEventListener('input', locMon);
    locMon();
})();
