/* ===========================================================================
   ENKANOMIYA - UTIL › KỲ BÁO CÁO (dùng chung)
   EnkaKy.tinh('ThangNay') → [ngàyĐầu, ngàyCuối] (Date). Mã kỳ: HomNay, HomQua, TuanNay, TuanTruoc, ThangNay, ThangTruoc,
   QuyNay, QuyTruoc, SauThangTruoc, NamNay, NamTruoc, Thang1 … Thang12 (tháng của năm nay, dùng ở Báo cáo).
   "Khac" / "TuChon" (tự chọn) trả về null. Tuần bắt đầu từ thứ hai. Máy chủ tính giống hệt: Util/BaoCao/KyBaoCaoUtil.cs.
   EnkaKy.iso(date) → "yyyy-MM-dd".
   ======================================================================== */
(() => {
    'use strict';
    const hai = n => String(n).padStart(2, '0');
    function tinh(ky) {
        const nay = new Date(); nay.setHours(0, 0, 0, 0);
        const d = (y, m, n) => new Date(y, m, n);
        const y = nay.getFullYear(), m = nay.getMonth(), quy = Math.floor(m / 3);
        const dauTuan = d(y, m, nay.getDate() - (nay.getDay() + 6) % 7);
        const cong = (x, n) => d(x.getFullYear(), x.getMonth(), x.getDate() + n);
        switch (ky) {
            case 'HomNay': return [nay, nay];
            case 'HomQua': return [cong(nay, -1), cong(nay, -1)];
            case 'TuanNay': return [dauTuan, cong(dauTuan, 6)];
            case 'TuanTruoc': return [cong(dauTuan, -7), cong(dauTuan, -1)];
            case 'ThangNay': return [d(y, m, 1), d(y, m + 1, 0)];
            case 'ThangTruoc': return [d(y, m - 1, 1), d(y, m, 0)];
            case 'QuyNay': return [d(y, quy * 3, 1), d(y, quy * 3 + 3, 0)];
            case 'QuyTruoc': return [d(y, quy * 3 - 3, 1), d(y, quy * 3, 0)];
            case 'SauThangTruoc': return [d(y, m - 6, 1), d(y, m, 0)];
            case 'NamNay': return [d(y, 0, 1), d(y, 11, 31)];
            case 'NamTruoc': return [d(y - 1, 0, 1), d(y - 1, 11, 31)];
            default: {
                const so = /^Thang(\d{1,2})$/.exec(ky || '');
                return so && +so[1] >= 1 && +so[1] <= 12 ? [d(y, +so[1] - 1, 1), d(y, +so[1], 0)] : null;
            }
        }
    }
    const iso = x => `${x.getFullYear()}-${hai(x.getMonth() + 1)}-${hai(x.getDate())}`;
    window.EnkaKy = { tinh, iso };
})();
