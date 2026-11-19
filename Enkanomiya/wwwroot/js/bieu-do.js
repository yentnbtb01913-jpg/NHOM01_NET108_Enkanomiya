/* Ve bieu do truc tiep tu cac bang SQL da tra ve Razor. Khong phu thuoc mang ngoai. */
(() => {
    const esc = text => String(text).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    for (const holder of document.querySelectorAll('[data-chart-kind]')) {
        const table = document.getElementById(holder.dataset.chartTable);
        if (!table) continue;
        const valCol = Number(holder.dataset.chartValue || 1);
        const records = Array.from(table.querySelectorAll('tr')).slice(1).map(tr => {
            const tds = Array.from(tr.querySelectorAll('td'));
            if (tds.length <= valCol) return null;
            return { label: tds[0].textContent.trim(), value: Number((tds[valCol].textContent || '0').replace(/[^\d-]/g, '')) || 0 };
        }).filter(Boolean).slice(0, 31);
        if (!records.length) { holder.innerHTML = '<p class="chart-empty">Chưa có dữ liệu trong khoảng thời gian được chọn</p>'; continue; }
        const w = 940, h = 300, l = 65, r = 20, top = 18, bottom = 62, plotW = w - l - r, plotH = h - top - bottom;
        const max = Math.max(1, ...records.map(x => x.value)); const maxRound = Math.ceil(max / 4) * 4 || 4;
        let parts = [];
        for (let i = 0; i <= 4; i++) {
            const y = top + plotH * (i / 4), val = Math.round(maxRound * (1 - i / 4));
            parts.push(`<line x1="${l}" y1="${y}" x2="${w - r}" y2="${y}" stroke="#dfe5e8" stroke-width="1"/>`);
            parts.push(`<text x="${l - 9}" y="${y + 4}" text-anchor="end" fill="#647983" font-size="12">${new Intl.NumberFormat('vi-VN').format(val)}</text>`);
        }
        if (holder.dataset.chartKind === 'line') {
            const points = records.map((x, i) => {
                const xx = l + plotW * ((i + 0.5) / records.length), yy = top + plotH * (1 - x.value / maxRound);
                return [xx, yy];
            });
            parts.push(`<polyline points="${points.map(p => p.join(',')).join(' ')}" fill="none" stroke="#a7b345" stroke-width="3"/>`);
            for (let i = 0; i < points.length; i++)parts.push(`<circle cx="${points[i][0]}" cy="${points[i][1]}" r="3.3" fill="#758b2b"><title>${esc(records[i].label)}: ${new Intl.NumberFormat('vi-VN').format(records[i].value)}</title></circle>`);
        } else {
            const gap = plotW / records.length, bw = Math.min(80, gap * 0.65);
            records.forEach((x, i) => {                
const xx = l + gap * i + (gap - bw) / 2, bh = plotH * x.value / maxRound, yy = top + plotH - bh;
                parts.push(`<rect x="${xx}" y="${yy}" width="${bw}" height="${bh}" fill="#197eb9"><title>${esc(x.label)}: ${new Intl.NumberFormat('vi-VN').format(x.value)}</title></rect>`);
            });
        }
        records.forEach((x, i) => {
            const xx = l + plotW * ((i + 0.5) / records.length), short = x.label.length > 19 ? x.label.slice(0, 17) + '…' : x.label;
            parts.push(`<text x="${xx}" y="${top + plotH + 17}" text-anchor="end" transform="rotate(-35 ${xx} ${top + plotH + 17})" fill="#65727a" font-size="11">${esc(short)}</text>`);
        });
        parts.push(`<line x1="${l}" y1="${top + plotH}" x2="${w - r}" y2="${top + plotH}" stroke="#6a7c87" stroke-width="1"/>`);
        holder.innerHTML = `<svg viewBox="0 0 ${w} ${h}" role="img" aria-label="${esc(holder.getAttribute('aria-label') || 'Biểu đồ báo cáo')}">${parts.join('')}</svg>`;
    }
})();