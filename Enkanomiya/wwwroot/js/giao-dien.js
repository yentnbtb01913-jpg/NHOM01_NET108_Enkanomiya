// Các nút mở vùng nhập liệu; vùng nghiệp vụ được hiển thị bằng hộp thoại trên trang hiện tại.
document.addEventListener('click', e =>{
    const toggle = e.target.closest('[data-toggle]');
    if (toggle){
        const panel = document.getElementById(toggle.dataset.toggle);
        if (panel) {
            const dangMo = panel.classList.contains('hidden');
            panel.classList.toggle('hidden');
            if (panel.classList.contains('panel')) {
                panel.classList.toggle('enka-modal-thao-tac', dangMo);
                if (dangMo && !panel.querySelector('.enka-dong-panel')) {
                    const nutDong = document.createElement('button');
                    nutDong.type = 'button';
                    nutDong.className = 'enka-dong-panel';
                    nutDong.setAttribute('aria-label', 'Đóng');
                    nutDong.textContent = '×';
                    nutDong.addEventListener('click', () => dongPanelNghiepVu(panel));
                    panel.appendChild(nutDong);
                }
                if (dangMo) panel.querySelector('input, select, textarea, button')?.focus();
            }
        }
    }
    const promo = e.target.closest('[data-discount]');
    if (promo){
        const el = document.getElementById('giamGia');
        if (el){
            el.value = Math.round(Number(promo.dataset.subtotal) * Number(promo.dataset.discount) / 100);
            el.dispatchEvent(new Event('input',{
                bubbles: true
            }));
        }
    }
    const cashAdd = e.target.closest('[data-cash-add]');
    if (cashAdd){
        const el = document.getElementById('tienkhachdua');
        if (el){
            el.value = Number(el.value || 0) + Number(cashAdd.dataset.cashAdd);
            updateChange();
        }
    }
    const cashSet = e.target.closest('[data-cash-set]');
    if (cashSet){
        const el = document.getElementById('tienkhachdua');
        if (el){
            el.value = cashSet.dataset.cashSet;
            updateChange();
        }
    }
    const exportBtn = e.target.closest('[data-export-table]');
    if (exportBtn){
        const table = document.getElementById(exportBtn.dataset.exportTable);
        if (!table) return;
        const cells = [...table.querySelectorAll('tr')].map(tr => [...tr.querySelectorAll('th,td')].map(x => '"' + x.innerText.replaceAll('"', '""') + '"').join(','));
        const csv = '\ufeff' + cells.join('\r\n');
        const a = document.createElement('a');
        const url = URL.createObjectURL(new Blob([csv],{
            type: 'text/csv;charset=utf-8'
        }));
        a.href = url;
        a.download = 'bao-cao.csv';
        a.click();
        URL.revokeObjectURL(url);
    }
});
// Đóng hộp thoại nghiệp vụ và trả về đúng màn hình danh sách ban đầu.
function dongPanelNghiepVu(panel){
    panel.classList.add('hidden');
    panel.classList.remove('enka-modal-thao-tac');
}
document.addEventListener('keydown', e => {
    if (e.key !== 'Escape') return;
    document.querySelectorAll('.enka-modal-thao-tac').forEach(dongPanelNghiepVu);
});
document.addEventListener('click', e => {
    const panel = e.target.closest('.enka-modal-thao-tac');
    if (panel && e.target === panel) dongPanelNghiepVu(panel);
});
// Mở chi tiết vận hành trong cửa sổ nội bộ để người dùng không rời màn hình danh sách.
document.addEventListener('click', e => {
    const lienKet = e.target.closest('[data-mo-popup-trang]');
    if (!lienKet) return;
    e.preventDefault();
    let hop = document.getElementById('hop-trang-noi-bo');
    if (!hop) {
        hop = document.createElement('div');
        hop.id = 'hop-trang-noi-bo';
        hop.className = 'enka-modal-trang';
        hop.hidden = true;
        hop.innerHTML = '<div class="enka-cua-so-trang" role="dialog" aria-modal="true"><header><h2></h2><button type="button" aria-label="Đóng">×</button></header><iframe title="Nghiệp vụ Enkanomiya"></iframe></div>';
        document.body.appendChild(hop);
        hop.querySelector('button').addEventListener('click', () => {
            hop.hidden = true;
            hop.querySelector('iframe').src = 'about:blank';
        });
        hop.addEventListener('click', suKien => {
            if (suKien.target === hop) hop.querySelector('button').click();
        });
    }
    hop.querySelector('h2').textContent = lienKet.dataset.tieuDePopup || 'Chi tiết nghiệp vụ';
    hop.querySelector('iframe').src = lienKet.href;
    hop.hidden = false;
});
// Nhóm thao tác của một dòng bảng được đưa vào hộp thoại để không làm vỡ bố cục lưới.
document.querySelectorAll('details.row-actions').forEach(chiTiet => {
    chiTiet.addEventListener('toggle', () => {
        if (!chiTiet.open) {
            chiTiet.classList.remove('enka-modal-dong');
            chiTiet.querySelector('.enka-dong-dong')?.remove();
            return;
        }
        chiTiet.classList.add('enka-modal-dong');
        if (!chiTiet.querySelector('.enka-dong-dong')) {
            const nutDong = document.createElement('button');
            nutDong.type = 'button';
            nutDong.className = 'enka-dong-dong';
            nutDong.textContent = '×';
            nutDong.setAttribute('aria-label', 'Đóng thao tác');
            nutDong.addEventListener('click', () => { chiTiet.open = false; });
            chiTiet.appendChild(nutDong);
        }
    });
});
// Xác nhận thao tác có ảnh hưởng dữ liệu bằng hộp thoại nội bộ, không dùng hộp thoại trình duyệt.
document.addEventListener('submit', e =>{
    const form = e.target;
    // Form tự chặn gửi (dữ liệu chưa hợp lệ) thì không cần hỏi xác nhận.
    if (e.defaultPrevented) return;
    const ask = form.dataset.confirm || e.submitter?.dataset.confirm;
    if (!ask || form.dataset.daXacNhan === '1') {
        // Đánh dấu đã xác nhận bằng popup nội bộ để util.js không hỏi lại bằng hộp thoại trình duyệt.
        if (form.dataset.daXacNhan === '1') form.dataset.daXacNhanNoiBo = '1';
        delete form.dataset.daXacNhan;
        return;
    }
    e.preventDefault();
    moXacNhanNghiepVu(ask, () => {
        form.dataset.daXacNhan = '1';
        form.requestSubmit(e.submitter || undefined);
    });
});
function moXacNhanNghiepVu(noiDung, khiDongY) {
    let hop = document.getElementById('hop-xac-nhan-nghiep-vu');
    if (!hop) {
        hop = document.createElement('div');
        hop.id = 'hop-xac-nhan-nghiep-vu';
        hop.className = 'enka-modal';
        hop.hidden = true;
        hop.innerHTML = '<div class="enka-cua-so nho" role="dialog" aria-modal="true"><div class="enka-dau-modal"><h2>Xác nhận thao tác</h2><button type="button" class="enka-dong" aria-label="Đóng">×</button></div><div class="enka-than-modal"><p></p></div><div class="enka-chan-modal"><button type="button" class="enka-nut" data-huy>Hủy bỏ</button><button type="button" class="enka-nut enka-nut-chinh" data-dong-y>Xác nhận</button></div></div>';
        document.body.appendChild(hop);
    }
    hop.querySelector('.enka-than-modal p').textContent = noiDung;
    const dong = () => { hop.hidden = true; };
    hop.querySelector('.enka-dong').onclick = dong;
    hop.querySelector('[data-huy]').onclick = dong;
    hop.querySelector('[data-dong-y]').onclick = () => { dong(); khiDongY(); };
    hop.hidden = false;
    hop.querySelector('[data-dong-y]').focus();
}
document.querySelectorAll('[data-filter-target]').forEach(input => input.addEventListener('input', () =>{
    document.getElementById(input.dataset.filterTarget)?.querySelectorAll('[data-filter-value]').forEach(item =>{
        item.hidden = !item.dataset.filterValue.toLocaleLowerCase('vi').includes(input.value.toLocaleLowerCase('vi'));
    });
}));
function updateChange(){
    const amount = Number(document.getElementById('sotienthu')?.value || 0), paid = Number(document.getElementById('tienkhachdua')?.value || 0);
    const el = document.getElementById('tientralai');
    if (el) el.textContent = new Intl.NumberFormat('vi-VN').format(Math.max(0, paid - amount)) + ' đ';
}
document.getElementById('sotienthu')?.addEventListener('input', updateChange);
document.getElementById('tienkhachdua')?.addEventListener('input', updateChange);
document.getElementById('paymethod')?.addEventListener('change', e =>{
    const el = document.getElementById('tienkhachdua');
    if (el){
        el.value = e.target.value === 'Tiền mặt' ? document.getElementById('sotienthu').value : 0;
        updateChange();
    }
});
updateChange();
// Giao dien tham khao tinh toan: Server luon tinh lai va xac nhan gia tri khi luu hoa don.
function xemTruocHoaDon(){
    const form = document.getElementById('invoice-form'), result = document.getElementById('tinh-tien-truoc');
    if (!form || !result) return;
    const sub = Number(form.dataset.subtotal || 0), deposit = Number(form.dataset.deposit || 0);
    const discount = Math.max(0, Math.min(sub, Number(document.getElementById('giamGia')?.value || 0)));
    const net = sub - discount;
    const fee = form.querySelector('[name="phiDichVu"]')?.checked ? Math.round(net * 0.05) : 0;
    const vat = form.querySelector('[name="thue"]')?.checked ? Math.round((net + fee) * 0.1) : 0;
    const due = Math.max(0, net + fee + vat - deposit);
    result.textContent = new Intl.NumberFormat('vi-VN',{
        maximumFractionDigits: 0
    }).format(due) + ' đ';
}
const invoiceForm = document.getElementById('invoice-form');
invoiceForm?.addEventListener('input', xemTruocHoaDon);
invoiceForm?.addEventListener('change', xemTruocHoaDon);
xemTruocHoaDon();
// Nhom mon tren man hinh phuc vu: loc cung luc voi o tim kiem.
let foodCategory = 'all';
function locMon(){
    const q = document.querySelector('[data-filter-target="foodcards"]')?.value?.trim().toLocaleLowerCase('vi') || '';
    document.querySelectorAll('#foodcards .food-card').forEach(el =>{
        const matchName = (el.dataset.filterValue || '').toLocaleLowerCase('vi').includes(q);
        const matchGroup = foodCategory === 'all' || el.dataset.foodType === foodCategory;
        el.hidden = !(matchName && matchGroup);
    });
}
document.querySelector('[data-filter-target="foodcards"]')?.addEventListener('input', locMon);
document.querySelectorAll('[data-food-category]').forEach(el => el.addEventListener('click', () =>{
    foodCategory = el.dataset.foodCategory;
    document.querySelectorAll('[data-food-category]').forEach(b => b.classList.toggle('selected', b === el));
    locMon();
}));
const botTien = document.querySelector('[name="botTienLe"]');
if (botTien){
    const due = document.getElementById('sotienthu');
    const initial = Number(due?.value || 0);
    botTien.addEventListener('input', () =>{
        if (due) due.value = Math.max(0, initial - Number(botTien.value || 0));
        const nhan = document.getElementById('so-tien-can-thu');
        if (nhan) nhan.textContent = new Intl.NumberFormat('vi-VN').format(Number(due?.value || 0)) + ' đ';
        updateChange();
    });
}
