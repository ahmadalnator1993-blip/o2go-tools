/* Tint Harbor — extra screens: missions, lucky wheel, albums, modes (calm, rush, photo), seasonal event,
   journey map, boat styles, sharing, records, analytics and language. Uses window.App from ui.js. */
(function () {
  'use strict';
  const A = window.App, S = A.S, T = A.T, $ = (q) => document.querySelector(q);
  const native = A.native;
  const esc = (x) => String(x).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
  const AR = () => window.TLang === 'ar';
  const picName = (key, name) => (AR() && key && TH.NAMES_AR[key]) || (name ? T(name) : '');
  A.picName = picName;

  /* ---------------- analytics: forwarded to Firebase by the Android app when it is set up ---------------- */
  function log(name, params) {
    try { if (native && native.logEvent) native.logEvent(name, JSON.stringify(params || {})); } catch (_) { /* analytics is optional */ }
  }
  A.log = log;
  A.on('start', (d) => log('level_start', { level: String(d.id), mode: d.mode }));
  A.on('win', (d) => log('level_win', { level: String(d.id), mode: d.mode, stars: d.stars }));
  A.on('lose', (d) => log('level_lose', { level: String(d.id), mode: d.mode, why: d.why || '' }));
  A.on('power', (d) => log('power_used', { kind: d.kind }));

  /* ---------------- records ---------------- */
  const R = S.rec;
  ['wins', 'perfect', 'mixes', 'powers', 'bestCombo', 'calm', 'rush', 'events', 'photos'].forEach((k) => { R[k] = R[k] || 0; });
  A.on('perfect', (d) => { R.perfect++; R.bestCombo = Math.max(R.bestCombo, d.combo); });
  A.on('mix', () => { R.mixes++; });
  A.on('power', () => { R.powers++; });
  A.on('win', (d) => {
    R.wins++; if (d.mode === 'calm') R.calm++; if (d.mode === 'rush') R.rush++; if (d.mode === 'event') R.events++; if (d.mode === 'photo') R.photos++;
    A.save();
    try { if (native && native.submitScore) native.submitScore('stars', A.starCount()); } catch (_) { /* no Play Games yet */ }
  });
  function records() {
    const rushes = Object.keys(S.rushBest).sort((a, b) => +a.slice(2) - +b.slice(2)).slice(-5).map((k) => '<span class="pill">' + T('Rush') + ' ' + k.slice(2) + ' · ' + S.rushBest[k] + 's</span>').join('') || '<span class="muted">' + T('No rush times yet.') + '</span>';
    const row = (ic, label, v) => '<div class="recrow"><span>' + ic + '</span><b>' + T(label) + '</b><em>' + v + '</em></div>';
    const trophies = S.museum.filter((m) => m.trophy).length, albums = Object.keys(S.albums).length;
    A.modal('<h2>🏅 ' + T('Your records') + '</h2>' +
      row('⭐', 'Stars', A.starCount()) + row('🧭', 'Highest level', S.level - 1) + row('🔥', 'Best combo', '×' + R.bestCombo) +
      row('⛵', 'Perfect boats', R.perfect) + row('🎨', 'Colors mixed', R.mixes) + row('💣', 'Power boats used', R.powers) +
      row('🖼', 'Pictures', S.museum.length) + row('🏆', 'Weekly trophies', trophies) + row('📚', 'Albums finished', albums) +
      '<p class="sub">⏱ ' + T('Best rush times') + '</p><div class="pills">' + rushes + '</div>' +
      '<button class="btn green" data-a="pgs">🎮 ' + T('Google Play leaderboard') + '</button><button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'pgs') {
          if (native && native.showLeaderboard) { native.showLeaderboard(); log('leaderboard_open'); }
          else A.toast(T('The online leaderboard opens once the game is on Google Play.'));
          return;
        }
        A.closeModal();
      });
    });
  }

  /* ---------------- daily missions ---------------- */
  const MPOOL = [
    { k: 'perfect', ns: [8, 12, 18], text: 'Send {n} perfect boats', ic: '⛵' },
    { k: 'win', ns: [2, 3, 4], text: 'Finish {n} pictures', ic: '🖼' },
    { k: 'mix', ns: [3, 5, 8], text: 'Mix {n} new colors', ic: '🎨' },
    { k: 'stars3', ns: [1, 2], text: 'Get 3 stars {n} times', ic: '⭐' },
    { k: 'combo', ns: [4, 6, 8], text: 'Reach a combo of ×{n}', ic: '🔥' },
    { k: 'power', ns: [1, 2], text: 'Use {n} power boats', ic: '💣' },
    { k: 'daily', ns: [1], text: 'Paint today’s picture', ic: '📅' },
    { k: 'rush', ns: [1], text: 'Beat a rush level', ic: '⏱' },
    { k: 'calm', ns: [1], text: 'Finish a calm level', ic: '🌴' },
  ];
  const MREWARD = [60, 80, 100];
  function missionsToday() {
    const d = A.today();
    if (S.missions.day !== d) {
      const r = TH.rng(TH.hashStr('missions-' + d)), pool = MPOOL.slice(), list = [];
      while (list.length < 3) { const m = pool.splice(Math.floor(r() * pool.length), 1)[0]; list.push({ k: m.k, n: m.ns[Math.floor(r() * m.ns.length)], got: 0, done: 0 }); }
      S.missions = { day: d, list, bonus: 0 }; A.save();
    }
    return S.missions;
  }
  function bump(k, by, setTo) {
    const M = missionsToday(); let changed = false;
    for (const m of M.list) {
      if (m.k !== k || m.got >= m.n) continue;
      m.got = setTo != null ? Math.min(m.n, Math.max(m.got, setTo)) : Math.min(m.n, m.got + by); changed = true;
      if (m.got >= m.n) A.toast('🎯 ' + T('Mission done!') + ' ' + T(MPOOL.find((x) => x.k === k).text, { n: m.n }));
    }
    if (changed) { A.save(); homeBits(); }
  }
  A.on('perfect', (d) => { bump('perfect', 1); bump('combo', 0, d.combo); });
  A.on('mix', () => bump('mix', 1));
  A.on('power', () => bump('power', 1));
  A.on('win', (d) => { bump('win', 1); if (d.stars >= 3) bump('stars3', 1); if (d.mode === 'daily') bump('daily', 1); if (d.mode === 'rush') bump('rush', 1); if (d.mode === 'calm') bump('calm', 1); });
  function missions() {
    const M = missionsToday();
    let rows = '';
    M.list.forEach((m, i) => {
      const def = MPOOL.find((x) => x.k === m.k), full = m.got >= m.n;
      rows += '<div class="mis' + (m.done ? ' got' : '') + '"><span class="pic-ic">' + def.ic + '</span><div><b>' + T(def.text, { n: m.n }) + '</b><div class="bar"><i style="width:' + Math.round(100 * m.got / m.n) + '%"></i></div><small>' + m.got + ' / ' + m.n + '</small></div>' +
        (m.done ? '<span class="ok">✓</span>' : full ? '<button class="btn green small" data-i="' + i + '">+' + MREWARD[i] + '</button>' : '<span class="muted small">+' + MREWARD[i] + '</span>') + '</div>';
    });
    const all = M.list.every((m) => m.done);
    A.modal('<h2>🎯 ' + T('Daily missions') + '</h2><p>' + T('Three new missions every day. Finish all three for a bomb boat.') + '</p>' + rows +
      (all && !M.bonus ? '<button class="btn rainbow" data-a="bonus">💣 ' + T('Collect the bomb boat') + '</button>' : all ? '<p class="trophy">' + T('All done for today. New missions tomorrow.') + '</p>' : '') +
      '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.addEventListener('click', (e) => {
        const b = e.target.closest('[data-i]');
        if (b) { const i = +b.dataset.i; M.list[i].done = 1; A.save(); A.addCoins(MREWARD[i]); log('mission_claim', { k: M.list[i].k }); missions(); homeBits(); return; }
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'bonus') { M.bonus = 1; S.inv.bomb++; A.save(); A.sfx.build(); A.toast('💣 ' + T('Bomb boat added. Use it from Power in any level.')); missions(); homeBits(); return; }
        A.closeModal();
      });
    });
  }

  /* ---------------- lucky wheel: one free spin a day, one more for a video ---------------- */
  const WHEEL = [
    { t: 'coins', n: 40, label: '40', col: '#F5C02E' }, { t: 'bomb', n: 1, label: '💣', col: '#E8484A' },
    { t: 'coins', n: 80, label: '80', col: '#46B866' }, { t: 'row', n: 1, label: '↔', col: '#4A90E2' },
    { t: 'coins', n: 150, label: '150', col: '#F5862A' }, { t: 'coins', n: 60, label: '60', col: '#8E5BD6' },
    { t: 'bomb', n: 2, label: '💣×2', col: '#E0457B' }, { t: 'coins', n: 300, label: '300', col: '#2FB7B0' },
  ];
  const WEIGHTS = [20, 10, 18, 12, 12, 18, 4, 6];
  function wheelState() { const d = A.today(); if (S.wheel.day !== d) { S.wheel = { day: d, free: 0, ad: 0 }; A.save(); } return S.wheel; }
  function drawWheel(cv, ang) {
    const g = cv.getContext('2d'), W = cv.width, r = W / 2 - 8, n = WHEEL.length;
    g.clearRect(0, 0, W, W); g.save(); g.translate(W / 2, W / 2); g.rotate(ang);
    for (let i = 0; i < n; i++) {
      const a0 = (i / n) * Math.PI * 2 - Math.PI / 2 - Math.PI / n, a1 = a0 + (Math.PI * 2) / n;
      g.fillStyle = WHEEL[i].col; g.beginPath(); g.moveTo(0, 0); g.arc(0, 0, r, a0, a1); g.closePath(); g.fill();
      g.strokeStyle = '#fff'; g.lineWidth = 3; g.stroke();
      g.save(); g.rotate((a0 + a1) / 2 + Math.PI / 2); g.fillStyle = '#fff'; g.font = '900 ' + Math.round(W / 13) + 'px system-ui'; g.textAlign = 'center'; g.textBaseline = 'middle';
      g.fillText(WHEEL[i].label, 0, -r * 0.68); if (WHEEL[i].t === 'coins') { g.font = '700 ' + Math.round(W / 24) + 'px system-ui'; g.fillText('🪙', 0, -r * 0.48); } g.restore();
    }
    g.restore();
    g.fillStyle = '#fff'; g.beginPath(); g.arc(W / 2, W / 2, W * 0.09, 0, Math.PI * 2); g.fill(); g.strokeStyle = '#C49A62'; g.lineWidth = 5; g.stroke();
    g.fillStyle = '#2C3145'; g.beginPath(); g.moveTo(W / 2 - 14, 2); g.lineTo(W / 2 + 14, 2); g.lineTo(W / 2, 34); g.closePath(); g.fill();
    g.strokeStyle = '#C49A62'; g.lineWidth = 8; g.beginPath(); g.arc(W / 2, W / 2, r + 3, 0, Math.PI * 2); g.stroke();
  }
  function pickPrize() { const tot = WEIGHTS.reduce((a, b) => a + b, 0); let x = Math.random() * tot; for (let i = 0; i < WEIGHTS.length; i++) { x -= WEIGHTS[i]; if (x < 0) return i; } return 0; }
  function wheel() {
    const st = wheelState(), canFree = !st.free, canAd = st.free && !st.ad;
    A.modal('<h2>🎡 ' + T('Lucky wheel') + '</h2><p>' + T('One free spin every day, and one more for a short video.') + '</p><canvas class="wheel" width="300" height="300"></canvas>' +
      '<div class="col">' + (canFree ? '<button class="btn green" data-a="spin">' + T('Spin for free') + '</button>' : canAd ? '<button class="btn green" data-a="ad">▶ ' + T('Spin again') + '</button>' : '<p class="muted">' + T('Come back tomorrow for a new spin.') + '</p>') +
      '<button class="link" data-a="x">' + T('Close') + '</button></div>', (c) => {
      const cv = c.querySelector('canvas'); let ang = 0; drawWheel(cv, ang); let busy = false;
      const spin = (kind) => {
        busy = true; const i = pickPrize(), n = WHEEL.length, target = Math.PI * 2 * 6 - (i / n) * Math.PI * 2, t0 = performance.now(), dur = 3600, from = ang % (Math.PI * 2);
        (function step(now) {
          const u = Math.min(1, (now - t0) / dur), e = 1 - Math.pow(1 - u, 4); ang = from + (target - from) * e; drawWheel(cv, ang);
          if (Math.floor(e * 40) !== Math.floor((e - 0.001) * 40)) A.sfx.tap();
          if (u < 1) { requestAnimationFrame(step); return; }
          const p = WHEEL[i]; st[kind] = 1; A.save(); A.sfx.win(); A.buzz(40); log('wheel_spin', { prize: p.t + p.n });
          if (p.t === 'coins') { A.addCoins(p.n); A.toast('+' + p.n + ' ' + T('coins')); }
          else { S.inv[p.t] += p.n; A.save(); A.toast((p.t === 'bomb' ? '💣 ' : '↔ ') + T(A.POWER[p.t].name) + (p.n > 1 ? ' ×' + p.n : '') + ' · ' + T('use it from Power in a level')); }
          setTimeout(() => { busy = false; wheel(); homeBits(); }, 1100);
        })(t0);
      };
      c.addEventListener('click', (e) => {
        const a = e.target.closest('[data-a]'); if (!a || busy) return;
        if (a.dataset.a === 'spin') { a.disabled = true; spin('free'); }
        else if (a.dataset.a === 'ad') A.reward('wheel', (ok) => { if (ok) spin('ad'); });
        else A.closeModal();
      });
    });
  }

  /* ---------------- albums: collect themed pictures for a big reward ---------------- */
  const NAME2KEY = {}; Object.keys(TH.PICS).forEach((k) => { NAME2KEY[TH.PICS[k].name] = k; });
  function ownedKeys() { const o = {}; S.museum.forEach((m) => { const k = m.key || NAME2KEY[m.name]; if (k) o[k] = m; }); return o; }
  function albumStats() { const o = ownedKeys(); return TH.ALBUMS.map((al) => ({ al, have: al.pics.filter((k) => o[k]).length, o })); }
  const ALBUM_PRIZE = 500;
  function albums(open) {
    const st = albumStats();
    if (open) {
      const { al, o } = st.find((x) => x.al.k === open), have = al.pics.filter((k) => o[k]).length, full = have === al.pics.length;
      let cells = '';
      al.pics.forEach((k) => { cells += '<figure>' + (o[k] ? '<canvas width="96" height="96" data-k="' + k + '"></canvas>' : '<div class="lock">?</div>') + '<figcaption>' + (o[k] ? esc(picName(k, TH.PICS[k].name)) : '···') + '</figcaption></figure>'; });
      A.modal('<h2>' + al.icon + ' ' + (AR() ? al.ar : T(al.name)) + '</h2><p>' + have + ' / ' + al.pics.length + ' · ' + T('Pictures come from levels, daily and weekly puzzles.') + '</p><div class="gallery">' + cells + '</div>' +
        (full && !S.albums[al.k] ? '<button class="btn rainbow" data-a="claim">🎉 ' + T('Album complete!') + ' +' + ALBUM_PRIZE + '</button>' : full ? '<p class="trophy">✓ ' + T('Album complete!') + '</p>' : '') +
        '<button class="link" data-a="back">' + T('Back') + '</button>', (c) => {
        c.querySelectorAll('canvas[data-k]').forEach((cv) => { const m = o[cv.dataset.k]; window.drawPicture(cv, m.g.split(''), m.N); });
        c.addEventListener('click', (e) => {
          const a = e.target.closest('[data-a]'); if (!a) return;
          if (a.dataset.a === 'claim') { S.albums[al.k] = 1; A.save(); A.addCoins(ALBUM_PRIZE); A.sfx.build(); log('album_done', { album: al.k }); albums(al.k); homeBits(); return; }
          albums();
        });
      });
      return;
    }
    let rows = '';
    st.forEach(({ al, have }) => {
      const full = have === al.pics.length;
      rows += '<button class="alb" data-k="' + al.k + '"><span class="pic-ic">' + al.icon + '</span><div><b>' + (AR() ? al.ar : T(al.name)) + '</b><div class="bar"><i style="width:' + Math.round(100 * have / al.pics.length) + '%"></i></div><small>' + have + ' / ' + al.pics.length + (full && !S.albums[al.k] ? ' · 🎁 ' + T('reward ready') : S.albums[al.k] ? ' · ✓' : ' · +' + ALBUM_PRIZE + ' 🪙') + '</small></div></button>';
    });
    A.modal('<h2>📚 ' + T('Picture albums') + '</h2><p>' + T('Fill an album with its pictures to win coins.') + '</p>' + rows + '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.addEventListener('click', (e) => { const b = e.target.closest('[data-k]'); if (b) { A.sfx.tap(); albums(b.dataset.k); return; } if (e.target.closest('[data-a]')) A.closeModal(); });
    });
  }

  /* ---------------- modes: calm, rush and photo levels ---------------- */
  function modes() {
    const ph = S.photos.slice().reverse().map((p) => '<button class="phb" data-p="' + p.id + '"><canvas width="64" height="64" data-g="' + p.id + '"></canvas></button>').join('');
    A.modal('<h2>⏱ ' + T('Game modes') + '</h2>' +
      '<div class="mode"><span class="pic-ic">🌴</span><div><b>' + T('Calm') + ' · ' + S.modes.calm + '</b><small>' + T('No harbor limit and no losing. Just paint and relax.') + '</small></div><button class="btn green" data-m="calm">' + T('Play') + '</button></div>' +
      '<div class="mode"><span class="pic-ic">⏱</span><div><b>' + T('Rush') + ' · ' + S.modes.rush + '</b><small>' + T('Finish the picture before the clock runs out.') + (S.rushBest['R-' + S.modes.rush] ? '' : '') + '</small></div><button class="btn green" data-m="rush">' + T('Play') + '</button></div>' +
      '<div class="mode"><span class="pic-ic">📷</span><div><b>' + T('Your photo') + '</b><small>' + T('Pick a photo and it becomes a picture to paint.') + '</small></div><button class="btn green" data-m="photo">' + T('Pick') + '</button></div>' +
      (ph ? '<p class="sub">' + T('Your photo levels') + '</p><div class="phrow">' + ph + '</div>' : '') +
      '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.querySelectorAll('canvas[data-g]').forEach((cv) => { const p = S.photos.find((x) => x.id === cv.dataset.g); window.drawPicture(cv, p.g.split(''), p.N); });
      c.addEventListener('click', (e) => {
        const m = e.target.closest('[data-m]'), p = e.target.closest('[data-p]');
        if (p) { A.closeModal(); A.sfx.tap(); A.start(p.dataset.p); return; }
        if (m) {
          A.sfx.tap();
          if (m.dataset.m === 'calm') { A.closeModal(); A.start('C-' + S.modes.calm); }
          else if (m.dataset.m === 'rush') { A.closeModal(); A.start('R-' + S.modes.rush); }
          else { const f = $('#photoIn'); f.value = ''; f.click(); }
          return;
        }
        if (e.target.closest('[data-a]')) A.closeModal();
      });
    });
  }
  // photo -> level: crop the middle square, shrink it to N x N, match each pixel to a game color
  $('#photoIn').addEventListener('change', (e) => {
    const f = e.target.files && e.target.files[0]; if (!f) return;
    const img = new Image(), url = URL.createObjectURL(f);
    img.onload = () => { URL.revokeObjectURL(url); photoPreview(img, 14); };
    img.onerror = () => { URL.revokeObjectURL(url); A.toast(T('That picture could not be opened.')); };
    img.src = url;
  });
  function gridFrom(img, N) {
    const s = Math.min(img.width, img.height), cv = document.createElement('canvas'); cv.width = cv.height = N;
    const g = cv.getContext('2d'); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high';
    g.drawImage(img, (img.width - s) / 2, (img.height - s) / 2, s, s, 0, 0, N, N);
    return TH.photoGrid(g.getImageData(0, 0, N, N).data, N);
  }
  function photoPreview(img, N) {
    const grid = gridFrom(img, N);
    A.modal('<h2>📷 ' + T('Your photo') + '</h2><p>' + T('Pick a size. Bigger shows more detail but takes longer.') + '</p><canvas class="pic" width="240" height="240"></canvas>' +
      '<div class="row seg">' + [10, 12, 14, 16].map((n) => '<button class="btn small' + (n === N ? ' green' : '') + '" data-n="' + n + '">' + n + '×' + n + '</button>').join('') + '</div>' +
      '<div class="col"><button class="btn green" data-a="go">' + T('Paint it') + '</button><button class="link" data-a="x">' + T('Cancel') + '</button></div>', (c) => {
      window.drawPicture(c.querySelector('canvas'), grid, N);
      c.addEventListener('click', (e) => {
        const b = e.target.closest('[data-n]'); if (b) { photoPreview(img, +b.dataset.n); return; }
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'go') {
          const g = grid.join(''), id = 'P-' + (TH.hashStr(g + N) >>> 0).toString(36);
          TH.registerCustom(id, grid, N, 'My Photo');
          S.photos = S.photos.filter((p) => p.id !== id); S.photos.push({ id, g, N, name: 'My Photo' }); while (S.photos.length > 12) S.photos.shift();
          A.save(); log('photo_level', { N }); A.closeModal(); A.start(id);
        } else A.closeModal();
      });
    });
  }

  /* ---------------- seasonal event ---------------- */
  function eventNow() { return TH.activeEvent(new Date()); }
  function eventScreen() {
    const ev = eventNow();
    if (!ev) { A.toast(T('No event right now. The next one is coming soon.')); return; }
    const key = ev.event + '-' + ev.year, done = S.ev[key] || 0, L = ev.info.levels, name = AR() ? ev.info.ar : T(ev.info.name);
    let cells = '';
    for (let n = 1; n <= L; n++) cells += '<button class="evlv ' + (n <= done ? 'done' : n === done + 1 ? 'now' : 'lock') + '" data-n="' + n + '"' + (n > done + 1 ? ' disabled' : '') + '>' + (n <= done ? '✓' : n > done + 1 ? '🔒' : n) + '</button>';
    const all = done >= L, claimed = S.ev[key + '-prize'];
    const end = new Date(ev.to + 'T23:59:59'), days = Math.max(0, Math.ceil((end - Date.now()) / 864e5));
    A.modal('<h2>' + ev.info.icon + ' ' + name + '</h2><p>' + T('{n} special pictures. Paint them all before the event ends for a gold badge and 600 coins.', { n: L }) + '</p><p class="muted">' + T('Ends in {d} days', { d: days }) + '</p>' +
      '<div class="evgrid">' + cells + '</div>' +
      (all && !claimed ? '<button class="btn rainbow" data-a="prize">🏅 ' + T('Collect the event prize') + '</button>' : claimed ? '<p class="trophy">🏅 ' + T('Event badge won!') + '</p>' : '') +
      '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.addEventListener('click', (e) => {
        const b = e.target.closest('[data-n]'); if (b && !b.disabled) { A.closeModal(); A.sfx.tap(); A.start('E-' + ev.event + '-' + ev.year + '-' + b.dataset.n); return; }
        const a = e.target.closest('[data-a]'); if (!a) return;
        if (a.dataset.a === 'prize') { S.ev[key + '-prize'] = 1; A.save(); A.addCoins(600); A.sfx.build(); log('event_done', { event: key }); eventScreen(); return; }
        A.closeModal();
      });
    });
  }

  /* ---------------- journey map: chapters of 20 levels ---------------- */
  const CHAPTERS = [
    { name: 'Sunny Bay', ic: '☀', col: '#F5C02E' }, { name: 'Winter Port', ic: '❄', col: '#7FC4E6' }, { name: 'Desert Oasis', ic: '🌵', col: '#E8A04A' },
    { name: 'Night Harbor', ic: '🌙', col: '#6E5AA8' }, { name: 'Tropical Isle', ic: '🌴', col: '#46B866' },
  ];
  function chapterOf(lvl) { const c = Math.floor((lvl - 1) / 20); const ch = CHAPTERS[c % 5]; return { i: c, ...ch, label: T(ch.name) + (c >= 5 ? ' ' + (Math.floor(c / 5) + 1) : '') }; }
  A.chapterOf = chapterOf;
  function journey(ci) {
    const cur = Math.floor((S.level - 1) / 20); if (ci == null) ci = cur;
    const ch = chapterOf(ci * 20 + 1), first = ci * 20 + 1;
    let path = '';
    for (let k = 0; k < 20; k++) {
      const n = first + k, row = Math.floor(k / 4), col = row % 2 ? 3 - (k % 4) : k % 4, st = S.stars[n] || 0;
      const cls = n < S.level ? 'done' : n === S.level ? 'now' : 'lock';
      path += '<button class="node ' + cls + (TH.isBoss(n) ? ' boss' : '') + '" style="grid-row:' + (row + 1) + ';grid-column:' + (col + 1) + '" data-n="' + n + '"' + (n > S.level ? ' disabled' : '') + '><b>' + n + '</b><small>' + (n < S.level ? '★'.repeat(st) + '☆'.repeat(3 - st) : n === S.level ? '▶' : '') + '</small></button>';
    }
    let got = 0; for (let n = first; n < first + 20; n++) got += S.stars[n] || 0;
    A.modal('<h2>' + ch.ic + ' ' + ch.label + '</h2><p>' + T('Chapter {n}', { n: ci + 1 }) + ' · ★ ' + got + ' / 60</p><div class="map" style="--mc:' + ch.col + '">' + path + '</div>' +
      '<div class="row"><button class="btn small" data-a="prev"' + (ci <= 0 ? ' disabled' : '') + '>‹</button><button class="btn small" data-a="x">' + T('Close') + '</button><button class="btn small" data-a="next"' + (ci >= cur ? ' disabled' : '') + '>›</button></div>', (c) => {
      c.addEventListener('click', (e) => {
        const b = e.target.closest('[data-n]'); if (b && !b.disabled) { A.closeModal(); A.sfx.tap(); A.start(+b.dataset.n); return; }
        const a = e.target.closest('[data-a]'); if (!a || a.disabled) return;
        if (a.dataset.a === 'prev') journey(ci - 1); else if (a.dataset.a === 'next') journey(ci + 1); else A.closeModal();
      });
    });
  }

  /* ---------------- boat styles ---------------- */
  const SKINS = [
    { k: 'classic', name: 'Classic boat', cost: 0 }, { k: 'sail', name: 'Sailboat', cost: 600 }, { k: 'tug', name: 'Tugboat', cost: 900 },
    { k: 'duck', name: 'Duck boat', cost: 1200 }, { k: 'gold', name: 'Golden yacht', cost: 2500 },
  ];
  function skins() {
    let rows = '';
    SKINS.forEach((sk, i) => {
      const own = S.skins.indexOf(sk.k) >= 0, on = S.skin === sk.k;
      rows += '<div class="shopitem"><canvas width="96" height="80" data-s="' + i + '"></canvas><div><b>' + T(sk.name) + '</b><small>' + (on ? T('In use') : own ? T('Yours') : sk.cost + ' 🪙') + '</small></div>' +
        (on ? '<span class="ok">✓</span>' : own ? '<button class="btn small" data-use="' + sk.k + '">' + T('Use') + '</button>' : '<button class="btn small green" data-buy="' + i + '">' + sk.cost + ' <i class="coin"></i></button>') + '</div>';
    });
    A.modal('<h2>⛵ ' + T('Boat styles') + '</h2><p>' + T('Change how your paint boats look. Colors stay the same.') + '</p>' + rows + '<button class="link" data-a="x">' + T('Close') + '</button>', (c) => {
      c.querySelectorAll('canvas[data-s]').forEach((cv) => { const g = cv.getContext('2d'); g.scale(1, 1); A.view.drawBoatAt(g, 48, 52, 0.62, { c: ['O', 'B', 'R', 'Y', 'P'][+cv.dataset.s], p: 5 }, SKINS[+cv.dataset.s].k); });
      c.addEventListener('click', (e) => {
        const u = e.target.closest('[data-use]'), b = e.target.closest('[data-buy]');
        if (u) { S.skin = u.dataset.use; A.save(); A.view.setSkin(S.skin); A.sfx.tap(); skins(); return; }
        if (b) { const sk = SKINS[+b.dataset.buy]; if (A.spend(sk.cost)) { S.skins.push(sk.k); S.skin = sk.k; A.save(); A.view.setSkin(S.skin); A.sfx.build(); log('skin_buy', { skin: sk.k }); skins(); } return; }
        if (e.target.closest('[data-a]')) A.closeModal();
      });
    });
  }

  /* ---------------- share the finished picture (video where the phone can record one, else a picture) ---------------- */
  function shareCard(grid, N, title, u) { // draws frame u (0..1) of the reveal on a 720x900 card
    const cv = shareCard.cv || (shareCard.cv = document.createElement('canvas')); cv.width = 720; cv.height = 900;
    const g = cv.getContext('2d'), sz = 600, x0 = 60, y0 = 120, t = sz / N;
    const bg = g.createLinearGradient(0, 0, 0, 900); bg.addColorStop(0, '#FFE9C9'); bg.addColorStop(1, '#FFD8A8'); g.fillStyle = bg; g.fillRect(0, 0, 720, 900);
    g.fillStyle = '#2F6FB3'; g.font = '900 54px system-ui'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText('Tint Harbor', 360, 62);
    g.fillStyle = '#C49A62'; g.beginPath(); g.roundRect ? g.roundRect(x0 - 16, y0 - 16, sz + 32, sz + 32, 28) : g.rect(x0 - 16, y0 - 16, sz + 32, sz + 32); g.fill();
    g.fillStyle = '#E2E5EC'; g.fillRect(x0, y0, sz, sz);
    const lim = u * (2 * N - 1);
    for (let i = 0; i < N * N; i++) { const x = i % N, y = Math.floor(i / N); if (x + y <= lim) { g.fillStyle = TH.COLORS[grid[i]].hex; g.fillRect(x0 + x * t, y0 + y * t, Math.ceil(t), Math.ceil(t)); } }
    g.fillStyle = '#3A3F55'; g.font = '800 34px system-ui'; g.fillText(title, 360, 790);
    g.fillStyle = '#8A6A48'; g.font = '700 24px system-ui'; g.fillText(T('Painted by boats in Tint Harbor'), 360, 840);
    return cv;
  }
  function pickMime() {
    if (!window.MediaRecorder || !HTMLCanvasElement.prototype.captureStream) return null;
    for (const m of ['video/mp4;codecs=avc1', 'video/mp4']) if (MediaRecorder.isTypeSupported(m)) return m;
    return null; // webm doesn't play in most chat apps, so a picture is better there
  }
  function deliver(blob, mime, name, text) {
    const fr = new FileReader();
    fr.onload = () => {
      const b64 = String(fr.result).split(',')[1];
      if (native && native.shareFile) { native.shareFile(b64, mime, name, text); log('share', { kind: mime.split('/')[0] }); return; }
      const file = new File([blob], name, { type: mime });
      if (navigator.canShare && navigator.canShare({ files: [file] })) { navigator.share({ files: [file], text }).then(() => log('share', { kind: mime.split('/')[0] })).catch(() => { /* closed */ }); return; }
      const a = document.createElement('a'); a.href = String(fr.result); a.download = name; document.body.appendChild(a); a.click(); a.remove(); A.toast(T('Saved to your downloads.'));
    };
    fr.readAsDataURL(blob);
  }
  A.share = function (grid, N, title) {
    const text = T('I painted “{n}” in Tint Harbor!', { n: title }), mime = pickMime();
    if (!mime) { shareCard(grid, N, title, 1).toBlob((b) => deliver(b, 'image/png', 'tint-harbor.png', text), 'image/png'); return; }
    A.toast(T('Making your video…'));
    const cv = shareCard(grid, N, title, 0), stream = cv.captureStream(30), rec = new MediaRecorder(stream, { mimeType: mime, videoBitsPerSecond: 2500000 }), parts = [];
    rec.ondataavailable = (e) => { if (e.data && e.data.size) parts.push(e.data); };
    rec.onstop = () => deliver(new Blob(parts, { type: 'video/mp4' }), 'video/mp4', 'tint-harbor.mp4', text);
    rec.start(200); const t0 = performance.now(), dur = 3600;
    (function step(now) { const u = Math.min(1, (now - t0) / (dur - 900)); shareCard(grid, N, title, u); if (now - t0 < dur) requestAnimationFrame(step); else rec.stop(); })(t0);
  };

  /* ---------------- home bits ---------------- */
  function homeBits() {
    const M = missionsToday(), done = M.list.filter((m) => m.got >= m.n).length, ready = M.list.some((m) => m.got >= m.n && !m.done) || (M.list.every((m) => m.done) && !M.bonus);
    $('#misN').textContent = done + '/3'; $('#misDot').classList.toggle('hide', !ready);
    const w = wheelState(); $('#wheelDot').classList.toggle('hide', !!w.free);
    const st = albumStats(), fullN = st.filter((x) => x.have === x.al.pics.length).length;
    $('#albN').textContent = fullN + '/' + st.length + ' · ' + st.reduce((a, x) => a + x.have, 0) + ' 🖼';
    $('#albDot').classList.toggle('hide', !st.some((x) => x.have === x.al.pics.length && !S.albums[x.al.k]));
    const ch = chapterOf(S.level); $('#chapterN').textContent = ch.ic + ' ' + ch.label;
    const ev = eventNow(), card = $('#eventCard');
    card.classList.toggle('hide', !ev);
    if (ev) { const k = ev.event + '-' + ev.year; $('#evIc').textContent = ev.info.icon; $('#evName').textContent = AR() ? ev.info.ar : T(ev.info.name); $('#evInfo').textContent = (S.ev[k] || 0) + ' / ' + ev.info.levels + ' · ' + T('until {d}', { d: new Date(ev.to + 'T12:00').toLocaleDateString(AR() ? 'ar' : 'en-US', { month: 'short', day: 'numeric' }) }); }
  }
  A.on('home', () => { homeBits(); if (window.TDom) window.TDom($('#home')); });

  const SCREENS = { missions, wheel, albums, modes, event: eventScreen, journey, skins, records };
  A.open = (k, arg) => SCREENS[k] && SCREENS[k](arg);
  const bind = (id, k) => { $(id).onclick = () => { A.sfx.tap(); A.open(k); }; };
  bind('#bMis', 'missions'); bind('#bWheel', 'wheel'); bind('#bAlb', 'albums'); bind('#bModes', 'modes'); bind('#bEvent', 'event'); bind('#bMap', 'journey'); bind('#bRec', 'records');
  if (window.__shot) Object.assign(window.__shot, SCREENS, { share: A.share, photoPreview });

  if (window.TApply) window.TApply();
  A.boot();
})();
