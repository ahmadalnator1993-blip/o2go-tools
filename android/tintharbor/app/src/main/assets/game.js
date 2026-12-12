/* Tint Harbor — drawing the board, canal, harbor and boats, and reading taps and drags. */
(function () {
  'use strict';
  const C = TH.COLORS;
  const TAU = Math.PI * 2;

  function shade(hex, f) { // f<0 darker, f>0 lighter
    const n = parseInt(hex.slice(1), 16); let r = n >> 16, g = (n >> 8) & 255, b = n & 255;
    if (f < 0) { r *= 1 + f; g *= 1 + f; b *= 1 + f; } else { r += (255 - r) * f; g += (255 - g) * f; b += (255 - b) * f; }
    return 'rgb(' + (r | 0) + ',' + (g | 0) + ',' + (b | 0) + ')';
  }
  function mixHex(h1, h2, t) {
    const a = parseInt(h1.slice(1), 16), b = parseInt(h2.slice(1), 16);
    const r = ((a >> 16) * (1 - t) + (b >> 16) * t) | 0, g = (((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t) | 0, bl = ((a & 255) * (1 - t) + (b & 255) * t) | 0;
    return 'rgb(' + r + ',' + g + ',' + bl + ')';
  }
  function rr(ctx, x, y, w, h, r) { ctx.beginPath(); ctx.roundRect ? ctx.roundRect(x, y, w, h, r) : ctx.rect(x, y, w, h); }
  const RAINBOW = ['#E8484A', '#F5862A', '#F5C02E', '#46B866', '#4A90E2', '#8E5BD6'];
  const tr = (en) => (window.T ? window.T(en) : en);
  // harbor themes for the journey chapters: water, rim and frame colors
  const THEMES = {
    sunny: { w1: '#62C1E4', w2: '#3FA4D2', rim: '#D9B27C', frame: '#C49A62', deck: '#B98450' },
    winter: { w1: '#9ED8EE', w2: '#6BB3D6', rim: '#E6EEF5', frame: '#A9BCCB', deck: '#8FA3B5' },
    desert: { w1: '#4FC9C0', w2: '#2EA39C', rim: '#E8C98A', frame: '#D1A65E', deck: '#C08A4A' },
    night: { w1: '#3B5A9A', w2: '#25396B', rim: '#8E7CC3', frame: '#6E5AA8', deck: '#5A4A86' },
    tropic: { w1: '#41D3C7', w2: '#1FA7B8', rim: '#F2D38A', frame: '#8FC45A', deck: '#B98450' },
  };
  // boat skins bought with coins: the hull shape and a sail pattern
  const SKINS = ['classic', 'sail', 'tug', 'duck', 'gold'];

  function View(canvas, hooks) {
    let ctx = canvas.getContext('2d');
    let E = null, L = null, W = 0, H = 0, dpr = 1, time = 0;
    let shown = null, pop = null, shownCover = null;   // tile visuals lag the rules until the paint lands
    let cache = null, cctx = null, cacheDirty = true, rocksGone = false;
    const popping = new Set();
    const shots = [], parts = [], flyers = [], launches = {}, shakes = {}, floaters = [];
    let hl = null, drag = null, symbols = false, hits = [];
    let aim = null, aimAt = -1, theme = THEMES.sunny, skin = 'classic', rings = [];

    function setEngine(e) {
      E = e; shown = Uint8Array.from(E.s.painted); shownCover = Uint8Array.from(E.s.cover); pop = new Float32Array(E.N * E.N); popping.clear(); rocksGone = E.s.status === 'won';
      shots.length = parts.length = flyers.length = floaters.length = 0; hl = null; drag = null;
      for (const k in launches) delete launches[k];
      resize();
    }
    function syncTiles() { shown = Uint8Array.from(E.s.painted); shownCover = Uint8Array.from(E.s.cover); cacheDirty = true; shots.length = 0; flyers.length = 0; for (const k in launches) delete launches[k]; }

    function resize() {
      const r = canvas.getBoundingClientRect(); dpr = Math.min(3, window.devicePixelRatio || 1);
      W = r.width; H = r.height; canvas.width = Math.round(W * dpr); canvas.height = Math.round(H * dpr);
      if (E) layout();
    }
    function layout() {
      const N = E.N, slots = E.s.harbor.length + (E.s.extraDock || E.s.id === 1 ? 0 : 1), lanes = E.s.lanes.length;
      const S = Math.min(W - 14, H * 0.55);
      const cw = Math.max(20, S * 0.085), ox = (W - S) / 2, oy = 4;
      const fs = S - 2 * cw, pad = Math.max(5, fs * 0.025), t = Math.floor((fs - 2 * pad) / N);
      const tx = ox + cw + (fs - N * t) / 2, ty = oy + cw + (fs - N * t) / 2;
      const py = oy + S + 8;
      const hy = py + 56, hw = W - 36, sw = Math.min(86, (hw - 8 * (slots - 1)) / slots);
      const hh = Math.min(sw + 10, 84);
      const ly = hy + hh + 22, lh = H - ly - 4;
      const lw = Math.min(118, (W - 20) / lanes - 8);
      L = { N, S, cw, ox, oy, t, tx, ty, py, hy, hh, sw, ly, lh, lw, slots, lanes };
      cacheDirty = true;
      L.pts = [];
      const a = cw / 2, P = E.P;
      for (let k = 0; k < P; k++) {
        const ln = TH.laneOf(N, k);
        if (!ln) {
          const corner = k === 0 ? [ox + a, oy + a] : k === N + 1 ? [ox + S - a, oy + a] : k === 2 * N + 2 ? [ox + S - a, oy + S - a] : [ox + a, oy + S - a];
          L.pts.push(corner);
        } else if (ln.side === 0) L.pts.push([tx + ln.i * t + t / 2, oy + a]);
        else if (ln.side === 1) L.pts.push([ox + S - a, ty + ln.i * t + t / 2]);
        else if (ln.side === 2) L.pts.push([tx + ln.i * t + t / 2, oy + S - a]);
        else L.pts.push([ox + a, ty + ln.i * t + t / 2]);
      }
    }
    function canalPos(s) {
      const P = E.P, pts = L.pts;
      if (s <= 0.5) return pts[0].slice();
      const u = s - 0.5, k = Math.floor(u), f = u - k;
      const A = pts[k % P], B = pts[(k + 1) % P];
      return [A[0] + (B[0] - A[0]) * f, A[1] + (B[1] - A[1]) * f];
    }
    function tileCenter(idx) { const N = E.N; return [L.tx + (idx % N) * L.t + L.t / 2, L.ty + Math.floor(idx / N) * L.t + L.t / 2]; }
    function slotCenter(i) {
      const n = L.slots, gap = 8, total = n * L.sw + (n - 1) * gap, x0 = (W - total) / 2;
      return [x0 + i * (L.sw + gap) + L.sw / 2, L.hy + L.hh / 2 + 4];
    }
    function laneX(i) { const total = L.lanes * (L.lw + 8) - 8; return (W - total) / 2 + i * (L.lw + 8) + L.lw / 2; }
    function laneScale(k) { return Math.min(L.lw / 122, (L.lh * 0.5) / 84) * (k ? 0.62 : 1); }
    function laneBoatPos(i, k) { return [laneX(i), L.ly + (k ? L.lh * 0.8 : L.lh * 0.42)]; }
    function srcPos(src) { return src.t === 'lane' ? laneBoatPos(src.i, 0) : slotCenter(src.i); }

    /* ---------------- tiles (kept in an offscreen picture, redrawn only when one changes) ---------------- */
    function drawTile(c, i, x, y, t, sc) {
      const g = E.lv.grid, hex = C[g[i]].hex, rad = Math.max(2, t * 0.18), cov = shownCover[i];
      const w = (t - 2) * sc, o = (t - w) / 2;
      if (E.lv.cover[i] === TH.ROCK && !rocksGone) {
        c.fillStyle = '#7F8391'; c.beginPath(); c.ellipse(x + t / 2, y + t * 0.56, t * 0.46, t * 0.4, 0, 0, TAU); c.fill();
        c.fillStyle = '#A9ADB8'; c.beginPath(); c.ellipse(x + t * 0.45, y + t * 0.46, t * 0.34, t * 0.28, -0.3, 0, TAU); c.fill();
        c.fillStyle = 'rgba(255,255,255,.35)'; c.beginPath(); c.ellipse(x + t * 0.36, y + t * 0.36, t * 0.1, t * 0.06, -0.5, 0, TAU); c.fill();
        return;
      }
      if (shown[i] || (E.lv.cover[i] === TH.ROCK && rocksGone)) {
        c.fillStyle = hex; rr(c, x + o, y + o, w, w, rad); c.fill();
        c.fillStyle = 'rgba(255,255,255,.28)'; rr(c, x + o + t * 0.14, y + o + t * 0.1, w - t * 0.3, t * 0.13, 2); c.fill();
        c.fillStyle = 'rgba(0,0,0,.12)'; c.fillRect(x + o + 2, y + o + w - t * 0.1, w - 4, t * 0.08);
        return;
      }
      if (cov === TH.CRATE) {
        c.fillStyle = '#B07A45'; rr(c, x + o, y + o, w, w, rad * 0.6); c.fill();
        c.strokeStyle = '#7E5228'; c.lineWidth = Math.max(1, t * 0.09);
        c.beginPath(); c.moveTo(x + o + w * 0.18, y + o + w * 0.18); c.lineTo(x + o + w * 0.82, y + o + w * 0.82); c.moveTo(x + o + w * 0.82, y + o + w * 0.18); c.lineTo(x + o + w * 0.18, y + o + w * 0.82); c.stroke();
        c.strokeRect(x + o + 1, y + o + 1, w - 2, w - 2);
        c.fillStyle = C.X.hex; c.beginPath(); c.arc(x + t / 2, y + t / 2, t * 0.16, 0, TAU); c.fill();
        return;
      }
      c.fillStyle = mixHex('#BFC5D0', hex, 0.64); rr(c, x + 1, y + 1, t - 2, t - 2, rad); c.fill();
      c.fillStyle = 'rgba(255,255,255,.18)'; rr(c, x + 2, y + 2, t - 4, (t - 4) * 0.45, rad); c.fill();
      if (cov === TH.ICE) {
        c.fillStyle = 'rgba(232,248,255,.78)'; rr(c, x + 1, y + 1, t - 2, t - 2, rad); c.fill();
        c.strokeStyle = '#9FD6F2'; c.lineWidth = Math.max(1, t * 0.07); rr(c, x + 1.5, y + 1.5, t - 3, t - 3, rad); c.stroke();
        c.strokeStyle = 'rgba(255,255,255,.95)'; c.beginPath(); c.moveTo(x + t * 0.25, y + t * 0.62); c.lineTo(x + t * 0.55, y + t * 0.28); c.moveTo(x + t * 0.45, y + t * 0.76); c.lineTo(x + t * 0.72, y + t * 0.46); c.stroke();
      }
      if (symbols && cov !== TH.CRATE) { c.fillStyle = shade(hex, -0.3); c.textAlign = 'center'; c.textBaseline = 'middle'; c.font = '700 ' + Math.floor(t * 0.5) + 'px system-ui'; c.fillText(C[g[i]].sym, x + t / 2, y + t / 2 + 1); }
    }
    function cacheTile(i) {
      const N = E.N, t = L.t, x = (i % N) * t, y = Math.floor(i / N) * t;
      cctx.clearRect(x - 0.5, y - 0.5, t + 1, t + 1); drawTile(cctx, i, x, y, t, 1);
    }
    function rebuildCache() {
      const N = E.N, sz = N * L.t;
      if (!cache) { cache = document.createElement('canvas'); cctx = cache.getContext('2d'); }
      cache.width = Math.max(1, Math.ceil(sz * dpr)); cache.height = cache.width;
      cctx.setTransform(dpr, 0, 0, dpr, 0, 0); cctx.clearRect(0, 0, sz, sz);
      for (let i = 0; i < N * N; i++) drawTile(cctx, i, (i % N) * L.t, Math.floor(i / N) * L.t, L.t, 1);
      cacheDirty = false;
    }
    function startPop(i, delay) { pop[i] = 1 + (delay || 0) * 4; popping.add(i); }
    function celebrate() {
      const N = E.N; rocksGone = true; cacheDirty = true;
      for (let i = 0; i < N * N; i++) startPop(i, ((i % N) + Math.floor(i / N)) / (2 * N) * 0.9);
    }

    /* ---------------- boats ---------------- */
    function drawBoat(x, y, sc, b, o) {
      o = o || {};
      const col = b.c === '*' ? '#ffffff' : C[b.c].hex;
      ctx.save(); ctx.translate(x, y); ctx.scale(sc, sc);
      if (o.alpha != null) ctx.globalAlpha = o.alpha;
      if (o.glow) { ctx.shadowColor = 'rgba(255,240,150,.95)'; ctx.shadowBlur = 26; }
      ctx.fillStyle = 'rgba(0,40,70,.16)'; ctx.beginPath(); ctx.ellipse(0, 26, 48, 8, 0, 0, TAU); ctx.fill();
      ctx.shadowBlur = 0;
      if (b.pot) {
        // raft with a paint pot that has to be mixed
        ctx.fillStyle = '#B98450'; rr(ctx, -44, 8, 88, 16, 6); ctx.fill();
        ctx.fillStyle = '#A37040'; for (let i = -30; i <= 30; i += 20) ctx.fillRect(i, 8, 3, 16);
        ctx.fillStyle = shade(col, -0.25); ctx.beginPath(); ctx.ellipse(0, -10, 34, 26, 0, 0, TAU); ctx.fill();
        ctx.fillStyle = col; ctx.beginPath(); ctx.ellipse(0, -13, 32, 23, 0, 0, TAU); ctx.fill();
        ctx.fillStyle = shade(col, 0.45); ctx.beginPath(); ctx.ellipse(-12, -24, 10, 5, -0.4, 0, TAU); ctx.fill();
        ctx.fillStyle = '#fff'; rr(ctx, -22, -46, 44, 14, 7); ctx.fill();
        ctx.fillStyle = '#4D5670'; ctx.font = '900 11px system-ui,sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(tr('MIX'), 0, -38.5);
      } else {
        const hullTop = -4;
        if (b.c === '*') {
          const g = ctx.createLinearGradient(-56, 0, 56, 0); RAINBOW.forEach((c, i) => g.addColorStop(i / 5, c)); ctx.fillStyle = g;
        } else ctx.fillStyle = col;
        const sk = b.c === '*' ? 'classic' : skin;
        ctx.beginPath();
        if (sk === 'tug') { rr(ctx, -54, hullTop, 108, 30, 14); }
        else if (sk === 'duck') { ctx.moveTo(-56, hullTop); ctx.quadraticCurveTo(0, hullTop + 8, 60, hullTop - 14); ctx.lineTo(42, 26); ctx.lineTo(-40, 26); ctx.quadraticCurveTo(-58, 14, -56, hullTop); }
        else if (sk === 'sail') { ctx.moveTo(-60, hullTop - 6); ctx.lineTo(60, hullTop - 6); ctx.lineTo(30, 26); ctx.lineTo(-30, 26); }
        else { ctx.moveTo(-56, hullTop); ctx.lineTo(56, hullTop); ctx.lineTo(40, 26); ctx.lineTo(-40, 26); }
        ctx.closePath(); ctx.fill();
        if (sk === 'gold') { ctx.strokeStyle = '#F5C02E'; ctx.lineWidth = 4; ctx.stroke(); ctx.fillStyle = '#F5C02E'; for (let q = -36; q <= 36; q += 18) { ctx.beginPath(); ctx.arc(q, 6, 3, 0, TAU); ctx.fill(); } }
        if (sk === 'duck') { ctx.fillStyle = '#F5C02E'; ctx.beginPath(); ctx.moveTo(60, hullTop - 14); ctx.lineTo(72, hullTop - 10); ctx.lineTo(58, hullTop - 6); ctx.fill(); }
        ctx.fillStyle = 'rgba(0,0,0,.22)'; ctx.beginPath(); ctx.moveTo(-46, 13); ctx.lineTo(46, 13); ctx.lineTo(40, 26); ctx.lineTo(-40, 26); ctx.closePath(); ctx.fill();
        ctx.fillStyle = 'rgba(255,255,255,.75)'; ctx.fillRect(-56, hullTop - 1, 112, 4);
        if (sk === 'sail') { // a tall triangle sail
          ctx.fillStyle = '#FAFAFC'; ctx.beginPath(); ctx.moveTo(-4, -78); ctx.lineTo(40, -8); ctx.lineTo(-4, -8); ctx.closePath(); ctx.fill();
          ctx.fillStyle = shade(col, 0.35); ctx.beginPath(); ctx.moveTo(-8, -66); ctx.lineTo(-36, -8); ctx.lineTo(-8, -8); ctx.closePath(); ctx.fill();
        } else if (sk === 'tug') { ctx.fillStyle = '#FAFAFC'; rr(ctx, -26, -40, 52, 36, 8); ctx.fill(); ctx.fillStyle = '#2C3145'; rr(ctx, 12, -62, 12, 24, 3); ctx.fill(); }
        else { ctx.fillStyle = '#FAFAFC'; ctx.beginPath(); ctx.moveTo(-26, -50); ctx.lineTo(26, -50); ctx.lineTo(21, -4); ctx.lineTo(-21, -4); ctx.closePath(); ctx.fill(); }
        if (sk === 'classic' || sk === 'gold' || sk === 'duck') {
          ctx.fillStyle = b.c === '*' ? '#F5C02E' : col; ctx.strokeStyle = '#FAFAFC'; ctx.lineWidth = 3;
          ctx.beginPath(); ctx.ellipse(0, -50, 26, 9, 0, 0, TAU); ctx.fill(); ctx.stroke();
          ctx.fillStyle = b.c === '*' ? '#8E5BD6' : col; rr(ctx, 6, -48, 7, 16, 3.5); ctx.fill();
        }
        if (b.c === 'X') { // key emblem on the hull
          ctx.strokeStyle = '#fff'; ctx.lineWidth = 4; ctx.beginPath(); ctx.arc(-24, 10, 7, 0, TAU); ctx.moveTo(-17, 10); ctx.lineTo(22, 10); ctx.moveTo(14, 10); ctx.lineTo(14, 18); ctx.moveTo(22, 10); ctx.lineTo(22, 18); ctx.stroke();
        }
      }
      // number
      const ny = b.pot ? -8 : -29;
      ctx.fillStyle = '#2C3145'; ctx.beginPath(); ctx.arc(0, ny, 16, 0, TAU); ctx.fill();
      ctx.fillStyle = '#fff'; ctx.font = '900 20px system-ui,sans-serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText(b.c === '*' ? '✦' : String(b.p), 0, ny + 1);
      if (symbols && b.c !== '*' && C[b.c]) {
        ctx.fillStyle = '#fff'; ctx.beginPath(); ctx.arc(34, -40, 13, 0, TAU); ctx.fill();
        ctx.fillStyle = shade(col, -0.35); ctx.font = '900 15px system-ui,sans-serif'; ctx.fillText(C[b.c].sym, 34, -39);
      }
      if (b.c === '*' && b.p) { ctx.fillStyle = '#2C3145'; ctx.font = '900 13px system-ui'; ctx.fillText(b.p, 0, 18); }
      ctx.restore();
    }

    /* ---------------- frame ---------------- */
    function draw(dt) {
      time += dt;
      if (!E || !L) return;
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      ctx.clearRect(0, 0, W, H);
      hits = [];
      const N = E.N, s = E.s;
      // rim + water
      ctx.save(); ctx.shadowColor = 'rgba(60,40,10,.25)'; ctx.shadowBlur = 16; ctx.shadowOffsetY = 6;
      ctx.fillStyle = theme.rim; rr(ctx, L.ox - 6, L.oy - 2, L.S + 12, L.S + 12, 30); ctx.fill(); ctx.restore();
      const wg = ctx.createLinearGradient(0, L.oy, 0, L.oy + L.S); wg.addColorStop(0, theme.w1); wg.addColorStop(1, theme.w2);
      ctx.fillStyle = wg; rr(ctx, L.ox, L.oy, L.S, L.S, 26); ctx.fill();
      ctx.strokeStyle = 'rgba(255,255,255,.45)'; ctx.lineWidth = 2;
      const per = L.S * 4;
      for (let i = 0; i < 26; i++) {
        const d = ((i / 26) * per + time * 22) % per; let x, y;
        if (d < L.S) { x = L.ox + d; y = L.oy + L.cw * 0.3; } else if (d < 2 * L.S) { x = L.ox + L.S - L.cw * 0.3; y = L.oy + d - L.S; }
        else if (d < 3 * L.S) { x = L.ox + 3 * L.S - d; y = L.oy + L.S - L.cw * 0.3; } else { x = L.ox + L.cw * 0.3; y = L.oy + 4 * L.S - d; }
        ctx.beginPath(); ctx.arc(x, y, 5, Math.PI * 1.1, Math.PI * 1.9); ctx.stroke();
      }
      // frame
      const fx = L.ox + L.cw, fy = L.oy + L.cw, fsz = L.S - 2 * L.cw;
      ctx.fillStyle = theme.frame; rr(ctx, fx - 3, fy - 3, fsz + 6, fsz + 6, 14); ctx.fill();
      ctx.fillStyle = '#6E5A4A'; rr(ctx, fx, fy, fsz, fsz, 12); ctx.fill();
      // tiles
      if (cacheDirty) rebuildCache();
      ctx.drawImage(cache, L.tx, L.ty, N * L.t, N * L.t);
      for (const i of popping) {
        pop[i] -= dt * 4;
        if (pop[i] <= 0) { popping.delete(i); pop[i] = 0; continue; }
        if (pop[i] > 1) continue;
        const sc = 1 + 0.16 * Math.sin(pop[i] * Math.PI);
        drawTile(ctx, i, L.tx + (i % N) * L.t, L.ty + Math.floor(i / N) * L.t, L.t, sc);
      }
      ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      if (aim) { // power targeting: show the tiles it would paint
        const at = aimAt >= 0 ? aimAt : Math.floor(N / 2) * N + Math.floor(N / 2);
        const tiles = E.powerTiles(aim, at), pulse = 0.55 + 0.25 * Math.sin(time * 8);
        ctx.fillStyle = 'rgba(20,30,50,.28)'; ctx.fillRect(L.tx, L.ty, N * L.t, N * L.t);
        ctx.strokeStyle = 'rgba(255,240,150,' + pulse + ')'; ctx.lineWidth = 3; ctx.fillStyle = 'rgba(255,240,150,.35)';
        for (const i of tiles) { rr(ctx, L.tx + (i % N) * L.t + 1, L.ty + Math.floor(i / N) * L.t + 1, L.t - 2, L.t - 2, 4); ctx.fill(); ctx.stroke(); }
        ctx.fillStyle = '#2C3145'; rr(ctx, W / 2 - 110, L.oy + L.S - L.cw - 34, 220, 28, 14); ctx.fill();
        ctx.fillStyle = '#fff'; ctx.font = '800 13px system-ui'; ctx.fillText(tr('Tap the picture to aim'), W / 2, L.oy + L.S - L.cw - 20);
      }
      for (let i = rings.length - 1; i >= 0; i--) {
        const r = rings[i]; r.t += dt; if (r.t > 0.6) { rings.splice(i, 1); continue; }
        ctx.strokeStyle = 'rgba(255,220,120,' + (1 - r.t / 0.6) + ')'; ctx.lineWidth = 6; ctx.beginPath(); ctx.arc(r.x, r.y, 10 + r.t * r.r, 0, TAU); ctx.stroke();
      }
      // canal boats
      for (const b of s.canal) {
        let p = canalPos(Math.max(0, b.s));
        const lf = launches[b.id];
        if (lf) { lf.t += dt; const f = Math.min(1, lf.t / 0.28); const e = 1 - (1 - f) * (1 - f); p = [lf.x + (p[0] - lf.x) * e, lf.y + (p[1] - lf.y) * e]; if (f >= 1) delete launches[b.id]; }
        if (b.s < 0) continue;
        drawBoat(p[0], p[1] + Math.sin(time * 6 + b.id) * 1.5, L.cw / 62, b);
      }
      // shots in flight
      for (let i = shots.length - 1; i >= 0; i--) {
        const sh = shots[i]; sh.t += dt; const f = Math.min(1, sh.t / 0.2);
        const x = sh.x0 + (sh.x1 - sh.x0) * f, y = sh.y0 + (sh.y1 - sh.y0) * f - Math.sin(f * Math.PI) * 18;
        ctx.fillStyle = sh.hex; ctx.beginPath(); ctx.arc(x, y, Math.max(3, L.t * 0.22), 0, TAU); ctx.fill();
        if (f >= 1) {
          shots.splice(i, 1);
          if (sh.kind === 'ice' || sh.kind === 'crate') shownCover[sh.idx] = 0; else shown[sh.idx] = 1;
          cacheTile(sh.idx); startPop(sh.idx);
          const bits = sh.kind === 'ice' ? '#E8F8FF' : sh.kind === 'crate' ? '#B07A45' : sh.hex;
          for (let k = 0; k < (sh.kind && sh.kind !== 'paint' ? 10 : 6); k++) parts.push({ x: sh.x1, y: sh.y1, vx: (Math.random() - 0.5) * 160, vy: (Math.random() - 0.8) * 160, life: 0.45, hex: bits, r: 2 + Math.random() * 3 });
          hooks.onLand && hooks.onLand(sh.kind);
        }
      }
      // progress
      const pr = E.progress();
      ctx.fillStyle = '#fff'; rr(ctx, 24, L.py, W - 48, 18, 9); ctx.fill();
      ctx.fillStyle = '#F5862A'; rr(ctx, 27, L.py + 3, Math.max(12, (W - 54) * pr), 12, 6); ctx.fill();
      ctx.fillStyle = '#3A3F55'; ctx.font = '900 12px system-ui'; ctx.fillText(Math.round(pr * 100) + '% ' + tr('PAINTED'), W / 2, L.py + 9.5);
      if (E.s.combo >= 2) { ctx.fillStyle = '#E8484A'; rr(ctx, W - 92, L.py - 2, 68, 22, 11); ctx.fill(); ctx.fillStyle = '#fff'; ctx.font = '900 12px system-ui'; ctx.fillText(tr('COMBO') + ' ×' + E.s.combo, W - 58, L.py + 9.5); }
      const tl = E.timeLeft();
      if (tl != null) {
        const low = tl < 10; ctx.fillStyle = low ? '#E8484A' : '#2C3145'; rr(ctx, 24, L.py - 2, 64, 22, 11); ctx.fill();
        ctx.fillStyle = '#fff'; ctx.font = '900 12px system-ui'; ctx.fillText('⏱ ' + Math.ceil(tl) + 's', 56, L.py + 9.5);
      }
      // mix guide
      const gy = L.py + 30; let gx = W / 2 - 132;
      [['R', 'Y', 'O'], ['Y', 'B', 'G'], ['R', 'B', 'P']].forEach((m) => {
        ctx.fillStyle = 'rgba(255,255,255,.85)'; rr(ctx, gx - 4, gy - 10, 84, 20, 10); ctx.fill();
        [m[0], '+', m[1], '=', m[2]].forEach((c, j) => {
          const cx = gx + 7 + j * 17;
          if (C[c]) { ctx.fillStyle = C[c].hex; ctx.beginPath(); ctx.arc(cx, gy, 6.5, 0, TAU); ctx.fill(); }
          else { ctx.fillStyle = '#4D5670'; ctx.font = '900 12px system-ui'; ctx.fillText(c, cx, gy + 1); }
        });
        gx += 92;
      });
      // harbor
      const hx0 = 12, hw = W - 24;
      ctx.save(); ctx.shadowColor = 'rgba(60,40,10,.25)'; ctx.shadowBlur = 10; ctx.shadowOffsetY = 4;
      ctx.fillStyle = theme.deck; rr(ctx, hx0, L.hy, hw, L.hh + 10, 18); ctx.fill(); ctx.restore();
      ctx.strokeStyle = 'rgba(0,0,0,.08)'; ctx.lineWidth = 2; for (let y = L.hy + 12; y < L.hy + L.hh; y += 14) { ctx.beginPath(); ctx.moveTo(hx0 + 8, y); ctx.lineTo(hx0 + hw - 8, y); ctx.stroke(); }
      const nslots = L.slots;
      for (let i = 0; i < nslots; i++) {
        const [cx, cy] = slotCenter(i), w = L.sw, h = L.hh - 6;
        if (i >= s.harbor.length) {
          ctx.fillStyle = '#6B5B4E'; rr(ctx, cx - w / 2, cy - h / 2, w, h, 12); ctx.fill();
          ctx.fillStyle = '#fff'; ctx.font = '900 18px system-ui'; ctx.fillText('+1', cx, cy - 8);
          ctx.fillStyle = '#46B866'; rr(ctx, cx - w * 0.36, cy + 6, w * 0.72, 18, 9); ctx.fill();
          ctx.fillStyle = '#fff'; ctx.font = '900 10px system-ui'; ctx.fillText('▶ ' + tr('AD'), cx, cy + 15.5);
          hits.push({ kind: 'adddock', x: cx - w / 2, y: cy - h / 2, w, h });
          continue;
        }
        ctx.fillStyle = '#8FCFEA'; rr(ctx, cx - w / 2, cy - h / 2, w, h, 12); ctx.fill();
        ctx.strokeStyle = '#FFF4E0'; ctx.lineWidth = 3; ctx.stroke();
        const b = s.harbor[i];
        if (b && !(drag && drag.moved && drag.src.t === 'dock' && drag.src.i === i) && !flyers.some((f) => f.id === b.id)) {
          const isHl = hl && hl.srcs.some((x) => x.t === 'dock' && x.i === i);
          const sk = shakes[b.id] ? Math.sin(time * 60) * 4 * shakes[b.id] : 0;
          drawBoat(cx + sk, cy + 12, Math.min(w / 124, h / 80), b, { glow: isHl });
        }
        hits.push({ kind: 'src', src: { t: 'dock', i }, x: cx - w / 2, y: cy - h / 2, w, h });
      }
      ctx.fillStyle = '#8A5E36'; rr(ctx, W / 2 - 52, L.hy - 11, 104, 20, 10); ctx.fill();
      ctx.fillStyle = '#FFE9C9'; ctx.font = '900 11px system-ui'; ctx.fillText(tr('HARBOR') + '  ' + s.harbor.filter(Boolean).length + '/' + s.harbor.length, W / 2, L.hy - 0.5);
      // lanes
      for (let i = 0; i < L.lanes; i++) {
        const x = laneX(i), lane = s.lanes[i];
        ctx.fillStyle = 'rgba(255,255,255,.5)'; rr(ctx, x - L.lw / 2, L.ly, L.lw, L.lh, 18); ctx.fill();
        for (let k = Math.min(1, lane.length - 1); k >= 0; k--) {
          if (k === 0 && drag && drag.moved && drag.src.t === 'lane' && drag.src.i === i) continue;
          const [bx, by] = laneBoatPos(i, k), sc = laneScale(k);
          const isHl = k === 0 && hl && hl.srcs.some((q) => q.t === 'lane' && q.i === i);
          const b = lane[k]; const sk = k === 0 && shakes[b.id] ? Math.sin(time * 60) * 4 * shakes[b.id] : 0;
          drawBoat(bx + sk, by, sc, b, { glow: isHl, alpha: k === 0 ? 1 : 0.85 });
        }
        if (lane.length > 2) { ctx.fillStyle = '#fff'; rr(ctx, x + L.lw / 2 - 30, L.ly + L.lh - 26, 26, 20, 10); ctx.fill(); ctx.fillStyle = '#7A8499'; ctx.font = '900 12px system-ui'; ctx.fillText('+' + (lane.length - 2), x + L.lw / 2 - 17, L.ly + L.lh - 15.5); }
        if (!lane.length) { ctx.fillStyle = 'rgba(122,132,153,.6)'; ctx.font = '800 12px system-ui'; ctx.fillText(tr('empty'), x, L.ly + L.lh / 2); }
        if (lane.length) hits.push({ kind: 'src', src: { t: 'lane', i }, x: x - L.lw / 2, y: L.ly, w: L.lw, h: L.lh * 0.62 });
      }
      for (const k in shakes) { shakes[k] -= dt * 3; if (shakes[k] <= 0) delete shakes[k]; }
      if (hl && time > hl.until) hl = null;
      // dock flyers
      for (let i = flyers.length - 1; i >= 0; i--) {
        const f = flyers[i]; f.t += dt; const u = Math.min(1, f.t / 0.35), e = u * (2 - u);
        const [tx2, ty2] = f.to ? f.to : [f.x, f.y - 30];
        const x = f.x + (tx2 - f.x) * e, y = f.y + (ty2 - f.y) * e - Math.sin(u * Math.PI) * 30;
        drawBoat(x, y, (L.cw / 62) + ((L.sw / 128) - (L.cw / 62)) * e, f.b, { alpha: f.to ? 1 : 1 - u });
        if (u >= 1) flyers.splice(i, 1);
      }
      // particles
      for (let i = parts.length - 1; i >= 0; i--) {
        const p = parts[i]; p.life -= dt; if (p.life <= 0) { parts.splice(i, 1); continue; }
        p.vy += 380 * dt; p.x += p.vx * dt; p.y += p.vy * dt;
        ctx.globalAlpha = Math.min(1, p.life * 3); ctx.fillStyle = p.hex; ctx.beginPath(); ctx.arc(p.x, p.y, p.r, 0, TAU); ctx.fill(); ctx.globalAlpha = 1;
      }
      for (let i = floaters.length - 1; i >= 0; i--) {
        const f = floaters[i]; f.t += dt; if (f.t > 1.1) { floaters.splice(i, 1); continue; }
        ctx.globalAlpha = 1 - f.t / 1.1; ctx.font = '900 ' + f.size + 'px system-ui'; ctx.lineWidth = 5; ctx.strokeStyle = '#fff'; ctx.strokeText(f.text, f.x, f.y - f.t * 40);
        ctx.fillStyle = f.hex; ctx.fillText(f.text, f.x, f.y - f.t * 40); ctx.globalAlpha = 1;
      }
      // drag ghost
      if (drag && drag.moved) {
        const b = E.boatAt(drag.src);
        if (b) {
          drawBoat(drag.x, drag.y - 20, L.sw / 110, b, { alpha: 0.95 });
          const tg = hitAt(drag.x, drag.y);
          if (tg && tg.kind === 'src' && !(tg.src.t === drag.src.t && tg.src.i === drag.src.i)) {
            const tb = E.boatAt(tg.src);
            if (tb) { ctx.strokeStyle = E.canMix(b, tb) ? '#46B866' : '#E8484A'; ctx.lineWidth = 4; rr(ctx, tg.x, tg.y, tg.w, tg.h, 12); ctx.stroke(); }
          }
        }
      }
    }

    /* ---------------- events from the rules ---------------- */
    function onEvents(evs) {
      for (const e of evs) {
        if (e.t === 'shot') {
          const b = E.s.canal.find((x) => x.id === e.boat);
          const p = b ? canalPos(b.s) : L.pts[e.k], [x1, y1] = tileCenter(e.idx);
          shots.push({ x0: p[0], y0: p[1] - 8, x1, y1, t: 0, idx: e.idx, kind: e.kind, hex: e.kind === 'crate' ? C.X.hex : C[E.lv.grid[e.idx]].hex });
        } else if (e.t === 'dock') {
          const b = E.s.harbor[e.slot];
          flyers.push({ id: b.id, b: Object.assign({}, b), x: L.pts[0][0], y: L.pts[0][1], to: slotCenter(e.slot), t: 0 });
        } else if (e.t === 'empty') {
          const p = L.pts[0];
          flyers.push({ id: -1, b: { c: e.c, p: 0 }, x: p[0], y: p[1], t: 0 });
          for (let k = 0; k < 10; k++) parts.push({ x: p[0], y: p[1], vx: (Math.random() - 0.5) * 220, vy: -Math.random() * 220, life: 0.6, hex: k % 2 ? '#FFD84D' : '#fff', r: 2 + Math.random() * 3 });
        }
      }
    }
    function noteLaunch(src, id) { const [x, y] = srcPos(src); launches[id] = { x, y, t: 0 }; }
    function shake(src) { const b = E.boatAt(src); if (b) shakes[b.id] = 1; }
    function burst(src, hex, text) {
      const [x, y] = srcPos(src);
      for (let k = 0; k < 16; k++) parts.push({ x, y, vx: (Math.random() - 0.5) * 260, vy: -Math.random() * 260, life: 0.7, hex: k % 3 ? hex : '#fff', r: 2 + Math.random() * 4 });
      if (text) floaters.push({ x, y: y - 40, text, hex, size: 22, t: 0 });
    }
    function float(text, hex, size) { floaters.push({ x: W / 2, y: L.oy + L.S * 0.42, text, hex: hex || '#F5862A', size: size || 30, t: 0 }); }
    function highlight(srcs, sec) { hl = { srcs, until: time + (sec || 3) }; }

    /* ---------------- input ---------------- */
    function hitAt(x, y) { for (let i = hits.length - 1; i >= 0; i--) { const h = hits[i]; if (x >= h.x && x <= h.x + h.w && y >= h.y && y <= h.y + h.h) return h; } return null; }
    function tileAt(x, y) { if (!L) return -1; const N = E.N, cx = Math.floor((x - L.tx) / L.t), cy = Math.floor((y - L.ty) / L.t); return cx >= 0 && cy >= 0 && cx < N && cy < N ? cy * N + cx : -1; }
    // a power boat lands: the tiles pop at once with sparks
    function blast(tiles, kind) {
      const N = E.N;
      for (const i of tiles) { shown[i] = 1; shownCover[i] = 0; cacheTile(i); const [x, y] = tileCenter(i); startPop(i, Math.random() * 0.15); for (let k = 0; k < 4; k++) parts.push({ x, y, vx: (Math.random() - 0.5) * 240, vy: -Math.random() * 240, life: 0.6, hex: C[E.lv.grid[i]].hex, r: 2 + Math.random() * 3 }); }
      const c = tiles.length ? tileCenter(tiles[Math.floor(tiles.length / 2)]) : [W / 2, L.oy + L.S / 2];
      rings.push({ x: c[0], y: c[1], t: 0, r: kind === 'row' ? N * L.t : 4 * L.t });
      if (E.s.status === 'won') celebrate();
    }
    function pt(e) { const r = canvas.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; }
    canvas.addEventListener('pointerdown', (e) => {
      if (!E) return; const [x, y] = pt(e);
      hooks.onAnyTouch && hooks.onAnyTouch();
      if (aim) { const i = tileAt(x, y); if (i >= 0) { aimAt = i; hooks.onAim && hooks.onAim(aim, i); } else hooks.onAimCancel && hooks.onAimCancel(); return; }
      const h = hitAt(x, y);
      if (!h) return;
      if (h.kind === 'adddock') { hooks.onAddDock && hooks.onAddDock(); return; }
      if (!E.boatAt(h.src)) return;
      drag = { src: h.src, x0: x, y0: y, x, y, moved: false };
      try { canvas.setPointerCapture(e.pointerId); } catch (_) { /* fine */ }
    });
    canvas.addEventListener('pointermove', (e) => {
      if (aim) { const [x, y] = pt(e); const i = tileAt(x, y); if (i >= 0) aimAt = i; return; }
      if (!drag) return; const [x, y] = pt(e); drag.x = x; drag.y = y;
      if (!drag.moved && Math.hypot(x - drag.x0, y - drag.y0) > 14) drag.moved = true;
    });
    function up(e, cancel) {
      if (!drag) return; const d = drag; drag = null;
      if (cancel) return;
      if (!d.moved) { hooks.onTap(d.src); return; }
      const h = hitAt(d.x, d.y);
      if (h && h.kind === 'src' && !(h.src.t === d.src.t && h.src.i === d.src.i)) hooks.onDrop(d.src, h.src);
    }
    canvas.addEventListener('pointerup', (e) => up(e, false));
    canvas.addEventListener('pointercancel', (e) => up(e, true));

    return { setEngine, syncTiles, resize, draw, onEvents, noteLaunch, shake, burst, highlight, setSymbols(v) { symbols = !!v; cacheDirty = true; }, float, celebrate, layoutInfo() { return L; }, srcPos, flyCount() { return shots.length + flyers.length; },
      setAim(k) { aim = k || null; aimAt = -1; }, aiming() { return aim; }, blast,
      setTheme(k) { theme = THEMES[k] || THEMES.sunny; }, setSkin(k) { skin = SKINS.indexOf(k) >= 0 ? k : 'classic'; }, drawBoatAt(c2, x, y, sc, b, sk) { const o = ctx, os = skin; ctx = c2; skin = sk || skin; try { drawBoat(x, y, sc, b); } finally { ctx = o; skin = os; } } };
  }

  /* small picture renderer for the museum and the win card */
  function drawPicture(canvas, grid, N, painted) {
    const c = canvas.getContext('2d'), s = canvas.width / N;
    for (let i = 0; i < N * N; i++) {
      c.fillStyle = (!painted || painted[i]) ? C[grid[i]].hex : '#E2E5EC';
      c.fillRect((i % N) * s, Math.floor(i / N) * s, Math.ceil(s), Math.ceil(s));
    }
  }

  window.TintView = View;
  window.drawPicture = drawPicture;
})();
