// Checks the new recorded sounds + music load and play, and renders the menus in the new light-MSA Arabic.
// Usage: node p18.mjs <path to game.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, writeFileSync, readFileSync, existsSync } from 'fs';
import { resolve, dirname, join, extname } from 'path';
import http from 'http';
const file = resolve(process.argv[2]), root = dirname(file);
const out = resolve(process.argv[3] || 'out', 'p18'); mkdirSync(out, { recursive: true });
const types = { '.html': 'text/html', '.wav': 'audio/wav', '.mp3': 'audio/mpeg', '.json': 'application/json', '.js': 'text/javascript' };
const srv = http.createServer((q, r) => { const p = join(root, decodeURIComponent(q.url.split('?')[0])); if (!p.startsWith(root) || !existsSync(p)) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'Content-Type': types[extname(p)] || 'application/octet-stream' }); r.end(readFileSync(p)); });
await new Promise(ok => srv.listen(8765, ok));
const url = 'http://127.0.0.1:8765/' + file.slice(root.length + 1);
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--autoplay-policy=no-user-gesture-required', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [], res = {};
for (const lang of ['ar', 'en']) {
  const p = await browser.newPage(); p.on('pageerror', e => errors.push(lang + ': ' + e.message));
  await p.setViewport({ width: 390, height: 780, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(lang => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify(lang)); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    localStorage.setItem('ihrab_wallet', '3200'); localStorage.setItem('ihrab_best', '2400');
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
  }, lang);
  await p.goto(url, { waitUntil: 'load', timeout: 60000 }); await wait(1200);
  await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); });
  await p.screenshot({ path: `${out}/${lang}-1-menu.png` });
  await p.mouse.click(195, 600); await wait(2500); res['menu_' + lang] = await p.evaluate(() => window.__audio());
  await p.click('#setB'); await wait(2500);
  await p.screenshot({ path: `${out}/${lang}-2-settings.png` });
  await p.click('#setX'); await wait(200);
  if (lang === 'ar') {
    await p.evaluate(() => __ihrab.start());
    for (let i = 0; i < 60 && await p.evaluate(() => __ihrab.mode) !== 'play'; i++) await wait(500);
    await wait(1500); res.mode = await p.evaluate(() => __ihrab.mode);
    res.afterStart = await p.evaluate(() => window.__audio());
    // fire the gameplay sounds through the real code path
    res.sounds = await p.evaluate(async () => { const w = ms => new Promise(r => setTimeout(r, ms)); __ihrab.jump(); await w(300); __ihrab.slide(); await w(300); return window.__audio(); });
    res.pausedMusic = await p.evaluate(async () => { document.dispatchEvent(new Event('visibilitychange')); return window.__audio().playing; });
    await p.evaluate(() => { __ihrab.S && (__ihrab.paused || 0); }); await wait(200);
    await p.screenshot({ path: `${out}/${lang}-3-run.png` });
  }
  await p.close();
}
res.errors = errors;
writeFileSync(`${out}/audio.json`, JSON.stringify(res, null, 1)); console.log('p18', JSON.stringify(res));
await browser.close(); srv.close();
