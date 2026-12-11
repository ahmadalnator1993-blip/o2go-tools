/* Tint Harbor — screens, saving, sounds, ads and the game loop. */
(function () {
  'use strict';
  const $ = (q) => document.querySelector(q);
  const KEY = 'tintharbor.v1';
  const GIFTS = [50, 60, 80, 100, 120, 150, 250];
  const HINT_COST = 30, RAINBOW_COST = 120;
  const native = window.Android || null;

  /* ---------------- saving ---------------- */
  const defaults = { level: 1, coins: 100, museum: [], daily: {}, gift: { last: '', streak: 0 }, set: { sound: true, vib: true, symbols: false }, noAds: false, cur: null, tips: {} };
  let S;
  try { S = Object.assign({}, defaults, JSON.parse(localStorage.getItem(KEY) || '{}')); } catch (_) { S = Object.assign({}, defaults); }
  S.set = Object.assign({}, defaults.set, S.set); S.gift = Object.assign({}, defaults.gift, S.gift);
  function save() { try { localStorage.setItem(KEY, JSON.stringify(S)); } catch (_) { /* storage full or blocked */ } }

  function today(off) { const d = new Date(Date.now() + (off || 0) * 864e5); return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0'); }
  const dailyId = () => 'D-' + today();
  function prettyDate(id) { const p = id.slice(2).split('-'); return new Date(+p[0], +p[1] - 1, +p[2]).toLocaleDateString('en-US', { month: 'short', day: 'numeric' }); }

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
  };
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
  function toast(msg) { const t = $('#toast'); t.textContent = msg; t.classList.add('show'); clearTimeout(toastT); toastT = setTimeout(() => t.classList.remove('show'), 2200); }
  function modal(html, onReady) {
    const m = $('#modal'); m.innerHTML = '<div class="card pop">' + html + '</div>'; m.classList.remove('hide');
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
    onTap, onDrop, onLand() { sfx.plop(); },
    onAddDock() { askDock(); },
    onAnyTouch() { ac(); hideTip(); },
  });
  view.setSymbols(S.set.symbols);

  function levelLabel(id) { return typeof id === 'string' ? 'Daily · ' + prettyDate(id) : 'Level ' + id; }
  function start(id) {
    const saved = S.cur && S.cur.id === id ? S.cur : null;
    E = window.Engine.create(id, saved);
    ended = false; endTimer = 0;
    show('game'); $('#lvl').textContent = levelLabel(id);
    requestAnimationFrame(() => { view.setEngine(E); refreshButtons(); tutorial(); });
    playing = true; S.cur = E.save(); save();
  }
  function persist() { if (E && E.s.status === 'play') { S.cur = E.save(); save(); } }
  function refreshButtons() {
    if (!E) return;
    $('#undoN').textContent = E.s.undos > 0 ? E.s.undos : '+3';
    $('#bUndo').classList.toggle('ad', E.s.undos <= 0);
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
    if (r === '') { const nb = E.boatAt(b); sfx.mix(); buzz(25); view.burst(b, TH.COLORS[nb.c].hex, TH.COLORS[nb.c].name.toUpperCase() + '!'); }
    else if (r === 'notpot') { sfx.no(); view.shake(b); toast('Only paint pots (MIX) can be mixed.'); }
    else if (r === 'nomix') { sfx.no(); view.shake(b); toast(TH.COLORS[A.c].name + ' and ' + TH.COLORS[B.c].name + ' don’t make a new color.'); }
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
  };
  function tutorial() {
    const id = E.s.id; if (typeof id !== 'number' || !TIPS[id] || S.tips[id]) return;
    const t = $('#tip'); t.textContent = TIPS[id]; t.classList.remove('hide');
    if (id === 1 || id === 3) { const h = E.hint(); if (h) view.highlight(h.kind === 'mix' ? [h.a, h.b] : [h.a], 8); }
    S.tips[id] = 1; save(); setTimeout(() => t.classList.add('hide'), 9000);
  }
  function hideTip() { setTimeout(() => $('#tip').classList.add('hide'), 2500); }

  /* ---------------- end of level ---------------- */
  function winReward(id) { return typeof id === 'string' ? 100 : Math.min(80, 20 + 2 * id); }
  function showWin() {
    const id = E.s.id, lv = E.lv, prize = winReward(id);
    const entry = { id, name: lv.name, N: E.N, g: lv.grid.join('') };
    S.museum = S.museum.filter((m) => m.id !== id); S.museum.push(entry);
    if (typeof id === 'string') S.daily[id] = 1; else S.level = Math.max(S.level, id + 1);
    S.cur = null; save(); sfx.win(); buzz(40);
    modal('<div class="stars">★ ★ ★</div><h2>' + lv.name + ' restored!</h2><canvas class="pic" width="240" height="240"></canvas><p class="prize">+' + prize + ' <i class="coin"></i></p><div class="row"><button class="btn green" data-a="2x">▶ Get ' + prize * 2 + '</button><button class="btn" data-a="ok">Collect</button></div>', (c) => {
      window.drawPicture(c.querySelector('canvas'), lv.grid, E.N);
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        const next = () => { closeModal(); if (typeof id === 'string') home(); else start(id + 1); };
        if (a.dataset.a === 'ok') { addCoins(prize); next(); }
        else reward('double', (ok) => { addCoins(ok ? prize * 2 : prize); next(); });
      });
    });
  }
  function showLose() {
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
          if (e.t === 'dock') sfx.dock(); else if (e.t === 'empty') sfx.empty();
          if (e.t === 'won' || e.t === 'lost') { ended = e.t; endTimer = 0; }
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
  window.onAppPause = () => { paused = true; persist(); };
  window.onAppResume = () => { paused = false; last = performance.now(); };
  document.addEventListener('visibilitychange', () => (document.hidden ? window.onAppPause() : window.onAppResume()));

  /* ---------------- screens ---------------- */
  function show(name) { document.querySelectorAll('.screen').forEach((s) => s.classList.toggle('hide', s.id !== name)); }
  function home() {
    playing = false; persist(); show('home'); coinsUI();
    $('#playN').textContent = 'Level ' + S.level;
    $('#resume').classList.toggle('hide', !(S.cur && S.cur.id === S.level));
    const d = dailyId(), done = !!S.daily[d];
    $('#dailyDate').textContent = prettyDate(d);
    $('#bDaily').textContent = done ? '✓ Done' : 'Play';
    $('#bDaily').classList.toggle('done', done);
    $('#museumN').textContent = S.museum.length;
    $('#giftDot').classList.toggle('hide', S.gift.last === today());
    const pv = $('#dailyPic'), dl = window.TH.build(d); window.drawPicture(pv, dl.grid, dl.spec.N, done ? null : dl.grid.map((_, i) => (i % dl.spec.N) + Math.floor(i / dl.spec.N) < dl.spec.N * 0.7));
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
    S.museum.slice().reverse().forEach((m, i) => { cells += '<figure><canvas width="120" height="120" data-i="' + (S.museum.length - 1 - i) + '"></canvas><figcaption>' + m.name + '<small>' + levelLabel(m.id) + '</small></figcaption></figure>'; });
    modal('<h2>Your museum</h2><p>Every picture you restore hangs here.</p><div class="gallery">' + (cells || '<p class="muted">Finish a level to hang your first picture.</p>') + '</div><button class="btn" data-a="x">Close</button>', (c) => {
      c.querySelectorAll('canvas').forEach((cv) => { const m = S.museum[+cv.dataset.i]; window.drawPicture(cv, m.g.split(''), m.N); });
      c.querySelector('[data-a]').onclick = closeModal;
    });
  }
  function shop() {
    modal('<h2>Shop</h2><div class="shopitem"><div><b>No-Ads Pass</b><small>Every video reward becomes instant. One payment, yours forever.</small></div><button class="btn green" data-a="pass">' + (S.noAds ? 'Owned' : 'Buy') + '</button></div>' +
      '<div class="shopitem"><div><b>Free coins</b><small>Watch a short video for 40 coins.</small></div><button class="btn" data-a="free">▶ 40</button></div>' +
      '<p class="muted">The game never shows an ad unless you ask for one.</p><button class="link" data-a="x">Close</button>', (c) => {
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'pass') { if (S.noAds) return; if (native && native.buy) native.buy('no_ads_pass'); else toast('Purchases open with the store release.'); }
        else if (a.dataset.a === 'free') reward('coins', (ok) => { if (ok) addCoins(40); });
        else closeModal();
      });
    });
  }
  function settings() {
    const sw = (k, label) => '<label class="sw"><span>' + label + '</span><input type="checkbox" data-k="' + k + '"' + (S.set[k] ? ' checked' : '') + '><i></i></label>';
    modal('<h2>Settings</h2>' + sw('sound', 'Sound') + sw('vib', 'Vibration') + sw('symbols', 'Color symbols (colorblind help)') +
      (native && native.privacyOptions ? '<button class="link" data-a="privacy">Privacy choices</button>' : '') + '<button class="btn" data-a="x">Done</button>', (c) => {
      c.querySelectorAll('input').forEach((i) => { i.onchange = () => { S.set[i.dataset.k] = i.checked; save(); view.setSymbols(S.set.symbols); }; });
      c.addEventListener('click', (e) => { const a = e.target.closest('[data-a]'); if (!a) return; if (a.dataset.a === 'privacy') native.privacyOptions(); else closeModal(); });
    });
  }
  // Android back button: close a window, then leave the level, then let the app close
  window.onBack = function () {
    if (!$('#modal').classList.contains('hide')) { const lost = E && E.s.status === 'lost' && playing; closeModal(); if (lost) home(); return true; }
    if (!$('#game').classList.contains('hide')) { home(); return true; }
    return false;
  };
  window.onPurchase = function (sku, ok) { if (ok && sku === 'no_ads_pass') { S.noAds = true; save(); toast('No-Ads Pass is yours. Thank you!'); closeModal(); } };

  $('#bPlay').onclick = () => { sfx.tap(); start(S.level); };
  $('#bDaily').onclick = () => { const d = dailyId(); if (S.daily[d]) { toast('Today’s picture is done. A new one comes tomorrow.'); return; } sfx.tap(); start(d); };
  $('#bMuseum').onclick = () => { sfx.tap(); museum(); };
  $('#bGift').onclick = () => { sfx.tap(); gift(); };
  $('#bShop').onclick = () => { sfx.tap(); shop(); };
  $('#bSet').onclick = () => { sfx.tap(); settings(); };
  $('#bHome').onclick = () => { sfx.tap(); home(); };
  $('#bUndo').onclick = doUndo;
  $('#bHint').onclick = doHint;
  $('#bRain').onclick = doRainbow;
  $('#bSet2').onclick = () => { sfx.tap(); settings(); };

  // test hook for automatic screenshots: ?shot=home|game|win|museum
  const q = new URLSearchParams(location.search);
  if (q.get('shot')) window.__shot = { start, home, museum, gift, shop, settings, showWin, showLose, view, get E() { return E; } };
  home();
  if (S.gift.last !== today() && !q.get('shot')) setTimeout(gift, 400);
})();
