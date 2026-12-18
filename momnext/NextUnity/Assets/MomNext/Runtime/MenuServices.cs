using System;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Player settings from the Settings screen, saved in PlayerPrefs (1 = on, the default).
    public static class GameSettings
    {
        public const string MusicKey = "momnext_music", SfxKey = "momnext_sfx", VibeKey = "momnext_vibe";
        public static event Action Changed;
        public static bool Music { get => PlayerPrefs.GetInt(MusicKey, 1) == 1; set => Set(MusicKey, value); }
        public static bool Sfx { get => PlayerPrefs.GetInt(SfxKey, 1) == 1; set => Set(SfxKey, value); }
        public static bool Vibe { get => PlayerPrefs.GetInt(VibeKey, 1) == 1; set => Set(VibeKey, value); }
        static void Set(string k, bool v) { PlayerPrefs.SetInt(k, v ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }

        // Audio settings (idea 36, Core/MusicTheme.cs): two volumes and the music theme. Cached, because RunAudio reads them
        // every frame; a slider writes them without saving each step and the settings popup saves when it closes.
        static float _musicVol = -1, _sfxVol = -1; static int _theme = -1;
        public static float MusicVolume
        {
            get { if (_musicVol < 0) _musicVol = MusicTheme.Volume01(PlayerPrefs.GetFloat(AlbumKeys.MusicVolume, 1f)); return _musicVol; }
            set { _musicVol = MusicTheme.Volume01(value); PlayerPrefs.SetFloat(AlbumKeys.MusicVolume, _musicVol); }
        }
        public static float SfxVolume
        {
            get { if (_sfxVol < 0) _sfxVol = MusicTheme.Volume01(PlayerPrefs.GetFloat(AlbumKeys.SfxVolume, 1f)); return _sfxVol; }
            set { _sfxVol = MusicTheme.Volume01(value); PlayerPrefs.SetFloat(AlbumKeys.SfxVolume, _sfxVol); }
        }
        public static int Theme
        {
            get { if (_theme < 0) _theme = MusicTheme.Clamp(PlayerPrefs.GetInt(AlbumKeys.Theme, 0)); return _theme; }
            set { _theme = MusicTheme.Clamp(value); PlayerPrefs.SetInt(AlbumKeys.Theme, _theme); PlayerPrefs.Save(); }
        }
        /// After a backup code was restored: read the audio settings again.
        public static void Reload() { _musicVol = _sfxVol = -1; _theme = -1; }
    }

    /// A short buzz on hits, when vibration is on (phones only; at most one every quarter second).
    public static class Haptics
    {
        static float _last = -1;
        public static void Buzz()
        {
            if (!GameSettings.Vibe || Time.unscaledTime - _last < .25f) return;
            _last = Time.unscaledTime;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }

    /// The coin wallet (EndlessProgress in PlayerPrefs "momnext_endless_v1", the same object the game, the room and the
    /// heroes use while a scene is running) and the gems (HeroStore's book). Every change is saved at once.
    public static class Wallet
    {
        public const string Key = "momnext_endless_v1";
        /// The running game's wallet (set by HaraGame); without a game the saved one is read and written.
        public static EndlessProgress Current;
        public static event Action Changed;

        static EndlessProgress W => Current ?? EndlessProgress.Parse(PlayerPrefs.GetString(Key, ""));
        static void Save(EndlessProgress w) { PlayerPrefs.SetString(Key, w.Serialize()); PlayerPrefs.Save(); }

        public static int Coins => W.BankedCoins;
        public static int Runs => W.Runs;
        public static int Gems => HeroStore.Book.Gems;

        public static void AddCoins(int n)
        {
            if (n == 0) return;
            var w = W; w.BankedCoins = Math.Max(0, w.BankedCoins + n); Save(w);
            Changed?.Invoke();
        }

        public static bool SpendCoins(int n)
        {
            var w = W; if (n < 0 || w.BankedCoins < n) return false;
            w.BankedCoins -= n; Save(w); Changed?.Invoke(); return true;
        }

        public static void AddGems(int n) { if (n <= 0) return; HeroStore.AddGems(n); Changed?.Invoke(); }

        public static void Grant(Reward r) { if (r.Coins > 0) AddCoins(r.Coins); if (r.Gems > 0) AddGems(r.Gems); if (!string.IsNullOrEmpty(r.Item)) CampaignStore.AddItem(r.Item); }

        /// 5 gems for 600 coins, saved in one write so neither side is lost.
        public static bool ExchangeGems()
        {
            var w = W; var book = HeroStore.Book;
            int gems = book.Gems, coins = w.BankedCoins;
            if (!Economy.ExchangeGems(ref gems, ref coins)) return false;
            book.Gems = gems; w.BankedCoins = coins;
            HeroStore.SaveWith(() => PlayerPrefs.SetString(Key, w.Serialize()));
            Changed?.Invoke(); return true;
        }

        public static void Notify() => Changed?.Invoke();
    }

    /// The menus' one door to ads and purchases (Monetize, written alongside). Prices show "…" until the store knows them.
    /// Coin packs and the season pass are credited here, once per purchase, from Monetize.OnPurchased.
    public static class Money
    {
        public const string SeasonPassKey = "momnext_season_pass";
        static bool _hooked;
        public static event Action<string> Purchased;

        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            try { Monetize.Init(); } catch (Exception e) { Debug.LogWarning("[MomNext] Monetize.Init: " + e.Message); }
            Monetize.OnPurchased += OnPurchased;
        }

        static void OnPurchased(string id)
        {
            int c = Economy.PackCoins(id);
            if (c > 0) Wallet.AddCoins(c);
            if (id == Economy.SeasonPass) { PlayerPrefs.SetInt(SeasonPassKey, 1); PlayerPrefs.Save(); }
            Debug.Log("[MomNext] purchased " + id + (c > 0 ? " +" + c + " coins" : ""));
            Purchased?.Invoke(id);
        }

        public static bool AdReady { get { try { return Monetize.RewardedReady; } catch { return false; } } }
        public static void Rewarded(string placement, Action<bool> done) => Monetize.ShowRewarded(placement, ok => done?.Invoke(ok));
        public static string Price(string id) { var p = Monetize.Price(id); return string.IsNullOrEmpty(p) ? "…" : p; }
        public static void Buy(string id, Action<bool> done) => Monetize.Buy(id, ok => done?.Invoke(ok));
        public static void Restore(Action<int> done) => Monetize.Restore(n => done?.Invoke(n));
        public static bool NoAds => Monetize.NoAds;
        public static bool PrivacyRequired => Monetize.PrivacyOptionsRequired;
        public static void PrivacyOptions() => Monetize.PrivacyOptions();
        public static bool SeasonPass => PlayerPrefs.GetInt(SeasonPassKey, 0) == 1;
        public static void OnChanged(Action a, bool add) { if (add) Monetize.Changed += a; else Monetize.Changed -= a; }
    }

    /// Upgrade levels and the pet, saved for the gameplay to read (PlayerPrefs momnext_up_<id>, momnext_pet, momnext_pet_<id>).
    public static class Loadout
    {
        public static int Level(string up) => Mathf.Clamp(PlayerPrefs.GetInt("momnext_up_" + up, 0), 0, Economy.UpgradeMax);
        public static bool BuyLevel(string up)
        {
            int lv = Level(up), coins = Wallet.Coins;
            if (!Economy.BuyUpgrade(ref lv, ref coins)) return false;
            if (!Wallet.SpendCoins(Wallet.Coins - coins)) return false;
            PlayerPrefs.SetInt("momnext_up_" + up, lv); PlayerPrefs.Save(); Wallet.Notify();
            return true;
        }

        public static string Pet { get { var p = PlayerPrefs.GetString("momnext_pet", "none"); return p == "cat" || p == "dog" ? p : "none"; } }
        public static bool OwnsPet(string pet) => pet == "none" || PlayerPrefs.GetInt("momnext_pet_" + pet, 0) == 1;
        public static bool BuyPet(string pet)
        {
            if (OwnsPet(pet)) return true;
            int price = Economy.PetPrice(pet);
            if (price <= 0 || !Wallet.SpendCoins(price)) return false;
            PlayerPrefs.SetInt("momnext_pet_" + pet, 1); PlayerPrefs.SetString("momnext_pet", pet); PlayerPrefs.Save(); Wallet.Notify();
            return true;
        }
        public static void ChoosePet(string pet) { if (!OwnsPet(pet)) return; PlayerPrefs.SetString("momnext_pet", pet); PlayerPrefs.Save(); Wallet.Notify(); }

        public static int Today => Economy.DayIndex(DateTime.Now);
    }
}
