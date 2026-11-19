// Man hinh TV doc API dung session dang nhap, tu tai lai 4 giay va lat trang 8 giay.
let rows = [], page = 0, perPage = 3;
const wrap = document.getElementById('tv-columns');
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
async function refresh() {
    try {        
const res = await fetch('/ChayBan/DanhSach', { credentials: 'same-origin', cache: 'no-store' });
        if (!res.ok) throw Error('Không đọc được danh sách món');
        rows = await res.json(); page = Math.min(page, Math.max(0, Math.ceil(rows.length / perPage) - 1)); draw();
    } catch (e) { wrap.textContent = 'Mất kết nối, đang thử lại...'; }
}
function draw() {
    const num = Math.max(1, Math.ceil(rows.length / perPage));
    document.getElementById('tv-page').textContent = `Trang ${page + 1}/${num}`;
    document.getElementById('tv-total').textContent = rows.reduce((s, r) => s + r.soLuong, 0);
    const selected = rows.slice(page * perPage, (page + 1) * perPage);
    wrap.innerHTML = selected.map((r, i) => `<section class="tv-item"><div class="tv-title">${page * perPage + i + 1}. ${esc(r.ten)} (${r.soLuong} suất)</div><div class="tv-table">${esc(r.ban)}<span>${r.soLuong}</span></div><small>Order ${esc(r.don)}</small></section>`).join('') || '<p class="tv-empty">Chưa có món hoàn thành đang chờ mang ra</p>';
    const ticker = document.getElementById('tv-ticker');
    const text = rows.map((r, i) => `<span>${i + 1}. ${esc(r.ten)} (${r.soLuong} suất)</span>`).join('') || '<span>Chưa có món chờ phục vụ</span>';
    ticker.innerHTML = text + text;
}
setInterval(() => { page = (page + 1) % Math.max(1, Math.ceil(rows.length / perPage)); draw(); }, 8000);
setInterval(refresh, 4000); refresh();
