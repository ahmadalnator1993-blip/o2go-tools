// Renders store screenshots of the real game page in headless Chrome, then captioned 1080x1920 store images
// and a short promo video recorded from the real game (needs ffmpeg). Each page starts from its own save.
import puppeteer from 'puppeteer-core';
import { mkdirSync, readFileSync, existsSync } from 'fs';
import { execFileSync } from 'child_process';
import { resolve } from 'path';
const root = resolve(process.argv[2] || '.');
const out = resolve(process.argv[3] || 'shots'); mkdirSync(out, { recursive: true });
const capDir = resolve(out, '../captioned'); mkdirSync(capDir, { recursive: true });
const vidDir = resolve(out, '../video'); mkdirSync(vidDir, { recursive: true });
const page0 = 'file://' + root + '/app/src/main/assets/index.html?shot=1';
const autoplay = `window.__auto = function (id, speed) {
  __shot.start(id);
  setInterval(() => {
    const E = __shot.E; if (!E || E.s.status !== 'play') return;
    const h = E.hint();
    if (!h) { const i = E.s.lanes.findIndex(l => l.length && !l[0].pot); if (i >= 0) E.launch({ t: 'lane', i }); return; }
    if (h.kind === 'send') { const b = E.boatAt(h.a); if (E.launch(h.a) === '') __shot.view.noteLaunch(h.a, b.id); }
    else E.mix(h.a, h.b);
  }, speed || 300);
};`;
const museumSave = `(function(){ const m = [12,11,10,9,8,7,6,5,4].map(i => { const l = TH.build(i); return { id: i, name: l.name, N: l.spec.N, g: l.grid.join('') }; });
  const stars = {}; for (let i = 1; i <= 40; i++) stars[i] = 3;
  const wk = TH.isoWeek(new Date()).week, w = {}; w[wk] = { 1: 1, 2: 1 };
  localStorage.setItem('tintharbor.v1', JSON.stringify({ coins: 640, level: 41, museum: m, stars, weekly: w, town: { light: 3, boat: 3, bake: 2, paint: 2, clock: 1, garden: 3, cafe: 1 }, gift: { last: '', streak: 3 } })); })();`;
const shots = [
  ['01-play', autoplay + '__auto(9)', 4200, null, 'Sail the boats. Paint the picture.'],
  ['02-mix', autoplay + '__auto(14)', 6500, null, 'Mix paint to make new colors'],
  ['03-obstacles', autoplay + '__auto(26)', 7000, null, 'Crack ice, open crates, beat the boss'],
  ['04-town', museumSave + 'location.reload()', 900, '__shot.town()', 'Earn stars. Rebuild the harbor town.'],
  ['05-weekly', museumSave + 'location.reload()', 900, '__shot.weeklyScreen()', 'A new big picture every week'],
  ['06-museum', museumSave + 'location.reload()', 900, '__shot.museum()', 'Fill your own picture museum'],
  ['07-home', museumSave + 'location.reload()', 900, '__shot.home()', 'Calm, offline, no forced ads'],
];
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome', args: ['--no-sandbox', '--allow-file-access-from-files', '--autoplay-policy=no-user-gesture-required'] });
const errors = [];
async function fresh(name) {
  const ctx = await browser.createBrowserContext();
  const p = await ctx.newPage();
  p.on('pageerror', (e) => errors.push(name + ': ' + e.message));
  p.on('console', (m) => { if (m.type() === 'error') errors.push(name + ': ' + m.text()); });
  await p.setViewport({ width: 412, height: 915, deviceScaleFactor: 2, isMobile: true, hasTouch: true });
  await p.goto(page0, { waitUntil: 'load' });
  await new Promise((r) => setTimeout(r, 500));
  return { ctx, p };
}
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
for (const [name, js, ms, js2] of shots) {
  const { ctx, p } = await fresh(name);
  await p.evaluate(js); await wait(ms);
  if (js2) { await p.evaluate(js2); await wait(900); }
  await p.screenshot({ path: `${out}/${name}.png` });
  await ctx.close();
}

// captioned store images, 1080x1920
const cap = await browser.newPage();
await cap.setViewport({ width: 540, height: 960, deviceScaleFactor: 2 });
for (const [name, , , , text] of shots) {
  const img = 'data:image/png;base64,' + readFileSync(`${out}/${name}.png`).toString('base64');
  await cap.setContent(`<html><body style="margin:0;width:540px;height:960px;overflow:hidden;background:linear-gradient(160deg,#FFE3B8,#FFC98A 55%,#7CC6F2);font-family:system-ui,sans-serif;display:flex;flex-direction:column;align-items:center">
    <h1 style="margin:46px 34px 26px;font-size:40px;line-height:1.1;font-weight:900;color:#2C3145;text-align:center;text-shadow:0 3px 0 rgba(255,255,255,.7)">${text}</h1>
    <img src="${img}" style="width:372px;border-radius:34px;border:8px solid #2C3145;box-shadow:0 18px 40px rgba(0,0,0,.25)">
  </body></html>`, { waitUntil: 'load' });
  await wait(200);
  await cap.screenshot({ path: `${capDir}/${name}.png` });
}

const f = await browser.newPage();
await f.setViewport({ width: 1024, height: 500 });
await f.goto('file://' + root + '/tools/feature.html', { waitUntil: 'load' });
await wait(400);
await f.screenshot({ path: `${out}/feature-graphic-1024x500.png` });

// promo video: frames of the real game, joined by ffmpeg into a 1080x1920 mp4
let ff = false; try { execFileSync('ffmpeg', ['-version'], { stdio: 'ignore' }); ff = true; } catch (_) { console.log('ffmpeg missing: no video'); }
if (ff) {
  const frames = resolve(vidDir, 'frames'); mkdirSync(frames, { recursive: true });
  const { ctx, p } = await fresh('video');
  await p.setViewport({ width: 405, height: 720, deviceScaleFactor: 2, isMobile: true, hasTouch: true });
  await p.evaluate(museumSave + 'location.reload()'); await wait(900);
  await p.evaluate(autoplay);
  let n = 0;
  const grab = async (sec) => { const end = Date.now() + sec * 1000; while (Date.now() < end) { await p.screenshot({ path: `${frames}/f${String(n++).padStart(5, '0')}.jpg`, type: 'jpeg', quality: 85 }); } };
  await p.evaluate('__shot.home()'); await grab(2);
  await p.evaluate('__auto(5, 220)'); await grab(9);
  await p.evaluate('__auto(26, 220)'); await grab(9);
  await p.evaluate('__shot.town()'); await grab(3);
  await p.evaluate('document.getElementById("modal").classList.add("hide");__shot.weeklyScreen()'); await grab(3);
  await ctx.close();
  const fps = Math.max(4, Math.round(n / 26));
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(fps), '-i', `${frames}/f%05d.jpg`,
    '-vf', 'scale=1080:1920:force_original_aspect_ratio=decrease,pad=1080:1920:(ow-iw)/2:(oh-ih)/2:color=0xFFE9C9,fps=30,format=yuv420p',
    '-c:v', 'libx264', '-crf', '22', '-movflags', '+faststart', `${vidDir}/tint-harbor-promo.mp4`]);
  execFileSync('rm', ['-rf', frames]);
  console.log('video ok, frames', n, 'fps', fps, existsSync(`${vidDir}/tint-harbor-promo.mp4`));
}
await browser.close();
if (errors.length) { console.error('PAGE ERRORS:\n' + errors.join('\n')); process.exit(1); }
console.log('screenshots ok');
