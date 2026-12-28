'use strict';

// Small chart helpers. Stream data is only ever written with textContent / fillText.
const Charts = (() => {
  const colors = { s1: '#338ced', s2: '#e76624', s3: '#00a888', s4: '#d28e05', neg: '#eb6263', grid: '#222b37', muted: '#9aa7b8', ink: '#eef2f7', card: '#141a22' };
  const series = [colors.s1, colors.s2, colors.s3, colors.s4];
  const SVG = 'http://www.w3.org/2000/svg';

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = String(text);
    return node;
  }

  function svg(tag, attributes) {
    const node = document.createElementNS(SVG, tag);
    for (const [name, value] of Object.entries(attributes || {})) node.setAttribute(name, value);
    return node;
  }

  const nf = new Intl.NumberFormat('en-US');
  const compactFormat = new Intl.NumberFormat('en-US', { notation: 'compact', maximumFractionDigits: 1 });
  const num = v => nf.format(v);
  const compact = v => Math.abs(v) < 10000 ? nf.format(v) : compactFormat.format(v);
  const signed = v => (v > 0 ? '+' : '') + nf.format(v);
  const clock = t => new Date(t * 1000).toISOString().slice(11, 19);

  const tooltip = () => document.getElementById('tooltip');

  function showTip(text, x, y) {
    const tip = tooltip();
    tip.textContent = text;
    tip.hidden = false;
    const w = tip.offsetWidth, h = tip.offsetHeight;
    tip.style.left = Math.min(x + 14, window.innerWidth - w - 6) + 'px';
    tip.style.top = Math.max(4, Math.min(y + 14, window.innerHeight - h - 6)) + 'px';
  }

  function hideTip() { tooltip().hidden = true; }

  function tip(node, text) {
    node.addEventListener('mousemove', e => showTip(typeof text === 'function' ? text() : text, e.clientX, e.clientY));
    node.addEventListener('mouseleave', hideTip);
  }

  /** Sizes a canvas for the screen density and returns its context in CSS pixels. */
  function prepare(canvas) {
    const ratio = window.devicePixelRatio || 1;
    // The CSS height drives the layout; the backing store only follows it.
    const width = canvas.clientWidth, height = canvas.clientHeight;
    if (!width || !height) return null;
    const w = Math.round(width * ratio), h = Math.round(height * ratio);
    if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; }
    const ctx = canvas.getContext('2d');
    ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
    ctx.clearRect(0, 0, width, height);
    ctx.font = '11px "Segoe UI", system-ui, sans-serif';
    return { ctx, width, height };
  }

  function niceMax(max) {
    if (max <= 4) return 4;
    const magnitude = Math.pow(10, Math.floor(Math.log10(max)));
    for (const step of [1, 2, 4, 5, 10]) if (step * magnitude >= max) return step * magnitude;
    return max;
  }

  function hover(canvas, hit) {
    canvas.onmousemove = e => {
      const box = canvas.getBoundingClientRect();
      const text = hit(e.clientX - box.left, e.clientY - box.top);
      if (text) showTip(text, e.clientX, e.clientY); else hideTip();
    };
    canvas.onmouseleave = hideTip;
  }

  function columns(canvas, points, step) {
    const p = prepare(canvas);
    if (!p) return;
    const { ctx, width, height } = p;
    const left = 40, bottom = 18, top = 6, plotW = width - left - 4, plotH = height - top - bottom;
    const max = niceMax(Math.max(0, ...points.map(d => d.edit + d.new + d.log + d.categorize)));
    ctx.textBaseline = 'middle';
    for (let i = 0; i <= 4; i++) {
      const y = Math.round(top + plotH - plotH * i / 4);
      ctx.fillStyle = colors.grid; ctx.fillRect(left, y, plotW, 1);
      ctx.fillStyle = colors.muted; ctx.textAlign = 'right'; ctx.fillText(compact(max * i / 4), left - 6, y);
    }
    const slot = plotW / Math.max(1, points.length), bar = Math.max(1, Math.min(24, slot - 2));
    points.forEach((d, i) => {
      let y = top + plotH;
      [d.edit, d.new, d.log, d.categorize].forEach((v, s) => {
        if (!v) return;
        const h = v / max * plotH;
        y -= h;
        ctx.fillStyle = series[s];
        ctx.fillRect(left + i * slot + (slot - bar) / 2, y, bar, Math.max(1, h - 1));
      });
    });
    ctx.fillStyle = colors.muted; ctx.textBaseline = 'alphabetic';
    const every = Math.ceil(points.length / Math.max(2, Math.floor(plotW / 90)));
    points.forEach((d, i) => {
      if (i % every) return;
      ctx.textAlign = i === 0 ? 'left' : 'center';
      ctx.fillText(clock(d.time), left + i * slot + (i === 0 ? 0 : slot / 2), height - 4);
    });
    hover(canvas, x => {
      const d = points[Math.floor((x - left) / slot)];
      return d ? `${clock(d.time)} UTC (${step} s)\nEdits ${num(d.edit)}\nNew pages ${num(d.new)}\nLog actions ${num(d.log)}\nCategorization ${num(d.categorize)}` : null;
    });
  }

  function diverging(canvas, points) {
    const p = prepare(canvas);
    if (!p) return;
    const { ctx, width, height } = p;
    const left = 48, top = 6, plotW = width - left - 4, plotH = height - top - 8;
    const max = niceMax(Math.max(0, ...points.map(d => Math.max(d.added, d.removed))));
    const mid = top + plotH / 2, half = plotH / 2;
    ctx.textBaseline = 'middle'; ctx.textAlign = 'right';
    for (const f of [-1, -0.5, 0, 0.5, 1]) {
      const y = Math.round(mid - half * f);
      ctx.fillStyle = colors.grid; ctx.fillRect(left, y, plotW, 1);
      ctx.fillStyle = colors.muted; ctx.fillText(compact(max * f), left - 6, y);
    }
    const slot = plotW / Math.max(1, points.length), bar = Math.max(1, Math.min(24, slot - 2));
    points.forEach((d, i) => {
      const x = left + i * slot + (slot - bar) / 2;
      const up = d.added / max * half, down = d.removed / max * half;
      ctx.fillStyle = colors.s1; if (d.added) ctx.fillRect(x, mid - up, bar, Math.max(1, up - 1));
      ctx.fillStyle = colors.neg; if (d.removed) ctx.fillRect(x, mid + 1, bar, Math.max(1, down - 1));
    });
    hover(canvas, x => {
      const d = points[Math.floor((x - left) / slot)];
      return d ? `${clock(d.time)} UTC\n+${num(d.added)} bytes added\n−${num(d.removed)} bytes removed` : null;
    });
  }

  function sparkline(canvas, values) {
    const p = prepare(canvas);
    if (!p || values.length < 2) return;
    const { ctx, width, height } = p;
    const max = Math.max(1, ...values), dx = width / (values.length - 1);
    ctx.strokeStyle = colors.s1; ctx.lineWidth = 2; ctx.lineJoin = 'round';
    ctx.beginPath();
    values.forEach((v, i) => {
      const x = i * dx, y = height - 2 - v / max * (height - 4);
      if (i) ctx.lineTo(x, y); else ctx.moveTo(x, y);
    });
    ctx.stroke();
  }

  function donut(container, items) {
    const total = items.reduce((a, b) => a + b.value, 0);
    const root = svg('svg', { viewBox: '0 0 128 128', role: 'img', 'aria-label': 'Distribution' });
    const r = 50, c = 2 * Math.PI * r;
    root.appendChild(svg('circle', { cx: 64, cy: 64, r, fill: 'none', stroke: colors.grid, 'stroke-width': total ? 0 : 18 }));
    let offset = 0;
    items.forEach((item, i) => {
      const length = total ? c * item.value / total : 0;
      if (item.value) {
        const arc = svg('circle', {
          cx: 64, cy: 64, r, fill: 'none', stroke: series[i % 4], 'stroke-width': 18,
          'stroke-dasharray': `${Math.max(0, length - (length > 4 ? 2 : 0))} ${c}`,
          'stroke-dashoffset': -offset, transform: 'rotate(-90 64 64)'
        });
        tip(arc, `${item.name}: ${num(item.value)}`);
        root.appendChild(arc);
      }
      offset += length;
    });
    const center = svg('text', { x: 64, y: 70, 'text-anchor': 'middle', fill: colors.ink, 'font-size': 18, 'font-weight': 700 });
    center.textContent = compact(total);
    root.appendChild(center);

    const table = el('table');
    items.forEach((item, i) => {
      const row = table.insertRow();
      const name = row.insertCell();
      const dot = el('span', 'dot');
      dot.style.background = series[i % 4];
      name.append(dot, item.name);
      const share = row.insertCell();
      share.className = 'n';
      share.textContent = total ? (100 * item.value / total).toFixed(1) + '%' : '—';
      tip(row, `${item.name}: ${num(item.value)}`);
    });
    container.replaceChildren(root, table);
  }

  function bars(container, items) {
    if (!items.length) { container.replaceChildren(el('p', 'empty', 'No data yet')); return; }
    const max = Math.max(1, ...items.map(i => i.value));
    container.replaceChildren(...items.map(item => {
      const row = el('div', 'row');
      const track = el('div', 'track');
      const fill = el('div', 'fill');
      fill.style.width = (100 * item.value / max) + '%';
      track.appendChild(fill);
      row.append(el('span', 'name', item.name), track, el('span', 'num', compact(item.value)));
      tip(row, `${item.name}: ${num(item.value)}`);
      return row;
    }));
  }

  function legend(container, entries) {
    container.replaceChildren(...entries.map(([name, color]) => {
      const span = el('span');
      const box = el('i');
      box.style.background = color;
      span.append(box, name);
      return span;
    }));
  }

  return { colors, series, el, svg, num, compact, signed, clock, showTip, hideTip, tip, prepare, hover, columns, diverging, sparkline, donut, bars, legend };
})();
