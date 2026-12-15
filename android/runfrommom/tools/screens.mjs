// Store screenshots of the real game (the same index.html the app ships) in headless Chrome, 1080x1920 (9:16).
// Usage: node screens.mjs <android/runfrommom> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, writeFileSync } from 'fs';
import { resolve } from 'path';
const root = resolve(process.argv[2] || '.');
const out = resolve(process.argv[3] || 'shots'); mkdirSync(out, { recursive: true });
const url = 'file://' + root + '/app/src/main/assets/index.html';
const seenAll = JSON.stringify(Object.fromEntries(['tut','move','ball','catx','chat','dad','excuse','hide','jump','ride','shop','sister','slide','slipper','teta','wedding'].map(k => [k, 1])));
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const errors = [], done = [];
const wait = ms => new Promise(r => setTimeout(r, ms));
async function shot(name, lang, act, ms) {
  const ctx = await browser.createBrowserContext();
  const p = await ctx.newPage();
  p.on('pageerror', e => errors.push(name + ': ' + e.message));
  await p.setViewport({ width: 432, height: 768, deviceScaleFactor: 2.5, isMobile: true, hasTouch: true });
  await p.evaluateOnNewDocument((lang, seen) => {
    localStorage.setItem('ihrab_lang', JSON.stringify(lang)); localStorage.setItem('ihrab_seen', seen);
    localStorage.setItem('ihrab_wallet', '640'); localStorage.setItem('ihrab_best', '2380'); localStorage.setItem('ihrab_q', '0');
  }, lang, seenAll);
  try {
    await p.goto(url, { waitUntil: 'load', timeout: 60000 });
    await wait(2500);
    await p.evaluate(() => { const x = document.getElementById('genX'); const g = document.getElementById('genS'); if (g && getComputedStyle(g).display !== 'none' && x) x.click(); });
    await p.evaluate(act);
    await wait(ms);
    await p.screenshot({ path: `${out}/${name}.png` });
    done.push(name);
  } catch (e) { errors.push(name + ': ' + e.message); }
  await ctx.close();
}
const god = `setInterval(() => { try { const S = __ihrab.S; if (S && S.gap < 70) S.gap = 70; } catch (e) {} }, 100);`;
await shot('01-menu-ar', 'ar', '0', 800);
await shot('02-run-ar', 'ar', god + '__ihrab.start()', 9000);
await shot('03-jump-ar', 'ar', god + '__ihrab.start(); setTimeout(() => { __ihrab.spawnBarrier("jump", true); }, 8000); setTimeout(() => __ihrab.jump(), 9300)', 9550);
await shot('04-wedding-ar', 'ar', god + '__ihrab.start(); setTimeout(() => __ihrab.startEvent("wedding"), 7500)', 11000);
await shot('05-scooter-ar', 'ar', god + '__ihrab.start(); setTimeout(() => __ihrab.startRide("scooter"), 7500)', 9500);
await shot('09-hole-ar', 'ar', god + '__ihrab.start(); setTimeout(() => { __ihrab.S.throwT = 99; __ihrab.spawnOb("hole", __ihrab.S.lane, -16); __ihrab.spawnOb("bump", (__ihrab.S.lane + 1) % 3, -22); }, 8000)', 8700);
await shot('10-bump-en', 'en', god + '__ihrab.start(); setTimeout(() => { __ihrab.S.throwT = 99; __ihrab.spawnOb("bump", __ihrab.S.lane, -14); __ihrab.spawnOb("hole", (__ihrab.S.lane + 2) % 3, -20); }, 8000)', 8700);
await shot('11-cat-ar', 'ar', god + '__ihrab.start(); setTimeout(() => __ihrab.startEvent("catx"), 7500)', 9800);
await shot('06-menu-en', 'en', '0', 800);
await shot('07-run-en', 'en', god + '__ihrab.start(); setTimeout(() => __ihrab.startEvent("teta"), 7000)', 10000);
await shot('08-slide-en', 'en', god + '__ihrab.start(); setTimeout(() => { __ihrab.spawnBarrier("slide", true); }, 8000); setTimeout(() => __ihrab.slide(), 9200)', 9500);
await browser.close();
writeFileSync(`${out}/result.txt`, 'shots: ' + done.join(', ') + '\nerrors:\n' + (errors.join('\n') || 'none') + '\n');
console.log(done, errors);
