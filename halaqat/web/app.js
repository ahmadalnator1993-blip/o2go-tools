/* Halaqat (حلقات) — short-drama app UI, shared by Android (WebView) and iPhone (WKWebView).
 * Native side exposes window.HalaqatNative (void methods) and calls back into window.H.*.
 * Without a native side (web preview) a mock bridge simulates ads and purchases. */
(function () {
  'use strict';
  const CATALOG_URL = 'https://ahmadalnator1993-blip.github.io/o2go-tools/halaqat/catalog.json';
  const SHARE_BASE = 'https://ahmadalnator1993-blip.github.io/o2go-tools/halaqat/s.html';
  const PRIVACY = 'https://ahmadalnator1993-blip.github.io/o2go-tools/halaqat/privacy.html';
  const $ = (s, r) => (r || document).querySelector(s);
  const $$ = (s, r) => Array.from((r || document).querySelectorAll(s));
  const el = (html) => { const t = document.createElement('template'); t.innerHTML = html.trim(); return t.content.firstElementChild; };
  const esc = (s) => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const today = () => { const d = new Date(); return d.getFullYear() + '-' + (d.getMonth() + 1) + '-' + d.getDate(); };

  /* ---------------- language (follows the phone) ---------------- */
  const lang0 = ((window.HalaqatNative && HalaqatNative.lang && HalaqatNative.lang()) || window.__hLang || new URLSearchParams(location.search).get('lang') || navigator.language || 'ar').slice(0, 2).toLowerCase();
  const AR = lang0 === 'ar';
  document.documentElement.lang = AR ? 'ar' : 'en';
  document.documentElement.dir = AR ? 'rtl' : 'ltr';
  const L = {
    ar: {
      app: 'حلقات', home: 'الرئيسية', discover: 'اكتشف', mylist: 'مسلسلاتي', rewards: 'المكافآت',
      watchNow: 'شاهد الآن', cont: 'تابع الحلقة', ep: 'الحلقة', eps: 'حلقة', free: 'مجاناً', freeN: 'أول {n} حلقات مجاناً',
      continue: 'تابع المشاهدة', all: 'كل المسلسلات', soon: 'قريباً', exclusive: 'مسلسلات حصرية', addList: 'قائمتي', inList: 'في قائمتي',
      locked: 'الحلقة {n} مقفلة', lockSub: 'افتحها وتابع القصة من حيث توقفت', byAd: 'شاهد إعلاناً قصيراً وافتح الحلقة', adsLeft: 'متبقٍّ اليوم: {n}',
      byCoins: 'افتح بـ {n} عملة', topup: 'اشحن العملات', vipAll: 'VIP: كل الحلقات بلا إعلانات', auto: 'افتح الحلقات التالية تلقائياً بالعملات',
      bal: 'رصيدك: {n} عملة', orFree: 'أو ابدأ مسلسلاً آخر مجاناً', unlockedCoins: 'فُتحت الحلقة {n} مقابل {c} عملة', unlocked: 'فُتحت الحلقة {n}',
      noAd: 'لا يوجد إعلان متاح الآن، حاول بعد قليل', adLimit: 'وصلت إلى حد الإعلانات اليوم، يمكنك الفتح بالعملات', endTitle: 'انتهى الموسم الأول',
      endSub: 'تابع مسلسلاً آخر من حلقات', more: 'شاهد أيضاً', soonEp: 'هذه الحلقة قيد الإنتاج، ستتوفر قريباً', like: 'أعجبني', list: 'الحلقات', share: 'مشاركة',
      shareText: 'شاهد مسلسل «{t}» على تطبيق حلقات', store: 'متجر العملات', storeSub: 'العملات تفتح الحلقات ولا تنتهي صلاحيتها', bonus: '+{n} هدية', hot: 'الأكثر طلباً',
      vipT: 'عضوية VIP', vip1: 'كل حلقات كل المسلسلات مفتوحة', vip2: 'بلا إعلانات', vip3: 'الحلقات الجديدة فور نزولها', week: 'أسبوعياً', month: 'شهرياً', perWeek: '/ أسبوع', perMonth: '/ شهر', best: 'الأوفر',
      vipOn: 'أنت مشترك في VIP', subFine: 'يتجدد الاشتراك تلقائياً ويمكنك إلغاؤه في أي وقت من إعدادات المتجر.', privacy: 'سياسة الخصوصية', adPriv: 'إعدادات خصوصية الإعلانات', terms: 'شروط الاستخدام', restore: 'استعادة المشتريات',
      wallet: 'رصيد العملات', daily: 'المكافأة اليومية', dayN: 'يوم {n}', claim: 'استلم {n} عملة', claimed: 'استلمت مكافأة اليوم، عد غداً', earn: 'اربح عملات إضافية',
      adCoins: 'شاهد إعلاناً واربح {n} عملة', buyCoins: 'اشترِ عملات', settings: 'الإعدادات', autoS: 'الفتح التلقائي بالعملات', autoSub: 'عند انتهاء الحلقة تُفتح التالية مباشرة',
      notif: 'تنبيهات الحلقات الجديدة', notifSub: 'وتذكير المكافأة اليومية', manage: 'إدارة الاشتراك', version: 'الإصدار', got: 'حصلت على {n} عملة',
      welcome: 'هدية ترحيب', welcomeSub: 'أهلاً بك في حلقات! هذه {n} عملة لتفتح بها أول حلقة مقفلة.', dailyGift: 'مكافأتك اليومية', dailySub: 'اليوم {d} من 7، عد كل يوم لتكبر المكافأة.',
      take: 'استلم', emptyList: 'لم تبدأ أي مسلسل بعد', browse: 'تصفح المسلسلات', saved: 'المحفوظة', history: 'شاهدتها مؤخراً', watchSeries: 'شاهد المسلسل كاملاً',
      buyFail: 'لم تكتمل عملية الشراء', storeNA: 'المتجر غير جاهز بعد، حاول بعد قليل', preview: 'نسخة معاينة', mockAd: 'إعلان تجريبي', tapSound: 'اضغط لتشغيل الصوت',
      nextIn: 'الحلقة التالية', comingSeries: 'يعرض قريباً', notify: 'نبّهني', notifyOn: 'سننبهك عند العرض', season: 'الموسم الأول'
    },
    en: {
      app: 'Halaqat', home: 'Home', discover: 'Discover', mylist: 'My shows', rewards: 'Rewards',
      watchNow: 'Watch now', cont: 'Continue ep.', ep: 'Episode', eps: 'episodes', free: 'Free', freeN: 'First {n} episodes free',
      continue: 'Continue watching', all: 'All series', soon: 'Coming soon', exclusive: 'Exclusive series', addList: 'My list', inList: 'In my list',
      locked: 'Episode {n} is locked', lockSub: 'Unlock it and pick up the story', byAd: 'Watch a short ad to unlock', adsLeft: '{n} left today',
      byCoins: 'Unlock for {n} coins', topup: 'Get coins', vipAll: 'VIP: every episode, no ads', auto: 'Auto-unlock next episodes with coins',
      bal: 'Balance: {n} coins', orFree: 'Or start another series for free', unlockedCoins: 'Episode {n} unlocked for {c} coins', unlocked: 'Episode {n} unlocked',
      noAd: 'No ad available right now, try again shortly', adLimit: 'Daily ad limit reached, you can unlock with coins', endTitle: 'End of season one',
      endSub: 'Start another Halaqat series', more: 'You may also like', soonEp: 'This episode is in production and coming soon', like: 'Like', list: 'Episodes', share: 'Share',
      shareText: 'Watch “{t}” on Halaqat', store: 'Coin store', storeSub: 'Coins unlock episodes and never expire', bonus: '+{n} bonus', hot: 'Popular',
      vipT: 'VIP membership', vip1: 'Every episode of every series', vip2: 'No ads', vip3: 'New episodes the moment they land', week: 'Weekly', month: 'Monthly', perWeek: '/ week', perMonth: '/ month', best: 'Best value',
      vipOn: 'You are a VIP member', subFine: 'Subscription renews automatically. Cancel anytime in your store account settings.', privacy: 'Privacy Policy', adPriv: 'Ad privacy settings', terms: 'Terms of Use', restore: 'Restore purchases',
      wallet: 'Coin balance', daily: 'Daily reward', dayN: 'Day {n}', claim: 'Claim {n} coins', claimed: 'Claimed today, come back tomorrow', earn: 'Earn more coins',
      adCoins: 'Watch an ad, earn {n} coins', buyCoins: 'Buy coins', settings: 'Settings', autoS: 'Auto-unlock with coins', autoSub: 'The next episode opens as soon as one ends',
      notif: 'New episode alerts', notifSub: 'and daily reward reminders', manage: 'Manage subscription', version: 'Version', got: 'You got {n} coins',
      welcome: 'Welcome gift', welcomeSub: 'Welcome to Halaqat! Here are {n} coins to unlock your first locked episode.', dailyGift: 'Your daily reward', dailySub: 'Day {d} of 7, come back daily for bigger rewards.',
      take: 'Claim', emptyList: 'You have not started a series yet', browse: 'Browse series', saved: 'Saved', history: 'Recently watched', watchSeries: 'Watch the full series',
      buyFail: 'Purchase was not completed', storeNA: 'Store not ready yet, try again shortly', preview: 'Preview build', mockAd: 'Test ad', tapSound: 'Tap for sound',
      nextIn: 'Next episode', comingSeries: 'Premiering soon', notify: 'Notify me', notifyOn: 'We will let you know', season: 'Season one'
    }
  }[AR ? 'ar' : 'en'];
  const T0 = (k, v) => String(L[k] || k).replace(/\{(\w+)\}/g, (_, x) => v && v[x] != null ? v[x] : '');
  // Arabic number agreement: 3–10 take the plural, 2 the dual, 1 and 11+ the singular.
  const NA = (t) => !AR ? t : String(t).replace(/(\d+) (حلقة|عملة)/g, (m, d, w) => {
    const n = +d; if (n === 2) return w === 'حلقة' ? 'حلقتان' : 'عملتان';
    if (n >= 3 && n <= 10) return d + ' ' + (w === 'حلقة' ? 'حلقات' : 'عملات'); return m; });
  const T = (k, v) => NA(T0(k, v));
  const tt = (o, k) => (!AR && o[k + 'En']) ? o[k + 'En'] : o[k];

  /* ---------------- icons ---------------- */
  const I = {
    home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M3 10.5 12 3l9 7.5V20a1 1 0 0 1-1 1h-5v-6h-6v6H4a1 1 0 0 1-1-1z"/></svg>',
    disc: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="5" y="2.5" width="14" height="19" rx="3"/><path d="m10 9 5 3-5 3z" fill="currentColor"/></svg>',
    list: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M4 6h16M4 12h10M4 18h7"/><path d="M17 14v7l3-2"/></svg>',
    gift: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><rect x="3" y="8" width="18" height="5" rx="1"/><path d="M5 13v7h14v-7M12 8v12M12 8S10 3 7.5 4.5 9 8 12 8zm0 0s2-5 4.5-3.5S15 8 12 8z"/></svg>',
    back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
    heart: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M12 20s-7.5-4.6-9.2-9.3C1.6 7.2 4 4 7.3 4c2 0 3.4 1.1 4.7 2.8C13.3 5.1 14.7 4 16.7 4 20 4 22.4 7.2 21.2 10.7 19.5 15.4 12 20 12 20z"/></svg>',
    grid: '<svg viewBox="0 0 24 24" fill="currentColor"><rect x="3" y="3" width="7.5" height="7.5" rx="1.6"/><rect x="13.5" y="3" width="7.5" height="7.5" rx="1.6"/><rect x="3" y="13.5" width="7.5" height="7.5" rx="1.6"/><rect x="13.5" y="13.5" width="7.5" height="7.5" rx="1.6"/></svg>',
    share: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M13 4.5V9C6.5 9.8 4 14.3 3 19.5 5.5 16 8.7 14.4 13 14.4v4.6l8-7.2z"/></svg>',
    plus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round"><path d="M12 5v14M5 12h14"/></svg>',
    check: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="m5 12.5 4.5 4.5L19 7.5"/></svg>',
    lock: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M7 10V7.5a5 5 0 0 1 10 0V10h1a1 1 0 0 1 1 1v9a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1v-9a1 1 0 0 1 1-1zm2 0h6V7.5a3 3 0 0 0-6 0z"/></svg>',
    play: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M7 4.5v15l13-7.5z"/></svg>',
    playBig: '<svg viewBox="0 0 80 80"><circle cx="40" cy="40" r="38" fill="rgba(0,0,0,.45)"/><path d="M32 24v32l25-16z" fill="#fff"/></svg>',
    ad: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2.5" y="5" width="19" height="14" rx="3"/><path d="m10 9 5 3-5 3z" fill="currentColor"/></svg>',
    crown: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M3 8l4.5 4L12 5l4.5 7L21 8l-2 11H5z"/></svg>',
    bell: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M6 16V11a6 6 0 1 1 12 0v5l2 2H4zM10 20a2 2 0 0 0 4 0"/></svg>',
    mute: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M4 9h4l5-4v14l-5-4H4zM16 9l5 6m0-6-5 6" stroke="currentColor" stroke-width="2"/></svg>',
    film: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6"><rect x="3" y="4" width="18" height="16" rx="2"/><path d="M7 4v16M17 4v16M3 9h4M3 15h4M17 9h4M17 15h4"/></svg>'
  };
  const coinI = '<span class="coin"></span>';

  /* ---------------- state ---------------- */
  const KEY = 'halaqat_v1';
  const S = Object.assign({
    coins: 0, unlocked: {}, prog: {}, liked: {}, saved: [], hist: [], done: {}, check: { last: '', streak: 0 },
    ads: { d: '', n: 0 }, coinAds: { d: '', n: 0 }, auto: true, notif: true, tokens: [], welcomed: false,
    epsSinceInter: 0, notifySoon: [], known: {}
  }, (() => { try { return JSON.parse(localStorage.getItem(KEY)) || {}; } catch (e) { return {}; } })());
  const save = () => { try { localStorage.setItem(KEY, JSON.stringify(S)); } catch (e) { } };
  let ST = { vip: false, prices: {}, platform: '', version: '' };

  /* ---------------- catalog ---------------- */
  let CAT = null;
  const series = () => (CAT && CAT.series) || [];
  const byId = (id) => series().find(s => s.id === id);
  const live = () => series().filter(s => s.status !== 'coming');
  const E = () => Object.assign({ episodeCost: 30, welcomeCoins: 50, daily: [10, 10, 15, 15, 20, 25, 50], adUnlocksPerDay: 15, coinAdsPerDay: 5, coinAdReward: 10 }, (CAT && CAT.economy) || {});
  const media = (u) => !u ? '' : /^https?:/.test(u) ? u : ((CAT.mediaBase || '') + u);
  const freeN = (s) => s.freeEpisodes == null ? 3 : s.freeEpisodes;
  const cost = (s) => s.episodeCost || E().episodeCost;

  async function loadCatalog() {
    let local = window.__CATALOG || null;
    if (!local) { try { local = await (await fetch('catalog.json')).json(); } catch (e) { } }
    let cached = null; try { cached = JSON.parse(localStorage.getItem('halaqat_cat')); } catch (e) { }
    const pick = (a, b) => !a ? b : !b ? a : ((b.version || 0) > (a.version || 0) ? b : a);
    CAT = pick(local, cached);
    if (window.__noRemote) return;
    try {
      const r = await fetch(CATALOG_URL + '?t=' + Math.floor(Date.now() / 600000), { cache: 'no-store' });
      if (r.ok) {
        const remote = await r.json();
        if (remote && remote.series && (!CAT || (remote.version || 0) >= (CAT.version || 0))) {
          CAT = remote; localStorage.setItem('halaqat_cat', JSON.stringify(remote));
          render(); checkNewEpisodes();
        }
      }
    } catch (e) { }
  }

  function checkNewEpisodes() {
    // remember how many episodes each series has; the native side uses this to notify about new ones
    series().forEach(s => { const n = (s.episodes || []).filter(e => e.video).length; S.known[s.id] = Math.max(S.known[s.id] || 0, n); });
    save(); syncFollow();
  }
  function syncFollow() {
    const follow = {};
    series().forEach(s => { if (S.saved.includes(s.id) || S.prog[s.id] || S.notifySoon.includes(s.id)) follow[s.id] = S.known[s.id] || 0; });
    nat('follow', JSON.stringify({ url: CATALOG_URL, series: follow, ar: AR }));
  }

  /* ---------------- native bridge ---------------- */
  const NATIVE = window.HalaqatNative || null;
  function nat(m, ...a) { try { if (NATIVE && NATIVE[m]) return NATIVE[m](...a.map(x => x == null ? '' : x)); if (!NATIVE) return MOCK[m] && MOCK[m](...a); } catch (e) { } }
  const H = window.H = {
    onStore(o) { ST = Object.assign(ST, o || {}); renderWallets(); if (cur.tab === 'rewards') renderRewards(); refreshLocks(); if (sheetOpen === 'store') openStore(); },
    onReward(tag, ok) { const f = pendingReward[tag]; delete pendingReward[tag]; if (f) f(!!ok); },
    onPurchased(id, token) {
      if (token && S.tokens.includes(token)) { nat('consume', token); return; }
      const p = ((CAT && CAT.products && CAT.products.coins) || []).find(x => x.id === id);
      if (!p) { nat('consume', token); return; }
      const n = p.coins + (p.bonus || 0);
      S.coins += n; if (token) { S.tokens.push(token); S.tokens = S.tokens.slice(-50); }
      save(); nat('consume', token); renderWallets(); toast(T('got', { n })); closeSheet(); refreshLocks();
      if (pendingUnlock) { const u = pendingUnlock; pendingUnlock = null; tryCoins(u.sid, u.n); }
    },
    onPurchaseFailed(why) { toast(why === 'store_not_ready' ? T('storeNA') : T('buyFail')); },
    onDeepLink(url) { if (url) openLink(String(url)); },
    onResume() { renderWallets(); maybeDaily(); },
    onBack() { if (sheetOpen) { closeSheet(); return true; } if (!$('#player').classList.contains('hide')) { closePlayer(); return true; } if (!$('#series').classList.contains('hide')) { closeSeries(); return true; } if (cur.tab !== 'home') { tab('home'); return true; } return false; }
  };
  window.onBack = H.onBack;

  /* mock bridge for the browser preview */
  const MOCK = {
    rewarded(tag) {
      const m = el(`<div id="mockad"><div style="font-size:13px;opacity:.7">${T('mockAd')}</div><div class="cnt">5</div><div style="font-size:13px;opacity:.7">AdMob Rewarded</div></div>`);
      document.body.appendChild(m); let n = 5;
      const iv = setInterval(() => { n--; $('.cnt', m).textContent = n; if (n <= 0) { clearInterval(iv); m.remove(); H.onReward(tag, true); } }, 1000);
    },
    interstitial() { }, ready() { setTimeout(() => H.onStore({ vip: !!S._mockVip, prices: {}, platform: 'web' }), 50); },
    buy(id) {
      if (/^vip/.test(id)) { S._mockVip = true; save(); H.onStore({ vip: true }); toast(T('vipOn')); closeSheet(); return; }
      H.onPurchased(id, 'mock-' + Date.now());
    },
    consume() { }, restore() { }, manage() { }, follow() { }, notify() { }, share(t) { try { navigator.share && navigator.share({ text: t }); } catch (e) { } }, open(u) { window.open(u, '_blank'); }, haptic() { }
  };

  /* ---------------- ui helpers ---------------- */
  let toastT;
  function toast(t) { const x = $('#toast'); x.textContent = t; x.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(() => x.classList.remove('on'), 2400); }
  function art(s, opt) {
    if (s.poster) return `<div class="poster" style="background-image:url('${esc(media(s.poster))}')"></div>`;
    const c = s.colors || ['#7a4a12', '#2a0f0f'];
    return `<div class="poster"><div class="art" style="--a1:${esc(c[0])};--a2:${esc(c[1])};background:${esc(c[2] || '#141018')}">
      <span class="glyph">${esc(s.glyph || '')}</span><b>${esc(tt(s, 'title'))}</b>${opt && opt.sub ? `<em>${esc(opt.sub)}</em>` : ''}</div></div>`;
  }
  function epsCount(s) { return s.episodeCount || (s.episodes || []).length; }
  function progressOf(s) { const p = S.prog[s.id]; return p ? p : null; }
  function canWatch(s, n) { return n <= freeN(s) || ST.vip || (S.unlocked[s.id] || []).includes(n); }
  function card(s, cls) {
    const p = progressOf(s), coming = s.status === 'coming';
    const pct = p ? Math.round(((p.ep - 1) + (p.t || 0)) / Math.max(1, epsCount(s)) * 100) : 0;
    return `<button class="card ${cls || ''}" data-sid="${esc(s.id)}">${art(s)}${coming ? `<span class="badge soon">${T('soon')}</span>` : s.badge ? `<span class="badge">${esc(tt(s, 'badge'))}</span>` : ''}
      ${p ? `<div class="bar"><i style="width:${pct}%"></i></div>` : ''}</button>`;
  }
  function cardWrap(s, cls, sub) {
    const c = el(card(s, cls)); c.insertAdjacentHTML('beforeend', `<div class="t">${esc(tt(s, 'title'))}</div><div class="s">${esc(sub || genre(s))}</div>`);
    // poster + labels must share the card
    return c.outerHTML;
  }
  const genre = (s) => (AR ? s.genres : (s.genresEn || s.genres) || []).slice(0, 2).join(' · ');
  function bindCards(root) { $$('[data-sid]', root).forEach(b => b.onclick = () => openSeries(b.dataset.sid)); }

  /* ---------------- tabs ---------------- */
  const cur = { tab: 'home' };
  function renderTabs() {
    const t = [['home', I.home], ['discover', I.disc], ['mylist', I.list], ['rewards', I.gift]];
    $('#tabs').innerHTML = t.map(([k, i]) => `<button data-t="${k}" class="${cur.tab === k ? 'on' : ''}">${i}<span>${T(k)}</span></button>`).join('');
    $$('#tabs button').forEach(b => b.onclick = () => tab(b.dataset.t));
  }
  function tab(k) {
    if (cur.tab === 'discover' && k !== 'discover' && disc) { disc.pauseAll(); }
    cur.tab = k; renderTabs();
    ['home', 'discover', 'mylist', 'rewards'].forEach(x => $('#' + x).classList.toggle('hide', x !== k));
    if (k === 'home') renderHome();
    if (k === 'mylist') renderMyList();
    if (k === 'rewards') renderRewards();
    if (k === 'discover') renderDiscover();
  }
  function topbar() { return `<div class="top"><div class="logo"><i>ح</i>${T('app')}</div><div class="grow"></div><button class="coins" data-store>${coinI}<span class="cn">${S.coins}</span></button></div>`; }
  function renderWallets() { $$('.cn').forEach(x => x.textContent = S.coins); $$('.wallet .n').forEach(x => x.textContent = S.coins); }
  function bindStore(root) { $$('[data-store]', root).forEach(b => b.onclick = () => openStore()); }

  /* ---------------- home ---------------- */
  let heroIdx = 0, heroTimer;
  function renderHome() {
    const h = $('#home'), lv = live();
    if (!CAT) { h.innerHTML = topbar(); return; }
    const contList = S.hist.map(byId).filter(Boolean).filter(s => S.prog[s.id]);
    const coming = series().filter(s => s.status === 'coming');
    heroIdx = heroIdx % Math.max(1, lv.length);
    const hs = lv[heroIdx];
    h.innerHTML = topbar() +
      (hs ? `<div class="hero" id="hero">${art(hs)}<div class="shade"></div><div class="info">
        <div class="tags">${(AR ? hs.genres : hs.genresEn || hs.genres || []).slice(0, 3).map(g => `<span class="tag">${esc(g)}</span>`).join('')}<span class="tag gold">${T('freeN', { n: freeN(hs) })}</span></div>
        <h1>${esc(tt(hs, 'title'))}</h1><p>${esc(tt(hs, 'tagline') || '')}</p>
        <div style="display:flex;gap:10px"><button class="btn gold" id="heroPlay" style="flex:1">${I.play.replace('<svg', '<svg width="18" height="18"')} ${S.prog[hs.id] ? T('cont') + ' ' + S.prog[hs.id].ep : T('watchNow')}</button>
        <button class="btn dark" id="heroInfo">${S.saved.includes(hs.id) ? I.check : I.plus}</button></div></div></div>
        <div class="dots">${lv.map((_, i) => `<b class="${i === heroIdx ? 'on' : ''}"></b>`).join('')}</div>` : '') +
      (contList.length ? `<div class="sec"><h2>${T('continue')}</h2></div><div class="row">${contList.map(s => cardWrap(s, 'wide', T('ep') + ' ' + S.prog[s.id].ep + ' / ' + epsCount(s))).join('')}</div>` : '') +
      `<div class="sec"><h2>${T('exclusive')}</h2><small>${lv.length}</small></div><div class="grid">${lv.map(s => cardWrap(s, '', NA(epsCount(s) + ' ' + T('eps')))).join('')}</div>` +
      (coming.length ? `<div class="sec"><h2>${T('soon')}</h2></div><div class="row">${coming.map(s => cardWrap(s, '', T('comingSeries'))).join('')}</div>` : '');
    bindCards(h); bindStore(h);
    if (hs) {
      $('#heroPlay').onclick = () => playSeries(hs.id);
      $('#heroInfo').onclick = () => { toggleSave(hs.id); renderHome(); };
      $('#hero').addEventListener('click', e => { if (!e.target.closest('button')) openSeries(hs.id); });
      let x0 = null; const hero = $('#hero');
      hero.addEventListener('touchstart', e => x0 = e.touches[0].clientX, { passive: true });
      hero.addEventListener('touchend', e => { if (x0 == null) return; const dx = e.changedTouches[0].clientX - x0; x0 = null; if (Math.abs(dx) > 40) { heroIdx = (heroIdx + ((dx < 0) !== AR ? 1 : lv.length - 1)) % lv.length; renderHome(); } });
    }
    clearInterval(heroTimer);
    if (lv.length > 1) heroTimer = setInterval(() => { if (cur.tab === 'home' && $('#series').classList.contains('hide') && $('#player').classList.contains('hide') && $('#home').scrollTop < 100) { heroIdx = (heroIdx + 1) % lv.length; renderHome(); } }, 6000);
  }
  function toggleSave(id) { const i = S.saved.indexOf(id); if (i >= 0) S.saved.splice(i, 1); else S.saved.unshift(id); save(); syncFollow(); }

  /* ---------------- series detail ---------------- */
  let openSid = null;
  function openSeries(id) {
    const s = byId(id); if (!s) return;
    openSid = id;
    const box = $('#series'); box.classList.remove('hide'); box.scrollTop = 0;
    const p = S.prog[s.id], coming = s.status === 'coming', n = epsCount(s);
    box.innerHTML = `<button class="back" id="sdBack">${I.back}</button>
      <div class="sd-head">${art(s)}<div class="shade"></div></div>
      <div class="sd-body"><h1>${esc(tt(s, 'title'))}</h1>
        <div class="meta">${esc(genre(s))} · ${NA(n + ' ' + T('eps'))} · ${T('season')}</div>
        <div class="tags">${coming ? `<span class="tag">${T('comingSeries')}</span>` : `<span class="tag gold">${T('freeN', { n: freeN(s) })}</span>`}</div>
        <div class="sd-actions">${coming
          ? `<button class="btn gold" id="sdPlay">${I.bell.replace('<svg', '<svg width="18" height="18"')} ${S.notifySoon.includes(s.id) ? T('notifyOn') : T('notify')}</button>`
          : `<button class="btn gold" id="sdPlay">${I.play.replace('<svg', '<svg width="18" height="18"')} ${p ? T('cont') + ' ' + p.ep : T('watchNow')}</button>`}
          <button class="btn line" id="sdSave">${S.saved.includes(s.id) ? I.check.replace('<svg', '<svg width="20" height="20"') + ' ' + T('inList') : I.plus.replace('<svg', '<svg width="20" height="20"') + ' ' + T('addList')}</button></div>
        <p class="desc">${esc(tt(s, 'description') || tt(s, 'tagline') || '')}</p>
        <div class="sec" style="padding:0"><h2>${T('list')}</h2><small>${n}</small></div>
        <div class="eps">${epGrid(s)}</div>
        ${others(s).length ? `<div class="sec" style="padding:0;margin-top:22px"><h2>${T('more')}</h2></div><div class="row" style="padding:0 0 10px">${others(s).map(o => cardWrap(o, '', genre(o))).join('')}</div>` : ''}
      </div>`;
    $('#sdBack').onclick = closeSeries;
    $('#sdSave').onclick = () => { toggleSave(s.id); openSeries(s.id); };
    $('#sdPlay').onclick = () => { if (coming) { if (!S.notifySoon.includes(s.id)) S.notifySoon.push(s.id); save(); syncFollow(); nat('notify', 'true'); openSeries(s.id); toast(T('notifyOn')); } else playSeries(s.id); };
    $$('.ep', box).forEach(b => b.onclick = () => { if (!coming) openPlayer(s.id, +b.dataset.n); });
    $$('.row [data-sid]', box).forEach(b => b.onclick = () => openSeries(b.dataset.sid));
  }
  function epGrid(s) {
    const p = S.prog[s.id], n = epsCount(s), out = [];
    for (let i = 1; i <= n; i++) {
      const e = (s.episodes || [])[i - 1] || {};
      const cls = [p && p.ep === i ? 'cur' : '', (S.done[s.id] || []).includes(i) ? 'done' : '', !e.video ? 'soon' : ''].join(' ');
      out.push(`<button class="ep ${cls}" data-n="${i}">${i}${canWatch(s, i) ? (i <= freeN(s) ? `<span class="fr">${T('free')}</span>` : '') : `<span class="lk">${I.lock}</span>`}</button>`);
    }
    return out.join('');
  }
  const others = (s) => live().filter(o => o.id !== s.id);
  function closeSeries() { openSid = null; $('#series').classList.add('hide'); if (cur.tab === 'home') renderHome(); if (cur.tab === 'mylist') renderMyList(); }
  function playSeries(id) { const s = byId(id); const p = S.prog[id]; openPlayer(id, p ? p.ep : 1, p ? p.t * ((s.episodes[p.ep - 1] || {}).dur || 0) : 0); }

  /* ---------------- feed (vertical swipe player) ---------------- */
  class Feed {
    constructor(host, items, opt) {
      this.host = host; this.items = items; this.opt = opt || {}; this.idx = -1; this.vids = new Map();
      host.innerHTML = `<div class="feed"></div>`; this.f = $('.feed', host);
      items.forEach((it, i) => this.f.appendChild(this.slide(it, i)));
      this.io = new IntersectionObserver(es => es.forEach(e => { if (e.isIntersecting && e.intersectionRatio > 0.6) this.activate(+e.target.dataset.i); }), { root: this.f, threshold: [0.6] });
      $$('.slide', this.f).forEach(x => this.io.observe(x));
    }
    slide(it, i) {
      const s = byId(it.sid);
      if (it.type === 'end') {
        const o = others(s);
        const d = el(`<div class="slide" data-i="${i}"><div class="endc"><div style="font-size:44px">🎬</div><h2>${T('endTitle')}</h2><p>${T('endSub')}</p>
          <div class="list" style="display:flex;gap:12px;justify-content:center">${o.map(x => cardWrap(x, '', T('freeN', { n: freeN(x) }))).join('')}</div></div></div>`);
        $$('[data-sid]', d).forEach(b => b.onclick = () => { this.destroy(); openPlayer(b.dataset.sid, S.prog[b.dataset.sid] ? S.prog[b.dataset.sid].ep : 1); });
        return d;
      }
      const e = s.episodes[it.n - 1] || {};
      const d = el(`<div class="slide" data-i="${i}">
        <div class="ph">${art(s)}</div><div class="ov"></div>
        <div class="p-top">${this.opt.back ? `<button class="ic" data-act="close">${I.back}</button>` : ''}<div class="p-title">${esc(tt(s, 'title'))} · ${T('ep')} ${it.n}</div></div>
        <div class="p-info"><h3>${esc(tt(e, 'title') || (T('ep') + ' ' + it.n))}</h3><p>${esc(tt(s, 'tagline') || '')}</p>
          ${this.opt.discover ? `<button class="btn gold mini" style="margin-top:10px;pointer-events:auto" data-act="full">${T('watchSeries')}</button>` : ''}</div>
        <div class="p-side">
          <button data-act="like" class="${S.liked[s.id] ? 'liked' : ''}">${I.heart}<span>${T('like')}</span></button>
          <button data-act="eps">${I.grid}<span>${T('list')}</span></button>
          <button data-act="save">${S.saved.includes(s.id) ? I.check : I.plus}<span>${T('addList')}</span></button>
          <button data-act="share">${I.share}<span>${T('share')}</span></button>
        </div>
        <div class="prog"><div><i style="width:0"></i></div></div></div>`);
      d.addEventListener('click', ev => {
        const a = ev.target.closest('[data-act]');
        if (!a) { if (ev.target.closest('.lock,.prog')) return; this.toggle(i); return; }
        ev.stopPropagation();
        const act = a.dataset.act;
        if (act === 'close') closePlayer();
        if (act === 'like') { S.liked[s.id] = !S.liked[s.id]; save(); a.classList.toggle('liked', !!S.liked[s.id]); nat('haptic'); }
        if (act === 'save') { toggleSave(s.id); a.innerHTML = (S.saved.includes(s.id) ? I.check : I.plus) + `<span>${T('addList')}</span>`; }
        if (act === 'share') nat('share', T('shareText', { t: tt(s, 'title') }) + '\n' + SHARE_BASE + '?s=' + s.id + '&e=' + it.n);
        if (act === 'eps') this.epSheet(s);
        if (act === 'full') { this.pauseAll(); playSeries(s.id); }
      });
      $('.prog', d).addEventListener('click', ev => {
        const v = this.vids.get(i); if (!v || !v.duration) return;
        const r = ev.currentTarget.firstElementChild.getBoundingClientRect();
        let x = (ev.clientX - r.left) / r.width; if (AR) x = 1 - x;
        v.currentTime = Math.max(0, Math.min(1, x)) * v.duration;
      });
      return d;
    }
    epSheet(s) {
      openSheet('eps', `<h2>${esc(tt(s, 'title'))}</h2><div class="sub">${NA(epsCount(s) + ' ' + T('eps'))} · ${T('freeN', { n: freeN(s) })}</div><div class="eplist">${epGrid(s)}</div>`, sh => {
        $$('.ep', sh).forEach(b => b.onclick = () => { closeSheet(); const n = +b.dataset.n; const j = this.items.findIndex(x => x.sid === s.id && x.n === n); if (j >= 0 && !this.opt.discover) this.go(j, false); else { this.pauseAll(); openPlayer(s.id, n); } });
      });
    }
    slideEl(i) { return this.f.children[i]; }
    go(i, smooth) { const sl = this.slideEl(i); if (sl) sl.scrollIntoView({ behavior: smooth ? 'smooth' : 'auto', block: 'start' }); if (!smooth) this.activate(i); }
    video(i) {
      if (this.vids.has(i)) return this.vids.get(i);
      const it = this.items[i]; if (!it || it.type !== 'ep') return null;
      const s = byId(it.sid), e = s.episodes[it.n - 1] || {};
      if (!e.video || !canWatch(s, it.n)) return null;
      const v = document.createElement('video');
      v.setAttribute('playsinline', ''); v.setAttribute('webkit-playsinline', ''); v.preload = 'auto';
      if (e.thumb) v.poster = media(e.thumb);
      v.src = media(e.video);
      const sl = this.slideEl(i); sl.insertBefore(v, sl.querySelector('.ov'));
      const bar = $('.prog i', sl);
      let lastSave = 0;
      v.addEventListener('timeupdate', () => {
        if (!v.duration) return; const r = v.currentTime / v.duration; bar.style.width = (r * 100) + '%';
        if (this.idx === i && Date.now() - lastSave > 3000) { lastSave = Date.now(); setProg(s.id, it.n, r); }
      });
      v.addEventListener('waiting', () => this.spin(i, true)); v.addEventListener('playing', () => { this.spin(i, false); this.pausedUI(i, false); });
      v.addEventListener('canplay', () => this.spin(i, false));
      v.addEventListener('error', () => { this.spin(i, false); });
      v.addEventListener('ended', () => this.ended(i));
      this.vids.set(i, v); return v;
    }
    spin(i, on) { const sl = this.slideEl(i); let x = $('.spin', sl); if (on && !x) sl.appendChild(el('<div class="spin"></div>')); if (!on && x) x.remove(); }
    pausedUI(i, on) { const sl = this.slideEl(i); let x = $('.paused', sl); if (on && !x) sl.appendChild(el(`<div class="paused">${I.playBig}</div>`)); if (!on && x) x.remove(); }
    activate(i) {
      if (i === this.idx) return;
      this.idx = i;
      this.vids.forEach((v, k) => { if (k !== i) { v.pause(); } if (Math.abs(k - i) > 1) { v.removeAttribute('src'); v.load(); v.remove(); this.vids.delete(k); } });
      const it = this.items[i]; if (!it || it.type !== 'ep') return;
      const s = byId(it.sid);
      this.lockUI(i);
      if (canWatch(s, it.n)) {
        const e = s.episodes[it.n - 1] || {};
        if (!e.video) { this.soonUI(i); return; }
        const v = this.video(i);
        if (v) {
          if (this.startAt && this.startAt.i === i) { const t = this.startAt.t; this.startAt = null; const st = () => { if (t > 1 && v.duration && t < v.duration - 3) v.currentTime = t; }; if (v.readyState >= 1) st(); else v.addEventListener('loadedmetadata', st, { once: true }); }
          this.play(v, i);
          touchHist(s.id); setProg(s.id, it.n, S.prog[s.id] && S.prog[s.id].ep === it.n ? S.prog[s.id].t : 0);
        }
      }
      this.video(i + 1);
      if (this.opt.onActivate) this.opt.onActivate(it);
    }
    play(v, i) {
      const p = v.play(); if (p && p.catch) p.catch(() => { v.muted = true; v.play().catch(() => this.pausedUI(i, true)); this.soundHint(i, v); });
    }
    soundHint(i, v) {
      const sl = this.slideEl(i); if ($('.sh', sl)) return;
      const b = el(`<button class="btn dark mini sh" style="position:absolute;top:calc(var(--safeT) + 60px);left:50%;transform:translateX(-50%);z-index:6">${T('tapSound')}</button>`);
      b.onclick = (e) => { e.stopPropagation(); this.vids.forEach(x => x.muted = false); window.__unmuted = true; b.remove(); };
      sl.appendChild(b);
    }
    toggle(i) { const v = this.vids.get(i); if (!v || !v.src) return; if (v.paused) { this.play(v, i); this.pausedUI(i, false); } else { v.pause(); this.pausedUI(i, true); } }
    pauseAll() { this.vids.forEach(v => v.pause()); }
    soonUI(i) { const sl = this.slideEl(i); if ($('.lock', sl)) return; sl.appendChild(el(`<div class="lock" style="justify-content:center"><div style="text-align:center">${I.film.replace('<svg', '<svg width="54" height="54" style="opacity:.6"')}</div><h3>${T('soon')}</h3><div class="sub">${T('soonEp')}</div></div>`)); }
    lockUI(i) {
      const it = this.items[i], s = byId(it.sid), sl = this.slideEl(i);
      const old = $('.lock', sl); if (old) old.remove();
      sl.classList.toggle('locked', !canWatch(s, it.n));
      if (canWatch(s, it.n)) return;
      const c = cost(s), left = Math.max(0, E().adUnlocksPerDay - adCount('ads'));
      const o = others(s).filter(x => !S.done[x.id] || S.done[x.id].length < freeN(x));
      const box = el(`<div class="lock">
        <div style="text-align:center;color:var(--gold)">${I.lock.replace('<svg', '<svg width="40" height="40"')}</div>
        <h3>${T('locked', { n: it.n })}</h3><div class="sub">${T('lockSub')}</div>
        <button class="btn gold w" data-l="ad">${I.ad.replace('<svg', '<svg width="20" height="20"')} ${T('byAd')}</button>
        <div class="bal" style="margin-top:4px">${T('adsLeft', { n: left })}</div>
        ${S.coins >= c ? `<button class="btn line w" data-l="coins">${coinI} ${T('byCoins', { n: c })}</button>` : `<button class="btn line w" data-l="topup">${coinI} ${T('topup')}</button>`}
        <button class="btn vip w" data-l="vip">${I.crown.replace('<svg', '<svg width="18" height="18"')} ${T('vipAll')}</button>
        <label class="opt"><input type="checkbox" ${S.auto ? 'checked' : ''}> ${T('auto')}</label>
        <div class="bal">${T('bal', { n: S.coins })}</div>
        ${o.length ? `<div class="xpromo"><div class="h">${T('orFree')}</div><div class="list">${o.map(x => cardWrap(x, '', T('freeN', { n: freeN(x) }))).join('')}</div></div>` : ''}
      </div>`);
      box.addEventListener('click', e => e.stopPropagation());
      $('input', box).onchange = (e) => { S.auto = e.target.checked; save(); };
      $$('[data-l]', box).forEach(b => b.onclick = () => {
        const k = b.dataset.l;
        if (k === 'ad') unlockByAd(s.id, it.n);
        if (k === 'coins') tryCoins(s.id, it.n);
        if (k === 'topup') { pendingUnlock = { sid: s.id, n: it.n }; openStore(); }
        if (k === 'vip') openStore('vip');
      });
      $$('[data-sid]', box).forEach(b => b.onclick = () => { this.destroy(); openPlayer(b.dataset.sid, Math.min((S.prog[b.dataset.sid] || { ep: 1 }).ep, freeN(byId(b.dataset.sid)))); });
      sl.appendChild(box);
    }
    refresh() {
      // after an unlock / VIP change: redraw locks and start the active episode if it became watchable
      $$('.slide', this.f).forEach((sl, i) => { const it = this.items[i]; if (it.type === 'ep') this.lockUI(i); });
      const i = this.idx; this.idx = -1; this.activate(i);
    }
    ended(i) {
      const it = this.items[i], s = byId(it.sid);
      markDone(s.id, it.n);
      if (!ST.vip) { S.epsSinceInter++; const ev = (CAT.ads && CAT.ads.interstitialEveryEpisodes) || 2; if (S.epsSinceInter >= ev) { S.epsSinceInter = 0; nat('interstitial'); } save(); }
      const nx = this.items[i + 1];
      if (nx && nx.type === 'ep' && nx.sid === it.sid && !canWatch(s, nx.n) && S.auto && S.coins >= cost(s) && it.n >= freeN(s)) { spend(s.id, nx.n, true); this.lockUI(i + 1); }
      if (nx && !this.opt.discover) setTimeout(() => this.go(i + 1, true), 400);
      else if (this.opt.discover) { const v = this.vids.get(i); if (v) { v.currentTime = 0; } }
    }
    destroy() { this.io.disconnect(); this.vids.forEach(v => { v.pause(); v.removeAttribute('src'); v.load(); }); this.vids.clear(); this.host.innerHTML = ''; }
  }

  function setProg(sid, n, r) { S.prog[sid] = { ep: n, t: r || 0, at: Date.now() }; save(); }
  function touchHist(sid) { S.hist = [sid].concat(S.hist.filter(x => x !== sid)).slice(0, 30); save(); }
  function markDone(sid, n) {
    S.done[sid] = S.done[sid] || []; if (!S.done[sid].includes(n)) S.done[sid].push(n);
    const s = byId(sid); if (n < epsCount(s)) setProg(sid, n + 1, 0); save(); syncFollow();
  }

  /* ---------------- unlocking ---------------- */
  const pendingReward = {}; let pendingUnlock = null;
  function adCount(k) { if (S[k].d !== today()) S[k] = { d: today(), n: 0 }; return S[k].n; }
  function unlockByAd(sid, n) {
    if (adCount('ads') >= E().adUnlocksPerDay) { toast(T('adLimit')); return; }
    const tag = 'ep:' + sid + ':' + n;
    pendingReward[tag] = (ok) => {
      if (!ok) { toast(T('noAd')); return; }
      adCount('ads'); S.ads.n++; addUnlock(sid, n); toast(T('unlocked', { n })); refreshLocks();
    };
    nat('rewarded', tag);
  }
  function tryCoins(sid, n) { const s = byId(sid); if (S.coins < cost(s)) { pendingUnlock = { sid, n }; openStore(); return; } spend(sid, n, false); refreshLocks(); }
  function spend(sid, n, auto) { const s = byId(sid), c = cost(s); S.coins -= c; addUnlock(sid, n); renderWallets(); toast(T('unlockedCoins', { n, c })); }
  function addUnlock(sid, n) { S.unlocked[sid] = S.unlocked[sid] || []; if (!S.unlocked[sid].includes(n)) S.unlocked[sid].push(n); save(); }
  function refreshLocks() { if (player) player.refresh(); if (disc) $$('.slide', disc.f).forEach((sl, i) => disc.lockUI(i)); if (openSid && !$('#series').classList.contains('hide')) { const g = $('#series .eps'); if (g) { g.innerHTML = epGrid(byId(openSid)); $$('.ep', g).forEach(b => b.onclick = () => openPlayer(openSid, +b.dataset.n)); } } }

  /* ---------------- player screen ---------------- */
  let player = null;
  function openPlayer(sid, ep, t) {
    const s = byId(sid); if (!s || s.status === 'coming') return;
    if (disc) disc.pauseAll();
    const host = $('#player'); host.classList.remove('hide');
    if (player) player.destroy();
    const items = []; for (let i = 1; i <= epsCount(s); i++) items.push({ type: 'ep', sid, n: i });
    if (others(s).length) items.push({ type: 'end', sid });
    player = new Feed(host, items, { back: true });
    const i = Math.max(0, Math.min(items.length - 1, (ep || 1) - 1));
    player.startAt = t ? { i, t } : null;
    requestAnimationFrame(() => player.go(i, false));
  }
  function closePlayer() { if (player) { player.destroy(); player = null; } $('#player').classList.add('hide'); if (openSid && !$('#series').classList.contains('hide')) openSeries(openSid); if (cur.tab === 'home') renderHome(); if (cur.tab === 'mylist') renderMyList(); }

  /* ---------------- discover ---------------- */
  let disc = null;
  function renderDiscover() {
    if (disc) { const i = disc.idx; disc.idx = -1; disc.activate(Math.max(0, i)); return; }
    const items = live().map(s => ({ type: 'ep', sid: s.id, n: 1 }));
    disc = new Feed($('#discover'), items, { discover: true });
    requestAnimationFrame(() => disc.go(0, false));
  }

  /* ---------------- my list ---------------- */
  function renderMyList() {
    const h = $('#mylist');
    const hist = S.hist.map(byId).filter(Boolean), saved = S.saved.map(byId).filter(Boolean);
    h.innerHTML = topbar() + (!hist.length && !saved.length ? `<div class="empty">${I.film}<div>${T('emptyList')}</div><button class="btn gold" style="margin-top:16px" id="goHome">${T('browse')}</button></div>` :
      (hist.length ? `<div class="sec"><h2>${T('history')}</h2></div><div class="row">${hist.map(s => cardWrap(s, 'wide', S.prog[s.id] ? T('ep') + ' ' + S.prog[s.id].ep + ' / ' + epsCount(s) : genre(s))).join('')}</div>` : '') +
      (saved.length ? `<div class="sec"><h2>${T('saved')}</h2></div><div class="grid">${saved.map(s => cardWrap(s, '', genre(s))).join('')}</div>` : ''));
    bindCards(h); bindStore(h);
    const g = $('#goHome'); if (g) g.onclick = () => tab('home');
  }

  /* ---------------- rewards ---------------- */
  function streakDay() { // 1..7 for today's claim
    const y = new Date(); y.setDate(y.getDate() - 1);
    const ys = y.getFullYear() + '-' + (y.getMonth() + 1) + '-' + y.getDate();
    if (S.check.last === today()) return ((S.check.streak - 1) % 7) + 1;
    return S.check.last === ys ? (S.check.streak % 7) + 1 : 1;
  }
  function claimDaily() {
    if (S.check.last === today()) return 0;
    const d = streakDay(), n = E().daily[d - 1] || 10;
    S.check.streak = d === 1 ? 1 : S.check.streak + 1; S.check.last = today(); S.coins += n; save(); renderWallets();
    return n;
  }
  function renderRewards() {
    const h = $('#rewards'), d = streakDay(), done = S.check.last === today(), daily = E().daily;
    const cleft = Math.max(0, E().coinAdsPerDay - adCount('coinAds'));
    const vipP = (CAT && CAT.products && CAT.products.vip) || [];
    h.innerHTML = topbar() + `
      <div class="wallet"><span class="coin lg"></span><div style="flex:1"><small>${T('wallet')}</small><div class="n">${S.coins}</div></div><button class="btn gold mini" data-store>${T('buyCoins')}</button></div>
      <div class="box"><h3>${I.gift.replace('<svg', '<svg width="20" height="20"')} ${T('daily')}</h3>
        <div class="days">${daily.slice(0, 7).map((n, i) => { const k = i + 1; const isDone = done ? k <= d : k < d; return `<div class="day ${isDone ? 'done' : ''} ${k === d ? 'today' : ''} ${k === 7 ? 'big' : ''}">${T('dayN', { n: k })}<b>${n}</b></div>`; }).join('')}</div>
        <button class="btn ${done ? 'line' : 'gold'} w" id="claim" ${done ? 'disabled' : ''}>${done ? T('claimed') : T('claim', { n: daily[d - 1] })}</button></div>
      <div class="box"><h3>${coinI} ${T('earn')}</h3>
        <div class="li"><div style="color:var(--gold)">${I.ad.replace('<svg', '<svg width="26" height="26"')}</div><div class="tx">${T('adCoins', { n: E().coinAdReward })}<small>${T('adsLeft', { n: cleft })}</small></div><button class="btn gold mini" id="adCoins" ${cleft ? '' : 'disabled style="opacity:.5"'}>+${E().coinAdReward}</button></div></div>
      <div class="vipbox" style="margin:0 16px 14px"><h3>${I.crown.replace('<svg', '<svg width="18" height="18" style="vertical-align:-3px"')} ${ST.vip ? T('vipOn') : T('vipT')}</h3>
        <ul><li>${T('vip1')}</li><li>${T('vip2')}</li><li>${T('vip3')}</li></ul>
        ${ST.vip ? `<button class="btn line w" id="manage">${T('manage')}</button>` : `<div class="plans">${vipP.map(p => planBtn(p)).join('')}</div>`}</div>
      <div class="box"><h3>${T('settings')}</h3>
        <div class="li"><div class="tx">${T('autoS')}<small>${T('autoSub')}</small></div><button class="sw ${S.auto ? 'on' : ''}" id="swAuto"></button></div>
        <div class="li"><div class="tx">${T('notif')}<small>${T('notifSub')}</small></div><button class="sw ${S.notif ? 'on' : ''}" id="swNotif"></button></div>
        <div class="li"><div class="tx">${T('restore')}</div><button class="btn line mini" id="restore">${T('restore')}</button></div>
        ${ST.privacyOptions ? `<div class="li"><div class="tx">${T('adPriv')}</div><button class="btn line mini" id="adPriv">›</button></div>` : ''}
        <div class="li"><div class="tx" style="font-size:13px;color:var(--tx3)"><a href="#" id="priv" style="color:var(--tx2)">${T('privacy')}</a> · ${T('version')} ${esc(ST.version || '1.0.0')}</div></div>
      </div><div style="height:20px"></div>`;
    bindStore(h); bindPlans(h);
    $('#claim').onclick = () => { const n = claimDaily(); if (n) { toast(T('got', { n })); renderRewards(); } };
    $('#adCoins').onclick = () => {
      if (adCount('coinAds') >= E().coinAdsPerDay) return;
      pendingReward.coins = (ok) => { if (!ok) { toast(T('noAd')); return; } adCount('coinAds'); S.coinAds.n++; S.coins += E().coinAdReward; save(); renderRewards(); toast(T('got', { n: E().coinAdReward })); };
      nat('rewarded', 'coins');
    };
    const m = $('#manage'); if (m) m.onclick = () => nat('manage');
    $('#swAuto').onclick = () => { S.auto = !S.auto; save(); renderRewards(); };
    $('#swNotif').onclick = () => { S.notif = !S.notif; save(); nat('notify', S.notif ? 'true' : 'false'); renderRewards(); };
    $('#restore').onclick = () => nat('restore');
    const ap = $('#adPriv'); if (ap) ap.onclick = () => nat('privacyOptions');
    $('#priv').onclick = (e) => { e.preventDefault(); nat('open', PRIVACY); };
  }
  function planBtn(p) {
    const price = ST.prices[p.id] || p.price;
    return `<button class="plan ${p.best ? 'best' : ''}" data-buy="${esc(p.id)}">${p.best ? `<small style="color:var(--vip);font-weight:800">${T('best')}</small>` : `<small>&nbsp;</small>`}<b>${esc(price)}</b><small>${p.period === 'week' ? T('week') : T('month')}</small></button>`;
  }
  function bindPlans(root) { $$('[data-buy]', root).forEach(b => b.onclick = () => nat('buy', b.dataset.buy)); }

  /* ---------------- sheets ---------------- */
  let sheetOpen = null;
  function openSheet(name, html, bind) {
    closeSheet(true);
    const sc = el('<div class="scrim"></div>'), sh = el(`<div class="sheet"><div class="grab"></div>${html}</div>`);
    document.body.append(sc, sh); sheetOpen = name;
    requestAnimationFrame(() => { sc.classList.add('on'); sh.classList.add('on'); });
    sc.onclick = () => closeSheet();
    let y0 = null; sh.addEventListener('touchstart', e => { y0 = sh.scrollTop <= 0 ? e.touches[0].clientY : null; }, { passive: true });
    sh.addEventListener('touchend', e => { if (y0 != null && e.changedTouches[0].clientY - y0 > 80) closeSheet(); y0 = null; });
    if (bind) bind(sh);
  }
  function closeSheet(now) {
    const sc = $('.scrim'), sh = $('.sheet'); sheetOpen = null;
    if (!sh) return;
    if (now) { sc && sc.remove(); sh.remove(); return; }
    sc && sc.classList.remove('on'); sh.classList.remove('on'); setTimeout(() => { sc && sc.remove(); sh.remove(); }, 260);
  }
  function openStore(focus) {
    const P = (CAT && CAT.products) || { coins: [], vip: [] };
    openSheet('store', `<h2>${T('store')}</h2><div class="sub">${T('storeSub')} · ${T('bal', { n: S.coins })}</div>
      <div class="packs">${P.coins.map(p => `<button class="pack" data-buy="${esc(p.id)}">${p.hot ? `<span class="hot">${T('hot')}</span>` : ''}<div class="n">${coinI}${p.coins}</div><div class="b">${p.bonus ? T('bonus', { n: p.bonus }) : ''}</div><div class="p">${esc(ST.prices[p.id] || p.price)}</div></button>`).join('')}</div>
      <div class="vipbox" id="vipBox"><h3>${I.crown.replace('<svg', '<svg width="18" height="18" style="vertical-align:-3px"')} ${ST.vip ? T('vipOn') : T('vipT')}</h3><ul><li>${T('vip1')}</li><li>${T('vip2')}</li><li>${T('vip3')}</li></ul>
      ${ST.vip ? '' : `<div class="plans">${P.vip.map(planBtn).join('')}</div>`}</div>
      <div class="fine">${T('subFine')}<br><a href="#" data-u="privacy">${T('privacy')}</a> · <a href="#" data-u="terms">${T('terms')}</a> · <a href="#" data-u="restore">${T('restore')}</a></div>`, sh => {
      bindPlans(sh);
      $$('[data-u]', sh).forEach(a => a.onclick = (e) => { e.preventDefault(); const u = a.dataset.u; if (u === 'restore') nat('restore'); else nat('open', u === 'privacy' ? PRIVACY : (ST.platform === 'ios' ? 'https://www.apple.com/legal/internet-services/itunes/dev/stdeula/' : PRIVACY.replace('privacy', 'terms'))); });
      if (focus === 'vip') setTimeout(() => $('#vipBox', sh).scrollIntoView({ behavior: 'smooth' }), 300);
    });
    sheetOpen = 'store';
  }

  /* ---------------- popups (welcome + daily) ---------------- */
  function gift(title, sub, n, then) {
    const g = el(`<div class="gift"><div class="in"><span class="coin lg" style="width:64px;height:64px"></span><h2>${esc(title)}</h2><p>${esc(sub)}</p><button class="btn gold w">${T('take')} +${n}</button></div></div>`);
    document.body.appendChild(g); $('button', g).onclick = () => { g.remove(); then && then(); };
  }
  function maybeWelcome() {
    if (S.welcomed) return false;
    S.welcomed = true; const n = E().welcomeCoins; save();
    gift(T('welcome'), T('welcomeSub', { n }), n, () => { S.coins += n; save(); renderWallets(); toast(T('got', { n })); setTimeout(maybeDaily, 600); });
    return true;
  }
  function maybeDaily() {
    if (S.check.last === today() || $('.gift') || !$('#player').classList.contains('hide')) return;
    const d = streakDay(), n = E().daily[d - 1] || 10;
    gift(T('dailyGift'), T('dailySub', { d }), n, () => { claimDaily(); toast(T('got', { n })); if (cur.tab === 'rewards') renderRewards(); });
  }

  /* ---------------- deep links ----------------
   * halaqat://series/anbar?ep=4 · https://…/halaqat/s.html?s=anbar&e=4 · Play install referrer "s=anbar&e=4"
   * No episode given → open the first locked episode (people from a Facebook ad have seen the free ones there). */
  let linkWaiting = null;
  function openLink(u) {
    if (!CAT) { linkWaiting = u; return; }
    if (/^halaqat:\/\/rewards/.test(u)) { closePlayer(); closeSeries(); closeSheet(); tab('rewards'); return; }
    const m1 = u.match(/series\/([\w-]+)/), m2 = u.match(/[?&#]s=([\w-]+)/);
    const sid = (m1 && m1[1]) || (m2 && m2[1]);
    const e = u.match(/[?&](?:ep|e)=(\d+)/);
    const s = byId(sid); if (!s) return;
    $$('.gift').forEach(g => g.remove());
    touchHist(s.id); if (!S.saved.includes(s.id)) { S.saved.unshift(s.id); save(); syncFollow(); }
    const p = S.prog[s.id];
    const ep = e ? +e[1] : (p && p.ep > freeN(s) ? p.ep : freeN(s) + 1);
    openPlayer(s.id, Math.min(ep, epsCount(s)));
  }

  /* ---------------- boot ---------------- */
  function render() { renderTabs(); if (cur.tab === 'home') renderHome(); if (cur.tab === 'rewards') renderRewards(); if (cur.tab === 'mylist') renderMyList(); }
  async function boot() {
    if (!NATIVE) document.body.appendChild(el(`<div class="preview-tag">${T('preview')}</div>`));
    renderTabs(); renderHome();
    await loadCatalog();
    render(); checkNewEpisodes();
    nat('ready');
    nat('notify', S.notif ? 'true' : 'false');
    const hashLink = (location.hash || '').replace(/^#/, '');
    if (hashLink && /s=/.test(hashLink)) openLink('?' + hashLink);
    if (linkWaiting) { const u = linkWaiting; linkWaiting = null; openLink(u); }
    setTimeout(() => { if ($('#player').classList.contains('hide')) { if (!maybeWelcome()) maybeDaily(); } else if (!S.welcomed) { S.welcomed = true; S.coins += E().welcomeCoins; save(); renderWallets(); } }, 900);
  }
  document.addEventListener('visibilitychange', () => { if (document.hidden) { if (player) player.pauseAll(); if (disc) disc.pauseAll(); } });
  boot();
})();
