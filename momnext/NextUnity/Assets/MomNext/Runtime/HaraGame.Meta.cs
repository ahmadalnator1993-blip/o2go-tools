using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The run's side of the meta features (round v4, Core/Meta*.cs): the surprise boxes, the rare key and this week's event
    /// tokens float over the street (RunLoot) and are taken by running through them in their lane; each event token raises
    /// the run's score multiplier; a chapter played three times without winning starts with a head start (StorySteps). After
    /// the run: stats, run gems, the streak, the pass XP, the event points, the big challenge, the league, the story's step,
    /// and the boxes open on the result screen (MetaViews.BoxOpen).
    public sealed partial class HaraGame
    {
        RunLoot _loot; EventTheme _metaTheme; bool _metaOn;
        int _metaScoreSeen; double _metaScoreFrac;
        readonly Dictionary<LootItem, Transform> _lootViews = new Dictionary<LootItem, Transform>();
        static readonly Dictionary<int, Material> _metaMats = new Dictionary<int, Material>();
        const float LootAhead = 120f, LootHover = .95f;

        /// The surprise boxes the last finished run found and how far it went (for the box popup).
        internal static int LastRunBoxes, LastRunMetres;
        /// The seed of the last endless street (the "beat my score" challenge code), 0 for none.
        internal uint MetaRunSeed => _e != null && !InStage && _chase == null ? _runSeed : 0u;

        bool MetaRunOk => _e != null && _chase == null && !_replaying;

        partial void MetaRunStart()
        {
            MetaClearViews();
            _loot = null; _metaTheme = null; _metaOn = false; _metaScoreFrac = 0;
            if (!MetaRunOk) return;
            _metaOn = true;
            _metaTheme = _daily || _seededRun ? null : WeeklyEvent.Current;   // shared streets keep equal rules (no score multiplier)
            uint seed = MetaRng.Hash(_progress.Runs, Loadout.Today, (int)(_runSeed & 0x7FFFFFFF));
            _loot = RunLoot.Plan(seed, _metaTheme != null);
            _metaScoreSeen = _e.Score;
            if (InStage && !_stageHard)
            {   // the story's steps (#24): three rounds on this chapter and Mom is out of breath
                int cur = CampaignStore.Campaign.Current(false);
                if (MetaStore.Steps.Helped(_stageId, cur))
                {
                    _e.Gap = Mathf.Min(RunRules.MaxGap, _e.Gap + StorySteps.HeadStartGap);
                    StartCoroutine(MetaCueLater(UiText.Get("me_cue_helped", _lang), 3.2f));
                }
            }
            else if (_metaTheme != null && !InStage)
                StartCoroutine(MetaCueLater(UiText.Format("me_cue_event", _lang, UiText.Get(_metaTheme.Key, _lang), UiText.Get(_metaTheme.TokenKey, _lang)), 4.5f));
        }

        IEnumerator MetaCueLater(string text, float after)
        {
            float t = 0;
            while (t < after) { t += Time.deltaTime; yield return null; }
            if (_running && _metaOn) Hud.SetCue(text, 2.4f);
        }

        partial void MetaTick(float dt)
        {
            if (!_metaOn || _loot == null || _e == null || _replaying || _chase != null) return;
            if (_running && !_e.Finished)
            {
                var got = _loot.Step(_e.Distance, _e.Runner.Lane, _e.Power == PowerKind.Shawarma);
                for (int i = 0; i < got.Count; i++) MetaTake(got[i]);
                if (_metaTheme != null)
                {   // the event multiplier: the part of the score earned since last frame, times (multiplier - 1), added on top
                    int s = _e.Score;
                    if (s > _metaScoreSeen)
                    {
                        float mul = WeeklyEvent.Multiplier(_loot.TokensTaken, _metaTheme);
                        _metaScoreFrac += (s - _metaScoreSeen) * (double)(mul - 1f);
                        int add = (int)_metaScoreFrac;
                        if (add > 0) { _metaScoreFrac -= add; _e.Score += add; }
                    }
                    _metaScoreSeen = _e.Score;
                }
            }
            MetaSyncViews();
        }

        void MetaTake(LootItem it)
        {
            if (_lootViews.TryGetValue(it, out var v) && v) v.gameObject.SetActive(false);
            switch (it.Kind)
            {
                case LootKind.Box:
                    Hud.CueKey("me_cue_box", 1.6f); Sfx("pick", .9f);
                    if (Fx) Fx.Confetti(Kid.position + new Vector3(0, 1.2f, 1.5f), 30);
                    break;
                case LootKind.Key:
                    {
                        var bag = MetaStore.Bag; bag.AddKeys(1); MetaStore.SaveBag();
                        MetaStore.Stats.Keys++; MetaStore.SaveStats();
                        Hud.SetCue(UiText.Format("me_cue_key", _lang, Mathf.Min(bag.Keys, MetaBag.KeysPerChest), MetaBag.KeysPerChest), 2.2f);
                        Sfx("yay", .8f);
                        if (Fx) Fx.Confetti(Kid.position + new Vector3(0, 1.2f, 1.5f), 60);
                        break;
                    }
                default:
                    if (_metaTheme == null) break;
                    float mul = WeeklyEvent.Multiplier(_loot.TokensTaken, _metaTheme);
                    Hud.SetCue(UiText.Format("me_cue_token", _lang, UiText.Get(_metaTheme.TokenKey, _lang), mul.ToString("0.0", CultureInfo.InvariantCulture)), 1.3f);
                    Sfx("pick", .6f);
                    break;
            }
        }

        // ---------- the loot over the street ----------

        void MetaSyncViews()
        {
            if (_loot == null || _e == null) return;
            var plan = _e.Plan; double d = _e.Distance; float t = Time.time;
            foreach (var it in _loot.Items)
            {
                bool live = !it.Taken && !it.Missed && it.Metre - d < LootAhead && it.Metre - d > -3;
                _lootViews.TryGetValue(it, out var v);
                if (!live) { if (v) v.gameObject.SetActive(false); continue; }
                if (v == null) { v = MetaBuild(it); _lootViews[it] = v; }
                if (!v.gameObject.activeSelf) v.gameObject.SetActive(true);
                float bob = Mathf.Sin(t * 3f + (float)it.Metre) * .12f;
                v.position = new Vector3(RunRules.LaneX(it.Lane), plan.VisualHeightAt(it.Metre) + LootHover + bob, _zBase + (float)it.Metre);
                v.rotation = Quaternion.Euler(0, t * (it.Kind == LootKind.Key ? 140f : 70f) + (float)it.Metre * 10f, it.Kind == LootKind.Key ? 20f : 0);
            }
        }

        void MetaClearViews()
        {
            foreach (var kv in _lootViews) if (kv.Value) Destroy(kv.Value.gameObject);
            _lootViews.Clear();
        }

        static Material MetaMat(Color c)
        {
            int key = ((int)(c.r * 255) << 16) ^ ((int)(c.g * 255) << 8) ^ (int)(c.b * 255);
            if (_metaMats.TryGetValue(key, out var m) && m) return m;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            m = sh ? new Material(sh) { color = c } : null;
            if (m != null && m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return _metaMats[key] = m;
        }

        static Transform MetaPart(Transform parent, PrimitiveType p, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(p); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var r = g.GetComponent<MeshRenderer>();
            var m = MetaMat(c); if (m) r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// A gift box with a ribbon, a gold key, or the week's token (a big disc in the theme's colour).
        Transform MetaBuild(LootItem it)
        {
            var root = new GameObject("Loot_" + it.Kind).transform;
            switch (it.Kind)
            {
                case LootKind.Box:
                    {
                        var body = new Color(.62f, .36f, .95f); var ribbon = new Color(1f, .82f, .2f);
                        MetaPart(root, PrimitiveType.Cube, Vector3.zero, new Vector3(.62f, .55f, .62f), body);
                        MetaPart(root, PrimitiveType.Cube, new Vector3(0, .3f, 0), new Vector3(.7f, .12f, .7f), new Color(.5f, .26f, .82f));
                        MetaPart(root, PrimitiveType.Cube, new Vector3(0, .02f, 0), new Vector3(.66f, .6f, .12f), ribbon);
                        MetaPart(root, PrimitiveType.Cube, new Vector3(0, .02f, 0), new Vector3(.12f, .6f, .66f), ribbon);
                        MetaPart(root, PrimitiveType.Sphere, new Vector3(-.1f, .42f, 0), new Vector3(.2f, .14f, .14f), ribbon);
                        MetaPart(root, PrimitiveType.Sphere, new Vector3(.1f, .42f, 0), new Vector3(.2f, .14f, .14f), ribbon);
                        break;
                    }
                case LootKind.Key:
                    {
                        var gold = new Color(1f, .8f, .18f);
                        MetaPart(root, PrimitiveType.Cylinder, new Vector3(0, .26f, 0), new Vector3(.38f, .05f, .38f), gold, new Vector3(90, 0, 0));
                        MetaPart(root, PrimitiveType.Cylinder, new Vector3(0, .26f, -.01f), new Vector3(.18f, .06f, .18f), new Color(.55f, .38f, .08f), new Vector3(90, 0, 0));
                        MetaPart(root, PrimitiveType.Cube, new Vector3(0, -.12f, 0), new Vector3(.08f, .5f, .08f), gold);
                        MetaPart(root, PrimitiveType.Cube, new Vector3(.09f, -.3f, 0), new Vector3(.14f, .07f, .08f), gold);
                        MetaPart(root, PrimitiveType.Cube, new Vector3(.07f, -.18f, 0), new Vector3(.1f, .06f, .08f), gold);
                        break;
                    }
                default:
                    {
                        var c = MetaTokenColour(_metaTheme);
                        MetaPart(root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.55f, .04f, .55f), c, new Vector3(90, 0, 0));
                        MetaPart(root, PrimitiveType.Cylinder, new Vector3(0, 0, -.03f), new Vector3(.36f, .045f, .36f), Color.white, new Vector3(90, 0, 0));
                        MetaPart(root, PrimitiveType.Sphere, new Vector3(0, 0, -.06f), new Vector3(.18f, .18f, .06f), c);
                        break;
                    }
            }
            return root;
        }

        static Color MetaTokenColour(EventTheme t)
        {
            switch (t != null ? t.Id : "")
            {
                case "cats": return new Color(.35f, .7f, 1f);
                case "football": return new Color(.25f, .8f, .35f);
                case "wedding": return new Color(1f, .4f, .6f);
                case "rain": return new Color(.4f, .55f, 1f);
                case "market": return new Color(1f, .3f, .25f);
                default: return new Color(1f, .6f, .2f);
            }
        }

        // ---------- after the run ----------

        partial void MetaAfterRun(bool stage, bool won)
        {
            LastRunBoxes = 0; LastRunMetres = 0;
            MetaClearViews();
            if (!MetaRunOk || !_metaOn || _loot == null) { _metaOn = false; return; }
            _metaOn = false;
            var lines = new List<string>();
            var r = RunSummary.From(_e, stage, won);
            int today = Loadout.Today, week = WeeklyLadder.ThisWeek();
            var stats = MetaStore.Stats; stats.Add(r, today);

            // gems a run earns by its distance (#29)
            int gems = RunGems.For(r.Metres);
            if (gems > 0) { Wallet.AddGems(gems); lines.Add(UiText.Format("me_res_gems", _lang, gems)); }

            // the streak (#34): the first finished run of the day counts it and pays the day's prize
            var k = MetaStore.Streak;
            if (k.Play(today))
            {
                var p = PlayStreak.ForDay(k.Count); MetaStore.Grant(p);
                lines.Add(UiText.Format("me_res_streak", _lang, k.Count, MetaText.Prize(p, _lang)));
            }
            MetaStore.SaveStreak();

            // the pass (#31) and the week's event (#32), on one line
            var pass = MetaStore.Pass; pass.Roll(HaraPass.IdOf(System.DateTime.UtcNow));
            int xp = HaraPass.RunXp(r), up = pass.Add(xp);
            string passLine = UiText.Format("me_res_pass", _lang, pass.Tier, HaraPass.Tiers, xp);
            MetaStore.SavePass();
            if (_metaTheme != null)
            {
                var ev = MetaStore.Event;
                float mul = WeeklyEvent.Multiplier(_loot.TokensTaken, _metaTheme);
                int pts = WeeklyEvent.RunPoints(r, _loot.TokensTaken, mul);
                var reached = ev.Add(week, pts);
                passLine += "  ·  " + UiText.Format("me_res_event", _lang, UiText.Get(_metaTheme.Key, _lang), pts, mul.ToString("0.0", CultureInfo.InvariantCulture));
                lines.Add(passLine);
                foreach (var gi in reached) { MetaStore.Grant(WeeklyEvent.Prizes[gi]); lines.Add(UiText.Format("me_res_event_goal", _lang, MetaText.Prize(WeeklyEvent.Prizes[gi], _lang))); }
                MetaStore.SaveEvent();
            }
            else lines.Add(passLine);
            if (up > 0) lines.Add(UiText.Get("me_res_pass_up", _lang));

            // the big challenge (#33): after ProgressAfterRun saved today's small one
            var small = DailyChallenge.Parse(PlayerPrefs.GetString(DailyChallenge.Key, "")); small.Roll(today);
            var big = MetaStore.Big; bool wasFull = big.Day == today && big.Full; big.Add(today, r);
            if (big.Pay(today, small.Paid)) { MetaStore.Grant(BigDaily.Reward); lines.Add(UiText.Format("me_res_big", _lang, MetaText.Prize(BigDaily.Reward, _lang))); }
            else if (big.Full && !big.Paid && !small.Paid && !wasFull) lines.Add(UiText.Get("me_res_big_wait", _lang));
            MetaStore.SaveBig();

            // the league (#36): the weekly legends already took this endless run (FinishEndless)
            if (!stage)
            {
                var lad = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, "")); lad.Roll(week);
                var lg = MetaStore.League;
                if (lg.Observe(week, lad.Beaten, out var lp, out var mv)) lines.Add(MetaViews.LeagueLine(lg, mv, lp, _lang, true));
                MetaStore.SaveLeague();
            }

            // the story's step (#24): a round that did not win a chapter moves the current one on a step
            var camp = CampaignStore.Campaign; int cur = camp.Current(false);
            if (!(stage && won && !_stageHard) && cur >= 1 && !camp.Won(cur, false) && StoryStore.PrologueSeen)
            {
                var st = MetaStore.Steps;
                if (st.Add(cur))
                {
                    lines.Add(st.Steps >= StorySteps.Max ? UiText.Format("me_res_step_full", _lang, cur) : UiText.Format("me_res_step", _lang, cur, st.Steps, StorySteps.Max));
                    MetaStore.SaveSteps();
                }
            }

            // the keys (#28)
            var bag = MetaStore.Bag;
            if (_loot.KeysTaken > 0) lines.Add(bag.CanOpenChest ? UiText.Get("me_res_chest_ready", _lang) : UiText.Format("me_res_key", _lang, bag.Keys, MetaBag.KeysPerChest));

            MetaStore.SaveStats();
            LastRunBoxes = _loot.BoxesTaken; LastRunMetres = r.Metres;
            if (stage) ProgressLines.AddRange(lines);
            else foreach (var l in lines) Hud.AppendResult(l);
            if (LastRunBoxes > 0 && _menu != null && !CaptureDriver.Capturing) StartCoroutine(MetaBoxesLater(LastRunBoxes, LastRunMetres));
        }

        /// The surprise boxes (#27) open over the result screen, a moment after it shows.
        IEnumerator MetaBoxesLater(int boxes, int metres)
        {
            float t = 0;
            while (t < 1.1f) { t += Time.unscaledDeltaTime; yield return null; }
            if (_menu != null && !_running) _menu.Push(MetaViews.BoxOpen(_menu, boxes, metres));
        }

        // ---------- for the capture driver ----------

        /// The in-run loot: a box, a key and a token in front of the kid (call during an endless capture run).
        public void MetaLootForCapture()
        {
            if (_e == null) return;
            _metaOn = true; _metaTheme = WeeklyEvent.Current;
            _loot = new RunLoot();
            double d = _e.Distance;
            _loot.Items.Add(new LootItem { Kind = LootKind.Box, Metre = d + 9, Lane = 1 });
            _loot.Items.Add(new LootItem { Kind = LootKind.Key, Metre = d + 14, Lane = 0 });
            _loot.Items.Add(new LootItem { Kind = LootKind.Token, Metre = d + 12, Lane = 2 });
            MetaSyncViews();
        }

        /// The box popup over whatever is on screen.
        public void MetaBoxesForCapture(int boxes = 2) { if (_menu != null) _menu.Push(MetaViews.BoxOpen(_menu, boxes, 900)); }
    }
}
