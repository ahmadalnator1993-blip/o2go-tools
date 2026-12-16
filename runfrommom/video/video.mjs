// Store assets for Run from Mom: captioned Play screenshots (ar + en), feature graphic, and a 30-second promo video per language.
// Usage: node promo.mjs <game.html> <icon-512.png> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync, readFileSync, writeFileSync, rmSync } from 'fs';
import { resolve } from 'path';
import { execSync } from 'child_process';
const gameFile = resolve(process.argv[2]), page = 'file://' + gameFile;
const icon = 'data:image/png;base64,' + readFileSync(resolve(process.argv[3])).toString('base64');
const out = resolve(process.argv[4] || 'out'); mkdirSync(out, { recursive: true }); const AUD = resolve(process.argv[5]);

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


// 30-second gameplay video per language, recorded frame by frame from the real game (720x1280, 30 fps), with the game's own music and sounds.
const V = {
  ar: { menu: 'اهرب من أمك قبل ما يوصلك الشبشب!', jump: 'نطّ فوق الحواجز واتزحلق تحتها', ride: 'اركب السكوتر وابعد عنها', fly: 'طير بالبالون ولمّ الكوينز من فوق',
    catch: 'انتبه، الشبشب طاير!', title: 'اهرب من أمك', sub: 'الشبشب الطائر', free: 'نزّلها ببلاش هلأ', dir: 'rtl' },
  en: { menu: "Run before Mom's slipper gets you!", jump: 'Jump over, slide under', ride: 'Grab a scooter and zoom away', fly: 'Fly with balloons, grab sky coins',
    catch: 'Watch out, flying slipper!', title: 'Run from Mom', sub: 'Flying Slipper', free: 'Play free now', dir: 'ltr' },
};
const seq = ['menu', 'jump', 'ride', 'fly', 'catch', 'end'];
const N = 150;
for (const lang of ['ar', 'en']) {
  const t = V[lang], dir = `/tmp/frames-${lang}`; rmSync(dir, { recursive: true, force: true }); mkdirSync(dir, { recursive: true });
  let fr = 0;
  for (const k of seq) {
    let p; try {
      p = await open(lang, 360, 640, 2, null);
      await p.evaluate((t, k, icon, dir) => {
        const d = document.createElement('div'); d.id = 'promoCap';
        d.style.cssText = `position:fixed;left:16px;right:16px;top:${k === 'menu' ? 560 : 92}px;z-index:99;display:flex;justify-content:center;pointer-events:none;direction:${dir}`;
        d.innerHTML = k === 'end' ? '' : `<div style="font-family:Lalezar,'Cairo UI',sans-serif;font-size:26px;line-height:1.25;color:#fff;background:linear-gradient(180deg,#ff8a1f,#ff4f2b);border:3px solid #fff3b0;border-radius:22px;padding:8px 18px;text-align:center;box-shadow:0 8px 20px rgba(0,0,0,.4)">${t[k]}</div>`;
        document.body.appendChild(d);
        const b = document.createElement('div'); b.id = 'promoFade'; b.style.cssText = 'position:fixed;inset:0;z-index:100;background:#000;opacity:0;pointer-events:none'; document.body.appendChild(b);
        if (k === 'end') {
          const e = document.createElement('div'); e.id = 'promoEnd';
          e.style.cssText = `position:fixed;inset:0;z-index:98;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:14px;background:radial-gradient(circle at 50% 35%,#ffe066,#ffb703 55%,#f48c06);color:#fff;text-align:center;direction:${dir}`;
          e.innerHTML = `<img src="${icon}" style="width:170px;height:170px;border-radius:38px;box-shadow:0 12px 30px rgba(0,0,0,.35)"><div style="font-family:Lalezar,'Cairo UI',sans-serif;font-size:54px;line-height:1.05;text-shadow:0 4px 0 #b4530a,0 8px 18px rgba(0,0,0,.3)">${t.title}</div><div style="padding:4px 22px;border-radius:30px;background:#1e6bff;font-family:'Cairo UI',sans-serif;font-weight:800;font-size:24px">${t.sub}</div><div style="margin-top:18px;padding:12px 30px;border-radius:18px;background:#fff;color:#c2410c;font-family:'Cairo UI',sans-serif;font-weight:800;font-size:26px;box-shadow:0 6px 0 #b4530a">${t.free}</div>`;
          document.body.appendChild(e);
        }
      }, t, k, icon, t.dir);
      await p.evaluate(() => document.fonts.ready);
      const sc = k === 'end' ? SC.menu : SC[k];
      await runScene(p, sc, N, async f => {
        await p.evaluate((f, n, k) => {
          const c = document.getElementById('promoCap').firstElementChild; if (c) { const s = Math.min(1, f / 8); c.style.transform = `scale(${.6 + .4 * s})`; c.style.opacity = s; }
          const e = document.getElementById('promoEnd'); if (e) { const s = Math.min(1, f / 10); e.style.opacity = s; e.firstElementChild.style.transform = `scale(${.92 + .08 * Math.sin(f / 6)})`; }
          const fade = Math.max(f < 6 && k !== 'menu' ? 1 - f / 6 : 0, f > n - 7 && k !== 'end' ? (f - (n - 7)) / 6 : 0);
          document.getElementById('promoFade').style.opacity = fade;
        }, f, N, k);
        await p.screenshot({ path: `${dir}/${String(fr++).padStart(4, '0')}.jpg`, type: 'jpeg', quality: 90 });
        if (k !== 'end' && f === 75) await p.screenshot({ path: `${out}/still-${lang}-${k}.jpg`, type: 'jpeg', quality: 80 });
      });
    } catch (e) { errors.push(`video ${lang} ${k}: ${e.message}`); }
    if (p) await p.close();
  }
  try {
    execSync(`ffmpeg -y -loglevel error -framerate 30 -i ${dir}/%04d.jpg -c:v libx264 -preset slow -crf 19 -pix_fmt yuv420p ${dir}/v.mp4`);
    // music: menu theme for the first 5 s, run theme under the gameplay, menu theme back on the end card; sounds at the moments they happen on screen
    const s = n => `${AUD}/sfx/${n}.wav`;
    const fx = [['jump', 6.35], ['slide', 8.95], ['ride', 10.1], ['pick', 11.35], ['pick', 15.3], ['yay', 16.5], ['swipe', 20.15], ['swipe', 21.15], ['slap', 22.3], ['lose', 22.6], ['ring', 25.2]];
    const inputs = [`-i ${dir}/v.mp4`, `-i ${AUD}/menu-music.mp3`, `-i ${AUD}/run-music.mp3`, `-i ${AUD}/menu-music.mp3`, ...fx.map(([n]) => `-i ${s(n)}`)].join(' ');
    let fc = `[1:a]atrim=0:5.4,afade=t=out:st=4.8:d=0.6,volume=0.8[m1];[2:a]atrim=0:20,afade=t=in:d=0.4,afade=t=out:st=19.3:d=0.7,volume=0.75,adelay=5000|5000[m2];[3:a]atrim=0:5,afade=t=in:d=0.4,afade=t=out:st=4.2:d=0.8,volume=0.8,adelay=25000|25000[m3];`;
    fx.forEach(([n, at], i) => { fc += `[${i + 4}:a]aresample=44100,aformat=channel_layouts=stereo,adelay=${Math.round(at * 1000)}|${Math.round(at * 1000)}[f${i}];`; });
    fc += `[m1][m2][m3]${fx.map((_, i) => `[f${i}]`).join('')}amix=inputs=${3 + fx.length}:normalize=0,atrim=0:30,alimiter=limit=0.95[a]`;
    execSync(`ffmpeg -y -loglevel error ${inputs} -filter_complex "${fc}" -map 0:v -map "[a]" -c:v copy -c:a aac -b:a 160k -shortest -movflags +faststart ${out}/gameplay-30s-${lang}.mp4`);
    execSync(`ffmpeg -y -loglevel error -i ${out}/gameplay-30s-${lang}.mp4 -vf "select=eq(n\\,60)+eq(n\\,195)+eq(n\\,345)+eq(n\\,500)+eq(n\\,660)+eq(n\\,840),scale=180:320,tile=6x1" -frames:v 1 ${out}/gameplay-${lang}-strip.jpg`);
  } catch (e) { errors.push(`ffmpeg ${lang}: ${e.message}`); }
}
await browser.close();
writeFileSync(out + '/log.txt', 'errors: ' + JSON.stringify(errors, null, 1) + '\n');
console.log('video done', errors);
