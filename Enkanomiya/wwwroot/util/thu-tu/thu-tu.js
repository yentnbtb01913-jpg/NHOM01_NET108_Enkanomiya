/* ===========================================================================
   ENKANOMIYA - UTIL › THỨ TỰ HIỂN THỊ (dùng chung, cùng cách với Util/ThuTuUtil.cs)
   Thứ tự không trùng: dòng vừa lưu giữ số đã nhập; dòng đang giữ số đó và các dòng liền sau lùi 1 tới khi gặp khoảng trống.
   EnkaThuTu.xemTruoc(ds, idSua, thuTuMoi, tenMoi) → [{ ten, cu, moi }] các dòng sẽ bị dời (để đặt vào câu xác nhận).
     ds: [{ id, ten, thuTu }] các dòng cùng phạm vi; idSua: id dòng đang sửa (0 = thêm mới).
   EnkaThuTu.moTa(dsDoi) → "JCB (8 → 9), Union Pay (9 → 10) và 2 dòng khác".
   EnkaThuTu.cauXacNhan(dsDoi) → câu bổ sung cho popup xác nhận (rỗng nếu không dời dòng nào).
   ======================================================================== */
(() => {
    'use strict';
    const soSanh = new Intl.Collator('vi', { sensitivity: 'base' });

    function xemTruoc(ds, idSua, thuTuMoi, tenMoi) {
        const moi = { id: idSua || 0, ten: tenMoi || '', thuTu: Number(thuTuMoi) || 0, uuTien: true };
        const tatCa = ds.filter(x => !(idSua && x.id === idSua))
            .map(x => ({ id: x.id, ten: x.ten, thuTu: Number(x.thuTu) || 0 })).concat([moi]);
        tatCa.sort((a, b) => a.thuTu - b.thuTu || (a.uuTien ? -1 : b.uuTien ? 1 : 0) || soSanh.compare(a.ten, b.ten));
        const doi = [];
        let truoc = null;
        for (const x of tatCa) {
            if (truoc !== null && x.thuTu <= truoc) { doi.push({ ten: x.ten, cu: x.thuTu, moi: truoc + 1 }); x.thuTu = truoc + 1; }
            truoc = x.thuTu;
        }
        return doi;
    }

    function moTa(doi, toiDa = 5) {
        if (!doi.length) return '';
        const phan = doi.slice(0, toiDa).map(x => `${x.ten} (${x.cu} → ${x.moi})`).join(', ');
        return doi.length > toiDa ? `${phan} và ${doi.length - toiDa} dòng khác` : phan;
    }

    const cauXacNhan = doi => doi.length ? ` Thứ tự đã có dòng dùng, các dòng sau sẽ lùi xuống 1: ${moTa(doi)}.` : '';

    window.EnkaThuTu = { xemTruoc, moTa, cauXacNhan };
})();
