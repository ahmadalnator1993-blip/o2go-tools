using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The progress loop after every run (deep study #8, #10, #18, #19, #24, #29): the family's goals in stages too, the
    /// sweets they and the daily challenge pay, the mood wheel's spins, its head start and «الماما سامحتك», the season in
    /// stages and its outfit as the reward. The run's watcher (Core RunWatch) follows every endless run and stage for the
    /// numbers the director does not keep.
    public sealed partial class HaraGame
    {
        MomNext.Core.RunWatch _watch;
        bool _forgivenRun; int _sweetsAtStart;
        /// When the last run ended (unscaled seconds since start): a retry soon after skips the intro, so a caught kid is
        /// running again within a couple of seconds.
        static float _lastRunEnd = -1000f;
        /// The stage result's progress lines (family goals, the challenge, the season), read by StageResultView.
        internal static readonly List<string> ProgressLines = new List<string>();
        /// Sweets earned in the last finished run (each one a spin of the mood wheel).
        internal static int LastRunSweets;

        internal static bool QuickRestart => Time.realtimeSinceStartup - _lastRunEnd < 120f;

        bool ProgressRun => _e != null && _chase == null && !_replaying;

        /// From OnRunStart: a fresh watcher, and the mood wheel's prizes for this run.
        void ProgressRunStart()
        {
            _watch = new MomNext.Core.RunWatch(); _forgivenRun = false;
            _sweetsAtStart = SweetStore.Jar.Earned;
            if (Bedroom) Bedroom.Enrich = EnrichStats;
            if (!ProgressRun || _daily || _seededRun || !_heroRun) return;   // shared streets keep equal rules
            var jar = SweetStore.Jar; bool used = false;
            if (jar.HeadStarts > 0) { jar.HeadStarts--; MomNext.Core.MoodWheel.ApplyHeadStart(_e); Hud.CueKey("boost_headstart", 2.2f); used = true; }
            if (jar.Forgiven > 0) { jar.Forgiven--; _forgivenRun = true; if (!used) Hud.CueKey("boost_forgiven", 2.2f); used = true; }
            if (used) SweetStore.Save();
        }

        /// Every director event (from StageOnEvent, before anything else looks at it).
        void ProgressOnEvent(string k, string arg)
        {
            if (_watch == null || !ProgressRun) return;
            _watch.Event(k, arg, MomNext.Core.RunWatch.OnRoof(_e));
        }

        /// Every frame of a run (from StageTick).
        void ProgressTick()
        {
            if (_watch == null || !ProgressRun || !_running) return;
            _watch.Sample(_e);
        }

        /// The watcher's numbers on top of the director's, for the family's goals (BedroomView.ApplyRun).
        RunStats EnrichStats(RunStats r)
        {
            if (_watch == null) return r;
            r.SlipperHits = _watch.SlipperHits; r.RoofDodges = _watch.RoofDodges;
            r.CleanCoins = Mathf.Max(r.CleanCoins, _watch.BestCleanCoins);
            return r;
        }

        partial void ProgressAfterRun(bool stage, bool won)
        {
            ProgressLines.Clear(); LastRunSweets = 0;
            _lastRunEnd = Time.realtimeSinceStartup;
            if (!ProgressRun) return;   // play as Mom and replays have none of this
            var lines = new List<string>();
            var jar = SweetStore.Jar;

            // the family's goals: endless already checked them (FinishEndless); a stage checks them here
            if (stage && Bedroom)
            {
                int levelBefore = Bedroom.Book != null ? Bedroom.Book.Level : 0;
                var met = Bedroom.ApplyRun(RunStats.From(_e, _watch));
                if (met.Count > 0) HeroStore.AddGems(met.Count * HeroStore.GemsPerMission);
                if (Bedroom.Book != null && Bedroom.Book.Level > levelBefore) lines.Add(UiText.Format("mission_level_up", _lang, Bedroom.Book.Level));
            }
            if (stage && Bedroom)   // endless writes its own met lines in FinishEndless
                foreach (var m in Bedroom.LastMet)
                    lines.Add(UiText.Format("fam_met", _lang, UiText.Get(m.GiverKey, _lang), UiText.Format(m.Key, _lang, m.Target), m.Reward, m.Sweets));

            // today's restriction challenge
            var ch = MomNext.Core.DailyChallenge.Parse(PlayerPrefs.GetString(MomNext.Core.DailyChallenge.Key, ""));
            int today = Loadout.Today; ch.Roll(today);
            bool wasPaid = ch.Paid; int before = ch.Progress;
            if (ch.Apply(today, _watch, _progress, jar)) lines.Add(UiText.Format("chal_done", _lang, MomNext.Core.DailyChallenge.Coins, MomNext.Core.DailyChallenge.Sweets));
            else if (!wasPaid && ch.Progress > before)
                lines.Add(UiText.Format(MomNext.Core.DailyChallenge.TextKey(ch.Kind), _lang, MomNext.Core.DailyChallenge.Target(ch.Kind)) + " · "
                          + UiText.Format("chal_progress", _lang, ch.Progress, MomNext.Core.DailyChallenge.Target(ch.Kind)));
            PlayerPrefs.SetString(MomNext.Core.DailyChallenge.Key, ch.Serialize());

            // «الماما سامحتك»: the run's coins once more
            if (_forgivenRun && _e.Coins > 0) { _progress.BankedCoins += _e.Coins; lines.Add(UiText.Format("forgiven_paid", _lang, _e.Coins)); }
            _forgivenRun = false;

            // the season: a stage counts towards it too (endless did it in SeasonResult); its outfit is the reward
            if (stage) StageSeason(lines);
            if (_seasonDef != null)
            {
                var sp = MomNext.Core.SeasonProgress.Parse(PlayerPrefs.GetString(MomNext.Core.Seasons.SaveKey(_e.ActiveSeason, System.DateTime.Now), ""));
                if (sp.Claimed && EventOutfits.Grant(this, _e.ActiveSeason))
                {
                    var ev = Wardrobe.EventFor(_e.ActiveSeason);
                    if (ev != null) lines.Add(UiText.Format("ev_got", _lang, UiText.Get(ev.Key, _lang)));
                }
            }

            // the sweets of this run, and the spins they gave
            LastRunSweets = Mathf.Max(0, jar.Earned - _sweetsAtStart);
            if (LastRunSweets > 0) lines.Add(UiText.Format("sweets_run", _lang, LastRunSweets, jar.Sweets));
            SweetStore.Save();
            MenuSaveWallet();

            if (stage) ProgressLines.AddRange(lines);
            else foreach (var l in lines) Hud.AppendResult(l);
        }

        /// The season's goals after a stage (the same rules as an endless run's SeasonResult), into the stage's lines.
        void StageSeason(List<string> lines)
        {
            if (_life) _life.EndRun();
            if (_seasonDef == null || _e == null) return;
            var now = System.DateTime.Now; var key = MomNext.Core.Seasons.SaveKey(_e.ActiveSeason, now);
            var sp = MomNext.Core.SeasonProgress.Parse(PlayerPrefs.GetString(key, ""));
            int got = _e.SeasonTokens * (Monetize.SeasonPass ? 2 : 1);
            int newly = sp.AddRun(_seasonDef, got, _e.DistanceMetres);
            var tok = UiText.Get("token_" + _seasonDef.Token, _lang);
            lines.Add(UiText.Format("season_title", _lang, UiText.Get(_seasonDef.Key, _lang)) + " · " + UiText.Format("season_run_tokens", _lang, got + " " + tok));
            for (int i = 0; i < newly; i++) lines.Add(UiText.Get("season_goal_done", _lang));
            if (sp.CanClaim(_seasonDef))
            {
                sp.Claimed = true; Wallet.AddCoins(_seasonDef.RewardCoins); HeroStore.AddGems(_seasonDef.RewardGems);
                lines.Add(UiText.Get("season_claimed", _lang) + " · " + UiText.Format("season_reward", _lang, _seasonDef.RewardCoins, _seasonDef.RewardGems));
            }
            PlayerPrefs.SetString(key, sp.Serialize()); PlayerPrefs.Save();
        }

        /// From BeginStage, before StartEndless: today's season dresses the stage's street too (deep study #18).
        void StageSeasonSetup()
        {
            if (_e == null) return;
            _e.ActiveSeason = MomNext.Core.Seasons.Current(System.DateTime.Now);
            _seasonDef = MomNext.Core.Seasons.Def(_e.ActiveSeason); _seasonTokensShown = 0;
        }
    }
}
