#!/usr/bin/env python3
"""Smoke-test an app's web UI in headless Chromium and take screenshots.

Usage: python3 apps/tools/webtest.py <short> <outdir> [--store]
Reads apps/<short>/shots.json: {"seed": {localStorage key: value}, "shots": [{"name","lang","tab","actions":[js...],"dark"}]}
Fails (exit 1) on any console error / page error. With --store, screenshots are 1080x1920 (360x640 @3x).
"""
import json, os, sys, http.server, threading, functools

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def main():
    short, outdir = sys.argv[1], sys.argv[2]
    os.makedirs(outdir, exist_ok=True)
    assets = os.path.join(ROOT, 'android', short, 'app/src/main/assets')
    spec = json.load(open(os.path.join(ROOT, 'apps', short, 'shots.json'), encoding='utf-8'))
    class Quiet(http.server.SimpleHTTPRequestHandler):
        def log_message(self, *a):
            pass
    handler = functools.partial(Quiet, directory=assets)
    srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler)
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    port = srv.server_address[1]
    from playwright.sync_api import sync_playwright
    errors = []
    with sync_playwright() as p:
        b = p.chromium.launch()
        for s in spec['shots']:
            ctx = b.new_context(viewport={'width': 360, 'height': 640}, device_scale_factor=3,
                                color_scheme='dark' if s.get('dark') else 'light', locale='ar' if s['lang'] == 'ar' else 'en-US',
                                timezone_id=spec.get('timezone', 'Asia/Amman'))
            seed = s.get('seed', spec.get('seed', {}))
            ctx.add_init_script('(() => { const s = %s; for (const k in s) localStorage.setItem(k, JSON.stringify(s[k])); })();' % json.dumps(seed))
            if spec.get('fixed_time'):
                ctx.add_init_script('(() => { const T0 = %d, real = Date.now(); const D = Date; class FD extends D { constructor(...a) { if (a.length) super(...a); else super(T0 + (D.now() - real)); } static now() { return T0 + (D.now() - real); } } window.Date = FD; })();' % spec['fixed_time'])
            pg = ctx.new_page()
            pg.on('console', lambda m, n=s['name']: m.type == 'error' and errors.append(f'{n}: {m.text}'))
            pg.on('pageerror', lambda e, n=s['name']: errors.append(f'{n}: {e}'))
            url = f'http://127.0.0.1:{port}/index.html?lang={s["lang"]}' + (f'&tab={s["tab"]}' if s.get('tab') else '')
            pg.goto(url)
            pg.wait_for_timeout(600)
            for a in s.get('actions', []):
                pg.evaluate(a)
                pg.wait_for_timeout(350)
            pg.wait_for_timeout(400)
            pg.screenshot(path=os.path.join(outdir, s['name'] + '.png'))
            ctx.close()
        b.close()
    srv.shutdown()
    if errors:
        print('CONSOLE ERRORS:\n' + '\n'.join(errors))
        sys.exit(1)
    print('ok', len(spec['shots']), 'screens, no console errors')


if __name__ == '__main__':
    main()
