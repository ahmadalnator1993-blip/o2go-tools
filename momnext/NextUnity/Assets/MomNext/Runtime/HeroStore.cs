using System;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The player's heroes on the device: the catalogue from Resources/Heroes.json, the HeroBook saved through
    /// HeroSave (temp key, read back, last good copy kept), and the run credit. Works offline; nothing here needs money.
    public static class HeroStore
    {
        sealed class Prefs : IKeyStore
        {
            public string Get(string key) => PlayerPrefs.GetString(key, "");
            public void Set(string key, string value) { PlayerPrefs.SetString(key, value); if (!Batch) PlayerPrefs.Save(); }
        }

        public const string PlayGirlKey = "momnext_play_girl";
        public const int GemsPerMission = 5;
        static HeroBook _book; static readonly Prefs _kv = new Prefs();
        public static string LoadedFrom { get; private set; } = "";

        public static HeroBook Book
        {
            get
            {
                if (_book != null) return _book;
                var json = Resources.Load<TextAsset>("Heroes");
                try { if (json != null) HeroCatalog.Load(json.text); }
                catch (Exception e) { Debug.LogWarning("[MomNext] Heroes.json could not be read, the built-in list is used: " + e.Message); HeroCatalog.ResetToBuiltin(); }
                _book = HeroSave.Load(_kv, out var src); LoadedFrom = src;
                Debug.Log("[MomNext] heroes loaded from " + src + ", owned " + _book.Owned.Count);
                return _book;
            }
        }

        public static bool Save() => HeroSave.Save(_kv, Book);
        static bool Batch;

        /// Saves the heroes and something else (the coin wallet) in one write to disk, so a coin unlock never keeps the coins
        /// without the hero or the hero without taking the coins.
        public static bool SaveWith(Action other)
        {
            Batch = true;
            try { other?.Invoke(); return HeroSave.Save(_kv, Book); }
            finally { Batch = false; PlayerPrefs.Save(); }
        }

        /// Which tab the player last played from (the run uses that kid).
        public static bool PlayGirl { get => PlayerPrefs.GetInt(PlayGirlKey, 0) == 1; set { PlayerPrefs.SetInt(PlayGirlKey, value ? 1 : 0); PlayerPrefs.Save(); } }
        public static HeroDef Playing => Book.EquippedDef(PlayGirl);

        /// Credits an eligible run (call again with the same id as the run grows: only new metres count). Saves, returns unlocks.
        /// heroId (round v4): the hero who ran gets one card per HeroKit.CardStep metres of it.
        public static List<string> Credit(string runId, int metres, string heroId = null)
        {
            int before = Book.RunCredited(runId ?? "");
            var got = Book.CreditRun(runId, metres, true);
            int cards = HeroKit.CardsBetween(before, Book.RunCredited(runId ?? ""));
            if (cards > 0 && !string.IsNullOrEmpty(heroId) && Book.AddCards(heroId, cards))
            {
                if (LastCardsRun != runId) { LastCardsRun = runId; LastCards = 0; }
                LastCards += cards; LastCardsHero = HeroKit.IdOf(heroId);
            }
            Save();
            return got;
        }

        /// The cards the latest credited run earned so far, and for whom (the run's cue and result read them).
        public static int LastCards { get; private set; }
        public static string LastCardsHero { get; private set; } = "";
        public static string LastCardsRun { get; private set; } = "";

        /// The level the hero runs at (1 for null).
        public static int Level(HeroDef h) => h == null ? 1 : Book.Level(h.Id);

        // ---------- round v4 looks: Mom's slipper skin and the kid's trail ----------
        public const string LooksKey = "momnext_looks_v1";
        static HeroLooks _looks;
        public static HeroLooks Looks => _looks ??= HeroLooks.Parse(PlayerPrefs.GetString(LooksKey, ""));
        public static void SaveLooks() { PlayerPrefs.SetString(LooksKey, Looks.Serialize()); if (!Batch) PlayerPrefs.Save(); }

        /// Saves the looks and the coin wallet in one write (a bought look never keeps the coins, or the coins the look).
        public static void SaveLooksWith(Action other)
        {
            Batch = true;
            try { other?.Invoke(); SaveLooks(); }
            finally { Batch = false; PlayerPrefs.Save(); }
        }

        public static void AddGems(int n) { if (n <= 0) return; Book.Gems += n; Save(); }

        /// Debug builds only: lets the test ad panel and the sandbox flags show. Release builds hide what has no real provider.
        public static bool TestServices => Debug.isDebugBuild || Application.isEditor || PlayerPrefs.GetInt("momnext_test_services", 1) == 1;
    }
}
