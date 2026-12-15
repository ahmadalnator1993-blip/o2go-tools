// Renders each screen of mockups.html to a phone-size PNG (1170x2532) and a side-by-side overview.
// Usage: node render.mjs <repo root> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, writeFileSync } from 'fs';
import { resolve } from 'path';
const root = resolve(process.argv[2] || '.');
const out = resolve(process.argv[3] || 'out'); mkdirSync(out, { recursive: true });
const base = 'file://' + root + '/runfrommom/mockups/mockups.html';
const q = '?s=' + encodeURIComponent(root + '/android/runfrommom/store/screenshots') + '&p=' + encodeURIComponent(root + '/runfrommom/mockups/portraits');
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox', '--allow-file-access-from-files'] });
const screens = ['main', 'pick', 'look', 'map', 'shop', 'over'];
const errors = [];
for (const [i, s] of screens.entries()) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(s + ': ' + e.message));
  p.on('requestfailed', r => errors.push(s + ' missing ' + r.url().slice(-60)));
  await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 3 });
  await p.goto(base + q + '#' + s, { waitUntil: 'networkidle0', timeout: 60000 });
  await p.evaluate(() => document.fonts.ready);
  await new Promise(r => setTimeout(r, 600));
  await p.screenshot({ path: `${out}/${i + 1}-${s}.png` });
  await p.close();
}
// overview: all screens in a row
const p = await browser.newPage();
await p.setViewport({ width: 390 * 3 + 80, height: 844 * 2 + 60, deviceScaleFactor: 1.5 });
const imgs = screens.map((s, i) => `<img src="${i + 1}-${s}.png" style="width:390px;height:844px;border-radius:28px;box-shadow:0 10px 30px rgba(0,0,0,.5)">`).join('');
writeFileSync(`${out}/overview.html`, `<!DOCTYPE html><body style="margin:0;background:#0c0926;display:grid;grid-template-columns:repeat(3,390px);gap:20px;padding:20px">${imgs}</body>`);
await p.goto('file://' + out + '/overview.html', { waitUntil: 'load' });
await p.screenshot({ path: `${out}/0-overview.png`, fullPage: true });
await browser.close();
console.log('mockups done', errors);
