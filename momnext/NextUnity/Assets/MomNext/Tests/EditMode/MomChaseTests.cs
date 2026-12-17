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
    }
}
