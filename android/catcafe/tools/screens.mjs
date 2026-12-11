// Renders store screenshots of the real game page in headless Chrome (demo save, nothing is stored).
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const root = resolve(process.argv[2] || '.');
const out = resolve(process.argv[3] || 'shots'); mkdirSync(out, { recursive: true });
const page0 = 'file://' + root + '/app/src/main/assets/index.html';
const shots = [
  ['01-cafe', '?demo=1&shot=rush'],
  ['02-visitor', '?demo=1&shot=visitor'],
  ['03-cats', '?demo=1&tab=cats'],
  ['04-offline', '?demo=1&shot=offline'],
  ['05-upgrades', '?demo=1&tab=upgrades'],
  ['06-shop', '?demo=1&tab=shop'],
];
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox', '--allow-file-access-from-files'] });
const errors = [];
for (const [name, q] of shots) {
  const p = await browser.newPage();
  p.on('pageerror', (e) => errors.push(name + ': ' + e.message));
  p.on('console', (m) => { if (m.type() === 'error') errors.push(name + ': ' + m.text()); });
  await p.setViewport({ width: 360, height: 640, deviceScaleFactor: 3, isMobile: true, hasTouch: true });
  await p.goto(page0 + q, { waitUntil: 'load' });
  await new Promise((r) => setTimeout(r, 2300));
  await p.screenshot({ path: `${out}/${name}.png` });
  await p.setViewport({ width: 412, height: 915, deviceScaleFactor: 2, isMobile: true, hasTouch: true });
  await new Promise((r) => setTimeout(r, 600));
  await p.screenshot({ path: `${out}/tall-${name}.png` });
  await p.close();
}
const f = await browser.newPage();
await f.setViewport({ width: 1024, height: 500 });
await f.goto('file://' + root + '/tools/feature.html', { waitUntil: 'load' });
await f.screenshot({ path: `${out}/feature-graphic-1024x500.png` });
await browser.close();
if (errors.length) { console.error('PAGE ERRORS:\n' + errors.join('\n')); process.exit(1); }
console.log('screenshots ok');
