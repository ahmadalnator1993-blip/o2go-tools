// Renders the season hub, gems, heroes, daily letters, balloon flight and rainbow slipper.
// Usage: node shop.mjs <path to index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'out', 'p16'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [];
async function open(name, seed) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(name + ': ' + e.message));
  await p.setViewport({ width: 390, height: 780, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(seed => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify('ar')); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    for (const [k, v] of Object.entries(seed || {})) localStorage.setItem(k, JSON.stringify(v));
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
    window.requestAnimationFrame = () => 0;
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v; let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { return new R(Object.assign({}, o, { preserveDrawingBuffer: true })); }; } });
    } });
  }, seed);
  await p.goto(page, { waitUntil: 'load', timeout: 60000 });
  await wait(800);
  await p.evaluate(() => { const g = document.getElementById('genS'); if (g && g.style.display === 'flex') document.getElementById('genX').click(); __ihrab.step(1 / 30, 2); });
  return p;
}
const shot = async (p, n) => { await wait(250); await p.screenshot({ path: `${out}/${n}.png` }); };
const rich = { ihrab_wallet: 5200, ihrab_inv: { rev: 1, hs: 2, ex: 1, gex: 1, wh: 1, x2: 0 }, ihrab_up: { shoes: 3, ride: 2, magnet: 1, exc: 1, dad: 0, pil: 1, cmul: 1, food: 0, air: 0, scout: 0 } };
async function scene(name, seed, fn) { let p; try { p = await open(name, seed); await fn(p); } catch (e) { errors.push(name + ': ' + e.message); } if (p) await p.close(); }


const rich16 = Object.assign({}, rich, { ihrab_gems: 42, ihrab_best: 2400 });
await scene('menu16', rich16, async p => { await shot(p, '01-menu-gems-season'); });
await scene('hub', rich16, async p => {
  await p.evaluate(() => { const X = __ihrab16; X.passS().xp = 260; document.getElementById('evB').click(); });
  await shot(p, '02-hub-top');
  for (const [n, y] of [['02-hub-city', 420], ['02-hub-pass', 820], ['02-hub-pass2', 1600], ['02-hub-end', 9999]]) {
    await p.evaluate(y => { const l = document.querySelector('#genS .mc'); l.scrollTop = y; }, y); await shot(p, n);
  }
});
await scene('gemshop', rich16, async p => {
  await p.evaluate(() => { document.getElementById('shopB1').click(); const g = document.querySelector('[data-gx]'); if (g) g.scrollIntoView(); });
  await shot(p, '03-gem-shop');
});
await scene('heroes', rich16, async p => {
  await p.evaluate(() => document.getElementById('go').click()); await shot(p, '04-pick-heroes');
  await p.evaluate(() => { document.getElementById('girlB') ? document.getElementById('girlB').click() : __ihrab.setChar('g'); }); await wait(300);
  await p.evaluate(() => { const b = document.querySelector('[data-hero="lulu"]'); if (b) b.click(); }); await wait(500); await shot(p, '04-pick-lulu');
});
const play16 = (name, seed, setup, shots) => scene(name, Object.assign({}, rich16, seed), async p => {
  await p.evaluate(setup);
  for (const [n, steps, fn] of shots) { await p.evaluate((st, f) => { if (f) eval(f); __ihrab.step(1 / 30, st); }, steps, fn || null); await shot(p, n); }
});
await play16('fly', { ihrab_hero: { b: 'sami', g: '', own: ['sami'] } },
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 80; },
  [['05-letter', 18, "__ihrab.pick('lt:'+__ihrab16.ltWord()[__ihrab16.ltState().i], __ihrab.S.lane, -14);"],
   ['06-letter-got', 30, null],
   ['07-balloon-coming', 14, "__ihrab.pick('balloon', __ihrab.S.lane, -12);"],
   ['08-balloon-fly', 40, null], ['09-balloon-air-coins', 40, null]]);
await play16('rainbow', { ihrab_cos: { pets: [], pet: '', sl: ['blue', 'rainbow'], slc: 'rainbow', rd: ['def'], rdc: 'def' } },
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 70; },
  [['10-rainbow-slipper', 5, "__ihrab.throwW(__ihrab.S.lane,'slipper');__ihrab.throwW(0,'slipper');"]]);
await scene('over16', rich16, async p => {
  await p.evaluate(() => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.coins = 146; G.S.score = 1240; G.S.t = 3; G.S.gap = -50; G.step(1 / 30, 1); G.skipCap && G.skipCap(); G.step(1 / 30, 150); });
  await shot(p, '11-over-season-xp');
});
await play16('obst', {},
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 80; G.S.throwT = 99; },
  [['12-car-stand-cart', 6, "__ihrab.spawnOb('car', 0, -16); __ihrab.spawnOb('balloon', 2, -18); __ihrab.spawnOb('termos', 1, -22);"],
   ['13-bus-drum', 30, "__ihrab.spawnOb('bus', 0, -30); __ihrab.spawnOb('musah', 1, -34); __ihrab.spawnOb('pass', 2, -26);"],
   ['14-bus-door', 14, null]]);
await browser.close();
console.log('p16 done', errors);
