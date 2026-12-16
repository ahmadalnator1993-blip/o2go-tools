# Port map and known regressions

Source paths below refer to Reference/assets/index.html. Inventory.txt indexes functions, literal storage keys and Android calls. The extracted web bundle does not include the Android Studio project, native signing or service configuration.

| Source | Preserve or improve |
|---|---|
| makeHuman 1111, animRun 1190 | Replace separate parts with one rig per body type. Keep appearance choices and outfits. |
| CITY 1239, makeLine around 1541 | Map existing stage identifiers to data assets. Decorative lines pass the camera. Separate their layer from interactive low laundry obstacles. |
| LX 1815, JUMP 2183, reset 2213, update 3338 | Start lanes at −1.9, 0, 1.9 m. Stage one starts at 11 m/s, +0.22 m/s², initial gap 70/100. Match jump 0.66 s, slide 0.75 s and fast drop 0.13 s before tuning. |
| startEvent 2245, nearMiss 3053 | Preserve existing wedding, family interference, hiding, rides and near misses. Extend rewards once per obstacle, do not pay twice. |
| openPick 2766, pickGo 2888 | At 390×844 the Arabic start button was around y=902. Anchor it inside the safe area, with only the choices scrolling. |
| pointer events 2944 | Keep tap left/right, swipe and fast drop. Ignore gestures starting on UI. Reset gestures on interruption. |
| spawnRow 3011, tutorial 3350, ordinary spawning 3460 | Old tutorial advances by elapsed time while ordinary hazards continue. One observed run ended at 118 m and 111 points before training ended. Use one director to control ALL sources of damage, timers and events. |
| capture 3217, offerRevive 3990 | Preserve comedy endings. Separate the original prank from the actual last collision on the result screen. |
| 3729 onwards | Inventory, cosmetics, boxes, boosts, pets, heroes, seasons, letters and weekly play need parity checks. |

Create a row per feature with old identifier, target implementation, save field, test and parity status. Inspect dynamic keys as well. Map WebView storage through a versioned export from the old app when possible. Validate a copy first, migrate once, test rollback and interrupted imports. A new app ID cannot automatically read the old private storage. Preserve earned balances and purchases. Never invent receipts or silently reset progress. Gate ads, billing, reminders, sharing, leaderboard and cloud functionality behind real adapters. Hide unavailable actions. Keep offline gameplay.
