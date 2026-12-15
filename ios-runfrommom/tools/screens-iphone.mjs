// iPhone 6.7-inch App Store screenshots (1290x2796) of the real game page, in English and Arabic,
// plus captioned versions for the store. Usage: node screens-iphone.mjs <Web dir> <store dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, readFileSync, copyFileSync } from 'fs';
import { resolve } from 'path';
const web = resolve(process.argv[2] || 'Web'), store = resolve(process.argv[3] || 'store');
const page = 'file://' + web + '/index.html';
const html = readFileSync(web + '/index.html', 'utf8');
const cairo = (html.match(/<style id="cairoUI">[\s\S]*?<\/style>/) || [''])[0];
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [];
const rich = { ihrab_wallet: 5200, ihrab_gems: 42, ihrab_best: 2400 };
async function open(lang, name, seed) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(lang + ' ' + name + ': ' + e.message));
  await p.setViewport({ width: 430, height: 932, deviceScaleFactor: 3, isMobile: true, hasTouch: true });
  await p.evaluateOnNewDocument((lang, seed) => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
    localStorage.setItem('ihrab_lang', JSON.stringify(lang)); localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    for (const [k, v] of Object.entries(seed || {})) localStorage.setItem(k, JSON.stringify(v));
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {}, getPrice: s => ({ no_ads: '$2.99', coins_1000: '$0.99', coins_3000: '$2.49', coins_8000: '$4.99', season_pass: '$4.99' })[s] || '', buy() {} };
    window.RFM_IOS = true;
    window.requestAnimationFrame = () => 0;
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v; let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { return new R(Object.assign({}, o, { preserveDrawingBuffer: true })); }; } });
    } });
  }, lang, Object.assign({}, rich, seed));
  await p.goto(page, { waitUntil: 'load', timeout: 60000 });
  await wait(900);
  await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); __ihrab.step(1 / 30, 2); });
  return p;
}
const run = "const G = __ihrab; G.start(); G.step(1 / 30, 120); G.S.gap = 60;";
const scenes = [
  ['01-run', {}, run + "G.step(1/30, 20); G.throwW(G.S.lane === 1 ? 0 : 1, 'slipper'); G.step(1/30, 9);", ["Mom's slipper is flying. RUN!", 'الشبشب طائر… اهرب!']],
  ['02-jump', {}, run + "G.spawnBarrier('jump', false); G.step(1/30, 22); G.jump(); G.step(1/30, 8);", ['Jump, slide and drop fast', 'اقفز وانزلق وانزل بسرعة']],
  ['03-ride', {}, run + "G.startRide('skate'); G.step(1/30, 30);", ['Skateboards, scooters and more', 'سكيت بورد وسكوتر وأكثر']],
  ['04-ending', {}, run + "G.S.gap = 999; G.step(1/30, 8); G.setEnd(9); G.capture(); G.step(1/30, Math.round(1.35*30));", ['10 funny endings when Mom catches you', '10 نهايات مضحكة عندما تمسكك أمك']],
  ['05-stage', { ihrab_stage: { cur: 4, un: 17, best: [] } }, run + "G.step(1/30, 30);", ['17 stages to unlock', '17 مرحلة تفتحها']],
  ['06-menu', {}, '', ['Play as the boy or the girl', 'العب بالولد أو البنت']],
  ['07-shop', {}, "document.getElementById('shopB1').click();", ['Outfits, heroes and upgrades', 'أزياء وأبطال وتطويرات']],
];
for (const lang of ['en', 'ar']) {
  const raw = `${store}/raw/${lang}`, cap = `${store}/captioned/${lang}`; mkdirSync(raw, { recursive: true }); mkdirSync(cap, { recursive: true });
  for (const [name, seed, js] of scenes) {
    let p;
    try { p = await open(lang, name, seed); if (js) await p.evaluate(js); await wait(300); await p.screenshot({ path: `${raw}/${name}.png` }); }
    catch (e) { errors.push(lang + ' ' + name + ': ' + e.message); }
    if (p) await p.close();
  }
  const c = await browser.newPage();
  await c.setViewport({ width: 430, height: 932, deviceScaleFactor: 3 });
  for (const [name, , , t] of scenes) {
    const img = 'data:image/png;base64,' + readFileSync(`${raw}/${name}.png`).toString('base64');
    const text = lang === 'ar' ? t[1] : t[0];
    await c.setContent(`<html dir="${lang === 'ar' ? 'rtl' : 'ltr'}"><head>${cairo}</head><body style="margin:0;width:430px;height:932px;overflow:hidden;background:radial-gradient(circle at 50% 0%,#ff9f43,#e1306c 45%,#2b1a4f 100%);font-family:'Cairo UI',system-ui,sans-serif;display:flex;flex-direction:column;align-items:center">
      <h1 style="margin:46px 26px 24px;font-size:${text.length > 26 ? 30 : 36}px;line-height:1.2;font-weight:900;color:#fff;text-align:center;text-shadow:0 4px 0 rgba(0,0,0,.25)">${text}</h1>
      <img src="${img}" style="width:322px;border-radius:34px;border:7px solid #fff;box-shadow:0 18px 44px rgba(0,0,0,.35)">
    </body></html>`, { waitUntil: 'load' });
    await wait(250);
    await c.screenshot({ path: `${cap}/${name}.png` });
  }
  await c.close();
}
copyFileSync(`${store}/raw/en/07-shop.png`, `${store}/iap-review-shop.png`);
await browser.close();
if (errors.length) { console.error('PAGE ERRORS:\n' + errors.join('\n')); process.exit(1); }
console.log('iphone screenshots ok');
