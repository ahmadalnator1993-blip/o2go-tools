using System.Collections.Generic;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class DailyTests
    {
        [Test] public void Daily_Seed_Is_Stable_Per_Day_And_Differs_Between_Days()
        {
            Assert.AreEqual(DailyRoute.SeedFor(2026, 12, 17), DailyRoute.SeedFor(2026, 12, 17));
            var seen = new HashSet<uint>();
            for (int d = 1; d <= 31; d++) Assert.IsTrue(seen.Add(DailyRoute.SeedFor(2026, 12, d)), "day " + d);
            Assert.IsTrue(seen.Add(DailyRoute.SeedFor(2027, 12, 17)));
        }

        [Test] public void Challenge_Codes_Round_Trip_And_Reject_Typos()
        {
            int typos = 0, caught = 0;
            foreach (uint s in new uint[] { 1, 2, 2026, 0xFFFFFFFFu, 123456789, DailyRoute.SeedFor(2026, 12, 17) })
            {
                var code = ChallengeCode.Encode(s);
                StringAssert.StartsWith("MOM-", code);
                Assert.AreEqual(12, code.Length);
                Assert.IsTrue(ChallengeCode.TryDecode(code, out uint back)); Assert.AreEqual(s, back);
                Assert.IsTrue(ChallengeCode.TryDecode(code.ToLowerInvariant().Replace("-", " "), out back)); Assert.AreEqual(s, back);
                for (int i = 4; i < code.Length; i++)
                {
                    var typo = code.Substring(0, i) + (code[i] == 'A' ? 'B' : 'A') + code.Substring(i + 1);
                    typos++; if (!ChallengeCode.TryDecode(typo, out uint t) || t == s) caught++;
                }
            }
            Assert.GreaterOrEqual(caught, typos * 9 / 10, "most one-letter typos are caught by the check letter");
            Assert.IsFalse(ChallengeCode.TryDecode("", out _));
            Assert.IsFalse(ChallengeCode.TryDecode("hello", out _));
        }

        [Test] public void Ghost_Replays_The_Run_Exactly_And_Survives_A_Save()
        {
            for (uint seed = 1; seed <= 10; seed++)
            {
                var d = new EndlessDirector(seed) { Recording = new GhostRecord { Seed = seed } };
                d = new Bot().PlayEndless(d, 120);
                var g = d.Recording; g.Distance = d.DistanceMetres; g.Ticks = d.Ticks;
                Assert.Greater(g.At.Count, 10, "the bot moved");
                var back = GhostRecord.Parse(g.Serialize());
                Assert.IsNotNull(back);
                Assert.IsTrue(back.Verify(), $"seed {seed}: the ghost reaches {g.Distance} m in {g.Ticks} ticks");
                var r = new GhostRunner(back); r.StepTo(d.Ticks);
                Assert.AreEqual(d.Score, r.Director.Score, $"seed {seed}: same score");
                Assert.AreEqual(d.Runner.Lane, r.Director.Runner.Lane, $"seed {seed}: same lane at the end");
            }
            var bad = new GhostRecord { Seed = 3, Distance = 9999, Ticks = 1200 };
            Assert.IsFalse(GhostRecord.Parse(bad.Serialize()).Verify(), "a ghost claiming a distance it never ran is refused");
            Assert.IsNull(GhostRecord.Parse("g9;1;1;1;1;"), "an unknown format version is not read");
        }
    }
}
