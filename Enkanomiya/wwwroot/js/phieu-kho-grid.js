/* ===========================================================================
   ENKANOMIYA - LƯỚI PHIẾU KHO
   Đọc từng trang từ máy chủ, hiển thị chi tiết theo dòng chọn và không tạo dữ liệu giả.
   =========================================================================== */
(() => {
    'use strict';

    const luoi = document.getElementById('luoi-phieu-kho');
    if (!luoi) return;

    const formLoc = document.getElementById('loc-phieu-kho');
    const nutTruoc = document.getElementById('trang-truoc-phieu-kho');
    const nutSau = document.getElementById('trang-sau-phieu-kho');
    const nhanTrang = document.getElementById('trang-hien-tai-phieu-kho');
    const nhanTong = document.getElementById('tong-dong-phieu-kho');
    const chonKichThuoc = document.getElementById('kich-thuoc-trang-phieu-kho');
    const thanChiTiet = document.querySelector('#chi-tiet-phieu-kho tbody');
    let trang = 1;
    let tongSo = 0;
    let kichThuocTrang = Number(chonKichThuoc.value);

    // Định dạng tiền và số lượng ở phía trình duyệt, không thay đổi dữ liệu gốc từ máy chủ.
    const dinhDangSo = giaTri => new Intl.NumberFormat('vi-VN', { minimumFractionDigits: 0, maximumFractionDigits: 3 }).format(giaTri || 0);
    const dinhDangTien = giaTri => new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 }).format(giaTri || 0);

    // Tạo ô văn bản an toàn, tránh đưa trực tiếp nội dung dữ liệu vào HTML.
    function taoO(noiDung) {
        const o = document.createElement('td');
        o.textContent = noiDung;
        return o;
    }

    // Đồng bộ bảng chi tiết phía dưới theo phiếu được chọn trên lưới.
    function hienChiTiet(phieu) {
        if (!phieu?.chiTiets?.length) {
            thanChiTiet.innerHTML = '<tr><td colspan="5" class="enka-trong">Phiếu này chưa có chi tiết nguyên liệu.</td></tr>';
            return;
        }
        thanChiTiet.replaceChildren();
        phieu.chiTiets.forEach(dong => {
            const hang = document.createElement('tr');
            hang.append(taoO(dong.ma), taoO(dong.ten), taoO(dong.donVi), taoO(dinhDangSo(dong.soLuong)), taoO(dinhDangTien(dong.donGia)));
            thanChiTiet.appendChild(hang);
        });
    }

    if (!window.agGrid?.createGrid) {
        EnkaUtil.thongBao('Không thể khởi tạo thư viện lưới dữ liệu.', 'loi', 0);
        return;
    }

    // Cấu hình dùng biểu tượng và màu sắc doanh nghiệp, đồng thời chọn một dòng để xem chi tiết.
    const api = window.agGrid.createGrid(luoi, {
        columnDefs: [
            { field: 'soPhieu', headerName: 'Số phiếu', minWidth: 150, flex: 1 },
            { field: 'loai', headerName: 'Loại', width: 105 },
            { field: 'ngay', headerName: 'Ngày', minWidth: 145 },
            { field: 'nguon', headerName: 'Nguồn', minWidth: 115 },
            { field: 'ghiChu', headerName: 'Diễn giải', minWidth: 260, flex: 2 }
        ],
        rowData: [],
        rowSelection: { mode: 'singleRow', enableClickSelection: true },
        animateRows: false,
        suppressCellFocus: true,
        overlayNoRowsTemplate: '<span>Không có phiếu phù hợp với điều kiện lọc.</span>',
        onRowClicked: suKien => hienChiTiet(suKien.data)
    });

    // Gọi API có phân trang, chỉ thông báo thành công sau khi nhận đủ dữ liệu hợp lệ.
    async function taiDuLieu(trangMoi = trang) {
        const duLieuForm = new FormData(formLoc);
        const thamSo = new URLSearchParams({
            trang: String(trangMoi),
            kichThuocTrang: String(kichThuocTrang),
            tim: duLieuForm.get('tim') || '',
            loai: duLieuForm.get('loai') || '',
            tuNgay: duLieuForm.get('tuNgay') || '',
            denNgay: duLieuForm.get('denNgay') || ''
        });
        nhanTong.textContent = 'Đang tải dữ liệu...';
        try {
            const phanHoi = await fetch(`${luoi.dataset.url}?${thamSo}`, { credentials: 'same-origin' });
            if (!phanHoi.ok) throw new Error(`Máy chủ trả mã ${phanHoi.status}.`);
            const ketQua = await phanHoi.json();
            if (!Array.isArray(ketQua.duLieu)) throw new Error('Dữ liệu phiếu kho không hợp lệ.');
            trang = ketQua.trang;
            tongSo = ketQua.tongSo;
            kichThuocTrang = ketQua.kichThuocTrang;
            api.setGridOption('rowData', ketQua.duLieu);
            const tu = tongSo === 0 ? 0 : ((trang - 1) * kichThuocTrang) + 1;
            const den = Math.min(trang * kichThuocTrang, tongSo);
            nhanTrang.textContent = `Trang ${trang}`;
            nhanTong.textContent = `Hiển thị ${tu} - ${den} trên ${tongSo} phiếu`;
            nutTruoc.disabled = trang <= 1;
            nutSau.disabled = trang * kichThuocTrang >= tongSo;
            hienChiTiet(null);
        } catch (loi) {
            api.setGridOption('rowData', []);
            nhanTong.textContent = 'Không tải được danh sách phiếu.';
            EnkaUtil.thongBao(`Không thể tải phiếu kho: ${loi.message}`, 'loi', 0);
        }
    }

    // Tất cả thao tác lọc và chuyển trang được giữ tại trang hiện hành, không điều hướng sang màn hình khác.
    formLoc.addEventListener('submit', suKien => { suKien.preventDefault(); taiDuLieu(1); });
    nutTruoc.addEventListener('click', () => taiDuLieu(Math.max(1, trang - 1)));
    nutSau.addEventListener('click', () => taiDuLieu(trang + 1));
    chonKichThuoc.addEventListener('change', () => { kichThuocTrang = Number(chonKichThuoc.value); taiDuLieu(1); });
    taiDuLieu();
})();
