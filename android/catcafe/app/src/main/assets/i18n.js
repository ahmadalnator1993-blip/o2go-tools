/* UI text. English first; add a language by adding a block with the same keys. */
(function (root) {
  const en = {
    item: {
      coffee: 'Drip Coffee', cookie: 'Paw-print Cookie', latte: 'Kitty Latte', cake: 'Berry Cake', matcha: 'Matcha Cloud',
      waffle: 'Fish Waffle', parfait: 'Moon Parfait', tea: 'Royal Tea', tart: 'Honey Tart', pastry: 'Croissant Crown',
    },
    up: { seats: 'Cozy Seats', paws: 'Barista Paws', pillows: 'Nap Pillows', bell: 'Lucky Bell' },
    upHelp: {
      seats: 'More guests stay longer: income up.', paws: 'Your taps brew more coins.',
      pillows: 'Your cats keep earning longer while you are away.', bell: 'Guests sometimes leave a big tip.',
    },
    rarity: { common: 'Common', rare: 'Rare', epic: 'Epic', legendary: 'Legendary' },
  };
  const langs = { en };
  const lang = (navigator.language || 'en').slice(0, 2);
  root.T = langs[lang] || en;
})(window);
