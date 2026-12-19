using System.Collections;
using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MomNext
{
    /// The campaign's side of the run (Core/Campaign.cs): a stage starts from the world map's card with its own street,
    /// light, length and boosts; the HUD shows the way to the finish line, the coin goal and the garage ride button; the
    /// finish line ends the run with a celebration; the result banks the run's coins once, the first-win coins once, and
    /// the stars (they only ever add up), then counts the daily and weekly goals.
    public sealed partial class HaraGame
    {
        int _stageId; bool _stageHard;
        StageHud _stageHud;
        RideKind _trialRide = RideKind.None;
        int _stageBanked;                                  // the run's coins as banked (the result's double button pays this again)
        static int _pendingStage; static bool _pendingHard; static string[] _pendingBoosts; static bool _openMap;

        internal int StageId => _stageId;
        internal bool StageHard => _stageHard;
        internal bool InStage => _stageId > 0 && _e != null && _chase == null;

        /// From the stage card: the stage, the mode and the boosts the player took (stash items or ad rewards).
        internal void MenuPlayStage(int id, bool hard, string[] boosts)
        {
            if (_e != null || _d != null)
            {   // a run already happened in this scene: start clean
                _pendingStage = id; _pendingHard = hard; _pendingBoosts = boosts;
                ScreenFader.Pending = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }
            BeginStage(id, hard, boosts);
        }

        /// After a scene reload: a stage the result screen asked for (next or retry), or the map to open.
        bool StartPending()
        {
            if (_pendingStage > 0)
            {
                int id = _pendingStage; bool hard = _pendingHard; var b = _pendingBoosts;
                _pendingStage = 0; _pendingBoosts = null;
                BeginStage(id, hard, b);
                return true;
            }
            if (_openMap) { _openMap = false; if (_menu) _menu.OpenMap(); return true; }
            return false;
        }

        void BeginStage(int id, bool hard, string[] boosts)
        {
            if (StoryBeforeStage(id, hard, boosts)) return;   // HaraGame.Story.cs: the chapter's comic panel first; it comes back here when it closes
            var def = CampaignBook.Get(id);
            if (def == null || !CampaignStore.Campaign.IsOpen(id, hard)) { Debug.LogWarning("[MomNext] stage " + id + " is not open"); return; }
            CampaignStore.LoadConfig();
            _stageId = id; _stageHard = hard; _daily = _seededRun = false; _ghost = null; _stageBanked = 0;
            _runSeed = def.Seed(hard);
            _e = new EndlessDirector(new StagePlan(def, hard)) { Girl = Girl, MaxRevives = 1, ReviveGrace = GameConfig.ReviveShieldSeconds }; ResetSurprises();
            _heroRun = true;
            if (_trialModel)
            {
                _trialModel = false; Girl = HeroStore.PlayGirl;
                var hp = HeroStore.Playing;
                if (!(hp != null && HeroModels.Swap(Kid, KidRig, hp.Id))) HeroModels.Restore(Kid, KidRig);
            }
            _e.Girl = Girl;
            ApplyRunHero(HeroStore.Playing);   // round v4: his level and button power (HaraGame.Heroes.cs)
            CastSetup();   // the shop's upgrades and pet (HaraGame.Cast.cs)
            _trialRide = RideKind.None;
            if (boosts != null)
                foreach (var b in boosts)
                {
                    if (b == Stash.RideTrial) _trialRide = TrialRideFor();
                    else _e.StartWith(b);
                }
            if (Weather) Weather.SetTimeOfDay(def.LightFor(hard));
            StageSeasonSetup();   // HaraGame.Progress.cs: today's season dresses the stage too
            StartEndless();
            EnsureStageHud().Begin(_e, def, hard, _lang, StageRideKind());
            var clip = Resources.Load<AudioClip>("Audio/" + def.Music) ?? Resources.Load<AudioClip>("Audio/run-music");
            _music.clip = clip; _music.pitch = hard ? 1.06f : 1f + def.World * .01f; _music.Play();
            string title = UiText.Format("c_stage", _lang, id) + "  " + def.Name(_lang);
            Hud.SetCue(def.Boss ? title + "\n" + UiText.Get("c_boss", _lang) : title, 2.6f);
            Debug.Log("[MomNext] stage " + id + (hard ? " hard" : "") + " metres " + def.Metres(hard) + " goal " + def.CoinGoal);
        }

        /// The vehicle a trial lends: the best one the player doesn't own yet (else the e-scooter).
        static RideKind TrialRideFor()
        {
            var g = CampaignStore.Garage;
            for (int i = Garage.Order.Length - 1; i >= 0; i--) if (!g.Owns(Garage.Order[i])) return Garage.Order[i];
            return RideKind.EScooter;
        }

        RideKind StageRideKind() => _trialRide != RideKind.None ? _trialRide : CampaignStore.Garage.EquippedKind;

        StageHud EnsureStageHud()
        {
            if (_stageHud) return _stageHud;
            var safe = (RectTransform)Hud.StartPanel.transform.parent;
            _stageHud = StageHud.Create(safe);
            _stageHud.OnRide = () =>
            {
                if (_e == null || !_running || _e.GarageRideUsed || _e.Finished) return;
                ChaseRide(StageRideKind());   // round v4: the skateboard is free once, then with a rewarded ad (HaraGame.Chase.cs)
            };
            return _stageHud;
        }

        /// Any run, every frame: the stage HUD follows the run, and endless runs get the garage button too.
        void StageTick(float dt)
        {
            if (_stageHud && _stageHud.Shown) _stageHud.Tick(_e, dt, _running && !_replaying);
            ProgressTick();   // HaraGame.Progress.cs: the run's watcher
            StoryTick();      // HaraGame.Story.cs: the chapter's half-way moment
            MetaTick(dt);     // HaraGame.Meta.cs: the loot over the street and the event multiplier
            ShardsTick(dt);   // HaraGame.Shards.cs: the shard's look on the street and its count in the HUD
        }

        /// The stage's own events (the director fires them; the sound and the cue are here).
        bool StageOnEvent(string k, string arg)
        {
            ProgressOnEvent(k, arg);   // HaraGame.Progress.cs: every event of every run, before anyone handles it
            switch (k)
            {
                case "finish": return true;   // the celebration starts from OnCaughtEndless
                case "garage_ride":
                    Hud.SetCue(UiText.Format("ride_on", _lang, UiText.Get("ride_" + arg, _lang)), 1.6f); Sfx("ride", .9f); Sfx("yay", .5f);
                    if (Fx) Fx.Land(Kid.position, Kid.position.y); CamRig.Shake(.2f);
                    return true;
                case "ride_shield": Sfx("near", .9f); CamRig.Shake(.35f); if (Fx) Fx.Hit(Kid.position, CurrentSpeed); return true;
                case "ride_smash": Sfx("crunch", .9f); CamRig.Shake(.45f); if (Fx) Fx.Hit(Kid.position, CurrentSpeed); return true;
                case "start_shield": Hud.CueKey("hero_shield", 1.4f); Sfx("near", .8f); return true;
            }
            return false;
        }

        /// Reached the finish line: confetti, the kid's victory pose, Mom out of breath, then the result.
        IEnumerator StageWin()
        {
            _running = false; _shown = true;
            if (_stageHud) _stageHud.Finished();
            Hud.SetCue(UiText.Get("c_finish", _lang), 1.8f);
            Sfx("yay", 1f); Buzz(60);
            KidRig.Play(KidRig.Has("Victory") ? "Victory" : KidRig.Has("LookBackLaugh") ? "LookBackLaugh" : "Idle");
            MomRig.Play(MomRig.Has("Tired") ? "Tired" : "Idle");
            if (KidRig.HasClips) KidRig.Anim.speed = 1;
            if (MomRig.HasClips) MomRig.Anim.speed = 1;
            if (Fx) { Fx.Confetti(Kid.position + new Vector3(-1.6f, 0, 3)); Fx.Confetti(Kid.position + new Vector3(1.6f, 0, 3)); }
            float t = 0;
            var cam = CamRig.transform;
            Vector3 from = cam.position; Quaternion rotFrom = cam.rotation;
            while (t < 2.2f)
            {   // the camera swings round in front of the kid
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 1.3f));
                var want = Kid.position + new Vector3(1.4f, 1.5f, 3.6f);
                cam.position = Vector3.Lerp(from, want, k);
                cam.rotation = Quaternion.Slerp(rotFrom, Quaternion.LookRotation(Kid.position + Vector3.up * .9f - want), k);
                KidRig.Tick(Time.deltaTime, 0, 0, false); MomRig.Tick(Time.deltaTime, 0, 0, false);
                if (t > 1.1f && t - Time.deltaTime <= 1.1f && Fx) Fx.Confetti(Kid.position + new Vector3(0, 0, 2.5f), 90);
                yield return null;
            }
            FinishStage(true);
        }

        /// The end of a stage run, won or caught: bank once, record the stars, count the goals, show the result.
        void FinishStage(bool won)
        {
            _shown = true; _running = false;
            CreditRun(true);
            _progress.Record(_e.DistanceMetres, _e.Coins);   // the run's coins go to the wallet, won or lost, once
            _stageBanked = _e.Coins;
            var camp = CampaignStore.Campaign;
            var o = camp.Record(_stageId, _stageHard, won, _e.Coins, _e.Hits);
            if (o.FirstWinCoins > 0) _progress.BankedCoins += o.FirstWinCoins;
            MenuSaveWallet();
            var t = RunTally.From(_e);
            t.StagesWon = won ? 1 : 0;
            t.Stars = StageOutcome.Count(o.NewStars);
            t.ThreeStars = StageOutcome.Count(o.StarsNow) == 3 && StageOutcome.Count(o.StarsBefore) < 3 ? 1 : 0;
            t.HardWon = won && _stageHard ? 1 : 0;
            CountGoals(t);
            if (Weather) Weather.Tick(10f, false, false);
            if (!won) { KidRig.Play("Stumble"); MomRig.Play("Idle"); }
            if (_stageHud) _stageHud.Hide();
            if (_heroHud) _heroHud.Hide();
            AdGate.RunEnded(GetInstanceID());
            ProgressAfterRun(true, won);   // HaraGame.Progress.cs
            AlbumAfterRun(true);           // HaraGame.Album.cs
            MetaAfterRun(true, won);       // HaraGame.Meta.cs
            int runCoins = _e.Coins, runMetres = _e.DistanceMetres;
            if (!StoryAfterStage(o, () => StageResultView.Show(_menu, this, o, runCoins, runMetres)))   // HaraGame.Story.cs: a won chapter's after-panel first
                StageResultView.Show(_menu, this, o, runCoins, runMetres);
            Debug.Log("[MomNext] stage result " + _stageId + (_stageHard ? " hard" : "") + (won ? " won" : " caught") + " coins " + _e.Coins + " hits " + _e.Hits
                      + " stars " + StageOutcome.Count(o.StarsNow) + " first " + o.FirstWinCoins + "\n" + _e.Digest());
        }

        /// Any finished run (stage or endless) moves the daily, weekly and lifetime goals.
        void CountGoals(RunTally t)
        {
            var g = CampaignStore.Goals;
            g.Count(CampaignStore.Today, t);
            g.SetLifetime(GoalKind.Heroes, HeroStore.Book.Owned.Count);
            CampaignStore.Save();
        }

        // ---------- what the result screen does ----------

        /// The double button: the run's coins once more, after a rewarded ad was watched to the end.
        internal void StageDoubleCoins()
        {
            if (_stageBanked <= 0) return;
            Wallet.AddCoins(_stageBanked); _stageBanked = 0;
        }

        internal void StageNext(int id, bool hard) => AdGate.Then(() => { _pendingStage = id; _pendingHard = hard; _pendingBoosts = null; ScreenFader.Pending = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
        internal void StageRetry() { int id = _stageId; bool h = _stageHard; StageNext(id, h); }
        internal void StageToMap() => AdGate.Then(() => { _openMap = true; ScreenFader.Pending = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
    }
}
