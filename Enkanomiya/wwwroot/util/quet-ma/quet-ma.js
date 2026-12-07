/* ===========================================================================
   ENKANOMIYA - QUÉT MÃ VẠCH (dùng chung: Phục vụ › Order, Kho › Kiểm kê, Mua hàng › Nhập hàng)
   1) Máy quét USB / Bluetooth (loại "giả bàn phím"): máy gõ rất nhanh dãy số rồi Enter. Tiện ích nhận ra chuỗi gõ
      nhanh (mỗi phím cách nhau < 40 ms, đủ 8–13 chữ số, đúng số kiểm tra) → gọi khiQuet(ma), chặn phím Enter và
      trả lại nội dung ô đang gõ như trước khi quét (dãy số không bị dính vào ô ghi chú, ô tìm kiếm...).
      Người gõ tay không thể gõ nhanh như vậy nên không bị nhận nhầm.
   2) Camera (điện thoại / máy tính bảng): dùng BarcodeDetector có sẵn của trình duyệt (Chrome trên Android, không cần
      thư viện ngoài). Camera chỉ mở được trên https hoặc localhost; trình duyệt không hỗ trợ thì báo rõ để dùng máy quét.

   EnkaQuetMa.lang({ dangBat: () => true, khiQuet: ma => {} })   → lắng nghe máy quét (trả về hàm hủy)
   EnkaQuetMa.moCamera({ khiQuet: ma => {}, lienTuc: true })      → mở cửa sổ camera (lienTuc: quét nhiều lần liền)
   EnkaQuetMa.hopLe('8934588012228')                              → true / false
   ======================================================================== */
