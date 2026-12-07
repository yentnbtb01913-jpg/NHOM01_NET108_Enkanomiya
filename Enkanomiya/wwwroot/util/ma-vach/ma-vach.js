/* ===========================================================================
   ENKANOMIYA - VẼ MÃ VẠCH (dùng chung, không dùng thư viện ngoài)
   Vẽ mã EAN-13 / EAN-8 / UPC-A thành hình SVG để hiển thị trên lưới (Danh mục › Thực đơn, cột Mã vạch).
   Quy tắc mã hóa theo chuẩn GS1: vạch bảo vệ 101 – 6 số trái (bộ L/G theo số đầu) – 01010 – 6 số phải (bộ R) – 101.

   EnkaMaVach.hopLe('2000000000213')            → true / false (đúng độ dài 8/12/13 và số kiểm tra)
   EnkaMaVach.tao('2000000000213', { cao: 18 }) → phần tử <svg> (null nếu mã không hợp lệ)
   ======================================================================== */
(() => {
    'use strict';
    const L = ['0001101', '0011001', '0010011', '0111101', '0100011', '0110001', '0101111', '0111011', '0110111', '0001011'];
    const G = ['0100111', '0110011', '0011011', '0100001', '0011101', '0111001', '0000101', '0010001', '0001001', '0010111'];
    const R = ['1110010', '1100110', '1101100', '1000010', '1011100', '1001110', '1010000', '1000100', '1001000', '1110100'];
    // Số đầu tiên của EAN-13 không vẽ thành vạch mà quyết định 6 số bên trái dùng bộ L hay G.
    const CHAN_LE = ['LLLLLL', 'LLGLGG', 'LLGGLG', 'LLGGGL', 'LGLLGG', 'LGGLLG', 'LGGGLL', 'LGLGLG', 'LGLGGL', 'LGGLGL'];

    // Số kiểm tra GS1: từ phải sang trái nhân xen kẽ 3, 1 (giống MaMonUtil.SoKiemTra ở máy chủ).
    function soKiemTra(day) {
        let tong = 0;
        for (let i = 0; i < day.length; i++) tong += Number(day[day.length - 1 - i]) * (i % 2 === 0 ? 3 : 1);
        return (10 - tong % 10) % 10;
    }
    function hopLe(ma) {
        ma = String(ma ?? '');
        return /^(\d{8}|\d{12}|\d{13})$/.test(ma) && soKiemTra(ma.slice(0, -1)) === Number(ma.slice(-1));
    }

    // Chuỗi 0/1 của từng mô-đun; vị trí vạch bảo vệ (dài hơn) đánh dấu riêng.
    function maHoa(ma) {
        if (ma.length === 12) ma = '0' + ma; // UPC-A = EAN-13 có số đầu 0
        if (ma.length === 13) {
            const chanLe = CHAN_LE[Number(ma[0])];
            const trai = [...ma.slice(1, 7)].map((s, i) => (chanLe[i] === 'L' ? L : G)[Number(s)]).join('');
            const phai = [...ma.slice(7)].map(s => R[Number(s)]).join('');
            return { bit: '101' + trai + '01010' + phai + '101', bao: [[0, 3], [45, 50], [92, 95]] };
        }
        const trai = [...ma.slice(0, 4)].map(s => L[Number(s)]).join('');
        const phai = [...ma.slice(4)].map(s => R[Number(s)]).join('');
        return { bit: '101' + trai + '01010' + phai + '101', bao: [[0, 3], [31, 36], [64, 67]] };
    }

    function tao(ma, tuyChon = {}) {
        ma = String(ma ?? '').trim();
        if (!hopLe(ma)) return null;
        const { bit, bao } = maHoa(ma);
        const cao = tuyChon.cao || 18, phanBao = Math.round(cao * 0.18), le = 4; // lề trắng 2 bên để máy quét đọc được
        const ns = 'http://www.w3.org/2000/svg';
        const svg = document.createElementNS(ns, 'svg');
        svg.setAttribute('viewBox', `0 0 ${bit.length + le * 2} ${cao + phanBao}`);
        svg.setAttribute('height', String(cao + phanBao));
        svg.setAttribute('preserveAspectRatio', 'none');
        svg.setAttribute('role', 'img');
        svg.setAttribute('aria-label', 'Mã vạch ' + ma);
        svg.classList.add('enka-ma-vach');
        const laBao = i => bao.some(([a, b]) => i >= a && i < b);
        let duong = '';
        for (let i = 0; i < bit.length; i++) {
            if (bit[i] !== '1') continue;
            let j = i;
            while (j + 1 < bit.length && bit[j + 1] === '1' && laBao(j + 1) === laBao(i)) j++;
            duong += `M${i + le} 0h${j - i + 1}v${laBao(i) ? cao + phanBao : cao}h-${j - i + 1}Z`;
            i = j;
        }
        const p = document.createElementNS(ns, 'path');
        p.setAttribute('d', duong);
        p.setAttribute('fill', 'currentColor');
        svg.appendChild(p);
        return svg;
    }

    window.EnkaMaVach = { hopLe, soKiemTra, tao };
})();
