/* Shared shell for Ahmad's WebView apps (copied into each app's assets by apps/tools/gen_android.py).
   Provides: language/RTL, i18n T(), native bridge with browser fallbacks, banner padding, store state,
   simple screen router with Android back handling, toasts and the common "About & ads" settings block. */
(function () {
  'use strict';
  var q = new URLSearchParams(location.search);
  var A = window.Android;
  var raw = q.get('lang') || (A && A.lang ? A.lang() : (navigator.language || 'en'));
  var lang = /^ar/i.test(raw) ? 'ar' : 'en';
  document.documentElement.lang = lang;
  document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
  window.LANG = lang;

  window.T = function (k, vars) {
    var d = (window.STR && (STR[lang] || STR.en)) || {};
    var s = d[k] != null ? d[k] : ((STR.en || {})[k] != null ? STR.en[k] : k);
    if (vars) s = s.replace(/\{(\w+)\}/g, function (_, n) { return vars[n] != null ? vars[n] : ''; });
    return s;
  };
  window.applyI18n = function (rootEl) {
    (rootEl || document).querySelectorAll('[data-t]').forEach(function (el) { el.textContent = T(el.getAttribute('data-t')); });
    (rootEl || document).querySelectorAll('[data-tp]').forEach(function (el) { el.setAttribute('placeholder', T(el.getAttribute('data-tp'))); });
    (rootEl || document).querySelectorAll('[data-ta]').forEach(function (el) { el.setAttribute('aria-label', T(el.getAttribute('data-ta'))); });
  };

  window.Native = {
    has: !!A,
    banner: function (on) { try { A && A.banner(!!on); } catch (e) {} },
    milestone: function () { try { A && A.milestone(); } catch (e) {} },
    buy: function () { if (A) A.buy(); else toast(T('c_store_unavailable')); },
    restore: function () { if (A) A.restore(); },
    privacyOptions: function () { if (A) A.privacyOptions(); },
    open: function (u) { if (A) A.open(u); else window.open(u, '_blank', 'noopener'); },
    copy: function (t) {
      if (A) { A.copy(t); return; }
      try { navigator.clipboard.writeText(t); } catch (e) {}
    },
    share: function (t) { if (A) A.share(t); else if (navigator.share) navigator.share({ text: t }).catch(function () {}); else Native.copy(t); },
    rate: function () { if (A) A.rate(); }
  };

  window.store = { adFree: false, price: '', privacyOptions: false, version: '' };
  window.onStore = function (s) { window.store = s; document.dispatchEvent(new CustomEvent('store')); };
  window.onBanner = function (show) { document.body.classList.toggle('ad-pad', !!show); };

  /* ---- toasts ---- */
  window.toast = function (msg) {
    var t = document.getElementById('toast');
    if (!t) { t = document.createElement('div'); t.id = 'toast'; t.setAttribute('role', 'status'); document.body.appendChild(t); }
    t.textContent = msg; t.classList.add('on');
    clearTimeout(t._h); t._h = setTimeout(function () { t.classList.remove('on'); }, 2200);
  };

  /* ---- router: <section class="screen" data-screen="x" data-banner="1"> ---- */
  var stack = [];
  window.Router = {
    onShow: {},
    go: function (name, push) {
      var cur = stack[stack.length - 1];
      if (cur === name) return;
      if (push === false) stack[stack.length - 1] = name; else stack.push(name);
      Router._show(name);
    },
    back: function () {
      if (stack.length <= 1) return false;
      var left = stack.pop();
      Router._show(stack[stack.length - 1]);
      if (Router.onLeave) Router.onLeave(left);
      return true;
    },
    tab: function (name) { var left = stack[stack.length - 1]; stack = [stack[0]]; if (name !== stack[0]) stack.push(name); Router._show(name); if (left && left !== name && Router.onLeave) Router.onLeave(left); },
    current: function () { return stack[stack.length - 1]; },
    _show: function (name) {
      document.querySelectorAll('.screen').forEach(function (s) { s.hidden = s.getAttribute('data-screen') !== name; });
      document.querySelectorAll('[data-tab]').forEach(function (b) { b.classList.toggle('on', b.getAttribute('data-tab') === name); b.setAttribute('aria-selected', b.getAttribute('data-tab') === name); });
      var el = document.querySelector('.screen[data-screen="' + name + '"]');
      Native.banner(!!(el && el.getAttribute('data-banner')));
      if (!(el && el.getAttribute('data-banner'))) document.body.classList.remove('ad-pad');
      if (Router.onShow[name]) Router.onShow[name]();
      window.scrollTo(0, 0);
    }
  };
  window.onBack = function () {
    var open = document.querySelector('.sheet.on');
    if (open) { open.classList.remove('on'); return true; }
    return Router.back();
  };

  /* ---- shared settings block ---- */
  window.renderAbout = function (el, privacyUrl) {
    function draw() {
      var s = window.store;
      el.innerHTML =
        '<div class="card list">' +
        (s.adFree ? '<div class="row"><span>' + T('c_adfree_on') + '</span><span class="ok">✓</span></div>'
          : '<button class="row" id="cBuy"><span>' + T('c_remove_ads') + '</span><span class="mut">' + (s.price || '') + '</span></button>' +
            '<button class="row" id="cRestore"><span>' + T('c_restore') + '</span></button>') +
        (s.privacyOptions ? '<button class="row" id="cPriv"><span>' + T('c_ad_privacy') + '</span></button>' : '') +
        '<button class="row" id="cPolicy"><span>' + T('c_policy') + '</span><span class="mut">↗</span></button>' +
        '<button class="row" id="cRate"><span>' + T('c_rate') + '</span><span class="mut">★</span></button>' +
        '</div><p class="mut small center">' + T('app_name') + (s.version ? ' · v' + s.version : '') + '</p>';
      var b;
      if ((b = el.querySelector('#cBuy'))) b.onclick = Native.buy;
      if ((b = el.querySelector('#cRestore'))) b.onclick = function () { Native.restore(); toast(T('c_restoring')); };
      if ((b = el.querySelector('#cPriv'))) b.onclick = Native.privacyOptions;
      el.querySelector('#cPolicy').onclick = function () { Native.open(privacyUrl); };
      el.querySelector('#cRate').onclick = Native.rate;
    }
    draw();
    document.addEventListener('store', draw);
  };

  window.COMMON_STR = {
    en: { c_remove_ads: 'Remove ads', c_restore: 'Restore purchase', c_restoring: 'Checking your purchases…', c_adfree_on: 'Ad-free — thank you!',
      c_ad_privacy: 'Ad privacy choices', c_policy: 'Privacy policy', c_rate: 'Rate the app', c_store_unavailable: 'Store available in the Android app' },
    ar: { c_remove_ads: 'شيل الإعلانات', c_restore: 'استرجاع الشراء', c_restoring: 'عم نفحص مشترياتك…', c_adfree_on: 'بدون إعلانات — شكراً إلك!',
      c_ad_privacy: 'خيارات خصوصية الإعلانات', c_policy: 'سياسة الخصوصية', c_rate: 'قيّم التطبيق', c_store_unavailable: 'المتجر متوفر بتطبيق أندرويد' }
  };
  window.mergeStrings = function (s) {
    ['en', 'ar'].forEach(function (l) { s[l] = Object.assign({}, COMMON_STR[l], s[l]); });
    window.STR = s;
  };

  window.store_get = function (k, d) { try { var v = localStorage.getItem(k); return v == null ? d : JSON.parse(v); } catch (e) { return d; } };
  window.store_set = function (k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) {} };
  window.esc = function (s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
  window.addEventListener('load', function () { try { A && A.state(); } catch (e) {} });
})();
