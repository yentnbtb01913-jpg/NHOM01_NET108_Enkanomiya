/* ===========================================================================
   ENKANOMIYA - TÌM KIẾM DÙNG CHUNG (bản trình duyệt)
   Quy tắc khớp giống hệt Util/TimKiemUtil.cs để kết quả trên màn hình
   và trên máy chủ luôn như nhau:
   bỏ dấu (đ -> d), không phân biệt hoa thường, bỏ khoảng trắng,
   gõ chữ cái đầu ("btc" -> "Bánh tráng cuốn"), hoặc khớp một từ bất kỳ.
   ======================================================================== */
(() => {
    'use strict';

    // Bỏ dấu tiếng Việt và chuyển về chữ thường.
    function boDau(giaTri) {
        return String(giaTri ?? '').trim().toLowerCase()
            .replace(/đ/g, 'd')
            .normalize('NFD').replace(/[̀-ͯ]/g, '')
            .replace(/\s+/g, ' ');
    }

    // Lấy chữ cái đầu của từng từ: "Bánh tráng cuốn" -> "btc".
    function chuCaiDau(giaTri) {
        return boDau(giaTri).split(' ').filter(Boolean).map(tu => tu[0]).join('');
    }

    // Kiểm tra một giá trị có khớp từ khóa không; từ khóa rỗng xem như khớp.
    function khopTuKhoa(giaTri, tuKhoa) {
        const tuKhoaGon = boDau(tuKhoa);
        if (!tuKhoaGon) return true;
        const giaTriGon = boDau(giaTri);
        if (!giaTriGon) return false;

        // 1. Khớp nguyên cụm, bỏ qua khoảng trắng.
        const tuKhoaLien = tuKhoaGon.replace(/ /g, '');
        if (giaTriGon.replace(/ /g, '').includes(tuKhoaLien)) return true;

        // 2. Khớp chữ cái đầu.
        if (tuKhoaLien.length >= 2 && chuCaiDau(giaTri).includes(tuKhoaLien)) return true;

        // 3. Khớp một từ bất kỳ (từ 2 ký tự) ở đầu một từ của giá trị.
        const cacTuGiaTri = giaTriGon.split(' ');
        return tuKhoaGon.split(' ').filter(tu => tu.length >= 2)
            .some(tu => cacTuGiaTri.some(x => x.startsWith(tu)));
    }

    // Lọc mảng theo nhiều trường; khớp một trường là giữ lại.
    function locDanhSach(danhSach, tuKhoa, ...cacTruong) {
        if (!boDau(tuKhoa)) return [...danhSach];
        return danhSach.filter(x => cacTruong.some(truong => khopTuKhoa(truong(x), tuKhoa)));
    }

    window.EnkaTimKiem = { boDau, chuCaiDau, khopTuKhoa, locDanhSach };
})();
