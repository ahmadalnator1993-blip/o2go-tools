# Tint Harbor — Google Play listing (DRAFT, not submitted)

**App name (30 max):** Tint Harbor: Color Boat Puzzle
**Package:** com.techevo.tintharbor
**Category:** Game › Puzzle
**Tags:** Puzzle, Color, Pixel art, Relaxing, Offline, Brain
**Content rating:** expected "Everyone / PEGI 3". The owner answers the questionnaire in Play Console.
**Contains ads:** Yes, only short videos the player chooses to watch for a reward. No ad ever interrupts play.
**In-app purchases:** Planned: No-Ads Pass (every video reward becomes instant). Not active in the test build.
**Target audience:** 13+
**Price:** Free

## Short description (80 max)
Sail paint boats around the canal and bring faded pictures back to color.

## Full description
Every picture in the harbor town has lost its color. Your paint boats can bring it back!

⛵ TAP, SAIL, PAINT
Tap a boat and it sails around the picture, painting every tile of its color it can see. Plan the order so each boat uses all its paint.

⚓ MIND THE HARBOR
Boats with paint left come home and wait in the harbor. Fill all the spots and the level is lost, so think a move ahead.

🎨 MIX NEW COLORS
Drag one paint pot onto another: red and yellow make orange, blue and yellow make green, red and blue make purple.

↶ UNDO ANY MISTAKE
Three free undos every level, plus hints and a magic rainbow boat when you are stuck.

🖼 YOUR OWN MUSEUM
Every picture you finish hangs in your museum. A new picture of the day waits every morning, with a daily gift that grows all week.

🌈 MADE FOR EVERYONE
Color symbols for colorblind players, works fully offline, and no ad ever pops up unless you ask for one.

## Notes for release
- Replace test AdMob IDs in app/build.gradle with real Tint Harbor IDs.
- Create a real upload key (the test-signing.jks is for test builds only).
- Wire Google Play Billing for the No-Ads Pass (window.onPurchase(sku, ok) is already in the game).
- Privacy policy URL needed (AdMob collects device data).
