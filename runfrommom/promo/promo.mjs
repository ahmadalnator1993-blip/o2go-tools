// Store assets for Run from Mom: captioned Play screenshots (ar + en), feature graphic, and a 30-second promo video per language.
// Usage: node promo.mjs <game.html> <icon-512.png> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, readFileSync, writeFileSync, rmSync } from 'fs';
import { resolve } from 'path';
import { execSync } from 'child_process';
const gameFile = resolve(process.argv[2]), page = 'file://' + gameFile;
const icon = 'data:image/png;base64,' + readFileSync(resolve(process.argv[3])).toString('base64');
const out = resolve(process.argv[4] || 'out'); mkdirSync(out + '/raw', { recursive: true }); mkdirSync(out + '/shots', { recursive: true });
const fonts = readFileSync(gameFile, 'utf8').split('\n').filter(l => /^@font-face\{font-family:'(Lalezar|Baloo Bhaijaan 2)'/.test(l)).join('\n');
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', protocolTimeout: 600000,
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const errors = [];
const SEEN = Object.fromEntries('tut move jump slide hide ball sister wedding teta shop dad excuse ride slipper chat catx bus cross water pillow terrain'.split(' ').map(k => [k, 1]));
const base = { ihrab_wallet: 5200, ihrab_gems: 42, ihrab_best: 2400, ihrab_q: 1, ihrab_capSeen: true,
  ihrab_up: { shoes: 3, ride: 2, magnet: 1, exc: 1, dad: 0, pil: 1, cmul: 1, food: 0, air: 0, scout: 1 },
  ihrab_stage: { cur: 0, un: 7, best: [1500, 1800, 2100, 2500, 2900, 3300, 0] },
  ihrab_cos: { pets: ['cat'], pet: 'cat', sl: ['blue', 'gold'], slc: 'gold', rd: ['def'], rdc: 'def' } };

async function open(lang, w, h, dsf, seed) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(lang + ': ' + e.message));
  await p.setViewport({ width: w, height: h, deviceScaleFactor: dsf });
  await p.evaluateOnNewDocument((seed, seen, lang) => {
    localStorage.setItem('ihrab_seen', JSON.stringify(seen)); localStorage.setItem('ihrab_lang', JSON.stringify(lang));
    localStorage.setItem('ihrab_gen', JSON.stringify({ d: new Date().toDateString(), n: 1 }));
    for (const [k, v] of Object.entries(seed || {})) localStorage.setItem(k, JSON.stringify(v));
    window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
    window.requestAnimationFrame = () => 0;
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v; let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { return new R(Object.assign({}, o, { preserveDrawingBuffer: true })); }; } });
    } });
  }, Object.assign({}, base, seed || {}), SEEN, lang);
  await p.goto(page, { waitUntil: 'load', timeout: 60000 });
  await wait(900);
  await p.evaluate(() => { const g = document.getElementById('genS'); if (g && g.style.display === 'flex') document.getElementById('genX').click(); __ihrab.step(1 / 30, 2); });
  return p;
}
// Each scene: setup (runs once) and per-frame code (f = frame number), both as source text run in the page.
const GOD = 'if (__ihrab.mode === "play" && !window.__noGod && __ihrab.S.gap < 70) __ihrab.S.gap = 70;';
const RUN = '__ihrab.start(); __ihrab.step(1 / 30, 120); __ihrab.S.gap = 80;';
const SC = {
  menu: { setup: 'document.querySelectorAll(".md").forEach(m => m.style.display = "none");', frame: '' },
  jump: { setup: RUN, frame: 'if (f === 8) __ihrab.spawnBarrier("jump", true); if (f === 40) __ihrab.jump(); if (f === 80) __ihrab.spawnBarrier("slide", true); if (f === 118) __ihrab.slide();' },
  ride: { setup: RUN + '__ihrab.startRide("scooter");', frame: 'if (f === 40) __ihrab.pick("coin", __ihrab.S.lane, -20);' },
  fly: { setup: RUN + '__ihrab.pick("balloon", __ihrab.S.lane, -12);', frame: '' },
  catch: { setup: RUN, frame: 'if (f === 4) __ihrab.throwW(__ihrab.S.lane, "slipper"); if (f === 22) __ihrab.move && __ihrab.move(1); if (f === 34) __ihrab.throwW((__ihrab.S.lane + 1) % 3, "slipper"); if (f === 66) { window.__noGod = 1; __ihrab.setEnd(1); __ihrab.S.t = 3; __ihrab.S.gap = -50; }' },
  hub: { setup: '__ihrab16.passS().xp = 260; document.getElementById("evB").click();', frame: '' },
  map: { setup: 'document.getElementById("mapB").click();', frame: '' },
  pick: { setup: 'document.getElementById("go").click();', frame: '' },
};
const T = {
  ar: { menu: 'اهرب من أمك قبل ما يوصلك الشبشب!', jump: 'انط فوق الحواجز واتزحلق تحتها', ride: 'اركب السكوتر وابعد عنها', fly: 'طير بالبالون ولمّ الكوينز من فوق',
    catch: 'انتبه، الشبشب طاير!', hub: 'تحديات كل يوم وكل أسبوع وباس الموسم', map: '17 مرحلة من الحارة لعمّان بالليل', pick: 'اختار بطلك ولبسته',
    title: 'اهرب من أمك', sub: 'الشبشب الطائر', free: 'نزّلها ببلاش على Google Play', dir: 'rtl' },
  en: { menu: "Run before Mom's slipper gets you!", jump: 'Jump over, slide under', ride: 'Grab a scooter and zoom away', fly: 'Fly with balloons, grab sky coins',
    catch: 'Watch out, flying slipper!', hub: 'Daily, weekly and season challenges', map: '17 stages to unlock', pick: 'Pick your hero and outfit',
    title: 'Run from Mom', sub: 'Flying Slipper', free: 'Free on Google Play', dir: 'ltr' },
};
const shotFrames = { menu: 30, jump: 44, ride: 40, fly: 54, catch: 40, hub: 2, map: 2, pick: 2 };

