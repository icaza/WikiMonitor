'use strict';

// Visual lab: live river, force network, heatmap, treemap and flow diagram.
const Visuals = (() => {
  const { colors, el, svg, num, compact, showTip, hideTip, prepare, hover, legend } = Charts;
  const canvas = () => document.getElementById('stageCanvas');
  const stageSvg = () => document.getElementById('stageSvg');

  const typeColor = { Edit: colors.s1, New: colors.s2, Log: colors.s3, Categorize: colors.s4, Other: colors.muted };
  const lanes = ['Registered', 'Bots', 'Temporary / IP'];
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  let mode = 'river';
  let active = false;
  let frame = 0;
  let data = null;
  let onPick = () => {};
  let mouse = null;
  let last = 0;

  // ---------------------------------------------------------------- river
  const particles = [];
  const waiting = [];

  function laneOf(item) { return item.actor === 'Bot' ? 1 : item.actor === 'Human' ? 0 : 2; }

  function feed(items) {
    for (const item of items) {
      addEdge(item);
      if (active && mode === 'river') waiting.push(item);
    }
    if (waiting.length > 200) waiting.splice(0, waiting.length - 200);
  }

  function spawn(height) {
    const item = waiting.shift();
    const lane = laneOf(item);
    const band = height / lanes.length;
    const r = Math.min(22, 3.5 + Math.sqrt(Math.abs(item.delta)) / 5);
    particles.push({
      item, r,
      x: -r,
      y: lane * band + 24 + Math.random() * Math.max(1, band - 30 - r) + r / 2,
      speed: (reduced ? 25 : 70) + Math.random() * 30
    });
    if (particles.length > 450) particles.shift();
  }

  function river(dt) {
    const p = prepare(canvas());
    if (!p) return;
    const { ctx, width, height } = p;
    const band = height / lanes.length;
    ctx.font = '12px "Segoe UI", system-ui, sans-serif';
    lanes.forEach((name, i) => {
      ctx.fillStyle = colors.grid; ctx.fillRect(0, Math.round(i * band), width, i ? 1 : 0);
      ctx.fillStyle = colors.muted; ctx.textAlign = 'right'; ctx.fillText(name, width - 8, i * band + 16);
    });

    const spawnCount = Math.min(waiting.length, Math.ceil(waiting.length * dt * 2.5));
    for (let i = 0; i < spawnCount; i++) spawn(height);

    let hit = null;
    if (mouse) {
      for (let i = particles.length - 1; i >= 0; i--) {
        const q = particles[i];
        if (Math.hypot(mouse.x - q.x, mouse.y - q.y) <= q.r + 4) { hit = q; break; }
      }
    }

    for (let i = particles.length - 1; i >= 0; i--) {
      const q = particles[i];
      if (!hit) q.x += q.speed * dt; // hovering a bubble freezes the river
      if (q.x - q.r > width) { particles.splice(i, 1); continue; }
      ctx.beginPath();
      ctx.arc(q.x, q.y, q.r, 0, Math.PI * 2);
      ctx.globalAlpha = 0.72;
      ctx.fillStyle = typeColor[q.item.type] || colors.muted;
      ctx.fill();
      ctx.globalAlpha = 1;
      if (q.item.delta < 0 || q.item.watched || q === hit) {
        ctx.lineWidth = 2;
        ctx.strokeStyle = q === hit ? colors.ink : q.item.watched ? '#fbb315' : colors.neg;
        ctx.stroke();
      }
    }
    if (hit) {
      const i = hit.item;
      const box = canvas().getBoundingClientRect();
      showTip(`${i.title}\n${i.domain} · ${i.user}${i.hasSize ? '\n' + Charts.signed(i.delta) + ' bytes' : ''}`, box.left + mouse.x, box.top + mouse.y);
    } else if (mouse) hideTip();
    canvas().style.cursor = hit ? 'pointer' : 'default';
    canvas().onclick = () => { if (hit) onPick(hit.item.seq); };
  }

  // ---------------------------------------------------------------- network
  const MAX_EDGES = 140;
  const edges = [];
  const nodes = new Map();
  let heat = 1;

  function node(key, label, kind) {
    let n = nodes.get(key);
    if (!n) {
      const angle = Math.random() * Math.PI * 2, radius = 80 + Math.random() * 160;
      n = { key, label, kind, degree: 0, x: Math.cos(angle) * radius, y: Math.sin(angle) * radius, vx: 0, vy: 0, seq: 0 };
      nodes.set(key, n);
    }
    return n;
  }

  function addEdge(item) {
    if (item.type !== 'Edit' && item.type !== 'New') return;
    if (item.actor === 'Bot') return;
    const a = node('u|' + item.user, item.user, 'user');
    const b = node('p|' + item.domain + '|' + item.title, item.title, 'page');
    a.seq = b.seq = item.seq;
    a.degree++; b.degree++;
    edges.push({ a, b });
    while (edges.length > MAX_EDGES) {
      const old = edges.shift();
      for (const n of [old.a, old.b]) if (--n.degree <= 0) nodes.delete(n.key);
    }
    heat = Math.min(1, heat + 0.05);
  }

  function simulate() {
    const list = [...nodes.values()];
    for (let i = 0; i < list.length; i++) {
      const a = list[i];
      for (let j = i + 1; j < list.length; j++) {
        const b = list[j];
        let dx = a.x - b.x, dy = a.y - b.y;
        let d2 = dx * dx + dy * dy;
        if (d2 > 40000) continue;
        if (d2 < 1) { dx = Math.random() - .5; dy = Math.random() - .5; d2 = 1; }
        const f = 420 / d2;
        a.vx += dx * f; a.vy += dy * f; b.vx -= dx * f; b.vy -= dy * f;
      }
      a.vx -= a.x * 0.006; a.vy -= a.y * 0.009;
    }
    for (const { a, b } of edges) {
      const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1;
      const f = (d - 46) / d * 0.03;
      a.vx += dx * f; a.vy += dy * f; b.vx -= dx * f; b.vy -= dy * f;
    }
    for (const n of list) {
      n.vx *= 0.82; n.vy *= 0.82;
      n.x += Math.max(-8, Math.min(8, n.vx)) * heat;
      n.y += Math.max(-8, Math.min(8, n.vy)) * heat;
    }
    heat = Math.max(0.12, heat * 0.995);
    return list;
  }

  function network() {
    const p = prepare(canvas());
    if (!p) return;
    const { ctx, width, height } = p;
    const list = simulate();
    if (!list.length) { emptyText(ctx, width, height); return; }

    let extentX = 1, extentY = 1;
    for (const n of list) { extentX = Math.max(extentX, Math.abs(n.x)); extentY = Math.max(extentY, Math.abs(n.y)); }
    const scale = Math.min(1.8, (width / 2 - 40) / extentX, (height / 2 - 24) / extentY);
    const X = n => width / 2 + n.x * scale, Y = n => height / 2 + n.y * scale;
    const radius = n => Math.min(14, 3.5 + Math.sqrt(n.degree) * 1.8);

    let hit = null;
    if (mouse) hit = list.find(n => Math.hypot(mouse.x - X(n), mouse.y - Y(n)) <= radius(n) + 3) || null;

    ctx.lineWidth = 1;
    for (const { a, b } of edges) {
      const lit = hit && (a === hit || b === hit);
      ctx.strokeStyle = lit ? colors.ink : '#2f3d52';
      ctx.beginPath(); ctx.moveTo(X(a), Y(a)); ctx.lineTo(X(b), Y(b)); ctx.stroke();
    }
    for (const n of list) {
      ctx.beginPath();
      if (n.kind === 'page') ctx.arc(X(n), Y(n), radius(n), 0, Math.PI * 2);
      else ctx.rect(X(n) - radius(n) * .85, Y(n) - radius(n) * .85, radius(n) * 1.7, radius(n) * 1.7);
      ctx.fillStyle = n.kind === 'page' ? colors.s1 : colors.s2;
      ctx.fill();
      ctx.lineWidth = 2; ctx.strokeStyle = colors.card; ctx.stroke();
    }
    ctx.textAlign = 'center';
    ctx.font = '11px "Segoe UI", system-ui, sans-serif';
    ctx.fillStyle = colors.ink;
    for (const n of [...list].sort((a, b) => b.degree - a.degree).slice(0, 10)) {
      if (n.degree < 3) break;
      ctx.fillText(clip(ctx, n.label, 170), X(n), Y(n) - radius(n) - 4);
    }
    const box = canvas().getBoundingClientRect();
    if (hit) showTip(`${hit.label}\n${hit.kind === 'page' ? 'Page' : 'Editor'} · ${hit.degree} recent changes`, box.left + mouse.x, box.top + mouse.y);
    else if (mouse) hideTip();
    canvas().style.cursor = hit ? 'pointer' : 'default';
    canvas().onclick = () => { if (hit) onPick(hit.seq); };
  }

  // ---------------------------------------------------------------- heatmap
  const ramp = ['#0e3d7e', '#1757ac', '#2370cd', '#338ced', '#6aabf1', '#9dc8f7'];

  function heatmap() {
    const p = prepare(canvas());
    if (!p) return;
    const { ctx, width, height } = p;
    const h = data && data.heatmap;
    if (!h || !h.wikis.length) { emptyText(ctx, width, height); return; }
    const left = 180, bottom = 22, columns = h.minutes;
    const cw = (width - left - 4) / columns, ch = Math.min(34, (height - bottom) / h.wikis.length);
    const max = Math.max(1, ...h.cells.map(row => Math.max(...row)));
    ctx.textBaseline = 'middle';
    h.wikis.forEach((wiki, r) => {
      ctx.fillStyle = colors.muted; ctx.textAlign = 'right';
      ctx.fillText(clip(ctx, wiki, left - 14), left - 8, r * ch + ch / 2);
      h.cells[r].forEach((v, c) => {
        ctx.fillStyle = v ? ramp[Math.round(Math.sqrt(v / max) * (ramp.length - 1))] : '#1b2330';
        ctx.fillRect(left + c * cw, r * ch, Math.max(1, cw - 2), Math.max(1, ch - 2));
      });
    });
    ctx.textBaseline = 'alphabetic'; ctx.textAlign = 'left'; ctx.fillStyle = colors.muted;
    for (let c = 0; c < columns; c += 5) ctx.fillText(Charts.clock(h.first + c * 60).slice(0, 5), left + c * cw, h.wikis.length * ch + 15);
    hover(canvas(), (x, y) => {
      const c = Math.floor((x - left) / cw), r = Math.floor(y / ch);
      if (c < 0 || c >= columns || r < 0 || r >= h.wikis.length) return null;
      return `${h.wikis[r]}\n${Charts.clock(h.first + c * 60).slice(0, 5)} UTC: ${num(h.cells[r][c])} changes`;
    });
  }

  // ---------------------------------------------------------------- treemap
  function squarify(items, x, y, w, h, out) {
    const total = items.reduce((a, b) => a + b.value, 0);
    if (!total || w <= 0 || h <= 0) return out;
    const scaled = items.map(i => ({ ...i, area: i.value / total * w * h }));
    let index = 0;
    while (index < scaled.length) {
      const side = Math.min(w, h);
      let row = [scaled[index]], sum = scaled[index].area, best = worst(row, sum, side);
      for (let j = index + 1; j < scaled.length; j++) {
        const next = [...row, scaled[j]], nextSum = sum + scaled[j].area, score = worst(next, nextSum, side);
        if (score > best) break;
        row = next; sum = nextSum; best = score;
      }
      const thick = sum / side;
      let offset = 0;
      for (const item of row) {
        const len = item.area / thick;
        out.push(w >= h ? { ...item, x, y: y + offset, w: thick, h: len } : { ...item, x: x + offset, y, w: len, h: thick });
        offset += len;
      }
      if (w >= h) { x += thick; w -= thick; } else { y += thick; h -= thick; }
      index += row.length;
    }
    return out;
  }

  function worst(row, sum, side) {
    const max = Math.max(...row.map(r => r.area)), min = Math.min(...row.map(r => r.area));
    return Math.max(side * side * max / (sum * sum), sum * sum / (side * side * min));
  }

  function treemap() {
    const p = prepare(canvas());
    if (!p) return;
    const { ctx, width, height } = p;
    const items = data && data.wikis;
    if (!items || !items.length) { emptyText(ctx, width, height); return; }
    const rects = squarify(items, 0, 0, width, height, []);
    ctx.textBaseline = 'top'; ctx.textAlign = 'left';
    for (const r of rects) {
      ctx.fillStyle = '#1a4c86';
      ctx.fillRect(r.x, r.y, Math.max(0, r.w - 2), Math.max(0, r.h - 2));
      if (r.w > 66 && r.h > 34) {
        ctx.fillStyle = colors.ink;
        ctx.font = '600 12px "Segoe UI", system-ui, sans-serif';
        ctx.fillText(clip(ctx, r.name.replace(/\.org$/, ''), r.w - 14), r.x + 7, r.y + 6);
        ctx.font = '11px "Segoe UI", system-ui, sans-serif';
        ctx.fillText(compact(r.value), r.x + 7, r.y + 21);
      }
    }
    const total = items.reduce((a, b) => a + b.value, 0);
    hover(canvas(), (x, y) => {
      const r = rects.find(q => x >= q.x && x < q.x + q.w && y >= q.y && y < q.y + q.h);
      return r ? `${r.name}\n${num(r.value)} changes (${(100 * r.value / total).toFixed(1)}% of the top ${items.length})` : null;
    });
  }

  // ---------------------------------------------------------------- flow
  function flow() {
    const target = stageSvg();
    const flows = data && data.flows;
    if (!flows || !flows.length) { target.replaceChildren(el('p', 'empty', 'No data yet')); return; }
    const width = 960, height = 460, top = 10, plotH = 440, nodeW = 14, gap = 10;
    const projects = new Map();
    for (const f of flows) projects.set(f.project, (projects.get(f.project) || 0) + f.value);
    const main = new Set([...projects].sort((a, b) => b[1] - a[1]).slice(0, 5).map(p => p[0]));
    const rows = flows.map(f => ({ path: [main.has(f.project) ? f.project : 'Other projects', f.type, f.actor], value: f.value }));
    const total = rows.reduce((a, b) => a + b.value, 0);
    const levels = [0, 1, 2].map(level => {
      const sums = new Map();
      for (const r of rows) sums.set(r.path[level], (sums.get(r.path[level]) || 0) + r.value);
      return [...sums].sort((a, b) => b[1] - a[1]);
    });
    const scale = (plotH - gap * (Math.max(...levels.map(l => l.length)) - 1)) / total;
    const position = levels.map(level => {
      const map = new Map();
      let y = top;
      for (const [key, v] of level) { map.set(key, y); y += v * scale + gap; }
      return map;
    });
    const xs = [150, 473, 796];
    const root = svg('svg', { viewBox: `0 0 ${width} ${height}`, role: 'img', 'aria-label': 'Flow of changes from project to type to actor' });

    for (let level = 0; level < 2; level++) {
      const links = new Map();
      for (const r of rows) {
        const key = r.path[level] + '\u0000' + r.path[level + 1];
        links.set(key, (links.get(key) || 0) + r.value);
      }
      const ordered = [...links].map(([key, v]) => { const [from, to] = key.split('\u0000'); return { from, to, v }; })
        .sort((a, b) => position[level].get(a.from) - position[level].get(b.from) || position[level + 1].get(a.to) - position[level + 1].get(b.to));
      const used = [new Map(), new Map()];
      for (const { from, to, v } of ordered) {
        const h = v * scale;
        const y0 = position[level].get(from) + (used[0].get(from) || 0);
        const y1 = position[level + 1].get(to) + (used[1].get(to) || 0);
        used[0].set(from, (used[0].get(from) || 0) + h);
        used[1].set(to, (used[1].get(to) || 0) + h);
        const x0 = xs[level] + nodeW, x1 = xs[level + 1], mx = (x0 + x1) / 2;
        const path = svg('path', {
          d: `M${x0},${y0} C${mx},${y0} ${mx},${y1} ${x1},${y1} L${x1},${y1 + h} C${mx},${y1 + h} ${mx},${y0 + h} ${x0},${y0 + h} Z`,
          fill: colors.s1, 'fill-opacity': 0.22
        });
        Charts.tip(path, `${from} → ${to}: ${num(v)}`);
        root.appendChild(path);
      }
    }
    levels.forEach((level, i) => {
      for (const [key, v] of level) {
        const y = position[i].get(key), h = Math.max(1, v * scale);
        const rect = svg('rect', { x: xs[i], y, width: nodeW, height: h, rx: 2, fill: colors.s1 });
        Charts.tip(rect, `${key}: ${num(v)}`);
        root.appendChild(rect);
        if (h >= 9) {
          const label = svg('text', { x: i === 0 ? xs[i] - 8 : xs[i] + nodeW + 8, y: y + h / 2 + 4, 'text-anchor': i === 0 ? 'end' : 'start', fill: colors.ink, 'font-size': 12 });
          label.textContent = `${key} ${compact(v)}`;
          root.appendChild(label);
        }
      }
    });
    target.replaceChildren(root);
  }

  // ---------------------------------------------------------------- common
  function clip(ctx, text, max) {
    if (ctx.measureText(text).width <= max) return text;
    let end = text.length;
    while (end > 1 && ctx.measureText(text.slice(0, end) + '…').width > max) end--;
    return text.slice(0, end) + '…';
  }

  function emptyText(ctx, width, height) {
    ctx.fillStyle = colors.muted; ctx.textAlign = 'center';
    ctx.fillText('Waiting for data…', width / 2, height / 2);
  }

  const hints = {
    river: 'Each bubble is a change; size = bytes, red ring = removal. Hover to freeze, click for details.',
    network: 'Recent edits by people: squares are editors, circles are pages. Clusters reveal hot spots.',
    heatmap: 'Activity per wiki and per minute over the last 30 minutes.',
    treemap: 'Share of activity per wiki since the session started.',
    flow: 'How changes split from project to change type to actor.'
  };

  const animated = () => mode === 'river' || mode === 'network';

  function loop(time) {
    frame = 0;
    if (!active || !animated() || document.hidden) return;
    const dt = Math.min(0.1, (time - (last || time)) / 1000);
    last = time;
    if (mode === 'river') river(dt); else network();
    frame = requestAnimationFrame(loop);
  }

  function render() {
    const isFlow = mode === 'flow';
    canvas().hidden = isFlow;
    stageSvg().hidden = !isFlow;
    document.getElementById('visualHint').textContent = hints[mode];
    const box = document.getElementById('visualLegend');
    if (mode === 'river') legend(box, [['Edit', colors.s1], ['New page', colors.s2], ['Log action', colors.s3], ['Categorization', colors.s4]]);
    else if (mode === 'network') legend(box, [['Page (circle)', colors.s1], ['Editor (square)', colors.s2]]);
    else box.replaceChildren();

    if (!active) return;
    canvas().onclick = canvas().onmousemove = canvas().onmouseleave = null;
    canvas().style.cursor = 'default';
    if (animated()) {
      canvas().onmousemove = e => {
        const r = canvas().getBoundingClientRect();
        mouse = { x: e.clientX - r.left, y: e.clientY - r.top };
      };
      canvas().onmouseleave = () => { mouse = null; hideTip(); };
      last = 0;
      if (!frame) frame = requestAnimationFrame(loop);
    } else if (mode === 'heatmap') heatmap();
    else if (mode === 'treemap') treemap();
    else flow();
  }

  return {
    feed,
    set onPick(handler) { onPick = handler; },
    setActive(value) {
      active = value;
      if (!value) { waiting.length = 0; particles.length = 0; mouse = null; hideTip(); }
      else render();
    },
    setMode(value) { mode = value; mouse = null; hideTip(); waiting.length = 0; render(); },
    update(payload) { data = payload; if (active && !animated()) render(); },
    resize() { if (active) render(); },
    reset() { particles.length = 0; waiting.length = 0; edges.length = 0; nodes.clear(); data = null; if (active) render(); }
  };
})();
