using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v4, the live street (Core/EndlessDirector.Live.cs): Ahmad, 19 Dec: «خلي الحواجز أذكى... بائع خضار ماشي، سيارة
    /// قاطعة... ودائما الحواجز تحتيها خلي في كوين أو في جائزة»; fifty list 1-11 and 23.
    public class LiveTests
    {
        static readonly string[] Every = LiveKinds.All.Concat(new[] { LiveKinds.Bus }).Concat(LiveKinds.Movers).ToArray();
        static bool Opens(string k) => k == LiveKinds.CarIn || k == LiveKinds.HouseDoor || k == LiveKinds.Wash || k == LiveKinds.Shutter || k == LiveKinds.Barrier || k == MoveKinds.Door;

        static EndlessPlanner Endless(uint seed, double until = 240) { var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(until); return p; }
        static EndlessPlanner Stage(int id, bool hard = false) { var p = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), hard)); p.PlanUntil(400); return p; }

        // ---------------------------------------------------------------- the motion

        [Test] public void Every_Live_Thing_Is_In_Its_Lane_From_A_Second_Before_It_Reaches_The_Kid()
        {
            foreach (var k in Every)
                foreach (var mv in new[] { k, LiveKinds.WithSide(k, -1), LiveKinds.WithSide(k, 1) })
                    for (int lane = 0; lane < 3; lane++)
                        for (int id = 0; id < 8; id++)
                            for (double t = -0.3; t <= LiveMotion.Settle + 1e-9; t += 0.01)
                            {
                                var p = LiveMotion.Pose(mv, lane, id, t);
                                Assert.AreEqual(0, p.X, 1e-4, $"{mv} lane {lane} at {t:0.00} s: across");
                                Assert.AreEqual(0, p.Z, 1e-4, $"{mv} lane {lane} at {t:0.00} s: along");
                                Assert.AreEqual(0, p.Y, 1e-4, $"{mv} at {t:0.00} s: up");
                                Assert.AreEqual(Opens(k) ? 1f : 0f, p.Open, 1e-4, $"{mv} at {t:0.00} s: open");
                                Assert.AreEqual(0, p.Arrow, $"{mv} at {t:0.00} s: no arrow once it is in place");
                            }
            Assert.GreaterOrEqual(LiveMotion.Settle, 0.35f + 2 * RunRules.LaneChangeTime * 1.6f, "time to see it and change two lanes");
        }

        [Test] public void They_Really_Move_Before_That_And_Never_Jump()
        {
            var info = new List<string>();
            foreach (var k in Every)
                for (int lane = 0; lane < 3; lane++)
                {
                    double moved = 0, maxStep = 0; var last = LiveMotion.Pose(k, lane, 3, 6.0);
                    for (double t = 6.0; t >= 0; t -= 0.002)
                    {
                        var p = LiveMotion.Pose(k, lane, 3, t);
                        double step = Math.Abs(p.X - last.X) + Math.Abs(p.Z - last.Z) + Math.Abs(p.Y - last.Y) + Math.Abs(p.Open - last.Open);
                        maxStep = Math.Max(maxStep, step); moved += step; last = p;
                    }
                    if (lane == 0) info.Add($"{k}: {moved:0.0}");
                    if (k == LiveKinds.TwoWay) continue;   // the stall stands still: it is live by its two ways through
                    Assert.Greater(moved, 0.8, $"{k} lane {lane}: it moves (or opens) on its way in");
                    Assert.Less(maxStep, 0.15, $"{k} lane {lane}: no jump in its picture");
                }
            TestContext.WriteLine("movement over the last 6 s: " + string.Join(", ", info));
            // the barrier bobs up and down before it comes down for good
            var opens = Enumerable.Range(0, 300).Select(i => LiveMotion.Pose(LiveKinds.Barrier, 1, 0, 3 + i * 0.01).Open).ToList();
            Assert.Less(opens.Min(), 0.2f); Assert.Greater(opens.Max(), 0.8f);
        }

        [Test] public void Each_Warns_First_And_The_Seller_Shows_His_Arrow_The_Way_He_Steers()
        {
            foreach (var k in Every)
            {
                float tell = LiveMotion.TellAt(k);
                Assert.GreaterOrEqual(tell, LiveMotion.Settle + 1.2f, k + ": the warning comes well before it is in place");
                Assert.IsTrue(LiveMotion.Pose(k, 0, 0, tell - 0.01).Tell, k);
                Assert.IsFalse(LiveMotion.Pose(k, 0, 0, tell + 0.01).Tell, k);
            }
            var a = LiveMotion.Pose(LiveKinds.WithSide(LiveKinds.Seller, -1), 1, 0, 2.0);   // starts in lane 0, steers right into lane 1
            Assert.AreEqual(1, a.Arrow); Assert.Less(a.X, -0.5f);
            var b = LiveMotion.Pose(LiveKinds.WithSide(LiveKinds.Seller, 1), 1, 0, 2.0);
            Assert.AreEqual(-1, b.Arrow); Assert.Greater(b.X, 0.5f);
            Assert.AreEqual(-1.9f, LiveMotion.Pose(LiveKinds.WithSide(LiveKinds.Seller, -1), 1, 0, 3.0).X, 1e-3, "a whole lane over before he steers");
        }

        [Test] public void Kinds_Answers_And_Sides()
        {
            Assert.AreEqual("seller", LiveKinds.Base("seller_l", out int d)); Assert.AreEqual(-1, d);
            Assert.AreEqual("carcross", LiveKinds.Base("carcross_r", out d)); Assert.AreEqual(1, d);
            Assert.AreEqual(HazType.Box, LiveKinds.Type(LiveKinds.Ball));
            Assert.AreEqual(HazType.Puddle, LiveKinds.Type(LiveKinds.Wash));
            Assert.AreEqual(HazType.Rug, LiveKinds.Type(LiveKinds.TwoWay));
            Assert.AreEqual(HazType.Wall, LiveKinds.Type("seller_r"));
            Assert.IsTrue(LiveKinds.Is("seller_l")); Assert.IsTrue(LiveKinds.Moving(MoveKinds.Roll)); Assert.IsFalse(LiveKinds.Is(MoveKinds.Cart));
        }

        // ---------------------------------------------------------------- the plan

        [Test] public void The_Live_Street_Comes_At_Its_Rate_And_Never_Into_A_Parked_Lane()
        {
            var counts = new Dictionary<string, int>(); double time = 0; int n = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var p = Endless(seed, 200);
                foreach (var s in p.Sections.Where(s => s.Intensity == Intensity.Intense && (s.Kind == SectionKind.Parking || s.Kind == SectionKind.Straight || s.Kind == SectionKind.Bend) && s.T1 < 190 && s.M0 > EndlessPlanner.LiveFromMetres))
                {
                    time += s.T1 - s.T0;
                    n += p.LiveRows.Count(r => r.Section == s.Index);
                }
                foreach (var r in p.LiveRows)
                {
                    string k = LiveKinds.Base(r.Move, out int dir);
                    counts[k] = counts.TryGetValue(k, out var c) ? c + 1 : 1;
                    Assert.IsTrue(r.Row.Lanes[r.MoveLane].HasValue, "the live thing is in its own row");
                    if (k != LiveKinds.Bus) Assert.AreEqual(LiveKinds.Type(k), r.Row.Lanes[r.MoveLane].Value, k);
                    Assert.IsFalse(r.Covered[r.MoveLane], $"seed {seed}: {k} at {r.T:0.0} s into a parked lane");
                    if (LiveKinds.Side(k)) Assert.AreNotEqual(1, r.MoveLane, k + " belongs to the houses: outside lanes only");
                    if (k != LiveKinds.Bus && !Enumerable.Range(0, 3).Any(l => !r.Covered[l] && !r.Row.Lanes[l].HasValue))
                        Assert.AreNotEqual(HazType.Wall, r.Row.Lanes[r.MoveLane], $"seed {seed}: {k} at {r.T:0.0} s: the only street lane is jumped or ducked, never closed");
                    if (k == LiveKinds.Seller)
                    {   // he starts in a lane the row leaves free, next to his own
                        int from = r.MoveLane + dir;
                        Assert.AreEqual(1, Math.Abs(dir)); Assert.IsTrue(from >= 0 && from <= 2);
                        Assert.IsFalse(r.Row.Lanes[from].HasValue, "his first lane looks free"); Assert.IsFalse(r.Covered[from]);
                    }
                    if (k == LiveKinds.Car)
                    {   // across two lanes side by side, the third free
                        Assert.AreEqual(HazType.Wall, r.Row.Lanes[r.MoveLane + 1]);
                        Assert.AreEqual(1, Math.Abs(dir));
                    }
                }
            }
            double rate = n * 10 / Math.Max(1, time);
            TestContext.WriteLine($"live rows per 10 s of street: {rate:0.00}; " + string.Join(", ", counts.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)));
            Assert.Greater(rate, 0.6, "live things on every street");
            foreach (var k in LiveKinds.All) if (k != LiveKinds.Car) Assert.IsTrue(counts.ContainsKey(k), k + " is on the street in 20 runs");
            Assert.IsTrue(counts.ContainsKey(LiveKinds.Car) || counts.ContainsKey(LiveKinds.CarIn), "a car crossing or turning in");   // across two lanes only where all three are open
        }

        [Test] public void Each_District_Has_Its_Own_Live_Things_Every_500_Metres()
        {
            Assert.AreEqual(0, LiveDistricts.At(0)); Assert.AreEqual(0, LiveDistricts.At(499.9)); Assert.AreEqual(1, LiveDistricts.At(500)); Assert.AreEqual(0, LiveDistricts.At(3000));
            Assert.AreEqual((float)LiveDistricts.Metres, EndlessDirector.StageMetres, "the banner and the paint change where the district does");
            for (int d = 0; d < LiveDistricts.Count; d++)
            {
                Assert.IsTrue(UiText.Has(LiveDistricts.NameKey(d), Lang.Ar) && UiText.Has(LiveDistricts.TipKey(d), Lang.Tr), "district " + d);
                for (int e = d + 1; e < LiveDistricts.Count; e++) Assert.AreNotEqual(LiveDistricts.Kinds(d)[0], LiveDistricts.Kinds(e)[0], $"districts {d} and {e} lead with different things");
            }
            int wrong = 0, all = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var p = Endless(seed, 240);
                foreach (var r in p.LiveRows)
                {
                    var k = LiveKinds.Base(r.Move); if (k == LiveKinds.Bus) continue;
                    all++; if (!LiveDistricts.Kinds(LiveDistricts.At(r.M)).Contains(k) && k != LiveKinds.Ball) wrong++;
                }
            }
            Assert.Greater(all, 50); Assert.AreEqual(0, wrong, "each live thing comes from its own district's mix");
            // a stage's district is its world's own
            Assert.AreEqual(0, LiveDistricts.ForStage(1)); Assert.AreEqual(2, LiveDistricts.ForStage(7)); Assert.AreEqual(1, LiveDistricts.ForStage(30));
            var log = new List<string>(); var d1 = new EndlessDirector(5) { Invulnerable = true }; var bot = new Bot();
            while (d1.Clock < 80) { bot.Drive(d1); d1.Update(1f / 60f); log.AddRange(d1.Events); d1.Events.Clear(); }
            Assert.IsTrue(log.Any(e => e.StartsWith("district:", StringComparison.Ordinal)), "the district's tip comes when the kid runs into it");
        }

        [Test] public void Coins_Under_The_Things_You_Slide_Under()
        {
            int lanes = 0, under = 0;
            var info = new List<string>();
            void Look(EndlessPlanner p, string name)
            {
                lanes += p.SlideLanes; under += p.UnderCoinLanes;
                info.Add($"{name}: {p.UnderCoinLanes}/{p.SlideLanes}");
                // the coins sit right under it, in its lane
                foreach (var r in p.Rows.Where(r => r.Height <= 0 && !r.AllLanes))
                    for (int l = 0; l < 3; l++)
                        if (r.Row.Lanes[l] == HazType.Rug && p.Pickups.Any(c => c.Lane == l && Math.Abs(c.T - r.T) < 1e-9 && EndlessPlanner.IsUnder(c.Y)))
                            Assert.IsFalse(r.Covered[l], name + ": coins under a rug in a parked lane");
            }
            for (uint seed = 1; seed <= 10; seed++) Look(Endless(seed, 200), "endless " + seed);
            foreach (int id in new[] { 1, 5, 9, 14, 20, 27, 30 }) Look(Stage(id), "stage " + id);
            TestContext.WriteLine("slide-unders with coins under them: " + string.Join(", ", info));
            Assert.GreaterOrEqual(under, 0.6 * lanes, "most slide-unders carry a coin line, so sliding is tempting");
            var e = Endless(3, 200);
            Assert.IsTrue(e.Pickups.Any(c => c.Y == EndlessPlanner.TwoWayCoinY), "the two-way stall has coins up on its table");
        }

        [Test] public void Only_The_Kid_Who_Slides_Under_Gets_Its_Coins()
        {
            int slider = 0, upright = 0, missed = 0;
            for (uint seed = 1; seed <= 6; seed++)
                foreach (bool slide in new[] { true, false })
                {
                    var d = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, RidesOn = false, MischiefOn = false };
                    var bot = new Bot { NeverJumpOrSlide = !slide };
                    bot.PlayEndless(d, 90);
                    if (slide) slider += d.Coins; else { upright += d.Coins; missed += d.UnderMissed; }
                }
            TestContext.WriteLine($"coins in 6 x 90 s: sliding {slider}, never sliding {upright} ({missed} under-coins knocked away)");
            Assert.Greater(missed, 0); Assert.Greater(slider, upright);
        }

        [Test] public void The_Two_Way_Stall_Lets_Him_Slide_Under_Or_Jump_Onto_It()
        {
            int tops = 0, slides = 0;
            for (uint seed = 1; seed <= 30 && (tops == 0 || slides == 0); seed++)
            {
                foreach (bool jump in new[] { true, false })
                {
                    var d = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, RidesOn = false, MischiefOn = false };
                    var bot = new Bot();
                    while (d.Clock < 150 && !d.Finished)
                    {
                        var st = d.Hazards.FirstOrDefault(h => !h.Resolved && h.Move == LiveKinds.TwoWay && h.Lane == d.Runner.Lane && h.Dist / d.Speed < 0.3f);
                        if (st != null && jump) { if (!d.Runner.Airborne) d.Input(Act.Jump); }
                        else bot.Drive(d);
                        d.Update(1f / 60f); d.Events.Clear();
                    }
                    if (jump) tops += d.StallTops; else slides += d.LiveCleared;
                }
            }
            Assert.Greater(tops, 0, "jumped up onto the stall's table");
            Assert.Greater(slides, 0, "slid under (or dodged) the live things");
        }

        [Test] public void The_Soapy_Step_Slips_Him_And_His_Legs_Are_Heavy_For_A_Second()
        {
            for (uint seed = 1; seed <= 60; seed++)
            {
                var p = Endless(seed, 200);
                var w = p.LiveRows.FirstOrDefault(r => r.Move == LiveKinds.Wash && r.T > 20);
                if (w == null) continue;
                var d = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, RidesOn = false, MischiefOn = false };
                var bot = new Bot(); float lt0 = d.Runner.LaneTimeS; bool heavy = false;
                while (d.Clock < w.T + 2.5)
                {
                    if (d.Clock > w.T - 1.6) { if (d.Runner.Lane != w.MoveLane && d.Ticks % 10 == 0) d.Input(w.MoveLane > d.Runner.Lane ? Act.Right : Act.Left); }   // walks onto it
                    else bot.Drive(d);
                    d.Update(1f / 60f); d.Events.Clear();
                    if (d.Heavy > 0) { heavy = true; Assert.AreEqual(lt0 * EndlessDirector.HeavyMul, d.Runner.LaneTimeS, 1e-4); }
                }
                if (d.SoapSlips == 0) continue;   // something else knocked him off his way
                Assert.IsTrue(heavy, "heavy legs after the slip");
                Assert.AreEqual(lt0, d.Runner.LaneTimeS, 1e-5, "and light again after a second");
                return;
            }
            Assert.Fail("no soapy step met in 60 runs");
        }

        [Test] public void The_Secret_Alley_Pays_The_Kid_Who_Jumps_At_It()
        {
            int planned = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var p = Endless(seed, 300); planned += p.Secrets.Count;
                for (int k = 0; k < p.Secrets.Count; k++)
                {
                    var s = p.Secrets[k];
                    Assert.AreNotEqual(1, s.Lane, "a side alley opens off an outside lane");
                    if (k > 0) Assert.GreaterOrEqual(s.T - p.Secrets[k - 1].T, 30, "now and then, not all the time");
                    Assert.IsFalse(p.Rows.Any(r => Math.Abs(r.T - s.T) < 0.6 && (r.AllLanes || r.Row.Lanes[s.Lane].HasValue)), "nothing else at its gap");
                }
            }
            Assert.Greater(planned, 20, "about one every 40 s");
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, RidesOn = false, MischiefOn = false };
                var bot = new Bot(); float gapBefore = 0;
                while (d.Clock < 120 && d.SecretsTaken == 0)
                {
                    var s = d.NextSecret;
                    if (s != null && s.T - d.Clock < 1.4 && s.T - d.Clock > 0)
                    {
                        if (d.Runner.Lane != s.Lane) { if (d.Ticks % 12 == 0) d.Input(s.Lane > d.Runner.Lane ? Act.Right : Act.Left); }
                        else if (s.T - d.Clock < 0.22 && !d.Runner.Airborne) d.Input(Act.Jump);
                        if (d.Gap > 80) d.Gap = 80;
                        gapBefore = d.Gap;
                    }
                    else bot.Drive(d);
                    d.Update(1f / 60f); d.Events.Clear();
                }
                if (d.SecretsTaken == 0) continue;
                Assert.Greater(d.Gap, gapBefore + EndlessDirector.SecretGap - 2, "Mom has to go the long way round");
                return;
            }
            Assert.Fail("never got through a secret alley");
        }

        [Test] public void The_Narrow_Alley_Leaves_One_Lane_For_A_Few_Seconds()
        {
            int alleys = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var p = Endless(seed, 240);
                foreach (var al in p.AlleySpans)
                {
                    alleys++; int open = (int)al[2];
                    Assert.GreaterOrEqual(al[1] - al[0], 2.0, "a few seconds");
                    var rows = p.Rows.Where(r => r.Tag == "alley" && r.T >= al[0] - 1e-9 && r.T <= al[1] + 1e-9).ToList();
                    Assert.GreaterOrEqual(rows.Count, 3, $"seed {seed}: the alley at {al[0]:0.0} s lost its walls");
                    foreach (var r in rows)
                        for (int l = 0; l < 3; l++) Assert.AreEqual(l != open, r.Row.Lanes[l] == HazType.Wall, $"seed {seed}: alley row {r.Row}");
                    Assert.IsFalse(p.Runs.Any(x => x.Lane == open && x.WayT < al[1] && x.EndT > al[0]), "no parked run in its one lane");
                    Assert.IsTrue(p.Pickups.Any(c => c.Lane == open && c.T > al[0] && c.T < al[1]), "coins along it");
                }
            }
            TestContext.WriteLine($"narrow alleys in 20 runs of 240 s: {alleys}");
            Assert.Greater(alleys, 8);
        }

        [Test] public void Buses_Pull_Out_Of_Their_Stops_Cylinders_Roll_Off_The_Lorry_And_The_Rhythm_Chain()
        {
            int stops = 0, rolls = 0, rhythm = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var p = Endless(seed, 240);
                stops += p.Rows.Count(r => r.Move == LiveKinds.Bus && r.Row.Lanes[r.MoveLane] == HazType.Ramp && r.MoveLane != 1);
                Assert.IsFalse(p.Rows.Any(r => r.Move == LiveKinds.Bus && r.MoveLane == 1), "a bus stop is on the pavement side");
                rolls += p.Rows.Count(r => r.Tag == "cylinders" && r.Move == MoveKinds.Roll);
                rhythm += p.RhythmChains + (p.PatternCount.TryGetValue(Street.Pattern.Gate, out var g) ? g : 0);   // jump, duck, jump: across the street or in one lane
                foreach (var r in p.Rows.Where(r => r.Tag == "rhythm")) Assert.IsTrue(r.Row.Lanes.Any(x => x.HasValue) && r.Row.Lanes.All(x => !x.HasValue || x == HazType.Box || x == HazType.Rug));
            }
            TestContext.WriteLine($"20 runs: {stops} buses at their stops, {rolls} cylinders off the lorry, {rhythm} rhythm chains");
            Assert.Greater(stops, 5); Assert.Greater(rhythm, 0);
            Assert.Greater(rolls, 0);
            for (int id = 1; id < 11; id++) Assert.IsFalse(Stage(id).Rows.Any(r => r.Tag == "cylinders" && r.Move == MoveKinds.Roll), "no cylinder rolls off the lorry before it mixes: stage " + id);
        }

        [Test] public void Stages_Bring_The_Live_Street_In_Gently()
        {
            Assert.IsEmpty(Stage(1).LiveRows, "stage 1 is the street as it was");
            int with = 0;
            for (int id = 2; id <= 30; id++)
            {
                var p = Stage(id);
                foreach (var r in p.LiveRows) Assert.GreaterOrEqual(id, LiveKinds.From(r.Move), $"stage {id}: {r.Move} too early");
                if (id >= 4 && p.LiveRows.Any(r => r.Move != LiveKinds.Bus)) with++;
            }
            Assert.GreaterOrEqual(with, 20, "most stages from 4 on have live things");
        }

        [Test] public void Report_What_The_Live_Street_Plans()
        {
            for (uint seed = 1; seed <= 4; seed++)
            {
                var p = Endless(seed, 240);
                int walls = 0, wallsOpen = 0, moved = 0; var mv = new Dictionary<string, int>();
                foreach (var r in p.Rows.Where(r => r.Height <= 0 && r.Length <= 0 && !r.AllLanes && r.M > 150))
                {
                    if (!r.Row.Lanes.Contains(HazType.Wall)) continue;
                    walls++;
                    if (Enumerable.Range(0, 3).Any(l => r.Row.Lanes[l] == HazType.Wall && !r.Covered[l]) && Enumerable.Range(0, 3).Any(l => !r.Covered[l] && !r.Row.Lanes[l].HasValue)) wallsOpen++;
                    string k = (r.Tag.Length > 0 ? r.Tag : "-") + "/" + (r.Move.Length > 0 ? r.Move : "-");
                    mv[k] = mv.TryGetValue(k, out var c) ? c + 1 : 1; if (r.Move.Length > 0) moved++;
                }
                TestContext.WriteLine($"endless {seed}: upgrades {p.Upgrades}, live rows {p.LiveRows.Count}, wall rows {walls} ({wallsOpen} with a free lane, {moved} moving): "
                    + string.Join(", ", mv.OrderByDescending(x => x.Value).Take(14).Select(x => x.Key + " " + x.Value))
                    + "; tries " + string.Join(", ", p.RunTries.Where(x => x.Key.StartsWith("live", StringComparison.Ordinal) || x.Key.StartsWith("drop:live", StringComparison.Ordinal)).Select(x => x.Key + " " + x.Value)));
            }
        }

        [Test] public void Same_Seed_Same_Live_Street()
        {
            var a = Endless(9, 200); var b = Endless(9, 200);
            Assert.AreEqual(string.Join(";", a.LiveRows.Select(r => r.T.ToString("0.000") + r.Move + r.MoveLane)), string.Join(";", b.LiveRows.Select(r => r.T.ToString("0.000") + r.Move + r.MoveLane)));
            Assert.AreEqual(string.Join(";", a.Secrets.Select(s => s.T.ToString("0.000") + s.Lane)), string.Join(";", b.Secrets.Select(s => s.T.ToString("0.000") + s.Lane)));
        }

        [Test] public void The_Showcase_Puts_Every_Live_Thing_On_The_First_Streets()
        {
            EndlessPlanner.LiveShowcase = true;
            try
            {
                var p = new EndlessPlanner(4, 0, 1); p.PlanUntil(300);
                var kinds = p.LiveRows.Select(r => LiveKinds.Base(r.Move)).Distinct().ToList();
                TestContext.WriteLine("showcase: " + string.Join(",", p.LiveCount.Select(x => x.Key + " " + x.Value)) + $"; upgrades {p.Upgrades}");
                Assert.GreaterOrEqual(kinds.Count, 6, "the capture shows most of them on its first streets (LiveLineupForCapture lines up all of them)");
            }
            finally { EndlessPlanner.LiveShowcase = false; }
        }

        [Test] public void Every_Live_Text_Has_Five_Languages()
        {
            int n = 0;
            foreach (var k in UiText.LiveKeys)
            {
                foreach (var l in UiText.AllLangs) { var s = UiText.Get(k, l); Assert.IsFalse(string.IsNullOrWhiteSpace(s)); Assert.AreNotEqual(k, s); Assert.IsTrue(UiText.Has(k, l), k + " " + l); }
                Assert.IsTrue(UiText.Get(k, Lang.Ar).Any(c => c >= '\u0600' && c <= '\u06FF'), "Arabic: " + k);
                n++;
            }
            Assert.GreaterOrEqual(n, 20);
            foreach (var k in LiveKinds.All.Concat(new[] { LiveKinds.Bus })) Assert.IsTrue(UiText.Has("warn_" + k, Lang.Fr), "the warning for " + k);
        }
    }
}
