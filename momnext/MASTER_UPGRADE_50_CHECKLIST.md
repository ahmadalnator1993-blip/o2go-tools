# Run From Mom — Master Upgrade V5: 50-item checklist

Branch: `run-from-your-mom` (code in `momnext/NextUnity/Assets/MomNext`). Paths below are relative to that folder.
Status values follow the spec: NOT STARTED · IN PROGRESS · IMPLEMENTED · TESTED · VISUALLY VERIFIED · BLOCKED BY EXTERNAL DEPENDENCY.
"TESTED" means an automated test covers it (dotnet core tests in CI and/or Unity EditMode). "VISUALLY VERIFIED" means I looked at it in
CI capture frames/video of the real player build. Nothing here is marked done from reading code alone.

Reused from the `codex-mom-v3` branch (reviewed 18 Dec): the "Startled" fear blend-shape method (FearBake), lane bank, landing dip,
vehicle hand/foot IK and menu wave (RunnerActing → `Runtime/RunnerBody.cs`), look-back on Mom's wind-up. Its slipper flight matches ours.
Not merged whole: that branch has parallel versions of Campaign/Heroes/ThobeLift that would overwrite this branch's newer ones.

Ahmad's own decisions that change the spec: «الغرف خلص ملوش داعي» (18 Dec) → the bedroom (item 45) is taken out of the menus, not upgraded.
Nothing is uploaded to any store without his yes.

