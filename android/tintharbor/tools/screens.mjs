// Renders store screenshots of the real game page in headless Chrome. Each page starts from an empty save.
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const root = resolve(process.argv[2] || '.');
const out = resolve(process.argv[3] || 'shots'); mkdirSync(out, { recursive: true });
const page0 = 'file://' + root + '/app/src/main/assets/index.html?shot=1';
const autoplay = `window.__auto = function (id) {
  __shot.start(id);
  setInterval(() => {
    const E = __shot.E; if (!E || E.s.status !== 'play') return;
    const h = E.hint();
    if (!h) { const i = E.s.lanes.findIndex(l => l.length && !l[0].pot); if (i >= 0) E.launch({ t: 'lane', i }); return; }
    if (h.kind === 'send') { const b = E.boatAt(h.a); if (E.launch(h.a) === '') __shot.view.noteLaunch(h.a, b.id); }
    else E.mix(h.a, h.b);
  }, 300);
};`;
const museum = `localStorage.setItem('tintharbor.v1', JSON.stringify({ coins: 640, level: 13, museum: [12,11,10,9,8,7,6,5,4].map(i => { const l = TH.build(i); return { id: i, name: l.name, N: l.spec.N, g: l.grid.join('') }; }) }));`;
const shots = [
  ['01-play', autoplay + '__auto(9)', 4200],
  ['02-mix', autoplay + '__auto(14)', 6500],
  ['03-start', '__shot.start(12)', 900],
  ['04-museum', museum + 'location.reload()', 900, '__shot.museum()'],
  ['05-gift', '__shot.gift()', 900],
  ['06-home', museum + 'location.reload()', 900, '__shot.home()'],
];
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox', '--allow-file-access-from-files'] });
const errors = [];
for (const [name, js, wait, js2] of shots) {
  const ctx = await browser.createBrowserContext();
  const p = await ctx.newPage();
  p.on('pageerror', (e) => errors.push(name + ': ' + e.message));
  p.on('console', (m) => { if (m.type() === 'error') errors.push(name + ': ' + m.text()); });
  await p.setViewport({ width: 412, height: 915, deviceScaleFactor: 2, isMobile: true, hasTouch: true });
  await p.goto(page0, { waitUntil: 'load' });
  await new Promise((r) => setTimeout(r, 500));
  await p.evaluate(js);
  await new Promise((r) => setTimeout(r, wait));
  if (js2) { await p.evaluate(js2); await new Promise((r) => setTimeout(r, 900)); }
  await p.screenshot({ path: `${out}/${name}.png` });
  await ctx.close();
}
const f = await browser.newPage();
await f.setViewport({ width: 1024, height: 500 });
await f.goto('file://' + root + '/tools/feature.html', { waitUntil: 'load' });
await new Promise((r) => setTimeout(r, 400));
await f.screenshot({ path: `${out}/feature-graphic-1024x500.png` });
await browser.close();
if (errors.length) { console.error('PAGE ERRORS:\n' + errors.join('\n')); process.exit(1); }
console.log('screenshots ok');
