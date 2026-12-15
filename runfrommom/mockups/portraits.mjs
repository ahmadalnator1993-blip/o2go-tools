// Renders the game's own 3D characters (boy, girl and some outfits) as transparent PNGs for the menu mockups.
// Usage: node portraits.mjs <path to assets/index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'portraits'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
const own = ['b0','b1','b2','b3','b4','b5','b6','b7','b8','g0','g1','g2','g3','g4','g5','g6','g7','g8'];
const shots = [
  ['boy', 'b', 'b0', 'front'], ['girl', 'g', 'g0', 'front'],
  ['boy-hero', 'b', 'b4', 'front'], ['girl-hero', 'g', 'g4', 'front'],
  ['boy-eid', 'b', 'b7', 'front'], ['girl-eid', 'g', 'g7', 'front'],
  ['boy-winter', 'b', 'b8', 'front'], ['girl-summer', 'g', 'g5', 'front'],
  ['boy-run', 'b', 'b0', 'run'], ['girl-run', 'g', 'g0', 'run'],
  ['test-back', 'b', 'b0', 'back'],
];
const errors = [];
for (const [name, ch, outfit, pose] of shots) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(name + ': ' + e.message));
  await p.setViewport({ width: 600, height: 900, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument((ch, outfit, own, pose) => {
    localStorage.setItem('ihrab_char', JSON.stringify(ch));
    localStorage.setItem('ihrab_out', JSON.stringify({ own, cur: { b: ch === 'b' ? outfit : 'b0', g: ch === 'g' ? outfit : 'g0' }, ad: {} }));
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1 })); localStorage.setItem('ihrab_q', '0');
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v;
      // three.js fills its exports in after creating the object, so catch WebGLRenderer when it is assigned
      let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { const r = new R(Object.assign({}, o, { alpha: true, preserveDrawingBuffer: true })); const render = r.render.bind(r);
        r.render = (scene, cam) => {
          const kid = window.__kid && window.__kid();
          if (window.__portrait && kid) {
            scene.background = null; scene.fog = null; r.setClearColor(0x000000, 0);
            for (const c of scene.children) if (!c.isLight && c !== kid) c.visible = false;
            kid.visible = true; kid.position.set(0, 0, 0);
            if (pose === 'front') { kid.rotation.set(0, Math.PI + .35, 0); }
            else if (pose === 'back') { kid.rotation.set(0, .35, 0); }
            else { kid.rotation.set(0, Math.PI + .6, 0); const u = kid.userData, t = 0.35; u.legL.rotation.x = -.9; u.legR.rotation.x = .7; u.armL.rotation.x = .9; u.armR.rotation.x = -1.0; u.torso && (u.torso.rotation.x = -.15); }
            cam.fov = 30; cam.aspect = 600 / 900; cam.updateProjectionMatrix();
            cam.position.set(0, 1.15, -6.2); cam.lookAt(0, .92, 0);
          }
          return render(scene, cam);
        };
        return r; }; } });
    } });
  }, ch, outfit, own, pose);
  try {
    await p.goto(page, { waitUntil: 'load', timeout: 60000 });
    await wait(1800);
    await p.addStyleTag({ content: 'body,html{background:transparent!important} body>*:not(canvas){visibility:hidden!important} canvas{visibility:visible!important}' });
    await p.evaluate(() => { window.__portrait = true; document.querySelectorAll('*').forEach(e => { if (e.tagName !== 'CANVAS' && e.tagName !== 'BODY' && e.tagName !== 'HTML' && !e.querySelector('canvas')) e.style.visibility = 'hidden'; }); });
    await wait(900);
    await p.screenshot({ path: `${out}/${name}.png`, omitBackground: true });
  } catch (e) { errors.push(name + ': ' + e.message); }
  await p.close();
}
await browser.close();
console.log('portraits done', errors);
