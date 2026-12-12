#!/usr/bin/env python3
"""Build Play Store assets for an app: python3 apps/tools/store_assets.py <short> <raw_shots_dir> <out_dir>

Uses apps/<short>/store.json + icon.svg + raw 1080x1920 screenshots from webtest.py. Writes into <out_dir>:
icon-512.png, feature-graphic-1024x500.png, screenshots/{ar,en}-N.png (1080x1920), listing-en.txt, listing-ar.txt,
data-safety.md, content-rating.md
"""
import base64, json, os, shutil, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FONT = "'Noto Sans Arabic','Noto Sans',system-ui,'DejaVu Sans',sans-serif"


def b64(path):
    return 'data:image/png;base64,' + base64.b64encode(open(path, 'rb').read()).decode()


def main():
    short, raw, out = sys.argv[1:4]
    cfg = json.load(open(os.path.join(ROOT, 'apps', short, 'store.json'), encoding='utf-8'))
    app = json.load(open(os.path.join(ROOT, 'apps', short, 'app.json'), encoding='utf-8'))
    svg = open(os.path.join(ROOT, 'apps', short, 'icon.svg'), encoding='utf-8').read()
    os.makedirs(os.path.join(out, 'screenshots'), exist_ok=True)
    c1, c2 = cfg['colors']
    from playwright.sync_api import sync_playwright
    with sync_playwright() as p:
        b = p.chromium.launch()
        pg = b.new_page(viewport={'width': 512, 'height': 512})
        pg.set_content('<body style="margin:0">' + svg.replace('<svg ', '<svg width="512" height="512" ', 1) + '</body>')
        pg.screenshot(path=os.path.join(out, 'icon-512.png'))

        # feature graphic 1024x500
        icon = svg.replace('<svg ', '<svg width="230" height="230" ', 1)
        pg.set_viewport_size({'width': 1024, 'height': 500})
        pg.set_content(f'''<body style="margin:0;font-family:{FONT}"><div style="width:1024px;height:500px;background:linear-gradient(135deg,{c1},{c2});display:flex;align-items:center;gap:48px;padding:0 70px;box-sizing:border-box;color:#fff;position:relative;overflow:hidden">
<div style="position:absolute;right:-120px;top:-120px;width:420px;height:420px;border-radius:50%;background:rgba(255,255,255,.07)"></div>
<div style="position:absolute;left:380px;bottom:-200px;width:380px;height:380px;border-radius:50%;background:rgba(255,255,255,.05)"></div>
<div style="width:230px;height:230px;border-radius:52px;overflow:hidden;box-shadow:0 20px 50px rgba(0,0,0,.3);flex:none">{icon}</div>
<div style="position:relative"><div style="font-size:58px;font-weight:800;line-height:1.1">{cfg['name']['en'].split(':')[0]}</div>
<div style="font-size:44px;font-weight:800;line-height:1.3;color:{cfg['accent']}" dir="rtl">{cfg['name']['ar'].split(':')[0]}</div>
<div style="font-size:25px;margin-top:16px;opacity:.95;max-width:560px">{cfg['tagline']['en']}</div>
<div style="font-size:25px;margin-top:6px;opacity:.95;max-width:560px" dir="rtl">{cfg['tagline']['ar']}</div></div></div></body>''')
        pg.wait_for_timeout(300)
        pg.screenshot(path=os.path.join(out, 'feature-graphic-1024x500.png'))

        # framed phone screenshots 1080x1920
        pg2 = b.new_page(viewport={'width': 360, 'height': 640}, device_scale_factor=3)
        for lang in ('ar', 'en'):
            for i, name in enumerate(cfg['shots'][lang]):
                head = cfg['heads'][lang][i]
                pg2.set_content(f'''<body style="margin:0;font-family:{FONT}"><div dir="{'rtl' if lang == 'ar' else 'ltr'}" style="width:360px;height:640px;background:linear-gradient(160deg,{c1},{c2});display:flex;flex-direction:column;align-items:center;overflow:hidden;color:#fff">
<div style="font-size:25px;font-weight:800;text-align:center;padding:34px 22px 18px;line-height:1.3">{head}</div>
<div style="width:276px;border-radius:30px;padding:7px;background:#111;box-shadow:0 18px 40px rgba(0,0,0,.35)"><img src="{b64(os.path.join(raw, name + '.png'))}" style="width:262px;display:block;border-radius:24px"></div></div></body>''')
                pg2.wait_for_timeout(150)
                pg2.screenshot(path=os.path.join(out, 'screenshots', f'{lang}-{i + 1}.png'))
        b.close()

    for lang in ('en', 'ar'):
        with open(os.path.join(out, f'listing-{lang}.txt'), 'w', encoding='utf-8') as f:
            f.write(f"App name ({len(cfg['name'][lang])}/30):\n{cfg['name'][lang]}\n\n")
            f.write(f"Short description ({len(cfg['short'][lang])}/80):\n{cfg['short'][lang]}\n\n")
            f.write(f"Full description ({len(cfg['full'][lang])}/4000):\n{cfg['full'][lang]}\n")

    loc_note = ('- Location: the app reads APPROXIMATE location only when the user taps "Use my location". It is used on the device to calculate '
                'prayer times and is NOT sent off the device, so it is not "collected" by the developer. (AdMob may still infer approximate location from IP — see below.)\n'
                if cfg.get('location') else '')
    with open(os.path.join(out, 'data-safety.md'), 'w', encoding='utf-8') as f:
        f.write(f"""# Data safety answers — {cfg['name']['en']} ({app['package']})

Based on what the app does, plus Google's published disclosure for the Google Mobile Ads SDK (AdMob) and UMP.
Re-check Google's page "Google Mobile Ads SDK — data disclosure" before submitting; Google updates it.

**Does your app collect or share any of the required user data types?** Yes (only through the AdMob SDK).
**Is all of the user data collected by your app encrypted in transit?** Yes.
**Do you provide a way for users to request that their data is deleted?** No developer-held data. Everything the user creates stays on the device and is removed by clearing app data / uninstalling. (Answer: "No" + explain in the privacy policy, which already says this.)

## Data types (all from the AdMob SDK, purpose: Advertising or marketing, Analytics, Fraud prevention/security)
| Data type | Collected | Shared | Optional? |
|---|---|---|---|
| Location → Approximate location (IP-based, by AdMob) | Yes | Yes | No |
| App activity → App interactions | Yes | Yes | No |
| App info and performance → Crash logs, Diagnostics | Yes | Yes | No |
| Device or other IDs (Advertising ID) | Yes | Yes | No |

Not collected: name, email, contacts, photos/videos, files, messages, health, financial info (purchases go through Google Play Billing, which is exempt), precise location.

## Notes
{loc_note}- Content the user types (captions, prices, settings) stays on the device only — not collected.
- Account creation: none. Login: none.
- Ads: **Yes, the app contains ads** (answer this in "App content → Ads").
- Privacy policy URL: https://ahmadalnator1993-blip.github.io/o2go-tools/{short}/privacy.html
""")
    with open(os.path.join(out, 'content-rating.md'), 'w', encoding='utf-8') as f:
        f.write(f"""# Content rating (IARC questionnaire) — {cfg['name']['en']}

- Category: **"All other app types"** (utility — not a game, not social).
- Violence, fear, sexuality, nudity, profanity, drugs, alcohol, tobacco, gambling: **No** to all.
- User-generated content shared with other users / chat: **No**.
- Shares user's location with other users: **No**.
- Allows purchases of digital goods: **Yes** (one-time "Remove ads").
- Contains ads: **Yes** (AdMob banner + interstitial).
- Expected rating: Everyone / PEGI 3 / 3+.

# Target audience (App content → Target audience)
- Choose ages **13–15, 16–17 and 18+** (do NOT tick under-13 groups) — the app is not designed for children and AdMob is configured for general audiences.
- "Could your store listing unintentionally appeal to children?" → No.

# Other App content answers
- Government app: No · Financial features: None · Health: No · News app: No
- COVID-19 contact tracing: No · Data safety: see data-safety.md
- Suggested Play category: {cfg['category']}
""")
    print('store assets ->', out)


if __name__ == '__main__':
    main()
