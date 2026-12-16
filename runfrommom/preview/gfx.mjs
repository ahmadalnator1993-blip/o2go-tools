// Before/after character and street shots for the graphics upgrade.
// Usage: node gfx.mjs <path to game.html> <out dir>   (renders before.html beside it too, if present)
import puppeteer from 'puppeteer-core';
import { mkdirSync, existsSync } from 'fs';
import { resolve, dirname } from 'path';
const after = resolve(process.argv[2]), before = resolve(dirname(after), 'before.html');
const out = resolve(process.argv[3] || 'out', 'gfx'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms)); const errors = [];
// [name, char, who, y rotation, run time or null, zoom on face]
const shots = [
  ['boy', 'b', 'kid', .4, null, false], ['boy-face', 'b', 'kid', .25, null, true], ['boy-run', 'b', 'kid', .6, .1, false],
  ['girl', 'g', 'kid', .4, null, false], ['girl-face', 'g', 'kid', .25, null, true], ['girl-run', 'g', 'kid', .6, .1, false],
  ['mom', 'b', 'mom', .35, null, false], ['mom-face', 'b', 'mom', .2, null, true], ['mom-run', 'b', 'mom', .6, .11, false], ['mom-back', 'b', 'mom', Math.PI + .5, .12, false],
];
const versions = [['after', after]]; if (existsSync(before)) versions.push(['before', before]);
for (const [ver, file] of versions) {
  for (const [name, ch, who, ry, rt, face] of shots) {
    const p = await browser.newPage(); p.on('pageerror', e => errors.push(ver + ' ' + name + ': ' + e.message));
    await p.setViewport({ width: 500, height: 750, deviceScaleFactor: 2 });
    await p.evaluateOnNewDocument((ch, who, ry, rt, face) => {
      localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
      localStorage.setItem('ihrab_char', JSON.stringify(ch));
      let T;
      Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
        T = v; let wrapped;
        Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { const r = new R(Object.assign({}, o, { alpha: true, preserveDrawingBuffer: true })); const render = r.render.bind(r);
          r.render = (scene, cam) => {
            const h = window.__portrait && (who === 'kid' ? window.__kid && window.__kid() : window.__mom && window.__mom());
            if (h && h.parent === scene) {
              scene.background = null; scene.fog = null; r.setClearColor(0x000000, 0);
              for (const c of scene.children) if (!c.isLight && c !== h) c.visible = false;
              h.visible = true; h.position.set(0, 0, 0); h.rotation.set(0, ry, 0);
              if (rt !== null) { h.userData.ph = 0; h.userData.raise = who === 'mom'; window.__animRun(h, rt, 12, .9); }
              const s = h.scale.y || 1; cam.aspect = 500 / 750;
              if (face) { const hp = new v.Vector3(); h.userData.head.getWorldPosition(hp); cam.fov = 9; cam.position.set(0, hp.y + .05, -9); cam.lookAt(0, hp.y + .03, 0); }
              else { cam.fov = 22; cam.position.set(0, 1.5 * s, -10.5 * s); cam.lookAt(0, 1.05 * s, 0); }
              cam.updateProjectionMatrix();
            }
            return render(scene, cam);
          };
          return r; }; } });
      } });
    }, ch, who, ry, rt, face);
    try {
      await p.goto('file://' + file, { waitUntil: 'load', timeout: 60000 }); await wait(1800);
      await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); window.__portrait = true; document.querySelectorAll('*').forEach(e => { if (e.tagName !== 'CANVAS' && e.tagName !== 'BODY' && e.tagName !== 'HTML' && !e.querySelector('canvas')) e.style.visibility = 'hidden'; }); document.body.style.background = '#cfe8f6'; });
      await wait(900); await p.screenshot({ path: `${out}/${ver}-${name}.png` });
    } catch (e) { errors.push(ver + ' ' + name + ': ' + e.message); }
    await p.close();
  }
  // the street during a run
  for (const [name, ch, secs, street] of [['play', 'b', 3], ['play-girl', 'g', 6], ['street', 'b', 4, [1.6, 2.3, 2, 6.4, 2.4, -12]], ['street-left', 'g', 5, [-1.6, 2.3, 2, -6.4, 2.4, -12]]]) {
    const p = await browser.newPage(); p.on('pageerror', e => errors.push(ver + ' ' + name + ': ' + e.message));
    await p.setViewport({ width: 390, height: 844, deviceScaleFactor: 2 });
    await p.evaluateOnNewDocument((ch, street) => {
      localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1, jump: 1, slide: 1 })); localStorage.setItem('ihrab_q', '1'); localStorage.setItem('ihrab_capSeen', 'true');
      localStorage.setItem('ihrab_char', JSON.stringify(ch));
      window.Android = { vibrate() {}, showRewarded: tag => setTimeout(() => window.onRewardResult(tag, true, ''), 30), shareFile() {} };
      let T;
      if (street) Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
        T = v; let wrapped;
        Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { const r = new R(Object.assign({}, o, { preserveDrawingBuffer: true })); const render = r.render.bind(r);
          r.render = (scene, cam) => { if (window.__street) { cam.position.set(street[0], street[1], street[2]); cam.lookAt(street[3], street[4], street[5]); cam.fov = 60; cam.updateProjectionMatrix(); } return render(scene, cam); };
          return r; }; } });
      } });
    }, ch, street || null);
    try {
      await p.goto('file://' + file, { waitUntil: 'load', timeout: 60000 }); await wait(1500);
      await p.evaluate(() => { document.querySelectorAll('.md').forEach(m => { if (m.style.display === 'flex') m.style.display = 'none'; }); window.__ihrab.start(); });
      for (let i = 0; i < secs * 30; i++) await p.evaluate(() => { const S = window.__ihrab.S; if (S) S.gap = 90; window.__ihrab.step(1 / 30); });
      if (street) { await p.evaluate(() => { window.__street = true; document.querySelectorAll('#ui > *, .md, #tip, #hud').forEach(e => e.style.visibility = 'hidden'); }); await wait(400); }
      await wait(300); await p.screenshot({ path: `${out}/${ver}-${name}.png` });
    } catch (e) { errors.push(ver + ' ' + name + ': ' + e.message); }
    await p.close();
  }
}
await browser.close();
console.log('gfx done', JSON.stringify(errors));
