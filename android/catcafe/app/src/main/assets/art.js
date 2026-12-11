/* Whisker Bean Café — original vector art, drawn in code (no external images). */
(function (root) {
  'use strict';
  let uid = 0;

  // Fur palettes: base, shade (stripes/patches), belly, ear-inner
  const FUR = {
    cream:  ['#f6e3c4', '#e2c49a', '#fff7ea'],
    ginger: ['#f0a356', '#d4782f', '#fde2c0'],
    gray:   ['#a9b2bf', '#7c8594', '#e8ecf1'],
    black:  ['#3a3a44', '#26262d', '#55556a'],
    white:  ['#fbfbfb', '#e6e6ea', '#ffffff'],
    brown:  ['#a57452', '#7e5235', '#e8c9a8'],
    blue:   ['#8fa3c7', '#6c7fa6', '#dfe6f3'],
    gold:   ['#f6cf5c', '#e0a92c', '#fff1c2'],
    lilac:  ['#c9b3d9', '#a68cbd', '#f1e8f7'],
    choco:  ['#6b4a3a', '#4c3226', '#b9917a'],
  };
  const EYES = { green: '#58b368', amber: '#e7a33a', blue: '#4f9ad8', copper: '#d0773a', gold: '#e9c23a', violet: '#9a6ad8' };

  function stripes(c, op) {
    return `<g fill="none" stroke="${c}" stroke-width="3.2" stroke-linecap="round" opacity="${op || .9}">
      <path d="M44 26 L45 33"/><path d="M50 24 L50 32"/><path d="M56 26 L55 33"/>
      <path d="M27 66 q6 2 9 -2"/><path d="M26 75 q6 2 10 -2"/><path d="M73 66 q-6 2 -9 -2"/><path d="M74 75 q-6 2 -10 -2"/></g>`;
  }

  function accessory(kind, id) {
    switch (kind) {
      case 'bow': return `<g transform="translate(66 22) rotate(18)"><path d="M0 0 l-9 -6 v12z" fill="#ff6f91"/><path d="M0 0 l9 -6 v12z" fill="#ff6f91"/><circle r="3" fill="#e84f75"/></g>`;
      case 'scarf': return `<path d="M30 58 q20 9 40 0 l1 6 q-21 9 -42 0z" fill="#e2574c"/><path d="M60 62 l6 12 l-7 1 l-4 -11z" fill="#c9443a"/>`;
      case 'beret': return `<g><ellipse cx="46" cy="22" rx="17" ry="6.5" fill="#d64545" transform="rotate(-10 46 22)"/><circle cx="44" cy="15.5" r="2.2" fill="#d64545"/></g>`;
      case 'glasses': return `<g fill="none" stroke="#2d2d36" stroke-width="1.8"><circle cx="41" cy="42" r="6.5"/><circle cx="59" cy="42" r="6.5"/><path d="M47.5 42 h5"/></g>`;
      case 'crown': return `<g><path d="M37 22 l4 -11 l5 7 l4 -9 l4 9 l5 -7 l4 11z" fill="#f4c430" stroke="#d99a00" stroke-width="1.2"/><circle cx="50" cy="13" r="1.6" fill="#e2445c"/></g>`;
      case 'flower': return `<g transform="translate(32 25)"><g fill="#fff">${[0,72,144,216,288].map(a=>`<ellipse rx="3" ry="4.6" transform="rotate(${a}) translate(0 -4)"/>`).join('')}</g><circle r="2.6" fill="#f7c948"/></g>`;
      case 'bell': return `<path d="M31 59 q19 7 38 0" fill="none" stroke="#3f8fd6" stroke-width="3.2"/><circle cx="50" cy="64" r="3.6" fill="#f4c430" stroke="#d99a00"/>`;
      case 'apron': return `<path d="M38 60 h24 l2 22 q-14 6 -28 0z" fill="#ffffff" stroke="#e8d3c0" stroke-width="1"/><path d="M44 69 h12" stroke="#c98d5e" stroke-width="2" stroke-linecap="round"/>`;
      case 'star': return `<path d="M68 18 l2 5 5 .5 -4 3.4 1.3 5 -4.3 -2.8 -4.3 2.8 1.3 -5 -4 -3.4 5 -.5z" fill="#ffd84d" stroke="#e0a800" stroke-width=".8"/>`;
      default: return '';
    }
  }

  /** Returns an SVG string of a sitting cat. opts: fur, pattern, eyes, acc, mood */
  function cat(opts, size) {
    const o = Object.assign({ fur: 'cream', pattern: 'solid', eyes: 'green', acc: '' }, opts || {});
    const id = 'c' + (++uid);
    const [base, shade, belly] = FUR[o.fur] || FUR.cream;
    const eye = EYES[o.eyes] || EYES.green;
    const isPoint = o.pattern === 'point';
    const dark = isPoint ? '#5a4033' : shade;
    const furBody = o.pattern === 'calico' || o.pattern === 'tuxedoW' ? '#fbfbfb' : base;
    const tailCol = isPoint ? dark : (o.pattern === 'calico' ? '#3a3a44' : furBody);
    let patches = '';
    if (o.pattern === 'tabby') patches = stripes(shade);
    if (o.pattern === 'calico') patches =
      `<g clip-path="url(#${id}b)"><circle cx="30" cy="66" r="11" fill="#f0a356"/><circle cx="70" cy="80" r="10" fill="#3a3a44"/></g>
       <g clip-path="url(#${id}h)"><circle cx="34" cy="32" r="11" fill="#3a3a44"/><circle cx="66" cy="34" r="10" fill="#f0a356"/></g>`;
    if (o.pattern === 'spots') patches =
      `<g fill="${shade}" clip-path="url(#${id}b)"><circle cx="34" cy="70" r="4"/><circle cx="66" cy="66" r="3.4"/><circle cx="62" cy="82" r="4.2"/><circle cx="40" cy="84" r="3"/></g>`;
    if (isPoint) patches =
      `<g clip-path="url(#${id}h)"><ellipse cx="50" cy="49" rx="13" ry="10" fill="${dark}" opacity=".85"/></g>`;
    const tux = (o.pattern === 'tuxedo')
      ? `<ellipse cx="50" cy="72" rx="12" ry="15" fill="#fbfbfb"/><ellipse cx="50" cy="51" rx="9" ry="6" fill="#fbfbfb"/>`
      : `<ellipse cx="50" cy="74" rx="13" ry="14" fill="${belly}" opacity=".9"/>`;
    const earIn = '#f6b5c0';
    const earCol = isPoint ? dark : furBody;
    const s = size || 100;
    return `<svg class="cat" viewBox="0 0 100 100" width="${s}" height="${s}" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <clipPath id="${id}b"><ellipse cx="50" cy="72" rx="26" ry="22"/></clipPath>
    <clipPath id="${id}h"><ellipse cx="50" cy="42" rx="24" ry="20"/></clipPath>
  </defs>
  <ellipse cx="50" cy="95" rx="30" ry="4" fill="#000" opacity=".12"/>
  <path class="tail" d="M72 84 q20 -2 16 -24 q-2 -8 -8 -6" fill="none" stroke="${tailCol}" stroke-width="7.5" stroke-linecap="round"/>
  <ellipse cx="50" cy="72" rx="26" ry="22" fill="${furBody}"/>
  ${tux}
  <path d="M28 30 L27 10 L43 23 Z" fill="${earCol}"/><path d="M72 30 L73 10 L57 23 Z" fill="${earCol}"/>
  <path d="M31 26 L30.5 15 L39 23 Z" fill="${earIn}"/><path d="M69 26 L69.5 15 L61 23 Z" fill="${earIn}"/>
  <ellipse cx="50" cy="42" rx="24" ry="20" fill="${furBody}"/>
  ${patches}
  <ellipse cx="38" cy="90" rx="7" ry="4.5" fill="${isPoint ? dark : furBody}" stroke="#000" stroke-opacity=".08"/><ellipse cx="62" cy="90" rx="7" ry="4.5" fill="${isPoint ? dark : furBody}" stroke="#000" stroke-opacity=".08"/>
  <g class="eyes">
    <ellipse cx="41" cy="42" rx="4" ry="5" fill="${eye}"/><ellipse cx="59" cy="42" rx="4" ry="5" fill="${eye}"/>
    <ellipse cx="41" cy="42.5" rx="1.7" ry="3.6" fill="#1d1d24"/><ellipse cx="59" cy="42.5" rx="1.7" ry="3.6" fill="#1d1d24"/>
    <circle cx="42.3" cy="40" r="1.3" fill="#fff"/><circle cx="60.3" cy="40" r="1.3" fill="#fff"/>
  </g>
  <ellipse cx="35" cy="49" rx="4" ry="2.4" fill="#ff8fa3" opacity=".35"/><ellipse cx="65" cy="49" rx="4" ry="2.4" fill="#ff8fa3" opacity=".35"/>
  <path d="M48 48 h4 l-2 2.4z" fill="#f28ca0"/>
  <path d="M50 50.4 q-2 3 -4.5 1.5 M50 50.4 q2 3 4.5 1.5" fill="none" stroke="#5b4a4a" stroke-width="1.1" stroke-linecap="round"/>
  <g stroke="#000" stroke-opacity=".25" stroke-width=".8"><path d="M36 49 l-12 -2"/><path d="M36 51 l-12 2"/><path d="M64 49 l12 -2"/><path d="M64 51 l12 2"/></g>
  ${accessory(o.acc, id)}
</svg>`;
  }

  /** A small café guest (generic, original). */
  function guest(seed) {
    const shirts = ['#5fa8d3', '#f28f6b', '#8bc58b', '#c49bd8', '#f2c14e', '#e86f8a', '#6fc2b8'];
    const hair = ['#3b2a20', '#6b4a2b', '#d9a441', '#1f1f24', '#a0522d', '#c0c0c8'];
    const skin = ['#f4d1b5', '#e3b48f', '#c68c62', '#8d5a3b', '#f7dcc6'];
    const r = (n) => (seed = (seed * 9301 + 49297) % 233280) / 233280 * n | 0;
    const sh = shirts[r(shirts.length)], hr = hair[r(hair.length)], sk = skin[r(skin.length)];
    return `<svg viewBox="0 0 40 70" width="40" height="70" xmlns="http://www.w3.org/2000/svg">
  <ellipse cx="20" cy="67" rx="12" ry="2.5" fill="#000" opacity=".12"/>
  <rect x="12" y="50" width="6" height="16" rx="3" fill="#4a4f63"/><rect x="22" y="50" width="6" height="16" rx="3" fill="#4a4f63"/>
  <rect x="8" y="27" width="24" height="27" rx="10" fill="${sh}"/>
  <circle cx="20" cy="17" r="10" fill="${sk}"/>
  <path d="M10 16 q1 -11 10 -11 q10 0 10 11 q-4 -6 -10 -6 q-6 0 -10 6z" fill="${hr}"/>
  <circle cx="16.5" cy="18" r="1.2" fill="#2b2b2b"/><circle cx="23.5" cy="18" r="1.2" fill="#2b2b2b"/>
  <path d="M17 22 q3 2 6 0" fill="none" stroke="#2b2b2b" stroke-width="1" stroke-linecap="round"/>
</svg>`;
  }

  /** App/launcher mark: cat peeking out of a coffee cup. */
  function logo(size) {
    const s = size || 512;
    return `<svg viewBox="0 0 512 512" width="${s}" height="${s}" xmlns="http://www.w3.org/2000/svg">
  <defs><linearGradient id="lg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffd9b0"/><stop offset="1" stop-color="#ffb38a"/></linearGradient></defs>
  <rect width="512" height="512" rx="112" fill="url(#lg)"/>
  <g transform="translate(106 96) scale(3)"><path d="M28 30 L27 10 L43 23 Z" fill="#f0a356"/><path d="M72 30 L73 10 L57 23 Z" fill="#f0a356"/>
  <path d="M31 26 L30.5 15 L39 23 Z" fill="#f6b5c0"/><path d="M69 26 L69.5 15 L61 23 Z" fill="#f6b5c0"/>
  <ellipse cx="50" cy="44" rx="25" ry="21" fill="#f0a356"/>
  ${stripes('#d4782f').replace(/<path d="M2[67].*?\/>|<path d="M7[34].*?\/>/g, '')}
  <ellipse cx="41" cy="43" rx="4.2" ry="5.2" fill="#58b368"/><ellipse cx="59" cy="43" rx="4.2" ry="5.2" fill="#58b368"/>
  <ellipse cx="41" cy="43.5" rx="1.8" ry="3.8" fill="#1d1d24"/><ellipse cx="59" cy="43.5" rx="1.8" ry="3.8" fill="#1d1d24"/>
  <circle cx="42.4" cy="41" r="1.4" fill="#fff"/><circle cx="60.4" cy="41" r="1.4" fill="#fff"/>
  <path d="M48 49 h4 l-2 2.4z" fill="#f28ca0"/>
  <path d="M50 51.4 q-2 3 -4.5 1.5 M50 51.4 q2 3 4.5 1.5" fill="none" stroke="#5b4a4a" stroke-width="1.2" stroke-linecap="round"/></g>
  <path d="M96 250 h270 v40 q0 120 -135 120 q-135 0 -135 -120z" fill="#fffaf3"/>
  <path d="M366 268 q62 0 62 52 q0 52 -70 52" fill="none" stroke="#fffaf3" stroke-width="26"/>
  <rect x="96" y="250" width="270" height="22" fill="#8a5a3c"/>
  <ellipse cx="180" cy="252" rx="24" ry="14" fill="#f0a356"/><ellipse cx="282" cy="252" rx="24" ry="14" fill="#f0a356"/>
  <path d="M150 338 q20 -16 40 0 q20 16 40 0 q20 -16 40 0" fill="none" stroke="#f2b08b" stroke-width="12" stroke-linecap="round"/>
  <ellipse cx="231" cy="440" rx="150" ry="14" fill="#000" opacity=".1"/>
</svg>`;
  }

  root.Art = { cat, guest, logo, FUR, EYES };
})(typeof window !== 'undefined' ? window : globalThis);
