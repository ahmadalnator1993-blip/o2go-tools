# MomNext status

## V4 menus and screens (branch claude-ui, 2026-12-17)
Only what was run is marked PASS. Not compiled in Unity yet on this branch: it calls `Monetize` (written on another branch), so it compiles only after the merge.

| Part | State | Evidence |
|---|---|---|
| UI kit: chunky glossy buttons, panels, pills, round icon buttons, badges, popups with ribbon, switches, toasts, tweens (unscaled time), screen fades | WRITTEN, not compiled | `Runtime/UiKit.cs`, `Runtime/UiTween.cs` |
| 62 original UI sprites (frames and 49 sticker icons), drawn by our own script | PASS (generated, looked at) | `Tools/make_ui_sprites.py` -> `Resources/UI/`, 9-slice borders in `Editor/UiSpriteImport.cs` |
| Main menu: hero in the middle, logo, coins and gems with +, TAP TO PLAY (endless), side buttons (shop, room, missions, daily gift, wheel, heroes), modes, settings | WRITTEN, not compiled | `Runtime/MainMenuView.cs`, `Runtime/MenuHub.cs` |
| Shop tabs (coin packs, no ads, season pass, gems to coins, upgrades, pets, free chest by rewarded ad), daily gift (7 days, x2 by ad), lucky wheel (1 free + 2 by ad), missions (swap for 100 coins or an ad), settings, pause, credits | WRITTEN, not compiled | `ShopView.cs`, `RewardViews.cs`, `MenuPopups.cs`, `SettingsView.cs` |
| Run HUD restyle with pause and mute; result screen with big score and Double coins (rewarded) | WRITTEN, not compiled | `RunHud.cs`, `ResultView.cs`, `HeroRunHud.cs` |
| Shop rules (`Core/ShopRules.cs`) and the menu strings in five languages (`Core/UiTextMenus.cs`) | PASS (engine-free tests) | PASS: core CI 79/79 on claude-ui (7 new ShopTests), `STATUS-evidence/core-tests.txt` |
| Heavy static font weights (700 and 900) cut from Cairo | script tested on a made-up variable font only (Cairo download blocked here) | `Tools/font_instances.py`, `Tools/get_font.sh` |
| On a phone | NOT RUN | |

## V3: characters, unlocks, languages (2026-12-17)
Only what was run is marked PASS.

| Part | State | Evidence |
|---|---|---|
| 16 heroes (8 boys, 8 girls), abilities, unlock routes (metres, coins, rewarded test ads, gems), atomic save with backup and `ihrab_hero` migration | PASS (engine-free tests) | core CI 72/72 and Unity EditMode 70/70 (before the language tests were added) |
| 42 cast models from Blender 4.2.3 (16 heroes, 13 adults, kids, pets, 7 rides, slipper), rig, 32 clips per hero, LOD0/LOD1, editable .blend | PASS (built) | `MomNext Blender cast` runs, `Blender/out/cast/` (fbx, blend, previews) |
| Cast prefabs with Animator controllers in Unity | PASS | Unity debug APK build 2026-12-17 |
| Hero select screen, 360° drag, swipe, stats vs classic, requirements, coin and gem confirm, test ad, celebration | PASS on Linux capture | `STATUS-evidence/capture/heroes.mp4` |
| Run HUD (excuse, double jump, ride, shield), ride models, puddles, event cast on the pavement | Built into the APK; seen only through the autopilot capture | `STATUS-evidence/capture/endless.mp4` |
| Five languages (Arabic, English, Spanish, French, Turkish), language screen with the logo on first launch and from the menu; Arab hero names in Arabic, English names in the others | PASS (text tests) | core tests `Spanish_French_And_Turkish_...`, `Arabic_Keeps_Arab_Hero_Names_...` |
| Real in-app purchases (Play Billing 8: no_ads, coins_1000/3000/8000, season_pass, hero products when they exist on Play) | BUILT, Unity/Gradle compile PENDING | `Runtime/Monetize.cs`, `Plugins/Android/MomMonetize.java`, `Editor/MonetizeAndroid.cs`; rules in `Core/Monetization.cs`, 11 core tests PASS (core CI run 50101938728, 83/83). Works only in a build installed from Play under com.techevo.runfromyourmom; the debug APK answers "store not available" |
| Real ads (AdMob rewarded + UMP consent) | BUILT, Unity/Gradle compile PENDING | debug APK uses Google test ids; `AndroidBuild.BuildReleaseAab` uses the real ids (MOM_REAL_ADS); Editor/Linux shows a fake test ad. Plugin Java compiled locally against hand-written API stubs only |
| Phone test on a real device | NOT RUN | |

