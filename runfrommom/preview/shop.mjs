// Renders the new coin store, ad buttons and in-run extras (pets, scout arrows, ride and slipper skins).
// Usage: node shop.mjs <path to index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'out', 'shop'); mkdirSync(out, { recursive: true });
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

await scene('menu', rich, async p => { await shot(p, '01-menu'); });
await scene('shop', rich, async p => {
  await p.evaluate(() => document.getElementById('shopB1').click());
  await shot(p, '02-shop1');
  for (const [i, y] of [[2, 650], [3, 1300], [4, 1950], [5, 2600], [6, 9999]].entries()) {
    await p.evaluate(y => { const l = document.getElementById('shopL'); l.scrollTop = y; }, y[1]); await shot(p, '02-shop' + y[0]);
  }
});
await scene('pick', rich, async p => {
  await p.evaluate(() => { document.getElementById('go').click(); }); await shot(p, '03-pick');
  await p.evaluate(() => { for (const k of ['hs', 'ex']) document.querySelector(`[data-bo="${k}"]`).click(); }); await wait(300); await shot(p, '03-pick-armed');
});
await scene('luck', rich, async p => {
  await p.evaluate(() => document.getElementById('wheelB').click()); await shot(p, '04-luck');
  await p.evaluate(() => document.querySelector('[data-lk]').click()); await wait(1200); await shot(p, '04-luck-spin'); await wait(3000); await shot(p, '04-luck-won');
});
await scene('x2', rich, async p => { await p.evaluate(() => document.getElementById('x2B').click()); await shot(p, '05-x2');
  await p.evaluate(() => { const b = document.querySelector('[data-x2g]'); if (b) b.click(); }); await wait(400); await shot(p, '05-x2-on'); });
await scene('box', rich, async p => { await p.evaluate(() => __ihrab15.openBox(true)); await wait(1300); await shot(p, '06-box'); });
await scene('mis', rich, async p => { await p.evaluate(() => document.getElementById('misB').click()); await shot(p, '07-missions'); });
await scene('look', rich, async p => {
  await p.evaluate(() => { document.getElementById('outB').click(); const c = [...document.querySelectorAll('[data-sel]')].find(e => e.className.includes('lock') || /2$/.test(e.dataset.sel)); if (c) c.click(); });
  await shot(p, '08-outfit-try');
});
await scene('map', rich, async p => { await p.evaluate(() => { document.getElementById('mapB').click(); const n = document.querySelector(`[data-nd="${__ihrab.STG.un}"]`); if (n) n.click(); }); await shot(p, '09-map-unlock'); });
await scene('revive', rich, async p => {
  await p.evaluate(() => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.t = 20; G.S.gap = -50; G.step(1 / 30, 1); }); await shot(p, '10-revive');
});
await scene('over', rich, async p => {
  await p.evaluate(() => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.coins = 146; G.S.t = 3; G.S.gap = -50; G.step(1 / 30, 1); G.skipCap && G.skipCap(); G.step(1 / 30, 150); });
  await shot(p, '11-over');
  await p.evaluate(() => document.getElementById('dblB').click()); await wait(1500); await shot(p, '11-wheel-spin'); await wait(2600); await shot(p, '11-wheel-won');
});
const play = (name, seed, setup, shots) => scene(name, Object.assign({}, rich, seed), async p => {
  await p.evaluate(setup);
  for (const [n, steps, fn] of shots) { await p.evaluate((st, f) => { if (f) eval(f); __ihrab.step(1 / 30, st); }, steps, fn || null); await shot(p, n); }
});
await play('cat', { ihrab_cos: { pets: ['cat'], pet: 'cat', sl: ['blue', 'gold'], slc: 'gold', rd: ['def', 'cart'], rdc: 'cart' }, ihrab_up: Object.assign({}, rich.ihrab_up, { scout: 1 }) },
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 70; },
  [['12-cat-scout', 40, "__ihrab.spawnBarrier('jump',false);__ihrab.spawnBarrier('slide',false);"], ['13-cart', 30, "__ihrab.startRide('skate');"], ['14-gold-slipper', 8, "__ihrab.throwW(__ihrab.S.lane,'slipper');__ihrab.throwW(0,'slipper');"]]);
await play('dog', { ihrab_cos: { pets: ['dog'], pet: 'dog', sl: ['blue', 'crocs'], slc: 'crocs', rd: ['def', 'escoot'], rdc: 'escoot' } },
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 70; },
  [['15-dog', 30, null], ['16-escoot', 30, "__ihrab.startRide('scooter');"], ['17-crocs', 8, "__ihrab.throwW(__ihrab.S.lane,'slipper');__ihrab.throwW(2,'slipper');"]]);
await play('bike', { ihrab_cos: { pets: [], pet: '', sl: ['blue', 'qab', 'teta'], slc: 'teta', rd: ['def', 'bike'], rdc: 'bike' } },
  () => { const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 70; },
  [['18-bike', 30, "__ihrab.startRide('skate');"], ['19-teta', 8, "__ihrab.throwW(__ihrab.S.lane,'slipper');"]]);
await browser.close();
console.log('shop done', errors);
