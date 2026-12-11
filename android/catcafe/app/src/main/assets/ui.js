/* Whisker Bean Café — screen, input, ads bridge and save/load. */
(function () {
  'use strict';
  const G = window.Game, A = window.Art, T = window.T;
  const $ = (id) => document.getElementById(id);
  const KEY = 'wbc_save_v1';
  const params = new URLSearchParams(location.search);
  const DEMO = params.has('demo');
  const Native = window.Android || null;

  /* ---------------- state ---------------- */
  let now = Date.now();
  let S = DEMO ? demoState(now) : G.load(localStorage.getItem(KEY), now);
  let tab = params.get('tab') || 'menu';
  let qty = 1;
  let sessionStart = now, buysSinceAd = 0, lastInterstitial = 0;

  function save() {
    if (DEMO) return;
    S.lastSeen = Date.now();
    try { localStorage.setItem(KEY, JSON.stringify(S)); } catch (e) { }
  }

  function demoState(t) {
    const s = G.newState(t);
    s.coins = 4.83e7; s.fish = 27;
    s.menu = { coffee: 87, cookie: 64, latte: 52, cake: 31, matcha: 12, waffle: 1 };
    s.up = { seats: 7, paws: 6, pillows: 3, bell: 2 };
    s.cats = ['mochi', 'biscuit', 'pepper', 'ziggy', 'clover', 'olive', 'juniper', 'noodle'];
    s.newCats = ['juniper'];
    s.daily = { lastClaimDay: G.dayIndex(t) - 1, streak: 4 };
    s.tutorial = 9; s.lastSeen = t - 3 * 3600000 - 12 * 60000;
    return s;
  }

  /* ---------------- native bridge (AdMob lives in the Android shell) ---------------- */
  const rewardCbs = {};
  function rewarded(tag, cb) {
    if (Native && Native.showRewarded) {
      rewardCbs[tag] = cb;
      try { Native.showRewarded(tag); } catch (e) { delete rewardCbs[tag]; toast('Ads are not available right now.'); }
    } else {
      toast('▶ (Ad preview) Thanks for watching!'); setTimeout(() => cb(true), 700);
    }
  }
  window.onRewardResult = function (tag, ok, reason) {
    const cb = rewardCbs[tag]; delete rewardCbs[tag];
    if (!cb) return;
    if (ok) cb(true);
    else toast(reason === 'not_ready' ? 'No video ready yet. Try again in a few seconds.' : 'Watch the whole video to get the reward.');
  };
  function maybeInterstitial(reason) {
    const t = Date.now();
    // never in the first 3 minutes, at most once every 4 minutes, only at natural breaks
    if (t - sessionStart < 180000 || t - lastInterstitial < 240000) return;
    if (reason === 'buys' && buysSinceAd < 6) return;
    lastInterstitial = t; buysSinceAd = 0;
    if (Native && Native.showInterstitial) try { Native.showInterstitial(); } catch (e) { }
  }
  function haptic(ms) { if (Native && Native.vibrate) try { Native.vibrate(ms); } catch (e) { } }
  window.onAppPause = function () { save(); };
  window.onAppResume = function () { checkReturn(); };
  document.addEventListener('visibilitychange', () => { if (document.hidden) save(); else checkReturn(); });

  /* ---------------- sound (tiny synth, no audio files) ---------------- */
  let ac = null;
  function tone(freq, dur, type, vol, slide) {
    if (!S.settings.sound) return;
    try {
      ac = ac || new (window.AudioContext || window.webkitAudioContext)();
      const o = ac.createOscillator(), g = ac.createGain(), t = ac.currentTime;
      o.type = type || 'sine'; o.frequency.setValueAtTime(freq, t);
      if (slide) o.frequency.exponentialRampToValueAtTime(slide, t + dur);
      g.gain.setValueAtTime(vol || 0.06, t); g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
      o.connect(g).connect(ac.destination); o.start(t); o.stop(t + dur);
    } catch (e) { }
  }
  const sfx = {
    tap: () => tone(620, 0.08, 'sine', 0.05, 900),
    buy: () => { tone(660, 0.09, 'triangle', 0.06); setTimeout(() => tone(990, 0.12, 'triangle', 0.06), 70); },
    cat: () => [523, 659, 784, 1046].forEach((f, i) => setTimeout(() => tone(f, 0.16, 'triangle', 0.06), i * 90)),
    coin: () => tone(1200, 0.1, 'square', 0.025, 1600),
  };

  /* ---------------- helpers ---------------- */
  const fmt = G.fmt;
  let toastT = 0;
  function toast(msg) {
    const el = $('toast'); el.textContent = msg; el.classList.add('show');
    clearTimeout(toastT); toastT = setTimeout(() => el.classList.remove('show'), 2400);
  }
  function popAt(x, y, text, cls) {
    const d = document.createElement('div'); d.className = 'pop ' + (cls || ''); d.textContent = text;
    d.style.left = x + 'px'; d.style.top = y + 'px';
    $('fx').appendChild(d); setTimeout(() => d.remove(), 1000);
  }
  function catSvg(id) { const c = G.catById[id]; return A.cat(c, 100); }

  /* ---------------- scene ---------------- */
  const SPOTS = [ // left%, bottom%, scale, z
    { l: 42, b: 51, s: .8, z: 2 },    // window sill
    { l: 57, b: 31, s: .85, z: 4 },   // counter, left of the machine
    { l: 22, b: 6, s: 1, z: 6 },      // floor
    { l: 40, b: 3, s: 1.05, z: 7 },   // floor front
    { l: 80, b: 52.5, s: .7, z: 2 },  // shelf under the board
    { l: 86, b: 31, s: .7, z: 4 },    // counter end
  ];
  function renderCats() {
    const order = { legendary: 0, epic: 1, rare: 2, common: 3 };
    const shown = S.cats.slice().sort((a, b) => order[G.catById[a].r] - order[G.catById[b].r]).slice(0, SPOTS.length);
    $('cats').innerHTML = shown.map((id, i) => {
      const p = SPOTS[i];
      return `<div class="spot" data-cat="${id}" style="left:${p.l}%;bottom:${p.b}%;z-index:${p.z};width:${19 * p.s}%">${catSvg(id)}</div>`;
    }).join('');
  }
  function renderWindow() {
    const h = new Date().getHours();
    $('win').className = 'window' + (h >= 20 || h < 6 ? ' night' : h >= 17 ? ' dusk' : '');
  }
  function renderSpecial() {
    let top = G.MENU[0];
    for (const it of G.MENU) if (G.lvl(S, it.id)) top = it;
    $('special').textContent = top.icon;
  }

  $('scene').addEventListener('pointerdown', (e) => {
    if (e.target.closest('.spot')) return petFromScene(e);
    if (e.target.closest('#door') && G.dailyAvailable(S, G.dayIndex(Date.now()))) return openVisitor();
    const r = $('scene').getBoundingClientRect();
    const v = G.tapValue(S, Date.now());
    G.add(S, v); S.taps++;
    popAt(e.clientX - r.left, e.clientY - r.top - 10, '+' + fmt(v));
    sfx.tap(); haptic(8);
    if (S.tutorial === 0 && S.taps >= 8) { S.tutorial = 1; hint(); }
  });
  function petFromScene(e) {
    const id = e.target.closest('.spot').dataset.cat; petCat(id, e.clientX, e.clientY);
  }
  function petCat(id, cx, cy) {
    const t = Date.now(), c = G.pet(S, id, t);
    const r = $('scene').getBoundingClientRect();
    const x = cx != null ? cx - r.left : r.width / 2, y = cy != null ? cy - r.top - 30 : r.height / 2;
    if (c) { popAt(x, y, '💖', 'heart'); setTimeout(() => popAt(x, y, '+' + fmt(c), 'tip'), 150); tone(880, .25, 'sine', .05, 1320); haptic(20); }
    else toast(`${G.catById[id].name} is napping. Pet again in ${G.fmtTime(G.petReadyIn(S, id, t))}.`);
    if (tab === 'cats') renderPanel();
  }

  let nextGuest = 0, guestSeed = 1;
  function spawnGuest(t) {
    const ips = G.income(S, t);
    const gap = Math.max(1100, 4200 - Math.log10(ips + 1) * 380) / (G.rushActive(S, t) ? 1.8 : 1);
    if (t < nextGuest || document.hidden) return;
    nextGuest = t + gap * (0.7 + Math.random() * 0.6);
    const el = document.createElement('div'); el.className = 'guest';
    el.innerHTML = A.guest(guestSeed++ * 13 + 7);
    $('guests').appendChild(el);
    const W = $('scene').clientWidth, stop = W * (0.5 + Math.random() * 0.12);
    const dur = 4600;
    el.animate([
      { transform: `translateX(${-W * .1}px)` },
      { transform: `translateX(${stop}px)`, offset: .42 },
      { transform: `translateX(${stop}px) scaleX(-1)`, offset: .58 },
      { transform: `translateX(${-W * .1}px) scaleX(-1)` },
    ], { duration: dur, easing: 'linear' }).onfinish = () => el.remove();
    setTimeout(() => {
      const r = $('scene').getBoundingClientRect();
      const tip = Math.random() < G.tipChance(S);
      if (tip) { const c = G.income(S, Date.now()) * 10; G.add(S, c); popAt(stop + 18, r.height * .55, 'Big tip! +' + fmt(c), 'tip'); sfx.coin(); }
      else popAt(stop + 18, r.height * .6, '🪙');
    }, dur * .48);
  }

  /* ---------------- panels ---------------- */
  let rowRefs = [];
  function renderPanel() {
    document.querySelectorAll('#tabs button').forEach((b) => b.classList.toggle('on', b.dataset.tab === tab));
    const P = $('panel'); rowRefs = [];
    if (tab === 'menu') P.innerHTML = menuHtml();
    else if (tab === 'upgrades') P.innerHTML = upgradesHtml();
    else if (tab === 'cats') { P.innerHTML = catsHtml(); S.newCats = []; $('catsDot').classList.add('hidden'); }
    else P.innerHTML = shopHtml();
    P.classList.toggle('shop', tab === 'shop');
    refreshPanel();
  }

  function menuHtml() {
    let h = `<div class="ph"><span>Menu</span><div class="qty">${[1, 10, 'max'].map((q) => `<button data-q="${q}" class="${q === qty ? 'on' : ''}">${q === 'max' ? 'Max' : '×' + q}</button>`).join('')}</div></div>`;
    let lockedShown = false;
    G.MENU.forEach((it, i) => {
      const unlocked = G.itemUnlocked(S, i);
      if (!unlocked) {
        if (lockedShown) return; lockedShown = true;
        h += `<div class="row locked"><div class="ic">${it.icon}</div><div class="mid"><div class="nm">${T.item[it.id]}</div><div class="sub">Unlocks after ${T.item[G.MENU[i - 1].id]}</div></div><button class="buy" disabled>🔒</button></div>`;
        return;
      }
      h += `<div class="row" data-item="${it.id}"><div class="ic">${it.icon}</div><div class="mid"><div class="nm">${T.item[it.id]} <small class="lv"></small></div><div class="sub"></div><div class="bar"><i></i></div></div><button class="buy" data-buy="${it.id}"></button></div>`;
    });
    return h;
  }
  function upgradesHtml() {
    let h = `<div class="ph"><span>Café upgrades</span><small>Seats boost every item</small></div>`;
    G.UPGRADES.forEach((u) => {
      h += `<div class="row" data-up="${u.id}"><div class="ic">${u.icon}</div><div class="mid"><div class="nm">${T.up[u.id]} <small class="lv"></small></div><div class="sub"></div></div><button class="buy" data-upbuy="${u.id}"></button></div>`;
    });
    h += `<p class="note">Every cat you adopt adds charm: more guests, more coins.</p>`;
    return h;
  }
  function catsHtml() {
    const owned = S.cats.length, total = G.CATS.length;
    let h = `<div class="ph"><span>Cats ${owned}/${total}</span><small>Charm ×${G.catMultiplier(S).toFixed(2)}</small></div><div class="grid">`;
    const order = { legendary: 0, epic: 1, rare: 2, common: 3 };
    const sorted = G.CATS.slice().sort((a, b) => (S.cats.includes(b.id) - S.cats.includes(a.id)) || order[a.r] - order[b.r]);
    for (const c of sorted) {
      const has = S.cats.includes(c.id);
      const isNew = S.newCats.includes(c.id);
      h += `<div class="card ${has ? 'b-' + c.r : 'unknown'} ${isNew ? 'new' : ''}" ${has ? `data-pet="${c.id}"` : ''}>${A.cat(c, 100)}
        <div class="nm">${has ? c.name : '???'}</div>
        <div class="rr r-${c.r}">${T.rarity[c.r]} · +${Math.round(G.RARITY[c.r] * 100)}%</div>
        <div class="cd" data-cd="${has ? c.id : ''}">${has ? '' : c.shop ? 'Shop exclusive' : 'Visits someday'}</div></div>`;
    }
    h += `</div><p class="note">Tap a cat to pet it (every 30 min). A new cat visits every day.</p>`;
    return h;
  }
  function shopHtml() {
    return `<div class="ph"><span>Shop</span><small>🐟 ${S.fish} fish treats</small></div>
      <div class="row"><div class="ic">🎬</div><div class="mid"><div class="nm">Free fish treats</div><div class="sub">Watch a short video: +5 🐟</div></div><button class="buy" data-free="fish">Watch</button></div>
      <div class="row"><div class="ic">☕️</div><div class="mid"><div class="nm">Coffee Rush</div><div class="sub">×2 income for 5 minutes</div></div><button class="buy" data-fishrush="1">${G.RUSH_FISH} 🐟</button></div>
      <div class="row"><div class="ic">⏩</div><div class="mid"><div class="nm">Time skip</div><div class="sub">Get 1 hour of income now</div></div><button class="buy" data-skip="1">25 🐟</button></div>
      <div class="ph" style="margin-top:14px"><span>Support the café</span></div>
      <div class="row"><div class="ic">🚫</div><div class="mid"><div class="nm">No ads</div><div class="sub">Removes breaks between play. Reward videos stay optional.</div></div><button class="buy" data-iap="no_ads">Soon</button></div>
      <div class="row"><div class="ic">👑</div><div class="mid"><div class="nm">Saffron, the golden cat</div><div class="sub">Legendary +100% charm, +1h away earnings</div></div><button class="buy" data-iap="saffron">Soon</button></div>
      <div class="row"><div class="ic">🐟</div><div class="mid"><div class="nm">Bucket of fish</div><div class="sub">120 fish treats</div></div><button class="buy" data-iap="fish120">Soon</button></div>
      <p class="note">Purchases open with the Google Play release.</p>`;
  }

  /** cheap updates every frame-ish without rebuilding the list */
  function refreshPanel() {
    const t = Date.now();
    const P = $('panel');
    if (tab === 'menu') {
      const ips = G.income(S, t) || 1, base = G.income(S, t) / Math.max(1e-9, G.MENU.reduce((a, it) => a + (G.lvl(S, it.id) ? G.itemIncome(it, G.lvl(S, it.id)) : 0), 0));
      P.querySelectorAll('.row[data-item]').forEach((row) => {
        const it = G.MENU.find((m) => m.id === row.dataset.item), l = G.lvl(S, it.id);
        const q = qty === 'max' ? Math.max(1, G.maxAffordable(it, l, S.coins)) : qty;
        const cost = G.itemCost(it, l, q);
        const next = G.MILESTONES.find((m) => m > l) || l + 1, prev = [...G.MILESTONES].reverse().find((m) => m <= l) || 0;
        row.querySelector('.lv').textContent = l ? 'Lv ' + l : '';
        row.querySelector('.sub').textContent = l ? `+${fmt(G.itemIncome(it, l) * base)}/s · ×2 at Lv ${next}` : `New! +${fmt(it.base * base)}/s`;
        row.querySelector('.bar i').style.width = Math.min(100, (l - prev) / (next - prev) * 100) + '%';
        const b = row.querySelector('.buy');
        b.innerHTML = `${l ? 'Buy' : 'Unlock'}${q > 1 ? ' ×' + q : ''}<small>🪙 ${fmt(cost)}</small>`;
        b.disabled = S.coins < cost;
      });
    } else if (tab === 'upgrades') {
      P.querySelectorAll('.row[data-up]').forEach((row) => {
        const u = G.UPGRADES.find((x) => x.id === row.dataset.up), l = G.upLevel(S, u.id);
        row.querySelector('.lv').textContent = `${l}/${u.max}`;
        row.querySelector('.sub').textContent = l >= u.max ? u.desc(l) + ' (max)' : `${l ? u.desc(l) + ' → ' : ''}${u.desc(l + 1)}`;
        const b = row.querySelector('.buy');
        if (l >= u.max) { b.innerHTML = 'Max'; b.disabled = true; return; }
        const c = G.upCost(u, l); b.innerHTML = `Upgrade<small>🪙 ${fmt(c)}</small>`; b.disabled = S.coins < c;
      });
    } else if (tab === 'cats') {
      P.querySelectorAll('[data-cd]').forEach((el) => {
        const id = el.dataset.cd; if (!id) return;
        const w = G.petReadyIn(S, id, t); el.textContent = w ? `💤 ${G.fmtTime(w)}` : '💖 Pet me!';
      });
    } else if (tab === 'shop') {
      const fr = P.querySelector('[data-fishrush]'); if (fr) fr.disabled = S.fish < G.RUSH_FISH;
      const sk = P.querySelector('[data-skip]'); if (sk) sk.disabled = S.fish < 25;
    }
  }

  $('panel').addEventListener('click', (e) => {
    const b = e.target.closest('button'); const card = e.target.closest('[data-pet]');
    if (card && !b) return petCat(card.dataset.pet, null, null);
    if (!b) return;
    if (b.dataset.q) { qty = b.dataset.q === 'max' ? 'max' : +b.dataset.q; return renderPanel(); }
    if (b.dataset.buy) {
      const n = G.buyItem(S, b.dataset.buy, qty);
      if (n) { sfx.buy(); haptic(12); buysSinceAd++; afterBuy(); }
      return;
    }
    if (b.dataset.upbuy) { if (G.buyUpgrade(S, b.dataset.upbuy)) { sfx.buy(); haptic(12); buysSinceAd++; afterBuy(); } return; }
    if (b.dataset.free) return rewarded('fish', () => { S.fish += 5; save(); toast('+5 🐟 fish treats!'); renderPanel(); updateTop(); });
    if (b.dataset.fishrush) { if (G.rushWithFish(S, Date.now())) { sfx.cat(); save(); toast('Coffee Rush! Income ×2 for 5 minutes.'); renderPanel(); } return; }
    if (b.dataset.skip) {
      if (S.fish < 25) return; S.fish -= 25; const c = G.income(S, Date.now()) * 3600; G.add(S, c); sfx.coin(); save();
      toast(`Time skip: +${fmt(c)} coins`); return renderPanel();
    }
    if (b.dataset.iap) {
      if (Native && Native.buy) Native.buy(b.dataset.iap);
      else toast('Purchases open with the Google Play release.');
    }
  });
  function afterBuy() {
    if (S.tutorial === 1) { S.tutorial = 2; hint(); setTimeout(openVisitor, 700); }
    renderSpecial(); refreshPanel(); updateTop();
    const unlocked = G.MENU.filter((it, i) => G.itemUnlocked(S, i)).length;
    if (tab === 'menu' && $('panel').querySelectorAll('.row[data-item]').length !== unlocked) renderPanel();
  }

  document.querySelectorAll('#tabs button').forEach((b) => b.addEventListener('click', () => {
    const prev = tab; tab = b.dataset.tab; renderPanel(); tone(500, .05, 'sine', .03);
    if (prev !== tab && (prev === 'upgrades' || prev === 'shop')) maybeInterstitial('buys');
  }));

  /* ---------------- top bar, strip, hints ---------------- */
  function updateTop() {
    const t = Date.now();
    $('coins').textContent = fmt(S.coins);
    $('ips').textContent = '+' + fmt(G.income(S, t)) + '/s';
    $('fish').textContent = S.fish;
    const rush = G.rushActive(S, t);
    $('rushChip').classList.toggle('hidden', !rush);
    $('scene').classList.toggle('rush', rush);
    if (rush) { const s = Math.ceil((S.rushUntil - t) / 1000); $('rushLeft').textContent = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`; }
    const day = G.dayIndex(t), avail = G.dailyAvailable(S, day);
    $('visitBtn').classList.toggle('ready', avail);
    $('visitTxt').textContent = avail ? 'New cat!' : G.fmtTime(G.msToNextDay(t));
    $('door').classList.toggle('knock', avail);
    if (avail !== lastAvail) {
      lastAvail = avail;
      const v = avail && G.visitorFor(S, day);
      $('peek').innerHTML = avail ? (v ? A.cat(v, 60) : '') + '<b>!</b>' : '';
    }
    $('catsDot').classList.toggle('hidden', !S.newCats.length);
  }
  let lastAvail = null;
  function hint() {
    const msgs = [
      'Tap the café to brew coffee and earn coins!',
      'Buy menu items. They earn coins even while you are away.',
      'A cat is knocking! Tap the door to meet your first visitor.',
    ];
    const el = $('hint');
    if (S.tutorial < msgs.length) el.textContent = msgs[S.tutorial];
    else {
      const tips = ['A new cat visits every day 🐾', 'Pet your cats for coins 💖', 'Nap Pillows: earn longer away', 'Day 7 brings a rare cat 🎁', 'Seats boost every item'];
      el.textContent = tips[Math.floor(Date.now() / 20000) % tips.length];
    }
  }

  $('rushBtn').addEventListener('click', () => {
    rewarded('rush', () => { G.startRush(S, Date.now()); sfx.cat(); save(); toast('Coffee Rush! Income ×2 for 5 minutes.'); updateTop(); });
  });
  $('visitBtn').addEventListener('click', () => {
    if (G.dailyAvailable(S, G.dayIndex(Date.now()))) openVisitor();
    else toast(`Next visitor in ${G.fmtTime(G.msToNextDay(Date.now()))}. Streak: ${S.daily.streak} day${S.daily.streak === 1 ? '' : 's'} 🔥`);
  });
  $('fishBtn').addEventListener('click', () => { tab = 'shop'; renderPanel(); });

  /* ---------------- modals ---------------- */
  function modal(html, onBind) {
    $('sheet').innerHTML = html; $('modal').classList.remove('hidden');
    if (onBind) onBind($('sheet'));
  }
  function closeModal() { $('modal').classList.add('hidden'); }
  $('modal').addEventListener('click', (e) => { if (e.target.id === 'modal' && !$('sheet').dataset.lock) closeModal(); });

  function streakDots(streak) {
    let h = '<div class="streak">';
    const pos = ((streak - 1) % 7 + 7) % 7;
    for (let i = 0; i < 7; i++) h += `<i class="${i < pos ? 'done' : ''} ${i === pos ? 'today' : ''} ${i === 6 ? 'gift' : ''}">${i === 6 ? '🎁' : i + 1}</i>`;
    return h + '</div>';
  }
  function openVisitor() {
    const t = Date.now(), day = G.dayIndex(t);
    if (!G.dailyAvailable(S, day)) return;
    const cat = G.visitorFor(S, day), streak = G.nextStreak(S, day), rw = G.dailyReward(streak);
    $('sheet').dataset.lock = '';
    modal(cat ? `
      <div class="hero">${A.cat(cat, 200)}</div>
      <h2>${cat.name} is at the door!</h2>
      <p><span class="r-${cat.r}" style="font-weight:900">${T.rarity[cat.r]}</span> · +${Math.round(G.RARITY[cat.r] * 100)}% charm for your café</p>
      ${streakDots(streak)}
      <p>Day ${streak} streak: +${rw.fish} 🐟${streak % 7 === 0 ? ' and a special guest!' : ''}</p>
      <button class="btn" id="adopt">Adopt ${cat.name}</button>` : `
      <div class="hero" style="font-size:90px">🎁</div><h2>Your regulars left a gift</h2>
      <p>You have adopted every visitor. Here is a thank-you from the café.</p>${streakDots(streak)}
      <button class="btn" id="adopt">Open gift</button>`, (el) => {
      el.querySelector('#adopt').onclick = () => {
        const r = G.claimDaily(S, Date.now()); if (!r) return closeModal();
        sfx.cat(); haptic(30); save(); closeModal(); renderCats(); updateTop();
        toast(r.cat ? `${r.cat.name} joined your café! +${r.fish} 🐟` : `+${fmt(r.coins)} coins, +${r.fish} 🐟`);
        if (S.tutorial === 2) { S.tutorial = 3; hint(); }
        if (tab === 'cats') renderPanel();
        setTimeout(() => maybeInterstitial('daily'), 900);
      };
    });
  }

  function openOffline(res, onDone) {
    $('sheet').dataset.lock = '1';
    const capTxt = res.capped ? `<p>Your Nap Pillows hold ${G.offlineCapMs(S) / 3600000}h of earnings. Upgrade them to earn longer.</p>` : '';
    modal(`
      <div class="hero">${catSvg(S.cats[S.cats.length - 1])}</div>
      <h2>Welcome back!</h2>
      <p>While you were away (${G.fmtTime(res.away)}), your cats kept the café busy.</p>
      <div class="big">🪙 ${fmt(res.coins)}</div>${capTxt}
      <button class="btn ad" id="dbl">▶ Watch video: collect ×2</button>
      <button class="btn ghost" id="col">Collect</button>`, (el) => {
      const done = (m) => { G.add(S, res.coins * m); sfx.coin(); save(); delete $('sheet').dataset.lock; closeModal(); updateTop(); refreshPanel(); if (onDone) onDone(); };
      el.querySelector('#col').onclick = () => done(1);
      el.querySelector('#dbl').onclick = () => rewarded('double', () => done(2));
    });
  }

  function checkReturn() {
    const t = Date.now();
    if (!$('modal').classList.contains('hidden')) return;
    const res = G.offline(S, t);
    S.lastSeen = t;
    if (res.away > 60000 && res.coins >= 1) openOffline(res, () => { if (G.dailyAvailable(S, G.dayIndex(Date.now())) && S.tutorial >= 2) setTimeout(openVisitor, 400); });
    else if (G.dailyAvailable(S, G.dayIndex(t)) && S.tutorial >= 2) openVisitor();
    sessionStart = Math.min(sessionStart, t);
  }

  $('gear').addEventListener('click', () => {
    delete $('sheet').dataset.lock;
    modal(`<h2>Settings</h2>
      <div class="toggle"><span>Sound</span><button class="pill" id="snd">${S.settings.sound ? 'On' : 'Off'}</button></div>
      <div class="toggle"><span>Ad privacy choices</span><button class="pill" id="priv">Open</button></div>
      <p>Whisker Bean Café · test build 0.1</p>
      <button class="btn ghost" id="close">Close</button>`, (el) => {
      el.querySelector('#snd').onclick = (e) => { S.settings.sound = !S.settings.sound; e.target.textContent = S.settings.sound ? 'On' : 'Off'; save(); };
      el.querySelector('#priv').onclick = () => { if (Native && Native.privacyOptions) Native.privacyOptions(); else toast('Shown on your phone when ads are personalised.'); };
      el.querySelector('#close').onclick = closeModal;
    });
  });

  /* ---------------- main loop ---------------- */
  let last = performance.now(), acc = 0, saveAcc = 0;
  function frame(p) {
    const dt = Math.min(1000, p - last); last = p;
    const t = Date.now();
    if ($('modal').classList.contains('hidden') || !$('sheet').dataset.lock) G.tick(S, t, dt);
    acc += dt; saveAcc += dt;
    if (acc > 200) { acc = 0; updateTop(); refreshPanel(); }
    if (saveAcc > 5000) { saveAcc = 0; save(); hint(); renderWindow(); }
    spawnGuest(t);
    requestAnimationFrame(frame);
  }

  /* ---------------- start ---------------- */
  renderCats(); renderWindow(); renderSpecial(); renderPanel(); updateTop(); hint();
  if (DEMO) {
    const shot = params.get('shot');
    if (shot === 'visitor') { S.daily.lastClaimDay = G.dayIndex(now) - 1; openVisitor(); }
    else if (shot === 'offline') openOffline(G.offline(S, now));
    else if (shot === 'rush') { G.startRush(S, now); updateTop(); }
    S.lastSeen = now;
    // place a few guests so still screenshots look alive
    for (let i = 0; i < 2; i++) { nextGuest = 0; spawnGuest(Date.now()); }
  } else {
    checkReturn();
  }
  requestAnimationFrame(frame);
})();
