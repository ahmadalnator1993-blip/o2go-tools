/* Tint Harbor — language. English is the default; Arabic follows the phone's language or the choice in Settings. */
(function () {
  'use strict';
  let pick = '';
  try { pick = (JSON.parse(localStorage.getItem('tintharbor.v1') || '{}').lang) || ''; } catch (_) { pick = ''; }
  const auto = (navigator.language || 'en').toLowerCase().startsWith('ar') ? 'ar' : 'en';
  const lang = pick === 'ar' || pick === 'en' ? pick : auto;
  window.TLang = lang;

  const AR = {
    // home and bars
    'Sail the boats. Paint the picture.': 'حرّك المراكب ولوّن الصورة.', 'Today’s picture': 'صورة اليوم', '+100 coins': '+100 عملة', 'Play': 'العب',
    'continue where you stopped': 'كمّل من وين وقفت', 'Museum': 'المتحف', 'pictures': 'صور', 'Town': 'البلدة', 'Weekly': 'الأسبوعية', 'Modes': 'أوضاع اللعب',
    'Calm · Rush · Photo': 'هدوء · وقت · صورتك', 'Shop': 'المتجر', 'Boats & coins': 'مراكب وعملات', 'Albums': 'الألبومات', 'Journey': 'الرحلة', 'Missions': 'المهام',
    'Records': 'الأرقام', 'Open': 'افتح', 'Undo': 'تراجع', 'Hint': 'تلميح', 'Power': 'قوة', 'Rainbow': 'قوس قزح', 'Loading video…': 'جاري تحميل الفيديو…',
    'Test video': 'فيديو تجريبي', 'In the real app a short video plays here.': 'بالتطبيق الحقيقي بيشتغل هون فيديو قصير.', '✓ Done': '✓ خلصت', 'Done': 'خلصت',
    'Level {n}': 'المرحلة {n}', 'Level {n} · Boss': 'المرحلة {n} · الزعيم', '{a}/4 parts': '{a}/4 أجزاء', 'Daily · {d}': 'اليومية · {d}', 'Weekly · part {n}': 'الأسبوعية · جزء {n}',
    'Weekly trophy · week {n}': 'كأس الأسبوع {n}', 'Calm': 'هدوء', 'Rush': 'تحدي الوقت', 'Your photo': 'صورتك', 'My Photo': 'صورتي',
    // canvas
    'PAINTED': 'ملوّن', 'COMBO': 'كومبو', 'HARBOR': 'الميناء', 'empty': 'فاضي', 'MIX': 'خلط', 'AD': 'إعلان', 'Perfect': 'ممتاز', 'Tap the picture to aim': 'اضغط على الصورة لتختار المكان',
    // colours
    'Red': 'أحمر', 'Yellow': 'أصفر', 'Blue': 'أزرق', 'Orange': 'برتقالي', 'Green': 'أخضر', 'Purple': 'بنفسجي', 'White': 'أبيض', 'Black': 'أسود', 'Brown': 'بني', 'Pink': 'زهري', 'Grey': 'رمادي', 'Gray': 'رمادي', 'Navy': 'كحلي', 'Dark': 'غامق', 'Key': 'مفتاح',
    // toasts
    'The video is not ready yet. Try again in a moment.': 'الفيديو مش جاهز لسا. جرّب كمان شوي.', 'Not enough coins.': 'العملات مش كافية.',
    'Paint pot moved to the harbor. Drag it onto another pot to mix.': 'علبة الدهان راحت عالميناء. اسحبها على علبة ثانية لتخلطهم.',
    'Paint pots can’t paint. Drag one onto another pot to mix.': 'علب الدهان ما بتلوّن. اسحب وحدة على الثانية لتخلطهم.',
    'Wait for the boat ahead to move along.': 'استنى المركب اللي قدام يتحرك.', 'The canal is full. Wait for a boat to come home.': 'القناة مليانة. استنى مركب يرجع.',
    'The harbor is full.': 'الميناء مليان.', 'Only paint pots (MIX) can be mixed.': 'بس علب الدهان (خلط) بتنخلط.', '{a} and {b} don’t make a new color.': '{a} و{b} ما بيعملوا لون جديد.',
    '+3 undos': '+3 تراجعات', 'Nothing to undo yet.': 'ما في إشي تتراجع عنه.', 'No good move right now. A rainbow boat can help.': 'ما في حركة منيحة هلأ. مركب قوس قزح بيساعد.',
    'Send the glowing boat.': 'ابعت المركب اللي بيلمع.', 'Drag one glowing pot onto the other.': 'اسحب علبة من اللي بيلمعوا على الثانية.',
    'The canal is full. Try again in a second.': 'القناة مليانة. جرّب بعد ثانية.', 'Free a harbor spot first.': 'فضّي مكان بالميناء أول.', '+1 harbor spot for this level': '+1 مكان بالميناء لهاي المرحلة',
    'Purchases open with the store release.': 'الشراء بيفتح لما تنزل اللعبة عالمتجر.', 'Checking your purchases…': 'عم نفحص مشترياتك…', 'No-Ads Pass is yours. Thank you!': 'صار عندك بطاقة بدون إعلانات. شكراً!',
    '+{n} coins. Thank you!': '+{n} عملة. شكراً!', 'Today’s picture is done. A new one comes tomorrow.': 'خلصت صورة اليوم. بكرا في وحدة جديدة.',
    'The store isn’t available right now. Try again later.': 'المتجر مش متوفر هلأ. جرّب بعدين.', 'Your payment is pending. It will arrive once Google Play confirms it.': 'الدفعة معلّقة. بتوصلك أول ما يأكدها Google Play.',
    'No purchases to restore.': 'ما في مشتريات ترجعها.', 'The purchase didn’t go through.': 'الشراء ما تم.', 'Big gift! Coins for a rainbow boat too.': 'هدية كبيرة! وكمان عملات لمركب قوس قزح.',
    'You need {n} more stars. Finish levels with 3 stars to earn more.': 'بدك {n} نجوم كمان. خلّص مراحل بـ 3 نجوم لتجمع أكثر.',
    // modals
    'Need a hint?': 'بدك تلميح؟', 'I’ll light up a good next move.': 'رح أضوّيلك حركة منيحة.', 'Watch video': 'شوف فيديو', 'Not now': 'مش هلأ',
    'Rainbow boat': 'مركب قوس قزح', 'A magic boat that paints any color it can see, up to 10 tiles.': 'مركب سحري بيلوّن أي لون بيشوفه، لحد 10 مربعات.',
    'BOSS BEATEN · double coins': 'غلبت الزعيم · عملات مضاعفة', '{name} restored!': 'رجعت {name}!', '{name} done!': 'خلصت {name}!',
    'Best combo ×{a} · {b} perfect boats': 'أفضل كومبو ×{a} · {b} مراكب ممتازة', 'Undo used.': 'استخدمت التراجع.', 'Helper used.': 'استخدمت مساعدة.', 'Replay later for 3 stars.': 'العبها مرة ثانية لـ 3 نجوم.',
    'Undo used. Replay later for 3 stars.': 'استخدمت التراجع. العبها مرة ثانية لـ 3 نجوم.', 'Helper used. Replay later for 3 stars.': 'استخدمت مساعدة. العبها مرة ثانية لـ 3 نجوم.',
    'Undo used. Helper used. Replay later for 3 stars.': 'استخدمت التراجع ومساعدة. العبها مرة ثانية لـ 3 نجوم.',
    'Weekly picture finished! +400': 'خلصت الصورة الأسبوعية! +400', 'Get': 'خذ', 'Collect': 'اجمع', 'Share the picture': 'شارك الصورة',
    'The harbor is full!': 'الميناء مليان!', 'No useful moves left.': 'ما ضل حركات مفيدة.', '{p}% painted. You can still save it.': 'تلوّن {p}%. لسا بتقدر تنقذها.',
    'Undo': 'تراجع', 'Undo ({n} left)': 'تراجع ({n} باقي)', 'Undo · ▶ +3': 'تراجع · ▶ +3', '+1 harbor spot': '+1 مكان بالميناء', 'Start the level again': 'ابدأ المرحلة من جديد',
    'Time’s up!': 'خلص الوقت!', '{p}% painted.': 'تلوّن {p}%.', '+30 seconds': '+30 ثانية', '+30 seconds · 80': '+30 ثانية · 80',
    'Harbor town': 'بلدة الميناء', 'Spend the stars you earn to rebuild the town.': 'اصرف النجوم اللي بتجمعها لتعمّر البلدة.', 'stars to spend': 'نجوم للصرف',
    'Empty plot': 'أرض فاضية', 'Built': 'انبنت', 'Painted': 'انصبغت', 'Finished': 'خلصت', '🏆 The whole town is finished!': '🏆 البلدة كلها خلصت!',
    'Lighthouse': 'المنارة', 'Boathouse': 'بيت المراكب', 'Bakery': 'المخبز', 'Paint shop': 'محل الدهان', 'Clock tower': 'برج الساعة', 'Café': 'المقهى', 'Windmill': 'الطاحونة',
    'Fish market': 'سوق السمك', 'Garden': 'الحديقة', 'Museum hall': 'قاعة المتحف', '{name}: built! +{n} coins': '{name}: انبنى! +{n} عملة', '{name}: painted! +{n} coins': '{name}: انصبغ! +{n} عملة', '{name}: finished! +{n} coins': '{name}: خلص! +{n} عملة',
    'Weekly picture': 'الصورة الأسبوعية', '{name} is in your museum. A new picture comes on Monday.': '{name} صارت بمتحفك. الاثنين في صورة جديدة.',
    'Paint all four parts this week to win the full picture, a trophy and 400 coins.': 'لوّن الأجزاء الأربعة هالأسبوع لتربح الصورة كاملة وكأس و400 عملة.', 'Part {n}': 'جزء {n}',
    'Mon': 'الاثنين', 'Tue': 'الثلاثاء', 'Wed': 'الأربعاء', 'Thu': 'الخميس', 'Fri': 'الجمعة', 'Sat': 'السبت', 'Sun': 'الأحد',
    'Daily gift': 'الهدية اليومية', 'Come back every day for a bigger gift.': 'ارجع كل يوم لهدية أكبر.', 'Day {n}': 'يوم {n}', '{n} + rainbow': '{n} + قوس قزح',
    'Come back tomorrow for Day {n}.': 'ارجع بكرا لليوم {n}.', 'OK': 'تمام', 'Collect {n}': 'اجمع {n}',
    'Your museum': 'متحفك', 'Every picture you restore hangs here.': 'كل صورة بترجّعها بتتعلّق هون.', 'Finish a level to hang your first picture.': 'خلّص مرحلة لتعلّق أول صورة.', 'Close': 'سكّر',
    'No-Ads Pass': 'بطاقة بدون إعلانات', 'Every video reward becomes instant. One payment, yours forever.': 'كل جوائز الفيديو بتصير فورية. دفعة وحدة وإلك للأبد.', 'Owned': 'عندك', 'Buy': 'اشتري',
    'Bag of coins': 'كيس عملات', '1,000 coins for hints and rainbow boats.': '1,000 عملة للتلميحات ومراكب قوس قزح.', 'Chest of coins': 'صندوق عملات', '3,000 coins. The best value.': '3,000 عملة. أحسن قيمة.',
    'Free coins': 'عملات ببلاش', 'Watch a short video for 40 coins.': 'شوف فيديو قصير وخذ 40 عملة.', 'The game never shows an ad unless you ask for one.': 'اللعبة ما بتعرض إعلان إلا إذا طلبته.',
    'Restore purchases': 'رجّع المشتريات', 'Boat styles': 'أشكال المراكب', 'Settings': 'الإعدادات', 'Sound effects': 'المؤثرات الصوتية', 'Music': 'الموسيقى', 'Vibration': 'الاهتزاز',
    'Color symbols (colorblind help)': 'رموز الألوان (مساعدة لعمى الألوان)', 'Privacy choices': 'خيارات الخصوصية', 'Language': 'اللغة', 'Automatic': 'تلقائي', 'Version {v}': 'النسخة {v}',
    // tips
    'Tap a boat. It sails around the picture and paints the grey tiles of its color that it can see.': 'اضغط على مركب. بيلف حوالين الصورة وبيلوّن المربعات الرمادية من لونه اللي بيشوفها.',
    'A boat with paint left parks in the harbor. Tap it to send it again. If all 5 spots fill up, the level is lost.': 'المركب اللي ضل فيه دهان بيصف بالميناء. اضغطه لتبعثه مرة ثانية. إذا امتلت الـ 5 أماكن بتخسر المرحلة.',
    'MIX pots can’t paint. Drag one pot onto another to make a new color: red + yellow = orange.': 'علب الخلط ما بتلوّن. اسحب علبة على علبة لتعمل لون جديد: أحمر + أصفر = برتقالي.',
    'Boss picture! It is bigger than usual and pays double coins. Take your time.': 'صورة الزعيم! أكبر من العادة وبتعطي عملات مضاعفة. خذ وقتك.',
    'Icy tiles need two shots of their color: the first cracks the ice, the second paints.': 'المربعات المتجمدة بدها ضربتين من لونها: الأولى بتكسر الثلج والثانية بتلوّن.',
    'Rocks can’t be painted, and boats can’t see past them. Paint around them.': 'الصخور ما بتتلوّن، والمراكب ما بتشوف وراها. لوّن حواليها.',
    'Crates are locked. Send a gold KEY boat to open them, then paint the tile.': 'الصناديق مقفلة. ابعت مركب المفتاح الذهبي ليفتحها، وبعدين لوّن المربع.',
    // power boats
    'Bomb boat': 'مركب القنبلة', 'Row boat': 'مركب الصف', 'Paints a 3×3 square at once.': 'بيلوّن مربع 3×3 مرة وحدة.', 'Paints a whole row at once.': 'بيلوّن صف كامل مرة وحدة.',
    'Power boats': 'مراكب القوة', 'Earn them with Perfect combos (×4, ×6, ×8), from the daily wheel, or here.': 'بتربحها من كومبو ممتاز (×4، ×6، ×8)، أو من عجلة الحظ، أو من هون.', 'Use': 'استخدم',
    'Tap the picture where the {name} should land.': 'اضغط على الصورة وين بدك {name} ينزل.', 'Nothing left to paint there. Pick another spot.': 'ما ضل إشي يتلوّن هناك. اختار مكان ثاني.', 'Power boat put away.': 'رجّعنا مركب القوة.',
    // extra screens
    'Your records': 'أرقامك', 'Stars': 'النجوم', 'Highest level': 'أعلى مرحلة', 'Best combo': 'أفضل كومبو', 'Perfect boats': 'مراكب ممتازة', 'Colors mixed': 'ألوان مخلوطة',
    'Power boats used': 'مراكب قوة مستخدمة', 'Pictures': 'الصور', 'Weekly trophies': 'كؤوس أسبوعية', 'Albums finished': 'ألبومات مكتملة', 'Best rush times': 'أحسن أوقات التحدي',
    'No rush times yet.': 'ما في أوقات لسا.', 'Google Play leaderboard': 'لوحة الصدارة على Google Play', 'The online leaderboard is coming in a future update.': 'لوحة الصدارة رح تنزل بتحديث قريب.',
    'Daily missions': 'المهام اليومية', 'Three new missions every day. Finish all three for a bomb boat.': 'ثلاث مهام جديدة كل يوم. خلّصهم كلهم وخذ مركب قنبلة.', 'Mission done!': 'خلصت المهمة!',
    'Send {n} perfect boats': 'ابعت {n} مراكب ممتازة', 'Finish {n} pictures': 'خلّص {n} صور', 'Mix {n} new colors': 'اخلط {n} ألوان جديدة', 'Get 3 stars {n} times': 'خذ 3 نجوم {n} مرات',
    'Reach a combo of ×{n}': 'وصّل كومبو ×{n}', 'Use {n} power boats': 'استخدم {n} مراكب قوة', 'Paint today’s picture': 'لوّن صورة اليوم', 'Beat a rush level': 'اربح مرحلة تحدي وقت', 'Finish a calm level': 'خلّص مرحلة هدوء',
    'Collect the bomb boat': 'خذ مركب القنبلة', 'All done for today. New missions tomorrow.': 'خلصت كل إشي اليوم. بكرا مهام جديدة.', 'Bomb boat added. Use it from Power in any level.': 'انضاف مركب قنبلة. استخدمه من زر القوة بأي مرحلة.',
    'Lucky wheel': 'عجلة الحظ', 'One free spin every day, and one more for a short video.': 'لفة ببلاش كل يوم، ولفة كمان مقابل فيديو قصير.', 'Spin for free': 'لفّ ببلاش', 'Spin again': 'لفّ كمان مرة',
    'Come back tomorrow for a new spin.': 'ارجع بكرا للفة جديدة.', 'coins': 'عملة', 'use it from Power in a level': 'استخدمه من زر القوة بأي مرحلة',
    'Picture albums': 'ألبومات الصور', 'Fill an album with its pictures to win coins.': 'عبّي الألبوم بصوره لتربح عملات.', 'reward ready': 'الجائزة جاهزة', 'Album complete!': 'اكتمل الألبوم!',
    'Pictures come from levels, daily and weekly puzzles.': 'الصور بتيجي من المراحل والألغاز اليومية والأسبوعية.', 'Back': 'رجوع',
    'Animals': 'حيوانات', 'By the Sea': 'البحر', 'Tasty Treats': 'أكلات', 'Nature': 'طبيعة', 'Sky and Space': 'السماء والفضاء', 'Treasures': 'كنوز',
    'Game modes': 'أوضاع اللعب', 'No harbor limit and no losing. Just paint and relax.': 'ما في حد للميناء وما في خسارة. لوّن وارتاح.', 'Finish the picture before the clock runs out.': 'خلّص الصورة قبل ما يخلص الوقت.',
    'Pick a photo and it becomes a picture to paint.': 'اختار صورة وبتصير لغز تلوّنه.', 'Pick': 'اختار', 'Your photo levels': 'مراحل صورك',
    'That picture could not be opened.': 'ما قدرنا نفتح هاي الصورة.', 'Pick a size. Bigger shows more detail but takes longer.': 'اختار الحجم. الأكبر بيبيّن تفاصيل أكثر بس بياخذ وقت أطول.', 'Paint it': 'لوّنها', 'Cancel': 'إلغاء',
    'No event right now. The next one is coming soon.': 'ما في حدث هلأ. الجاي قريب.', '{n} special pictures. Paint them all before the event ends for a gold badge and 600 coins.': '{n} صور مميزة. لوّنهم كلهم قبل ما يخلص الحدث وخذ شارة ذهبية و600 عملة.',
    'Ends in {d} days': 'بيخلص بعد {d} أيام', 'Collect the event prize': 'خذ جائزة الحدث', 'Event badge won!': 'ربحت شارة الحدث!', 'until {d}': 'لحد {d}',
    'Winter Festival': 'مهرجان الشتاء', 'Ramadan Nights': 'ليالي رمضان', 'Eid Joy': 'فرحة العيد',
    'Sunny Bay': 'الخليج المشمس', 'Winter Port': 'ميناء الشتاء', 'Desert Oasis': 'واحة الصحرا', 'Night Harbor': 'ميناء الليل', 'Tropical Isle': 'الجزيرة الاستوائية', 'Chapter {n}': 'الفصل {n}',
    'Classic boat': 'المركب الكلاسيكي', 'Sailboat': 'مركب شراعي', 'Tugboat': 'قاطرة بحرية', 'Duck boat': 'مركب البطة', 'Golden yacht': 'اليخت الذهبي', 'In use': 'مستخدم', 'Yours': 'إلك',
    'Change how your paint boats look. Colors stay the same.': 'غيّر شكل مراكب الدهان. الألوان بتضل نفسها.',
    'Painted by boats in Tint Harbor': 'لوّنتها المراكب في Tint Harbor', 'I painted “{n}” in Tint Harbor!': 'لوّنت «{n}» في Tint Harbor!', 'Making your video…': 'عم نعمل الفيديو…', 'Saved to your downloads.': 'انحفظت بالتنزيلات.',
    '{name} · part {n}': '{name} · جزء {n}', 'New best time: {t}s': 'أحسن وقت جديد: {t} ث', 'best': 'الأفضل', 'Your photo': 'صورتك',
  };
  // picture names come from levels.js (English name -> Arabic)
  function addNames() {
    if (!window.TH || !TH.PICS) return;
    for (const k in TH.PICS) if (TH.NAMES_AR[k]) AR[TH.PICS[k].name] = TH.NAMES_AR[k];
  }
  const pats = [];
  let ready = false;
  function prep() {
    if (ready) return; ready = true; addNames();
    for (const k in AR) if (k.indexOf('{') >= 0) {
      const names = [], re = '^' + k.replace(/[.*+?^$()|[\]\\]/g, '\\$&').replace(/\{(\w+)\}/g, (_, n) => { names.push(n); return '(.+?)'; }) + '$';
      pats.push({ re: new RegExp(re), names, out: AR[k] });
    }
  }
  function fill(s, v) { return s.replace(/\{(\w+)\}/g, (_, k) => (v && v[k] != null ? v[k] : '')); }
  // translate one piece of finished English text (exact, or by a pattern with {slots})
  function tx(s) {
    if (lang !== 'ar' || !s) return s; prep();
    if (AR[s]) return AR[s];
    const m = /^([^A-Za-z]*)([\s\S]*?)([\s.!?:]*)$/.exec(s);
    if (m && m[2] && m[2] !== s) { const inner = AR[m[2]] || AR[m[2] + m[3].trim()]; if (inner) return m[1] + inner + (AR[m[2] + m[3].trim()] ? '' : m[3]); }
    for (const p of pats) {
      const r = p.re.exec(s); if (!r) continue;
      const v = {}; p.names.forEach((n, i) => { v[n] = AR[r[i + 1]] || r[i + 1]; });
      return fill(p.out, v);
    }
    if (m && m[2]) for (const p of pats) { const r = p.re.exec(m[2]); if (r) { const v = {}; p.names.forEach((n, i) => { v[n] = AR[r[i + 1]] || r[i + 1]; }); return m[1] + fill(p.out, v) + m[3]; } }
    return s;
  }
  window.T = function (en, v) { if (lang !== 'ar') return fill(en, v); prep(); const vv = {}; if (v) for (const k in v) vv[k] = typeof v[k] === 'string' ? tx(v[k]) : v[k]; return AR[en] ? fill(AR[en], vv) : tx(fill(en, v)); };
  window.TX = tx;
  // translate every text node under a root (used for windows and the home screen)
  window.TDom = function (root) {
    if (lang !== 'ar' || !root) return; prep();
    const w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT); const list = []; let n;
    while ((n = w.nextNode())) list.push(n);
    for (const t of list) { const raw = t.nodeValue, s = raw.trim(); if (!s || !/[A-Za-z]/.test(s)) continue; const o = tx(s); if (o !== s) t.nodeValue = raw.replace(s, o); }
  };
  window.TApply = function () {
    document.documentElement.lang = lang; document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
    if (lang !== 'ar') return;
    document.querySelectorAll('[data-t]').forEach((e) => { e.textContent = window.T(e.dataset.t); });
    window.TDom(document.body);
  };
})();
