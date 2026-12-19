using System;
using System.Collections.Generic;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The kid's new verbs (Ahmad 19 Dec: «دبل جمب»، «يمسك الحبل بإيديه التنتين»; fifty-list items 12-18): the double jump onto a
    /// bus, flips, the wall run, the trampoline, the wire, the handrail, perfect landings and the trick chain.
    public class MovesTests
    {
        const float Dt = 1f / 120f;

        static RunnerSim Kid() => new RunnerSim { AirJumps = 1, FlipsOn = true };

        static void Step(RunnerSim r, float seconds) { for (float t = 0; t < seconds - 1e-6f; t += Dt) r.Step(Dt); }

        [Test] public void Double_Jump_From_The_Street_Lands_On_A_Bus_Roof_But_Never_Clears_Everything()
        {
            foreach (float at in new[] { .2f, .33f, .45f })
            {
                var r = Kid(); r.Do(Act.Jump); Step(r, at);
                Assert.IsTrue(r.CanDo(Act.Jump), "a second swipe up in the air at " + at);
                r.Do(Act.Jump);
                Assert.AreEqual(1, r.AirJumpsDone); Assert.IsTrue(r.AirJumping);
                Assert.IsFalse(r.AirJumpReady, "only once per landing");
                float peak = 0, above = 0;
                while (r.Airborne) { r.Step(Dt); peak = Math.Max(peak, r.Y); if (r.Y >= Upper.BusFrontClear) above += Dt; }
                Assert.Greater(peak, Upper.BusTop - RunRules.StepUp + .1f, "high enough to step onto a bus roof");
                Assert.Less(peak, RunRules.OverAll, "never over everything: carts and slippers still need a lane change");
                Assert.Greater(above, .18f, "a fair window over the bus front, " + above);
            }
            // and with the bus under him he lands on its roof, the director's floor rule
            var k = Kid(); k.Do(Act.Jump); Step(k, .3f); k.Do(Act.Jump);
            for (int i = 0; i < 240 && (k.Airborne || k.Y > k.Floor + .01f); i++) { if (k.Y >= Upper.BusTop - RunRules.StepUp) k.Floor = Upper.BusTop; k.Step(Dt); }
            Assert.AreEqual(Upper.BusTop, k.Y, 1e-3, "standing on the bus");
            Assert.IsTrue(k.AirJumpReady, "the air jump is back after the landing");
        }

        [Test] public void Plain_Runner_Has_No_Double_Jump_And_A_Late_Swipe_Still_Waits_For_The_Landing()
        {
            var p = new RunnerSim(); p.Do(Act.Jump); Step(p, .2f);
            Assert.IsFalse(p.CanDo(Act.Jump), "the classic runner keeps the old rules");
            var r = Kid(); r.Do(Act.Jump); Step(r, RunRules.JumpTime - .08f);
            Assert.IsTrue(r.Airborne); Assert.IsFalse(r.CanDo(Act.Jump), "no air move in the last moment");
            var d = new EndlessDirector(5);
            d.Update(.5f); d.Input(Act.Jump); for (int i = 0; i < 70; i++) d.Step();   // 0.58 s into a 0.66 s jump
            d.Input(Act.Jump); for (int i = 0; i < 30; i++) d.Step();
            Assert.AreEqual(2, d.Runner.Jumps, "the early swipe jumped again after the landing");
            Assert.AreEqual(0, d.Runner.AirJumpsDone);
        }

        [Test] public void Flip_Pays_When_Finished_And_A_Landing_Mid_Flip_Misses()
        {
            var r = Kid(); r.Launch(2.6f, 1.2f); Step(r, .1f);
            r.Do(Act.Jump); Assert.AreEqual(1, r.AirJumpsDone, "first swipe up is the double jump");
            Step(r, .1f); Assert.IsTrue(r.CanDo(Act.Jump)); r.Do(Act.Jump);
            Assert.IsTrue(r.Flipping); Step(r, RunRules.FlipTime + .02f);
            Assert.AreEqual(1, r.Flips); Assert.IsFalse(r.Flipping);
            var m = Kid(); m.Do(Act.Jump); Step(m, .1f); m.Do(Act.Jump); Step(m, .05f);
            while (m.AirLeft > RunRules.FlipTime * .5f) m.Step(Dt);
            if (m.CanDo(Act.Jump)) { m.Do(Act.Jump); while (m.Airborne) m.Step(Dt); Assert.AreEqual(1, m.FlipsMissed, "came down before the flip was round"); }
            else Assert.Less(m.AirLeft, RunRules.AirLate + 1e-3, "too late to start one");
            var late = Kid(); late.Launch(3f, 1.3f); Step(late, .1f); late.Do(Act.Jump); Step(late, .05f);
            while (late.AirLeft > RunRules.FlipTime - RunRules.FlipGrace * .5f) late.Step(Dt);
            late.Do(Act.Jump); while (late.Airborne) late.Step(Dt);
            Assert.AreEqual(1, late.Flips, "landing in the flip's last moment still counts");
        }

        [Test] public void Wall_Run_Needs_A_Wall_Holds_Him_Up_And_Kicks_Off()
        {
            var r = Kid(); r.Lane = 0; r.X = RunRules.LaneX(0);
            Assert.IsFalse(r.CanDo(Act.Left), "no wall, no move");
            r.WallSide = -1; r.WallTime = 1.2f;
            Assert.IsTrue(r.CanDo(Act.Left)); r.Do(Act.Left);
            Assert.IsTrue(r.WallRunning); Assert.AreEqual(0, r.Lane); Assert.AreEqual(-1, r.WallRunSide);
            Step(r, .4f); Assert.AreEqual(RunRules.WallY, r.Y, .05f);
            Assert.IsTrue(r.CanDo(Act.Jump)); r.Do(Act.Jump);
            Assert.AreEqual(1, r.WallJumps); Assert.IsFalse(r.WallRunning); Assert.IsTrue(r.Airborne);
            var s = Kid(); s.Lane = 2; s.X = RunRules.LaneX(2); s.WallSide = 1; s.WallTime = .6f; s.Do(Act.Right);
            Step(s, .7f); Assert.IsFalse(s.WallRunning);
            Step(s, 1f); Assert.AreEqual(0, s.Y, 1e-3, "off the end of the wall and down");
            Assert.AreEqual(2, s.Lane, "still in his lane");
        }

        static List<MoveProp> Placed(EndlessDirector d, Dictionary<int, MoveProp> seen)
        {
            foreach (var e in d.Events)
                if (e.StartsWith("move_prop:"))
                {
                    int id = int.Parse(e.Substring(e.LastIndexOf(':') + 1));
                    foreach (var p in d.MoveProps) if (p.Id == id) seen[id] = p;
                }
            return null;
        }

        static bool RowsClear(EndlessDirector d, int lane, double t0, double t1, double skipM, bool along = false)
        {
            foreach (var row in d.Plan.Rows)
            {
                if (row.T < t0 || row.T > t1 || Math.Abs(row.M - skipM) < .01) continue;
                var x = row.Row.Lanes[lane];
                if (row.AllLanes || (x.HasValue && !(along ? MovesRules.WallPasses(x.Value) : Moves.Harmless(x.Value)))) return false;
            }
            return true;
        }

        [Test] public void Props_Come_Along_The_Endless_Street_And_Their_Lanes_Are_Clear()
        {
            var count = new Dictionary<MoveKind, int>();
            foreach (MoveKind k in Enum.GetValues(typeof(MoveKind))) count[k] = 0;
            for (uint seed = 11; seed < 15; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var bot = new Bot(); var seen = new Dictionary<int, MoveProp>();
                while (d.Clock < 150 && !d.Finished)
                {
                    bot.Drive(d); d.Update(1f / 60f); Placed(d, seen); d.Events.Clear();
                }
                foreach (var p in seen.Values)
                {
                    count[p.Kind]++;
                    double v = Math.Max(1, d.Plan.Kin.Speed(p.T));
                    switch (p.Kind)
                    {
                        case MoveKind.Wall:
                            double end = p.T + p.Length / v;
                            Assert.IsTrue(RowsClear(d, p.Lane, p.T - .1, end - .05, p.At + MovesRules.WallBefore, true), "along the wall " + p.At + " seed " + seed);
                            Assert.IsTrue(RowsClear(d, p.Lane, end + .05, end + .8, double.NaN), "where he drops off it " + p.At + " seed " + seed);
                            Assert.AreEqual(p.Lane == 0 ? -1 : 1, p.Side);
                            break;
                        case MoveKind.Wire:
                            Assert.IsTrue(RowsClear(d, p.Lane, p.T, p.T + p.Length / v + .5, double.NaN), "wire " + p.At + " seed " + seed);
                            Assert.Greater(p.H0, p.H1); Assert.GreaterOrEqual(p.H1 - RunRules.LineReach, RunRules.OverBlock, "his feet stay over the carts");
                            break;
                        case MoveKind.Trampoline:
                            double land = p.T + MovesRules.TrampolineTime;
                            Assert.IsTrue(RowsClear(d, p.Lane, land - .5, land + .4, double.NaN), "trampoline landing " + p.At + " seed " + seed);
                            break;
                        case MoveKind.Rail:
                            Assert.IsTrue(RowsClear(d, p.Lane, p.T - .4, p.T + p.Length / v + .5, double.NaN), "rail " + p.At + " seed " + seed);
                            break;
                    }
                }
                Assert.Greater(d.BestChain, 20, "jumps, slides and coins build the chain");
            }
            TestContext.WriteLine("props: " + string.Join(", ", count));
            Assert.Greater(count[MoveKind.Wall], 0, "walls"); Assert.Greater(count[MoveKind.Wire], 0, "wires"); Assert.Greater(count[MoveKind.Trampoline], 0, "trampolines");
        }

        [Test] public void No_Props_And_No_Double_Jump_With_Moves_Off()
        {
            var d = new EndlessDirector(12) { Invulnerable = true, MovesOn = false };
            new Bot().PlayEndless(d, 90);
            Assert.AreEqual(0, d.MoveProps.Count); Assert.AreEqual(0, d.Runner.AirJumps); Assert.AreEqual(0, d.Chain);
        }

        static EndlessDirector Running(uint seed, float seconds = 3)
        {
            var d = new EndlessDirector(seed) { Invulnerable = true };
            while (d.Clock < seconds) d.Step();
            return d;
        }

        [Test] public void Wire_Carries_Him_Down_Hanging_Then_Lets_Go()
        {
            var d = Running(21);
            Assert.IsTrue(d.MovesDemo("wire")); var r = d.Runner;
            Assert.IsTrue(r.Hanging); Assert.IsNotNull(d.OnWire);
            float y0 = r.HangY, gap0 = d.Gap; bool ended = false;
            for (int i = 0; i < 600 && !ended; i++) { d.Step(); foreach (var e in d.Events) if (e == "wire_end") ended = true; d.Events.Clear(); if (r.Hanging) Assert.LessOrEqual(r.Y, y0 + 1e-3); }
            Assert.IsTrue(ended, "comes off at the end of the wire"); Assert.IsFalse(r.Hanging); Assert.IsNull(d.OnWire);
            Assert.Less(r.Y, y0, "lower than where he grabbed it");
            Assert.GreaterOrEqual(d.Gap, gap0 - 1e-3, "zipping gains on Mom");
        }

        [Test] public void Washing_Line_Hang_Holds_And_Swipe_Down_Drops()
        {
            var d = Running(22);
            Assert.IsTrue(d.MovesDemo("line"));
            for (int i = 0; i < 60; i++) d.Step();
            Assert.IsTrue(d.Runner.Hanging); Assert.AreEqual(Upper.HangFeet, d.Runner.Y, 1e-3);
            d.Input(Act.Slide); for (int i = 0; i < 60; i++) d.Step();
            Assert.IsFalse(d.Runner.Hanging);
        }

        [Test] public void Trampoline_Throws_Him_Far_Higher_Than_A_Spring_And_Grind_Pays_On_A_Ride()
        {
            var d = Running(23); var r = d.Runner;
            Assert.IsTrue(d.MovesDemo("trampoline"));
            float peak = 0; for (int i = 0; i < 240; i++) { d.Step(); peak = Math.Max(peak, r.Y); }
            Assert.Greater(peak, Upper.SpringHeight + .4f);
            var g = Running(24);
            Assert.IsTrue(g.MovesDemo("grind")); int s0 = g.Score;
            for (int i = 0; i < 60; i++) g.Step();
            Assert.AreEqual(1, g.Grinds); Assert.Greater(g.Score, s0);
            Assert.AreEqual(MovesRules.RailY, g.Runner.Y, .02f, "riding along the rail");
        }

        [Test] public void Wall_Demo_Runs_Along_The_Wall_In_The_Director()
        {
            var d = Running(25); var r = d.Runner;
            Assert.IsTrue(d.MovesDemo("wall"));
            for (int i = 0; i < 30; i++) d.Step();
            Assert.IsTrue(r.WallRunning); Assert.Greater(r.Y, 1.2f); Assert.AreEqual(1, d.WallRunsDone);
        }

        [Test] public void Bots_Make_Perfect_Landings_On_Car_Roofs_And_A_Knock_Breaks_The_Chain()
        {
            int perfect = 0, breaks = 0;
            for (uint seed = 31; seed < 34; seed++)
            {
                var d = new EndlessDirector(seed); var bot = new Bot();
                int hits = 0;
                while (d.Clock < 120 && !d.Finished)
                {
                    if (d.Ticks % 2 == 0) bot.Drive(d);
                    d.Step(); d.Events.Clear();
                    if (d.Hits > hits)
                    {   // the chain breaks on the next tick (the knock comes after the moves in a tick)
                        hits = d.Hits; d.Step(); d.Events.Clear();
                        if (!d.Finished) { Assert.AreEqual(0, d.Chain, "a knock breaks the chain"); breaks++; }
                    }
                }
                perfect += d.PerfectLandings;
            }
            Assert.Greater(perfect, 0, "jumping onto parked cars lands on their roofs");
            TestContext.WriteLine("perfect " + perfect + " knocks " + breaks);
        }

        [Test] public void Same_Run_At_Any_Frame_Rate_With_The_New_Moves()
        {
            var digests = new HashSet<string>();
            foreach (float f in new[] { 1f / 30f, 1f / 60f, 1f / 120f })
            {
                var d = new EndlessDirector(41) { Invulnerable = true };
                new Bot().PlayEndless(d, 80, f, 4);
                digests.Add(d.Digest() + " props " + d.WireRides + "/" + d.TrampolineJumps + "/" + d.PerfectLandings + " chain " + d.BestChain);
            }
            Assert.AreEqual(1, digests.Count, string.Join("\n", digests));
        }

        [Test] public void Chain_Multiplier_Steps_And_Every_Line_Is_In_Five_Languages()
        {
            Assert.AreEqual(1, MovesRules.ChainMul(0)); Assert.AreEqual(2, MovesRules.ChainMul(MovesRules.ChainStep));
            Assert.AreEqual(MovesRules.ChainMax, MovesRules.ChainMul(10000));
            Assert.IsTrue(MovesRules.FlatTop(false, 2.4)); Assert.IsFalse(MovesRules.FlatTop(false, .5)); Assert.IsTrue(MovesRules.FlatTop(true, 4));
            foreach (var k in new[] { "mv_double", "mv_double_hint", "mv_flip", "mv_flip_hint", "mv_flip_miss", "mv_wall", "mv_wall_hint", "mv_wall_jump", "mv_trampoline", "mv_trampoline_hint",
                                      "mv_wire", "mv_wire_hint", "mv_grind", "mv_rail_hint", "mv_perfect", "mv_chain", "mv_chain_up", "mv_chain_lost", "mv_hang_hint" })
                foreach (var l in UiText.AllLangs) { Assert.IsTrue(UiText.Has(k, l), k + " " + l); Assert.AreNotEqual(k, UiText.Get(k, l)); }
        }
    }
}
