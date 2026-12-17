using System;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class AdPacerTests
    {
        [Test]
        public void No_Forced_Ad_On_The_First_Day()
        {
            var p = new AdPacer();
            for (int i = 0; i < 20; i++) Assert.IsFalse(p.RunEnded(100, false, false));
        }

        [Test]
        public void One_Forced_Ad_Every_Three_Runs_After_The_First_Day()
        {
            var p = new AdPacer();
            p.RunEnded(100, false, false);
            var due = 0;
            for (int i = 1; i <= 12; i++)
            {
                bool d = p.RunEnded(101, false, false);
                Assert.AreEqual(i % 3 == 0, d, "run " + i);
                if (d) due++;
            }
            Assert.AreEqual(4, due);
        }

        [Test]
        public void Never_With_No_Ads()
        {
            var p = new AdPacer();
            p.RunEnded(100, false, false);
            for (int i = 0; i < 30; i++) Assert.IsFalse(p.RunEnded(105, true, false));
        }

        [Test]
        public void A_Rewarded_Ad_Starts_The_Count_Again()
        {
            var p = new AdPacer();
            p.RunEnded(100, false, false);
            Assert.IsFalse(p.RunEnded(101, false, false));
            Assert.IsFalse(p.RunEnded(101, false, false));
            Assert.IsFalse(p.RunEnded(101, false, true));   // would have been the third
            Assert.IsFalse(p.RunEnded(101, false, false));
            Assert.IsFalse(p.RunEnded(101, false, false));
            Assert.IsTrue(p.RunEnded(101, false, false));
        }

        [Test]
        public void Roundtrip_And_Bad_Text()
        {
            var p = new AdPacer();
            p.RunEnded(100, false, false);
            p.RunEnded(102, false, false); p.RunEnded(102, false, false);
            var q = AdPacer.Parse(p.Serialize());
            Assert.AreEqual(100, q.FirstDay);
            Assert.AreEqual(2, q.Runs);
            Assert.IsTrue(q.RunEnded(102, false, false));
            Assert.AreEqual(int.MinValue, AdPacer.Parse("junk").FirstDay);
            Assert.AreEqual(0, AdPacer.Parse(null).Runs);
            Assert.AreEqual(AdPacer.DayOf(new DateTime(2026, 3, 1, 23, 0, 0)), AdPacer.DayOf(new DateTime(2026, 3, 1, 1, 0, 0)));
            Assert.AreEqual(AdPacer.DayOf(new DateTime(2026, 3, 1)) + 1, AdPacer.DayOf(new DateTime(2026, 3, 2)));
        }
    }
}
