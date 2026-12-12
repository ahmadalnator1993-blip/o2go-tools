# Tint Harbor — Google Play listing (DRAFT, not submitted)

**App name (30 max):** Tint Harbor: Color Boat Puzzle
**Package:** com.techevo.tintharbor
**Category:** Game › Puzzle
**Tags:** Puzzle, Color, Pixel art, Relaxing, Offline, Brain
**Content rating:** expected "Everyone / PEGI 3". The owner answers the questionnaire in Play Console.
**Contains ads:** Yes, only short videos the player chooses to watch for a reward. No ad ever interrupts play.
**In-app purchases:** Yes. No-Ads Pass (one-time), Bag of coins and Chest of coins. The game code is ready; the products still have to be created in Play Console (IDs below).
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

🧊 ICE, ROCKS, CRATES AND BOSSES
New puzzles as you go: icy tiles need two coats, rocks hide tiles from your boats, crates open only with a gold key boat, and every tenth picture is a big boss level.

⭐ STARS BUILD YOUR TOWN
Finish clean for 3 stars and spend them to rebuild the harbor town: a lighthouse, a bakery, a windmill and more, each in three stages.

🗓 WEEKLY PICTURE
A huge picture comes every week in four parts. Paint them all to win a trophy for your museum.

✨ CALM AND SATISFYING
Soft music, perfect-boat combos and a little celebration every time a picture comes back to life.

🖼 YOUR OWN MUSEUM
Every picture you finish hangs in your museum. A new picture of the day waits every morning, with a daily gift that grows all week.

🌈 MADE FOR EVERYONE
Color symbols for colorblind players, works fully offline, and no ad ever pops up unless you ask for one.

## Notes for release
- Replace test AdMob IDs in app/build.gradle with real Tint Harbor IDs.
- Create a real upload key (the test-signing.jks is for test builds only).
- Play Billing is in the app (Billing.java). In Play Console > Monetize > In-app products, create these one-time products with exactly these IDs:
  - `no_ads_pass` (non-consumable): No-Ads Pass
  - `coins_small` (consumable): Bag of coins, gives 1,000 coins
  - `coins_big` (consumable): Chest of coins, gives 3,000 coins
  Purchases only work in a build installed from Play (internal testing track), not in the sideloaded test APK.
- Captioned 1080x1920 store images are in store/captioned/, raw screenshots in store/screenshots/, and a promo video from the real game in store/video/tint-harbor-promo.mp4 (Play needs a YouTube link for a video, so upload it to YouTube first).
- Privacy policy URL needed (AdMob collects device data).
