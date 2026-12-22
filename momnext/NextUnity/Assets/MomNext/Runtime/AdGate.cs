using System;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The ads on leaving a result screen: the skippable bonus (a rewarded interstitial after BonusIntro's 5 s countdown, on
    /// the first run after a forced ad), or the forced one: an interstitial when the player leaves the result screen, every AdPacer.Every finished runs
    /// (not on the first day, never with no_ads, skipped when a rewarded ad was watched in that run). Ahmad asked for it.
    public static class AdGate
    {
        static AdPacer _p;
        static bool _due, _showing, _watched, _bonus;

        /// Set by the menus: shows the skippable bonus intro over the result screen and calls back with whether the player
        /// let it run (true: show the rewarded interstitial) or skipped it (false).
        public static Action<Action<bool>> BonusIntro;
        /// Set by the menus: credits the bonus the player earned from the rewarded interstitial.
        public static Action BonusEarned;

        /// The player's first day of play: no forced ads then.
#if MOM_TEST_ADS || MOM_AD_PREVIEW
        public static bool FirstDay => false;   // iOS Simulator ad test: every format at its first chance
        static int _simRuns;
#else
        public static bool FirstDay => P.IsFirstDay(AdPacer.DayOf(DateTime.Now));
#endif
        static int _countedFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() {
#if MOM_TEST_ADS || MOM_AD_PREVIEW
            _simRuns = 0;
#endif
            _p = null; _due = _showing = _watched = _bonus = false; _countedFor = 0; BonusIntro = null; BonusEarned = null; }

        static AdPacer P => _p ?? (_p = AdPacer.Parse(PlayerPrefs.GetString(AdPacer.Key, "")));

        /// Monetize calls this when a rewarded ad paid out.
        internal static void RewardedWatched() => _watched = true;

        /// The result screen of one run opened (counted once per run: game is that run's game object id).
        public static void RunEnded(int game)
        {
            if (game == _countedFor) return;
            _countedFor = game;
            _due = P.RunEnded(AdPacer.DayOf(DateTime.Now), Monetize.NoAds, _watched);
            _bonus = P.BonusDue;
#if MOM_TEST_ADS || MOM_AD_PREVIEW
            // iOS Simulator ad test (SimAdTest): no first day, no every-3-runs; odd runs offer the bonus rewarded
            // interstitial (the interstitial when it isn't loaded), even runs the interstitial
            _simRuns++; _due = true; _bonus = _simRuns % 2 == 1;
            Debug.Log("[MomNext] simtest pacing: run " + _simRuns + (_bonus ? " bonus" : " interstitial") + " due");
#endif
            _watched = false;
            PlayerPrefs.SetString(AdPacer.Key, P.Serialize()); PlayerPrefs.Save();
        }

        /// Runs next, after the forced ad when one is due now (or right away when none is).
        public static void Then(Action next)
        {
            if (_showing) return;
            Monetize.HideNative();
            if (_bonus && !_watched && !Monetize.NoAds && Monetize.RewardedInterReady && BonusIntro != null)
            {
                _bonus = _due = false; _showing = true;
                BonusIntro(go =>
                {
                    if (!go) { _showing = false; next?.Invoke(); return; }
                    Monetize.ShowRewardedInter(earned =>
                    {
                        _showing = false;
                        if (earned) { try { BonusEarned?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
                        next?.Invoke();
                    });
                });
                return;
            }
            _bonus = false;
            if (!_due || _watched || Monetize.NoAds) { _due = false; next?.Invoke(); return; }
            _due = false; _showing = true;
            Monetize.ShowInterstitial(() => { _showing = false; next?.Invoke(); });
        }
    }
}
