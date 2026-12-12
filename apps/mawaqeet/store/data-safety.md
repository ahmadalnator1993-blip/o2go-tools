# Data safety answers — Mawaqeet: Prayer Times & Qibla (com.ahmad.mawaqeet)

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
- Location: the app reads APPROXIMATE location only when the user taps "Use my location". It is used on the device to calculate prayer times and is NOT sent off the device, so it is not "collected" by the developer. (AdMob may still infer approximate location from IP — see below.)
- Content the user types (captions, prices, settings) stays on the device only — not collected.
- Account creation: none. Login: none.
- Ads: **Yes, the app contains ads** (answer this in "App content → Ads").
- Privacy policy URL: https://ahmadalnator1993-blip.github.io/o2go-tools/mawaqeet/privacy.html
