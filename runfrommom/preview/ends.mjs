// Renders the 10 cinematic endings (Mom catches you): 3 frames each (in flight, the hit, after).
// Usage: node ends.mjs <path to index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'out', 'ends'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [];
const CAP = [1.6, 1.5, 2.3, 2.6, 1.4, 1.4, 1.3, 1.6, 2.4, 1.25];
for (let i = 0; i < 10; i++) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(i + ': ' + e.message));
  await p.setViewport({ width: 390, height: 700, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(() => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify('ar')); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    window.requestAnimationFrame = () => 0;
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v; let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { return new R(Object.assign({}, o, { preserveDrawingBuffer: true })); }; } });
    } });
  });
  try {
    await p.goto(page, { waitUntil: 'load', timeout: 60000 });
    await wait(800);
    await p.evaluate(i => { const g = document.getElementById('genS'); if (g && g.style.display === 'flex') document.getElementById('genX').click();
      const G = __ihrab; G.start(); G.step(1 / 30, 80); G.S.gap = 999; G.step(1 / 30, 8); G.setEnd(i); G.capture(); }, i);
    const t = [CAP[i] * .62, CAP[i] + .1, CAP[i] + 1.9]; let at = 0;
    for (let k = 0; k < 3; k++) {
      await p.evaluate(n => __ihrab.step(1 / 30, n), Math.max(1, Math.round((t[k] - at) * 30))); at = t[k];
      await wait(150);
      await p.screenshot({ path: `${out}/end${i}-${k + 1}.png` });
    }
    console.log('end', i, JSON.stringify(await p.evaluate(() => __ihrab.endInfo())));
  } catch (e) { errors.push(i + ': ' + e.message); }
  await p.close();
}
await browser.close();
console.log('ends done', errors);
