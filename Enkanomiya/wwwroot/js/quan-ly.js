/* ========================================================================
   ENKANOMIYA - THAO TÁC QUẢN LÝ
   Dùng chung với util.js; xử lý modal, biểu mẫu và kéo thả sơ đồ bàn.
   Không thông báo lưu thành công cho đến khi máy chủ xác nhận.
   ======================================================================== */
(() => {
    'use strict';
    const tienIch = window.EnkaUtil;
    if (!tienIch) return;

    // Gán dữ liệu vào form theo tên trường; không đẩy dữ liệu HTML từ người dùng.
    function ganGiaTri(form, duLieu) {
        for (const [ten, giaTri] of Object.entries(duLieu)) {
            const truong = form.elements.namedItem(ten);
            if (!truong || truong instanceof RadioNodeList) continue;
            if (truong.type === 'checkbox') truong.checked = giaTri === true;
            else if (truong.type !== 'file') truong.value = giaTri ?? '';
        }
    }

    // Chọn nhóm món trong ô "Nhóm thực đơn" (danh sách lấy từ Danh mục › Nhóm món).
    // Món cũ mang tên nhóm chưa có trong danh sách thì thêm tạm lựa chọn đó để không mất nhóm khi lưu.
    function chonNhomMon(form, tenNhom, themNeuThieu) {
        const o = form.elements.namedItem('nhom');
        if (!o || !tenNhom) return false;
        const luaChon = [...o.options].find(x => x.value.toLocaleLowerCase('vi') === String(tenNhom).toLocaleLowerCase('vi'));
        if (luaChon) { o.value = luaChon.value; return true; }
        if (!themNeuThieu) return false;
        o.add(new Option(tenNhom, tenNhom));
        o.value = tenNhom;
        return true;
    }

    // Chuyển dữ liệu SQL sang dạng tên trường của biểu mẫu món.
    function hienThiLoaiMon() {
        const form = document.getElementById('form-mon');
        if (!form) return;
        const loai = form.elements.namedItem('loaiMon').value;
        form.querySelectorAll('.chi-do-uong').forEach(x => x.hidden = loai !== 'Đồ uống');
        form.querySelectorAll('.chi-combo').forEach(x => x.hidden = loai !== 'Combo');
        const theCombo = form.querySelector('[data-the="mon-combo"]');
        const theDinhLuong = form.querySelector('[data-the="mon-dinh-luong"]');
        if (theCombo) theCombo.hidden = loai !== 'Combo';
        const duocDinhLuong = loai === 'Món ăn' || (loai === 'Đồ uống' && form.elements.namedItem('loaiDoUong').value === 'Pha chế');
        if (theDinhLuong) theDinhLuong.hidden = !duocDinhLuong;
        const theDangChon = form.querySelector('[data-the][aria-selected="true"]');
        if (theDangChon?.hidden) chuyenThe('mon-chung', false);
        form.querySelectorAll('#mon-combo input, #mon-combo select').forEach(x => x.disabled = loai !== 'Combo');
        form.querySelectorAll('#mon-dinh-luong input, #mon-dinh-luong select').forEach(x => x.disabled = !duocDinhLuong);

        if (form.elements.namedItem('id').value === '0') {
            form.elements.namedItem('donVi').value = loai === 'Đồ uống' ? 'Ly' : loai === 'Combo' ? 'Combo' : loai === 'Khác' ? 'Cái' : 'Suất';
            form.elements.namedItem('khuCheBien').value = loai === 'Đồ uống' ? 'Bar' : 'Bếp';
            // Món mới: gợi ý nhóm cùng tên với loại món nếu danh mục có, không thì giữ nhóm đầu danh sách.
            const oNhom = form.elements.namedItem('nhom');
            if (!chonNhomMon(form, loai === 'Đồ uống' ? 'Đồ uống' : loai === 'Khác' ? 'Khác' : 'Món ăn', false) && oNhom && oNhom.selectedIndex < 0) oNhom.selectedIndex = 0;
        }
    }

    // Khung giá chỉ được gửi khi người quản lý chủ động bật thay đổi theo thời giá.
    function hienThiGiaTheoGio() {
        const form = document.getElementById('form-mon');
        if (!form) return;
        const bat = form.elements.namedItem('thayDoiTheoThoiGia').checked;
        form.querySelectorAll('#mon-gia-gio input, #mon-gia-gio select').forEach(x => x.disabled = !bat);
    }

    // Mở đúng nội dung tab và giữ trạng thái chọn cho người dùng.
    function chuyenThe(ten, thongBao = true) {
        const form = document.getElementById('form-mon');
        if (!form || form.querySelector(`[data-the="${ten}"]`)?.hidden) return;
        const tenHienThi = {
            'mon-chung': 'Thông tin chung', 'mon-don-vi': 'Đơn vị chuyển đổi',
            'mon-so-thich': 'Sở thích phục vụ', 'mon-dinh-luong': 'Định lượng nguyên vật liệu',
            'mon-gia-gio': 'Giá theo khung giờ', 'mon-combo': 'Thành phần combo'
        };
        form.querySelectorAll('[data-the]').forEach(x => x.setAttribute('aria-selected', String(x.dataset.the === ten)));
        form.querySelectorAll('.enka-the-noi-dung').forEach(x => x.hidden = x.id !== ten);
        if (thongBao) tienIch.thongBao('Đã chuyển sang mục ' + (tenHienThi[ten] || 'chi tiết món') + '.');
    }

    // Thêm dòng từ template có sẵn, để các cột form khớp với model binding MVC.
    function themDong(idMau, idDanhSach, duLieu = {}) {
        const mau = document.getElementById(idMau);
        const danhSach = document.getElementById(idDanhSach);
        if (!mau || !danhSach) return;
        const dong = mau.content.firstElementChild.cloneNode(true);
        Object.entries(duLieu).forEach(([ten, giaTri]) => {
            const truong = dong.querySelector(`[name="${ten}"]`);
            if (truong) truong.value = giaTri;
        });
        danhSach.appendChild(dong);
        return dong;
    }

    // Đọc dữ liệu JSON từ thuộc tính do Razor mã hóa để mở biểu mẫu sửa.
    function docDong(nut, tenThuocTinh) {
        try { return JSON.parse(nut.closest('tr')?.dataset[tenThuocTinh] || '{}'); }
        catch { tienIch.thongBao('Không đọc được dữ liệu của dòng đã chọn.', 'loi'); return null; }
    }

    // Cập nhật phần xem trước ảnh, không tải file người dùng lên cho đến lúc bấm Cất.
    // Cùng quy tắc với TapTinUtil.DuongDanAnhMon: tên file ảnh mẫu nằm trong /images/mon-an,
    // ảnh tải lên đã là đường dẫn "/images/mon/...", ảnh vừa chọn là blob: để xem trước.
    function duongDanAnhMon(anh) {
        if (!anh) return '';
        if (/^(blob:|data:|\/images\/)/i.test(anh)) return anh;
        return '/images/mon-an/' + String(anh).split(/[\\/]/).pop();
    }

    function datAnhXemTruoc(duongDan) {
        duongDan = duongDanAnhMon(duongDan);
        const anh = document.getElementById('anh-xem-truoc');
        const macDinh = document.getElementById('anh-mac-dinh');
        if (!anh || !macDinh) return;
        anh.src = duongDan || '';
        anh.hidden = !duongDan;
        macDinh.hidden = Boolean(duongDan);
    }

    // Xóa toàn bộ các dòng thuộc popup trước khi Thêm hoặc tải dữ liệu Sửa.
    function xoaDanhSachMon() {
        ['danh-sach-combo', 'danh-sach-don-vi', 'danh-sach-so-thich', 'danh-sach-dinh-luong', 'danh-sach-gia-gio']
            .forEach(id => document.getElementById(id)?.replaceChildren());
    }

    // Tạo form món mới hoặc mở lại món đã có dữ liệu.
    function taoMon(loai) {
        const form = document.getElementById('form-mon');
        if (!form) return;
        form.reset();
        form.elements.namedItem('id').value = '0';
        form.elements.namedItem('loaiMon').value = loai;
        form.elements.namedItem('xoaAnh').value = 'false';
        form.dataset.daThayDoi = 'false';
        form.querySelector('[data-goi-y-thu-tu-mon]')?.setAttribute('hidden', '');
        xoaDanhSachMon();
        datAnhXemTruoc('');
        document.getElementById('tieu-de-hop-mon').textContent = `Thêm ${loai.toLowerCase()}`;
        hienThiLoaiMon();
        hienThiGiaTheoGio();
        chuyenThe('mon-chung', false);
        (window.EnkaPopup?.mo || tienIch.moHopThoai)('hop-mon');
        // form-mon.js: mã món tiếp theo, ô mã vạch, giá bán có dấu chấm (Sửa món gọi lại sau khi nạp dữ liệu món).
        window.EnkaFormMon?.napLai(true);
    }

    // Khi sửa món, tải toàn bộ cấu hình con từ máy chủ thay vì dùng dữ liệu hình thức.
    async function suaMon(nut) {
        const mon = docDong(nut, 'monJson');
        if (!mon) return;
        taoMon(mon.LoaiMon || 'Món ăn');
        const form = document.getElementById('form-mon');
        ganGiaTri(form, {
            id: mon.Id, ten: mon.Ten, maMon: mon.MaMon, tenNgonNguKhac: mon.TenNgonNguKhac,
            maVach: mon.MaVach, nhom: mon.Nhom,
            gia: mon.Gia, donVi: mon.DonVi, khuCheBien: mon.KhuCheBien,
            loaiMon: mon.LoaiMon, loaiDoUong: mon.LoaiDoUong,
            loaiCombo: mon.LoaiCombo, moTa: mon.MoTa, thuTuHienThi: mon.ThuTuHienThi,
            laMonDacTrung: mon.LaMonDacTrung, thayDoiTheoThoiGia: mon.ThayDoiTheoThoiGia,
            khongHienThiTrenThucDon: mon.KhongHienThiTrenThucDon, ngungBan: mon.NgungBan
        });
        chonNhomMon(form, mon.Nhom, true);
        datAnhXemTruoc(mon.Anh || '');
        document.getElementById('tieu-de-hop-mon').textContent = `Sửa món: ${mon.Ten}`;
        hienThiLoaiMon();
        hienThiGiaTheoGio();
        window.EnkaFormMon?.napLai(false);
        try {
            const taiMoRong = fetch(`/QuanLyMoRong/ChiTietMoRongMon?monId=${encodeURIComponent(mon.Id)}`, { credentials: 'same-origin' });
            const taiCombo = mon.LoaiMon === 'Combo'
                ? fetch(`/QuanLyMoRong/ThanhPhanCombo?comboId=${encodeURIComponent(mon.Id)}`, { credentials: 'same-origin' }) : null;
            const [phanHoiMoRong, phanHoiCombo] = await Promise.all([taiMoRong, taiCombo]);
            if (!phanHoiMoRong.ok || (phanHoiCombo && !phanHoiCombo.ok)) throw new Error('Không tải được cấu hình món.');
            const moRong = await phanHoiMoRong.json();
            (moRong.donVi || []).forEach(x => themDong('dong-don-vi-mau', 'danh-sach-don-vi', { donViChuyenDoi: x.donVi, tyLeChuyenDoi: x.tyLeQuyDoi }));
            (moRong.soThich || []).forEach(x => themDong('dong-so-thich-mau', 'danh-sach-so-thich', { soThichPhucVu: x.ten, giaSoThich: x.giaDieuChinh }));
            await window.EnkaDinhLuongMon?.nap(moRong.dinhLuong || []);
            (moRong.khungGio || []).forEach(x => themDong('dong-gia-gio-mau', 'danh-sach-gia-gio', { tenKhungGio: x.tenKhungGio, tuGio: x.tuGio, denGio: x.denGio, giaKhungGio: x.giaBan }));
            if (phanHoiCombo) (await phanHoiCombo.json()).forEach(x => themDong('dong-combo-mau', 'danh-sach-combo', { thanhPhanIds: x.monThanhPhanId, soLuongThanhPhan: x.soLuong }));
            form.dataset.daThayDoi = 'false';
        } catch (loi) { tienIch.thongBao(loi.message, 'loi'); }
    }

    // Gemini tạo một gợi ý; hệ thống không tự ghi mô tả hay tự lưu món.
    // Ô Mô tả đã có chữ thì hỏi trước khi thay; nút khóa trong lúc chờ để không gửi trùng.
    async function taoMoTaAi(nut) {
        const form = document.getElementById('form-mon');
        if (!form || nut.disabled) return;
        const truong = tenTruong => form.elements.namedItem(tenTruong);
        const ten = truong('ten');
        if (!ten.value.trim()) { ten.reportValidity(); tienIch.thongBao('Hãy nhập tên món trước khi tạo mô tả.', 'loi'); return; }
        const moTa = truong('moTa');
        if (moTa.value.trim() && !tienIch.xacNhan('Ô Mô tả đã có nội dung. Thay bằng mô tả do Gemini gợi ý?')) return;
        nut.disabled = true;
        const noiDungCu = nut.textContent;
        nut.textContent = 'Đang viết…';
        try {
            const ketQua = await tienIch.guiDuLieu('/QuanLyMoRong/TaoMoTaMon', {
                ten: ten.value, loaiMon: truong('loaiMon')?.value || '', nhom: truong('nhom')?.value || '',
                donVi: truong('donVi')?.value || '', tenNgonNguKhac: truong('tenNgonNguKhac')?.value || ''
            });
            if (ketQua.thanhCong && ketQua.moTa) {
                moTa.value = ketQua.moTa;
                form.dataset.daThayDoi = 'true';
                moTa.focus();
            }
        } catch { /* Thông báo lỗi đã do tiện ích chung hiển thị. */ }
        finally { nut.disabled = false; nut.textContent = noiDungCu; }
    }

    // Dùng modal AJAX cho công thức định lượng, không chuyển khỏi màn hình thực đơn.
    async function taiHopThoai(url) {
        const hop = document.getElementById('noi-dung-dinh-luong');
        if (!hop) return;
        hop.textContent = 'Đang tải dữ liệu...';
        (window.EnkaPopup?.mo || tienIch.moHopThoai)('hop-dinh-luong');
        try {
            const phanHoi = await fetch(url, { credentials: 'same-origin' });
            if (!phanHoi.ok) throw new Error('Không lấy được dữ liệu định lượng từ máy chủ.');
            hop.innerHTML = await phanHoi.text();
            tienIch.thongBao('Đã tải công thức định lượng.');
        } catch (loi) {
            hop.textContent = 'Không tải được dữ liệu.';
            tienIch.thongBao(loi.message, 'loi');
        }
    }

    // Biểu mẫu nguyên liệu hỗ trợ sửa trên đúng một cửa sổ, không tạo trang mới.
    function suaNguyenLieu(nut) {
        const n = docDong(nut, 'nlJson');
        if (!n) return;
        const form = document.getElementById('form-nguyen-lieu');
        if (!form) return;
        form.reset();
        ganGiaTri(form, {
            id: n.Id, ma: n.Ma, ten: n.Ten, donVi: n.DonVi,
            donViQuyDoi: n.DonViQuyDoi, tyLeQuyDoi: n.TyLeQuyDoi,
            giaDonVi: n.GiaDonVi
        });
        document.getElementById('tieu-de-nl').textContent = 'Sửa nguyên vật liệu';
        tienIch.moHopThoai('hop-nguyen-lieu');
    }

    // Dùng một giao diện cho phiếu nhập và phiếu xuất, bảo đảm có dòng chi tiết.
    function taoPhieu(loai) {
        const form = document.getElementById('form-phieu-kho');
        if (!form) return;
        form.reset();
        document.getElementById('loai-phieu-kho').value = loai;
        document.getElementById('tieu-de-phieu').textContent = `Thêm phiếu ${loai.toLowerCase()} kho`;
        document.getElementById('danh-sach-phieu-kho').replaceChildren();
        themDong('dong-phieu-kho-mau', 'danh-sach-phieu-kho');
        tienIch.moHopThoai('hop-phieu-kho');
    }

    // Chọn nguyên liệu bằng cửa sổ tra cứu riêng, thay cho danh sách chọn quá dài.
    let dongPhieuDangChon = null;

    // Đồng bộ mã nguyên liệu và khóa chính SQL vào dòng phiếu kho.
    function ganNguyenLieuChoDong(dong, ma, id, ten) {
        if (!dong) return;
        const oMa = dong.querySelector('.enka-ma-nguyen-lieu');
        const oId = dong.querySelector('[name="nguyenLieuId"]');
        if (!oMa || !oId) return;
        oMa.value = ma;
        oMa.title = `${ma} - ${ten}`;
        oId.value = id;
        oMa.setCustomValidity('');
    }

    // Khi người dùng nhập trực tiếp mã, chỉ tự chọn nếu trùng khớp duy nhất.
    function timNguyenLieuTheoMa(dong) {
        const oMa = dong.querySelector('.enka-ma-nguyen-lieu');
        const oId = dong.querySelector('[name="nguyenLieuId"]');
        if (!oMa || !oId) return;
        const ma = oMa.value.trim().toLocaleLowerCase('vi');
        const ketQua = [...document.querySelectorAll('[data-chon-nguyen-lieu]')]
            .filter(nut => nut.dataset.maNguyenLieu.toLocaleLowerCase('vi') === ma);
        if (ketQua.length === 1) {
            ganNguyenLieuChoDong(dong, ketQua[0].dataset.maNguyenLieu,
                ketQua[0].dataset.chonNguyenLieu, ketQua[0].dataset.tenNguyenLieu);
        } else {
            oId.value = '';
            oMa.setCustomValidity('Hãy nhập đúng mã nguyên liệu hoặc chọn từ danh sách.');
        }
    }

    // Sửa bàn; vị trí bàn đang được lưu độc lập bằng yêu cầu kéo thả AJAX.
    function suaBan(nut) {
        const ban = docDong(nut, 'banJson');
        if (!ban) return;
        const form = document.getElementById('form-ban');
        if (!form) return;
        form.reset();
        ganGiaTri(form, {
            id: ban.Id, soBan: ban.SoBan, tang: ban.Tang,
            soCho: ban.SoCho, khuVuc: ban.KhuVuc, hinhDang: ban.HinhDang
        });
        document.getElementById('tieu-de-ban').textContent = 'Sửa bàn';
        tienIch.moHopThoai('hop-ban');
    }

    // Sửa nhân viên, lựa chọn nhiều vai trò trên cùng một tài khoản.
    function suaNhanVien(nut) {
        const nv = docDong(nut, 'nvJson');
        if (!nv) return;
        const form = document.getElementById('form-nhan-vien');
        if (!form) return;
        form.reset();
        ganGiaTri(form, {
            id: nv.Id, tenDangNhap: nv.TenDangNhap, hoTen: nv.HoTen,
            dienThoai: nv.DienThoai, email: nv.Email
        });
        form.elements.namedItem('matKhau').required = false;
        const quyen = (nut.closest('tr')?.dataset.vaiTros || nv.VaiTro || '').split(',');
        form.querySelectorAll('[name="vaiTros"]').forEach(x => x.checked = quyen.includes(x.value));
        document.getElementById('tieu-de-nhan-vien').textContent = 'Sửa nhân viên';
        tienIch.moHopThoai('hop-nhan-vien');
    }

    // Sửa khách hàng mà không tạo biểu mẫu nằm trong hàng dữ liệu.
    function suaKhach(nut) {
        const khach = docDong(nut, 'khachJson');
        if (!khach) return;
        const form = document.getElementById('form-khach');
        if (!form) return;
        form.reset();
        ganGiaTri(form, {
            id: khach.Id, ten: khach.Ten, sdt: khach.DienThoai,
            diaChi: khach.DiaChi, vip: khach.VIP
        });
        document.getElementById('tieu-de-khach').textContent = 'Sửa khách hàng';
        tienIch.moHopThoai('hop-khach');
    }

    // Các thao tác mở modal, chuyển tab và thêm/xóa dòng dùng một trình xử lý.
    document.addEventListener('click', async e => {
        const nut = e.target.closest('button');
        if (!nut) return;
        if (nut.hasAttribute('data-tao-mon')) taoMon(nut.dataset.taoMon);
        if (nut.hasAttribute('data-sua-mon')) await suaMon(nut);
        if (nut.hasAttribute('data-the')) chuyenThe(nut.dataset.the);
        if (nut.hasAttribute('data-tao-mo-ta-ai')) await taoMoTaAi(nut);
        if (nut.hasAttribute('data-xoa-anh')) {
            const formMon = document.getElementById('form-mon');
            if (formMon) {
                formMon.elements.namedItem('anhMoi').value = '';
                formMon.elements.namedItem('xoaAnh').value = 'true';
                formMon.dataset.daThayDoi = 'true';
                datAnhXemTruoc('');
            }
        }
        if (nut.hasAttribute('data-tai-popup')) await taiHopThoai(nut.dataset.taiPopup);
        if (nut.id === 'them-thanh-phan-combo') themDong('dong-combo-mau', 'danh-sach-combo');
        if (nut.hasAttribute('data-them-dong')) {
            themDong(nut.dataset.themDong, nut.dataset.vao);
            hienThiLoaiMon();
            hienThiGiaTheoGio();
            tienIch.thongBao('Đã thêm một dòng nhập liệu.');
        }
        if (nut.hasAttribute('data-xoa-dong')) {
            nut.closest('.enka-kho-hang, .enka-dong-cau-hinh, .enka-dong-gia-gio')?.remove();
            document.getElementById('form-mon')?.setAttribute('data-da-thay-doi', 'true');
            tienIch.thongBao('Đã xóa dòng khỏi biểu mẫu. Chưa thay đổi dữ liệu đã lưu.');
        }
        if (nut.hasAttribute('data-sua-nguyen-lieu')) suaNguyenLieu(nut);
        if (nut.hasAttribute('data-tao-phieu')) taoPhieu(nut.dataset.taoPhieu);
        if (nut.hasAttribute('data-mo-chon-nguyen-lieu')) {
            dongPhieuDangChon = nut.closest('.enka-kho-hang');
            const oTim = document.getElementById('tim-chon-nguyen-lieu');
            if (oTim) { oTim.value = ''; tienIch.locBang('bang-chon-nguyen-lieu', ''); }
            tienIch.moHopThoai('hop-chon-nguyen-lieu');
            oTim?.focus();
        }
        if (nut.hasAttribute('data-chon-nguyen-lieu')) {
            if (!dongPhieuDangChon?.isConnected) {
                tienIch.thongBao('Không tìm thấy dòng phiếu kho đang chọn.', 'loi');
            } else {
                ganNguyenLieuChoDong(dongPhieuDangChon, nut.dataset.maNguyenLieu,
                    nut.dataset.chonNguyenLieu, nut.dataset.tenNguyenLieu);
                tienIch.dongHopThoai('hop-chon-nguyen-lieu');
                dongPhieuDangChon.querySelector('[name="soLuong"]')?.focus();
                tienIch.thongBao('Đã chọn nguyên liệu ' + nut.dataset.maNguyenLieu + '.');
            }
        }
        if (nut.hasAttribute('data-sua-ban')) suaBan(nut);
        if (nut.hasAttribute('data-sua-nhan-vien')) suaNhanVien(nut);
        if (nut.hasAttribute('data-sua-khach')) suaKhach(nut);
        if (nut.hasAttribute('data-tao-ban')) {
            const form = document.getElementById('form-ban');
            if (form) { form.reset(); form.elements.namedItem('id').value = 0; }
            document.getElementById('tieu-de-ban').textContent = 'Thêm bàn';
            tienIch.moHopThoai('hop-ban');
        }
        if (nut.hasAttribute('data-tao-nhan-vien')) {
            const form = document.getElementById('form-nhan-vien');
            if (form) { form.reset(); form.elements.namedItem('id').value = 0; form.elements.namedItem('matKhau').required = true; }
            document.getElementById('tieu-de-nhan-vien').textContent = 'Thêm nhân viên';
            tienIch.moHopThoai('hop-nhan-vien');
        }
        if (nut.hasAttribute('data-tao-khach')) {
            const form = document.getElementById('form-khach');
            if (form) { form.reset(); form.elements.namedItem('id').value = 0; }
            document.getElementById('tieu-de-khach').textContent = 'Thêm khách hàng';
            tienIch.moHopThoai('hop-khach');
        }
    });

    // Cho phép nhấn Enter trong bảng phiếu kho để nhập nhanh dòng kế tiếp.
    document.addEventListener('keydown', e => {
        if (e.key !== 'Enter') return;
        const dong = e.target.closest('#danh-sach-phieu-kho .enka-kho-hang');
        if (!dong) return;
        e.preventDefault();
        const moi = themDong('dong-phieu-kho-mau', 'danh-sach-phieu-kho');
        moi?.querySelector('select')?.focus();
        tienIch.thongBao('Đã thêm dòng nguyên liệu tiếp theo.');
    });

    // Tìm kiếm trong hộp lựa chọn, không gửi yêu cầu thừa tới máy chủ.
    document.addEventListener('input', e => {
        if (e.target.closest('#form-mon')) e.target.closest('#form-mon').dataset.daThayDoi = 'true';
        if (e.target.matches('#tim-chon-nguyen-lieu')) {
            tienIch.locBang('bang-chon-nguyen-lieu', e.target.value);
        }
        if (e.target.matches('.enka-ma-nguyen-lieu')) {
            const dong = e.target.closest('.enka-kho-hang');
            if (dong) {
                dong.querySelector('[name="nguyenLieuId"]').value = '';
                e.target.setCustomValidity('');
            }
        }
    });

    // Kiểm tra mã nhập tay trước khi lập phiếu; không bao giờ gửi ID rỗng.
    document.addEventListener('change', e => {
        const formMon = e.target.closest('#form-mon');
        if (formMon) formMon.dataset.daThayDoi = 'true';
        if (e.target.matches('.enka-ma-nguyen-lieu'))
            timNguyenLieuTheoMa(e.target.closest('.enka-kho-hang'));
        if (e.target.matches('#loaiMon, [name="loaiDoUong"]')) hienThiLoaiMon();
        if (e.target.matches('[name="thayDoiTheoThoiGia"]')) hienThiGiaTheoGio();
        if (e.target.matches('#form-mon [name="anhMoi"]')) {
            const tep = e.target.files?.[0];
            if (!tep) return;
            if (!/^image\/(png|jpeg|webp)$/.test(tep.type) || tep.size > 3 * 1024 * 1024) {
                e.target.value = '';
                tienIch.thongBao('Ảnh phải là PNG, JPG hoặc WEBP và không quá 3 MB.', 'loi');
                return;
            }
            datAnhXemTruoc(URL.createObjectURL(tep));
            formMon.elements.namedItem('xoaAnh').value = 'false';
        }
    });
    // Thêm/Sửa món: dữ liệu hợp lệ thì hỏi xác nhận bằng popup chung (giao-dien.js) trước khi lưu.
    // Gắn trực tiếp lên form để chạy trước bộ xác nhận chung ở cấp document.
    const formMonXacNhan = document.getElementById('form-mon');
    // Thứ tự món trong nhóm không trùng: hỏi máy chủ món nào sẽ bị dời để báo dưới ô và đưa vào câu xác nhận.
    async function xemTruocThuTuMon() {
        const f = formMonXacNhan;
        const q = new URLSearchParams({ id: f.elements.namedItem('id').value || '0', nhom: f.elements.namedItem('nhom').value || '',
            thuTu: f.elements.namedItem('thuTuHienThi').value || '0', ten: f.elements.namedItem('ten').value.trim() || 'Món đang nhập' });
        try {
            const ph = await fetch(`/QuanLyMoRong/XemTruocThuTuMon?${q}`, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
            return ph.ok ? await ph.json() : { moTa: '' };
        } catch { return { moTa: '' }; }
    }
    let henGioThuTu = 0;
    function capNhatGoiYThuTuMon() {
        clearTimeout(henGioThuTu);
        henGioThuTu = setTimeout(async () => {
            const o = formMonXacNhan?.querySelector('[data-goi-y-thu-tu-mon]');
            if (!o) return;
            const kq = await xemTruocThuTuMon();
            o.hidden = !kq.moTa;
            o.textContent = kq.moTa ? `Số này đã có món dùng trong nhóm. Khi lưu sẽ dời: ${kq.moTa}.` : '';
        }, 250);
    }
    formMonXacNhan?.addEventListener('input', e => { if (e.target.name === 'thuTuHienThi') capNhatGoiYThuTuMon(); });
    formMonXacNhan?.addEventListener('change', e => { if (e.target.name === 'nhom') capNhatGoiYThuTuMon(); });
    document.addEventListener('click', e => {
        if (e.target.closest('[data-danh-lai-thu-tu-mon]')) document.getElementById('form-danh-lai-thu-tu-mon')?.requestSubmit();
    });
    formMonXacNhan?.addEventListener('submit', e => {
        if (formMonXacNhan.dataset.daXacNhan === '1') return;
        delete formMonXacNhan.dataset.confirm;
        // Còn trường chưa hợp lệ thì để util.js báo lỗi, chưa hỏi xác nhận.
        if (!formMonXacNhan.checkValidity()) return;
        // Lần đầu: hỏi máy chủ thứ tự sẽ dời món nào, rồi gửi lại để popup xác nhận nói rõ.
        if (formMonXacNhan.dataset.daXemThuTu !== '1') {
            e.preventDefault(); e.stopImmediatePropagation();
            const nutGui = e.submitter;
            xemTruocThuTuMon().then(kq => {
                formMonXacNhan.dataset.cauThuTu = kq.moTa ? ` Thứ tự đã có món dùng trong nhóm, các món sau sẽ lùi xuống 1: ${kq.moTa}.` : '';
                formMonXacNhan.dataset.daXemThuTu = '1';
                formMonXacNhan.requestSubmit(nutGui || undefined);
            });
            return;
        }
        delete formMonXacNhan.dataset.daXemThuTu;
        const ten = formMonXacNhan.elements.namedItem('ten').value.trim();
        const laSua = formMonXacNhan.elements.namedItem('id').value !== '0';
        const them = e.submitter?.value === 'true' ? ' rồi mở popup để thêm món tiếp theo' : '';
        formMonXacNhan.dataset.confirm = (laSua ? `Lưu thay đổi món "${ten}"${them}?` : `Thêm món "${ten}" vào thực đơn${them}?`)
            + (formMonXacNhan.dataset.cauThuTu || '');
    });

    document.addEventListener('submit', e => {
        if (e.target.id !== 'form-phieu-kho') return;
        const dongChuaChon = [...e.target.querySelectorAll('#danh-sach-phieu-kho .enka-kho-hang')]
            .find(dong => !dong.querySelector('[name="nguyenLieuId"]')?.value);
        if (dongChuaChon) {
            e.preventDefault();
            const oMa = dongChuaChon.querySelector('.enka-ma-nguyen-lieu');
            oMa.setCustomValidity('Hãy chọn nguyên liệu trong danh sách.');
            oMa.reportValidity();
            tienIch.thongBao('Chưa chọn nguyên liệu hợp lệ cho một dòng phiếu kho.', 'loi');
        }
    }, true);

    // Kéo thả bàn theo tỷ lệ phần trăm và lưu vào SQL bằng AJAX, có CSRF.
    function khoiTaoSoDo() {
        const canvas = document.querySelector('.enka-so-do-canvas');
        if (!canvas) return;
        canvas.querySelectorAll('.enka-ban').forEach(ban => {
            let keo = null;
            ban.addEventListener('pointerdown', e => {
                if (e.target.closest('button')) return;
                e.preventDefault();
                keo = {x: e.clientX, y: e.clientY, cuX: parseFloat(ban.dataset.x || '0'), cuY: parseFloat(ban.dataset.y || '0')};
                ban.setPointerCapture(e.pointerId);
            });
            ban.addEventListener('pointermove', e => {
                if (!keo) return;
                const x = Math.min(94, Math.max(0, keo.cuX + (e.clientX - keo.x) / canvas.clientWidth * 100));
                const y = Math.min(90, Math.max(0, keo.cuY + (e.clientY - keo.y) / canvas.clientHeight * 100));
                ban.style.left = `${x}%`;
                ban.style.top = `${y}%`;
                ban.dataset.x = x;
                ban.dataset.y = y;
            });
            ban.addEventListener('pointerup', async e => {
                if (!keo) return;
                ban.releasePointerCapture(e.pointerId);
                const viTriCu = keo;
                keo = null;
                const x = Number(ban.dataset.x || '0'), y = Number(ban.dataset.y || '0');
                if (Math.abs(x - viTriCu.cuX) < 0.03 && Math.abs(y - viTriCu.cuY) < 0.03) return;
                try {
                    const ketQua = await tienIch.guiDuLieu(canvas.dataset.duongDanLuu, {
                        id: ban.dataset.id, toaDoX: x, toaDoY: y
                    });
                    if (!ketQua.thanhCong) throw new Error(ketQua.thongBao || 'Lưu không thành công.');
                } catch {
                    ban.style.left = `${viTriCu.cuX}%`;
                    ban.style.top = `${viTriCu.cuY}%`;
                    ban.dataset.x = viTriCu.cuX;
                    ban.dataset.y = viTriCu.cuY;
                }
            });
        });
    }
    // Nhấp đúp trên bàn mở thông tin, phù hợp thao tác sửa số bàn trong video.
    document.addEventListener('dblclick', e => {
        const nut = e.target.closest('.enka-ban');
        if (nut) {
            const form = document.getElementById('form-ban');
            if (!form) return;
            let ban;
            try { ban = JSON.parse(nut.dataset.banJson || '{}'); } catch { return; }
            form.reset();
            ganGiaTri(form, { id: ban.Id, soBan: ban.SoBan, tang: ban.Tang,
                soCho: ban.SoCho, khuVuc: ban.KhuVuc, hinhDang: ban.HinhDang });
            document.getElementById('tieu-de-ban').textContent = 'Sửa bàn';
            tienIch.moHopThoai('hop-ban');
        }
    });

    // Chọn khu vực tự động gán tầng theo khu vực đã khai báo.
    document.addEventListener('change', e => {
        if (!e.target.matches('#khu-cua-ban')) return;
        const tang = e.target.selectedOptions[0]?.dataset.tang;
        const form = document.getElementById('form-ban');
        if (tang && form) form.elements.namedItem('tang').value = tang;
    });
    // Lưới thực đơn chỉ nhận đúng 100 dòng mỗi lần từ máy chủ, kể cả khi người dùng lọc dữ liệu.
    function khoiTaoBangThucDon() {
        const bang = document.getElementById('bang-thuc-don');
        if (!bang || !bang.dataset.url) return;

        const thanBang = bang.tBodies[0];
        const cacOloc = [...bang.querySelectorAll('[data-loc-cot]')];
        const phanTrang = document.querySelector('.enka-phan-trang-thuc-don');
        const oTrang = phanTrang?.querySelector('[data-trang-hien-tai]');
        const oTongTrang = phanTrang?.querySelector('[data-tong-trang]');
        const oKetQua = phanTrang?.querySelector('[data-ket-qua-thuc-don]');
        const nutNhanBan = document.querySelector('[data-nhan-ban-mon]');
        const nutSua = document.querySelector('[data-sua-mon-da-chon]');
        const nutXoa = document.querySelector('[data-xoa-mon]');
        const kichThuocTrang = 100;
        let dongDaChon = null;
        let trang = 1;
        let tongSo = 0;
        let phienTai = 0;
        let henLoc = 0;

        function chuyenMonChoBieuMau(mon) {
            return {
                Id: mon.id, Ten: mon.ten, MaMon: mon.maMon, TenNgonNguKhac: mon.tenNgonNguKhac,
                MaVach: mon.maVach, Nhom: mon.nhom, Gia: mon.gia, DonVi: mon.donVi,
                KhuCheBien: mon.khuCheBien, LoaiMon: mon.loaiMon, LoaiDoUong: mon.loaiDoUong,
                LoaiCombo: mon.loaiCombo, MoTa: mon.moTa, ThuTuHienThi: mon.thuTuHienThi,
                LaMonDacTrung: mon.laMonDacTrung, ThayDoiTheoThoiGia: mon.thayDoiTheoThoiGia,
                KhongHienThiTrenThucDon: mon.khongHienThiTrenThucDon, NgungBan: mon.ngungBan, Anh: mon.anh
            };
        }

        function taoO(noiDung) {
            const o = document.createElement('td');
            o.textContent = noiDung ?? '';
            return o;
        }

        function taoNut(noiDung, thuocTinh = {}) {
            const nut = document.createElement('button');
            nut.type = 'button';
            nut.className = 'enka-nut';
            nut.textContent = noiDung;
            Object.entries(thuocTinh).forEach(([ten, giaTri]) => { nut.dataset[ten] = giaTri; });
            return nut;
        }

        function dinhDangTien(gia) {
            return new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 }).format(Number(gia) || 0);
        }

        function hienThiThongBaoTrongBang(noiDung) {
            thanBang.replaceChildren();
            const dong = document.createElement('tr');
            const o = document.createElement('td');
            o.colSpan = 10;
            o.className = 'enka-trong';
            o.textContent = noiDung;
            dong.appendChild(o);
            thanBang.appendChild(dong);
        }

        function veDong(mon) {
            const dong = document.createElement('tr');
            dong.dataset.monId = String(mon.id);
            dong.dataset.monJson = JSON.stringify(chuyenMonChoBieuMau(mon));
            dong.append(
                taoO(mon.maMon || `MON${String(mon.id).padStart(3, '0')}`),
                taoO(mon.ten),
                taoO([mon.loaiMon, mon.loaiDoUong].filter(Boolean).join(' - ')),
                taoO(mon.nhom),
                taoO(mon.donVi),
                taoO(dinhDangTien(mon.gia)),
                taoO(mon.khuCheBien)
            );
            // Định lượng NVL như CUKCUK: bấm để mở Sửa món tại thẻ Định lượng nguyên vật liệu.
            const oDinhLuong = document.createElement('td');
            if (mon.canDinhLuong) {
                const nutDl = taoNut(mon.coDinhLuong ? 'Đã thiết lập' : 'Chưa thiết lập', { suaMon: '', the: 'mon-dinh-luong' });
                nutDl.className = 'dl-chu'; // chữ thường như CukCuk, không khung nút
                oDinhLuong.appendChild(nutDl);
            }
            const oNgungBan = document.createElement('td');
            oNgungBan.className = 'cot-ngung-ban';
            const oTick = document.createElement('input');
            oTick.type = 'checkbox'; oTick.disabled = true; oTick.checked = !!mon.ngungBan; oTick.setAttribute('aria-label', 'Ngừng bán');
            oNgungBan.appendChild(oTick);
            if (mon.ngungBan) dong.classList.add('mon-ngung-ban');
            // Cột Mã vạch (thay cột Thao tác): hình mã vạch EAN-13 + dãy số. Sửa món: nhấp đúp dòng hoặc nút Sửa trên thanh công cụ.
            const oMaVach = document.createElement('td');
            oMaVach.className = 'cot-ma-vach';
            if (mon.maVach) {
                const hinh = window.EnkaMaVach?.tao(mon.maVach, { cao: 16 });
                if (hinh) oMaVach.appendChild(hinh);
                const so = document.createElement('span');
                so.className = 'ma-vach-so';
                so.textContent = mon.maVach;
                oMaVach.appendChild(so);
            }
            dong.append(oDinhLuong, oNgungBan, oMaVach);
            return dong;
        }

        function capNhatNut() {
            const coChon = Boolean(dongDaChon?.isConnected && dongDaChon.dataset.monId);
            [nutNhanBan, nutSua, nutXoa].forEach(nut => {
                if (nut) nut.disabled = !coChon;
            });
        }

        function capNhatChan() {
            const tongTrang = Math.max(1, Math.ceil(tongSo / kichThuocTrang));
            const batDau = tongSo === 0 ? 0 : (trang - 1) * kichThuocTrang + 1;
            const ketThuc = Math.min(trang * kichThuocTrang, tongSo);
            if (oTrang) oTrang.textContent = String(trang);
            if (oTongTrang) oTongTrang.textContent = String(tongTrang);
            if (oKetQua) oKetQua.textContent = tongSo === 0
                ? 'Không có dữ liệu'
                : `Hiển thị ${batDau} - ${ketThuc} trên ${tongSo} kết quả`;
            phanTrang?.querySelectorAll('[data-chuyen-trang]').forEach(nut => {
                const huong = nut.dataset.chuyenTrang;
                nut.disabled = tongSo === 0 || (trang === 1 && (huong === 'dau' || huong === 'truoc')) ||
                    (trang === tongTrang && (huong === 'sau' || huong === 'cuoi'));
            });
            capNhatNut();
        }

        function chonDong(dong) {
            if (!dong?.dataset.monId) return;
            dongDaChon?.classList.remove('enka-dong-duoc-chon');
            dongDaChon?.removeAttribute('aria-selected');
            dongDaChon = dong;
            dong.classList.add('enka-dong-duoc-chon');
            dong.setAttribute('aria-selected', 'true');
            capNhatNut();
        }

        function layDongChon() {
            if (dongDaChon?.isConnected && dongDaChon.dataset.monId) return dongDaChon;
            tienIch.thongBao('Hãy chọn một món trong lưới dữ liệu trước.', 'loi');
            return null;
        }

        function taoThamSo(trangCanLay) {
            const thamSo = new URLSearchParams({ trang: String(trangCanLay) });
            const tenThamSo = ['maMon', 'ten', 'loaiMon', 'nhom', 'donVi', 'gia', 'khuCheBien', 'dinhLuong', 'ngungBan', 'maVach'];
            cacOloc.slice(0, tenThamSo.length).forEach((oLoc, chiSo) => {
                const giaTri = oLoc.value.trim();
                if (giaTri) thamSo.set(tenThamSo[chiSo], giaTri);
            });
            return thamSo;
        }

        async function taiDuLieu(trangCanLay = trang) {
            const phien = ++phienTai;
            dongDaChon = null;
            capNhatNut();
            tienIch.hienThiDangTai('Đang lấy dữ liệu...');
            try {
                const phanHoi = await fetch(`${bang.dataset.url}?${taoThamSo(trangCanLay)}`, {
                    credentials: 'same-origin', headers: { Accept: 'application/json' }
                });
                const ketQua = await phanHoi.json().catch(() => ({}));
                if (!phanHoi.ok) throw new Error(ketQua.thongBao || 'Không thể lấy dữ liệu thực đơn.');
                if (phien !== phienTai) return;

                const duLieu = ketQua.duLieu || ketQua.DuLieu || [];
                tongSo = Number(ketQua.tongSo ?? ketQua.TongSo ?? 0);
                trang = Number(ketQua.trang ?? ketQua.Trang ?? 1);
                thanBang.replaceChildren();
                if (duLieu.length === 0) hienThiThongBaoTrongBang('Không có món phù hợp.');
                else duLieu.forEach(mon => thanBang.appendChild(veDong(mon)));
                capNhatChan();
            } catch (loi) {
                if (phien !== phienTai) return;
                tongSo = 0;
                trang = 1;
                hienThiThongBaoTrongBang('Không thể lấy dữ liệu thực đơn.');
                capNhatChan();
                tienIch.thongBao(loi.message || 'Không thể lấy dữ liệu thực đơn.', 'loi');
            } finally {
                if (phien === phienTai) tienIch.anDangTai();
            }
        }

        cacOloc.forEach(oLoc => {
            const napLai = () => {
                window.clearTimeout(henLoc);
                henLoc = window.setTimeout(() => taiDuLieu(1), oLoc.tagName === 'SELECT' ? 0 : 320);
            };
            oLoc.addEventListener(oLoc.tagName === 'SELECT' ? 'change' : 'input', napLai);
        });
        bang.addEventListener('click', e => chonDong(e.target.closest('tbody tr')));
        bang.addEventListener('dblclick', async e => {
            const dong = e.target.closest('tbody tr');
            if (!dong?.dataset.monId) return;
            chonDong(dong);
            await suaMon(dong);
        });
        phanTrang?.querySelectorAll('[data-chuyen-trang]').forEach(nut => nut.addEventListener('click', () => {
            const tongTrang = Math.max(1, Math.ceil(tongSo / kichThuocTrang));
            const huong = nut.dataset.chuyenTrang;
            const trangCanLay = huong === 'dau' ? 1 : huong === 'truoc' ? trang - 1 :
                huong === 'sau' ? trang + 1 : tongTrang;
            taiDuLieu(Math.min(Math.max(1, trangCanLay), tongTrang));
        }));
        document.querySelector('[data-nap-thuc-don]')?.addEventListener('click', () => taiDuLieu(1));
        nutSua?.addEventListener('click', async () => {
            const dong = layDongChon();
            if (dong) await suaMon(dong);
        });
        // Nhân bản / Xóa hỏi xác nhận bằng popup chung của hệ thống (giao-dien.js), không dùng hộp thoại trình duyệt.
        const tenMonCuaDong = dong => dong.cells[1]?.textContent.trim() || 'đang chọn';
        function guiFormMon(idForm, dong) {
            const form = document.getElementById(idForm);
            form.elements.namedItem('id').value = dong.dataset.monId;
            tienIch.hienThiDangTai('Đang lấy dữ liệu...');
            form.requestSubmit();
        }
        nutNhanBan?.addEventListener('click', () => {
            const dong = layDongChon();
            if (!dong) return;
            window.moXacNhanNghiepVu(`Nhân bản món "${tenMonCuaDong(dong)}"? Bản sao giữ nguyên giá, nhóm, định lượng và các cấu hình của món.`,
                () => guiFormMon('form-nhan-ban-mon', dong));
        });
        nutXoa?.addEventListener('click', () => {
            const dong = layDongChon();
            if (!dong) return;
            window.moXacNhanNghiepVu(`Xóa món "${tenMonCuaDong(dong)}" khỏi danh mục bán? Lịch sử đơn hàng của món vẫn được giữ.`,
                () => guiFormMon('form-xoa-mon', dong));
        });

        taiDuLieu(1);
    }

    document.addEventListener('DOMContentLoaded', () => {
        khoiTaoSoDo();
        khoiTaoBangThucDon();
        if (document.getElementById('hop-mon')?.dataset.tuDongMo === 'true') taoMon('Món ăn');
    });
})();
