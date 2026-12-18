# App registry

Every app Ahmad has built, so the weekly run never repeats an idea. Newest first.
Categories: **creator** (tools for content creators) · **utility** (everyday utilities) · **arabic** (Arabic / Islamic apps) · **game** (simple casual games).

How the weekly apps are built: `apps/<short>/app.json` + `icon.svg` → `python3 apps/tools/gen_android.py <short>` generates `android/<short>/` (WebView shell, AdMob banner + capped interstitial, UMP consent, Play Billing `remove_ads`). UI lives in `android/<short>/app/src/main/assets/`. CI: `.github/workflows/build-weekly-apps.yml` → `apk/<AppName>/`. Privacy pages: `<short>/privacy.html` (GitHub Pages).
Upload keystores are **never** in the repo — Ahmad keeps them.

## Weekly apps

| Date | App (store name) | Package | Category | Idea | Status | AdMob app / banner / interstitial |
|---|---|---|---|---|---|---|
| 2026-12-12 | Mawaqeet – Prayer Times & Qibla (مواقيت) | com.ahmad.mawaqeet | arabic | Offline prayer times (Umm al-Qura, MWL, Egypt, Karachi, ISNA, Kuwait, Qatar), monthly table, Hijri date, Qibla compass, prayer notifications | ready, not published | TEST IDs — real ad units still needed |
| 2026-12-12 | FitPost – Caption Counter (فِت بوست) | com.ahmad.fitpost | creator | Caption/hashtag counter that checks the limits of 9 platforms (IG 2,200 + 5 hashtags, X weighted, TikTok, YouTube…), preview, hashtag sets, drafts | ready, not published | TEST IDs — real ad units still needed |
| 2026-12-12 | Arkhas – Which Is Cheaper? (أرخص) | com.ahmad.arkhas | utility | Unit-price comparison (per kg / L / piece, up to 6 options) + percent-off and buy-X-get-Y calculators, saved comparisons | ready, not published | TEST IDs — real ad units still needed |

## Earlier apps (not part of the weekly series)

| App | Package | Category | Notes |
|---|---|---|---|
| Halaqat – Short Drama Series (حلقات) | com.techevo.halaqat | creator | Own micro-drama app (Android `android/halaqat` + iOS `ios-halaqat`, shared UI `halaqat/web`, remote catalog `halaqat/catalog.json`). 3 series (عنبر، الصهر، عقد سنة), first 3 eps free, unlock by rewarded ad / coins / VIP. Placeholder videos. TEST ad IDs + proposed prices, not published |
| TrustTalk | com.ahmad.trusttalk | creator | Teleprompter selfie video, filters, voice FX (`android/prompter`) |
| TrustTalk Captions | com.ahmad.ttcaptions | creator | Auto captions for videos (`android/captions`) |
| Whisker Bean Café | com.techevo.whiskerbean | game | Cat café game (`android/catcafe`) |
| Tint Harbor | com.techevo.tintharbor | game | Colour puzzle game (branch `tint-harbor`) |

## Ideas already used — do not repeat
prayer times / qibla / hijri date · caption & hashtag counter · unit price comparison / discount calculator · teleprompter · video captions · cat café game · colour puzzle
