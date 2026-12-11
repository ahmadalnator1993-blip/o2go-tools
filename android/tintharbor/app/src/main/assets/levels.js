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

  /* ---------------- pictures: each returns a function (u,v)->colour, u,v in [-1,1] ---------------- */
  function circ(u, v, cx, cy, rr) { return (u - cx) * (u - cx) + (v - cy) * (v - cy) <= rr * rr; }
  const PICS = {
    heart: { name: 'Big Heart', tier: 1, make(r) {
      const h = pick(r, ['R', 'K', 'P']), bg = pick(r, ['W', 'Y', 'B'].filter((c) => c !== h));
      return (u, v) => { const X = u * 1.25, Y = -v * 1.25 + 0.2; const q = X * X + Y * Y - 1; return q * q * q - X * X * Y * Y * Y <= 0 ? h : bg; };
    } },
    balloon: { name: 'Sky Trip', tier: 3, make(r) {
      const st = pick(r, [['R', 'O', 'Y', 'O'], ['P', 'R', 'O', 'R'], ['R', 'Y', 'R', 'W']]);
      return (u, v, x, y, N) => {
        if (v > 0.74 + 0.1 * Math.sin(u * 4 + 1)) return 'G';
        const e = ((u) / 0.62) ** 2 + ((v + 0.28) / 0.64) ** 2;
        if (e <= 1) return st[Math.floor((u + 1) * N / 2) % 4];
        if (Math.abs(u) < 0.22 && v > 0.48 && v < 0.72) return 'N';
        if (Math.abs(Math.abs(u) - 0.3) < 0.07 && v > 0.3 && v <= 0.48) return 'N';
        if (circ(u, v, -0.72, -0.72, 0.16) || circ(u, v, -0.55, -0.75, 0.14) || circ(u, v, 0.75, 0.05, 0.14)) return 'W';
        return 'B';
      };
    } },
    sunset: { name: 'Sunset Bay', tier: 2, make(r) {
      return (u, v, x, y) => {
        if (v < 0.12) {
          if (circ(u, v, 0, 0.12, 0.5)) return 'Y';
          return v < -0.55 ? 'P' : v < -0.2 ? 'R' : 'O';
        }
        return ((x * 3 + y * 7) % 9 === 0) ? 'W' : 'B';
      };
    } },
    pine: { name: 'Pine Hill', tier: 2, make(r) {
      const orn = pick(r, ['R', 'Y', 'K']);
      return (u, v, x, y) => {
        if (v > 0.7) return 'W';
        if (v < -0.72 && Math.abs(u) < 0.14) return 'Y';
        if (v >= -0.72 && v <= 0.5 && Math.abs(u) < (v + 0.8) * 0.55) return ((x * 7 + y * 13) % 9 === 0) ? orn : 'G';
        if (Math.abs(u) < 0.14 && v > 0.5) return 'N';
        return ((x * 5 + y * 11) % 17 === 0) ? 'W' : 'B';
      };
    } },
    fish: { name: 'Little Fish', tier: 1, make(r) {
      const body = pick(r, ['O', 'O', 'Y', 'K']);
      return (u, v, x, y) => {
        const inBody = ((u + 0.1) / 0.62) ** 2 + (v / 0.4) ** 2 <= 1;
        if (inBody) {
          if (circ(u, v, -0.42, -0.08, 0.1)) return 'N';
          if (Math.abs(u - 0.05) < 0.08 || Math.abs(u + 0.25) < 0.07) return 'W';
          return body;
        }
        if (u > 0.45 && u < 0.92 && Math.abs(v) < (u - 0.42) * 0.95) return body;
        if (circ(u, v, -0.75, -0.6, 0.1) || circ(u, v, -0.55, -0.82, 0.07)) return 'W';
        return 'B';
      };
    } },
    flower: { name: 'Spring Bloom', tier: 2, make(r) {
      const pet = pick(r, ['K', 'P', 'R']), bg = pick(r, ['W', 'B']);
      return (u, v) => {
        if (v > 0.8) return 'G';
        if (circ(u, v, 0, -0.22, 0.2)) return 'Y';
        for (let k = 0; k < 6; k++) { const a = k * Math.PI / 3; if (circ(u, v, 0.36 * Math.cos(a), -0.22 + 0.36 * Math.sin(a), 0.2)) return pet; }
        if (Math.abs(u) < 0.07 && v > 0) return 'G';
        if (((u - 0.25) / 0.22) ** 2 + ((v - 0.45) / 0.09) ** 2 <= 1) return 'G';
        if (((u + 0.25) / 0.22) ** 2 + ((v - 0.6) / 0.09) ** 2 <= 1) return 'G';
        return bg;
      };
    } },
    mushroom: { name: 'Red Cap', tier: 2, make(r) {
      return (u, v) => {
        if (v > 0.75) return 'G';
        if (v < 0.05 && (u / 0.88) ** 2 + ((v - 0.05) / 0.75) ** 2 <= 1) {
          if (circ(u, v, -0.35, -0.3, 0.13) || circ(u, v, 0.2, -0.45, 0.12) || circ(u, v, 0.45, -0.12, 0.1) || circ(u, v, -0.05, -0.1, 0.09)) return 'W';
          return 'R';
        }
        if (Math.abs(u) < 0.26 && v >= 0.05) return 'W';
        return 'B';
      };
    } },
    house: { name: 'Sunny House', tier: 3, make(r) {
      const wall = pick(r, ['Y', 'K', 'W']), roof = pick(r, ['R', 'P']);
      return (u, v) => {
        if (v > 0.76) return 'G';
        if (Math.abs(u) < 0.56 && v > -0.04) {
          if (Math.abs(u - 0.18) < 0.14 && v > 0.3) return 'N';
          if (Math.abs(u + 0.3) < 0.13 && v > 0.12 && v < 0.4) return 'B';
          return wall;
        }
        if (v > -0.66 && v <= -0.04 && Math.abs(u) < (v + 0.7) * 1.05) return roof;
        if (circ(u, v, 0.72, -0.72, 0.2)) return 'Y';
        return 'B';
      };
    } },
    rocket: { name: 'Moon Rocket', tier: 3, make(r) {
      return (u, v, x, y) => {
        if (v > 0.46 && v < 0.92 && Math.abs(u) < 0.24 - (v - 0.46) * 0.5) return Math.abs(u) < 0.1 ? 'Y' : 'O';
        if (Math.abs(u) < 0.26 && v > -0.5 && v <= 0.46) return circ(u, v, 0, -0.12, 0.14) ? 'B' : 'W';
        if (v <= -0.5 && v > -0.92 && Math.abs(u) < (v + 0.92) * 0.62) return 'R';
        if (v > 0.12 && v < 0.5 && Math.abs(u) >= 0.26 && Math.abs(u) < 0.26 + (v - 0.12) * 1.1) return 'R';
        return ((x * 7 + y * 3) % 13 === 0) ? 'W' : 'P';
      };
    } },
    mandala: { name: 'Mandala', tier: 2, proc: true, make(r) {
      const pals = [['B', 'Y', 'G', 'W'], ['R', 'Y', 'O', 'W'], ['R', 'B', 'P', 'K'], ['P', 'K', 'W', 'Y'], ['G', 'B', 'Y', 'W'], ['O', 'R', 'Y', 'P']];
      const pal = pick(r, pals), rings = 2 + r() * 3, petals = ri(r, 4, 8), amp = 0.15 + r() * 0.35;
      return (u, v) => {
        const rr = Math.sqrt(u * u + v * v), a = Math.atan2(v, u);
        const k = Math.floor(rr * rings + amp * Math.cos(a * petals) * 2);
        return pal[((k % pal.length) + pal.length) % pal.length];
      };
    } },
    critter: { name: 'Pixel Critter', tier: 1, proc: true, make(r, N) {
      const main = pick(r, ['G', 'P', 'R', 'B', 'O']), bg = pick(r, ['W', 'Y'].filter((c) => c !== main));
      const half = Math.ceil(N / 2), cells = [];
      for (let y = 0; y < N; y++) { cells.push([]); for (let x = 0; x < half; x++) {
        const edge = x === 0 || y === 0 || y === N - 1; const p = edge ? 0 : (x < half * 0.35 ? 0.15 : 0.62);
        cells[y].push(r() < p);
      } }
      const ey = Math.floor(N * 0.38), ex = Math.max(1, Math.floor(half * 0.55));
      return (u, v, x, y) => {
        const hx = x < half ? x : N - 1 - x;
        if (y === ey && hx === ex) return 'W' === bg ? 'N' : 'W';
        return cells[y][hx] ? main : bg;
      };
    } },
    hills: { name: 'Green Valley', tier: 2, proc: true, make(r) {
      const p1 = r() * 6, p2 = r() * 6, sx = r() * 1.2 - 0.6;
      return (u, v) => {
        if (v > 0.35 + 0.15 * Math.sin(u * 3 + p1)) return 'G';
        const m = -0.1 + 0.35 * Math.abs(Math.sin(u * 2.2 + p2));
        if (v > m) return v < m + 0.12 ? 'W' : 'P';
        if (circ(u, v, sx, -0.55, 0.22)) return 'Y';
        return 'B';
      };
    } },
  };

  function rasterize(fn, N) {
    const g = [];
    for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
      const u = (x + 0.5) / N * 2 - 1, v = (y + 0.5) / N * 2 - 1;
      g.push(fn(u, v, x, y, N));
    }
    return g;
  }

  /* ---------------- level spec ---------------- */
  // id: number for main levels, or 'D-YYYY-MM-DD' for the daily picture.
  function spec(id) {
    if (typeof id === 'string') {
      const seed = hashStr('tint-daily-' + id);
      return { id, seed, N: 12, lanes: 4, mixChance: 0.45, maxBoat: 9, tier: 3 };
    }
    const n = Math.max(1, id | 0);
    const N = n === 1 ? 8 : Math.min(15, 9 + Math.floor((n - 2) / 4));
    const lanes = n === 1 ? 2 : n <= 4 ? 3 : 4;
    const mixChance = n < 3 ? 0 : n === 3 ? 1 : Math.min(0.55, 0.2 + n * 0.015);
    const tier = n <= 2 ? 1 : n <= 6 ? 2 : 3;
    return { id: n, seed: hashStr('tint-level-' + n), N, lanes, mixChance, maxBoat: Math.min(9, 4 + Math.floor(n / 3)), tier };
  }

  function picture(sp) {
    const r = rng(sp.seed);
    let keys = Object.keys(PICS).filter((k) => PICS[k].tier <= sp.tier);
    if (sp.id === 1) keys = ['heart'];
    if (sp.id === 2) keys = ['critter'];
    if (sp.id === 3) keys = ['fish'];
    const key = pick(r, keys);
    const fn = PICS[key].make(r, sp.N);
    let g = rasterize(fn, sp.N);
    if (sp.id !== 3 && r() < 0.5 && !['heart', 'balloon', 'rocket', 'house', 'pine', 'mushroom', 'flower'].includes(key)) {
      const N = sp.N, h = []; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) h.push(g[y * N + (N - 1 - x)]); g = h;
    }
    if (sp.id === 3) g = g.map((c) => (c === 'Y' || c === 'K' ? 'O' : c));
    let name = PICS[key].name;
    if (PICS[key].proc) name += ' #' + (typeof sp.id === 'number' ? sp.id : sp.id.slice(2));
    return { key, name, grid: g };
  }

  /* ---------------- the lap: shared rule ---------------- */
  // Perimeter units: 0 TL corner, 1..N top cols, N+1 TR, N+2..2N+1 right rows, 2N+2 BR, 2N+3..3N+2 bottom cols (right->left), 3N+3 BL, 3N+4..4N+3 left rows (bottom->top)
  function perim(N) { return 4 * N + 4; }
  function laneOf(N, k) {
    if (k >= 1 && k <= N) return { side: 0, i: k - 1 };
    if (k >= N + 2 && k <= 2 * N + 1) return { side: 1, i: k - N - 2 };
    if (k >= 2 * N + 3 && k <= 3 * N + 2) return { side: 2, i: N - 1 - (k - 2 * N - 3) };
    if (k >= 3 * N + 4 && k <= 4 * N + 3) return { side: 3, i: N - 1 - (k - 3 * N - 4) };
    return null;
  }
  // first unpainted tile index along the line of sight, or -1
  function firstUnpainted(N, painted, side, i) {
    for (let d = 0; d < N; d++) {
      let x, y;
      if (side === 0) { x = i; y = d; } else if (side === 1) { x = N - 1 - d; y = i; } else if (side === 2) { x = i; y = N - 1 - d; } else { x = d; y = i; }
      const idx = y * N + x;
      if (!painted[idx]) return idx;
    }
    return -1;
  }
  function shot(N, grid, painted, k, color) {
    const L = laneOf(N, k); if (!L) return -1;
    const idx = firstUnpainted(N, painted, L.side, L.i);
    if (idx >= 0 && (grid[idx] === color || color === '*')) return idx;
    return -1;
  }
  // whole lap at once (used by the generator, hints and the stuck check). Mutates painted. Returns tiles painted.
  function lapSim(N, grid, painted, color, paint) {
    let n = 0; const P = perim(N);
    for (let k = 0; k < P && paint > 0; k++) {
      const idx = shot(N, grid, painted, k, color);
      if (idx >= 0) { painted[idx] = 1; paint--; n++; }
    }
    return n;
  }
  function visibleColors(N, grid, painted) {
    const s = {};
    for (let side = 0; side < 4; side++) for (let i = 0; i < N; i++) {
      const idx = firstUnpainted(N, painted, side, i); if (idx >= 0) s[grid[idx]] = (s[grid[idx]] || 0) + 1;
    }
    return s;
  }

  /* ---------------- boats: built from a solution run, so every level can be won ---------------- */
  function boats(sp, grid) {
    const r = rng(sp.seed ^ 0x9e3779b9);
    const N = sp.N, painted = new Uint8Array(N * N), seq = [];
    let left = N * N, guard = 0;
    while (left > 0 && guard++ < 5000) {
      const vis = visibleColors(N, grid, painted);
      const cs = Object.keys(vis); if (!cs.length) break;
      let tot = 0; cs.forEach((c) => (tot += vis[c]));
      let t = r() * tot, c = cs[0];
      for (const k of cs) { t -= vis[k]; if (t <= 0) { c = k; break; } }
      const want = ri(r, 3, sp.maxBoat);
      const q = lapSim(N, grid, painted, c, want);
      if (q > 0) { seq.push({ c, p: q }); left -= q; }
    }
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
    const b = boats(sp, pic.grid);
    return { spec: sp, name: pic.name, key: pic.key, grid: pic.grid, lanes: b.lanes, boatCount: b.solution, order: b.order };
  }

  const API = { COLORS, PRIMARY, RECIPE, mixOf, rng, hashStr, spec, picture, build, perim, laneOf, firstUnpainted, shot, lapSim, visibleColors };
  if (typeof module !== 'undefined' && module.exports) module.exports = API; else root.TH = API;
})(typeof window !== 'undefined' ? window : globalThis);
