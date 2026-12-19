using System;
using System.Collections.Generic;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The rush study (EndlessDirector.Rush.cs): a slipper dodged at the last moment bounces on and knocks the next crate,
    /// cart, melon or stall out of the kid's lane, and a late lane change past anything is a close call in the trick chain.
    /// Each test clears the planned street every tick and puts its own obstacles on it, so only the scripted ones count.
    public class RushTests
    {
        const int Mine = 900000;
        int _id = Mine;

        static EndlessDirector Quiet(uint seed = 5)
        {
            var d = new EndlessDirector(seed) { LiveThrowsOn = false, PowersOn = false, RidesOn = false, MischiefOn = false, PuddlesOn = false };
            for (int i = 0; i < 120; i++) StepQuiet(d);   // a second of empty street first
            d.Events.Clear();
            return d;
        }

        static void StepQuiet(EndlessDirector d) { d.Hazards.RemoveAll(h => h.Id < Mine); d.Step(); }

        Hazard Put(EndlessDirector d, HazType t, int lane, double at, string tag = "street", float warn = 0)
        {
            double m = d.Plan.Kin.Dist(at);
            var h = new Hazard { Id = _id++, Type = t, Lane = lane, T = at, At = m, Dist = (float)(m - d.Distance), Warn = warn, Tag = tag };
            d.Hazards.Add(h); return h;
        }

        /// Steps until the clock reaches t (the scripted obstacles stay, the planned street is cleared).
        static void Until(EndlessDirector d, double t) { for (int i = 0; i < 2400 && d.Clock < t - 1e-9 && !d.Finished; i++) StepQuiet(d); }

        static bool Fired(EndlessDirector d, string prefix) => d.Events.Exists(e => e.StartsWith(prefix, StringComparison.Ordinal));

        // ------------------------------------------------------------------ close calls

        [Test] public void A_Late_Sidestep_Past_A_Cart_Is_A_Close_Call_In_The_Chain()
        {
            var d = Quiet(); double t = d.Clock + 0.6;
            var cart = Put(d, HazType.Wall, 1, t);
            Until(d, t - 0.18); d.Input(Act.Left);
            int chain = d.Chain, score = d.Score;
            Until(d, t + 0.05);
            Assert.IsTrue(cart.Resolved && cart.Cleared, "passed it");
            Assert.AreEqual(0, d.Hits);
            Assert.AreEqual(1, d.CloseCalls);
            Assert.IsTrue(Fired(d, "close_call:Wall"), string.Join(",", d.Events));
            Assert.Greater(d.Chain, chain, "a link of the trick chain");
            Assert.GreaterOrEqual(d.Score - score, RushRules.CloseScore, "and its points");
        }

        [Test] public void A_Late_Sidestep_Past_A_Crate_Counts_Too_Not_Only_Slippers_And_Carts()
        {
            var d = Quiet(); double t = d.Clock + 0.6;
            Put(d, HazType.Box, 1, t);
            Until(d, t - 0.15); d.Input(Act.Right);
            Until(d, t + 0.05);
            Assert.AreEqual(0, d.Hits); Assert.AreEqual(1, d.CloseCalls); Assert.IsTrue(Fired(d, "close_call:Box"));
        }

        [Test] public void An_Early_Sidestep_Is_No_Close_Call()
        {
            var d = Quiet(); double t = d.Clock + 1.4;
            var cart = Put(d, HazType.Wall, 1, t);
            Until(d, t - 0.9); d.Input(Act.Left);
            Until(d, t + 0.05);
            Assert.IsTrue(cart.Resolved && cart.Cleared);
            Assert.AreEqual(0, d.CloseCalls); Assert.IsFalse(Fired(d, "close_call"));
        }

        [Test] public void Mashing_Left_And_Right_Does_Not_Farm_Close_Calls()
        {
            var d = Quiet(); double t = d.Clock + 0.6;
            Put(d, HazType.Wall, 1, t); Put(d, HazType.Wall, 0, t + 0.35); Put(d, HazType.Wall, 1, t + 1.3);
            Until(d, t - 0.15); d.Input(Act.Left);         // out of lane 1 just before the first cart: a close call
            Until(d, t + 0.2); d.Input(Act.Right);          // back out of lane 0 just before the second: inside the cooldown
            Until(d, t + 0.4);
            Assert.AreEqual(0, d.Hits); Assert.AreEqual(1, d.CloseCalls, "one per cooldown");
            Until(d, t + 1.15); d.Input(Act.Left);         // the third, well after: counts again
            Until(d, t + 1.35);
            Assert.AreEqual(0, d.Hits); Assert.AreEqual(2, d.CloseCalls);
        }

        [Test] public void A_Slipper_Is_A_Near_Miss_Not_A_Close_Call()
        {
            var d = Quiet(); double t = d.Clock + 0.8;
            Put(d, HazType.Throw, 1, t, "aunt", 1.3f);
            Until(d, t - 0.15); d.Input(Act.Left);
            Until(d, t + 0.05);
            Assert.AreEqual(0, d.Hits); Assert.AreEqual(1, d.NearMisses); Assert.AreEqual(0, d.CloseCalls);
        }

        // ------------------------------------------------------------------ the slipper smash

        [Test] public void A_Slipper_Dodged_At_The_Last_Moment_Knocks_The_Next_Crate_Out_Of_His_Lane()
        {
            var d = Quiet(); double t = d.Clock + 0.8;
            var slipper = Put(d, HazType.Throw, 1, t, "aunt", 1.3f);
            var crate = Put(d, HazType.Box, 0, t + 1.0);
            double ahead = crate.At - d.Plan.Kin.Dist(t);
            Assert.That(ahead, Is.InRange((double)RushRules.SmashMin, (double)RushRules.SmashReach), "the crate is in reach of the bounce");
            Until(d, t - 0.2); d.Input(Act.Left);
            int score = d.Score;
            Until(d, t + 0.02);
            Assert.IsTrue(slipper.Resolved && slipper.Cleared, "dodged");
            Assert.IsTrue(crate.Resolved && crate.Cleared, "knocked away the moment the slipper bounced");
            Assert.IsTrue(d.IsSmashed(crate.Id)); Assert.AreEqual(crate.Id, d.SmashTarget[slipper.Id]);
            Assert.AreEqual(1, d.SlipperSmashes);
            Assert.IsTrue(Fired(d, "slipper_smash:Box"), string.Join(",", d.Events));
            Assert.GreaterOrEqual(d.Score - score, RushRules.SmashScore, "its points");
            Until(d, t + 1.3);
            Assert.AreEqual(0, d.Hits, "the kid runs on through where the crate was");
        }

        [Test] public void An_Early_Dodge_Or_A_Hit_Never_Smashes()
        {
            {   // he left the lane long before it landed: a dodge, but no bounce
                var d = Quiet(); double t = d.Clock + 1.4;
                Put(d, HazType.Throw, 1, t, "aunt", 1.3f); var crate = Put(d, HazType.Box, 0, t + 1.0);
                Until(d, t - 0.9); d.Input(Act.Left);
                Until(d, t + 0.05);
                Assert.AreEqual(0, d.SlipperSmashes); Assert.IsFalse(crate.Resolved); Assert.IsFalse(d.IsSmashed(crate.Id));
            }
            {   // it hit him
                var d = Quiet(); d.Invulnerable = true; double t = d.Clock + 0.8;
                Put(d, HazType.Throw, 1, t, "aunt", 1.3f); var crate = Put(d, HazType.Box, 1, t + 1.0);
                Until(d, t + 0.05);
                Assert.GreaterOrEqual(d.Hits, 1);
                Assert.AreEqual(0, d.SlipperSmashes); Assert.IsFalse(crate.Resolved);
            }
        }

        [Test] public void The_Bounce_Skips_What_It_Must_Not_Knock_And_Takes_The_First_It_Can()
        {
            var d = Quiet(); d.Invulnerable = true; double t = d.Clock + 0.8;
            Put(d, HazType.Throw, 1, t, "aunt", 1.3f);
            var cat = Put(d, HazType.Cat, 0, t + 0.35);
            var moving = Put(d, HazType.Wall, 0, t + 0.5); moving.Move = "roll";
            var melon = Put(d, HazType.Melon, 0, t + 0.8);
            var far = Put(d, HazType.Box, 0, t + 0.95);
            var other = Put(d, HazType.Box, 2, t + 0.6);
            Until(d, t - 0.2); d.Input(Act.Left);
            Until(d, t + 0.02);
            Assert.AreEqual(1, d.SlipperSmashes);
            Assert.IsTrue(d.IsSmashed(melon.Id), "the first thing it may knock, in his lane");
            Assert.IsFalse(d.IsSmashed(cat.Id), "never an animal"); Assert.IsFalse(d.IsSmashed(moving.Id), "never a thing on the move");
            Assert.IsFalse(d.IsSmashed(far.Id), "only one"); Assert.IsFalse(d.IsSmashed(other.Id), "only in his lane");
        }

        [Test] public void Nothing_Beyond_Its_Reach_And_No_Pillow_Ever_Knocks_Anything()
        {
            {
                var d = Quiet(); double t = d.Clock + 0.8;
                Put(d, HazType.Throw, 1, t, "aunt", 1.3f);
                double v = d.Plan.Kin.Speed(t);
                var crate = Put(d, HazType.Box, 0, t + (RushRules.SmashReach + 6) / v);
                Until(d, t - 0.2); d.Input(Act.Left);
                Until(d, t + 0.02);
                Assert.AreEqual(0, d.SlipperSmashes); Assert.IsFalse(crate.Resolved);
            }
            {
                var d = Quiet(); double t = d.Clock + 0.8;
                Put(d, HazType.Throw, 1, t, "aunt:pillow", 1.3f); var crate = Put(d, HazType.Box, 0, t + 1.0);
                Until(d, t - 0.2); d.Input(Act.Left);
                Until(d, t + 0.02);
                Assert.AreEqual(0, d.SlipperSmashes); Assert.IsFalse(crate.Resolved);
            }
        }

        [Test] public void A_Whole_Run_Gives_The_Same_Smashes_And_Close_Calls_Every_Time()
        {
            int Run(float frame, out int smashes, out string digest)
            {
                var d = new EndlessDirector(17) { Invulnerable = true };
                new Bot { DodgeAt = 0.24f }.PlayEndless(d, 120, frame);
                smashes = d.SlipperSmashes; digest = d.Digest();
                return d.CloseCalls;
            }
            int a = Run(1f / 60f, out int sa, out string da), b = Run(1f / 60f, out int sb, out string db);
            TestContext.WriteLine($"close calls {a}, smashes {sa}");
            Assert.AreEqual(a, b); Assert.AreEqual(sa, sb); Assert.AreEqual(da, db);
            Assert.Greater(a, 0, "a bot that dodges late gets close calls in a normal street");
        }

        [Test] public void The_Capture_Demos_Work()
        {
            var d = Quiet();
            Assert.IsTrue(d.RushDemo("ring")); Assert.IsTrue(d.Hazards.Exists(h => h.Type == HazType.Throw && !h.Resolved && h.Lane != d.Runner.Lane));
            Assert.IsTrue(d.RushDemo("smash")); Assert.AreEqual(1, d.SlipperSmashes); Assert.IsTrue(Fired(d, "slipper_smash:Box"));
            Assert.IsTrue(d.RushDemo("close")); Assert.IsTrue(Fired(d, "close_call"));
            Assert.IsFalse(d.RushDemo("nothing"));
        }

        [Test] public void Every_Rush_Popup_Has_Its_Words_In_All_Five_Languages()
        {
            foreach (var k in new[] { "rush_close", "rush_smash", "rush_dodge_chain", "rush_trick_chain" })
                foreach (var l in UiText.AllLangs)
                {
                    var s = UiText.Get(k, l);
                    Assert.IsTrue(UiText.Has(k, l), k + " " + l); Assert.IsFalse(string.IsNullOrWhiteSpace(s)); Assert.AreNotEqual(k, s);
                }
            Assert.AreEqual("زوغان ×3", UiText.Format("rush_dodge_chain", Lang.Ar, 3));
            Assert.AreEqual("حركات ×2", UiText.Format("rush_trick_chain", Lang.Ar, 2));
        }
    }
}
