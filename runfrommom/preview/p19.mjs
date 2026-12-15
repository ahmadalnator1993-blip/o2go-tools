// Renders the simplified main menu (p19) for review: Arabic + English, menu, events sheet, menu after a run.
// Usage: node p19.mjs <path to p19 html> <out dir>   (looks for menu-clean.html next to game.html)
import puppeteer from 'puppeteer-core';
import { mkdirSync, existsSync } from 'fs';
import { resolve, dirname, join } from 'path';
const src = join(dirname(resolve(process.argv[2])), 'menu-clean.html'); if (!existsSync(src)) process.exit(0);
const out = resolve(process.argv[3] || 'out', 'p19'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms)); const errors = [];
for (const lang of ['ar', 'en']) {
  const p = await browser.newPage(); p.on('pageerror', e => errors.push(lang + ': ' + e.message));
  await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(lang => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify(lang)); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    localStorage.setItem('ihrab_wallet', '3200'); localStorage.setItem('ihrab_best', '2400'); localStorage.setItem('ihrab_gems', '42');
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
  }, lang);
  await p.goto('file://' + src, { waitUntil: 'load', timeout: 60000 }); await wait(1500);
  await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); });
  await wait(600); await p.screenshot({ path: `${out}/${lang}-1-menu.png` });
  await p.click('#moreB'); await wait(500); await p.screenshot({ path: `${out}/${lang}-2-events.png` });
  if (lang === 'ar') { await p.click('#moreS [data-go="wheelB"]'); await wait(700); await p.screenshot({ path: `${out}/${lang}-3-wheel-from-events.png` }); }
  await p.close();
}
console.log('p19 errors', JSON.stringify(errors)); await browser.close();
