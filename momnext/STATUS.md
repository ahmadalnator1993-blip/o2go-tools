# MomNext status

Updated 2026-12-16 by the implementing session. Only results that were actually run are marked PASS.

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
| Core tests (.NET 8) | 22/22 PASS on run 49836066438 (commit 17c1a4a). Run 49835261369 had 21/22; the failure was a real bug (re-prompt replaced a prop still on its way), fixed in 17c1a4a | `STATUS-evidence/core-tests.txt` |
| Blender v2 (hair weighting, muted NLA for stills) | PASS (run 49835261408); renders reviewed: skin showed through the hair top, isdal drape too bulky | fixed in 647bddc (run 49837321005, hair OK). Mom rebuilt as one fused isdal+hood skin in 44dcc8c, run 49872631532: `CHAR mom tris~26670 bones=23`; face opening edge still stair-stepped |
| Full demo by test bot | reaches grandma and result, 0 hits, score 620, coins 3, 90.0 s | test log |
| 1000 seeded courses × 3 difficulties | 0 unavoidable rows, 0 fallback rows in 60 000 per difficulty | test log |
| Frame rate 30/60/90/120 Hz | identical outcome | test log |
| Unity compile, EditMode in Unity, scene build, APK | NOT RUN (needs Unity secrets) | — |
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
Confirm core tests green after 17c1a4a, review the second Blender render pass, then run the Unity workflow as soon as the secrets exist.


## Unity licence routes (16 Dec)
- Route A: game-ci with UNITY_LICENSE (.ulf from Unity Hub) + UNITY_EMAIL + UNITY_PASSWORD.
- Route B: only UNITY_EMAIL + UNITY_PASSWORD, signs in to Unity Hub on the runner (buildalon/unity-setup@v2 + buildalon/activate-unity-license@v2). Untested until the secrets exist; may stop if Unity asks for an email code or 2FA.
