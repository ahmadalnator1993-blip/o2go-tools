/* Whisker Bean Café — game rules and economy (no DOM here, so it can be tested in Node). */
(function (root) {
  'use strict';
  const DAY = 86400000;

  const MENU = [
    { id: 'coffee',  icon: '☕️', base: 1,      cost: 10 },
    { id: 'cookie',  icon: '🍪', base: 8,      cost: 150 },
    { id: 'latte',   icon: '🥛', base: 60,     cost: 3000 },
    { id: 'cake',    icon: '🍰', base: 450,    cost: 75000 },
    { id: 'matcha',  icon: '🍵', base: 3500,   cost: 2e6 },
    { id: 'waffle',  icon: '🧇', base: 28000,  cost: 6e7 },
    { id: 'parfait', icon: '🍨', base: 220000, cost: 2e9 },
    { id: 'tea',     icon: '🫖', base: 1.8e6,  cost: 8e10 },
    { id: 'tart',    icon: '🥧', base: 1.5e7,  cost: 6e12 },
    { id: 'pastry',  icon: '🥐', base: 1.3e8,  cost: 5e14 },
  ];
  const MILESTONES = [10, 25, 50, 100, 150, 200, 300];
  const GROWTH = 1.15;

  const UPGRADES = [
    { id: 'seats',   icon: '🪑', cost: 200,  growth: 2.6, max: 20, desc: (l) => `+${l * 10}% income` },
    { id: 'paws',    icon: '🐾', cost: 60,   growth: 2.6, max: 20, desc: (l) => `Tap ×${(1 + l * 0.25).toFixed(2)}` },
    { id: 'pillows', icon: '🛏️', cost: 800,  growth: 3.0, max: 10, desc: (l) => `Earn up to ${2 + l}h away` },
    { id: 'bell',    icon: '🔔', cost: 2500, growth: 2.7, max: 10, desc: (l) => `${l * 2}% chance of big tips` },
  ];

  const RARITY = { common: 0.10, rare: 0.25, epic: 0.50, legendary: 1.00 };
  // Original cast. fur/pattern/eyes/acc feed Art.cat().
  const CATS = [
    { id: 'mochi',   name: 'Mochi',   r: 'common',    fur: 'cream',  pattern: 'solid',  eyes: 'green',  acc: 'apron' },
    { id: 'biscuit', name: 'Biscuit', r: 'common',    fur: 'ginger', pattern: 'tabby',  eyes: 'amber',  acc: '' },
    { id: 'pepper',  name: 'Pepper',  r: 'common',    fur: 'gray',   pattern: 'tabby',  eyes: 'green',  acc: 'bow' },
    { id: 'olive',   name: 'Olive',   r: 'common',    fur: 'black',  pattern: 'solid',  eyes: 'gold',   acc: 'bell' },
    { id: 'noodle',  name: 'Noodle',  r: 'common',    fur: 'white',  pattern: 'solid',  eyes: 'blue',   acc: '' },
    { id: 'waffles', name: 'Waffles', r: 'common',    fur: 'brown',  pattern: 'tabby',  eyes: 'amber',  acc: 'scarf' },
    { id: 'sesame',  name: 'Sesame',  r: 'common',    fur: 'choco',  pattern: 'solid',  eyes: 'gold',   acc: '' },
    { id: 'pumpkin', name: 'Pumpkin', r: 'rare',      fur: 'ginger', pattern: 'solid',  eyes: 'green',  acc: 'flower' },
    { id: 'ziggy',   name: 'Ziggy',   r: 'rare',      fur: 'black',  pattern: 'tuxedo', eyes: 'green',  acc: 'beret' },
    { id: 'clover',  name: 'Clover',  r: 'rare',      fur: 'white',  pattern: 'calico', eyes: 'copper', acc: 'flower' },
    { id: 'marble',  name: 'Marble',  r: 'rare',      fur: 'blue',   pattern: 'solid',  eyes: 'copper', acc: 'scarf' },
    { id: 'toffee',  name: 'Toffee',  r: 'rare',      fur: 'gold',   pattern: 'spots',  eyes: 'green',  acc: 'bell' },
    { id: 'juniper', name: 'Juniper', r: 'epic',      fur: 'lilac',  pattern: 'solid',  eyes: 'amber',  acc: 'bow' },
    { id: 'nimbus',  name: 'Nimbus',  r: 'epic',      fur: 'white',  pattern: 'tuxedo', eyes: 'blue',   acc: 'glasses' },
    { id: 'professor', name: 'Professor', r: 'epic',  fur: 'gray',   pattern: 'solid',  eyes: 'gold',   acc: 'glasses' },
    { id: 'duchess', name: 'Duchess', r: 'legendary', fur: 'cream',  pattern: 'point',  eyes: 'blue',   acc: 'crown' },
    { id: 'comet',   name: 'Comet',   r: 'legendary', fur: 'gold',   pattern: 'spots',  eyes: 'violet', acc: 'star' },
    { id: 'saffron', name: 'Saffron', r: 'legendary', fur: 'ginger', pattern: 'tabby',  eyes: 'gold',   acc: 'crown', shop: true },
  ];
  const catById = Object.fromEntries(CATS.map((c) => [c.id, c]));

  function newState(now) {
    return {
      v: 1, coins: 0, fish: 5, earnedTotal: 0,
      menu: { coffee: 1 }, up: {}, cats: ['mochi'], newCats: [],
      lastSeen: now, created: now,
      daily: { lastClaimDay: -1, streak: 0 },
      pets: {}, rushUntil: 0, taps: 0,
      settings: { sound: true }, tutorial: 0, buys: 0,
    };
  }

  /** Local calendar day number (changes at the player's own midnight). */
  function dayIndex(now, tzOffsetMin) {
    const off = (tzOffsetMin == null ? new Date(now).getTimezoneOffset() : tzOffsetMin) * 60000;
    return Math.floor((now - off) / DAY);
  }
  function msToNextDay(now, tzOffsetMin) {
    const off = (tzOffsetMin == null ? new Date(now).getTimezoneOffset() : tzOffsetMin) * 60000;
    return DAY - ((now - off) % DAY + DAY) % DAY;
  }

  function lvl(s, id) { return s.menu[id] || 0; }
  function itemMult(level) { let m = 1; for (const t of MILESTONES) if (level >= t) m *= 2; return m; }
  function itemIncome(item, level) { return item.base * level * itemMult(level); }
  function itemCost(item, level, qty) {
    // cost of buying `qty` levels starting at `level` (geometric sum)
    const q = qty || 1;
    return item.cost * Math.pow(GROWTH, level) * (Math.pow(GROWTH, q) - 1) / (GROWTH - 1);
  }
  function maxAffordable(item, level, coins) {
    const a = item.cost * Math.pow(GROWTH, level);
    if (coins < a) return 0;
    return Math.floor(Math.log(coins * (GROWTH - 1) / a + 1) / Math.log(GROWTH));
  }
  function upLevel(s, id) { return s.up[id] || 0; }
  function upCost(u, level) { return Math.ceil(u.cost * Math.pow(u.growth, level)); }

  function catMultiplier(s) { return 1 + s.cats.reduce((a, id) => a + (catById[id] ? RARITY[catById[id].r] : 0), 0); }
  function rushActive(s, now) { return s.rushUntil > now; }

  /** coins per second */
  function income(s, now) {
    let base = 0;
    for (const it of MENU) { const l = lvl(s, it.id); if (l) base += itemIncome(it, l); }
    const seats = 1 + 0.10 * upLevel(s, 'seats');
    const rush = rushActive(s, now || 0) ? 2 : 1;
    return base * seats * catMultiplier(s) * rush;
  }
  function tapValue(s, now) {
    return Math.max(1, income(s, now) * 0.03) * (1 + 0.25 * upLevel(s, 'paws'));
  }
  function offlineCapMs(s) {
    const legendary = s.cats.filter((id) => catById[id] && catById[id].r === 'legendary').length;
    return (2 + upLevel(s, 'pillows') + legendary) * 3600000;
  }
  function tipChance(s) { return 0.02 * upLevel(s, 'bell'); }

  function add(s, c) { s.coins += c; s.earnedTotal += c; }

  /** Advance the economy by dt ms (while app is open). */
  function tick(s, now, dt) { const c = income(s, now) * dt / 1000; add(s, c); return c; }

  /** Earnings while away; rush time is not counted offline. Returns {ms, coins, capped}. */
  function offline(s, now) {
    const away = Math.max(0, now - (s.lastSeen || now));
    const cap = offlineCapMs(s);
    const ms = Math.min(away, cap);
    const saveRush = s.rushUntil; s.rushUntil = 0;
    const coins = income(s, now) * ms / 1000;
    s.rushUntil = saveRush;
    return { away, ms, coins, capped: away > cap };
  }

  function buyItem(s, id, qty) {
    const it = MENU.find((m) => m.id === id); if (!it) return false;
    const l = lvl(s, id);
    const idx = MENU.indexOf(it);
    if (idx > 0 && !lvl(s, MENU[idx - 1].id)) return false; // locked
    const q = qty === 'max' ? Math.max(1, maxAffordable(it, l, s.coins)) : (qty || 1);
    const c = itemCost(it, l, q);
    if (s.coins < c) return false;
    s.coins -= c; s.menu[id] = l + q; s.buys++;
    return q;
  }
  function itemUnlocked(s, idx) { return idx === 0 || lvl(s, MENU[idx - 1].id) > 0; }

  function buyUpgrade(s, id) {
    const u = UPGRADES.find((x) => x.id === id); if (!u) return false;
    const l = upLevel(s, id); if (l >= u.max) return false;
    const c = upCost(u, l); if (s.coins < c) return false;
    s.coins -= c; s.up[id] = l + 1; s.buys++;
    return true;
  }

  /* ---------- daily visitor ---------- */
  function rng(seed) { return function () { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; }; }

  /** Which cat knocks today (deterministic per day). null when all are adopted. */
  function visitorFor(s, day) {
    const pool = CATS.filter((c) => !c.shop && !s.cats.includes(c.id));
    if (!pool.length) return null;
    const streakNext = nextStreak(s, day);
    const r = rng(day * 7919 + 17)();
    let want;
    if (streakNext % 7 === 0) want = r < 0.25 ? 'legendary' : 'epic';     // weekly treat
    else if (streakNext % 3 === 0) want = r < 0.7 ? 'rare' : 'epic';
    else want = r < 0.8 ? 'common' : 'rare';
    let candidates = pool.filter((c) => c.r === want);
    if (!candidates.length) candidates = pool;
    return candidates[Math.floor(rng(day * 104729 + 3)() * candidates.length)];
  }
  function nextStreak(s, day) {
    if (s.daily.lastClaimDay === day) return s.daily.streak;
    return s.daily.lastClaimDay === day - 1 ? s.daily.streak + 1 : 1;
  }
  function dailyAvailable(s, day) { return s.daily.lastClaimDay !== day; }
  function dailyReward(streak) { return { fish: streak % 7 === 0 ? 15 : 3 }; }

  /** Claim today's visitor. Returns {cat, fish, streak, coins} or null. */
  function claimDaily(s, now) {
    const day = dayIndex(now);
    if (!dailyAvailable(s, day)) return null;
    const cat = visitorFor(s, day);
    const streak = nextStreak(s, day);
    s.daily = { lastClaimDay: day, streak };
    const rw = dailyReward(streak);
    s.fish += rw.fish;
    let coins = 0;
    if (cat) { s.cats.push(cat.id); s.newCats.push(cat.id); }
    else { coins = Math.max(100, income(s, now) * 1800); add(s, coins); }
    return { cat, fish: rw.fish, streak, coins };
  }

  /* ---------- petting & boosts ---------- */
  const PET_COOLDOWN = 30 * 60000;
  function petReadyIn(s, id, now) { return Math.max(0, (s.pets[id] || 0) + PET_COOLDOWN - now); }
  function pet(s, id, now) {
    if (!s.cats.includes(id) || petReadyIn(s, id, now) > 0) return 0;
    s.pets[id] = now;
    const c = Math.max(5, income(s, now) * 20);
    add(s, c); return c;
  }
  const RUSH_MS = 5 * 60000, RUSH_FISH = 10;
  function startRush(s, now) { s.rushUntil = Math.max(now, s.rushUntil) + RUSH_MS; }
  function rushWithFish(s, now) { if (s.fish < RUSH_FISH) return false; s.fish -= RUSH_FISH; startRush(s, now); return true; }

  /* ---------- numbers ---------- */
  const SUF = ['', 'K', 'M', 'B', 'T', 'Qa', 'Qi', 'Sx', 'Sp', 'Oc', 'No', 'Dc'];
  function fmt(n) {
    if (!isFinite(n)) return '∞';
    if (n < 1000) return n < 10 && n % 1 ? n.toFixed(1) : Math.floor(n).toString();
    let i = 0; while (n >= 1000 && i < SUF.length - 1) { n /= 1000; i++; }
    return (n < 10 ? n.toFixed(2) : n < 100 ? n.toFixed(1) : Math.floor(n).toString()) + SUF[i];
  }
  function fmtTime(ms) {
    const m = Math.ceil(ms / 60000), h = Math.floor(m / 60);
    return h ? `${h}h ${m % 60}m` : `${m}m`;
  }

  function load(json, now) {
    let s;
    try { s = JSON.parse(json); } catch (e) { s = null; }
    const fresh = newState(now);
    if (!s || typeof s !== 'object') return fresh;
    const out = Object.assign(fresh, s);
    out.daily = Object.assign(fresh.daily, s.daily || {});
    out.settings = Object.assign(fresh.settings, s.settings || {});
    out.cats = (s.cats || fresh.cats).filter((id) => catById[id]);
    if (!out.cats.length) out.cats = ['mochi'];
    return out;
  }

  root.Game = {
    MENU, UPGRADES, CATS, RARITY, catById, MILESTONES, RUSH_MS, RUSH_FISH, PET_COOLDOWN,
    newState, load, dayIndex, msToNextDay, income, tapValue, tick, offline, offlineCapMs, tipChance,
    itemIncome, itemCost, itemMult, maxAffordable, buyItem, itemUnlocked, buyUpgrade, upLevel, upCost, lvl,
    catMultiplier, visitorFor, nextStreak, dailyAvailable, dailyReward, claimDaily,
    pet, petReadyIn, startRush, rushWithFish, rushActive, add, fmt, fmtTime,
  };
})(typeof window !== 'undefined' ? window : globalThis);