Gaps: Generic rig (no foot IK); faces use bones, not blend shapes; heroes share motion types; the old web game's save can't be read from the WebView.

Updated 2026-12-16 by the implementing session (endless, Roadmap step 1, added at the end of the day). Only results that were actually run are marked PASS.

## Environment evidence (this server)
| Tool | Found | Evidence |
|---|---|---|
| Unity 6 editor | No | `which unity Unity unity-editor` empty, no Hub install |
| Android SDK / NDK / adb | No | `which adb sdkmanager` empty |
| Blender | No locally | runs on GitHub Actions instead: Blender 4.2.3 LTS from download.blender.org (`.github/workflows/momnext-blender.yml`) |
| .NET | No locally | engine-free core compiled and tested on GitHub Actions with .NET 8, C# 9 (`.github/workflows/momnext-core.yml`) |
| ffmpeg, python3, git | Yes | used for audio conversion and checks |

Unity compilation and the Android build run on GitHub Actions with game-ci once the owner adds `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` as repository secrets (`.github/workflows/momnext-unity.yml`). Until then that workflow reports "secrets are not set" and builds nothing. **Unity compilation: PENDING.**

## Reference check
`python3 Tools/check.py` → `PASS: reference hashes, timeline, branch data and voice table. Unity runtime not tested.`
The package arrived without Reference/assets; `Reference/assets/index.html` was taken from repo commit 98318ae and matches SHA256 3fb716ea…; three.min.js and every audio file in the repo match `Reference/SHA256.txt`.
`UnityStarter/RunRules.cs` was not in the package. `Core/RunRules.cs` is written from Design/01-Port.md instead.