async function runScene(p, sc, n, each) {
  await p.evaluate(s => eval(s), sc.setup || '');
  for (let f = 0; f < n; f++) {
    await p.evaluate((code, god, f) => { eval(code); eval(god); __ihrab.step(1 / 30, 1); }, sc.frame || '', GOD, f);
    if (each) await each(f);
  }
}

// 1) raw 1080x1920 game frames for the screenshots
const order = ['menu', 'jump', 'ride', 'fly', 'hub', 'map', 'pick', 'catch'];
for (const lang of ['ar', 'en']) for (const k of order) {
  let p; try {
    p = await open(lang, 432, 768, 2.5, k === 'pick' ? { ihrab_hero: { b: 'sami', g: '', own: ['sami'] } } : null);
    await runScene(p, SC[k], shotFrames[k]); await wait(300);
    await p.screenshot({ path: `${out}/raw/${lang}-${k}.png` });
  } catch (e) { errors.push(`raw ${lang} ${k}: ${e.message}`); }
  if (p) await p.close();
}
// 2) captioned Play screenshots and the feature graphic
const img = f => 'data:image/png;base64,' + readFileSync(f).toString('base64');
async function compose(html, w, h, file) {
  const p = await browser.newPage(); await p.setViewport({ width: w, height: h, deviceScaleFactor: 1 });
  await p.setContent(`<!doctype html><html><head><meta charset="utf-8"><style>${fonts}
  *{box-sizing:border-box}body{margin:0;width:${w}px;height:${h}px;overflow:hidden;font-family:'Baloo Bhaijaan 2',sans-serif;color:#fff;
  background:radial-gradient(circle at 50% 0%,#6a3cff 0%,#2f1f7a 45%,#140c3c 100%)}</style></head><body>${html}</body></html>`, { waitUntil: 'load' });
  await p.evaluate(() => document.fonts.ready); await wait(200);
  await p.screenshot({ path: file }); await p.close();
}
for (const lang of ['ar', 'en']) {
  const t = T[lang];
  for (const [i, k] of order.entries()) {
    try {
      await compose(`<div style="position:absolute;top:0;left:0;right:0;height:360px;display:flex;align-items:center;justify-content:center;padding:0 70px;text-align:center;direction:${t.dir}">
        <div style="font-family:Lalezar,'Baloo Bhaijaan 2';font-size:${t[k].length > 30 ? 74 : 86}px;line-height:1.15;text-shadow:0 6px 0 rgba(0,0,0,.35)">${t[k]}</div></div>
        <div style="position:absolute;left:108px;top:360px;width:864px;height:1536px;border-radius:56px;overflow:hidden;border:10px solid #ffd54f;box-shadow:0 30px 80px rgba(0,0,0,.55)">
        <img src="${img(`${out}/raw/${lang}-${k}.png`)}" style="width:100%;height:100%;display:block"></div>`, 1080, 1920, `${out}/shots/${lang}-0${i + 1}-${k}.png`);
    } catch (e) { errors.push(`shot ${lang} ${k}: ${e.message}`); }
  }
  try {
    const ph = (k, x, r) => `<div style="position:absolute;top:${r ? 70 : 40}px;${x};width:225px;height:400px;border-radius:26px;overflow:hidden;border:6px solid #ffd54f;transform:rotate(${r}deg);box-shadow:0 18px 40px rgba(0,0,0,.5)"><img src="${img(`${out}/raw/${lang}-${k}.png`)}" style="width:100%;height:100%"></div>`;
    const side = lang === 'ar' ? 'left' : 'right', txt = lang === 'ar' ? 'right' : 'left';
    await compose(`${ph('fly', side + ':60px', -6)}${ph('ride', side + ':290px', 5)}
      <div style="position:absolute;${txt}:56px;top:70px;width:470px;direction:${t.dir};text-align:center">
        <img src="${icon}" style="width:150px;height:150px;border-radius:34px;box-shadow:0 10px 30px rgba(0,0,0,.45)">
        <div style="font-family:Lalezar,'Baloo Bhaijaan 2';font-size:76px;line-height:1.05;margin-top:14px;text-shadow:0 5px 0 rgba(0,0,0,.35)">${t.title}</div>
        <div style="display:inline-block;margin-top:12px;padding:6px 28px;border-radius:40px;background:#ff4f9a;font-weight:800;font-size:36px">🩴 ${t.sub}</div></div>`,
      1024, 500, `${out}/shots/${lang}-feature-graphic.png`);
  } catch (e) { errors.push(`feature ${lang}: ${e.message}`); }
}
// 3) 30-second promo video per language (720x1280, 30 fps, no sound)
const seq = ['menu', 'jump', 'ride', 'fly', 'catch', 'end'];
for (const lang of ['ar', 'en']) {
  const t = T[lang], dir = `/tmp/frames-${lang}`; rmSync(dir, { recursive: true, force: true }); mkdirSync(dir, { recursive: true });
  let fr = 0;
  for (const k of seq) {
    let p; try {
      p = await open(lang, 360, 640, 2, null);
      await p.evaluate((t, k, icon, dir) => {
        const d = document.createElement('div'); d.id = 'promoCap';
        d.style.cssText = `position:fixed;left:16px;right:16px;top:${k === 'menu' ? 470 : 92}px;z-index:99;display:flex;justify-content:center;pointer-events:none;direction:${dir}`;
        d.innerHTML = k === 'end' ? '' : `<div style="font-family:Lalezar,sans-serif;font-size:27px;line-height:1.2;color:#fff;background:linear-gradient(180deg,#9575ff,#651fff);border:3px solid #ffd54f;border-radius:22px;padding:8px 18px;text-align:center;box-shadow:0 8px 20px rgba(0,0,0,.4)">${t[k]}</div>`;
        document.body.appendChild(d);
        const b = document.createElement('div'); b.id = 'promoFade'; b.style.cssText = 'position:fixed;inset:0;z-index:100;background:#000;opacity:0;pointer-events:none'; document.body.appendChild(b);
        if (k === 'end') {
          const e = document.createElement('div'); e.id = 'promoEnd';
          e.style.cssText = `position:fixed;inset:0;z-index:98;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:14px;background:radial-gradient(circle at 50% 30%,rgba(106,60,255,.92),rgba(20,12,60,.96));color:#fff;text-align:center;direction:${dir}`;
          e.innerHTML = `<img src="${icon}" style="width:150px;height:150px;border-radius:34px;box-shadow:0 10px 30px rgba(0,0,0,.5)"><div style="font-family:Lalezar,sans-serif;font-size:54px;line-height:1">${t.title}</div><div style="padding:4px 22px;border-radius:30px;background:#ff4f9a;font-weight:800;font-size:24px">🩴 ${t.sub}</div><div style="margin-top:18px;padding:12px 26px;border-radius:18px;background:#ffd54f;color:#3a1d00;font-weight:800;font-size:24px">${t.free}</div>`;
          document.body.appendChild(e);
        }
      }, t, k, icon, t.dir);
      const sc = k === 'end' ? SC.menu : SC[k], n = 150;
      await runScene(p, sc, n, async f => {
        await p.evaluate((f, n, k) => {
          const c = document.getElementById('promoCap').firstElementChild; if (c) { const s = Math.min(1, f / 8); c.style.transform = `scale(${.6 + .4 * s})`; c.style.opacity = s; }
          const e = document.getElementById('promoEnd'); if (e) { const s = Math.min(1, f / 10); e.style.opacity = s; e.firstElementChild.style.transform = `scale(${.9 + .1 * Math.sin(f / 6)})`; }
          const fade = Math.max(f < 6 && k !== 'menu' ? 1 - f / 6 : 0, f > n - 7 && k !== 'end' ? (f - (n - 7)) / 6 : 0);
          document.getElementById('promoFade').style.opacity = fade;
        }, f, n, k);
        await p.screenshot({ path: `${dir}/${String(fr++).padStart(4, '0')}.jpg`, type: 'jpeg', quality: 88 });
      });
    } catch (e) { errors.push(`video ${lang} ${k}: ${e.message}`); }
    if (p) await p.close();
  }
  try {
    execSync(`ffmpeg -y -loglevel error -framerate 30 -i ${dir}/%04d.jpg -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p -movflags +faststart ${out}/promo-30s-${lang}.mp4`);
    execSync(`ffmpeg -y -loglevel error -i ${out}/promo-30s-${lang}.mp4 -vf "select=eq(n\\,95)+eq(n\\,400)+eq(n\\,560)+eq(n\\,700)+eq(n\\,840),scale=180:320,tile=5x1" -frames:v 1 ${out}/promo-${lang}-strip.jpg`);
  } catch (e) { errors.push(`ffmpeg ${lang}: ${e.message}`); }
}
await browser.close();
writeFileSync(out + '/log.txt', 'errors: ' + JSON.stringify(errors, null, 1) + '\n');
console.log('promo done', errors);
