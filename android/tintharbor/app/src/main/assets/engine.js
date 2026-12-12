/* Tint Harbor — game rules and state (no drawing here, so it can be tested on its own). */
(function (root) {
  'use strict';
  const TH = root.TH || (typeof require !== 'undefined' ? require('./levels.js') : null);

  const CANAL_CAP = 4;      // boats on the canal at once
  const LAP_SECONDS = 3.6;  // one trip around, whatever the board size
  const DOCKS = 5;
  const FREE_UNDOS = 3;
  const VER = 2;           // saved games from older versions start fresh

  function clone(o) { return JSON.parse(JSON.stringify(o)); }

  function create(id, saved) {
    const lv = TH.build(id);
    const N = lv.spec.N;
    const ok = saved && saved.id === id && saved.ver === VER && saved.painted && saved.painted.length === N * N;
    const s = ok ? saved : {
      id, ver: VER, painted: new Array(N * N).fill(0), cover: lv.cover.slice(), lanes: lv.lanes, harbor: new Array(DOCKS).fill(null),
      canal: [], status: 'play', undos: FREE_UNDOS, nextId: 1000, extraDock: false, snaps: [], moves: 0,
      used: { undo: 0, rain: 0, dock: 0, hint: 0 }, perfect: 0, combo: 0, bestCombo: 0,
    };
    const E = {
      lv, N, P: TH.perim(N), get s() { return s; }, s,
      speed() { return this.P / LAP_SECONDS; },
      work() { return TH.workLeft(N, s.painted, s.cover); },
      progress() { return 1 - this.work() / lv.total; },
      boatAt(src) {
        if (!src) return null;
        if (src.t === 'lane') return s.lanes[src.i] && s.lanes[src.i][0] || null;
        if (src.t === 'dock') return s.harbor[src.i] || null;
        return null;
      },
      canStart() {
        if (s.canal.length >= CANAL_CAP) return 'full';
        if (s.canal.some((b) => b.s < 1.25)) return 'busy';
        return '';
      },
      snap() { const c = clone({ painted: s.painted, cover: s.cover, combo: s.combo, lanes: s.lanes, harbor: s.harbor, canal: s.canal, nextId: s.nextId, moves: s.moves }); s.snaps.push(c); if (s.snaps.length > 30) s.snaps.shift(); },
      take(src) {
        if (src.t === 'lane') return s.lanes[src.i].shift();
        const b = s.harbor[src.i]; s.harbor[src.i] = null; return b;
      },
      launch(src) {
        if (s.status !== 'play') return 'over';
        const b = this.boatAt(src); if (!b) return 'none';
        if (b.pot) {
          if (src.t === 'dock') return 'pot';
          const slot = s.harbor.indexOf(null); if (slot < 0) return 'harborfull';
          this.snap(); this.take(src); s.harbor[slot] = { id: b.id, c: b.c, p: b.p, pot: true }; s.moves++;
          return 'parked:' + slot;
        }
        const why = this.canStart(); if (why) return why;
        this.snap();
        this.take(src);
        s.canal.push({ id: b.id, c: b.c, p: b.p, s: 0 });
        s.moves++;
        return '';
      },
      // booster: a rainbow boat paints any colour it can see
      rainbow() {
        if (s.status === 'won') return 'over';
        const b = { id: s.nextId++, c: '*', p: Math.min(10, this.work()) };
        s.used.rain++;
        if (s.status === 'lost') { s.status = 'play'; if (s.pendingDock) { const pd = s.pendingDock; s.pendingDock = null; if (this.dock(pd) < 0) { s.status = 'lost'; return 'harborfull'; } } }
        const why = this.canStart(); if (why === 'full') return why;
        this.snap();
        s.canal.push({ id: b.id, c: b.c, p: b.p, s: why === 'busy' ? -1.4 : 0 });
        return '';
      },
      canMix(a, b) {
        if (!a || !b || a === b || !a.pot || !b.pot) return false;
        return !!TH.mixOf(a.c, b.c);
      },
      mix(srcA, srcB) {
        if (s.status !== 'play') return 'over';
        const a = this.boatAt(srcA), b = this.boatAt(srcB);
        if (!a || !b || (srcA.t === srcB.t && srcA.i === srcB.i)) return 'none';
        if (!a.pot || !b.pot) return 'notpot';
        const c = TH.mixOf(a.c, b.c); if (!c) return 'nomix';
        this.snap();
        this.take(srcA);
        b.c = c; b.p = a.p + b.p; b.id = s.nextId++; delete b.pot;
        s.moves++;
        return '';
      },
      undo() {
        if (!s.snaps.length) return 'nothing';
        if (s.undos <= 0) return 'noundo';
        const c = s.snaps.pop();
        Object.assign(s, clone(c));
        s.status = 'play'; s.pendingDock = null; s.undos--; s.used.undo++;
        return '';
      },
      addDock() {
        if (s.extraDock) return false;
        s.extraDock = true; s.harbor.push(null); s.used.dock++;
        if (s.status === 'lost' && s.pendingDock) { this.dock(s.pendingDock); s.pendingDock = null; s.status = 'play'; }
        return true;
      },
      dock(b) {
        const i = s.harbor.indexOf(null);
        if (i < 0) return -1;
        s.harbor[i] = { id: b.id, c: b.c, p: b.p };
        return i;
      },
      // advance time; returns events for drawing and sound
      step(dt) {
        const ev = [];
        if (s.status !== 'play') return ev;
        const v = this.speed();
        const order = s.canal.slice().sort((a, b) => b.s - a.s);
        for (const b of order) {
          const s0 = b.s, s1 = s0 + v * dt;
          for (let k = Math.ceil(s0 - 0.5); k + 0.5 <= s1 && k < this.P; k++) {
            if (k + 0.5 <= s0 || b.p <= 0) continue;
            const idx = TH.shot(N, lv.grid, s.painted, k, b.c, s.cover);
            if (idx >= 0) { const kind = TH.hit(s.painted, s.cover, idx); b.p--; ev.push({ t: 'shot', boat: b.id, c: b.c, k, idx, kind }); }
          }
          b.s = s1;
        }
        for (const b of order) {
          if (b.s < this.P) continue;
          s.canal.splice(s.canal.indexOf(b), 1);
          if (b.p <= 0) {
            if (b.c !== '*') { s.perfect++; s.combo++; s.bestCombo = Math.max(s.bestCombo, s.combo); }
            ev.push({ t: 'empty', boat: b.id, c: b.c, combo: s.combo }); continue;
          }
          s.combo = 0;
          const i = this.dock(b);
          if (i >= 0) ev.push({ t: 'dock', boat: b.id, slot: i, c: b.c });
          else { s.status = 'lost'; s.lost = 'harbor'; s.pendingDock = { id: b.id, c: b.c, p: b.p }; ev.push({ t: 'lost', why: 'harbor' }); return ev; }
        }
        if (this.work() === 0) { s.status = 'won'; ev.push({ t: 'won' }); return ev; }
        if (!s.canal.length && this.stuck()) { s.status = 'lost'; s.lost = 'stuck'; ev.push({ t: 'lost', why: 'stuck' }); }
        return ev;
      },
      sources() {
        const out = [];
        s.lanes.forEach((l, i) => { if (l.length) out.push({ t: 'lane', i }); });
        s.harbor.forEach((b, i) => { if (b) out.push({ t: 'dock', i }); });
        return out;
      },
      // how many tiles a boat would paint if sent alone now
      tryLap(b) { if (b.pot) return 0; return TH.lapSim(N, lv.grid, s.painted.slice(), b.c, b.p, s.cover.slice()); },
      stars() { return Math.max(1, 3 - (s.used.undo > 0 ? 1 : 0) - (s.used.rain + s.used.dock > 0 ? 1 : 0)); },
      stuck() {
        const src = this.sources();
        const launchable = src.filter((x) => !this.boatAt(x).pot || (x.t === 'lane' && s.harbor.indexOf(null) >= 0));
        let anyMix = false;
        for (const a of src) for (const b of src) if (this.canMix(this.boatAt(a), this.boatAt(b))) anyMix = true;
        if (anyMix) return false;
        if (!launchable.length) return this.work() > 0;
        if (s.lanes.some((l) => l.length)) return false;
        for (const x of launchable) if (this.tryLap(this.boatAt(x)) > 0) return false;
        return true;
      },
      // best next move: a boat that uses all its paint, else the one that paints most, else a useful mix
      hint() {
        const src = this.sources(); let best = null, bestScore = 0;
        for (const x of src) {
          const b = this.boatAt(x), n = this.tryLap(b);
          const score = n + (n === b.p ? 100 : 0) + (x.t === 'dock' ? 5 : 0);
          if (n > 0 && score > bestScore) { bestScore = score; best = { kind: 'send', a: x }; }
        }
        for (const x of src) for (const y of src) {
          const a = this.boatAt(x), b = this.boatAt(y);
          if (!this.canMix(a, b) || x === y) continue;
          const m = { c: TH.mixOf(a.c, b.c), p: a.p + b.p }, n = this.tryLap(m);
          const score = n + (n === m.p ? 100 : 0) + 3;
          if (n > 0 && score > bestScore) { bestScore = score; best = { kind: 'mix', a: x, b: y }; }
        }
        return best;
      },
      save() { return clone(s); },
    };
    return E;
  }

  const API = { create, CANAL_CAP, LAP_SECONDS, DOCKS, FREE_UNDOS };
  if (typeof module !== 'undefined' && module.exports) module.exports = API; else root.Engine = API;
})(typeof window !== 'undefined' ? window : globalThis);
