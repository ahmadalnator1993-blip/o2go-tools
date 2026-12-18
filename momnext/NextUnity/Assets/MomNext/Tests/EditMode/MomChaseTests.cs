using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class MomChaseTests
    {
        static MomChase Play(uint seed, Bot bot)
        {
            var c = new MomChase(seed);
            while (!c.Finished) { bot.Drive(c.Run); c.Update(1f / 60f); c.Run.Events.Clear(); }
            return c;
        }

        /// The kid ahead, as the throw sees him: he holds a lane for a while, then steps to the next one, and is
        /// unsteady for a moment after each step (the Runtime reads the same from his own autopilot run).
        sealed class KidSim
        {
            readonly Rng _r; float _hold = 1.5f, _since = 9f;
            public int Lane = 1;
            public bool Steady => _since > .35f;
            public KidSim(uint seed) { _r = new Rng(seed * 7u + 1u); }
            public void Tick(float dt)
            {
                _since += dt; _hold -= dt;
                if (_hold > 0) return;
                Lane = Lane != 1 ? 1 : (_r.Value() < .5f ? 0 : 2);
                _since = 0; _hold = .8f + _r.Value() * 1.4f;
            }
        }

        enum Style { None, Careful, Spam }

        /// Careful: gets in his lane and throws on green; with all three slippers in hand and no green, the double slipper.
        /// Spam: throws every slipper the moment it is in her hand, from anywhere.
        static MomChase PlayThrowing(uint seed, Bot bot, Style style)
        {
            var c = new MomChase(seed); var kid = new KidSim(seed);
            while (!c.Finished)
            {
                kid.Tick(1f / 60f);
                bot.WantLane = kid.Lane;
                bot.Drive(c.Run);
                int me = c.Run.Runner.Lane;
                var aim = c.Aim(me, kid.Lane, kid.Steady);
                if (style == Style.Careful)
                {
                    if (aim == SlipperAim.Green) c.Throw(me, kid.Lane, kid.Steady);
                    else if (aim == SlipperAim.Chance && c.Charges == MomChase.MaxCharges) c.Throw(me, kid.Lane, kid.Steady, true);
                }
                else if (style == Style.Spam && c.CanThrow) c.Throw(me, kid.Lane, kid.Steady);
                if (!c.Finished) c.Update(1f / 60f);
                c.Run.Events.Clear();
            }
            return c;
        }

        static float Median(List<float> t) { if (t.Count == 0) return -1; t.Sort(); return t[t.Count / 2]; }

        [Test] public void Mom_Catches_The_Kid_By_Playing_Well_And_Not_By_Standing_Still()
        {
            int good = 0, lazy = 0; var times = new List<float>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var g = Play(seed, new Bot()); if (g.Won) { good++; times.Add(g.Seconds); }
                if (Play(seed, new Bot { NeverJumpOrSlide = true }).Won) lazy++;
                Assert.IsFalse(g.Run.Caught, "Mom's own run never ends by being caught");
            }
            float median = Median(times);
            string stats = $"good {good}/30 (median {median:0.0}s), lazy {lazy}/30";
            Assert.GreaterOrEqual(good, 18, stats);
            Assert.Less(lazy, good, stats);
            Assert.That(median, Is.InRange(20f, MomChase.Limit), stats);
        }

        [Test] public void Same_Seed_Same_Chase()
        {
            var a = Play(7, new Bot()); var b = Play(7, new Bot());
            Assert.AreEqual(a.Run.Ticks, b.Run.Ticks); Assert.AreEqual(a.Gap, b.Gap); Assert.AreEqual(a.Won, b.Won);
            var x = PlayThrowing(7, new Bot(), Style.Spam); var y = PlayThrowing(7, new Bot(), Style.Spam);
            Assert.AreEqual(x.Run.Ticks, y.Run.Ticks); Assert.AreEqual(x.Gap, y.Gap);
            Assert.AreEqual(x.Dodges, y.Dodges); Assert.AreEqual(x.SlipperHits, y.SlipperHits);
            Assert.AreNotEqual("chase_won", UiText.Get("chase_won", Lang.Ar));
        }

        [Test] public void Three_Slippers_In_Hand_And_One_Back_Every_Reload()
        {
            var c = new MomChase(3) { Gap = 30f };
            Assert.AreEqual(MomChase.MaxCharges, c.Charges); Assert.IsTrue(c.CanThrow); Assert.AreEqual(1f, c.ReloadFraction, 1e-4);
            Assert.AreEqual(SlipperOutcome.TooFar, c.Throw(1, 1, true));
            Assert.AreEqual(2, c.Charges); Assert.AreEqual(MomChase.Reload, c.ReloadIn, 1e-4);
            c.Rearm(.6f);
            Assert.AreEqual(2, c.Charges); Assert.AreEqual(.5f, c.ReloadFraction, 1e-3);
            c.Throw(1, 1, true);   // a second slipper gone: the running clock is not restarted
            Assert.AreEqual(1, c.Charges); Assert.AreEqual(.6f, c.ReloadIn, 1e-4);
            c.Throw(1, 1, true);
            Assert.AreEqual(0, c.Charges); Assert.IsFalse(c.CanThrow);
            Assert.AreEqual(SlipperOutcome.NotThrown, c.Throw(1, 1, true)); Assert.AreEqual(3, c.Throws, "an empty hand throws nothing");
            c.Rearm(.7f); Assert.AreEqual(1, c.Charges); Assert.AreEqual(MomChase.Reload - .1f, c.ReloadIn, 1e-3);
            c.Rearm(MomChase.Reload * 2 + .01f); Assert.AreEqual(3, c.Charges); Assert.AreEqual(0f, c.ReloadIn, 1e-4);
            c.Rearm(10f); Assert.AreEqual(MomChase.MaxCharges, c.Charges, "never more than three");

            // the street's own clock reloads them too
            var d = new MomChase(4) { Gap = 30f };
            d.Throw(1, 1, true); d.Throw(1, 1, true); d.Throw(1, 1, true);
            for (int i = 0; i < 60; i++) d.Update(1f / 60f);
            Assert.AreEqual(0, d.Charges, "not back yet after one second");
            for (int i = 0; i < 20; i++) d.Update(1f / 60f);
            Assert.AreEqual(1, d.Charges, "back after 1.2 s");
            for (int i = 0; i < 60 * 3; i++) d.Update(1f / 60f);
            Assert.AreEqual(3, d.Charges);
        }

        [Test] public void Green_Is_A_Sure_Perfect_Hit_And_Off_Green_He_Can_Sidestep()
        {
            var c = new MomChase(5) { Gap = MomChase.ThrowRange + 1 };
            Assert.AreEqual(SlipperAim.TooFar, c.Aim(1, 1, true));
            Assert.AreEqual(SlipperOutcome.TooFar, c.Throw(1, 1, true));
            Assert.AreEqual(MomChase.ThrowRange + 1, c.Gap, 1e-4, "a short slipper changes nothing"); Assert.AreEqual(1, c.Shorts);

            c.Gap = MomChase.ThrowRange;
            Assert.AreEqual(SlipperAim.Green, c.Aim(2, 2, true));
            Assert.AreEqual(SlipperAim.Chance, c.Aim(2, 2, false), "he is mid-jump or mid-step");
            Assert.AreEqual(SlipperAim.Chance, c.Aim(0, 1, true));
            Assert.AreEqual(0f, c.DodgeChance(2, 2, true));
            Assert.AreEqual(MomChase.DodgeUnsteady, c.DodgeChance(2, 2, false));
            Assert.AreEqual(MomChase.DodgeOneLane, c.DodgeChance(0, 1, true));
            Assert.AreEqual(MomChase.DodgeTwoLanes, c.DodgeChance(0, 2, true));

            for (int i = 0; i < 40; i++)
            {
                c.Gap = 11f; c.Rearm(5f);
                Assert.AreEqual(SlipperOutcome.Perfect, c.Throw(i % 3, i % 3, true), "green is never sidestepped");
                Assert.AreEqual(11f - MomChase.PerfectPull, c.Gap, 1e-4);
            }

            int dodged = 0, hit = 0;
            for (int i = 0; i < 300; i++)
            {
                c.Gap = 11f; c.Rearm(5f);
                var o = c.Throw(0, 2, true);
                if (o == SlipperOutcome.Dodged) { dodged++; Assert.AreEqual(11f + MomChase.DodgePush, c.Gap, 1e-4, "he gains a step"); }
                else { Assert.AreEqual(SlipperOutcome.Hit, o); hit++; Assert.AreEqual(11f - MomChase.SlipperPull, c.Gap, 1e-4); }
            }
            Assert.That(dodged / 300f, Is.InRange(MomChase.DodgeTwoLanes - .1f, MomChase.DodgeTwoLanes + .1f), $"dodged {dodged}, hit {hit}");
            Assert.Greater(MomChase.PerfectPull, MomChase.SlipperPull, "green pays more");
        }

        [Test] public void Holding_Throws_Two_Slippers_That_Cannot_Be_Sidestepped()
        {
            var c = new MomChase(6) { Gap = 11f };
            Assert.IsTrue(c.CanDouble);
            Assert.AreEqual(SlipperOutcome.Hit, c.Throw(0, 2, true, true));
            Assert.AreEqual(1, c.Charges, "the double costs two"); Assert.AreEqual(1, c.Doubles);
            Assert.AreEqual(11f - MomChase.DoublePull, c.Gap, 1e-4);
            Assert.IsFalse(c.CanDouble);
            Assert.AreEqual(SlipperOutcome.NotThrown, c.Throw(0, 2, true, true), "one slipper is not enough for two");
            for (int i = 0; i < 100; i++)
            {
                c.Gap = 11f; c.Rearm(5f);
                var o = c.Throw(i % 3, (i + 1) % 3, i % 2 == 0, true);
                Assert.That(o, Is.EqualTo(SlipperOutcome.Hit).Or.EqualTo(SlipperOutcome.Perfect));
            }
            Assert.AreEqual(0, c.Dodges);
            c.Gap = 20f; c.Rearm(5f);
            Assert.AreEqual(SlipperOutcome.TooFar, c.Throw(1, 1, true, true), "two slippers don't fly further");
            Assert.Greater(MomChase.DoublePull, MomChase.SlipperPull);
            Assert.Less(MomChase.DoublePull, 2 * MomChase.SlipperPull, "two singles in range still pay more, if both land");
        }

        [Test] public void The_First_Throw_Of_The_First_Mom_Run_Always_Lands()
        {
            var c = new MomChase(8) { FirstThrowSure = true };
            Assert.AreEqual(SlipperAim.TooFar, c.Aim(0, 2, false), "far away, wrong lane, him mid-jump");
            Assert.AreEqual(SlipperOutcome.Perfect, c.Throw(0, 2, false));
            Assert.AreEqual(MomChase.StartGap - MomChase.PerfectPull, c.Gap, 1e-4);
            Assert.AreEqual(SlipperOutcome.TooFar, c.Throw(0, 2, false), "only the first one");
            var d = new MomChase(8);
            Assert.AreEqual(SlipperOutcome.TooFar, d.Throw(0, 2, false), "without the lesson it would fall short");
        }

        [Test] public void A_Careful_Mom_Wins_More_And_Sooner_And_A_Lazy_One_Can_Lose()
        {
            int careful = 0, spam = 0, still = 0, lazy = 0, carefulShots = 0, carefulHits = 0, spamShots = 0, spamHits = 0;
            List<float> tc = new List<float>(), ts = new List<float>(), tn = new List<float>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var c = PlayThrowing(seed, new Bot(), Style.Careful);
                if (c.Won) { careful++; tc.Add(c.Seconds); }
                carefulShots += c.Throws; carefulHits += c.SlipperHits;
                var s = PlayThrowing(seed, new Bot(), Style.Spam);
                if (s.Won) { spam++; ts.Add(s.Seconds); }
                spamShots += s.Throws; spamHits += s.SlipperHits;
                var n = PlayThrowing(seed, new Bot(), Style.None);
                if (n.Won) { still++; tn.Add(n.Seconds); }
                if (PlayThrowing(seed, new Bot { NeverJumpOrSlide = true }, Style.None).Won) lazy++;
            }
            float mc = Median(tc), ms = Median(ts), mn = Median(tn);
            float accC = carefulShots == 0 ? 0 : carefulHits / (float)carefulShots, accS = spamShots == 0 ? 0 : spamHits / (float)spamShots;
            string stats = $"careful {careful}/30 median {mc:0.0}s acc {accC:0.00}; spam {spam}/30 median {ms:0.0}s acc {accS:0.00}; no throws {still}/30 median {mn:0.0}s; lazy {lazy}/30";
            Assert.GreaterOrEqual(careful, 26, "a careful Mom catches him: " + stats);
            Assert.GreaterOrEqual(careful, still, stats);
            Assert.Less(mc, mn, "the slipper makes the catch sooner: " + stats);
            Assert.That(mc, Is.InRange(12f, MomChase.Limit), "but never in a few seconds: " + stats);
            Assert.Greater(accC, accS + .15f, "aiming beats spamming: " + stats);
            Assert.Less(mc, ms, "and catches him sooner than spamming: " + stats);
            Assert.Less(lazy, careful, stats);
            Assert.Less(lazy, 30, "a lazy Mom can lose: " + stats);
            TestContext.WriteLine(stats);
        }

        [Test] public void The_Mom_Lines_Speak_Every_Language()
        {
            var keys = UiText.MomKeys.ToList();
            Assert.GreaterOrEqual(keys.Count, 12);
            foreach (var k in keys)
            {
                foreach (var l in UiText.AllLangs)
                {
                    var s = UiText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(s), k + " " + l);
                    Assert.AreNotEqual(k, s, k + " " + l);
                    Assert.IsTrue(UiText.Has(k, l), k + " " + l);
                }
                Assert.IsTrue(UiText.Get(k, Lang.Ar).Any(ch => ch >= '\u0600' && ch <= '\u06FF'), "Arabic: " + k);
            }
            Assert.AreEqual("ارمي!", UiText.Get("mom_throw_btn", Lang.Ar));
            Assert.AreEqual("Throw!", UiText.Get("mom_throw_btn", Lang.En));
        }
    }
}