## Completed files
- `Blender/build_characters.py`: boy, girl, Mom (white isdal + white headscarf). One fused skin per body, distance-weighted 21–23 bone rig, face (eyes, brows, mouth bones), clips Idle, Run, Jump, Slide, Stumble, LookBackLaugh, Throw (Mom), three poses. Exports .blend, .fbx, .glb and preview renders to `Blender/out/`.
- `NextUnity/Assets/MomNext/Core/` (no engine types): RunRules + RunnerSim, InputBuffer (120 ms), HaraData (Hara.json), VoiceTable (Voices.csv), HaraDirector (one director for all damage, timers and events; fixed 120 Hz tick), FairGenerator (seeded, 8 retries then recovery row), ArabicText (letter joining + RTL order), MiniJson.
- `Runtime/`: HaraGame, CameraRig (speed FOV, reduced motion, shake), DecorFade, CharacterRig, SwipeInput (ignores gestures that start on UI), SafeArea, HaraHud, HaraPalette (pooled hazards), StreetLoop, ArabicLabel/ArabicStatic.
- `Editor/`: HaraSceneBuilder (MomNext > Build Hara Scene), AndroidBuild (debug APK, app ID `com.techevo.runfrommom.next.debug`, debug signing only), CharacterImport.
- `Tests/EditMode/CoreTests.cs`: 22 tests, same files run in Unity Test Runner and in .NET CI.
- Endless (Roadmap step 1), see the section "Endless" below: `Core/Sections.cs`, `Core/EndlessDirector.cs`, `Core/UiText.cs`, `Runtime/EndlessStreet.cs`, `Runtime/Weather.cs`, `Tests/EditMode/EndlessTests.cs` (17 tests).
- `Tools/`: check.py, import_audio.sh (owner's .m4a → .ogg, originals untouched), sync_characters.sh, get_font.sh (Cairo, OFL), coretests/CoreTests.csproj.

## Exact commands
```
python3 momnext/Tools/check.py
cd momnext/Tools/coretests && dotnet test                                # engine-free core
blender -b --factory-startup -P momnext/Blender/build_characters.py -- momnext/Blender/out
momnext/Tools/import_audio.sh && momnext/Tools/sync_characters.sh && momnext/Tools/get_font.sh
Unity -batchmode -quit -projectPath momnext/NextUnity -executeMethod MomNext.EditorTools.HaraSceneBuilder.Build
Unity -batchmode -quit -projectPath momnext/NextUnity -runTests -testPlatform EditMode -testResults results.xml
Unity -batchmode -quit -projectPath momnext/NextUnity -buildTarget Android -executeMethod MomNext.EditorTools.AndroidBuild.BuildDebugApk -apkPath Builds/Android/MomNext-debug.apk
```
Unity version pinned: 6000.0.32f1, URP 17.0.3.

## Observed results
| Check | Result | Evidence |
|---|---|---|
| Blender build, three characters | PASS (run 49833180807) | `CHAR boy tris~21514 bones=21`, `girl ~22618/22`, `mom ~21034/23`, `BLENDER BUILD OK` |
| Core tests (.NET 8) with endless | 39/39 PASS on run 49914889307 (commit 47fb3dd): the 22 Hara tests unchanged + 17 endless tests. Run 49913073672 (commit 1517999) had 38/38 before the no-input/no-jump test was added | `STATUS-evidence/core-tests.txt` |
| Core tests (.NET 8), Hara only | 22/22 PASS on run 49836066438 (commit 17c1a4a). Run 49835261369 had 21/22; the failure was a real bug (re-prompt replaced a prop still on its way), fixed in 17c1a4a | `STATUS-evidence/core-tests.txt` |
| Blender v2 (hair weighting, muted NLA for stills) | PASS (run 49835261408); renders reviewed: skin showed through the hair top, isdal drape too bulky | fixed in 647bddc (run 49837321005, hair OK). Mom rebuilt as one fused isdal+hood skin in 44dcc8c, run 49872631532: `CHAR mom tris~26670 bones=23`; face opening edge still stair-stepped |
| Full demo by test bot | reaches grandma and result, 0 hits, score 620, coins 3, 90.0 s | test log |
| 1000 seeded courses × 3 difficulties | 0 unavoidable rows, 0 fallback rows in 60 000 per difficulty | test log |
| Frame rate 30/60/90/120 Hz | identical outcome | test log |
| Unity compile, EditMode in Unity, scene build, APK | NOT RUN (needs Unity secrets). The Unity workflow run 49914889287 on 47fb3dd reports "Unity secrets are not set yet, so the Unity build is skipped": its green tick compiles nothing | — |
| Device performance, 9:16 capture | NOT RUN (needs the APK and a device or emulator) | — |

## Parity matrix (first pass)
| Old (Reference) | Target | Save field | Test | Status |
|---|---|---|---|---|
| LX lanes, JUMP, slide, fast drop | RunRules, RunnerSim | — | RulesTests | ported, tested in .NET |
| tutorial 3350 (time based) | HaraDirector training, clock held, 2 s re-prompt | `momnext_tutorial` | TrainingTests | ported, tested in .NET |
| spawnRow 3011 | FairGenerator | seed in log | FairnessTests | ported, tested in .NET |
| startEvent / nearMiss | perfect dodge, combo, once-per-hazard reward | — | StoryTests | partial |
| openPick start button | safe-area bottom buttons | — | needs device | built, untested |
| capture / offerRevive | result screen separates prank from last hit | `momnext_best` | — | built, untested |
| makeHuman, animRun | Blender rigs + Animator | — | renders | first pass |
| inventory, cosmetics, boxes, boosts, pets, heroes, seasons, letters, weekly | not started | old WebView keys | — | not started |
| storage migration | not started; new app ID cannot read old storage | — | — | not started |

## Missing dependencies
- Unity secrets in GitHub (owner's own account; the session never handles the password).
- A device or emulator run of the Unity APK for frame times and the 9:16 capture.
- Recorded voice lines for Voices.csv (bubbles show the text until then).

## Next action
Run the Unity workflow as soon as the secrets exist: compile Runtime/Editor (endless included, never compiled yet), build the scene, run the EditMode tests inside Unity, then look at the endless set pieces in a 9:16 capture.


## Unity licence routes (16 Dec)
- Route A: game-ci with UNITY_LICENSE (.ulf from Unity Hub) + UNITY_EMAIL + UNITY_PASSWORD.
- Route B: only UNITY_EMAIL + UNITY_PASSWORD, signs in to Unity Hub on the runner (buildalon/unity-setup@v2 + buildalon/activate-unity-license@v2). Untested until the secrets exist; may stop if Unity asks for an email code or 2FA.


## Endless (Roadmap step 1), 16 Dec
Classic endless continues after the 90-second Hara finale (the result screen is skipped when the kid was not caught; `HaraGame.ContinueEndless`, default on), or starts from the menu button "جري بلا نهاية / Endless run". The 90-second story itself is unchanged (HaraDirector only gained `SpeedCurveTime` and three Hazard fields; the 22 Hara tests still pass).

### Files
| File | What |
|---|---|
| `Core/Sections.cs` | `Kinematics` (RunRules speed curve in closed form, so a planned arrival time is one exact spot), `EndlessPlanner`: sections straight, bend (picture only, lanes stay straight), courtyard, rooftop (ramp, 2–3 roof gaps, landing preview, ramp down), restaurant shortcut (optional side lane: table, lamp, table, coins; bonus once), clothesline (full and partial low lines). Breathing and intense sections strictly alternate; intense density ramps by the speed curve and by distance (4 km). Event rotation: shuffled bag of wedding, cat, aunt, uncle, dad (helper or betrayal), school dismissal, rain, blackout, runaway fruit; never the same twice running; events only inside breathing sections with 1.2 s before and 1.5 s after clear of the intense sections |
| `Core/EndlessDirector.cs` | one director for every damage source, timer and event, 120 Hz fixed tick, own clock; `ContinueFrom(HaraDirector)` carries speed-curve time, gap, anger, score, coins, lane; coins; `EndlessProgress` (versioned best distance, banked coins, runs) |
| `Core/Fairness.cs` | new hazard types `RoofGap, Laundry, Cat, Stall, Crowd` mapped through `Moves` (jump / slide / change lane); `FairGenerator.TryAccept` for set-piece and event rows, `NextSparseRow` for breathing rows; `NextRow` and the Hara stream are unchanged |
| `Core/UiText.cs`, `Core/ArabicText.cs` | Arabic + English strings; `ArabicText.Display` reorders Arabic lines one by one and leaves English lines as they are |
| `Runtime/EndlessStreet.cs` | pooled set pieces placed from the plan (bend corner, courtyard modules, roof ramps and decks cut at each gap, restaurant front and canopy, washing-line poles) |
| `Runtime/Weather.cs` | rain (streaks, wet sheen, greyer light) and blackout (dark light, headlight cone on the runner); looks only: grip and timing never change |
| `Runtime/HaraGame.cs`, `HaraHud.cs`, `HaraPalette.cs`, `CameraRig.cs`, `ArabicLabel.cs` | endless loop, rooftop height is visual only, hazard pictures for the new types (roof gap with cyan landing chevrons and a dotted jump arc, plum laundry with chevrons, cat that dashes in over a lane mark shown from far away, wedding stall, pupils), blackout glow strips on every obstacle, best distance + banked coins in PlayerPrefs `momnext_endless_v1`, language toggle `momnext_lang`, one-tap retry back into endless |
| `Editor/HaraSceneBuilder.cs` | builds section prefabs from primitives and procedural materials into `Assets/MomNext/Prefabs/Sections/`, the EndlessStreet, Weather, headlight, Endless and language buttons, distance and best labels |
| `Tests/EditMode/EndlessTests.cs`, `TestData.cs` | 17 tests; the TestData bot gained `Drive(EndlessDirector)` (same reading of the street, plus a two-lane escape) |

### Commands
```
cd momnext/Tools/coretests && dotnet test          # on CI: .github/workflows/momnext-core.yml
gh api -X POST repos/ahmadalnator1993-blip/o2go-tools/actions/workflows/456707782/dispatches -f ref=run-from-your-mom
```

### Measured on CI run 49914889307 (commit 47fb3dd), 39/39 PASS
| Check | Result |
|---|---|
| 1000 seeds × 600 s, plan replayed through `Survivors` with the gaps the runner gets (one tick shorter) | 0 unavoidable rows, from the menu (318 090 rows, 27 335 mandatory) and after the story (321 407 rows, 27 806 mandatory); 0 fallback rows, 0 dropped set-piece or event rows |
| Same 1000 seeds × 600 s in the director itself (both starts) | every planned hazard resolved (475 452 and 484 873); no event within 1 s of a mandatory move; closest 1.60 s |
| Alternation, 300 seeds × 600 s | strict breathing/intense alternation, no mandatory row and no full row in breathing sections, breathing rows ≥ 1 s apart; hazard cells per second intense 1.29 vs breathing 0.24; 59 % of the time intense |
| Same seed at 30 / 60 / 120 Hz | identical run digest from the menu (120 s) and after the story (90 s) |
| Bot at the start difficulty (11 m/s, density 0), 200 seeds × 180 s | 200/200 survive (100 %), 0 hits. With the normal ramp: 200/200 survive 180 s. This bot reads every hazard exactly, so it shows the generator never asks for more than the modelled moves; it is not a measure of human difficulty |
| Controls that hits are real | no input: all 100 seeds caught, 22.9 s on average; the bot with jumping and sliding disabled: 20/20 caught |
| Events and set pieces | all 9 events and all 6 section kinds occur; first nine events are nine different ones; dad's help never closes the gap; every obstacle lit during blackout; restaurant shortcut bonus 50 of 50 when the bot takes it, never twice |
| After the story | own clock from 0, same score/coins/gap/lane, 26.0 m/s (the demo ends at the top of the speed curve), first section a breathing courtyard with no event |

### Decisions to review
- After the story the speed curve continues where the demo left it, which is already the 26 m/s cap; the ramp then comes from distance (difficulty starts at 0.5). From the menu it starts at 11 m/s and difficulty 0.
- Rain is visual only (no lower grip): the fairness model has no grip term, so lowering it would not be provably fair.
- Rooftops raise the picture by 4.5 m; the rules keep one ground height.
- The world z is the director's distance; there is no floating-origin rebase yet (about 15.6 km after 10 minutes at the cap).

### Still unverified
- Unity compilation of every Runtime/Editor change above: PENDING (no Unity licence on CI). Unity API use was checked by reading only.
- Scene build, prefab look, readability of the landing preview, rain and blackout, Arabic/English layout at the four screen sizes: not seen.
- Device frame times with the extra set pieces and pooled hazards: not measured.

## 17 Dec 2026: first real Unity build (Hub sign-in licence)
- Licence: Personal, activated on the GitHub runner with UNITY_EMAIL/UNITY_PASSWORD, no code asked.
- EditMode tests inside Unity 6000.0.32f1: 39/39 pass (all assemblies compile).
- Debug APK built (ARM64 + x86_64, 52 MB), committed as apk/MomNext-debug.apk.
- Emulator: installs, launches, menu renders with correct Arabic (STATUS-evidence/emulator/1-start.png). Gameplay not verified: the CI emulator dies or freezes once the 3D run starts. Not yet tried on a real phone.
