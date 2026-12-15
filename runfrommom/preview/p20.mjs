// Renders the main menu and the prizes sheet in each candidate font (font-*.html next to game.html), Arabic.
// Usage: node p20.mjs <path to game.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, existsSync } from 'fs';
import { resolve, dirname, join } from 'path';
const dir = dirname(resolve(process.argv[2]));
const out = resolve(process.argv[3] || 'out', 'p20'); mkdirSync(out, { recursive: true });
const keys = ['current', 'alexandria', 'cairo', 'readex'].filter(k => existsSync(join(dir, `font-${k}.html`)));
if (!keys.length) process.exit(0);
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms)); const errors = [];
for (const k of keys) {
  const p = await browser.newPage(); p.on('pageerror', e => errors.push(k + ': ' + e.message));
  await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(() => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify('ar')); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    localStorage.setItem('ihrab_wallet', '3200'); localStorage.setItem('ihrab_best', '2400'); localStorage.setItem('ihrab_gems', '42');
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
  });
  await p.goto('file://' + join(dir, `font-${k}.html`), { waitUntil: 'load', timeout: 60000 }); await p.evaluate(() => document.fonts.ready); await wait(1500);
  await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); });
  await wait(600); await p.screenshot({ path: `${out}/${k}-1-menu.png` });
  await p.click('#moreB'); await wait(500); await p.screenshot({ path: `${out}/${k}-2-prizes.png` });
  await p.close();
}
console.log('p20 errors', JSON.stringify(errors)); await browser.close();
