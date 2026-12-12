/* Tint Harbor — pictures, level generation and the lap rules (shared by the game and the tests). */
(function (root) {
  'use strict';

  const COLORS = {
    R: { hex: '#E8484A', name: 'Red', sym: '●' },
    Y: { hex: '#F5C02E', name: 'Yellow', sym: '▲' },
    B: { hex: '#4A90E2', name: 'Blue', sym: '■' },
    O: { hex: '#F5862A', name: 'Orange', sym: '◆' },
    G: { hex: '#46B866', name: 'Green', sym: '✚' },
    P: { hex: '#8E5BD6', name: 'Purple', sym: '★' },
    W: { hex: '#FBF8F1', name: 'White', sym: '○' },
    K: { hex: '#F28DB8', name: 'Pink', sym: '♥' },
    N: { hex: '#9A6A44', name: 'Brown', sym: '▼' },
    D: { hex: '#3B4058', name: 'Ink', sym: '✖' },
    X: { hex: '#D9A520', name: 'Key', sym: '⚿' },
    '*': { hex: '#ffffff', name: 'Rainbow', sym: '✦' },
  };
  const PRIMARY = { R: 1, Y: 1, B: 1 };
  const MIX = { RY: 'O', YR: 'O', YB: 'G', BY: 'G', RB: 'P', BR: 'P' };
  const RECIPE = { O: ['R', 'Y'], G: ['Y', 'B'], P: ['R', 'B'] };
  function mixOf(a, b) { return MIX[a + b] || null; }

  function rng(seed) {
    let a = seed >>> 0;
    return function () {
      a = (a + 0x6D2B79F5) >>> 0;
      let t = a;
      t = Math.imul(t ^ (t >>> 15), t | 1);
      t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }
  function hashStr(s) { let h = 2166136261; for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; }
  const ri = (r, a, b) => a + Math.floor(r() * (b - a + 1));
  const pick = (r, arr) => arr[Math.floor(r() * arr.length)];

  /* ---------------- pictures: each returns a function (u,v)->colour, u,v in [-1,1], v grows downward ---------------- */
  const sq = (x) => x * x;
  function circ(u, v, cx, cy, rr) { return (u - cx) * (u - cx) + (v - cy) * (v - cy) <= rr * rr; }
  function ell(u, v, cx, cy, rx, ry) { return sq((u - cx) / rx) + sq((v - cy) / ry) <= 1; }
  function box(u, v, x0, y0, x1, y1) { return u >= x0 && u <= x1 && v >= y0 && v <= y1; }
  function poly(u, v, p) { let c = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) { const xi = p[i][0], yi = p[i][1], xj = p[j][0], yj = p[j][1]; if ((yi > v) !== (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) c = !c; } return c; }
  function starPts(cx, cy, R, r, n) { const p = []; for (let i = 0; i < 2 * n; i++) { const a = -Math.PI / 2 + i * Math.PI / n, d = i % 2 ? r : R; p.push([cx + d * Math.cos(a), cy + d * Math.sin(a)]); } return p; }
  function segd(u, v, x0, y0, x1, y1) { const dx = x1 - x0, dy = y1 - y0, t = Math.max(0, Math.min(1, ((u - x0) * dx + (v - y0) * dy) / (dx * dx + dy * dy))); return Math.hypot(u - x0 - t * dx, v - y0 - t * dy); }
  function heartIn(u, v, cx, cy, s) { const X = (u - cx) / s * 1.25, Y = -(v - cy) / s * 1.25 + 0.2, q = X * X + Y * Y - 1; return q * q * q - X * X * Y * Y * Y <= 0; }
  function hs(x, y, k) { return (((x * 73856093) ^ (y * 19349663) ^ (k * 83492791)) >>> 0) % 1000 / 1000; }
  // Pictures are hand-drawn pixel art (art.js), one tile per pixel, so every picture stays clear.
  const ART = root.TH_ART || (typeof require !== 'undefined' ? require('./art.js') : {});
  const PICS = {};
  for (const k in ART) {
    const a = ART[k], n = a.rows.length;
    PICS[k] = { name: a.name, n, season: a.season || null, tier: a.season ? 0 : (n <= 10 ? 1 : n <= 12 ? 2 : 3), grid: a.rows.join('').split('') };
  }
  // the picture grid at n x n tiles (scale 2 doubles every pixel)
  function artGrid(key, scale) {
    const p = PICS[key], n = p.n, s = scale || 1, g = [];
    for (let y = 0; y < n * s; y++) for (let x = 0; x < n * s; x++) g.push(p.grid[Math.floor(y / s) * n + Math.floor(x / s)]);
    return g;
  }
  const REGULAR = Object.keys(PICS).filter((k) => PICS[k].tier > 0);
  const SEASON_LIST = {
    winter: ['xmastree', 'snowman', 'gift', 'snowflake', 'bell', 'candy', 'hat', 'penguin'],
    ramadan: ['lantern', 'crescent', 'mosque', 'moon', 'star', 'lantern', 'crescent', 'mosque'],
    eid: ['balloons', 'kaak', 'sheep', 'gift', 'cupcake', 'balloon'],
  };

  function rasterize(fn, N) {
    const g = [];
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const u = (x + 0.5) / N * 2 - 1, v = (y + 0.5) / N * 2 - 1;
      g.push(fn(u, v, x, y, N));
    }
    return g;
  }

  // Fixed order: small, simple pictures first, then the bigger 16 x 16 ones.
  const FIRST = ['heart', 'apple', 'fish'];
  const ORDER = (function () {
    const r = rng(hashStr('tint-order-v3')), out = FIRST.slice();
    for (const t of [1, 2, 3]) {
      const ks = REGULAR.filter((k) => PICS[k].tier === t && !FIRST.includes(k));
      for (let i = ks.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [ks[i], ks[j]] = [ks[j], ks[i]]; }
      out.push(...ks);
    }
    return out;
  })();
  // which picture a main level shows, and at what scale
  function levelArt(n) {
    if (n <= ORDER.length) return { key: ORDER[n - 1], scale: 1 };
    const r = rng(hashStr('tint-pick-' + n)), key = pick(r, REGULAR);
    return { key, scale: n >= 80 && PICS[key].n <= 12 ? 2 : 1 };
  }
  function pickSized(seed, max, min) {
    const r = rng(seed), ks = REGULAR.filter((k) => PICS[k].n <= (max || 99) && PICS[k].n >= (min || 0));
    return pick(r, ks);
  }

  /* ---------------- level spec ---------------- */
  // id: number for main levels, 'D-YYYY-MM-DD' for the daily picture, 'W-YYYY-WW-q' for part q of the weekly picture.
  function isBoss(id) { return typeof id === 'number' && id >= 10 && id % 10 === 0; }
  function spec(id) {
    if (typeof id === 'string' && id[0] === 'W') {
      const p = id.split('-'), week = p[1] + '-' + p[2], part = +p[3];
      return { id, kind: 'weekly', week, part, seed: hashStr('tint-week-' + week + '-' + part), N: 12, lanes: 4, mixChance: 0.45, minBoat: 3, maxBoat: 10, ice: 3, rocks: 1, crates: 2 };
    }
    if (typeof id === 'string' && id[0] === 'E') { // E-<event>-<year>-<n>: seasonal event level
      const p = id.split('-'), n = +p[3];
      const ks = SEASON_LIST[p[1]] || SEASON_LIST.winter, art = { key: ks[(n - 1) % ks.length], scale: 1 };
      return { id, kind: 'event', event: p[1], n, art, seed: hashStr('tint-' + id), N: PICS[art.key].n, lanes: n < 3 ? 3 : 4, mixChance: 0.4, minBoat: 3, maxBoat: 6 + n, ice: n >= 4 ? 3 : 0, rocks: n >= 6 ? 1 : 0, crates: n >= 7 ? 2 : 0 };
    }
    if (typeof id === 'string' && id[0] === 'C') { // C-<n>: calm level, harbor never fills
      const n = +id.slice(2);
      const art = { key: pickSized(hashStr('tint-art-' + id), n < 6 ? 12 : 16), scale: 1 };
      return { id, kind: 'calm', calm: true, n, art, seed: hashStr('tint-' + id), N: PICS[art.key].n, lanes: 4, mixChance: 0.35, minBoat: 3, maxBoat: 9, ice: 0, rocks: 0, crates: 0 };
    }
    if (typeof id === 'string' && id[0] === 'R') { // R-<n>: rush level, finish before the clock runs out
      const n = +id.slice(2), art = { key: pickSized(hashStr('tint-art-' + id), 12), scale: 1 }, N = PICS[art.key].n;
      return { id, kind: 'rush', n, art, seed: hashStr('tint-' + id), N, lanes: 3, mixChance: n < 4 ? 0 : 0.3, minBoat: 4, maxBoat: 9, ice: 0, rocks: 0, crates: 0, time: Math.round(40 + N * N * 0.32) };
    }
    if (typeof id === 'string' && id[0] === 'P') { // P-<hash>: a level made from the player's photo
      const c = CUSTOM[id], N = c ? c.N : 12;
      return { id, kind: 'photo', seed: hashStr('tint-' + id), N, lanes: 4, mixChance: 0.3, minBoat: 3, maxBoat: N, ice: 0, rocks: 0, crates: 0 };
    }
    if (typeof id === 'string') {
      const art = { key: pickSized(hashStr('tint-dailyart-' + id), 16, 11), scale: 1 };
      return { id, kind: 'daily', art, seed: hashStr('tint-daily-' + id), N: PICS[art.key].n, lanes: 4, mixChance: 0.45, minBoat: 3, maxBoat: 11, ice: 3, rocks: 1, crates: 1 };
    }
    const n = Math.max(1, id | 0), boss = isBoss(n);
    const art = levelArt(n), N = PICS[art.key].n * art.scale;
    const lanes = n === 1 ? 2 : n <= 4 ? 3 : 4;
    const mixChance = n < 3 ? 0 : n === 3 ? 1 : Math.min(0.55, 0.2 + n * 0.015);
    const minBoat = Math.max(3, Math.floor(N / 4));
    const maxBoat = Math.max(minBoat + 2, Math.min(4 + Math.floor(n / 3), N + 4));
    let ice = n < 12 ? 0 : n === 12 ? 4 : Math.min(Math.floor(N * N * 0.06), 2 + Math.floor((n - 12) / 3));
    let rocks = n < 18 ? 0 : n === 18 ? 2 : Math.min(Math.floor(N * 0.5), 1 + Math.floor((n - 18) / 7));
    let crates = n < 25 ? 0 : n === 25 ? 3 : Math.min(Math.floor(N * 0.4), 2 + Math.floor((n - 25) / 8));
    if (boss) { if (n >= 12) ice += 4; if (n >= 18) rocks += 2; if (n >= 25) crates += 2; }
    return { id: n, kind: boss ? 'boss' : 'level', boss, art, seed: hashStr('tint-level-' + n), N, lanes, mixChance, minBoat, maxBoat, ice, rocks, crates };
  }

  const weekCache = {};
  function weeklyPicture(week) {
    if (weekCache[week]) return weekCache[week];
    const key = pickSized(hashStr('tint-weekpic-' + week), 12, 12);
    return (weekCache[week] = { key, name: PICS[key].name, grid: artGrid(key, 2), N: 24 });
  }

  // photo levels: the grid comes from the player's own picture
  const CUSTOM = {};
  function registerCustom(id, grid, N, name) { CUSTOM[id] = { grid: grid.slice(), N, name: name || 'My Photo' }; }
  // map any RGB to the nearest game colour
  const PALETTE = ['R', 'Y', 'B', 'O', 'G', 'P', 'W', 'K', 'N', 'D'].map((k) => { const h = COLORS[k].hex; return [k, parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)]; });
  function nearest(r, g, b) {
    let best = 'W', bd = 1e9;
    for (const [k, R, G, B] of PALETTE) { const d = 2 * (r - R) ** 2 + 4 * (g - G) ** 2 + 3 * (b - B) ** 2; if (d < bd) { bd = d; best = k; } }
    return best;
  }
  function photoGrid(rgba, N) { // rgba: N*N*4 bytes, already scaled
    const g = [];
    for (let i = 0; i < N * N; i++) g.push(nearest(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2]));
    // make sure there are at least two colours
    if (new Set(g).size < 2) g[0] = g[0] === 'W' ? 'B' : 'W';
    return g;
  }
  function picture(sp) {
    if (sp.kind === 'photo') { const c = CUSTOM[sp.id]; return { key: 'photo', name: c ? c.name : 'My Photo', grid: c ? c.grid.slice() : new Array(sp.N * sp.N).fill('B') }; }
    if (sp.kind === 'weekly') {
      const big = weeklyPicture(sp.week), q = sp.part - 1, ox = (q % 2) * 12, oy = Math.floor(q / 2) * 12, g = [];
      for (let y = 0; y < 12; y++) for (let x = 0; x < 12; x++) g.push(big.grid[(oy + y) * 24 + ox + x]);
      return { key: big.key, name: big.name + ' · part ' + sp.part, grid: g };
    }
    const { key, scale } = sp.art;
    return { key, name: PICS[key].name, grid: artGrid(key, scale) };
  }

  /* ---------------- the lap: shared rule ---------------- */
  // cover per tile: 0 none, 1 ice (needs one hit of its own colour before it can be painted),
  // 2 crate (only a key boat opens it), 3 rock (never painted, blocks the view).
  const ICE = 1, CRATE = 2, ROCK = 3;
  // Perimeter units: 0 TL corner, 1..N top cols, N+1 TR, N+2..2N+1 right rows, 2N+2 BR, 2N+3..3N+2 bottom cols (right->left), 3N+3 BL, 3N+4..4N+3 left rows (bottom->top)
  function perim(N) { return 4 * N + 4; }
  function laneOf(N, k) {
    if (k >= 1 && k <= N) return { side: 0, i: k - 1 };
    if (k >= N + 2 && k <= 2 * N + 1) return { side: 1, i: k - N - 2 };
    if (k >= 2 * N + 3 && k <= 3 * N + 2) return { side: 2, i: N - 1 - (k - 2 * N - 3) };
    if (k >= 3 * N + 4 && k <= 4 * N + 3) return { side: 3, i: N - 1 - (k - 3 * N - 4) };
    return null;
  }
  // first unpainted tile index along the line of sight, or -1 (a rock stops the view)
  function firstUnpainted(N, painted, side, i, cover) {
    for (let d = 0; d < N; d++) {
      let x, y;
      if (side === 0) { x = i; y = d; } else if (side === 1) { x = N - 1 - d; y = i; } else if (side === 2) { x = i; y = N - 1 - d; } else { x = d; y = i; }
      const idx = y * N + x;
      if (cover && cover[idx] === ROCK) return -1;
      if (!painted[idx]) return idx;
    }
    return -1;
  }
  function need(grid, cover, idx) { return cover && cover[idx] === CRATE ? 'X' : grid[idx]; }
  function shot(N, grid, painted, k, color, cover) {
    const L = laneOf(N, k); if (!L) return -1;
    const idx = firstUnpainted(N, painted, L.side, L.i, cover);
    if (idx >= 0 && (need(grid, cover, idx) === color || color === '*')) return idx;
    return -1;
  }
  // apply one hit: cracks ice / opens a crate, or paints the tile. Returns what happened.
  function hit(painted, cover, idx) {
    if (cover && (cover[idx] === ICE || cover[idx] === CRATE)) { const k = cover[idx]; cover[idx] = 0; return k === ICE ? 'ice' : 'crate'; }
    painted[idx] = 1; return 'paint';
  }
  // whole lap at once (used by the generator, hints and the stuck check). Mutates painted and cover.
  function lapSim(N, grid, painted, color, paint, cover) {
    let n = 0; const P = perim(N);
    for (let k = 0; k < P && paint > 0; k++) {
      const idx = shot(N, grid, painted, k, color, cover);
      if (idx >= 0) { hit(painted, cover, idx); paint--; n++; }
    }
    return n;
  }
  function visibleColors(N, grid, painted, cover) {
    const s = {};
    for (let side = 0; side < 4; side++) for (let i = 0; i < N; i++) {
      const idx = firstUnpainted(N, painted, side, i, cover); if (idx >= 0) { const c = need(grid, cover, idx); s[c] = (s[c] || 0) + 1; }
    }
    return s;
  }
  // hits still needed: unpainted tiles plus ice and crates
  function workLeft(N, painted, cover) {
    let w = 0;
    for (let i = 0; i < N * N; i++) { const c = cover ? cover[i] : 0; if (c === ROCK) continue; if (!painted[i]) w++; if (c === ICE || c === CRATE) w++; }
    return w;
  }

  /* ---------------- obstacles ---------------- */
  function allReachable(N, cover) {
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      if (cover[y * N + x] === ROCK) continue;
      let ok = false;
      const dirs = [[0, -1], [0, 1], [-1, 0], [1, 0]];
      for (const [dx, dy] of dirs) {
        let cx = x + dx, cy = y + dy, clear = true;
        while (cx >= 0 && cy >= 0 && cx < N && cy < N) { if (cover[cy * N + cx] === ROCK) { clear = false; break; } cx += dx; cy += dy; }
        if (clear) { ok = true; break; }
      }
      if (!ok) return false;
    }
    return true;
  }
  function obstacles(sp) {
    const N = sp.N, cover = new Uint8Array(N * N);
    if (!sp.ice && !sp.rocks && !sp.crates) return cover;
    const r = rng(sp.seed ^ 0x5bd1e995);
    let placed = 0, tries = 0;
    while (placed < sp.rocks && tries++ < 400) {
      const x = ri(r, 1, N - 2), y = ri(r, 1, N - 2); let ok = true;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if (cover[(y + dy) * N + x + dx] === ROCK) ok = false;
      if (!ok) continue;
      cover[y * N + x] = ROCK;
      if (allReachable(N, cover)) placed++; else cover[y * N + x] = 0;
    }
    const putSome = (kind, count) => { let n = 0, t = 0; while (n < count && t++ < 500) { const i = ri(r, 0, N * N - 1); if (!cover[i]) { cover[i] = kind; n++; } } };
    putSome(CRATE, sp.crates);
    putSome(ICE, sp.ice);
    return cover;
  }

  /* ---------------- boats: built from a solution run, so every level can be won ---------------- */
  function boats(sp, grid, cover) {
    const r = rng(sp.seed ^ 0x9e3779b9);
    const N = sp.N, painted = new Uint8Array(N * N), cv = Uint8Array.from(cover), seq = [];
    let left = workLeft(N, painted, cv), guard = 0;
    while (left > 0 && guard++ < 8000) {
      const vis = visibleColors(N, grid, painted, cv);
      const cs = Object.keys(vis); if (!cs.length) break;
      // favour colours with many tiles in view, so boats carry more paint on big boards
      const wt = (k) => Math.pow(vis[k], sp.N >= 14 ? 2 : 1);
      let tot = 0; cs.forEach((k) => (tot += wt(k)));
      let t = r() * tot, c = cs[0];
      for (const k of cs) { t -= wt(k); if (t <= 0) { c = k; break; } }
      const want = c === 'X' ? ri(r, 1, 3) : ri(r, sp.minBoat || 3, sp.maxBoat);
      const q = lapSim(N, grid, painted, c, want, cv);
      if (q > 0) { seq.push({ c, p: q }); left -= q; }
    }
    if (left > 0) return null;
    // Some secondary-colour boats are split into two primaries the player has to mix.
    const out = []; let forced = sp.id === 3;
    for (const b of seq) {
      if (RECIPE[b.c] && b.p >= 2 && (forced || r() < sp.mixChance)) {
        forced = false;
        const a = ri(r, 1, b.p - 1); const [c1, c2] = RECIPE[b.c];
        const pair = r() < 0.5 ? [{ c: c1, p: a }, { c: c2, p: b.p - a }] : [{ c: c2, p: a }, { c: c1, p: b.p - a }];
        out.push(Object.assign(pair[0], { mixWith: true, pot: true }), Object.assign(pair[1], { pot: true }));
      } else out.push(b);
    }
    // Deal into lanes so the solution order is always at the front of some lane.
    const lanes = []; for (let i = 0; i < sp.lanes; i++) lanes.push([]);
    let id = 1, lastLane = -1; const order = [];
    for (let j = 0; j < out.length; j++) {
      const b = out[j];
      let li = ri(r, 0, sp.lanes - 1);
      const lens = lanes.map((l) => l.length), minL = Math.min(...lens);
      if (lanes[li].length > minL + 2) li = lens.indexOf(minL);
      if (j > 0 && out[j - 1].mixWith) { while (li === lastLane) li = (li + 1) % sp.lanes; }
      order.push({ id, lane: li, pair: !!b.mixWith });
      lanes[li].push(b.pot ? { id: id++, c: b.c, p: b.p, pot: true } : { id: id++, c: b.c, p: b.p });
      lastLane = li;
    }
    return { lanes, solution: out.length, order };
  }

  function build(id) {
    const sp = spec(id);
    const pic = picture(sp);
    let cover = obstacles(sp), b = boats(sp, pic.grid, cover);
    if (!b) { cover = new Uint8Array(sp.N * sp.N); b = boats(sp, pic.grid, cover); }
    const cv = Array.from(cover);
    if (sp.kind === 'rush') sp.time = Math.round(15 + b.solution * 1.5);
    return { spec: sp, name: pic.name, key: pic.key, grid: pic.grid, cover: cv, total: workLeft(sp.N, new Uint8Array(sp.N * sp.N), cv), lanes: b.lanes, boatCount: b.solution, order: b.order };
  }

  // ISO week, e.g. '2026-50', and which weekday (0 = Monday)
  function isoWeek(d) {
    const t = new Date(Date.UTC(d.getFullYear(), d.getMonth(), d.getDate())), day = (t.getUTCDay() + 6) % 7;
    t.setUTCDate(t.getUTCDate() - day + 3);
    const y = t.getUTCFullYear(), first = new Date(Date.UTC(y, 0, 4));
    const wk = 1 + Math.round(((t - first) / 864e5 - 3 + ((first.getUTCDay() + 6) % 7)) / 7);
    return { week: y + '-' + String(wk).padStart(2, '0'), day };
  }
  const WEEK_OPENS = [0, 1, 3, 5]; // part 1 Monday, 2 Tuesday, 3 Thursday, 4 Saturday

  // seasonal events: [event, from, to] (dates are local, inclusive)
  const EVENTS = [
    ['winter', '2026-12-01', '2027-01-10'], ['ramadan', '2027-02-07', '2027-03-08'], ['eid', '2027-03-09', '2027-03-16'], ['eid', '2027-05-15', '2027-05-21'],
    ['winter', '2027-12-01', '2028-01-10'], ['ramadan', '2028-01-27', '2028-02-25'], ['eid', '2028-02-26', '2028-03-03'], ['eid', '2028-05-04', '2028-05-10'],
  ];
  const EVENT_INFO = { winter: { name: 'Winter Festival', ar: 'مهرجان الشتاء', icon: '❄', levels: 8 }, ramadan: { name: 'Ramadan Nights', ar: 'ليالي رمضان', icon: '🌙', levels: 8 }, eid: { name: 'Eid Joy', ar: 'فرحة العيد', icon: '🎈', levels: 6 } };
  function activeEvent(d) {
    const t = d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
    for (const [ev, a, b] of EVENTS) if (t >= a && t <= b) return { event: ev, from: a, to: b, year: a.slice(0, 4), info: EVENT_INFO[ev] };
    return null;
  }
  const ALBUMS = [
    { k: 'animals', name: 'Animals', ar: 'حيوانات', icon: '🐾', pics: ['cat', 'owl', 'butterfly', 'frog', 'penguin', 'panda', 'lion', 'bear', 'ladybug', 'bee', 'duck'] },
    { k: 'sea', name: 'By the Sea', ar: 'البحر', icon: '🌊', pics: ['fish', 'whale', 'crab', 'octopus', 'turtle', 'sailboat', 'lighthouse', 'palm'] },
    { k: 'food', name: 'Tasty Treats', ar: 'أكلات', icon: '🍩', pics: ['apple', 'cherry', 'strawberry', 'watermelon', 'icecream', 'cupcake', 'donut', 'burger', 'pizza', 'mushroom'] },
    { k: 'ride', name: 'On the Move', ar: 'مركبات', icon: '🚗', pics: ['car', 'bus', 'train', 'plane', 'heli', 'tractor', 'ship', 'rocket'] },
    { k: 'nature', name: 'Nature and Sky', ar: 'الطبيعة والسماء', icon: '🌿', pics: ['tree', 'flower', 'cactus', 'sun', 'moon', 'star', 'umbrella', 'balloon'] },
    { k: 'treasures', name: 'Treasures', ar: 'كنوز', icon: '💎', pics: ['heart', 'smile', 'house', 'crown', 'guitar', 'camera'] },
  ];
  const NAMES_AR = { heart: 'قلب كبير', apple: 'تفاحة حمرا', fish: 'سمكة ذهبية', sun: 'شمس فرحانة', star: 'نجمة الحظ', car: 'سيارة حمرا', house: 'بيت صغير', tree: 'شجرة خضرا', icecream: 'بوظة', mushroom: 'فطر أحمر', cherry: 'كرز', balloon: 'بالون أحمر', sailboat: 'مركب شراعي', flower: 'وردة صفرا', moon: 'قمر الليل', umbrella: 'شمسية', smile: 'وجه مبتسم', duck: 'بطة مطاط', strawberry: 'فراولة', cupcake: 'كب كيك', cat: 'بسّة', crown: 'تاج', watermelon: 'بطيخ', ship: 'سفينة كبيرة', plane: 'طيارة', bus: 'باص مدرسة', train: 'قطار', heli: 'هليكوبتر', rocket: 'صاروخ', lighthouse: 'منارة', guitar: 'جيتار', turtle: 'سلحفاة', butterfly: 'فراشة', owl: 'بومة', penguin: 'بطريق', frog: 'ضفدع', panda: 'باندا', lion: 'أسد', whale: 'حوت', crab: 'سلطعون', octopus: 'أخطبوط', ladybug: 'دعسوقة', bee: 'نحلة', burger: 'برجر', pizza: 'بيتزا', donut: 'دونات', cactus: 'صبّار', palm: 'جزيرة نخل', camera: 'كاميرا', bear: 'دبدوب', tractor: 'تراكتور', snowman: 'رجل الثلج', xmastree: 'شجرة العيد', gift: 'هدية', snowflake: 'ندفة ثلج', bell: 'جرس ذهبي', candy: 'عصاية حلوى', hat: 'طاقية شتوية', lantern: 'فانوس رمضان', crescent: 'هلال ونجمة', mosque: 'مسجد', sheep: 'خروف العيد', balloons: 'بالونات العيد', kaak: 'كعك العيد', photo: 'صورتي' };

  const API = { EVENTS, EVENT_INFO, activeEvent, ALBUMS, NAMES_AR, registerCustom, photoGrid, CUSTOM, COLORS, PRIMARY, RECIPE, PICS, ORDER, ICE, CRATE, ROCK, mixOf, rng, hashStr, spec, isBoss, picture, weeklyPicture, isoWeek, WEEK_OPENS, build, rasterize, artGrid, REGULAR, SEASON_LIST, perim, laneOf, firstUnpainted, need, shot, hit, lapSim, visibleColors, workLeft };
  if (typeof module !== 'undefined' && module.exports) module.exports = API; else root.TH = API;
})(typeof window !== 'undefined' ? window : globalThis);
