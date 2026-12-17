using System;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The campaign's saved state on the device (PlayerPrefs, written at once after every change so a crash or a
    /// restart never pays a reward twice): stages and stars, goals, the item stash and the garage. Each is a versioned
    /// string (Core parses it), ready to be copied to a cloud save later as it is.
    public static class CampaignStore
    {
        public const string CampaignKey = "momnext_campaign_v1", GoalsKey = "momnext_goals_v1", StashKey = "momnext_stash_v1",
            GarageKey = "momnext_garage_v1", ConfigLoaded = "GameConfig";
        public static event Action Changed;

        static CampaignSave _c; static GoalBook _g; static Stash _s; static Garage _r;
        public static CampaignSave Campaign => _c ??= CampaignSave.Parse(PlayerPrefs.GetString(CampaignKey, ""));
        public static GoalBook Goals => _g ??= GoalBook.Parse(PlayerPrefs.GetString(GoalsKey, ""));
        public static Stash Items => _s ??= Stash.Parse(PlayerPrefs.GetString(StashKey, ""));
        public static Garage Garage => _r ??= Garage.Parse(PlayerPrefs.GetString(GarageKey, ""));

        public static void Save()
        {
            if (_c != null) PlayerPrefs.SetString(CampaignKey, _c.Serialize());
            if (_g != null) PlayerPrefs.SetString(GoalsKey, _g.Serialize());
            if (_s != null) PlayerPrefs.SetString(StashKey, _s.Serialize());
            if (_r != null) PlayerPrefs.SetString(GarageKey, _r.Serialize());
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// Drops the cached copies (tests and the settings screen's reset).
        public static void Reload() { _c = null; _g = null; _s = null; _r = null; }

        static bool _config;
        /// Resources/GameConfig.json overrides the shipped balance (prices, distances, rewards) once per launch.
        public static void LoadConfig()
        {
            if (_config) return; _config = true;
            var t = Resources.Load<TextAsset>(ConfigLoaded);
            if (t == null) return;
            int n = GameConfig.Load(t.text);
            Debug.Log("[MomNext] GameConfig.json: " + n + " values");
        }

        public static void AddItem(string item, int n = 1)
        {
            if (string.IsNullOrEmpty(item)) return;
            if (item == Stash.PremiumChest || Array.IndexOf(Stash.Kinds, item) >= 0) { Items.Add(item, n); Save(); }
        }

        /// Opens one premium chest from the stash: coins, gems and an item. False when there is none.
        public static bool OpenPremium(out Reward r, out string item)
        {
            r = default; item = null;
            if (!Items.Use(Stash.PremiumChest)) return false;
            r = Stash.OpenPremium(UnityEngine.Random.value, out item);
            Items.Add(item); Save();
            Wallet.AddCoins(r.Coins); Wallet.AddGems(r.Gems);
            return true;
        }

        public static int Today => Loadout.Today;
    }
}
