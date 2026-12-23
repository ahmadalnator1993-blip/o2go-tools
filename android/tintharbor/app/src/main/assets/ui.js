/* Tint Harbor — screens, saving, sounds, ads and the game loop. */
(function () {
  'use strict';
  const $ = (q) => document.querySelector(q);
  const KEY = 'tintharbor.v1';
  const GIFTS = [50, 60, 80, 100, 120, 150, 250];
  const HINT_COST = 30, RAINBOW_COST = 120;
  const native = window.Android || null;
  const APP_VERSION = '1.0.1';

  /* ---------------- saving ---------------- */
  const defaults = { level: 1, coins: 100, museum: [], daily: {}, gift: { last: '', streak: 0 }, set: { sound: true, music: true, vib: true, symbols: false }, noAds: false, cur: null, tips: {}, stars: {}, town: {}, weekly: {}, prices: {},
    inv: { bomb: 0, row: 0 }, missions: {}, wheel: {}, rec: {}, skin: 'classic', skins: ['classic'], photos: [], lang: '', modes: { calm: 1, rush: 1 }, rushBest: {}, ev: {}, albums: {} };
  let S;
  try { S = Object.assign({}, defaults, JSON.parse(localStorage.getItem(KEY) || '{}')); } catch (_) { S = Object.assign({}, defaults); }
  S.set = Object.assign({}, defaults.set, S.set); S.gift = Object.assign({}, defaults.gift, S.gift);
  ['stars', 'town', 'weekly', 'prices', 'missions', 'wheel', 'rec', 'rushBest', 'ev', 'albums'].forEach((k) => { if (!S[k] || typeof S[k] !== 'object' || Array.isArray(S[k])) S[k] = {}; });
  S.inv = Object.assign({ bomb: 0, row: 0 }, S.inv); S.modes = Object.assign({ calm: 1, rush: 1 }, S.modes);
  if (!Array.isArray(S.skins)) S.skins = ['classic']; if (!Array.isArray(S.photos)) S.photos = [];
  const T = (en, v) => (window.T ? window.T(en, v) : en.replace(/\{(\w+)\}/g, (_, k) => (v && v[k] != null ? v[k] : '')));
  // listeners for the extra screens (missions, records, analytics) in extra.js
  const listeners = {};
  function emit(name, data) { (listeners[name] || []).forEach((f) => { try { f(data); } catch (e) { console.error(e); } }); }
  function save() { try { localStorage.setItem(KEY, JSON.stringify(S)); } catch (_) { /* storage full or blocked */ } }

  function today(off) { const d = new Date(Date.now() + (off || 0) * 864e5); return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0'); }
  const dailyId = () => 'D-' + today();
  function prettyDate(id) { const p = id.slice(2).split('-'); return new Date(+p[0], +p[1] - 1, +p[2]).toLocaleDateString(window.TLang === 'ar' ? 'ar' : 'en-US', { month: 'short', day: 'numeric' }); }

  /* ---------------- sound ---------------- */
  let AC = null;
  function ac() { if (!AC) { try { AC = new (window.AudioContext || window.webkitAudioContext)(); } catch (_) { AC = null; } } if (AC && AC.state === 'suspended') AC.resume(); return AC; }
  function tone(f, d, type, vol, when, slide) {
    if (!S.set.sound) return; const a = ac(); if (!a) return;
    const t = a.currentTime + (when || 0), o = a.createOscillator(), g = a.createGain();
    o.type = type || 'sine'; o.frequency.setValueAtTime(f, t); if (slide) o.frequency.exponentialRampToValueAtTime(slide, t + d);
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol || 0.15, t + 0.01); g.gain.exponentialRampToValueAtTime(0.0001, t + d);
    o.connect(g); g.connect(a.destination); o.start(t); o.stop(t + d + 0.02);
  }
  let lastPlop = 0;
  const sfx = {
    tap() { tone(520, 0.08, 'triangle', 0.12); },
    launch() { tone(300, 0.18, 'sine', 0.14, 0, 620); },
    plop() { const n = performance.now(); if (n - lastPlop < 45) return; lastPlop = n; tone(700 + Math.random() * 300, 0.07, 'sine', 0.08, 0, 420); },
    dock() { tone(392, 0.12, 'triangle', 0.12); tone(523, 0.14, 'triangle', 0.12, 0.08); },
    empty() { tone(660, 0.1, 'sine', 0.1); tone(990, 0.16, 'sine', 0.1, 0.07); },
    mix() { [523, 659, 784].forEach((f, i) => tone(f, 0.16, 'triangle', 0.12, i * 0.06)); },
    no() { tone(180, 0.16, 'square', 0.06); },
    win() { [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, 0.26, 'triangle', 0.14, i * 0.1)); },
    lose() { [392, 330, 262].forEach((f, i) => tone(f, 0.28, 'sine', 0.13, i * 0.16)); },
    coin() { tone(988, 0.08, 'square', 0.06); tone(1319, 0.14, 'square', 0.06, 0.07); },
    perfect(n) { const b = 523 * Math.pow(2, Math.min(8, n - 1) / 12); [1, 1.26, 1.5].forEach((m, i) => tone(b * m, 0.14, 'triangle', 0.1, i * 0.05)); },
    crack() { tone(1800, 0.05, 'square', 0.04, 0, 900); },
    unlock() { tone(784, 0.08, 'triangle', 0.1); tone(1175, 0.12, 'triangle', 0.1, 0.06); },
    star(i) { tone(880 + i * 220, 0.18, 'triangle', 0.13); },
    build() { [392, 523, 659, 784].forEach((f, i) => tone(f, 0.2, 'triangle', 0.12, i * 0.07)); },
  };

  /* calm music: soft notes from a pentatonic scale over a slow drone, made on the fly */
  const music = (function () {
    const SCALE = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21];
    const CHORDS = [[0, 4, 7], [-3, 0, 4], [5, 9, 12], [7, 11, 14]];
    let timer = 0, beat = 0, bus = null;
    function out(a) { if (!bus) { bus = a.createGain(); bus.gain.value = 0.5; bus.connect(a.destination); } return bus; }
    function note(a, f, d, vol, when, type) {
      const t = a.currentTime + when, o = a.createOscillator(), g = a.createGain();
      o.type = type || 'sine'; o.frequency.value = f;
      g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol, t + Math.min(0.4, d / 3)); g.gain.exponentialRampToValueAtTime(0.0001, t + d);
      o.connect(g); g.connect(out(a)); o.start(t); o.stop(t + d + 0.05);
    }
    const hz = (semi) => 261.63 * Math.pow(2, semi / 12);
    function tick() {
      const a = AC; if (!a || a.state !== 'running' || !S.set.music || document.hidden) return;
      const ch = CHORDS[Math.floor(beat / 8) % CHORDS.length];
      if (beat % 8 === 0) ch.forEach((n) => note(a, hz(n - 12), 5.2, 0.018, 0, 'triangle'));
      if (Math.random() < 0.62) note(a, hz(SCALE[Math.floor(Math.random() * SCALE.length)]), 1.6, 0.03, Math.random() * 0.08);
      if (beat % 4 === 2 && Math.random() < 0.4) note(a, hz(SCALE[Math.floor(Math.random() * 5)] + 12), 1.2, 0.015, 0.25);
      beat++;
    }
    return {
      start() { if (timer || !S.set.music) return; if (!ac()) return; timer = setInterval(tick, 650); },
      stop() { clearInterval(timer); timer = 0; },
      sync() { if (S.set.music) this.start(); else this.stop(); },
    };
  })();
  function buzz(ms) { if (S.set.vib && native && native.vibrate) try { native.vibrate(ms); } catch (_) { /* no vibrator */ } }

  /* ---------------- ads ---------------- */
  const waiting = {};
  window.onRewardResult = function (tag, ok, reason) {
    const cb = waiting[tag]; delete waiting[tag]; $('#adwait').classList.add('hide');
    if (!ok && reason === 'not_ready') toast('The video is not ready yet. Try again in a moment.');
    if (cb) cb(!!ok);
  };
  function reward(tag, cb) {
    if (S.noAds) { cb(true); return; }
    if (native && native.showRewarded) { waiting[tag] = cb; $('#adwait').classList.remove('hide'); native.showRewarded(tag); return; }
    // browser preview: a short stand-in for the video
    const w = $('#fakead'); let n = 3; w.querySelector('b').textContent = n; w.classList.remove('hide');
    const iv = setInterval(() => { n--; w.querySelector('b').textContent = n; if (n <= 0) { clearInterval(iv); w.classList.add('hide'); cb(true); } }, 700);
  }

  /* ---------------- toast & modal ---------------- */
  let toastT = 0;
  function toast(msg) { const t = $('#toast'); t.textContent = window.TX ? window.TX(msg) : msg; t.classList.add('show'); clearTimeout(toastT); toastT = setTimeout(() => t.classList.remove('show'), 2200); }
  function modal(html, onReady) {
    const m = $('#modal'); m.innerHTML = '<div class="card pop">' + html + '</div>'; m.classList.remove('hide'); if (window.TDom) window.TDom(m);
    if (onReady) onReady(m.firstChild);
  }
  function closeModal() { $('#modal').classList.add('hide'); $('#modal').innerHTML = ''; }
  function coinsUI() { document.querySelectorAll('.coins b').forEach((e) => { e.textContent = S.coins; }); }
  function addCoins(n) { S.coins += n; save(); coinsUI(); sfx.coin(); }
  function spend(n) { if (S.coins < n) { toast('Not enough coins.'); sfx.no(); return false; } S.coins -= n; save(); coinsUI(); return true; }

  /* ---------------- game ---------------- */
  const canvas = $('#board');
  let E = null, playing = false, paused = false, endTimer = 0, ended = false, saveT = 0;
  const view = window.TintView(canvas, {
    onTap, onDrop, onLand(kind) { if (kind === 'ice') sfx.crack(); else if (kind === 'crate') sfx.unlock(); else sfx.plop(); },
    onAddDock() { askDock(); },
    onAnyTouch() { ac(); music.start(); hideTip(); },
    onAim(kind, i) { firePower(kind, i); },
    onAimCancel() { view.setAim(null); toast(T('Power boat put away.')); refreshButtons(); },
  });
  view.setSymbols(S.set.symbols);

  function modeOf(id) {
    if (typeof id !== 'string') return 'level';
    return { T: 'trophy', W: 'weekly', E: 'event', C: 'calm', R: 'rush', P: 'photo' }[id[0]] || 'daily';
  }
  function themeFor(id) {
    const m = modeOf(id);
    if (m === 'event') return id.split('-')[1] === 'winter' ? 'winter' : 'night';
    if (m === 'calm') return 'tropic';
    if (m === 'rush') return 'desert';
    if (m !== 'level') return 'sunny';
    return ['sunny', 'winter', 'desert', 'night', 'tropic'][Math.floor((id - 1) / 20) % 5];
  }
  function levelLabel(id) {
    const m = modeOf(id);
    if (m === 'event') { const p = id.split('-'), inf = TH.EVENT_INFO[p[1]]; return (inf ? T(inf.name) : '') + ' · ' + p[3]; }
    if (m === 'calm') return T('Calm') + ' · ' + id.slice(2);
    if (m === 'rush') return T('Rush') + ' · ' + id.slice(2);
    if (m === 'photo') return T('Your photo');
    if (typeof id === 'string' && id[0] === 'T') return 'Weekly trophy · week ' + id.slice(7);
    if (typeof id === 'string' && id[0] === 'W') return 'Weekly · part ' + id.split('-')[3];
    if (typeof id === 'string') return 'Daily · ' + prettyDate(id);
    return 'Level ' + id + (TH.isBoss(id) ? ' · Boss' : '');
  }
  function start(id) {
    const saved = S.cur && S.cur.id === id ? S.cur : null;
    E = window.Engine.create(id, saved);
    ended = false; endTimer = 0;
    show('game'); $('#lvl').textContent = window.TX ? window.TX(levelLabel(id)) : levelLabel(id); $('#lvl').classList.toggle('boss', TH.isBoss(id));
    view.setAim(null); view.setTheme(themeFor(id)); view.setSkin(S.skin);
    requestAnimationFrame(() => { view.setEngine(E); refreshButtons(); tutorial(); });
    playing = true; S.cur = E.save(); save();
    if (!saved) emit('start', { id, mode: modeOf(id) });
  }
  function persist() { if (E && E.s.status === 'play') { S.cur = E.save(); save(); } }
  function refreshButtons() {
    if (!E) return;
    $('#undoN').textContent = E.s.undos > 0 ? E.s.undos : '+3';
    $('#bUndo').classList.toggle('ad', E.s.undos <= 0);
    const pw = powCount('bomb') + powCount('row');
    $('#powN').textContent = pw > 0 ? pw : '+'; $('#bPow').classList.toggle('ad', pw <= 0); $('#bPow').classList.toggle('on', !!view.aiming());
  }

  /* ---------------- power boats: a bomb paints a 3x3 square, a row boat a whole row ---------------- */
  const POWER = { bomb: { ic: '💣', name: 'Bomb boat', text: 'Paints a 3×3 square at once.', cost: 150 }, row: { ic: '↔', name: 'Row boat', text: 'Paints a whole row at once.', cost: 120 } };
  function powCount(k) { return (E && E.s.powers ? E.s.powers[k] || 0 : 0) + (S.inv[k] || 0); }
  function doPower() {
    if (!E || E.s.status !== 'play') return;
    if (view.aiming()) { view.setAim(null); refreshButtons(); return; }
    const row = (k) => { const p = POWER[k], n = powCount(k);
      return '<div class="shopitem"><span class="pic-ic">' + p.ic + '</span><div><b>' + T(p.name) + (n ? ' ×' + n : '') + '</b><small>' + T(p.text) + '</small></div>' +
        (n ? '<button class="btn green" data-use="' + k + '">' + T('Use') + '</button>' : '<button class="btn" data-buy="' + k + '">' + p.cost + ' <i class="coin"></i></button><button class="btn green small" data-ad="' + k + '">▶</button>') + '</div>'; };
    modal('<h2>' + T('Power boats') + '</h2><p>' + T('Earn them with Perfect combos (×4, ×6, ×8), from the daily wheel, or here.') + '</p>' + row('bomb') + row('row') + '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.addEventListener('click', (e) => {
        const u = e.target.closest('[data-use]'), b = e.target.closest('[data-buy]'), a = e.target.closest('[data-ad]');
        if (u) { closeModal(); aimPower(u.dataset.use); return; }
        if (b) { const k = b.dataset.buy; if (spend(POWER[k].cost)) { S.inv[k]++; save(); closeModal(); aimPower(k); } return; }
        if (a) { const k = a.dataset.ad; closeModal(); reward('power', (ok) => { if (ok) { S.inv[k]++; save(); aimPower(k); } }); return; }
        if (e.target.closest('[data-a]')) closeModal();
      });
    });
  }
  function aimPower(k) { if (!E || E.s.status !== 'play') return; view.setAim(k); sfx.tap(); toast(T('Tap the picture where the {name} should land.', { name: T(POWER[k].name) })); refreshButtons(); }
  function firePower(k, idx) {
    if (!(E.s.powers[k] > 0)) { if (!(S.inv[k] > 0)) { view.setAim(null); refreshButtons(); return; } S.inv[k]--; E.grantPower(k); save(); }
    const r = E.usePower(k, idx);
    if (r === 'empty') { toast(T('Nothing left to paint there. Pick another spot.')); if (S.inv && E.s.powers[k] > 0) { /* keep it ready */ } return; }
    if (!Array.isArray(r)) { view.setAim(null); refreshButtons(); return; }
    view.setAim(null); view.blast(r, k); sfx.mix(); sfx.build(); buzz(40);
    emit('power', { kind: k, tiles: r.length });
    if (E.s.status === 'won') { ended = 'won'; endTimer = -0.9; }
    persist(); refreshButtons();
  }

  function onTap(src) {
    if (!E || E.s.status !== 'play') return;
    const b = E.boatAt(src); if (!b) return;
    const r = E.launch(src);
    if (r === '') { view.noteLaunch(src, b.id); sfx.launch(); buzz(12); }
    else if (r.startsWith('parked')) { sfx.dock(); toast('Paint pot moved to the harbor. Drag it onto another pot to mix.'); }
    else if (r === 'pot') { view.shake(src); sfx.no(); toast('Paint pots can’t paint. Drag one onto another pot to mix.'); }
    else if (r === 'busy') { view.shake(src); sfx.no(); toast('Wait for the boat ahead to move along.'); }
    else if (r === 'full') { view.shake(src); sfx.no(); toast('The canal is full. Wait for a boat to come home.'); }
    else if (r === 'harborfull') { view.shake(src); sfx.no(); toast('The harbor is full.'); }
    persist(); refreshButtons();
  }
  function onDrop(a, b) {
    if (!E || E.s.status !== 'play') return;
    const A = E.boatAt(a), B = E.boatAt(b);
    const r = E.mix(a, b);
    if (r === '') { const nb = E.boatAt(b); sfx.mix(); buzz(25); view.burst(b, TH.COLORS[nb.c].hex, T(TH.COLORS[nb.c].name).toUpperCase() + '!'); emit('mix', { c: nb.c }); }
    else if (r === 'notpot') { sfx.no(); view.shake(b); toast('Only paint pots (MIX) can be mixed.'); }
    else if (r === 'nomix') { sfx.no(); view.shake(b); toast(T('{a} and {b} don’t make a new color.', { a: TH.COLORS[A.c].name, b: TH.COLORS[B.c].name })); }
    persist();
  }

  function doUndo() {
    if (!E) return;
    if (E.s.undos <= 0) { reward('undo', (ok) => { if (ok) { E.s.undos += 3; refreshButtons(); toast('+3 undos'); persist(); } }); return; }
    const r = E.undo();
    if (r === 'nothing') { toast('Nothing to undo yet.'); return; }
    closeModal(); ended = false; endTimer = 0; view.syncTiles(); sfx.tap(); refreshButtons(); persist();
  }
  function doHint() {
    if (!E || E.s.status !== 'play') return;
    const go = () => {
      const h = E.hint();
      if (!h) { toast('No good move right now. A rainbow boat can help.'); return; }
      if (h.kind === 'send') { view.highlight([h.a], 3.5); toast('Send the glowing boat.'); }
      else { view.highlight([h.a, h.b], 4); toast('Drag one glowing pot onto the other.'); }
    };
    modalChoice('Need a hint?', 'I’ll light up a good next move.', HINT_COST, 'hint', go);
  }
  function doRainbow() {
    if (!E || E.s.status === 'won') return;
    modalChoice('Rainbow boat', 'A magic boat that paints any color it can see, up to 10 tiles.', RAINBOW_COST, 'rainbow', () => {
      const r = E.rainbow();
      if (r === 'full') { toast('The canal is full. Try again in a second.'); return; }
      if (r === 'harborfull') { toast('Free a harbor spot first.'); return; }
      ended = false; endTimer = 0; sfx.mix(); persist();
    });
  }
  function modalChoice(title, text, cost, tag, go) {
    modal('<h2>' + title + '</h2><p>' + text + '</p><div class="row"><button class="btn green" data-a="ad">▶ Watch video</button><button class="btn" data-a="coins">' + cost + ' <i class="coin"></i></button></div><button class="link" data-a="x">Not now</button>', (c) => {
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'x') { closeModal(); if (E && E.s.status === 'lost') showLose(); return; }
        if (a.dataset.a === 'coins') { if (spend(cost)) { closeModal(); go(); } return; }
        closeModal(); reward(tag, (ok) => { if (ok) go(); else if (E && E.s.status === 'lost') showLose(); });
      });
    });
  }
  function askDock() {
    if (!E || E.s.extraDock) return;
    reward('dock', (ok) => { if (!ok) return; E.addDock(); view.setEngine(E); ended = false; endTimer = 0; closeModal(); toast('+1 harbor spot for this level'); persist(); });
  }

  /* ---------------- tips ---------------- */
  const TIPS = {
    1: 'Tap a boat. It sails around the picture and paints the grey tiles of its color that it can see.',
    2: 'A boat with paint left parks in the harbor. Tap it to send it again. If all 5 spots fill up, the level is lost.',
    3: 'MIX pots can’t paint. Drag one pot onto another to make a new color: red + yellow = orange.',
    10: 'Boss picture! It is bigger than usual and pays double coins. Take your time.',
    12: 'Icy tiles need two shots of their color: the first cracks the ice, the second paints.',
    18: 'Rocks can’t be painted, and boats can’t see past them. Paint around them.',
    25: 'Crates are locked. Send a gold KEY boat to open them, then paint the tile.',
  };
  function tutorial() {
    const id = E.s.id; if (typeof id !== 'number' || !TIPS[id] || S.tips[id]) return;
    const t = $('#tip'); t.textContent = TX(TIPS[id]); t.classList.remove('hide');
    if (id === 1 || id === 3 || id === 25) { const h = E.hint(); if (h) view.highlight(h.kind === 'mix' ? [h.a, h.b] : [h.a], 8); }
    S.tips[id] = 1; save(); setTimeout(() => t.classList.add('hide'), 9000);
  }
  function hideTip() { setTimeout(() => $('#tip').classList.add('hide'), 2500); }

  /* ---------------- end of level ---------------- */
  function winReward(id) {
    const m = modeOf(id);
    if (m === 'calm') return 40; if (m === 'photo') return 30; if (m === 'rush') return 60 + 4 * Math.min(10, +id.slice(2)); if (m === 'event') return 100;
    if (typeof id === 'string') return id[0] === 'W' ? 120 : 100;
    return Math.min(80, 20 + 2 * id) * (TH.isBoss(id) ? 2 : 1);
  }
  function starCount() { return Object.keys(S.stars).reduce((t, k) => t + S.stars[k], 0); }
  function starsLeft() { return Math.max(0, starCount() - townSpent()); }
  function revealPicture(cv, grid, N) {
    const c = cv.getContext('2d'), sz = cv.width / N, order = [];
    for (let i = 0; i < N * N; i++) order.push(i);
    order.sort((a, b) => ((a % N) + Math.floor(a / N)) - ((b % N) + Math.floor(b / N)));
    c.fillStyle = '#E2E5EC'; c.fillRect(0, 0, cv.width, cv.height);
    let k = 0; const per = Math.max(2, Math.ceil(N * N / 40));
    (function step() {
      for (let j = 0; j < per && k < order.length; j++, k++) { const i = order[k]; c.fillStyle = TH.COLORS[grid[i]].hex; c.fillRect((i % N) * sz, Math.floor(i / N) * sz, Math.ceil(sz), Math.ceil(sz)); }
      if (k < order.length) requestAnimationFrame(step);
    })();
  }
  function showWin() {
    const id = E.s.id, lv = E.lv, prize = winReward(id), st = E.stars(), weekly = typeof id === 'string' && id[0] === 'W', mode = modeOf(id);
    const entry = { id, name: lv.name, key: lv.key, N: E.N, g: lv.grid.join('') };
    if (!weekly && mode !== 'rush') { S.museum = S.museum.filter((m) => m.id !== id); S.museum.push(entry); }
    let extra = '';
    if (mode === 'rush') {
      const tm = Math.round((E.s.clock || 0) * 10) / 10, best = S.rushBest[id];
      if (!best || tm < best) { S.rushBest[id] = tm; extra = '<p class="trophy">⏱ ' + T('New best time: {t}s', { t: tm }) + '</p>'; } else extra = '<p class="muted">⏱ ' + tm + 's · ' + T('best') + ' ' + best + 's</p>';
      S.modes.rush = Math.max(S.modes.rush, +id.slice(2) + 1);
    }
    if (mode === 'calm') S.modes.calm = Math.max(S.modes.calm, +id.slice(2) + 1);
    if (mode === 'event') { const p = id.split('-'), k = p[1] + '-' + p[2]; S.ev[k] = Math.max(S.ev[k] || 0, +p[3]); }
    const before = S.stars[id] || 0; S.stars[id] = Math.max(before, st);
    let bonus = '';
    if (weekly) {
      const wk = id.slice(2, 9); S.weekly[wk] = S.weekly[wk] || {}; S.weekly[wk][id.split('-')[3]] = 1;
      if ([1, 2, 3, 4].every((q) => S.weekly[wk][q]) && !S.weekly[wk].done) {
        S.weekly[wk].done = 1; const big = TH.weeklyPicture(wk);
        S.museum = S.museum.filter((m) => m.id !== 'T-' + wk); S.museum.push({ id: 'T-' + wk, name: big.name, N: 24, g: big.grid.join(''), trophy: 1 });
        bonus = '<p class="trophy">🏆 Weekly picture finished! +400 <i class="coin"></i></p>'; S.coins += 400;
      }
    } else if (mode === 'daily') S.daily[id] = 1; else if (mode === 'level') S.level = Math.max(S.level, id + 1);
    S.cur = null; save(); sfx.win(); buzz(40);
    emit('win', { id, mode, stars: st, combo: E.s.bestCombo, perfect: E.s.perfect, time: E.s.clock || 0, N: E.N });
    bonus += extra + (window.App && App.winExtra ? App.winExtra(id, mode) : '');
    const combo = E.s.bestCombo >= 3 ? '<p class="muted">Best combo ×' + E.s.bestCombo + ' · ' + E.s.perfect + ' perfect boats</p>' : '';
    const why = st < 3 ? '<p class="muted small">' + (E.s.used.undo ? 'Undo used. ' : '') + (E.s.used.rain + E.s.used.dock ? 'Helper used. ' : '') + 'Replay later for 3 stars.</p>' : '';
    const title = weekly ? lv.name + ' done!' : lv.name + ' restored!';
    modal('<div class="stars"><i>★</i><i>★</i><i>★</i></div><h2>' + title + '</h2>' + (TH.isBoss(id) ? '<p class="bosswin">BOSS BEATEN · double coins</p>' : '') +
      '<canvas class="pic" width="240" height="240"></canvas>' + combo + why + bonus + '<p class="prize">+' + prize + ' <i class="coin"></i></p>' +
      '<div class="row"><button class="btn green" data-a="2x">▶ ' + T('Get') + ' ' + prize * 2 + '</button><button class="btn" data-a="ok">' + T('Collect') + '</button></div>' +
      (mode !== 'rush' ? '<button class="link" data-a="share">📤 ' + T('Share the picture') + '</button>' : ''), (c) => {
      revealPicture(c.querySelector('canvas'), lv.grid, E.N);
      c.querySelectorAll('.stars i').forEach((el, i) => { if (i < st) setTimeout(() => { el.classList.add('on'); sfx.star(i); buzz(15); }, 350 + i * 320); });
      if (bonus) coinsUI();
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'share') { if (window.App && App.share) App.share(lv.grid, E.N, T(lv.name)); return; }
        const next = () => {
          closeModal();
          if (weekly) { home(); weeklyScreen(); }
          else if (mode === 'calm') start('C-' + (+id.slice(2) + 1));
          else if (mode === 'rush') { home(); App.open && App.open('modes'); }
          else if (mode === 'event') { home(); App.open && App.open('event'); }
          else if (typeof id === 'string') home(); else start(id + 1);
        };
        if (a.dataset.a === 'ok') { addCoins(prize); next(); }
        else reward('double', (ok) => { addCoins(ok ? prize * 2 : prize); next(); });
      });
    });
  }
  function showLose() {
    emit('lose', { id: E.s.id, mode: modeOf(E.s.id), why: E.s.lost });
    if (E.s.lost === 'time') {
      sfx.lose();
      modal('<h2>' + T('Time’s up!') + '</h2><p>' + T('{p}% painted.', { p: Math.round(E.progress() * 100) }) + '</p><div class="col"><button class="btn green" data-a="time">▶ ' + T('+30 seconds') + '</button><button class="btn" data-a="coins">' + T('+30 seconds') + ' · 80 <i class="coin"></i></button><button class="link" data-a="retry">' + T('Start the level again') + '</button></div>', (c) => {
        c.addEventListener('click', (e) => {
          const a = e.target.closest('[data-a]'); if (!a) return;
          const more = () => { E.addTime(30); closeModal(); ended = false; endTimer = 0; persist(); };
          if (a.dataset.a === 'time') { closeModal(); reward('time', (ok) => { if (ok) more(); else showLose(); }); }
          else if (a.dataset.a === 'coins') { if (spend(80)) more(); }
          else { closeModal(); S.cur = null; save(); start(E.s.id); }
        });
      });
      return;
    }
    const why = E.s.lost === 'harbor' ? 'The harbor is full!' : 'No useful moves left.';
    const canUndo = E.s.snaps.length > 0;
    const dockBtn = E.s.lost === 'harbor' && !E.s.extraDock ? '<button class="btn green" data-a="dock">▶ +1 harbor spot</button>' : '';
    sfx.lose();
    modal('<h2>' + why + '</h2><p>' + Math.round(E.progress() * 100) + '% painted. You can still save it.</p>' +
      '<div class="col">' + (canUndo ? '<button class="btn" data-a="undo">↶ Undo' + (E.s.undos > 0 ? ' (' + E.s.undos + ' left)' : ' · ▶ +3') + '</button>' : '') +
      '<button class="btn rainbow" data-a="rainbow">✦ Rainbow boat</button>' + dockBtn +
      '<button class="link" data-a="retry">Start the level again</button></div>', (c) => {
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'undo') doUndo();
        else if (a.dataset.a === 'rainbow') { closeModal(); doRainbow(); }
        else if (a.dataset.a === 'dock') askDock();
        else { closeModal(); S.cur = null; save(); start(E.s.id); }
      });
    });
  }

  /* ---------------- loop ---------------- */
  let last = performance.now();
  function frame(now) {
    const dt = Math.min(0.05, (now - last) / 1000); last = now;
    if (playing && E && !paused) {
      const ev = E.step(dt);
      if (ev.length) {
        view.onEvents(ev);
        for (const e of ev) {
          if (e.t === 'dock') sfx.dock();
          else if (e.t === 'empty') {
            if (e.c === '*' || e.spare) sfx.empty();
            else { sfx.perfect(e.combo); buzz(e.combo >= 3 ? 22 : 12); view.float(e.combo >= 2 ? T('Perfect') + ' ×' + e.combo : T('Perfect') + '!', e.combo >= 3 ? '#E0457B' : '#F5862A', 26 + Math.min(14, e.combo * 2)); emit('perfect', { combo: e.combo }); }
          }
          else if (e.t === 'power') { sfx.star(2); buzz(30); view.float((e.kind === 'bomb' ? '💣 ' : '↔ ') + T(POWER[e.kind].name) + '!', '#8E5BD6', 26); refreshButtons(); }
          if (e.t === 'won') { view.celebrate(); ended = 'won'; endTimer = -0.9; }
          if (e.t === 'lost') { ended = 'lost'; endTimer = 0; }
        }
        if (ev.some((e) => e.t !== 'shot')) persist();
      }
      if (ended && E.s.status !== 'play' && view.flyCount() === 0) {
        endTimer += dt;
        if (endTimer > 0.6 && $('#modal').classList.contains('hide')) { const w = ended; ended = 'shown'; w === 'won' ? showWin() : showLose(); }
      }
      saveT += dt; if (saveT > 2) { saveT = 0; persist(); }
      view.draw(dt);
    }
    requestAnimationFrame(frame);
  }
  requestAnimationFrame(frame);
  window.addEventListener('resize', () => view.resize());
  window.onAppPause = () => { paused = true; persist(); music.stop(); };
  window.onAppResume = () => { paused = false; last = performance.now(); music.sync(); };
  document.addEventListener('visibilitychange', () => (document.hidden ? window.onAppPause() : window.onAppResume()));

  /* ---------------- screens ---------------- */
  function show(name) { document.querySelectorAll('.screen').forEach((s) => s.classList.toggle('hide', s.id !== name)); }
  function home() {
    playing = false; persist(); show('home'); coinsUI();
    $('#playN').textContent = 'Level ' + S.level + (TH.isBoss(S.level) ? ' · Boss' : '');
    $('#resume').classList.toggle('hide', !(S.cur && S.cur.id === S.level));
    const d = dailyId(), done = !!S.daily[d];
    $('#dailyDate').textContent = prettyDate(d);
    $('#bDaily').textContent = done ? '✓ Done' : 'Play';
    $('#bDaily').classList.toggle('done', done);
    $('#museumN').textContent = S.museum.length;
    $('#starN').textContent = starsLeft();
    const wn = weekNow(), wg = S.weekly[wn.week] || {}, wDone = [1, 2, 3, 4].filter((q) => wg[q]).length, wOpen = TH.WEEK_OPENS.filter((od, i) => wn.day >= od && !wg[i + 1]).length;
    $('#weekN').textContent = wDone + '/4 parts'; $('#weekDot').classList.toggle('hide', !wOpen);
    $('#townDot').classList.toggle('hide', !TOWN.some((d, b) => (S.town[d.k] || 0) < 3 && starsLeft() >= townCost(b, (S.town[d.k] || 0) + 1)));
    $('#giftDot').classList.toggle('hide', S.gift.last === today());
    emit('home');
    const pv = $('#dailyPic'), dl = window.TH.build(d); window.drawPicture(pv, dl.grid, dl.spec.N, done ? null : dl.grid.map((_, i) => (i % dl.spec.N) + Math.floor(i / dl.spec.N) < dl.spec.N * 0.7));
  }

  /* ---------------- town: stars rebuild a little harbor town ---------------- */
  const TOWN = [
    { k: 'light', name: 'Lighthouse', x: 0.07, w: 0.08, h: 0.62, roof: 'cap', col: '#E9504B' },
    { k: 'boat', name: 'Boathouse', x: 0.17, w: 0.14, h: 0.30, roof: 'tri', col: '#3D8BE0' },
    { k: 'bake', name: 'Bakery', x: 0.32, w: 0.11, h: 0.36, roof: 'tri', col: '#F5862A' },
    { k: 'paint', name: 'Paint shop', x: 0.44, w: 0.10, h: 0.42, roof: 'flat', col: '#9B5BD4' },
    { k: 'clock', name: 'Clock tower', x: 0.55, w: 0.07, h: 0.70, roof: 'tri', col: '#C49A62' },
    { k: 'cafe', name: 'Café', x: 0.63, w: 0.11, h: 0.32, roof: 'awn', col: '#46B866' },
    { k: 'mill', name: 'Windmill', x: 0.75, w: 0.08, h: 0.50, roof: 'mill', col: '#F2EDE4' },
    { k: 'fish', name: 'Fish market', x: 0.84, w: 0.12, h: 0.28, roof: 'awn', col: '#2FB7B0' },
    { k: 'garden', name: 'Garden', x: 0.20, w: 0.20, h: 0.10, roof: 'garden', col: '#46B866', row: 1 },
    { k: 'hall', name: 'Museum hall', x: 0.55, w: 0.26, h: 0.22, roof: 'dome', col: '#F5C02E', row: 1 },
  ];
  const townCost = (b, k) => 4 + b * 2 + k * 2; // stars for stage k (1-3) of building b
  function townSpent() { let t = 0; TOWN.forEach((d, b) => { for (let k = 1; k <= (S.town[d.k] || 0); k++) t += townCost(b, k); }); return t; }
  function drawTown(cv, glow) {
    const c = cv.getContext('2d'), W = cv.width, H = cv.height, sea = H * 0.80;
    const sky = c.createLinearGradient(0, 0, 0, sea); sky.addColorStop(0, '#BFE3FA'); sky.addColorStop(1, '#FFF1DC');
    c.fillStyle = sky; c.fillRect(0, 0, W, H);
    c.fillStyle = '#FFD84D'; c.beginPath(); c.arc(W * 0.86, H * 0.16, H * 0.07, 0, 7); c.fill();
    c.fillStyle = '#9FD39A'; c.beginPath(); c.moveTo(0, sea); c.quadraticCurveTo(W * 0.3, sea - H * 0.22, W * 0.6, sea - H * 0.08); c.quadraticCurveTo(W * 0.85, sea - H * 0.2, W, sea - H * 0.1); c.lineTo(W, sea); c.fill();
    c.fillStyle = '#E8D3AE'; c.fillRect(0, sea - H * 0.04, W, H * 0.05);
    c.fillStyle = '#4FA9E8'; c.fillRect(0, sea, W, H - sea);
    c.fillStyle = 'rgba(255,255,255,.55)'; for (let i = 0; i < 9; i++) c.fillRect((i * 0.11 + 0.03) * W, sea + H * (0.05 + (i % 3) * 0.045), W * 0.05, 2);
    TOWN.forEach((d, b) => {
      const st = S.town[d.k] || 0, base = d.row ? sea - H * 0.06 : sea - H * 0.04;
      const bw = d.w * W, bh = d.h * H * (st ? 0.55 + st * 0.15 : 1), x = d.x * W, y = base - bh;
      if (d.row) { /* front row sits lower and in front */ }
      if (!st) {
        c.setLineDash([4, 4]); c.strokeStyle = 'rgba(90,70,50,.45)'; c.lineWidth = 1.5; c.strokeRect(x, base - H * 0.08, bw, H * 0.08); c.setLineDash([]);
        c.fillStyle = 'rgba(90,70,50,.55)'; c.font = 'bold ' + Math.round(H * 0.06) + 'px system-ui'; c.textAlign = 'center'; c.fillText('?', x + bw / 2, base - H * 0.02);
        return;
      }
      const col = st === 1 ? '#C9C2B6' : d.col, dark = 'rgba(0,0,0,.18)';
      if (d.roof === 'garden') {
        c.fillStyle = '#7CC36F'; c.fillRect(x, base - H * 0.03, bw, H * 0.03);
        const n = 2 + st * 2; for (let i = 0; i < n; i++) { const fx = x + (i + 0.5) * bw / n; c.fillStyle = '#3E8E4A'; c.fillRect(fx - 1, base - H * 0.07, 2, H * 0.04); c.fillStyle = ['#E9504B', '#FFD84D', '#F07FB3', '#FFFFFF'][i % 4]; c.beginPath(); c.arc(fx, base - H * 0.075, H * 0.018 + (st === 3 ? 1 : 0), 0, 7); c.fill(); }
        if (st === 3) { c.fillStyle = '#C49A62'; c.fillRect(x + bw * 0.42, base - H * 0.12, bw * 0.16, H * 0.02); }
        return;
      }
      c.fillStyle = col; c.fillRect(x, y, bw, bh);
      c.fillStyle = dark; c.fillRect(x + bw * 0.8, y, bw * 0.2, bh);
      // roof
      const rc = st === 1 ? '#A39B8E' : (d.k === 'mill' ? '#C96314' : '#8E3B2E');
      c.fillStyle = rc; c.beginPath();
      if (d.roof === 'tri') { c.moveTo(x - bw * 0.1, y); c.lineTo(x + bw / 2, y - bw * 0.55); c.lineTo(x + bw * 1.1, y); }
      else if (d.roof === 'cap') { c.moveTo(x - bw * 0.15, y); c.lineTo(x + bw / 2, y - bw * 0.9); c.lineTo(x + bw * 1.15, y); }
      else if (d.roof === 'dome') { c.arc(x + bw / 2, y, bw * 0.28, Math.PI, 0); }
      else if (d.roof === 'flat') { c.rect(x - 2, y - 4, bw + 4, 5); }
      else if (d.roof === 'awn' || d.roof === 'mill') { c.rect(x - 3, y - 3, bw + 6, 6); }
      c.fill();
      if (d.roof === 'awn' && st >= 2) { for (let i = 0; i < 6; i++) { c.fillStyle = i % 2 ? '#fff' : '#E9504B'; c.fillRect(x - 3 + i * (bw + 6) / 6, y + 3, (bw + 6) / 6, 6); } }
      if (d.k === 'light' && st >= 2) { c.fillStyle = '#fff'; for (let i = 1; i < 3; i++) c.fillRect(x, y + bh * i / 3, bw, bh * 0.08); if (st === 3) { c.fillStyle = 'rgba(255,230,120,.55)'; c.beginPath(); c.moveTo(x + bw / 2, y - bw * 0.5); c.lineTo(x - bw * 3, y - bw * 1.6); c.lineTo(x - bw * 3, y - bw * 0.2); c.fill(); } }
      if (d.k === 'mill') { c.strokeStyle = st === 1 ? '#8C857A' : '#6B4B2E'; c.lineWidth = 3; const cx = x + bw / 2, cy = y + 4, r = bw * 1.1, a0 = (Date.now() / 1400) % 6.28; for (let i = 0; i < 4; i++) { c.beginPath(); c.moveTo(cx, cy); c.lineTo(cx + Math.cos(a0 + i * 1.571) * r, cy + Math.sin(a0 + i * 1.571) * r); c.stroke(); } }
      if (d.k === 'clock' && st >= 2) { c.fillStyle = '#fff'; c.beginPath(); c.arc(x + bw / 2, y + bw * 0.6, bw * 0.3, 0, 7); c.fill(); c.strokeStyle = '#2C3145'; c.lineWidth = 1.5; c.beginPath(); c.moveTo(x + bw / 2, y + bw * 0.6); c.lineTo(x + bw / 2, y + bw * 0.4); c.moveTo(x + bw / 2, y + bw * 0.6); c.lineTo(x + bw * 0.65, y + bw * 0.6); c.stroke(); }
      // windows and door
      const win = st === 3 ? '#FFE38A' : '#DCEAF5';
      if (d.k !== 'light' && d.k !== 'clock') {
        const cols = Math.max(1, Math.round(bw / 16)), rows = Math.max(1, Math.round(bh / 22));
        c.fillStyle = win;
        for (let r = 0; r < rows; r++) for (let q = 0; q < cols; q++) c.fillRect(x + (q + 0.3) * bw / (cols + 0.3), y + (r + 0.25) * bh / (rows + 0.5), bw / (cols + 0.3) * 0.45, bh / (rows + 0.5) * 0.4);
        c.fillStyle = '#6B4B2E'; c.fillRect(x + bw * 0.4, base - Math.min(bh * 0.4, 14), bw * 0.2, Math.min(bh * 0.4, 14));
      }
      if (st === 3) { c.strokeStyle = '#2C3145'; c.lineWidth = 1; c.beginPath(); c.moveTo(x + bw / 2, y - (d.roof === 'tri' ? bw * 0.55 : d.roof === 'cap' ? bw * 0.9 : d.roof === 'dome' ? bw * 0.28 : 3)); c.lineTo(x + bw / 2, y - bw * 0.55 - 14); c.stroke(); c.fillStyle = '#E9504B'; c.beginPath(); c.moveTo(x + bw / 2, y - bw * 0.55 - 14); c.lineTo(x + bw / 2 + 9, y - bw * 0.55 - 11); c.lineTo(x + bw / 2, y - bw * 0.55 - 8); c.fill(); }
      if (glow === d.k) { c.strokeStyle = '#FFD84D'; c.lineWidth = 3; c.strokeRect(x - 4, y - bw * 0.6 - 4, bw + 8, bh + bw * 0.6 + 8); }
    });
    // a little boat in the harbor
    c.fillStyle = '#F5862A'; c.beginPath(); c.moveTo(W * 0.40, sea + H * 0.06); c.lineTo(W * 0.52, sea + H * 0.06); c.lineTo(W * 0.50, sea + H * 0.11); c.lineTo(W * 0.42, sea + H * 0.11); c.fill();
    c.fillStyle = '#fff'; c.beginPath(); c.moveTo(W * 0.46, sea + H * 0.06); c.lineTo(W * 0.46, sea - H * 0.04); c.lineTo(W * 0.505, sea + H * 0.05); c.fill();
  }
  function townDone() { return TOWN.every((d) => (S.town[d.k] || 0) >= 3); }
  function town(glow) {
    const left = starsLeft();
    let rows = '';
    TOWN.forEach((d, b) => {
      const st = S.town[d.k] || 0;
      const btn = st >= 3 ? '<button class="btn small done" disabled>✓ Done</button>' : '<button class="btn small' + (left >= townCost(b, st + 1) ? ' green' : '') + '" data-b="' + b + '">' + townCost(b, st + 1) + ' ★</button>';
      rows += '<div class="townrow"><div><b>' + d.name + '</b><small>' + ['Empty plot', 'Built', 'Painted', 'Finished'][st] + ' · ' + st + '/3</small></div>' + btn + '</div>';
    });
    modal('<h2>Harbor town</h2><p>Spend the stars you earn to rebuild the town.</p><canvas class="town" width="640" height="360"></canvas><p class="starbank">★ <b>' + left + '</b> stars to spend</p><div class="townlist">' + rows + '</div>' +
      (townDone() ? '<p class="trophy">🏆 The whole town is finished!</p>' : '') + '<button class="btn" data-a="x">Close</button>', (c) => {
      const cv = c.querySelector('canvas'); drawTown(cv, glow);
      const iv = setInterval(() => { if (!document.body.contains(cv)) { clearInterval(iv); return; } drawTown(cv, glow); }, 80);
      c.addEventListener('click', (e) => {
        const bt = e.target.closest('[data-b]');
        if (bt) {
          const b = +bt.dataset.b, d = TOWN[b], st = S.town[d.k] || 0, cost = townCost(b, st + 1);
          if (starsLeft() < cost) { sfx.no(); toast('You need ' + (cost - starsLeft()) + ' more stars. Finish levels with 3 stars to earn more.'); return; }
          S.town[d.k] = st + 1; S.coins += 50 * (st + 1); save(); sfx.build(); buzz(30); toast(d.name + ': ' + ['built', 'painted', 'finished'][st] + '! +' + 50 * (st + 1) + ' coins');
          closeModal(); town(d.k); coinsUI(); return;
        }
        if (e.target.closest('[data-a]')) { closeModal(); home(); }
      });
    });
  }

  /* ---------------- weekly picture: four parts that open through the week ---------------- */
  const DAYN = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
  function weekNow() { return TH.isoWeek(new Date()); }
  function weeklyScreen() {
    const { week, day } = weekNow(), big = TH.weeklyPicture(week), got = S.weekly[week] || {};
    let parts = '';
    TH.WEEK_OPENS.forEach((od, i) => {
      const q = i + 1, open = day >= od, done = !!got[q];
      parts += '<div class="wpart"><b>Part ' + q + '</b>' + (done ? '<button class="btn small done" disabled>✓ Done</button>' : open ? '<button class="btn small green" data-q="' + q + '">Play</button>' : '<button class="btn small" disabled>🔒 ' + DAYN[od] + '</button>') + '</div>';
    });
    const all = [1, 2, 3, 4].every((q) => got[q]);
    modal('<h2>Weekly picture</h2><p>' + (all ? big.name + ' is in your museum. A new picture comes on Monday.' : 'Paint all four parts this week to win the full picture, a trophy and 400 coins.') + '</p>' +
      '<canvas class="pic" width="240" height="240"></canvas><div class="wparts">' + parts + '</div><button class="link" data-a="x">Close</button>', (c) => {
      const mask = big.grid.map((_, i) => { const x = i % 24, y = Math.floor(i / 24); return !!got[1 + (x >= 12 ? 1 : 0) + (y >= 12 ? 2 : 0)]; });
      const cv = c.querySelector('canvas'); window.drawPicture(cv, big.grid, 24, mask);
      const g = cv.getContext('2d'); g.strokeStyle = '#fff'; g.lineWidth = 3; g.beginPath(); g.moveTo(120, 0); g.lineTo(120, 240); g.moveTo(0, 120); g.lineTo(240, 120); g.stroke();
      g.font = 'bold 34px system-ui'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = 'rgba(60,70,90,.35)';
      [1, 2, 3, 4].forEach((q) => { if (!got[q]) g.fillText(String(q), 60 + ((q - 1) % 2) * 120, 60 + Math.floor((q - 1) / 2) * 120); });
      c.addEventListener('click', (e) => {
        const b = e.target.closest('[data-q]'); if (b) { closeModal(); sfx.tap(); start('W-' + week + '-' + b.dataset.q); return; }
        if (e.target.closest('[data-a]')) closeModal();
      });
    });
  }
  function gift() {
    const t = today(), claimed = S.gift.last === t;
    const streak = claimed ? S.gift.streak : (S.gift.last === today(-1) ? S.gift.streak % 7 + 1 : 1);
    let cells = '';
    GIFTS.forEach((g, i) => {
      const st = i + 1 < streak || (claimed && i + 1 === streak) ? 'got' : i + 1 === streak ? 'now' : '';
      cells += '<div class="day ' + st + '"><small>Day ' + (i + 1) + '</small><b>' + (i === 6 ? '🎁' : g) + '</b>' + (i === 6 ? '<small>' + g + ' + rainbow</small>' : '<i class="coin"></i>') + '</div>';
    });
    modal('<h2>Daily gift</h2><p>Come back every day for a bigger gift.</p><div class="days">' + cells + '</div>' +
      (claimed ? '<p class="muted">Come back tomorrow for Day ' + (streak % 7 + 1) + '.</p><button class="btn" data-a="x">OK</button>' : '<button class="btn green" data-a="get">Collect ' + GIFTS[streak - 1] + '</button>'), (c) => {
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'get') { S.gift = { last: t, streak }; addCoins(GIFTS[streak - 1] + (streak === 7 ? RAINBOW_COST : 0)); toast(streak === 7 ? 'Big gift! Coins for a rainbow boat too.' : '+' + GIFTS[streak - 1] + ' coins'); }
        closeModal(); home();
      });
    });
  }
  function museum() {
    let cells = '';
    S.museum.slice().reverse().forEach((m, i) => { cells += '<figure' + (m.trophy ? ' class="trophy"' : '') + '><canvas width="120" height="120" data-i="' + (S.museum.length - 1 - i) + '"></canvas><figcaption>' + (m.trophy ? '🏆 ' : '') + m.name + '<small>' + levelLabel(m.id) + '</small></figcaption></figure>'; });
    modal('<h2>Your museum</h2><p>Every picture you restore hangs here.</p><div class="gallery">' + (cells || '<p class="muted">Finish a level to hang your first picture.</p>') + '</div><button class="btn" data-a="x">Close</button>', (c) => {
      c.querySelectorAll('canvas').forEach((cv) => { const m = S.museum[+cv.dataset.i]; window.drawPicture(cv, m.g.split(''), m.N); });
      c.querySelector('[data-a]').onclick = closeModal;
    });
  }
  const price = (sku, def) => S.prices[sku] || def;
  function shop() {
    const item = (sku, title, text, btn) => '<div class="shopitem"><div><b>' + title + '</b><small>' + text + '</small></div>' + btn + '</div>';
    modal('<h2>Shop</h2>' +
      item('no_ads_pass', 'No-Ads Pass', 'Every video reward becomes instant. One payment, yours forever.', '<button class="btn green" data-sku="no_ads_pass">' + (S.noAds ? 'Owned' : price('no_ads_pass', 'Buy')) + '</button>') +
      item('coins_small', 'Bag of coins', '1,000 coins for hints and rainbow boats.', '<button class="btn" data-sku="coins_small">' + price('coins_small', 'Buy') + '</button>') +
      item('coins_big', 'Chest of coins', '3,000 coins. The best value.', '<button class="btn" data-sku="coins_big">' + price('coins_big', 'Buy') + '</button>') +
      item('free', 'Free coins', 'Watch a short video for 40 coins.', '<button class="btn" data-a="free">▶ 40</button>') +
      item('skins', '⛵ Boat styles', T('Change how your paint boats look. Colors stay the same.'), '<button class="btn" data-a="skins">' + T('Open') + '</button>') +
      '<p class="muted">The game never shows an ad unless you ask for one.</p>' +
      (native && native.restore ? '<button class="link" data-a="restore">Restore purchases</button>' : '') + '<button class="link" data-a="x">Close</button>', (c) => {
      c.addEventListener('click', (e) => {
        const k = e.target.closest('[data-sku]');
        if (k) { const sku = k.dataset.sku; if (sku === 'no_ads_pass' && S.noAds) return; if (native && native.buy) native.buy(sku); else toast('Purchases open with the store release.'); return; }
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'free') reward('coins', (ok) => { if (ok) addCoins(40); });
        else if (a.dataset.a === 'restore') { native.restore(); toast('Checking your purchases…'); }
        else if (a.dataset.a === 'skins') { window.App.open('skins'); }
        else closeModal();
      });
    });
  }
  function settings() {
    const sw = (k, label) => '<label class="sw"><span>' + label + '</span><input type="checkbox" data-k="' + k + '"' + (S.set[k] ? ' checked' : '') + '><i></i></label>';
    modal('<h2>Settings</h2>' + sw('sound', 'Sound effects') + sw('music', 'Music') + sw('vib', 'Vibration') + sw('symbols', 'Color symbols (colorblind help)') +
      '<label class="sw"><span>' + T('Language') + '</span><select data-a="lang"><option value="">' + T('Automatic') + '</option><option value="en"' + (S.lang === 'en' ? ' selected' : '') + '>English</option><option value="ar"' + (S.lang === 'ar' ? ' selected' : '') + '>العربية</option></select></label>' +
      (native && native.privacyOptions ? '<button class="link" data-a="privacy">Privacy choices</button>' : '') + '<button class="btn" data-a="x">Done</button>' +
      '<p class="muted small" style="text-align:center;margin-top:10px">' + T('Version {v}', { v: APP_VERSION }) + '</p>', (c) => {
      c.querySelector('select').onchange = (e) => { S.lang = e.target.value; persist(); save(); location.reload(); };
      c.querySelectorAll('input').forEach((i) => { i.onchange = () => { S.set[i.dataset.k] = i.checked; save(); view.setSymbols(S.set.symbols); music.sync(); }; });
      c.addEventListener('click', (e) => { const a = e.target.closest('[data-a]'); if (!a || a.tagName === 'SELECT') return; if (a.dataset.a === 'privacy') native.privacyOptions(); else closeModal(); });
    });
  }
  // Android back button: close a window, then leave the level, then let the app close
  window.onBack = function () {
    if (!$('#modal').classList.contains('hide')) { const lost = E && E.s.status === 'lost' && playing; closeModal(); if (lost) home(); return true; }
    if (!$('#game').classList.contains('hide')) { home(); return true; }
    return false;
  };
  const PACKS = { coins_small: 1000, coins_big: 3000 };
  window.onPurchase = function (sku, ok, why) {
    if (!ok) {
      const msg = { unavailable: 'The store isn’t available right now. Try again later.', pending: 'Your payment is pending. It will arrive once Google Play confirms it.', nothing: 'No purchases to restore.', failed: 'The purchase didn’t go through.' }[why];
      if (msg) toast(msg); return;
    }
    if (sku === 'no_ads_pass') { if (!S.noAds) { S.noAds = true; save(); toast('No-Ads Pass is yours. Thank you!'); } closeModal(); return; }
    if (PACKS[sku]) { addCoins(PACKS[sku]); toast('+' + PACKS[sku].toLocaleString('en-US') + ' coins. Thank you!'); closeModal(); }
  };
  window.onPrices = function (json) { try { const p = typeof json === 'string' ? JSON.parse(json) : json; Object.assign(S.prices, p); save(); } catch (_) { /* ignore bad data */ } };

  $('#bPlay').onclick = () => { sfx.tap(); start(S.level); };
  $('#bDaily').onclick = () => { const d = dailyId(); if (S.daily[d]) { toast('Today’s picture is done. A new one comes tomorrow.'); return; } sfx.tap(); start(d); };
  $('#bMuseum').onclick = () => { sfx.tap(); museum(); };
  $('#bGift').onclick = () => { sfx.tap(); gift(); };
  $('#bShop').onclick = () => { sfx.tap(); shop(); };
  $('#bTown').onclick = () => { sfx.tap(); town(); };
  $('#bWeek').onclick = () => { sfx.tap(); weeklyScreen(); };
  $('#bSet').onclick = () => { sfx.tap(); settings(); };
  $('#bHome').onclick = () => { sfx.tap(); home(); };
  $('#bUndo').onclick = doUndo;
  $('#bHint').onclick = doHint;
  $('#bRain').onclick = doRainbow;
  $('#bPow').onclick = () => { sfx.tap(); doPower(); };
  $('#bSet2').onclick = () => { sfx.tap(); settings(); };

  // shared with extra.js (missions, wheel, albums, modes, map, skins, photos, sharing, records, analytics, language)
  window.App = { S, save, T, start, home, show, modal, closeModal, toast, addCoins, spend, sfx, buzz, reward, view, levelLabel, modeOf, coinsUI, native, today,
    on(name, f) { (listeners[name] = listeners[name] || []).push(f); }, emit, get E() { return E; }, starCount, POWER };
  // test hook for automatic screenshots: ?shot=home|game|win|museum
  const q = new URLSearchParams(location.search);
  if (q.get('shot')) window.__shot = { start, home, museum, gift, shop, settings, showWin, showLose, town, weeklyScreen, view, S, save, get E() { return E; } };
  S.photos.forEach((p) => TH.registerCustom(p.id, p.g.split(''), p.N, p.name));
  document.addEventListener('DOMContentLoaded', () => {}); // extra.js loads after this file and calls App.ready()
  App.boot = () => { home(); if (S.gift.last !== today() && !q.get('shot')) setTimeout(gift, 400); };
})();
