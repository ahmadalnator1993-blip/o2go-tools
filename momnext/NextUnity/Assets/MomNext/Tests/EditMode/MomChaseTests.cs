using System.Collections.Generic;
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

        [Test] public void Mom_Catches_The_Kid_By_Playing_Well_And_Not_By_Standing_Still()
        {
            int good = 0, lazy = 0; var times = new List<float>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var g = Play(seed, new Bot()); if (g.Won) { good++; times.Add(g.Seconds); }
                if (Play(seed, new Bot { NeverJumpOrSlide = true }).Won) lazy++;
                Assert.IsFalse(g.Run.Caught, "Mom's own run never ends by being caught");
            }
            times.Sort();
            float median = times.Count > 0 ? times[times.Count / 2] : -1;
            string stats = $"good {good}/30 (median {median:0.0}s), lazy {lazy}/30";
            Assert.GreaterOrEqual(good, 18, stats);
            Assert.Less(lazy, good, stats);
            Assert.That(median, Is.InRange(20f, MomChase.Limit), stats);
        }

        [Test] public void Same_Seed_Same_Chase()
        {
            var a = Play(7, new Bot()); var b = Play(7, new Bot());
            Assert.AreEqual(a.Run.Ticks, b.Run.Ticks); Assert.AreEqual(a.Gap, b.Gap); Assert.AreEqual(a.Won, b.Won);
            Assert.AreNotEqual("chase_won", UiText.Get("chase_won", Lang.Ar));
        }
    
        [Test] public void The_Slipper_Hits_In_His_Lane_And_Waits_For_A_Fresh_One()
        {
            var c = new MomChase(3);
            Assert.IsFalse(c.CanThrow, "out of range at the start");
            Assert.IsFalse(c.Throw(true));
            c.Gap = 8f;
            Assert.IsTrue(c.CanThrow);
            Assert.IsTrue(c.Throw(true));
            Assert.AreEqual(8f - MomChase.SlipperPull, c.Gap, 1e-4);
            Assert.AreEqual(1, c.SlipperHits);
            Assert.IsFalse(c.CanThrow, "the next slipper is not in her hand yet");
            Assert.IsFalse(c.Throw(true));
            c.Gap = 20f;   // keep the chase going while the next slipper comes
            for (int i = 0; i < 60 * 3; i++) c.Update(1f / 60f);
            Assert.AreEqual(0f, c.ThrowReadyIn, 1e-4);
            c.Gap = 5f; Assert.IsFalse(c.Throw(false), "another lane misses");
            Assert.AreEqual(5f, c.Gap, 1e-4); Assert.AreEqual(2, c.Throws);
            c.Gap = 20f;
            for (int i = 0; i < 60 * 3; i++) c.Update(1f / 60f);
            c.Gap = 4f; Assert.IsTrue(c.Throw(true)); Assert.IsTrue(c.Won, "a hit that closes the gap catches him");
            Assert.AreNotEqual("chase_throw", UiText.Get("chase_throw", Lang.Ar));
        }
    }
}
