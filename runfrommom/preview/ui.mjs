// Screenshots of the game's menus (main menu, character select, appearance, map, shop, settings, game over).
// Usage: node ui.mjs <path to index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'ui'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [];
const shots = [
  ['menu', null], ['pick', "document.getElementById('go').click()"], ['look', "document.getElementById('outB').click()"],
  ['look-girl', "document.getElementById('outB').click();document.getElementById('segG').click()"],
  ['map', "document.getElementById('mapB').click()"], ['shop', "document.getElementById('coinP').click()"],
  ['settings', "document.getElementById('setB').click()"], ['over', 'OVER'], ['menu-en', "__ihrab.setLang('en')"]];
for (const [name, act] of shots) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(name + ': ' + e.message));
  await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(() => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_wallet', '1250'); localStorage.setItem('ihrab_best', '3480'); localStorage.setItem('ihrab_lang', JSON.stringify('ar'));
    localStorage.setItem('ihrab_stage', JSON.stringify({ cur: 2, un: 4, best: [3480, 2100, 900] }));
  });
  try {
    await p.goto(page, { waitUntil: 'load', timeout: 60000 });
    await wait(2500);
    await p.evaluate(() => { const g = document.getElementById('genS'); if (g.style.display === 'flex') document.getElementById('genX').click(); });
    if (act === 'OVER') {
      await p.evaluate(() => { __ihrab.start(); });
      for (let i = 0; i < 160; i++) { await wait(250); const m = await p.evaluate(() => { const S = __ihrab.S; if (__ihrab.mode === 'play' && S) S.gap = 0; if (__ihrab.mode === 'revive') document.getElementById('revN').click(); return __ihrab.mode + '|' + document.getElementById('over').style.display; }); if (m.endsWith('flex')) break; if (m.startsWith('over') && i % 4 === 0) await p.mouse.click(200, 420); }
    } else if (act) await p.evaluate(act);
    await wait(1500);
    await p.screenshot({ path: `${out}/ui-${name}.png` });
  } catch (e) { errors.push(name + ': ' + e.message); }
  await p.close();
}
await browser.close();
console.log('ui done', errors);