(() => {
    'use strict';
    const KHOANG_PHIM = 40, DO_DAI_TOI_THIEU = 8;
    const thongBao = (nd, loai) => window.EnkaUtil?.thongBao ? window.EnkaUtil.thongBao(nd, loai) : null;
    const hopLe = ma => window.EnkaMaVach ? window.EnkaMaVach.hopLe(ma) : /^(\d{8}|\d{12}|\d{13})$/.test(String(ma ?? ''));

    // ===================== MÁY QUÉT GIẢ BÀN PHÍM =====================
    const cacNguoiNghe = new Set();
    let chuoi = '', lanCuoi = 0, banChup = null;
    const laOGo = el => el && (el.tagName === 'TEXTAREA' || (el.tagName === 'INPUT' && !['checkbox', 'radio', 'button', 'submit', 'file', 'date', 'time'].includes(el.type)));

    document.addEventListener('keydown', e => {
        if (!cacNguoiNghe.size || e.ctrlKey || e.altKey || e.metaKey) return;
        const bayGio = performance.now();
        const nhanh = bayGio - lanCuoi < KHOANG_PHIM;
        if (e.key === 'Enter') {
            const ma = chuoi;
            const laQuet = nhanh && ma.length >= DO_DAI_TOI_THIEU && hopLe(ma);
            chuoi = ''; lanCuoi = 0;
            if (!laQuet) return;
            const nguoiNghe = [...cacNguoiNghe].find(x => x.dangBat());
            if (!nguoiNghe) return;
            e.preventDefault(); e.stopImmediatePropagation();
            // Trả lại nội dung ô đang gõ trước khi máy quét gõ dãy số vào.
            if (banChup && laOGo(banChup.el) && banChup.el.value !== banChup.giaTri) {
                banChup.el.value = banChup.giaTri;
                banChup.el.dispatchEvent(new Event('input', { bubbles: true }));
            }
            banChup = null;
            nguoiNghe.khiQuet(ma, 'may-quet');
            return;
        }
        if (/^\d$/.test(e.key)) {
            // Phím đầu tiên của một chuỗi mới: chụp lại ô đang gõ để trả về nếu đây là máy quét.
            if (!nhanh) { chuoi = ''; const el = document.activeElement; banChup = laOGo(el) ? { el, giaTri: el.value } : null; }
            chuoi += e.key;
            lanCuoi = bayGio;
        } else if (e.key !== 'Shift') { chuoi = ''; lanCuoi = 0; }
    }, true);

    function lang(cauHinh) {
        const nguoiNghe = { dangBat: cauHinh.dangBat || (() => true), khiQuet: cauHinh.khiQuet };
        cacNguoiNghe.add(nguoiNghe);
        return () => cacNguoiNghe.delete(nguoiNghe);
    }

    // ===================== CAMERA =====================
    let hopCamera = null, luong = null, henQuet = 0;
    function dongCamera() {
        window.clearTimeout(henQuet);
        luong?.getTracks().forEach(t => t.stop());
        luong = null;
        if (hopCamera) hopCamera.hidden = true;
    }
    function layHopCamera() {
        if (hopCamera) return hopCamera;
        hopCamera = document.createElement('div');
        hopCamera.className = 'enka-modal enka-quet-camera';
        hopCamera.hidden = true;
        hopCamera.style.zIndex = '2200';
        hopCamera.innerHTML = '<div class="enka-cua-so nho" role="dialog" aria-modal="true" aria-label="Quét mã vạch bằng camera">'
            + '<div class="enka-dau-modal"><h2>Quét mã vạch bằng camera</h2><button type="button" class="enka-dong" data-dong-camera aria-label="Đóng">×</button></div>'
            + '<div class="enka-than-modal"><div class="enka-quet-khung"><video playsinline muted></video><span class="enka-quet-vach"></span></div>'
            + '<p class="enka-quet-ket-qua" data-ket-qua>Đưa mã vạch vào giữa khung, giữ yên 1–2 giây.</p></div>'
            + '<div class="enka-chan-modal"><button type="button" class="enka-nut enka-nut-chinh" data-dong-camera>Xong</button></div></div>';
        hopCamera.addEventListener('click', e => { if (e.target === hopCamera || e.target.closest('[data-dong-camera]')) dongCamera(); });
        document.addEventListener('keydown', e => { if (e.key === 'Escape' && hopCamera && !hopCamera.hidden) { e.stopPropagation(); dongCamera(); } }, true);
        document.body.appendChild(hopCamera);
        return hopCamera;
    }
    async function moCamera(cauHinh) {
        if (!window.isSecureContext) {
            thongBao('Camera chỉ dùng được khi mở web bằng https hoặc localhost. Hãy dùng máy quét mã vạch hoặc gõ mã rồi Enter.', 'loi');
            return;
        }
        if (!('BarcodeDetector' in window) || !navigator.mediaDevices?.getUserMedia) {
            thongBao('Trình duyệt này chưa hỗ trợ quét bằng camera (dùng Chrome trên Android). Có thể dùng máy quét mã vạch hoặc gõ mã rồi Enter.', 'loi');
            return;
        }
        let dauDoc;
        try {
            const hoTro = await window.BarcodeDetector.getSupportedFormats();
            const dang = ['ean_13', 'ean_8', 'upc_a'].filter(x => hoTro.includes(x));
            if (!dang.length) throw new Error();
            dauDoc = new window.BarcodeDetector({ formats: dang });
        } catch {
            thongBao('Thiết bị này không đọc được mã vạch EAN bằng camera. Hãy dùng máy quét mã vạch.', 'loi');
            return;
        }
        const hop = layHopCamera();
        const video = hop.querySelector('video'), ketQua = hop.querySelector('[data-ket-qua]');
        ketQua.textContent = 'Đưa mã vạch vào giữa khung, giữ yên 1–2 giây.';
        try {
            luong = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false });
        } catch {
            thongBao('Không mở được camera (chưa cho phép quyền camera hoặc thiết bị không có camera).', 'loi');
            return;
        }
        video.srcObject = luong;
        hop.hidden = false;
        await video.play().catch(() => { });
        let maTruoc = '', lucTruoc = 0;
        const quet = async () => {
            if (!luong) return;
            try {
                const ds = await dauDoc.detect(video);
                const ma = ds.map(x => x.rawValue).find(hopLe);
                // Cùng một mã trong 1,5 giây chỉ tính một lần (tránh đếm trùng khi camera còn nhìn thấy mã).
                if (ma && (ma !== maTruoc || performance.now() - lucTruoc > 1500)) {
                    maTruoc = ma; lucTruoc = performance.now();
                    navigator.vibrate?.(60);
                    ketQua.textContent = 'Đã quét: ' + ma;
                    cauHinh.khiQuet(ma, 'camera');
                    if (!cauHinh.lienTuc) { dongCamera(); return; }
                }
            } catch { /* khung hình lỗi: bỏ qua, quét khung sau */ }
            henQuet = window.setTimeout(quet, 200);
        };
        quet();
    }

    window.EnkaQuetMa = { lang, moCamera, dongCamera, hopLe };
})();
