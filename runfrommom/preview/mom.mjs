// Renders Mom from the game (prayer garment, hem in the left hand, slipper in the right) in a few poses.
// Usage: node mom.mjs <path to index.html> <out dir>
import puppeteer from 'puppeteer-core';
import { mkdirSync } from 'fs';
import { resolve } from 'path';
const page = 'file://' + resolve(process.argv[2]);
const out = resolve(process.argv[3] || 'mom'); mkdirSync(out, { recursive: true });
const browser = await puppeteer.launch({ executablePath: process.env.CHROME || '/usr/bin/google-chrome',
  args: ['--no-sandbox', '--allow-file-access-from-files', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const wait = ms => new Promise(r => setTimeout(r, ms));
// name, y rotation, run time (null = standing)
const shots = [['mom-front', Math.PI + .35, null], ['mom-run-1', Math.PI + .6, 0.0], ['mom-run-2', Math.PI + .6, 0.11], ['mom-run-3', Math.PI + .6, 0.2], ['mom-side', Math.PI + 1.45, 0.05], ['mom-back', .5, 0.12]];
const errors = [];
for (const [name, ry, rt] of shots) {
  const p = await browser.newPage();
  p.on('pageerror', e => errors.push(name + ': ' + e.message));
  await p.setViewport({ width: 600, height: 900, deviceScaleFactor: 2 });
  await p.evaluateOnNewDocument((ry, rt) => {
    localStorage.setItem('ihrab_seen', JSON.stringify({ tut: 1, move: 1 })); localStorage.setItem('ihrab_q', '0');
    let T;
    Object.defineProperty(window, 'THREE', { configurable: true, get() { return T; }, set(v) {
      T = v; let wrapped;
      Object.defineProperty(v, 'WebGLRenderer', { configurable: true, enumerable: true, get() { return wrapped; }, set(R) { wrapped = function (o) { const r = new R(Object.assign({}, o, { alpha: true, preserveDrawingBuffer: true })); const render = r.render.bind(r);
        r.render = (scene, cam) => {
          const mom = window.__mom && window.__mom();
          if (window.__portrait && mom) {
            scene.background = null; scene.fog = null; r.setClearColor(0x000000, 0);
            for (const c of scene.children) if (!c.isLight && c !== mom) c.visible = false;
            mom.visible = true; mom.position.set(0, 0, 0); mom.rotation.set(0, ry, 0);
            if (rt !== null) { mom.userData.ph = 0; mom.userData.raise = true; window.__animRun(mom, rt, 12, .9); }
            cam.fov = 22; cam.aspect = 600 / 900; cam.updateProjectionMatrix();
            cam.position.set(0, 1.25, -7.4); cam.lookAt(0, 1.05, 0);
          }
          return render(scene, cam);
        };
        return r; }; } });
    } });
  }, ry, rt);
  try {
    await p.goto(page, { waitUntil: 'load', timeout: 60000 });
    await wait(1800);
    await p.evaluate(() => { window.__portrait = true; document.querySelectorAll('*').forEach(e => { if (e.tagName !== 'CANVAS' && e.tagName !== 'BODY' && e.tagName !== 'HTML' && !e.querySelector('canvas')) e.style.visibility = 'hidden'; }); document.body.style.background = '#cfe8f6'; });
    await wait(900);
    await p.screenshot({ path: `${out}/${name}.png` });
  } catch (e) { errors.push(name + ': ' + e.message); }
  await p.close();
}
await browser.close();
console.log('mom done', errors);