| # | Item | Status | Source files | Assets | Tests | Visual check | Remaining |
|---|------|--------|--------------|--------|-------|--------------|-----------|
| 01 | Premium cartoon graphics | IN PROGRESS | Runtime/QualityTiers.cs, Runtime/Weather.cs, Runtime/HaraPalette*.cs, Editor/HaraSceneBuilder.cs | Meshy cast + kit | — | captures of earlier builds | SSAO + rim light pass, material review |
| 02 | Cartoon shadows | IN PROGRESS | Runtime/HaraGame.Surprises.cs (drop shadows), QualityTiers | — | — | partly (falling-pot shadow) | contact shadows for carts/vehicles, jump shadow check |
| 03 | Weather and wet surfaces | IMPLEMENTED | Runtime/Weather.cs (rain, puddles, footstep splashes, rain loop sound) | procedural | — | pending capture | wet material sheen |
| 04 | Dynamic time of day | IMPLEMENTED | Runtime/Weather.cs (sunrise→morning→afternoon→sunset→night cycle, windows and lamps glow) | — | — | pending capture | festival lighting preset |
| 05 | Living environments | IN PROGRESS | Runtime/StreetLife.cs (birds, leaves/dust, swaying season decor), laundry lines | procedural | — | VISUALLY VERIFIED partly: decor ropes and bulbs seen in endless capture 033aa28; birds too small to judge | trees, curtains, awnings in wind |
| 06 | Interactive shops | IN PROGRESS | Runtime/HaraPalette.Props.cs, Core/Cast.cs (kaak seller, veg cart) | Meshy props | — | earlier captures | 8 named shop fronts with shopkeeper reactions |
| 07 | Reactive neighbours | IMPLEMENTED | Runtime/StreetLife.cs (pooled watchers turn, laugh/cheer, point), Runtime/EventCast.cs | Meshy cast | — | needs a closer camera: watchers are tiny in the 033aa28 frames | balcony grandmothers, people stepping aside |
| 08 | Secret routes | IN PROGRESS | Core/Sections.cs (roof gaps, rooftop sections) | — | Fairness tests | — | houses/shops/alleys routes |
| 09 | Seasonal themes | VISUALLY VERIFIED | Core/Seasons.cs, Core/UiTextSeasons.cs, Runtime/StreetLife.cs (decor + tokens), HaraGame.SeasonResult | procedural | Tests/EditMode/SeasonTests.cs (5, tokens about 1 in 3 pickups) | Christmas ropes, stars and gift tokens seen in endless/knock capture 033aa28 | season menu panel, season missions screen |
| 10 | Destructible objects | VISUALLY VERIFIED | Runtime/StreetLife.cs Burst (fruit, planks, cardboard, newspapers; 28 pooled, no physics engine) | procedural | — | cardboard bits flying in knock capture 033aa28 | rolling melons/footballs already exist as hazards |
| 11 | Mom's signature run | VISUALLY VERIFIED | Runtime/MomRunPose.cs, Runtime/ThobeLift.cs (left hand gathers hem, legs shown) | Meshy Mom | — | 43f64de: NOT working (animator has no state named Run). Fixed in 1ed7823 (rig state); 033aa28 knock/mom/endless: slipper raised overhead, legs visible, log running=True amount=1 | angry face blend shape |
| 12 | Slipper throw fix | IMPLEMENTED | Runtime/MomWeapons.cs (hand socket, hidden at release, refill), MomRunPose.Throw (release .24 s), HaraGame.Slipper.cs + trail | Meshy slipper | — | 033aa28: throw leaves from her hand with a turquoise trail (endless frames); slow-motion check still to do | multi-angle check |
| 13 | Hero look-back | IMPLEMENTED | Runtime/KidLookBack.cs (every 2.2–4.2 s + on wind-up) | — | — | pending capture | spec says 4–7 s; Ahmad asked for "every so often" — tuned shorter, review |
| 14 | Facial expressions | IN PROGRESS | KidLookBack.cs (runtime "Startled" blend shape + sweat), Editor/CharacterImport.cs (readable meshes) | — | — | pending | happy/laugh/angry/victory set |
| 15 | Taunts after dodges | NOT STARTED | — | — | — | — | laugh/wink/tongue after slipper miss |
| 16 | Unique hero movement | IN PROGRESS | Runtime/RunnerBody.cs (per-hero style), ThobeLift for Fahd | Meshy clips | — | earlier captures | per-hero jump/slide/victory variety |
| 17 | Natural lane changing | IMPLEMENTED | Runtime/RunnerBody.cs (torso bank, head counter-yaw) | — | — | pending | camera response check |
| 18 | Acrobatics | NOT STARTED | — | — | — | — | flips/tricks when safe |
| 19 | Ten caught endings | IMPLEMENTED | Runtime/HaraGame.Endings.cs, Core/EndingBag.cs, Core/EndingText.cs | — | ending tests | earlier captures | recount against the spec's ten |
| 20 | Menu idle animations | IN PROGRESS | RunnerBody Preview (look-around, wave) | — | — | pending | tie shoes, stretch, touch reaction |
| 21 | Mom Rage Mode | IN PROGRESS | Core/EndlessDirector (Anger 0–100, rage lines) | — | — | — | 15 s rage state, x5 on rage earnings, countdown |
| 22 | Perfect dodge | IMPLEMENTED | EndlessDirector (perfect_dodge event) | — | core tests | — | visual flourish |
| 23 | Near-miss slow motion | IMPLEMENTED | EndlessDirector near_miss + HaraGame | — | core tests | — | respects ReducedMotion (check) |
| 24 | Combo tiers | IN PROGRESS | EndlessDirector Combo/Multiplier, HaraGame ComboTick | — | — | earlier captures | named tiers Good→Legendary |
| 25 | Vehicle IK | IMPLEMENTED | Runtime/RunnerBody.cs (hands/feet IK when no Ride_* clip), Core/Powers.cs RideKind | Meshy rides | — | pending | wheel/pedal spin check |
| 26 | Risk/reward routes | IN PROGRESS | Core/Sections.cs (coin star trails, roof routes) | — | Sections tests | — | fragments/rare collectibles on hard path |
| 27 | Parkour | NOT STARTED | — | — | — | — | vault, wall run, fence climb |
| 28 | Hiding | IMPLEMENTED | HazType.Hide, EndlessDirector.Cast | — | core tests | earlier captures | more hiding spots |
| 29 | Mischief missions | IMPLEMENTED | Core/Missions.cs, Bell (door, football, splash) | — | core tests | earlier captures | — |
| 30 | Random events | IMPLEMENTED | Core/Sections.cs + EndlessDirector.Cast (storm, dabke, cat, football, teta…) | — | core tests | earlier captures | wedding parade, chickens |
| 31 | World map | IMPLEMENTED | Runtime world map (0f02ee9) | — | — | earlier captures | 3D miniature redesign (Priority 2) |
| 32 | District bosses | IN PROGRESS | Core/Campaign.cs (Boss every 6th stage) | — | campaign tests | — | unique mechanics per boss |
| 33–37 | Boss stages 6/12/18/24/30 | IN PROGRESS | Core/Campaign.cs, Sections.cs | — | campaign tests | — | per-boss cinematics |
| 38 | Hard mode | IMPLEMENTED | Core/Campaign.cs StagePlan(hard) | — | campaign tests | earlier captures | — |
| 39 | Hero levelling | NOT STARTED | — | — | — | — | XP 1–10 |
| 40 | Cosmetics/rarity | IN PROGRESS | Core/Wardrobe.cs | outfits need modelled clothes | wardrobe tests | — | rarity tiers, trails |
| 41 | Pets | IMPLEMENTED | Runtime/PetCompanion.cs, Core/Powers | Meshy cat/dog | shop tests | earlier captures | rabbit, parrot, goat |
| 42 | Collectible album | NOT STARTED | — | — | — | — | — |
| 43 | Season pass | NOT STARTED | (seasonal goals in item 09 are free) | — | — | — | paid track stays off until real billing |
| 44 | Leaderboards/friend challenges | BLOCKED BY EXTERNAL DEPENDENCY | Core/WeeklyLadder.cs (local), ghost races, challenge codes | — | ladder tests | earlier captures | online ranking needs a real backend (e.g. Play Games Services) set up by Ahmad |
| 45 | Bedroom | REMOVED BY OWNER | Runtime/Bedroom (kept for the missions book, hidden in menus) | — | — | — | Ahmad: «الغرف خلص ملوش داعي» |
| 46 | Premium main menu | IN PROGRESS | Runtime/HaraGame.Menus.cs, MenuServices.cs | — | — | earlier captures | full redesign (Priority 2) |
| 47 | Character gallery | IN PROGRESS | Runtime/HeroSelectView.cs | Meshy cast | — | earlier captures | rotate/zoom showroom |
| 48 | Shop and garage | IN PROGRESS | ShopRules.cs, garage (0f02ee9) | — | shop tests | earlier captures | tabbed 3D previews |
| 49 | Results screen | IN PROGRESS | HaraHud result panels | — | — | earlier captures | confetti, animated stars/coins |
| 50 | Audio and voice | BLOCKED BY EXTERNAL DEPENDENCY | RunAudio.cs, VoiceTable (text lines) | recorded voice lines needed | — | — | Mom voice recordings in 5 languages need a voice actor or licensed recordings |
| A | Five languages | IMPLEMENTED | Core/UiText*.cs, ArabicLabel/RtlWrap | — | UiText tests | earlier captures | — |
| B | Rewarded ads | IMPLEMENTED (test ids) | Monetize.cs, AdGate.cs, AdPacer.cs | — | AdPacer tests | — | production ad units on in release only |
| C | Saves and cloud | IN PROGRESS | PlayerPrefs saves (versioned strings) | — | parse tests | — | cloud sync needs Play Games Services (BLOCKED) |
| D | Performance | IN PROGRESS | QualityTiers, pooling | — | — | — | no device profiling yet; no FPS claim |
| E | Game feel | IMPLEMENTED | InputBuffer.cs, CameraRig.cs, Fx | — | input tests | earlier captures | — |
| F | Extra modes | IN PROGRESS | Endless, Daily, Play as Mom, Challenge, Hard | — | — | earlier captures | Time Attack, Coin Rush, Slipper Survival, Rooftop |

## External dependencies (need Ahmad)
- Online leaderboards / cloud save: a backend such as Google Play Games Services, configured in his developer account.
- Real store purchases: Play Billing products created in Play Console (debug builds use sandbox only).
- Recorded voice lines: a voice actor or licensed recordings in Arabic, English, French, Turkish, Spanish.
- Production ads: release build switches to his AdMob units only after his yes; debug builds use Google test ids.
