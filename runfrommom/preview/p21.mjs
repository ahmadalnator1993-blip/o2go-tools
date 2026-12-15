// Checks the settings sheet opens and closes on the clean menu (Arabic + English), and the menu text font.
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const src = resolve(process.argv[2]); const out = resolve(process.argv[3] || 'out', 'p21'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms)); const res = {}, errors = [];
for (const lang of ['ar', 'en']) {
  const p = await browser.newPage(); p.on('pageerror', e => errors.push(lang + ': ' + e.message));
  await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument(lang => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify(lang)); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
  }, lang);
  await p.goto('file://' + src, { waitUntil: 'load', timeout: 60000 }); await p.evaluate(() => document.fonts.ready); await wait(1500);
  await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); });
  const probe = sel => p.evaluate(sel => { const e = document.querySelector(sel); if (!e) return 'missing'; const r = e.getBoundingClientRect(); const cs = getComputedStyle(e);
    const top = document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2);
    return { x: Math.round(r.x), y: Math.round(r.y), w: Math.round(r.width), h: Math.round(r.height), disp: cs.display, vis: cs.visibility, font: cs.fontFamily.slice(0, 40), hitSelf: !!top && (top === e || e.contains(top)), hit: top ? (top.id || top.className || top.tagName) : null }; }, sel);
  res[lang] = { setB: await probe('#setB'), play: await probe('#playB'), moreB: await probe('#moreB') };
  const sb = await p.$('#setB'); try { await sb.click(); res[lang].setOpen = 'clicked'; } catch (e) { res[lang].setOpen = e.message; await p.evaluate(() => document.querySelector('#setB').click()); }
  await wait(800); await p.screenshot({ path: `${out}/${lang}-settings.png` });
  res[lang].setX = await probe('#setX');
  try { await (await p.$('#setX')).click(); res[lang].setClose = 'clicked'; } catch (e) { res[lang].setClose = e.message; }
  await wait(500); res[lang].after = await p.evaluate(() => { const s = document.querySelector('#setS'); return s ? getComputedStyle(s).display : 'no #setS'; });
  await p.close();
}
console.log('p21', JSON.stringify(res), 'errors', JSON.stringify(errors)); await browser.close();
