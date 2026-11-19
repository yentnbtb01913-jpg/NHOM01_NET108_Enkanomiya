// ============================================================================
// THÔNG BÁO YÊU CẦU THANH TOÁN PHÍA THU NGÂN
// Mục đích: nhận yêu cầu do nhân viên phục vụ gửi sang và cập nhật danh sách
// Order ngay tại chỗ, KHÔNG tải lại toàn trang. Bản cũ dùng window.location.reload()
// nên làm mất thao tác đang dở và đóng mất cửa sổ tính tiền đang mở.
// ============================================================================

(function () {
    // Nút chuông và số đếm là hai phần tử bắt buộc phải có trên trang.
    const nutChuong = document.getElementById('cashier-bell');
    const oDem = document.getElementById('pending-pay');
    if (!nutChuong || !oDem) return;

    // Danh sách yêu cầu đã biết ở lần quét trước, dùng để phát hiện yêu cầu mới.
    let daBiet = new Map();
    let choPhepKeu = false;
    let boAmThanh = null;
    let dangQuet = false;

    // Trình duyệt chỉ cho phát âm thanh sau khi người dùng tương tác một lần.
    nutChuong.addEventListener('click', function () {
        choPhepKeu = true;
        if (!boAmThanh) {
            const Lop = window.AudioContext || window.webkitAudioContext;
            if (Lop) boAmThanh = new Lop();
        }
        if (boAmThanh && boAmThanh.state === 'suspended') boAmThanh.resume();
        nutChuong.title = 'Đã bật chuông yêu cầu thanh toán';
        moBangThongBao();
    });

    // Phát một tiếng ngắn để Thu ngân biết có yêu cầu mới.
    function keu() {
        if (!choPhepKeu || !boAmThanh) return;
        const daoDong = boAmThanh.createOscillator();
        const khuechDai = boAmThanh.createGain();
        daoDong.type = 'sine';
        daoDong.frequency.value = 880;
        khuechDai.gain.value = 0.1;
        daoDong.connect(khuechDai);
        khuechDai.connect(boAmThanh.destination);
        daoDong.start();
        daoDong.stop(boAmThanh.currentTime + 0.22);
    }

    // Đọc token chống giả mạo do Razor sinh ra trong trang.
    function layToken() {
        const o = document.querySelector('input[name="__RequestVerificationToken"]');
        return o ? o.value : '';
    }

    // Định dạng tiền theo kiểu Việt Nam.
    function tien(so) {
        return Math.round(Number(so) || 0).toLocaleString('vi-VN');
    }

    // Đổi số giây chờ thành câu dễ đọc.
    function choBaoLau(giay) {
        const s = Math.max(0, Number(giay) || 0);
        if (s < 60) return 'vừa gửi';
        const phut = Math.floor(s / 60);
        if (phut < 60) return phut + ' phút trước';
        return Math.floor(phut / 60) + ' giờ trước';
    }

    // Vẽ lại bảng thông báo nổi từ danh sách yêu cầu hiện tại.
    function veBangThongBao(danhSach) {
        const bang = document.getElementById('bang-thong-bao-thanh-toan');
        if (!bang) return;
        if (!danhSach.length) {
            bang.innerHTML = '<div class="khong-co-yeu-cau">Không có yêu cầu thanh toán.</div>';
            return;
        }
        bang.innerHTML = danhSach.map(function (o) {
            // Đơn chưa được mở xem thì tô đậm để Thu ngân dễ nhận ra.
            const lop = o.daTiepNhan ? 'yeu-cau-cu' : 'yeu-cau-moi';
            return '<a class="dong-thong-bao ' + lop + '" href="/ThuNgan/TinhTien/' + o.id + '">' +
                '<span class="bieu-tuong-yeu-cau">▣</span>' +
                '<span class="noi-dung-thong-bao">' +
                '<strong>' + o.ban + ' · Order ' + o.ma + '</strong>' +
                '<small>' + (o.nguoiYeuCau ? 'Phục vụ: ' + o.nguoiYeuCau + ' · ' : '') +
                'Yêu cầu thanh toán · ' + choBaoLau(o.choGiay) + '</small>' +
                '<b>' + tien(o.tamTinh) + ' đ</b></span></a>';
        }).join('');
    }

    // Mở hoặc đóng bảng thông báo khi bấm chuông.
    function moBangThongBao() {
        const bang = document.getElementById('hop-thong-bao-thanh-toan');
        if (!bang) return;
        bang.hidden = !bang.hidden;
    }

    // Cập nhật thẻ Order trên danh sách mà không dựng lại cả trang.
    // Chỉ đổi phần trạng thái và tiền, giữ nguyên vị trí cuộn của Thu ngân.
    function capNhatTheOrder(danhSach) {
        const theDangCo = new Map();
        document.querySelectorAll('[data-order-card]').forEach(function (the) {
            theDangCo.set(the.getAttribute('data-order-card'), the);
        });
        // Gỡ thẻ của các đơn đã thu xong hoặc đã hủy.
        const conLai = new Set(danhSach.map(function (o) { return String(o.id); }));
        theDangCo.forEach(function (the, id) {
            if (!conLai.has(id)) the.remove();
        });
        // Cập nhật nhãn cho các thẻ còn tồn tại.
        danhSach.forEach(function (o) {
            const the = theDangCo.get(String(o.id));
            if (!the) return;
            const nhanTrangThai = the.querySelector('[data-nhan-trang-thai]');
            if (nhanTrangThai) nhanTrangThai.textContent = 'Chờ thanh toán · ' + choBaoLau(o.choGiay);
            const oTien = the.querySelector('[data-tien-tam-tinh]');
            if (oTien) oTien.textContent = tien(o.tamTinh) + ' đ';
        });
    }

    // Quét hàng chờ một lần.
    async function quet() {
        if (dangQuet) return;
        dangQuet = true;
        try {
            const phanHoi = await fetch('/ThuNgan/SoYeuCau', {
                credentials: 'same-origin',
                cache: 'no-store',
                headers: { 'X-Requested-With': 'XMLHttpRequest' }
            });
            if (!phanHoi.ok) return;
            const duLieu = await phanHoi.json();
            const danhSach = duLieu.danhSach || [];

            // Tìm yêu cầu mới xuất hiện so với lần quét trước.
            let coMoi = false;
            danhSach.forEach(function (o) {
                if (!daBiet.has(o.id)) coMoi = true;
            });

            oDem.textContent = duLieu.count;
            if (coMoi) {
                keu();
                nutChuong.classList.add('pay-alert');
            } else if (!duLieu.count) {
                nutChuong.classList.remove('pay-alert');
            }

            veBangThongBao(danhSach);
            capNhatTheOrder(danhSach);
            daBiet = new Map(danhSach.map(function (o) { return [o.id, o]; }));
        } catch (loi) {
            // Mất mạng tạm thời không phải lỗi nghiệp vụ; lần quét sau sẽ thử lại.
        } finally {
            dangQuet = false;
        }
    }

    // Quét ngay khi mở trang rồi lặp lại mỗi 4 giây.
    quet();
    setInterval(quet, 4000);
})();
