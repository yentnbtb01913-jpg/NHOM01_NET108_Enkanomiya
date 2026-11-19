(() => {
    // Đồng bộ dòng đang chọn với vùng chi tiết và các nút trên thanh công cụ Lễ tân.
    const bangDatCho = document.querySelector('.le-tan-luoi-cuoc-hen');
    const nutSua = document.getElementById('le-tan-sua');
    const nutHuy = document.getElementById('le-tan-huy');
    const chiTietBan = document.getElementById('le-tan-chi-tiet-ban');
    const chiTietMon = document.getElementById('le-tan-chi-tiet-mon');
    const chiTietYeuCau = document.getElementById('le-tan-chi-tiet-yeu-cau');
    let hangDangChon = null;

    function chonDatCho(hang) {
        if (!hang) return;
        bangDatCho?.querySelectorAll('tr.dang-chon').forEach(dong => dong.classList.remove('dang-chon'));
        hang.classList.add('dang-chon');
        hangDangChon = hang;
        if (chiTietBan) chiTietBan.textContent = hang.dataset.ban || 'Chưa xếp bàn.';
        if (chiTietMon) chiTietMon.textContent = hang.dataset.mon || 'Chưa có món đặt trước.';
        if (chiTietYeuCau) chiTietYeuCau.textContent = hang.dataset.yeuCau || 'Không có yêu cầu khác.';
        if (nutSua) nutSua.disabled = false;
        if (nutHuy) nutHuy.disabled = false;
    }

    // Chọn dòng trước khi mở một thao tác của chính dòng đó.
    bangDatCho?.addEventListener('click', suKien => {
        const hang = suKien.target.closest('tr[data-dat-cho-id]');
        chonDatCho(hang);
    });

    // Gắn đích hộp thoại ngay lúc bấm để bộ xử lý chung mở đúng phiếu đã chọn.
    nutSua?.addEventListener('click', () => {
        if (hangDangChon) nutSua.dataset.toggle = hangDangChon.dataset.sua || '';
    });
    nutHuy?.addEventListener('click', () => {
        if (hangDangChon) nutHuy.dataset.toggle = hangDangChon.dataset.huy || '';
    });
})();
