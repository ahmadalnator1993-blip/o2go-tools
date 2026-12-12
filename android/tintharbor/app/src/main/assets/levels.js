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
    /* ----- tier 1: big simple shapes ----- */
    sun: { name: 'Happy Sun', tier: 1, make(r) {
      const sky = pick(r, ['B', 'K']);
      return (u, v) => {
        const d = Math.hypot(u, v), a = Math.atan2(v, u);
        if (d < 0.5) {
          if (ell(u, v, -0.18, -0.12, 0.08, 0.11) || ell(u, v, 0.18, -0.12, 0.08, 0.11)) return 'D';
          const m = Math.hypot(u, v + 0.02); if (m > 0.2 && m < 0.31 && v > 0.08) return 'D';
          if (circ(u, v, -0.32, 0.12, 0.08) || circ(u, v, 0.32, 0.12, 0.08)) return 'K';
          return 'Y';
        }
        if (d < 0.92 && Math.floor((a + Math.PI) / (Math.PI / 6)) % 2 === 0) return 'O';
        return sky;
      };
    } },
    star: { name: 'Lucky Star', tier: 1, make(r) {
      const bg = pick(r, ['P', 'B']), P1 = starPts(0, 0.08, 0.98, 0.42, 5), P2 = starPts(0, 0.08, 0.62, 0.27, 5);
      return (u, v, x, y) => (poly(u, v, P2) ? 'Y' : poly(u, v, P1) ? 'O' : hs(x, y, 1) < 0.07 ? 'W' : bg);
    } },
    apple: { name: 'Crunchy Apple', tier: 1, make(r) {
      const bg = pick(r, ['W', 'B', 'K']), c = pick(r, ['R', 'R', 'Y']), hi = c === 'R' ? 'K' : 'W';
      return (u, v) => {
        if (box(u, v, -0.06, -0.8, 0.06, -0.38)) return 'N';
        if (poly(u, v, [[0.04, -0.52], [0.26, -0.82], [0.6, -0.76], [0.36, -0.5]])) return 'G';
        if ((circ(u, v, -0.27, 0.12, 0.56) || circ(u, v, 0.27, 0.12, 0.56)) && v > -0.46 && ell(u, v, 0, 0.15, 0.86, 0.8)) return ell(u, v, -0.44, -0.04, 0.1, 0.2) ? hi : c;
        return bg;
      };
    } },
    moon: { name: 'Night Moon', tier: 1, make(r) {
      const bg = pick(r, ['P', 'D', 'B']), s1 = starPts(0.6, 0.48, 0.22, 0.09, 5), s2 = starPts(0.72, -0.66, 0.16, 0.07, 5);
      return (u, v, x, y) => {
        if (circ(u, v, -0.12, 0, 0.7) && !circ(u, v, 0.22, -0.18, 0.56)) return 'Y';
        if (poly(u, v, s1) || poly(u, v, s2)) return 'W';
        return hs(x, y, 3) < 0.05 ? 'W' : bg;
      };
    } },
    cloud: { name: 'Rain and Shine', tier: 1, make(r) {
      return (u, v) => {
        if (circ(u, v, -0.38, 0, 0.32) || circ(u, v, 0.02, -0.22, 0.42) || circ(u, v, 0.42, 0.02, 0.3) || box(u, v, -0.4, 0, 0.42, 0.3)) return 'W';
        if (circ(u, v, 0.52, -0.52, 0.34)) return 'Y';
        for (const dx of [-0.45, -0.05, 0.35]) if (ell(u, v, dx, 0.6 + Math.abs(dx) * 0.3, 0.08, 0.15)) return 'P';
        return 'B';
      };
    } },
    gem: { name: 'Shiny Gem', tier: 1, make(r) {
      const [m, li, dk] = pick(r, [['B', 'W', 'P'], ['K', 'W', 'P'], ['G', 'Y', 'B'], ['R', 'K', 'P']]), bg = pick(r, ['Y', 'D', 'W'].filter((c) => c !== li));
      return (u, v) => {
        if (v >= -0.5 && v < -0.15 && Math.abs(u) < 0.45 + (v + 0.5) * 0.85) return Math.floor((u + 0.8) / 0.3) % 2 ? m : li;
        if (v >= -0.15 && v < 0.85 && Math.abs(u) < 0.75 * (0.85 - v) / 1.0) return Math.abs(u) < 0.07 ? li : u < 0 ? m : dk;
        return bg;
      };
    } },
    tulip: { name: 'Red Tulip', tier: 1, make(r) {
      const pet = pick(r, ['R', 'K', 'Y', 'P']), mid = { R: 'K', K: 'R', Y: 'O', P: 'K' }[pet], bg = pick(r, ['W', 'B']);
      return (u, v) => {
        if (v > 0.82) return 'G';
        if (ell(u, v, 0, -0.26, 0.11, 0.36) && v > -0.55) return mid;
        if (ell(u, v, -0.2, -0.28, 0.22, 0.42) || ell(u, v, 0.2, -0.28, 0.22, 0.42) || ell(u, v, 0, -0.32, 0.18, 0.5)) return pet;
        if (Math.abs(u) < 0.06 && v > 0) return 'G';
        if (ell(u, v, -0.25, 0.5, 0.26, 0.1) || ell(u, v, 0.25, 0.36, 0.26, 0.1)) return 'G';
        return bg;
      };
    } },
    beachball: { name: 'Beach Ball', tier: 1, make(r) {
      return (u, v) => {
        const d = Math.hypot(u, v + 0.05);
        if (d < 0.72) { if (d < 0.12) return 'W'; const a = Math.atan2(v + 0.05, u) + Math.PI; return ['R', 'Y', 'B', 'W', 'G', 'O'][Math.floor(a / (Math.PI / 3)) % 6]; }
        return v > 0.55 ? 'Y' : 'K';
      };
    } },
    cherry: { name: 'Cherry Pair', tier: 1, make(r) {
      const bg = pick(r, ['W', 'Y', 'B']);
      return (u, v) => {
        if (circ(u, v, -0.5, 0.33, 0.08) || circ(u, v, 0.2, 0.43, 0.08)) return 'K';
        if (circ(u, v, -0.38, 0.42, 0.31) || circ(u, v, 0.3, 0.52, 0.31)) return 'R';
        if (poly(u, v, [[0.05, -0.62], [0.3, -0.84], [0.64, -0.76], [0.36, -0.58]])) return 'G';
        if (segd(u, v, -0.38, 0.14, 0.05, -0.64) < 0.07 || segd(u, v, 0.3, 0.24, 0.05, -0.64) < 0.07) return 'N';
        return bg;
      };
    } },
    smile: { name: 'Big Smile', tier: 1, make(r) {
      const bg = pick(r, ['B', 'K', 'G']);
      return (u, v) => {
        if (Math.hypot(u, v) < 0.86) {
          if (ell(u, v, -0.3, -0.25, 0.11, 0.18) || ell(u, v, 0.3, -0.25, 0.11, 0.18)) return 'D';
          const m = Math.hypot(u, v + 0.05); if (m > 0.42 && m < 0.57 && v > 0.12) return 'D';
          if (circ(u, v, -0.58, 0.2, 0.13) || circ(u, v, 0.58, 0.2, 0.13)) return 'K';
          return 'Y';
        }
        return bg;
      };
    } },
    icecream: { name: 'Ice Cream', tier: 1, make(r) {
      const f1 = pick(r, ['K', 'W', 'N', 'G']), f2 = pick(r, ['K', 'Y', 'W', 'P'].filter((c) => c !== f1)), bg = pick(r, ['B', 'Y'].filter((c) => c !== f2));
      return (u, v, x, y) => {
        if (circ(u, v, 0, -0.86, 0.12)) return 'R';
        if (circ(u, v, 0, -0.52, 0.31)) return f2;
        if (circ(u, v, 0, -0.1, 0.42) || (v > 0 && v < 0.12 + 0.06 * Math.sin(u * 14) && Math.abs(u) < 0.42)) return f1;
        if (v > 0.05 && v < 0.95 && Math.abs(u) < 0.4 * (0.95 - v) / 0.9) return (x + y) % 3 === 0 ? 'N' : 'O';
        return bg;
      };
    } },
    /* ----- tier 2: animals, food and things ----- */
    cat: { name: 'Sleepy Cat', tier: 2, make(r) {
      const fur = pick(r, ['O', 'D', 'W', 'N']), bg = pick(r, ['B', 'Y', 'K', 'G'].filter((c) => c !== fur)), eye = pick(r, ['G', 'Y']);
      return (u, v) => {
        const au = Math.abs(u);
        const ear = poly(au, v, [[0.78, -0.12], [0.64, -0.92], [0.16, -0.44]]), inEar = poly(au, v, [[0.64, -0.3], [0.59, -0.72], [0.34, -0.48]]);
        if (ell(u, v, 0, 0.12, 0.82, 0.66) || ear) {
          if (inEar) return 'K';
          if (ell(au, v, 0.32, 0.0, 0.14, 0.18)) return Math.abs(au - 0.32) < 0.05 ? 'D' : eye;
          if (poly(u, v, [[-0.12, 0.2], [0.12, 0.2], [0, 0.34]])) return 'K';
          if (fur !== 'W' && ell(u, v, 0, 0.42, 0.32, 0.2)) return 'W';
          return fur;
        }
        return bg;
      };
    } },
    owl: { name: 'Night Owl', tier: 2, make(r) {
      const bg = pick(r, ['B', 'P', 'G']), belly = pick(r, ['Y', 'K', 'W']), au0 = 0.27;
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.16, 0.82, 0.09)) return 'O';
        if (box(u, v, -0.98, 0.8, 0.98, 0.92)) return 'N';
        if (circ(au, v, au0, -0.26, 0.11)) return 'D';
        if (circ(au, v, au0, -0.28, 0.25)) return 'W';
        if (poly(u, v, [[-0.09, -0.1], [0.09, -0.1], [0, 0.1]])) return 'O';
        if (ell(u, v, 0, 0.15, 0.63, 0.72) || poly(au, v, [[0.6, -0.3], [0.56, -0.84], [0.24, -0.5]])) {
          if (ell(u, v, 0, 0.4, 0.38, 0.36)) return (x + y * 2) % 4 === 0 ? 'N' : belly;
          return 'N';
        }
        return hs(x, y, 5) < 0.05 ? 'W' : bg;
      };
    } },
    ladybug: { name: 'Lady Bug', tier: 2, make(r) {
      const bg = pick(r, ['G', 'Y', 'B']);
      return (u, v) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.13, -0.7, 0.07)) return 'W';
        if (circ(u, v, 0, -0.58, 0.3) && v < -0.46) return 'D';
        if (segd(au, v, 0.1, -0.82, 0.3, -1.02) < 0.04) return 'D';
        if (segd(au, v, 0.6, -0.1, 0.92, -0.25) < 0.05 || segd(au, v, 0.68, 0.2, 0.95, 0.25) < 0.05 || segd(au, v, 0.6, 0.48, 0.85, 0.72) < 0.05) return 'D';
        if (circ(u, v, 0, 0.12, 0.72)) {
          if (au < 0.04 && v > -0.5) return 'D';
          if (circ(au, v, 0.35, -0.15, 0.13) || circ(au, v, 0.42, 0.3, 0.12) || circ(au, v, 0.18, 0.62, 0.1)) return 'D';
          return 'R';
        }
        return bg;
      };
    } },
    bee: { name: 'Busy Bee', tier: 2, make(r) {
      const bg = pick(r, ['B', 'K', 'G']);
      return (u, v) => {
        if (ell(u, v, -0.08, -0.45, 0.24, 0.3) || ell(u, v, 0.3, -0.42, 0.2, 0.26)) return 'W';
        if (poly(u, v, [[0.62, 0.0], [0.96, 0.1], [0.62, 0.2]])) return 'D';
        if (circ(u, v, -0.6, 0.08, 0.26)) return circ(u, v, -0.68, 0.0, 0.08) ? 'W' : 'D';
        if (ell(u, v, 0.05, 0.1, 0.62, 0.42)) return Math.floor((u + 0.6) / 0.22) % 2 === 1 ? 'D' : 'Y';
        if (segd(u, v, -0.66, -0.16, -0.82, -0.56) < 0.04 || segd(u, v, -0.52, -0.16, -0.48, -0.6) < 0.04) return 'D';
        return bg;
      };
    } },
    butterfly: { name: 'Butterfly', tier: 2, make(r) {
      const w1 = pick(r, ['P', 'O', 'K', 'B']), w2 = pick(r, ['Y', 'W', 'K', 'O'].filter((c) => c !== w1)), bg = pick(r, ['B', 'G', 'Y', 'W'].filter((c) => c !== w1 && c !== w2));
      return (u, v) => {
        const au = Math.abs(u);
        if (au < 0.07 && v > -0.6 && v < 0.7) return 'D';
        if (segd(au, v, 0.04, -0.6, 0.28, -0.92) < 0.035 || circ(au, v, 0.3, -0.92, 0.06)) return 'D';
        if (circ(au, v, 0.48, -0.32, 0.15) || circ(au, v, 0.36, 0.4, 0.11)) return w2;
        if (ell(au, v, 0.46, -0.3, 0.43, 0.4) || ell(au, v, 0.36, 0.38, 0.3, 0.3)) return w1;
        return bg;
      };
    } },
    watermelon: { name: 'Melon Slice', tier: 2, make(r) {
      const bg = pick(r, ['Y', 'B', 'K']);
      return (u, v, x, y) => {
        const d = Math.hypot(u, v + 0.3);
        if (v >= -0.3 && d < 0.95) {
          if (d > 0.83) return 'G'; if (d > 0.74) return 'W';
          const a = Math.atan2(v + 0.3, u);
          if (d > 0.3 && d < 0.6 && Math.abs(((a / Math.PI) * 7) % 1 - 0.5) < 0.12 && Math.abs(d - 0.45 - 0.08 * Math.sin(a * 7)) < 0.07) return 'D';
          return 'R';
        }
        return bg;
      };
    } },
    strawberry: { name: 'Strawberry', tier: 2, make(r) {
      const bg = pick(r, ['W', 'B', 'K']), lf = starPts(0, -0.5, 0.5, 0.18, 6);
      return (u, v, x, y) => {
        if (box(u, v, -0.05, -0.95, 0.05, -0.6)) return 'G';
        if (poly(u, v, lf)) return 'G';
        const w = v < -0.05 ? 0.66 * Math.sqrt(Math.max(0, 1 - ((v + 0.05) / 0.5) ** 2)) : 0.66 * (1 - (v + 0.05) / 0.95);
        if (v > -0.55 && v < 0.9 && Math.abs(u) < w) return y % 2 === 0 && (x + y / 2) % 3 === 0 ? 'Y' : 'R';
        return bg;
      };
    } },
    cupcake: { name: 'Cupcake', tier: 2, make(r) {
      const fr = pick(r, ['K', 'W', 'N']), wr = pick(r, ['B', 'P', 'G', 'O']), bg = pick(r, ['Y', 'K', 'B'].filter((c) => c !== fr && c !== wr));
      return (u, v, x, y) => {
        if (circ(u, v, 0, -0.72, 0.15)) return 'R';
        if (circ(u, v, -0.4, 0.02, 0.26) || circ(u, v, 0.4, 0.02, 0.26) || circ(u, v, 0, -0.05, 0.38) || circ(u, v, 0, -0.38, 0.3)) {
          const h = hs(x, y, 9); return h < 0.1 ? 'Y' : h < 0.18 ? 'G' : fr;
        }
        if (v > 0.12 && v < 0.9 && Math.abs(u) < 0.58 - (v - 0.12) * 0.18) return x % 2 === 0 ? wr : 'W';
        return bg;
      };
    } },
    donut: { name: 'Sprinkle Donut', tier: 2, make(r) {
      const gl = pick(r, ['K', 'N', 'W', 'P']), bg = pick(r, ['B', 'Y', 'G']);
      return (u, v, x, y) => {
        const d = Math.hypot(u, v), a = Math.atan2(v, u);
        if (d < 0.24) return bg;
        if (d < 0.82) {
          if (d > 0.3 && d < 0.72 + 0.06 * Math.sin(a * 9)) { const h = hs(x, y, 11); return h < 0.07 ? 'Y' : h < 0.14 ? 'B' : h < 0.2 ? 'G' : gl; }
          return 'O';
        }
        return bg;
      };
    } },
    sailboat: { name: 'Little Sailboat', tier: 2, make(r) {
      const sky = pick(r, ['K', 'Y', 'P']), stripe = sky === 'Y' ? 'R' : 'O';
      return (u, v, x, y) => {
        if (box(u, v, -0.04, -0.86, 0.04, 0.24)) return 'N';
        if (poly(u, v, [[0.04, -0.86], [0.32, -0.79], [0.04, -0.7]])) return 'R';
        if (poly(u, v, [[0.05, -0.68], [0.05, 0.12], [0.62, 0.12]])) return y % 3 === 0 ? stripe : 'W';
        if (poly(u, v, [[-0.05, -0.55], [-0.05, 0.12], [-0.5, 0.12]])) return 'W';
        if (poly(u, v, [[-0.76, 0.2], [0.76, 0.2], [0.52, 0.46], [-0.52, 0.46]])) return 'R';
        if (v > 0.38) return (x * 3 + y * 5) % 11 === 0 && v > 0.5 ? 'W' : 'B';
        if (sky !== 'Y' && circ(u, v, -0.62, -0.6, 0.2)) return 'Y';
        return sky;
      };
    } },
    umbrella: { name: 'Rainy Day', tier: 2, make(r) {
      const c1 = pick(r, ['R', 'P', 'O', 'G']), c2 = pick(r, ['W', 'Y']), cy = -0.05, sw = 1.76 / 6;
      return (u, v, x, y) => {
        const sec = Math.floor((u + 0.88) / sw), col = sec % 2 ? c2 : c1;
        if (v < cy && Math.hypot(u, (v - cy) * 1.15) < 0.88) return col;
        if (v >= cy && v < cy + 0.12 && Math.abs(u) < 0.88) { const L = ((u + 0.88) / sw) % 1; if (v - cy < 0.12 * Math.sqrt(Math.max(0, 1 - (2 * L - 1) ** 2))) return col; }
        if (Math.abs(u) < 0.045 && v > cy && v < 0.64) return 'N';
        const hd = Math.hypot(u - 0.14, v - 0.62); if (v > 0.62 && hd > 0.09 && hd < 0.18) return 'N';
        return hs(x, y, 13) < 0.07 ? 'W' : 'B';
      };
    } },
    rainbow: { name: 'Rainbow', tier: 2, make(r) {
      return (u, v) => {
        if (circ(u, v, -0.75, 0.62, 0.22) || circ(u, v, -0.48, 0.74, 0.2) || circ(u, v, 0.75, 0.62, 0.22) || circ(u, v, 0.48, 0.74, 0.2)) return 'W';
        const d = Math.hypot(u, v - 0.75);
        if (v < 0.75 && d < 1.08 && d > 0.48) return ['P', 'G', 'Y', 'O', 'R'][Math.min(4, Math.floor((d - 0.48) / 0.12))];
        if (circ(u, v, 0.72, -0.76, 0.16)) return 'Y';
        return 'B';
      };
    } },
    cactus: { name: 'Desert Cactus', tier: 2, make(r) {
      const fl = pick(r, ['K', 'R', 'P']);
      return (u, v, x, y) => {
        if (circ(u, v, 0, -0.82, 0.12)) return fl;
        const g = box(u, v, -0.18, -0.7, 0.18, 0.74) || circ(u, v, 0, -0.7, 0.18) || box(u, v, -0.58, -0.04, -0.18, 0.13) || box(u, v, -0.58, -0.42, -0.42, 0.13) || circ(u, v, -0.5, -0.42, 0.08) || box(u, v, 0.18, 0.14, 0.56, 0.3) || box(u, v, 0.4, -0.25, 0.56, 0.3) || circ(u, v, 0.48, -0.25, 0.08);
        if (g) return hs(x, y, 17) < 0.1 ? 'W' : 'G';
        if (v > 0.6) return 'Y';
        if (circ(u, v, 0.66, -0.66, 0.2)) return 'O';
        return 'B';
      };
    } },
    snowman: { name: 'Snow Friend', tier: 2, make(r) {
      const sc = pick(r, ['R', 'G', 'P']);
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (box(u, v, -0.2, -1, 0.2, -0.74) || box(u, v, -0.32, -0.77, 0.32, -0.68)) return 'D';
        if (circ(au, v, 0.09, -0.55, 0.07)) return 'D';
        if (poly(u, v, [[0, -0.5], [0, -0.4], [0.32, -0.44]])) return 'O';
        if (box(u, v, -0.27, -0.36, 0.27, -0.27) || box(u, v, 0.08, -0.3, 0.21, -0.04)) return sc;
        if (circ(u, v, 0, -0.12, 0.065) || circ(u, v, 0, 0.08, 0.065) || circ(u, v, 0, 0.36, 0.065)) return 'D';
        if (segd(au, v, 0.28, -0.15, 0.72, -0.42) < 0.045) return 'N';
        if (circ(u, v, 0, 0.42, 0.42) || circ(u, v, 0, -0.12, 0.3) || circ(u, v, 0, -0.52, 0.22)) return 'W';
        if (v > 0.72) return 'W';
        return hs(x, y, 19) < 0.08 ? 'W' : 'B';
      };
    } },
    frog: { name: 'Happy Frog', tier: 2, make(r) {
      const bg = pick(r, ['B', 'Y', 'K']);
      return (u, v) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.42, -0.45, 0.1)) return 'D';
        if (circ(au, v, 0.42, -0.45, 0.19)) return 'W';
        if (circ(au, v, 0.42, -0.42, 0.29)) return 'G';
        if (ell(u, v, 0, 0.12, 0.88, 0.58)) { const m = Math.hypot(u, v + 0.15); if (m > 0.48 && m < 0.59 && v > 0.22) return 'D'; if (circ(au, v, 0.62, 0.22, 0.12)) return 'K'; return 'G'; }
        return bg;
      };
    } },
    chick: { name: 'Hello Chick', tier: 2, make(r) {
      const bg = pick(r, ['B', 'G', 'K']);
      return (u, v) => {
        if (ell(u, v, 0, 0.62, 0.74, 0.42) && v > 0.4 + 0.1 * Math.abs(((u + 1) * 4) % 2 - 1)) return 'W';
        if (circ(u, v, -0.22, -0.18, 0.08)) return 'D';
        if (poly(u, v, [[-0.58, -0.05], [-0.32, -0.14], [-0.32, 0.04]])) return 'O';
        if (circ(u, v, 0, -0.05, 0.46)) return ell(u, v, 0.22, 0.14, 0.22, 0.14) ? 'O' : 'Y';
        if (poly(u, v, [[-0.06, -0.48], [0.04, -0.72], [0.13, -0.46]])) return 'Y';
        return bg;
      };
    } },
    penguin: { name: 'Ice Penguin', tier: 2, make(r) {
      const sc = pick(r, ['R', 'G', 'Y']);
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (ell(au, v, 0.2, 0.82, 0.17, 0.08)) return 'O';
        if (poly(u, v, [[-0.09, -0.42], [0.09, -0.42], [0, -0.28]])) return 'O';
        if (circ(au, v, 0.16, -0.54, 0.08)) return 'W';
        if (box(u, v, -0.45, -0.3, 0.45, -0.19) && ell(u, v, 0, 0.05, 0.57, 0.8)) return sc;
        if (ell(u, v, 0, 0.24, 0.38, 0.52)) return 'W';
        if (ell(u, v, 0, 0.05, 0.56, 0.8) || ell(au, v, 0.56, 0.15, 0.12, 0.35)) return 'D';
        if (v > 0.78) return 'W';
        return hs(x, y, 23) < 0.06 ? 'W' : 'B';
      };
    } },
    bunny: { name: 'Bunny', tier: 2, make(r) {
      const fur = pick(r, ['W', 'Y', 'N']), bg = pick(r, ['G', 'B', 'K']);
      return (u, v) => {
        const au = Math.abs(u);
        if (ell(au, v, 0.25, -0.5, 0.08, 0.3)) return 'K';
        if (ell(au, v, 0.25, -0.5, 0.16, 0.42)) return fur;
        if (circ(au, v, 0.24, 0.16, 0.08)) return 'D';
        if (ell(u, v, 0, 0.38, 0.09, 0.06)) return 'K';
        if (circ(au, v, 0.38, 0.44, 0.1)) return 'K';
        if (circ(u, v, 0, 0.3, 0.56)) return fur;
        return bg;
      };
    } },
    bear: { name: 'Teddy Bear', tier: 2, make(r) {
      const fur = pick(r, ['N', 'O', 'W']), bg = pick(r, ['B', 'G', 'K']);
      return (u, v) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.52, -0.45, 0.12)) return 'K';
        if (circ(au, v, 0.52, -0.45, 0.23)) return fur;
        if (ell(u, v, 0, 0.24, 0.11, 0.08)) return 'D';
        if (ell(u, v, 0, 0.32, 0.31, 0.22)) return 'Y';
        if (circ(au, v, 0.26, -0.05, 0.08)) return 'D';
        if (circ(u, v, 0, 0.1, 0.66)) return fur;
        return bg;
      };
    } },
    turtle: { name: 'Sea Turtle', tier: 2, make(r) {
      const sh = pick(r, ['G', 'N']);
      return (u, v, x, y) => {
        if (circ(u, v, 0.74, -0.1, 0.06)) return 'D';
        if (circ(u, v, 0.68, -0.04, 0.19)) return 'Y';
        if (ell(u, v, -0.42, 0.38, 0.2, 0.12) || ell(u, v, 0.38, 0.38, 0.2, 0.12) || ell(u, v, -0.42, -0.36, 0.2, 0.12) || ell(u, v, 0.38, -0.36, 0.2, 0.12) || poly(u, v, [[-0.55, -0.04], [-0.88, 0.06], [-0.55, 0.12]])) return 'Y';
        if (ell(u, v, -0.02, 0, 0.57, 0.43)) { if (ell(u, v, -0.02, 0, 0.4, 0.28)) return Math.abs(u + 0.02) < 0.05 || Math.abs(v) < 0.05 ? sh : 'O'; return sh; }
        return hs(x, y, 29) < 0.05 ? 'W' : 'B';
      };
    } },
    duck: { name: 'Pond Duck', tier: 2, make(r) {
      return (u, v, x, y) => {
        if (circ(u, v, -0.42, -0.32, 0.07)) return 'D';
        if (ell(u, v, -0.76, -0.22, 0.2, 0.08)) return 'O';
        if (ell(u, v, 0.2, 0.18, 0.3, 0.15)) return 'O';
        if (circ(u, v, -0.38, -0.25, 0.28) || ell(u, v, 0.08, 0.22, 0.62, 0.33) || poly(u, v, [[0.55, 0.05], [0.86, -0.22], [0.7, 0.2]])) return 'Y';
        if (v > 0.36) return (x * 2 + y) % 5 === 0 ? 'W' : 'B';
        if (circ(u, v, 0.62, -0.62, 0.18)) return 'W';
        return 'G';
      };
    } },
    mug: { name: 'Cozy Mug', tier: 2, make(r) {
      const c = pick(r, ['R', 'B', 'G', 'P']), bg = pick(r, ['K', 'Y', 'B'].filter((x) => x !== c));
      return (u, v) => {
        if (v < -0.42 && v > -0.95 && (Math.abs(u + 0.22 - 0.08 * Math.sin(v * 9)) < 0.055 || Math.abs(u - 0.12 - 0.08 * Math.sin(v * 9 + 2)) < 0.055)) return 'W';
        if (ell(u, v, -0.05, -0.3, 0.43, 0.09)) return 'N';
        const hd = Math.hypot(u - 0.4, v - 0.2); if (u > 0.36 && hd > 0.14 && hd < 0.28) return c;
        if (box(u, v, -0.48, -0.3, 0.38, 0.72)) return heartIn(u, v, -0.05, 0.22, 0.24) ? 'W' : c;
        if (ell(u, v, -0.05, 0.78, 0.68, 0.08)) return 'W';
        return bg;
      };
    } },
    saturn: { name: 'Ringed Planet', tier: 2, make(r) {
      const pl = pick(r, ['O', 'Y', 'K']), band = pl === 'O' ? 'N' : 'O', ring = pl === 'Y' ? 'K' : 'Y', c = Math.cos(-0.35), s = Math.sin(-0.35);
      return (u, v, x, y) => {
        const ru = u * c - v * s, rv = u * s + v * c;
        const inRing = ell(ru, rv, 0, 0, 0.96, 0.25) && !ell(ru, rv, 0, 0, 0.66, 0.14), inPl = circ(u, v, 0, 0, 0.47);
        if (inRing && (rv > 0 || !inPl)) return ring;
        if (inPl) return Math.floor((v + 0.5) * 5) % 2 ? pl : band;
        if (circ(u, v, 0.66, -0.66, 0.11)) return 'W';
        return hs(x, y, 31) < 0.07 ? 'W' : 'D';
      };
    } },
    crown: { name: 'Royal Crown', tier: 2, make(r) {
      const bg = pick(r, ['P', 'B', 'G']);
      return (u, v) => {
        const au = Math.abs(u);
        if (box(u, v, -0.7, 0, 0.7, 0.55)) { if (circ(u, v, 0, 0.24, 0.13)) return 'R'; if (circ(au, v, 0.42, 0.24, 0.1)) return bg === 'B' ? 'G' : 'B'; return v > 0.42 ? 'O' : 'Y'; }
        const p = (u + 0.7) / 0.35, f = Math.abs(p - Math.round(p));
        if (circ(u, v, -0.7 + 0.35 * Math.round(p), -0.66, 0.1) && au < 0.8) return 'W';
        if (au <= 0.7 && v < 0 && v > -0.6 + f * 0.9) return 'Y';
        return bg;
      };
    } },
    appletree: { name: 'Apple Tree', tier: 2, make(r) {
      return (u, v, x, y) => {
        if (circ(u, v, -0.28, -0.35, 0.38) || circ(u, v, 0.28, -0.35, 0.38) || circ(u, v, 0, -0.56, 0.4) || circ(u, v, 0, -0.14, 0.4)) return hs(x, y, 41) < 0.11 ? 'R' : 'G';
        if (box(u, v, -0.13, 0.2, 0.13, 0.82)) return 'N';
        if (v > 0.72 + 0.05 * Math.sin(u * 5)) return 'G';
        if (circ(u, v, -0.56, 0.64, 0.08) || circ(u, v, 0.5, 0.66, 0.08)) return 'R';
        if (circ(u, v, -0.7, -0.78, 0.14) || circ(u, v, -0.52, -0.8, 0.12)) return 'W';
        return 'B';
      };
    } },
    quilt: { name: 'Patchwork', tier: 2, proc: true, make(r, N) {
      const pal = pick(r, [['R', 'Y', 'B', 'W'], ['K', 'P', 'W', 'Y'], ['G', 'B', 'Y', 'W'], ['O', 'R', 'Y', 'K'], ['B', 'P', 'K', 'W']]);
      const b = Math.max(3, Math.round(N / ri(r, 3, 5))), pats = {};
      return (u, v, x, y) => {
        const cx = Math.floor(x / b), cy = Math.floor(y / b), k = cx + ',' + cy;
        if (!pats[k]) { const a = pick(r, pal); let c = pick(r, pal); if (c === a) c = pal[(pal.indexOf(a) + 1) % pal.length]; pats[k] = { t: ri(r, 0, 3), a, c }; }
        const p = pats[k], lx = x - cx * b, ly = y - cy * b, m = (b - 1) / 2;
        if (p.t === 0) return p.a; if (p.t === 1) return lx > ly ? p.a : p.c; if (p.t === 2) return (lx + ly) % 2 ? p.a : p.c;
        return Math.abs(lx - m) + Math.abs(ly - m) <= m * 0.8 ? p.c : p.a;
      };
    } },
    waves: { name: 'Ocean Waves', tier: 2, proc: true, make(r) {
      const pal = pick(r, [['B', 'W', 'G', 'Y'], ['P', 'K', 'W', 'B'], ['O', 'Y', 'R', 'K'], ['B', 'G', 'W', 'P']]);
      const f = ri(r, 2, 5), amp = 0.1 + r() * 0.2, bands = 3 + r() * 3, ph = r() * 6;
      return (u, v) => pal[Math.floor((v + 1 + amp * Math.sin(u * f * Math.PI / 2 + ph) + 1) * bands) % pal.length];
    } },
    /* ----- tier 3: busy scenes for the big boards ----- */
    whale: { name: 'Blue Whale', tier: 3, make(r) {
      const wb = pick(r, ['P', 'D']), sky = pick(r, ['K', 'Y', 'W']);
      return (u, v, x, y) => {
        if (segd(u, v, -0.25, -0.3, -0.25, -0.62) < 0.05 || segd(u, v, -0.25, -0.62, -0.44, -0.8) < 0.05 || segd(u, v, -0.25, -0.62, -0.06, -0.8) < 0.05) return 'B';
        if (circ(u, v, -0.52, -0.02, 0.06)) return wb === 'D' ? 'W' : 'D';
        if (ell(u, v, -0.1, 0.08, 0.62, 0.38)) return v > 0.2 && ell(u, v, -0.15, 0.24, 0.5, 0.18) ? 'W' : wb;
        if (poly(u, v, [[0.45, 0.05], [0.86, -0.36], [0.92, 0.1]]) || poly(u, v, [[0.45, 0.05], [0.96, 0.36], [0.76, 0]])) return wb;
        if (v > 0.3 + 0.05 * Math.sin(u * 9)) return (x + y * 3) % 7 === 0 ? 'W' : 'B';
        if (circ(u, v, 0.62, -0.62, 0.2)) return sky === 'Y' ? 'O' : 'Y';
        return sky;
      };
    } },
    crab: { name: 'Beach Crab', tier: 3, make(r) {
      const c = pick(r, ['R', 'O']);
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.18, -0.42, 0.06)) return 'D';
        if (circ(au, v, 0.18, -0.42, 0.12)) return 'W';
        if (segd(au, v, 0.18, -0.32, 0.14, -0.1) < 0.04) return c;
        if (circ(au, v, 0.66, -0.36, 0.21) && !poly(au, v, [[0.66, -0.4], [0.98, -0.66], [0.98, -0.38]])) return c;
        if (segd(au, v, 0.45, 0, 0.62, -0.2) < 0.06) return c;
        if (segd(au, v, 0.45, 0.15, 0.82, 0.32) < 0.045 || segd(au, v, 0.42, 0.28, 0.72, 0.56) < 0.045 || segd(au, v, 0.32, 0.36, 0.5, 0.72) < 0.045) return c;
        if (ell(u, v, 0, 0.15, 0.55, 0.33)) return ell(u, v, 0, 0.3, 0.2, 0.06) ? 'D' : c;
        if (v > 0) return (x * 5 + y * 3) % 9 === 0 ? 'W' : 'Y';
        return (x + y * 4) % 8 === 0 ? 'W' : 'B';
      };
    } },
    island: { name: 'Palm Island', tier: 3, make(r) {
      return (u, v, x, y) => {
        if (segd(u, v, 0.16, -0.46, -0.38, -0.3) < 0.08 || segd(u, v, 0.16, -0.46, 0.62, -0.34) < 0.08 || segd(u, v, 0.16, -0.46, -0.12, -0.72) < 0.07 || segd(u, v, 0.16, -0.46, 0.46, -0.72) < 0.07 || segd(u, v, 0.16, -0.46, 0.16, -0.2) < 0.06) return 'G';
        if (segd(u, v, 0.02, 0.44, 0.16, -0.42) < 0.065) return 'N';
        if (circ(u, v, 0.1, -0.36, 0.07)) return 'N';
        if (ell(u, v, 0, 0.52, 0.62, 0.18) && v < 0.62) return 'Y';
        if (v > 0.3) return (x * 3 + y * 2) % 7 === 0 ? 'W' : 'B';
        if (circ(u, v, -0.58, 0.3, 0.3)) return 'Y';
        return v < -0.4 ? 'P' : v < 0.02 ? 'K' : 'O';
      };
    } },
    lake: { name: 'Mountain Lake', tier: 3, make(r) {
      return (u, v, x, y) => {
        if (v > 0.45) return (x * 3 + y) % 6 === 0 ? 'W' : 'B';
        if (v > 0.25) return poly(u, v, [[-0.8, 0.45], [-0.72, 0.1], [-0.64, 0.45]]) || poly(u, v, [[0.6, 0.45], [0.7, 0.05], [0.8, 0.45]]) ? 'N' : 'G';
        const h1 = -0.6 + Math.abs(u + 0.35) * 1.1, h2 = -0.32 + Math.abs(u - 0.45) * 1.0;
        if (v > h1) return v < h1 + 0.2 && v < -0.2 ? 'W' : 'P';
        if (v > h2) return v < h2 + 0.16 && v < 0 ? 'W' : 'N';
        if (circ(u, v, 0.66, -0.7, 0.16)) return 'O';
        return 'Y';
      };
    } },
    ufo: { name: 'Space Visitor', tier: 3, make(r) {
      const sc = pick(r, ['K', 'O', 'W']);
      return (u, v, x, y) => {
        if (v > 0.82) return 'G';
        if (v > 0.18 && Math.abs(u) < 0.18 + (v - 0.18) * 0.45) return 'Y';
        if (ell(u, v, 0, -0.18, 0.33, 0.3) && v < -0.07) { if (circ(u, v, 0, -0.2, 0.13)) return circ(u, v, -0.05, -0.23, 0.04) || circ(u, v, 0.05, -0.23, 0.04) ? 'D' : 'G'; return 'B'; }
        if (ell(u, v, 0, 0.03, 0.86, 0.22)) return v > -0.02 && v < 0.08 && Math.floor((u + 0.86) / 0.24) % 2 === 0 ? 'Y' : sc;
        return hs(x, y, 37) < 0.07 ? 'W' : 'D';
      };
    } },
    lighthouse: { name: 'Lighthouse', tier: 3, make(r) {
      const sky = pick(r, ['P', 'D', 'K']);
      return (u, v, x, y) => {
        const a = Math.atan2(v + 0.52, u), d = Math.hypot(u, v + 0.52);
        if (poly(u, v, [[-0.21, -0.66], [0.21, -0.66], [0, -0.92]])) return 'R';
        if (box(u, v, -0.17, -0.66, 0.17, -0.4)) return box(u, v, -0.1, -0.62, 0.1, -0.44) ? 'Y' : 'D';
        if (d > 0.2 && v < -0.3 && (Math.abs(a) < 0.14 || Math.abs(Math.abs(a) - Math.PI) < 0.14)) return 'Y';
        if (box(u, v, -0.25, -0.42, 0.25, -0.35)) return 'D';
        if (v > -0.36 && v < 0.62 && Math.abs(u) < 0.14 + (v + 0.36) * 0.1) return Math.floor((v + 0.36) / 0.2) % 2 === 0 ? 'W' : 'R';
        if (ell(u, v, 0, 0.76, 0.58, 0.22)) return 'N';
        if (v > 0.6) return (x + 2 * y) % 6 === 0 ? 'W' : 'B';
        return hs(x, y, 43) < 0.05 ? 'W' : sky;
      };
    } },
    castle: { name: 'Sand Castle', tier: 3, make(r) {
      const wall = pick(r, ['W', 'Y']), roof = pick(r, ['R', 'P', 'O']);
      return (u, v) => {
        const au = Math.abs(u);
        if (box(u, v, -0.025, -0.98, 0.025, -0.78)) return 'D';
        if (poly(u, v, [[0.025, -0.98], [0.26, -0.92], [0.025, -0.85]])) return 'R';
        if (v < -0.5 && v > -0.8 && Math.abs(u) < (v + 0.8) * 0.75) return roof;
        if (v < -0.38 && v > -0.75 && Math.abs(au - 0.68) < (v + 0.75) * 0.5) return roof;
        if (box(au, v, 0.52, -0.38, 0.84, 0.8)) return box(au, v, 0.62, -0.2, 0.74, 0) ? 'D' : wall;
        if (box(u, v, -0.22, -0.5, 0.22, 0.8)) { if (box(u, v, -0.14, 0.46, 0.14, 0.8) || circ(u, v, 0, 0.46, 0.14)) return 'N'; return box(u, v, -0.07, -0.36, 0.07, -0.18) ? 'D' : wall; }
        if (box(u, v, -0.52, -0.05, 0.52, 0.8)) return wall;
        if (box(u, v, -0.52, -0.2, 0.52, -0.05) && Math.floor((u + 0.52) / 0.13) % 2 === 0) return wall;
        if (v > 0.8) return 'G';
        return 'B';
      };
    } },
    volcano: { name: 'Volcano', tier: 3, make(r) {
      return (u, v, x, y) => {
        if (circ(u, v, 0, -0.62, 0.12)) return 'Y';
        if (circ(u, v, 0, -0.62, 0.23) || circ(u, v, -0.28, -0.8, 0.14) || circ(u, v, 0.3, -0.84, 0.12)) return 'O';
        if (circ(u, v, -0.56, -0.46, 0.08) || circ(u, v, 0.52, -0.52, 0.07)) return 'R';
        if (v > -0.36 && Math.abs(u) < 0.2 + (v + 0.36) * 0.66) {
          if (v < 0.55 && Math.abs(u - 0.12 * Math.sin((v + 0.36) * 7)) < 0.1 - (v + 0.36) * 0.04) return 'R';
          if (v < -0.26) return 'R';
          return 'N';
        }
        if (v > 0.8) return 'G';
        return hs(x, y, 47) < 0.05 ? 'W' : 'P';
      };
    } },
    octopus: { name: 'Octopus', tier: 3, make(r) {
      const c = pick(r, ['K', 'R', 'P', 'O']), bg = c === 'P' ? 'B' : pick(r, ['B', 'P']);
      return (u, v, x, y) => {
        if (circ(u, v, 0.66, -0.7, 0.08) || circ(u, v, 0.76, -0.46, 0.05) || circ(u, v, -0.72, -0.56, 0.06)) return 'W';
        const au = Math.abs(u);
        if (circ(au, v, 0.2, -0.28, 0.06)) return 'D';
        if (circ(au, v, 0.2, -0.28, 0.13)) return 'W';
        if (ell(u, v, 0, -0.32, 0.53, 0.48)) return 'D' !== c && (x + y) % 5 === 0 && v < -0.55 ? 'W' : c;
        if (v > -0.05 && v < 0.88) for (let i = 0; i < 6; i++) { const cx = -0.6 + i * 0.24; if (Math.abs(u - cx - 0.07 * Math.sin(v * 8 + i * 1.7)) < 0.08) return c; }
        return bg;
      };
    } },
    jellyfish: { name: 'Jellyfish', tier: 3, make(r) {
      const c = pick(r, ['K', 'P', 'O']), bg = c === 'P' ? 'D' : pick(r, ['B', 'D']);
      return (u, v, x, y) => {
        if (ell(u, v, 0, -0.2, 0.62, 0.56) && v < -0.05 + 0.05 * Math.cos(u * 16)) return circ(u, v, -0.22, -0.42, 0.09) || circ(u, v, 0.18, -0.52, 0.08) || circ(u, v, 0.3, -0.25, 0.07) ? 'W' : c;
        if (v > -0.05 && v < 0.92 && Math.abs(u) < 0.56) for (let i = 0; i < 5; i++) { const cx = -0.44 + i * 0.22; if (Math.abs(u - cx - 0.06 * Math.sin(v * 10 + i)) < 0.06) return i % 2 ? 'W' : c; }
        if (circ(u, v, 0.72, 0.5, 0.06) || circ(u, v, -0.75, 0.2, 0.05) || circ(u, v, 0.8, -0.6, 0.05)) return 'W';
        return bg;
      };
    } },
    fox: { name: 'Clever Fox', tier: 3, make(r) {
      const bg = pick(r, ['G', 'B', 'Y']);
      return (u, v) => {
        const au = Math.abs(u);
        if (poly(au, v, [[0.38, -0.38], [0.62, -0.95], [0.82, -0.25]])) return poly(au, v, [[0.48, -0.4], [0.62, -0.78], [0.71, -0.36]]) ? 'D' : 'O';
        if (poly(u, v, [[-0.9, -0.38], [0.9, -0.38], [0.25, 0.55], [0, 0.76], [-0.25, 0.55]]) || ell(u, v, 0, -0.3, 0.83, 0.3)) {
          if (circ(u, v, 0, 0.66, 0.1)) return 'D';
          if (ell(au, v, 0.3, -0.12, 0.08, 0.13)) return 'D';
          if (poly(au, v, [[0, 0.12], [0.5, 0.06], [0.82, -0.26], [0.26, 0.52], [0, 0.74]])) return 'W';
          return 'O';
        }
        return bg;
      };
    } },
    sunflower: { name: 'Sunflower', tier: 3, make(r) {
      const bg = pick(r, ['B', 'K']);
      return (u, v, x, y) => {
        const d = Math.hypot(u, v + 0.2), a = Math.atan2(v + 0.2, u);
        if (d < 0.28) return (x + y) % 2 === 0 ? 'N' : 'O';
        if (d < 0.4 + 0.3 * Math.abs(Math.cos(a * 5))) return 'Y';
        if (d < 0.46 + 0.22 * Math.abs(Math.cos(a * 5 + Math.PI / 2))) return 'O';
        if (Math.abs(u) < 0.05 && v > 0.2) return 'G';
        if (ell(u, v, 0.28, 0.56, 0.26, 0.09) || ell(u, v, -0.28, 0.72, 0.26, 0.09)) return 'G';
        return bg;
      };
    } },
    windmill: { name: 'Old Windmill', tier: 3, make(r) {
      const sky = pick(r, ['B', 'K']), tw = pick(r, ['R', 'Y', 'W']), hy = -0.35;
      return (u, v, x, y) => {
        if (circ(u, v, 0, hy, 0.08)) return 'D';
        const du = u, dv = v - hy;
        for (let k = 0; k < 4; k++) {
          const t = Math.PI / 4 + k * Math.PI / 2 + 0.15, ca = Math.cos(t), sa = Math.sin(t), al = du * ca + dv * sa, pp = -du * sa + dv * ca;
          if (al > 0.08 && al < 0.8) { if (pp > -0.04 && pp < 0.04) return 'N'; if (pp >= 0.04 && pp < 0.17) return 'W'; }
        }
        if (ell(u, v, 0, -0.42, 0.2, 0.14) && v < -0.36) return 'N';
        if (v > -0.4 && v < 0.82 && Math.abs(u) < 0.14 + (v + 0.4) * 0.12) { if (box(u, v, -0.07, 0.56, 0.07, 0.82)) return 'N'; if (circ(u, v, 0, 0.06, 0.07)) return 'B'; return tw; }
        if (v > 0.72 + 0.06 * Math.sin(u * 4)) return v > 0.86 && x % 3 === 0 ? ['R', 'Y', 'K'][(x / 3) % 3] : 'G';
        if (circ(u, v, -0.7, -0.8, 0.12) || circ(u, v, -0.55, -0.82, 0.1)) return 'W';
        return sky;
      };
    } },
    panda: { name: 'Panda', tier: 3, make(r) {
      const bg = pick(r, ['G', 'Y', 'B']);
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (circ(au, v, 0.5, -0.45, 0.21)) return 'D';
        if (circ(au, v, 0.24, -0.02, 0.05)) return 'W';
        if (ell(au, v, 0.24, 0, 0.14, 0.19)) return 'D';
        if (ell(u, v, 0, 0.25, 0.11, 0.07)) return 'D';
        if (circ(u, v, 0, 0.1, 0.63)) return circ(au, v, 0.4, 0.3, 0.1) ? 'K' : 'W';
        if (bg === 'G' && Math.abs(((u + 1) * 2.5) % 1 - 0.5) < 0.1) return y % 4 === 0 ? 'G' : 'Y';
        return bg;
      };
    } },
    /* ---------- seasonal pictures (tier 0: only in events) ---------- */
    xmastree: { name: 'Festive Tree', tier: 0, season: 'winter', make(r) {
      return (u, v, x, y) => {
        if (poly(u, v, starPts(0, -0.78, 0.17, 0.07, 5))) return 'Y';
        if (box(u, v, -0.12, 0.62, 0.12, 0.86)) return 'N';
        const tri = (t, b, w) => v >= t && v <= b && Math.abs(u) <= w * (v - t) / (b - t);
        if (tri(-0.66, -0.12, 0.42) || tri(-0.36, 0.26, 0.6) || tri(-0.04, 0.64, 0.8)) {
          const h = hs(x, y, 41); if (h < 0.07) return 'R'; if (h < 0.12) return 'Y'; if (h < 0.15) return 'B';
          return 'G';
        }
        if (v > 0.86) return 'W';
        return hs(x, y, 42) < 0.07 ? 'W' : 'D';
      };
    } },
    gift: { name: 'Gift Box', tier: 0, season: 'winter', make(r) {
      const c = pick(r, ['R', 'P', 'B']), rb = c === 'R' ? 'Y' : 'K', bg = pick(r, ['W', 'Y']);
      return (u, v) => {
        if (ell(Math.abs(u), v, 0.18, -0.52, 0.2, 0.12) && !ell(Math.abs(u), v, 0.18, -0.52, 0.1, 0.05)) return rb;
        if (box(u, v, -0.6, -0.4, 0.6, -0.16) || box(u, v, -0.5, -0.16, 0.5, 0.7)) return Math.abs(u) < 0.1 || box(u, v, -0.6, -0.33, 0.6, -0.23) ? rb : c;
        return bg;
      };
    } },
    snowflake: { name: 'Snowflake', tier: 0, season: 'winter', make(r) {
      return (u, v) => {
        const a = Math.atan2(v, u), d = Math.hypot(u, v);
        for (let k = 0; k < 6; k++) { const t = k * Math.PI / 3, cx = Math.cos(t), cy = Math.sin(t); if (segd(u, v, 0, 0, cx * 0.82, cy * 0.82) < 0.06) return 'W'; if (segd(u, v, cx * 0.45, cy * 0.45, cx * 0.45 + Math.cos(t + 0.8) * 0.22, cy * 0.45 + Math.sin(t + 0.8) * 0.22) < 0.05 || segd(u, v, cx * 0.45, cy * 0.45, cx * 0.45 + Math.cos(t - 0.8) * 0.22, cy * 0.45 + Math.sin(t - 0.8) * 0.22) < 0.05) return 'W'; }
        if (d < 0.14) return 'W';
        return a > 0 ? 'B' : 'P';
      };
    } },
    fireworks: { name: 'New Year Sky', tier: 0, season: 'winter', make(r) {
      const bursts = [[-0.45, -0.4, 0.38, 'R'], [0.42, -0.5, 0.32, 'Y'], [0.1, 0.12, 0.42, 'K'], [-0.5, 0.45, 0.25, 'G']];
      return (u, v, x, y) => {
        for (const [cx, cy, rr, c] of bursts) { const d = Math.hypot(u - cx, v - cy), a = Math.atan2(v - cy, u - cx); if (d < rr && (d < rr * 0.18 || Math.abs(Math.sin(a * 6)) < 0.22)) return c; }
        if (v > 0.8) return 'N';
        return hs(x, y, 44) < 0.05 ? 'W' : 'D';
      };
    } },
    lantern: { name: 'Ramadan Lantern', tier: 0, season: 'ramadan', make(r) {
      const glass = pick(r, ['R', 'B', 'G']);
      return (u, v, x, y) => {
        const au = Math.abs(u);
        if (segd(u, v, 0, -0.95, 0, -0.78) < 0.05 || (circ(u, v, 0, -0.95, 0.09) && !circ(u, v, 0, -0.95, 0.04))) return 'Y';
        if (poly(u, v, [[-0.12, -0.78], [0.12, -0.78], [0.36, -0.55], [-0.36, -0.55]])) return 'Y';
        if (box(u, v, -0.36, -0.55, 0.36, 0.45)) {
          if (au < 0.05 || au > 0.31 || Math.abs(v - (-0.05)) < 0.04) return 'Y';
          return circ(au, v, 0.17, -0.25, 0.07) || circ(au, v, 0.17, 0.2, 0.07) ? 'W' : glass;
        }
        if (poly(u, v, [[-0.36, 0.45], [0.36, 0.45], [0.16, 0.66], [-0.16, 0.66]])) return 'Y';
        if (box(u, v, -0.06, 0.66, 0.06, 0.8)) return 'Y';
        return hs(x, y, 45) < 0.06 ? 'Y' : 'P';
      };
    } },
    mosque: { name: 'Crescent Night', tier: 0, season: 'ramadan', make(r) {
      return (u, v, x, y) => {
        if (circ(u, v, 0.55, -0.6, 0.2) && !circ(u, v, 0.63, -0.66, 0.17)) return 'Y';
        if (circ(u, v, -0.1, 0.12, 0.34) && v < 0.2) return 'W';
        if (box(u, v, -0.44, 0.16, 0.24, 0.9)) return box(u, v, -0.18, 0.52, -0.02, 0.9) ? 'O' : 'W';
        if (box(u, v, 0.42, -0.4, 0.56, 0.9) || poly(u, v, [[0.42, -0.4], [0.56, -0.4], [0.49, -0.6]])) return 'W';
        if (box(u, v, -0.76, -0.2, -0.62, 0.9) || poly(u, v, [[-0.76, -0.2], [-0.62, -0.2], [-0.69, -0.4]])) return 'W';
        if (segd(u, v, -0.1, -0.22, -0.1, -0.36) < 0.03) return 'Y';
        if (v > 0.9) return 'N';
        return hs(x, y, 46) < 0.05 ? 'Y' : 'B';
      };
    } },
    kaak: { name: 'Eid Cookies', tier: 0, season: 'eid', make(r) {
      const plate = pick(r, ['B', 'G', 'P']);
      return (u, v, x, y) => {
        const cs = [[-0.36, -0.2], [0.36, -0.2], [0, 0.28]];
        for (const [cx, cy] of cs) { const d = Math.hypot(u - cx, v - cy); if (d < 0.3) { if (d < 0.08) return 'N'; return Math.abs(Math.sin(Math.atan2(v - cy, u - cx) * 4)) < 0.25 && d > 0.14 ? 'O' : 'Y'; } }
        if (ell(u, v, 0, 0.2, 0.92, 0.72)) return ell(u, v, 0, 0.2, 0.8, 0.6) ? 'W' : plate;
        return hs(x, y, 47) < 0.06 ? 'Y' : 'K';
      };
    } },
    balloons: { name: 'Eid Balloons', tier: 0, season: 'eid', make(r) {
      const bs = [[-0.42, -0.42, 'R'], [0.08, -0.6, 'Y'], [0.5, -0.32, 'G'], [-0.1, -0.12, 'P']];
      return (u, v, x, y) => {
        for (const [cx, cy, c] of bs) if (ell(u, v, cx, cy, 0.22, 0.27)) return ell(u, v, cx - 0.08, cy - 0.1, 0.05, 0.08) ? 'W' : c;
        for (const [cx, cy] of bs) if (segd(u, v, cx, cy + 0.27, 0.02, 0.75) < 0.025) return 'D';
        if (box(u, v, -0.12, 0.72, 0.16, 0.86)) return 'O';
        return hs(x, y, 48) < 0.04 ? 'W' : 'B';
      };
    } },
    sunburst: { name: 'Sunburst', tier: 3, proc: true, make(r) {
      const pal = pick(r, [['Y', 'O', 'R', 'P'], ['B', 'W', 'Y', 'G'], ['K', 'W', 'P', 'Y']]), n = ri(r, 8, 16), cx = r() * 0.6 - 0.3, cy = r() * 0.6 - 0.3;
      return (u, v) => {
        const a = Math.atan2(v - cy, u - cx), d = Math.hypot(u - cx, v - cy);
        if (d < 0.22) return pal[0];
        const s = Math.floor((a + Math.PI) / (2 * Math.PI) * n) % 2;
        return d < 0.5 ? (s ? pal[1] : pal[0]) : (s ? pal[2] : pal[3]);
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

  // Fixed order for levels 4+: a new picture every level, simple ones on the small boards first.
  const FIRST = ['heart', 'critter', 'fish'];
  const ORDER = (function () {
    const r = rng(hashStr('tint-order-v2')), out = [];
    for (const t of [1, 2, 3]) {
      const ks = Object.keys(PICS).filter((k) => PICS[k].tier === t && !FIRST.includes(k));
      for (let i = ks.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [ks[i], ks[j]] = [ks[j], ks[i]]; }
      out.push(...ks);
    }
    return out.concat(FIRST);
  })();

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
      return { id, kind: 'event', event: p[1], n, seed: hashStr('tint-' + id), N: 10 + Math.min(6, n), lanes: n < 3 ? 3 : 4, mixChance: 0.4, minBoat: 3, maxBoat: 6 + n, ice: n >= 4 ? 3 : 0, rocks: n >= 6 ? 1 : 0, crates: n >= 7 ? 2 : 0 };
    }
    if (typeof id === 'string' && id[0] === 'C') { // C-<n>: calm level, harbor never fills
      const n = +id.slice(2);
      return { id, kind: 'calm', calm: true, n, seed: hashStr('tint-' + id), N: Math.min(18, 10 + Math.floor(n / 3)), lanes: 4, mixChance: 0.35, minBoat: 3, maxBoat: 9, ice: 0, rocks: 0, crates: 0 };
    }
    if (typeof id === 'string' && id[0] === 'R') { // R-<n>: rush level, finish before the clock runs out
      const n = +id.slice(2), N = Math.min(12, 8 + Math.floor(n / 4));
      return { id, kind: 'rush', n, seed: hashStr('tint-' + id), N, lanes: 3, mixChance: n < 4 ? 0 : 0.3, minBoat: 4, maxBoat: 9, ice: 0, rocks: 0, crates: 0, time: Math.round(40 + N * N * 0.32) };
    }
    if (typeof id === 'string' && id[0] === 'P') { // P-<hash>: a level made from the player's photo
      const c = CUSTOM[id], N = c ? c.N : 12;
      return { id, kind: 'photo', seed: hashStr('tint-' + id), N, lanes: 4, mixChance: 0.3, minBoat: 3, maxBoat: N, ice: 0, rocks: 0, crates: 0 };
    }
    if (typeof id === 'string') {
      return { id, kind: 'daily', seed: hashStr('tint-daily-' + id), N: 14, lanes: 4, mixChance: 0.45, minBoat: 3, maxBoat: 11, ice: 3, rocks: 1, crates: 1 };
    }
    const n = Math.max(1, id | 0), boss = isBoss(n);
    let N = n === 1 ? 8 : Math.min(24, 9 + Math.floor((n - 2) / 5));
    if (boss) N = Math.min(24, N + 3); else if (n > 10 && n % 10 === 5) N = Math.max(9, N - 2);
    const lanes = n === 1 ? 2 : n <= 4 ? 3 : 4;
    const mixChance = n < 3 ? 0 : n === 3 ? 1 : Math.min(0.55, 0.2 + n * 0.015);
    const minBoat = Math.max(3, Math.floor(N / 4));
    const maxBoat = Math.max(minBoat + 2, Math.min(4 + Math.floor(n / 3), N + 4));
    let ice = n < 12 ? 0 : n === 12 ? 4 : Math.min(Math.floor(N * N * 0.06), 2 + Math.floor((n - 12) / 3));
    let rocks = n < 18 ? 0 : n === 18 ? 2 : Math.min(Math.floor(N * 0.5), 1 + Math.floor((n - 18) / 7));
    let crates = n < 25 ? 0 : n === 25 ? 3 : Math.min(Math.floor(N * 0.4), 2 + Math.floor((n - 25) / 8));
    if (boss) { if (n >= 12) ice += 4; if (n >= 18) rocks += 2; if (n >= 25) crates += 2; }
    return { id: n, kind: boss ? 'boss' : 'level', boss, seed: hashStr('tint-level-' + n), N, lanes, mixChance, minBoat, maxBoat, ice, rocks, crates };
  }

  const weekCache = {};
  function weeklyPicture(week) {
    if (weekCache[week]) return weekCache[week];
    const r = rng(hashStr('tint-weekpic-' + week));
    const keys = Object.keys(PICS).filter((k) => PICS[k].tier >= 2 && !PICS[k].proc);
    const key = pick(r, keys);
    const grid = rasterize(PICS[key].make(r, 24), 24);
    return (weekCache[week] = { key, name: PICS[key].name, grid, N: 24 });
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
  const SEASON_PICS = (ev) => Object.keys(PICS).filter((k) => PICS[k].season === (ev === 'eid' ? 'eid' : ev));
  function picture(sp) {
    if (sp.kind === 'photo') { const c = CUSTOM[sp.id]; return { key: 'photo', name: c ? c.name : 'My Photo', grid: c ? c.grid.slice() : new Array(sp.N * sp.N).fill('B') }; }
    if (sp.kind === 'event') {
      const ks = SEASON_PICS(sp.event), key = ks[(sp.n - 1) % ks.length], r = rng(sp.seed);
      return { key, name: PICS[key].name, grid: rasterize(PICS[key].make(r, sp.N), sp.N) };
    }
    if (sp.kind === 'weekly') {
      const big = weeklyPicture(sp.week), q = sp.part - 1, ox = (q % 2) * 12, oy = Math.floor(q / 2) * 12, g = [];
      for (let y = 0; y < 12; y++) for (let x = 0; x < 12; x++) g.push(big.grid[(oy + y) * 24 + ox + x]);
      return { key: big.key, name: big.name + ' · part ' + sp.part, grid: g };
    }
    const r = rng(sp.seed);
    let key;
    if (sp.id === 1) key = 'heart'; else if (sp.id === 2) key = 'critter'; else if (sp.id === 3) key = 'fish';
    else if (typeof sp.id === 'number' && sp.id - 4 < ORDER.length) key = ORDER[sp.id - 4];
    else key = pick(r, Object.keys(PICS).filter((k) => PICS[k].tier > 0));
    const fn = PICS[key].make(r, sp.N);
    let g = rasterize(fn, sp.N);
    if (PICS[key].proc && r() < 0.5) {
      const N = sp.N, h = []; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) h.push(g[y * N + (N - 1 - x)]); g = h;
    }
    if (sp.id === 3) g = g.map((c) => (c === 'Y' || c === 'K' ? 'O' : c));
    let name = PICS[key].name;
    if (PICS[key].proc) name += ' #' + (typeof sp.id === 'number' ? sp.id : sp.id.slice(2));
    return { key, name, grid: g };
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
    { k: 'animals', name: 'Animals', ar: 'حيوانات', icon: '🐾', pics: ['cat', 'owl', 'ladybug', 'bee', 'butterfly', 'frog', 'chick', 'penguin', 'bunny', 'bear', 'turtle', 'duck', 'fox', 'panda'] },
    { k: 'sea', name: 'By the Sea', ar: 'البحر', icon: '🌊', pics: ['fish', 'whale', 'crab', 'octopus', 'jellyfish', 'island', 'lighthouse', 'castle', 'sailboat', 'beachball', 'sunset'] },
    { k: 'food', name: 'Tasty Treats', ar: 'أكلات', icon: '🍩', pics: ['apple', 'cherry', 'icecream', 'watermelon', 'strawberry', 'cupcake', 'donut', 'mug', 'mushroom'] },
    { k: 'nature', name: 'Nature', ar: 'طبيعة', icon: '🌿', pics: ['flower', 'tulip', 'sunflower', 'pine', 'cactus', 'appletree', 'lake', 'volcano', 'hills', 'rainbow', 'cloud', 'umbrella'] },
    { k: 'sky', name: 'Sky and Space', ar: 'السماء والفضاء', icon: '🚀', pics: ['sun', 'moon', 'star', 'rocket', 'ufo', 'saturn', 'balloon', 'snowman'] },
    { k: 'treasures', name: 'Treasures', ar: 'كنوز', icon: '💎', pics: ['gem', 'crown', 'heart', 'smile', 'house', 'windmill', 'mandala', 'quilt'] },
  ];
  const NAMES_AR = { heart: 'قلب كبير', balloon: 'رحلة بالسما', sunset: 'غروب البحر', pine: 'تلة الصنوبر', fish: 'سمكة صغيرة', flower: 'زهرة الربيع', mushroom: 'فطر أحمر', house: 'بيت مشمس', rocket: 'صاروخ القمر', mandala: 'ماندالا', critter: 'مخلوق بكسل', hills: 'الوادي الأخضر', sun: 'شمس فرحانة', star: 'نجمة الحظ', apple: 'تفاحة', moon: 'قمر الليل', cloud: 'مطر وشمس', gem: 'جوهرة', tulip: 'توليب أحمر', beachball: 'طابة البحر', cherry: 'كرز', smile: 'ابتسامة', icecream: 'بوظة', cat: 'قطة نعسانة', owl: 'بومة الليل', ladybug: 'دعسوقة', bee: 'نحلة', butterfly: 'فراشة', watermelon: 'شقفة بطيخ', strawberry: 'فراولة', cupcake: 'كب كيك', donut: 'دونات', sailboat: 'مركب شراعي', umbrella: 'يوم ماطر', rainbow: 'قوس قزح', cactus: 'صبّار', snowman: 'رجل الثلج', frog: 'ضفدع فرحان', chick: 'صوص', penguin: 'بطريق', bunny: 'أرنب', bear: 'دبدوب', turtle: 'سلحفاة بحر', duck: 'بطة', mug: 'كاسة دافية', saturn: 'كوكب بحلقة', crown: 'تاج', appletree: 'شجرة تفاح', quilt: 'باتشورك', waves: 'موج البحر', whale: 'حوت أزرق', crab: 'سلطعون', island: 'جزيرة نخيل', lake: 'بحيرة الجبل', ufo: 'زائر فضائي', lighthouse: 'منارة', castle: 'قلعة رمل', volcano: 'بركان', octopus: 'أخطبوط', jellyfish: 'قنديل بحر', fox: 'ثعلب ذكي', sunflower: 'دوار الشمس', windmill: 'طاحونة قديمة', panda: 'باندا', sunburst: 'أشعة الشمس', xmastree: 'شجرة العيد', gift: 'هدية', snowflake: 'ندفة ثلج', fireworks: 'ألعاب نارية', lantern: 'فانوس رمضان', mosque: 'ليلة الهلال', kaak: 'كعك العيد', balloons: 'بالونات العيد', photo: 'صورتي' };

  const API = { EVENTS, EVENT_INFO, activeEvent, ALBUMS, NAMES_AR, registerCustom, photoGrid, CUSTOM, COLORS, PRIMARY, RECIPE, PICS, ORDER, ICE, CRATE, ROCK, mixOf, rng, hashStr, spec, isBoss, picture, weeklyPicture, isoWeek, WEEK_OPENS, build, rasterize, perim, laneOf, firstUnpainted, need, shot, hit, lapSim, visibleColors, workLeft };
  if (typeof module !== 'undefined' && module.exports) module.exports = API; else root.TH = API;
})(typeof window !== 'undefined' ? window : globalThis);
