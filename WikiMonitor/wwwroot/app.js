'use strict';

// Dashboard controller. The host (C#) does all collection and aggregation; this page only displays.
// Everything that comes from the stream is inserted with textContent, never as HTML.
(() => {
  const { el, num, compact, signed, clock, colors } = Charts;
  const $ = id => document.getElementById(id);
  const host = window.chrome && window.chrome.webview;
  const send = message => host && host.postMessage(message);

  const MAX_ITEMS = 1500;
  const MAX_ROWS = 300;

  const state = {
    view: 'overview',
    range: 5,
    items: [],      // newest first
    alerts: [],     // newest first
    severity: '',
    rates: [],
    skipped: 0,
    lastTick: null,
    selected: null,
    unread: 0
  };

  // ---------------------------------------------------------------- navigation
  function setView(name) {
    if (!$('view-' + name)) return;
    state.view = name;
    document.querySelectorAll('.tab').forEach(t => t.classList.toggle('active', t.dataset.view === name));
    document.querySelectorAll('.view').forEach(v => v.classList.toggle('active', v.id === 'view-' + name));
    Charts.hideTip();
    Visuals.setActive(name === 'visual');
    if (name === 'alerts') { state.unread = 0; badge(); renderAlerts(); }
    if (name === 'live') renderFeed();
    send({ cmd: 'view', name, range: state.range });
    window.scrollTo(0, 0);
  }

  function segmented(container, attribute, handler) {
    container.addEventListener('click', e => {
      const button = e.target.closest('button[data-' + attribute + ']');
      if (!button) return;
      container.querySelectorAll('button').forEach(b => b.classList.toggle('on', b === button));
      handler(button.dataset[attribute]);
    });
  }

  // ---------------------------------------------------------------- shared renderers
  const actorTag = { Bot: 'bot', Temporary: 'temp', Anonymous: 'ip' };
  const typeLabel = { Edit: 'edit', New: 'new', Log: 'log', Categorize: 'category', Other: 'other' };

  function deltaNode(item) {
    if (!item.hasSize) return el('span', 'muted', '—');
    return el('span', item.delta > 0 ? 'pos' : item.delta < 0 ? 'neg' : 'muted', signed(item.delta));
  }

  function userNodes(item) {
    const nodes = [];
    if (actorTag[item.actor]) nodes.push(el('span', 'tag', actorTag[item.actor]));
    nodes.push(document.createTextNode(item.user));
    return nodes;
  }

  function summaryNodes(item) {
    const nodes = [];
    if (item.revert) nodes.push(el('span', 'tag revert', 'revert?'));
    if (item.minor) nodes.push(el('span', 'tag', 'minor'));
    if (item.log) nodes.push(el('span', 'tag', item.log));
    nodes.push(document.createTextNode(item.comment));
    return nodes;
  }

  function row(item) {
    const tr = el('tr', item.watched ? 'watched' : '');
    if (item.seq === state.selected) tr.classList.add('selected');
    tr.dataset.seq = item.seq;
    const cell = (className, ...children) => {
      const td = el('td', className);
      td.append(...children);
      tr.appendChild(td);
      return td;
    };
    cell('muted', clock(item.t));
    cell('muted', item.domain.replace(/\.org$/, ''));
    const type = el('span', 'dot');
    type.style.background = { Edit: colors.s1, New: colors.s2, Log: colors.s3, Categorize: colors.s4 }[item.type] || colors.muted;
    cell('', type, typeLabel[item.type] || item.type);
    cell('', item.title).title = item.title;
    cell('', ...userNodes(item)).title = item.user;
    cell('n', deltaNode(item));
    cell('muted', ...summaryNodes(item)).title = item.comment;
    return tr;
  }

  function listItem(lead, main, side, meta, seq) {
    const node = el('div', 'item' + (seq ? ' clickable' : ''));
    node.append(lead, el('span', 'main', main), side || el('span'), el('span', 'meta', meta));
    if (seq) node.addEventListener('click', () => openDrawer(seq));
    return node;
  }

  function alertNode(a) {
    const symbol = { High: '▲ High', Medium: '◆ Medium', Low: '● Low', Info: 'ℹ Info' }[a.severity];
    return listItem(el('span', 'sev ' + a.severity, symbol), `${a.kind} — ${a.title}`,
      el('span', 'muted', clock(a.time)), `${a.message} · ${a.domain}`, a.seq);
  }

  // ---------------------------------------------------------------- live feed
  function matches(item) {
    const q = $('fSearch').value.trim().toLowerCase();
    const type = $('fType').value, actor = $('fActor').value;
    const min = Number($('fDelta').value) || 0;
    if (type && item.type !== type) return false;
    if (actor && item.actor !== actor) return false;
    if ($('fRevert').checked && !item.revert) return false;
    if ($('fWatched').checked && !item.watched) return false;
    if (min > 0 && Math.abs(item.delta) < min) return false;
    return !q || item.title.toLowerCase().includes(q) || item.user.toLowerCase().includes(q)
      || item.comment.toLowerCase().includes(q) || item.domain.includes(q);
  }

  function feedInfo(shown) {
    $('feedInfo').textContent = `${num(shown)} shown` + (state.skipped ? ` · ${num(state.skipped)} skipped during bursts (still counted)` : '');
    $('feedEmpty').hidden = shown > 0;
    $('feedEmpty').textContent = state.items.length ? 'No change matches these filters.' : 'Waiting for changes…';
  }

  function renderFeed() {
    const rows = [];
    for (const item of state.items) {
      if (matches(item)) rows.push(row(item));
      if (rows.length >= MAX_ROWS) break;
    }
    $('feedBody').replaceChildren(...rows);
    feedInfo(rows.length);
  }

  function addFeed(items) {
    for (const item of items) state.items.unshift(item);
    if (state.items.length > MAX_ITEMS) state.items.length = MAX_ITEMS;
    Visuals.feed(items);
    if (state.view !== 'live') return;
    const body = $('feedBody');
    // Keep the reading position when the user has scrolled down.
    const wrap = body.closest('.table-wrap');
    const before = wrap.scrollHeight, scrolled = wrap.scrollTop > 4;
    for (const item of items) if (matches(item)) body.prepend(row(item));
    while (body.rows.length > MAX_ROWS) body.deleteRow(-1);
    if (scrolled) wrap.scrollTop += wrap.scrollHeight - before;
    feedInfo(body.rows.length);
  }

  // ---------------------------------------------------------------- alerts
  function badge() {
    $('alertBadge').hidden = state.unread === 0;
    $('alertBadge').textContent = state.unread > 99 ? '99+' : state.unread;
  }

  function renderAlerts() {
    const list = state.alerts.filter(a => !state.severity || a.severity === state.severity).slice(0, 300);
    $('alertList').replaceChildren(...(list.length ? list.map(alertNode) : [el('p', 'empty', 'No alert yet.')]));
  }

  function renderMiniAlerts() {
    const list = state.alerts.slice(0, 8);
    $('miniAlerts').replaceChildren(...(list.length ? list.map(alertNode) : [el('p', 'empty', 'No alert yet.')]));
  }

  function addAlerts(items) {
    for (const a of items) state.alerts.unshift(a);
    if (state.alerts.length > 2000) state.alerts.length = 2000;
    if (state.view === 'alerts') renderAlerts();
    else {
      state.unread += items.filter(a => a.severity === 'High' || a.severity === 'Medium').length;
      badge();
    }
    renderMiniAlerts();
  }

  // ---------------------------------------------------------------- ticks
  function kpis(k) {
    const t = k.totals;
    const share = v => t.events ? (100 * v / t.events).toFixed(1) + '%' : '0%';
    const approx = k.approximate ? '≈' : '';
    $('kRate').textContent = k.rate.toFixed(1);
    $('kEvents').textContent = compact(t.events);
    $('kReceived').textContent = `${compact(k.received)} received`;
    $('kEdits').textContent = compact(t.edits);
    $('kNew').textContent = `${compact(t.newPages)} new pages`;
    $('kAdded').textContent = compact(t.bytesAdded);
    $('kRemoved').textContent = `${compact(t.bytesRemoved)} removed`;
    $('kPages').textContent = approx + compact(k.uniquePages);
    $('kUsers').textContent = `${approx}${compact(k.uniqueUsers)} users`;
    $('kBots').textContent = share(t.bots);
    $('kTemp').textContent = `${share(t.temporary + t.anonymous)} temporary / IP`;
    $('kReverts').textContent = compact(t.reverts);
    $('kLog').textContent = `${compact(t.logActions)} log actions`;
    $('kAlerts').textContent = compact(k.alerts);
    $('kHigh').textContent = `${compact(k.highAlerts)} high`;
    $('scope').textContent = 'Scope: ' + k.scope;
    $('scope').title = k.scope;
    state.rates.push(k.rate);
    if (state.rates.length > 90) state.rates.shift();
    Charts.sparkline($('spark'), state.rates);
  }

  function overview(o, totals) {
    Charts.columns($('activity'), o.series, o.step);
    Charts.diverging($('bytes'), o.series);
    Charts.donut($('actors'), [
      { name: 'Registered', value: totals.humans }, { name: 'Bots', value: totals.bots },
      { name: 'Temporary', value: totals.temporary }, { name: 'Anonymous IP', value: totals.anonymous }
    ]);
    Charts.donut($('types'), [
      { name: 'Edits', value: totals.edits }, { name: 'New pages', value: totals.newPages },
      { name: 'Log actions', value: totals.logActions }, { name: 'Categorization', value: totals.categorizations }
    ]);
    Charts.bars($('topWikis'), o.topWikis);
    const pages = o.topPages.map(p => listItem(el('span', 'muted', num(p.changes) + '×'), p.title,
      el('span', p.net < 0 ? 'neg' : 'pos', signed(p.net)),
      `${p.domain} · ${p.editors} editor(s)${p.reverts ? ' · ' + p.reverts + ' revert(s)' : ''}`, p.seq));
    $('hotPages').replaceChildren(...(pages.length ? pages : [el('p', 'empty', 'No data yet')]));
  }

  function table(container, headers, rows) {
    if (!rows.length) { container.replaceChildren(el('p', 'empty', 'No data yet')); return; }
    const t = el('table', 'rank');
    const head = t.createTHead().insertRow();
    headers.forEach(([label, numeric]) => head.appendChild(el('th', numeric ? 'n' : '', label)));
    const body = t.createTBody();
    for (const { cells, seq } of rows) {
      const tr = body.insertRow();
      cells.forEach((value, i) => {
        const td = tr.insertCell();
        td.className = headers[i][1] ? 'n' : '';
        td.textContent = value;
        td.title = value;
      });
      tr.addEventListener('click', () => openDrawer(seq));
    }
    container.replaceChildren(t);
  }

  function rankings(r) {
    const pageRows = (list, a, b) => list.map(p => ({ seq: p.seq, cells: [p.title, p.domain.replace(/\.org$/, ''), a(p), b(p)] }));
    table($('rPages'), [['Page'], ['Wiki'], ['Changes', 1], ['Net', 1]], pageRows(r.pages, p => num(p.changes), p => signed(p.net)));
    table($('rContested'), [['Page'], ['Wiki'], ['Reverts', 1], ['Editors', 1]], pageRows(r.contested, p => num(p.reverts), p => num(p.editors)));
    table($('rEditors'), [['Page'], ['Wiki'], ['Editors', 1], ['Changes', 1]], pageRows(r.editors, p => num(p.editors), p => num(p.changes)));
    table($('rChurn'), [['Page'], ['Wiki'], ['Churn', 1], ['Net', 1]], pageRows(r.churn, p => compact(p.churn), p => signed(p.net)));
    const userRows = list => list.map(u => ({ seq: u.seq, cells: [u.name, u.actor, num(u.changes), signed(u.net)] }));
    table($('rUsers'), [['User'], ['Kind'], ['Changes', 1], ['Net', 1]], userRows(r.users));
    table($('rBots'), [['Bot'], ['Kind'], ['Changes', 1], ['Net', 1]], userRows(r.bots));
    Charts.bars($('rLanguages'), r.languages);
    Charts.bars($('rNamespaces'), r.namespaces);
    Charts.bars($('rHistogram'), r.histogram);
    const max = Math.max(1, ...r.words.map(w => w.value));
    const words = [...r.words].sort((a, b) => a.name.localeCompare(b.name)).map(w => {
      const span = el('span', '', w.name);
      span.style.fontSize = (11 + 19 * Math.sqrt(w.value / max)) + 'px';
      span.style.opacity = 0.55 + 0.45 * Math.sqrt(w.value / max);
      Charts.tip(span, `${w.name}: ${num(w.value)}`);
      return span;
    });
    $('rWords').replaceChildren(...(words.length ? words : [el('p', 'empty', 'No data yet')]));
  }

  function logs(l) {
    Charts.bars($('logActions'), l.actions);
    const items = l.recent.map(i => listItem(el('span', 'tag', i.log), i.title || '(no title)',
      el('span', 'muted', clock(i.t)), `${i.user} · ${i.domain}${i.comment ? ' · ' + i.comment : ''}`, i.seq));
    $('logRecent').replaceChildren(...(items.length ? items : [el('p', 'empty', 'No log action yet.')]));
  }

  function tick(message) {
    state.lastTick = message;
    kpis(message.kpi);
    if (message.view !== state.view) return;
    if (message.overview) overview(message.overview, message.kpi.totals);
    if (message.visual) Visuals.update(message.visual);
    if (message.rankings) rankings(message.rankings);
    if (message.logs) logs(message.logs);
  }

  // ---------------------------------------------------------------- details drawer
  function openDrawer(seq) {
    state.selected = seq;
    send({ cmd: 'details', seq });
  }

  function showDetails(item) {
    if (!item) { toast('This change is no longer in memory.'); return; }
    state.selected = item.seq;
    $('drawer').hidden = false;
    $('dTitle').textContent = item.title || '(no title)';
    const meta = [
      ['Wiki', item.domain],
      ['Time', new Date(item.t * 1000).toISOString().replace('T', ' ').replace('.000Z', ' UTC')],
      ['Type', item.log ? `${item.type} (${item.log})` : item.type],
      ['Namespace', item.ns],
      ['User', `${item.user} (${item.actor})`],
      ['Bytes', item.hasSize ? signed(item.delta) : '—'],
      ['Flags', [item.minor && 'minor', item.revert && 'suspected revert', item.watched && 'watched'].filter(Boolean).join(', ') || '—'],
      ['Summary', item.comment || '—']
    ];
    $('dMeta').replaceChildren(...meta.flatMap(([k, v]) => [el('dt', '', k), el('dd', '', v)]));
    $('dDiff').disabled = !item.diff;
    $('dDiff').textContent = 'Show diff';
    $('dOpenDiff').disabled = !item.diff && item.type !== 'New';
    $('dDiffView').replaceChildren();
    document.querySelectorAll('#feedBody tr').forEach(tr => tr.classList.toggle('selected', Number(tr.dataset.seq) === item.seq));
  }

  function showDiff(message) {
    if (message.seq !== state.selected) return;
    $('dDiff').textContent = 'Reload diff';
    $('dDiff').disabled = false;
    if (message.error) { $('dDiffView').replaceChildren(el('p', 'muted', message.error)); return; }
    const lines = message.lines.map(line => {
      const div = el('div', line.kind);
      for (const s of line.segments) div.appendChild(s.changed ? el('mark', '', s.text) : document.createTextNode(s.text));
      if (!line.segments.length) div.appendChild(document.createTextNode(' '));
      return div;
    });
    $('dDiffView').replaceChildren(...(lines.length ? lines : [el('p', 'muted', 'No textual difference.')]));
  }

  function closeDrawer() { $('drawer').hidden = true; state.selected = null; }

  let toastTimer = 0;
  function toast(text) {
    $('toast').textContent = text;
    $('toast').hidden = false;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => { $('toast').hidden = true; }, 3500);
  }

  function reset() {
    state.items = [];
    state.alerts = [];
    state.rates = [];
    state.skipped = 0;
    state.unread = 0;
    badge();
    closeDrawer();
    Visuals.reset();
    renderFeed();
    renderAlerts();
    renderMiniAlerts();
  }

  // ---------------------------------------------------------------- wiring
  document.querySelectorAll('.tab').forEach(t => t.addEventListener('click', () => setView(t.dataset.view)));
  segmented($('range'), 'range', value => { state.range = Number(value); send({ cmd: 'view', name: state.view, range: state.range }); });
  segmented($('severity'), 'severity', value => { state.severity = value; renderAlerts(); });
  segmented($('visualTabs'), 'visual', value => Visuals.setMode(value));
  Visuals.onPick = openDrawer;

  ['fSearch', 'fDelta'].forEach(id => $(id).addEventListener('input', renderFeed));
  ['fType', 'fActor', 'fRevert', 'fWatched'].forEach(id => $(id).addEventListener('change', renderFeed));
  $('feedBody').addEventListener('click', e => {
    const tr = e.target.closest('tr');
    if (tr) openDrawer(Number(tr.dataset.seq));
  });

  $('dClose').addEventListener('click', closeDrawer);
  $('dDiff').addEventListener('click', () => {
    $('dDiff').disabled = true;
    $('dDiffView').replaceChildren(el('p', 'muted', 'Loading diff from the wiki…'));
    send({ cmd: 'diff', seq: state.selected });
  });
  const action = (id, cmd, target) => $(id).addEventListener('click', () => send({ cmd, seq: state.selected, target }));
  action('dOpenPage', 'open', 'page');
  action('dOpenDiff', 'open', 'diff');
  action('dOpenUser', 'open', 'user');
  action('dWatchPage', 'watch', 'page');
  action('dWatchUser', 'watch', 'user');
  document.addEventListener('keydown', e => { if (e.key === 'Escape') closeDrawer(); });

  Charts.legend($('activityLegend'), [['Edits', colors.s1], ['New pages', colors.s2], ['Log actions', colors.s3], ['Categorization', colors.s4]]);
  Charts.legend($('bytesLegend'), [['Added', colors.s1], ['Removed', colors.neg]]);

  let resizeTimer = 0;
  window.addEventListener('resize', () => {
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(() => {
      if (state.lastTick) tick(state.lastTick);
      Visuals.resize();
    }, 150);
  });
  document.addEventListener('visibilitychange', () => { if (!document.hidden) Visuals.resize(); });

  if (host) {
    host.addEventListener('message', e => {
      const m = e.data;
      switch (m.type) {
        case 'tick': tick(m); break;
        case 'feed': state.skipped += m.skipped; addFeed(m.items); break;
        case 'alerts': addAlerts(m.items); break;
        case 'details': showDetails(m.item); break;
        case 'diff': showDiff(m); break;
        case 'view': setView(m.name); break;
        case 'paused': $('frozen').hidden = !m.value; break;
        case 'toast': toast(m.text); break;
        case 'reset': reset(); break;
      }
    });
  }

  renderMiniAlerts();
  send({ cmd: 'ready' });
})();
