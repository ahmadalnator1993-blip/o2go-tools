using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public enum Lang { Ar, En, Es, Fr, Tr }

    /// Arabic and English UI strings for the endless mode and the menu (shown through ArabicLabel, which joins Arabic
    /// and leaves English lines as they are). Original neighbourhood comedy wording; no real place names.
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // menu and result
            { "title", new[] { "اهرب من أمك\nالحارة", "Run From Your Mom\nThe Neighbourhood" } },
            { "start_story", new[] { "يلا اهرب!", "Run!" } },
            { "start_skip", new[] { "ابدأ من الثانية 20", "Start at second 20" } },
            { "start_endless", new[] { "جري بلا نهاية", "Endless run" } },
            { "start_daily", new[] { "تحدي اليوم", "Daily challenge" } },
            { "code_hint", new[] { "كود تحدي من صاحبك", "A friend's challenge code" } },
            { "code_bad", new[] { "الكود مش صحيح", "That code isn't right" } },
            { "challenge_code", new[] { "كود التحدي: {0}", "Challenge code: {0}" } },
            { "daily_best", new[] { "أفضل نتيجة لتحدي اليوم {0} م (على جهازك)", "Today's best {0} m (on this phone)" } },
            { "ghost_on", new[] { "شبحك من أحسن جرية بيجري معك", "Your best run's ghost runs with you" } },
            { "ghost_caught", new[] { "شبحك انمسك هون!", "Your ghost got caught here!" } },
            { "quality", new[] { "الرسم: {0}", "Graphics: {0}" } },
            { "quality_0", new[] { "خفيف", "light" } },
            { "quality_1", new[] { "متوسط", "medium" } },
            { "quality_2", new[] { "عالي", "high" } },
            { "lang_toggle", new[] { "اللغة", "Language" } },
            { "pick_language", new[] { "اختر اللغة", "Choose your language" } },
            { "retry", new[] { "مرة كمان", "Again" } },
            { "caught", new[] { "مسكتك!", "Gotcha!" } },
            { "new_best", new[] { "رقم جديد!", "New best!" } },
            { "story_done", new[] { "وصلت لدار ستّك... بس أمك لسّا وراك!", "Made it to Grandma's... but Mom is still coming!" } },
            { "countdown", new[] { "٣  ٢  ١  يلا!", "3  2  1  Go!" } },
            { "story_result", new[] { "وصلت لدار ستّك!", "Made it to Grandma's!" } },
            { "best_score", new[] { "أفضل نتيجة {0}", "Best score {0}" } },
            { "prank_bell", new[] { "المقلب: رنّيت الجرس", "Prank: you rang the bell" } },
            { "route_stairs", new[] { "طلعت عالدرج!", "Up the stairs!" } },
            { "route_market", new[] { "دخلت السوق!", "Into the market!" } },
            // speakers of the voice bubbles
            { "who_mom", new[] { "الأم", "Mom" } },
            { "who_grandma", new[] { "الستّ", "Grandma" } },
            { "who_boy", new[] { "الولد", "Boy" } },
            { "who_girl", new[] { "البنت", "Girl" } },
            // English for the Hara.json cues (the Arabic is read from Hara.json itself)
            { "cue_move", new[] { "المس يمين أو شمال", "Tap right or left" } },
            { "cue_jump", new[] { "اسحب لفوق ونطّ فوق الصندوق", "Swipe up and jump the box" } },
            { "cue_slide", new[] { "اسحب لتحت ومرّ من تحت السجادة", "Swipe down and slide under the rug" } },
            { "cue_dodge", new[] { "شفت ظل الشبشب؟ غيّر مسربك", "See the slipper's shadow? Change lane" } },
            { "cue_bakery", new[] { "ريحة الخبز وصلت لآخر الحارة", "The bakery smell reached the end of the street" } },
            { "cue_fork", new[] { "الدرج ولا السوق؟", "Stairs or market?" } },
            { "cue_merge", new[] { "يمّا كيف سبقتيني؟", "Mom, how did you get ahead of me?" } },
            { "cue_prank", new[] { "ترنّ الجرس وتهرب؟", "Ring the bell and run?" } },
            { "cue_chase", new[] { "ولك تعال والله ما أضربك", "Come here, I promise I won't smack you" } },
            { "cue_grandma", new[] { "وصلت لدار ستّك!", "Made it to Grandma's!" } },
            // HUD (one number each)
            { "score", new[] { "النقاط {0}", "Score {0}" } },
            { "coins", new[] { "القطع {0}", "Coins {0}" } },
            { "distance", new[] { "المسافة {0} م", "Distance {0} m" } },
            { "best_distance", new[] { "أبعد مسافة {0} م", "Best {0} m" } },
            { "banked", new[] { "قطعك كلها {0}", "All coins {0}" } },
            { "last_hit", new[] { "آخر خبطة: {0}", "Last hit: {0}" } },
            { "mood", new[] { "مزاج الأم: {0}", "Mom's mood: {0}" } },
            // sections
            { "section_rooftop", new[] { "عالسطوح! شوف وين بتنزل", "Rooftops! Watch the landing" } },
            { "section_restaurant", new[] { "اختصر من المطعم؟", "Shortcut through the restaurant?" } },
            { "section_clothesline", new[] { "حبال الغسيل! انزل لتحت", "Washing lines! Slide under" } },
            { "section_parking", new[] { "شارع السيارات! اطلع فوقها", "Parked cars! Run over the roofs" } },
            { "mission_Roofs", new[] { "اطلع على {0} سطح سيارة بجولة وحدة", "Get up on {0} car roofs in one run" } },
            { "mission_Lines", new[] { "تشعلق بحبل الغسيل {0} مرة", "Hang from a washing line {0} times" } },
            { "mission_Balloons", new[] { "طير بالبالونات {0} مرة", "Fly with the balloons {0} times" } },
            { "mission_Dodges", new[] { "زوغ من {0} شبشب على آخر لحظة", "Dodge {0} slippers at the last moment" } },
            { "mission_level", new[] { "مستوى الشقاوة {0}: نقاطك +{1}%", "Mischief level {0}: score +{1}%" } },
            { "mission_level_next", new[] { "{0} مهمات للمستوى الجاي", "{0} missions to the next level" } },
            { "mission_level_up", new[] { "مستوى شقاوة جديد! {0}", "New mischief level! {0}" } },
            { "level_bonus", new[] { "مستوى الشقاوة: +{0} نقطة", "Mischief level: +{0} points" } },
            { "meter_chat", new[] { "نادي أم محمد", "Call Um Mohammad" } },
            { "meter_full", new[] { "العدّاد تعبّى! نادي أم محمد توقّف أمك", "Meter full! Call Um Mohammad to stop Mom" } },
            { "meter_chat_cue", new[] { "أم محمد وقّفت أمك تسولف معها!", "Um Mohammad stopped Mom for a chat!" } },
            { "meter_chat_mom", new[] { "أهلين أم محمد! شو الأخبار؟", "Oh, hello Um Mohammad! What's new?" } },
            { "rage_cue", new[] { "أمك فاتت بالعصبية! اركض!", "Mom boiled over! Run!" } },
            { "best_ahead", new[] { "رقمك القياسي بعد {0} متر", "Your best is {0} m ahead" } },
            { "best_passed", new[] { "كسرت رقمك القياسي!", "New best distance!" } },
            { "rival_ahead", new[] { "رقم {0} بعد {1} متر", "{0}'s record is {1} m ahead" } },
            { "rival_passed", new[] { "عدّيت {0}!", "You passed {0}!" } },
            { "gift_timed", new[] { "هدية كل 6 ساعات", "Gift every 6 hours" } },
            { "gift_timed_ready", new[] { "هديتك جاهزة! +{0} قطعة", "Your gift is ready! +{0} coins" } },
            { "gift_timed_wait", new[] { "الهدية الجاية بعد {0}", "Next gift in {0}" } },
            { "unlock_new", new[] { "جديد!", "New!" } },
            { "unlock_after", new[] { "بتنفتح بعد {0} جولات", "Opens after {0} runs" } },
            { "first_run_boost", new[] { "أول جولة: مغناطيس هدية!", "First run: a free magnet!" } },
            { "section_courtyard", new[] { "استراحة بالحوش", "A breather in the courtyard" } },
            { "landing", new[] { "انزل هون", "Land here" } },
            { "shortcut_bonus", new[] { "اختصار نظيف +30", "Clean shortcut +30" } },
            // events
            { "event_wedding", new[] { "عرس بالحارة! دبكة وزحمة", "A wedding in the street! Dabke and crowds" } },
            { "event_cat", new[] { "بسّة قطعت الطريق!", "Cat crossing!" } },
            { "event_aunt", new[] { "خالتك انضمّت للمطاردة!", "Your aunt joined the chase!" } },
            { "event_uncle", new[] { "وخالك كمان!", "Your uncle too!" } },
            { "event_dad_helper", new[] { "أبوك مسك أمك شوي", "Dad is holding Mom back" } },
            { "event_dad_betrayal", new[] { "أبوك دلّها عليك!", "Dad gave you away!" } },
            { "event_school", new[] { "طلعة المدارس!", "School's out!" } },
            { "event_rain", new[] { "شتا! الأرض بتلمع", "Rain! The street is shining" } },
            { "event_blackout", new[] { "قطعت الكهربا!", "Power cut!" } },
            { "event_fruit", new[] { "البطيخ هرب من البسطة!", "Runaway fruit!" } },
            // the bedroom (Core/Room.cs)
            { "start_room", new[] { "غرفتي", "My room" } },
            { "mission_Metres", new[] { "اركض {0} متر بجولة وحدة", "Run {0} m in one run" } },
            { "mission_Coins", new[] { "اجمع {0} قطعة بجولة وحدة", "Collect {0} coins in one run" } },
            { "mission_Combo", new[] { "وصّل كومبو {0}", "Reach a {0} combo" } },
            { "mission_Powers", new[] { "خذ {0} من القوى الخاصة", "Take {0} power-ups" } },
            { "mission_Mischief", new[] { "اعمل {0} مقلب", "Pull {0} pranks" } },
            { "mission_Clean", new[] { "اركض {0} متر بدون ولا ضربة", "Run {0} m without a hit" } },
            { "mission_Storms", new[] { "انجى من عاصفة الشباشب {0} مرة بدون ضربة", "Beat the slipper storm untouched {0} times" } },
            { "mission_Stage", new[] { "وصّل المرحلة {0}", "Reach stage {0}" } },
            { "stage_reached", new[] { "المرحلة {0}: {1}  +{2} قطعة", "Stage {0}: {1}  +{2} coins" } },
            { "missions_title", new[] { "المهمات", "Missions" } },
            { "mission_line", new[] { "{0}  (+{1} قطعة)", "{0}  (+{1} coins)" } },
            { "mission_met", new[] { "مهمة خلصت: {0}  +{1} قطعة", "Mission done: {0}  +{1} coins" } },
            { "outfit_classic", new[] { "الطقم الأصلي", "Classic" } },
            { "outfit_school", new[] { "مريول المدرسة", "School uniform" } },
            { "outfit_football", new[] { "طقم الكورة", "Football kit" } },
            { "outfit_night", new[] { "طقم الليل", "Night runner" } },
            { "outfit_golden", new[] { "الطقم الذهبي", "Golden" } },
            { "outfit_next", new[] { "الطقم: {0}", "Outfit: {0}" } },
            { "outfit_wear", new[] { "البسه", "Wear it" } },
            { "outfit_worn", new[] { "لابسه", "Wearing" } },
            { "outfit_buy", new[] { "اشتريه بـ {0} قطعة", "Buy for {0} coins" } },
            { "start_mom", new[] { "العب دور الأم", "Play as Mom" } },
            { "chase_start", new[] { "امسكيه قبل ما يوصل باب المدرسة!", "Catch him before the school gate!" } },
            { "chase_won", new[] { "مسكتيه! قرصة أذن", "Caught him! Ear pinch!" } },
            { "chase_lost", new[] { "وصل المدرسة قبلك!", "He made it to school first!" } },
            { "chase_gap", new[] { "{0} متر", "{0} m" } },
            { "chase_left", new[] { "باقي {0} ثانية", "{0}s left" } },
            { "chase_throw", new[] { "ارمي الشبشب", "Throw slipper" } },
            { "combo_x", new[] { "كومبو ×{0}!", "Combo x{0}!" } },
            { "chase_slipper_hit", new[] { "طاخ! الشبشب جابه", "Bullseye! The slipper got him" } },
            { "chase_slipper_miss", new[] { "راح الشبشب جنبه!", "Missed! Get in his lane" } },
            { "chase_throw_near", new[] { "قرّبي أكثر عشان ترمي الشبشب", "Get closer to throw the slipper" } },
            { "chase_best", new[] { "أسرع مسكة: {0} ثانية", "Fastest catch: {0} s" } },
            { "chase_time", new[] { "مسكتيه بـ {0} ثانية", "Caught in {0} s" } },
            { "chase_big_won", new[] { "وقت المسكة", "Catch time" } },
            { "chase_big_lost", new[] { "ضل بينك وبينه", "He got away by" } },
            { "chase_secs", new[] { "{0} ث", "{0}s" } },
            { "chase_slippers", new[] { "الشبشب صاب {0} من {1}", "Slippers: {0} hits of {1}" } },
            { "escape_chapter", new[] { "فلت منها هالمرة! بس الحارة لسا طويلة", "Got away this time! But the lane goes on" } },
            { "district_0", new[] { "الحارة القديمة", "The old lane" } },
            { "district_1", new[] { "حي البحر", "The seaside quarter" } },
            { "district_2", new[] { "سوق الخضرة", "The green market" } },
            { "district_3", new[] { "سوق الفوانيس", "The lantern bazaar" } },
            { "district_4", new[] { "حي الياسمين", "Jasmine quarter" } },
            { "district_5", new[] { "درج الحجر", "The stone steps" } },
            { "replay", new[] { "شوف آخر 10 ثواني", "Watch the last 10 s" } },
            { "replay_on", new[] { "إعادة بالبطيء", "Slow-motion replay" } },
            { "room_back", new[] { "رجوع", "Back" } },
            { "room_coins", new[] { "قطعك: {0}", "Coins: {0}" } },
            { "room_blanket", new[] { "حرام جديد", "New blanket" } },
            { "room_poster", new[] { "بوستر عالحيط", "Wall poster" } },
            { "room_starlamp", new[] { "لمبة نجوم", "Star lamp" } },
            { "room_buy", new[] { "{0} - {1} قطعة", "{0} - {1} coins" } },
            { "room_owned", new[] { "{0} (عندك)", "{0} (owned)" } },
            { "room_need", new[] { "بدك قطع أكثر", "You need more coins" } },
            { "room_trophies", new[] { "كؤوس: {0} من 3   البسّة: {1}", "Trophies: {0} of 3   Cat: {1}" } },
            { "room_cat_yes", new[] { "عندك", "moved in" } },
            { "room_cat_no", new[] { "بعد 10 جريات", "after 10 runs" } },
            // mischief and milestones
            { "mischief_football", new[] { "شوطت الطابة! +25", "Kicked the ball! +25" } },
            { "mischief_splash", new[] { "طرطشت المي! +25", "Splash! +25" } },
            { "mischief_doorbell", new[] { "رنّيت الجرس وهربت! +25", "Ding-dong dash! +25" } },
            { "boil_over", new[] { "أمك فاضت! ديير بالك", "Mom is boiling over! Careful" } },
            { "milestone", new[] { "{0} متر! كمّل", "{0} m! Keep going" } },
            // powers (Core/Powers.cs)
            { "power_Grandma", new[] { "ستّك وقفت بوجه أمك!", "Grandma is holding Mom back!" } },
            { "grandma_block", new[] { "ستّك: خلّيه يا بنتي!", "Grandma: Let him be, dear!" } },
            // street surprises (Core/Sections.cs MoveKinds): said once a run, the first time each one shows up
            { "warn_cart", new[] { "عربية الخضرة قاطعة!", "Veggie cart crossing!" } },
            { "warn_walker", new[] { "دير بالك عالجارة!", "Mind the neighbour!" } },
            { "warn_oncoming", new[] { "عربية جاية بوجهك!", "Cart coming at you!" } },
            { "warn_drop", new[] { "انتبه فوق راسك!", "Look out above!" } },
            { "warn_sheet", new[] { "الحرام نازل عن الحبل!", "Blanket falling!" } },
            { "power_Phone", new[] { "أمك ردّت عالتلفون!", "Mom took a phone call!" } },
            { "power_Shawarma", new[] { "شاورما! نقاط دبل", "Shawarma! Double points" } },
            { "power_Carpet", new[] { "البساط الطاير!", "Flying carpet!" } },
            { "power_Backpack", new[] { "الشنتة بتحميك من ضربة", "Backpack blocks one hit" } },
            { "power_Soap", new[] { "زحلقة صابون!", "Soap slide!" } },
            { "power_Cat", new[] { "البسّة رح تلهي الشبشب", "The cat will distract the slipper" } },
            { "power_Spring", new[] { "صندل النوابض! نطّاتك للسما", "Spring sandals! Sky-high jumps" } },
            { "bus_roof", new[] { "فوق الباص!", "On the bus!" } },
            { "spring_cue", new[] { "طيران!", "Boing!" } },
            { "power_block", new[] { "انحميت!", "Blocked!" } },
            // hazards, for the result screen
            { "haz_Box", new[] { "صندوق", "box" } },
            { "haz_Rug", new[] { "سجادة", "rug" } },
            { "haz_Car", new[] { "سيارة صافّة", "parked car" } },
            { "haz_Wall", new[] { "عربة", "cart" } },
            { "haz_Throw", new[] { "الشبشب", "the slipper" } },
            { "haz_Melon", new[] { "بطيخة", "melon" } },
            { "haz_RoofGap", new[] { "فتحة بين السطوح", "gap between roofs" } },
            { "haz_Laundry", new[] { "حبل غسيل", "washing line" } },
            { "haz_Cat", new[] { "بسّة", "cat" } },
            { "haz_Stall", new[] { "بسطة العرس", "wedding stall" } },
            { "haz_Crowd", new[] { "حاجز المدرسة", "school barrier" } },
            // V3 heroes, select screen and unlocks (Core/Heroes.cs)
            { "next_unlock", new[] { "باقي {0} متر وبتفتح {1}", "{0} m more to unlock {1}" } },
            { "heroes", new[] { "الشخصيات", "Characters" } },
            { "tab_boys", new[] { "الأولاد", "BOYS" } },
            { "tab_girls", new[] { "البنات", "GIRLS" } },
            { "stat_speed", new[] { "السرعة", "Speed" } },
            { "stat_jump", new[] { "القفز", "Jump" } },
            { "stat_agility", new[] { "الخفة", "Agility" } },
            { "stat_defence", new[] { "الحماية", "Defence" } },
            { "stat_pct", new[] { "{0}٪", "{0}%" } },
            { "equip", new[] { "البس الشخصية", "Equip" } },
            { "equipped", new[] { "لابسها هلأ", "Equipped" } },
            { "owned", new[] { "عندك", "Owned" } },
            { "locked", new[] { "مقفلة", "Locked" } },
            { "req_metres", new[] { "اجري {0} من {1} متر", "Run {0} of {1} m" } },
            { "req_coins", new[] { "افتحها بـ {0} قطعة", "Unlock for {0} coins" } },
            { "req_gems", new[] { "افتحها بـ {0} جوهرة (معك {1})", "Unlock for {0} gems (you have {1})" } },
            { "req_ads", new[] { "شوف إعلان ({0} من {1})", "Watch an ad ({0} of {1})" } },
            { "req_buy", new[] { "شراء تجريبي {0}", "Test purchase {0}" } },
            { "store_off", new[] { "المتجر مش متوفر هلأ", "The store isn't available right now" } },
            { "ads_off", new[] { "ما في إعلان متوفر هلأ", "No ad available right now" } },
            { "restore", new[] { "رجّع المشتريات", "Restore purchases" } },
            { "confirm_coins", new[] { "تفتح {0} بـ {1} قطعة؟", "Unlock {0} for {1} coins?" } },
            { "confirm_gems", new[] { "تفتح {0} بـ {1} جوهرة؟", "Unlock {0} for {1} gems?" } },
            { "yes", new[] { "آه، افتحها", "Yes, unlock" } },
            { "no", new[] { "لا هلأ", "Not now" } },
            { "not_enough", new[] { "ما معك كفاية", "Not enough yet" } },
            { "play", new[] { "يلا العب", "PLAY" } },
            { "compare", new[] { "مقارنة مع الأصلي", "Compared with the classic kid" } },
            { "unlocked_title", new[] { "مبروك! فتحت شخصية جديدة", "Congrats! New character unlocked" } },
            { "equip_now", new[] { "البسها هلأ", "EQUIP NOW" } },
            { "play_now", new[] { "العب فيها هلأ", "PLAY NOW" } },
            { "skip", new[] { "تخطّي", "Skip" } },
            { "test_ad", new[] { "إعلان تجريبي (للاختبار بس)", "Test ad (testing only)" } },
            { "test_ad_close", new[] { "سكّر قبل ما يخلص", "Close early" } },
            { "test_ad_done", new[] { "خلص الإعلان", "Ad finished" } },
            { "test_buy", new[] { "شراء تجريبي من بيئة الاختبار، بدون دفع حقيقي", "Sandbox test purchase, no real payment" } },
            // real ads and Google Play purchases (Monetize)
            { "watch_ad", new[] { "شوف إعلان", "Watch an ad" } },
            { "ad_closed_early", new[] { "سكّرت الإعلان قبل ما يخلص، فما في مكافأة", "The ad was closed early, so no reward" } },
            { "buy_price", new[] { "اشتريها بـ {0}", "Buy for {0}" } },
            { "buy_done", new[] { "تم الشراء، شكراً!", "Purchase done, thanks!" } },
            { "buy_failed", new[] { "ما زبط الشراء، جرّب كمان مرة", "The purchase didn't go through, try again" } },
            { "buy_pending", new[] { "الدفع لسّا بالانتظار، بتوصلك أول ما يتأكد", "Payment pending: you'll get it once it clears" } },
            { "restored_n", new[] { "رجّعنا {0} من مشترياتك", "Restored purchases: {0}" } },
            { "restored_none", new[] { "ما لقينا مشتريات نرجّعها", "No purchases to restore" } },
            { "privacy_options", new[] { "خيارات الخصوصية", "Privacy options" } },
            { "prod_no_ads", new[] { "شيل الإعلانات", "Remove ads" } },
            { "prod_no_ads_desc", new[] { "ولا إعلان إجباري أبداً. إعلانات المكافآت بتضل اختيارك", "Never a forced ad. Reward ads stay your choice" } },
            { "prod_coins", new[] { "{0} قطعة", "{0} coins" } },
            { "prod_season_pass", new[] { "تذكرة الموسم", "Season pass" } },
            { "gems", new[] { "جواهر: {0}", "Gems: {0}" } },
            { "mission_gems", new[] { "+{0} جوهرة من المهام", "+{0} gems from missions" } },
            // V3 run moments
            { "excuse", new[] { "عذر", "Excuse" } },
            { "excuse_used", new[] { "\"والله يا ماما كنت جاي!\"", "\"I was coming, Mom, I swear!\"" } },
            { "near_miss", new[] { "بآخر لحظة!", "Close call!" } },
            { "slip", new[] { "تزحلقت بالمي!", "Slipped in a puddle!" } },
            { "hero_dry", new[] { "جزمة المطر! ما تزحلقت", "Rain boots! No slip" } },
            { "hero_shield", new[] { "درع عمر صدّ الضربة!", "Oliver's shield took the hit!" } },
            { "double_jump", new[] { "قفزة مزدوجة!", "Double jump!" } },
            { "double_ready", new[] { "القفزة المزدوجة جاهزة", "Double jump ready" } },
            { "stumble", new[] { "تعثّرت!", "Stumbled!" } },
            { "ride_on", new[] { "ركبت {0}!", "On the {0}!" } },
            { "ride_crash", new[] { "وقعت عن {0}!", "Fell off the {0}!" } },
            { "ride_Bike", new[] { "البسكليت", "bike" } },
            { "ride_Scooter", new[] { "السكوتر", "scooter" } },
            { "ride_EScooter", new[] { "سكوتر كهربا", "e-scooter" } },
            { "ride_Skate", new[] { "السكيتبورد", "skateboard" } },
            { "ride_Roller", new[] { "الباتيناج", "rollerblades" } },
            { "ride_Cart", new[] { "عربة السوق", "shopping cart" } },
            { "haz_Puddle", new[] { "بركة مي", "puddle" } },
            // Mom's mood bands
            { "mood_0", new[] { "رايقة", "calm" } },
            { "mood_1", new[] { "شاكّة", "suspicious" } },
            { "mood_2", new[] { "معصّبة", "annoyed" } },
            { "mood_3", new[] { "غضبانة", "angry" } },
            { "mood_4", new[] { "فاضت", "boiling over" } },
        };

        public static IEnumerable<string> Keys => T.Keys;
        public static IEnumerable<string> MoreKeys => X.Keys;

        public static string Get(string key, Lang lang)
        {
            if (M5.TryGetValue(key, out var m5)) return m5[(int)lang];   // UiTextMenus.cs: all five languages in one row
            if (C5.TryGetValue(key, out var c5)) return c5[(int)lang];   // UiTextCampaign.cs: the same, for the campaign
            if (S5.TryGetValue(key, out var s5)) return s5[(int)lang];   // UiTextSeasons.cs: seasons and the living street
            if (G5.TryGetValue(key, out var g5)) return g5[(int)lang];   // UiTextPlay.cs: the street's new moves and set pieces
            if (ST5.TryGetValue(key, out var st5)) return st5[(int)lang];   // UiTextStreet.cs: buses, minibuses, roof things (runner study v3)
            if (MO5.TryGetValue(key, out var mo5)) return mo5[(int)lang];   // UiTextMom.cs: Play as Mom's slipper button and lesson
            if (P5.TryGetValue(key, out var p5)) return p5[(int)lang];   // UiTextProgress.cs: missions, revive, wheel, seasons, challenges
            if (A5.TryGetValue(key, out var a5)) return a5[(int)lang];   // UiTextAlbum.cs: album, trophies, word hunt, the hara, siblings, settings
            if (R5.TryGetValue(key, out var r5)) return r5[(int)lang];   // UiTextStory.cs: the story chapters and their panels
            if (FE5.TryGetValue(key, out var fe5)) return fe5[(int)lang];   // UiTextFeel.cs: rain, night, the ghost hand, slow-mo, today's chance
            if (MV5.TryGetValue(key, out var mv5)) return mv5[(int)lang];   // UiTextMoves.cs: the double jump, flips, wall run, wire, rail, chain
            if (LV5.TryGetValue(key, out var lv5)) return lv5[(int)lang];   // UiTextLive.cs: the live street, the districts' tips
            if (CH5.TryGetValue(key, out var ch5)) return ch5[(int)lang];   // UiTextChase.cs: Mom and the chase (round v4)
            if (BR5.TryGetValue(key, out var br5)) return br5[(int)lang];   // UiTextBribe.cs: the ka'ek for Mom, Mom's count (round v5)
            if (HR5.TryGetValue(key, out var hr5)) return hr5[(int)lang];   // UiTextHeroes.cs: round v4 heroes, powers, levels, looks
            if (ME5.TryGetValue(key, out var me5)) return me5[(int)lang];   // UiTextMeta.cs: box, key, chest, daily shop, pass, event, streak, friends, league, stats
            if (RU5.TryGetValue(key, out var ru5)) return ru5[(int)lang];   // UiTextRush.cs: close call, slipper smash, the two chains
            if (TE5.TryGetValue(key, out var te5)) return te5[(int)lang];   // UiTextTeta.cs: Teta's second chance, the basil-pot shards, the street floors
            if (PW5.TryGetValue(key, out var pw5)) return pw5[(int)lang];   // UiTextPowers.cs: rush5's sandals, Eid balloons, upgrade times, pass line, festive street
            if (lang >= Lang.Es && X.TryGetValue(key, out var x)) return x[lang - Lang.Es];
            if (!T.TryGetValue(key, out var v)) return key;
            return v[lang == Lang.Ar ? 0 : 1];
        }

        /// True when the key has its own text in that language (Arabic and English always do for UiText keys).
        public static bool Has(string key, Lang lang) => M5.ContainsKey(key) || C5.ContainsKey(key) || S5.ContainsKey(key) || G5.ContainsKey(key) || ST5.ContainsKey(key) || MO5.ContainsKey(key) || P5.ContainsKey(key) || A5.ContainsKey(key) || R5.ContainsKey(key) || FE5.ContainsKey(key) || MV5.ContainsKey(key) || LV5.ContainsKey(key) || CH5.ContainsKey(key) || HR5.ContainsKey(key) || ME5.ContainsKey(key) || RU5.ContainsKey(key) || BR5.ContainsKey(key) || TE5.ContainsKey(key) || PW5.ContainsKey(key) || (lang >= Lang.Es ? X.ContainsKey(key) : T.ContainsKey(key));

        public static readonly Lang[] AllLangs = { Lang.Ar, Lang.En, Lang.Es, Lang.Fr, Lang.Tr };

        /// Each language's own name, for the language picker.
        public static string NativeName(Lang l) => l switch
        {
            Lang.Ar => "العربية", Lang.En => "English", Lang.Es => "Español", Lang.Fr => "Français", _ => "Türkçe",
        };

        public static bool RightToLeft(Lang l) => l == Lang.Ar;

        public static string Format(string key, Lang lang, params object[] args) => string.Format(CultureInfo.InvariantCulture, Get(key, lang), args);

        /// Banner key for an event fired by EndlessDirector ("event:wedding", "event:dad:helper"), or null.
        public static string ForEvent(string firedEvent)
        {
            if (firedEvent == null || !firedEvent.StartsWith("event:")) return null;
            var k = "event_" + firedEvent.Substring(6).Replace(':', '_');
            return T.ContainsKey(k) || G5.ContainsKey(k) ? k : null;
        }

        /// Banner key when a section starts ("section:rooftop:intense"), or null for plain streets.
        public static string ForSection(string firedEvent)
        {
            if (firedEvent == null || !firedEvent.StartsWith("section:")) return null;
            var rest = firedEvent.Substring(8); int c = rest.IndexOf(':');
            var k = "section_" + (c < 0 ? rest : rest.Substring(0, c));
            return T.ContainsKey(k) || G5.ContainsKey(k) ? k : null;
        }
    }
}
