using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v5 (rush6), Ahmad 19 Dec: every quarter and every stage world its own buildings, obstacles, vehicles and light
    /// (Core/DistrictLooks.cs). Only the look changes: these check the picks are deterministic, the old lane is untouched, each
    /// quarter's own looks are its own, the light blends gently across a border, and every look name has its builder.
    public class DistrictLookTests
    {
        static readonly HazType[] Moves3 = { HazType.Box, HazType.Rug, HazType.Wall };

        static uint Hash(int id) => (uint)id * 2654435761u;

        [Test] public void The_Quarter_Follows_The_Run_Or_The_Stage_World()
        {
            foreach (double m in new[] { 0.0, 120, 499.9, 500, 1234, 2999, 3000, 7777 })
                Assert.AreEqual(LiveDistricts.At(m), DistrictLooks.QuarterAt(m, -1), "endless at " + m);
            for (int id = 1; id <= 30; id++)
            {
                int w = LiveDistricts.ForStage(id);
                foreach (double m in new[] { 0.0, 600, 1800 }) Assert.AreEqual(w, DistrictLooks.QuarterAt(m, w), $"stage {id} keeps its world's quarter at {m} m");
            }
        }

        [Test] public void The_Old_Lane_Keeps_Its_Earlier_Obstacle_Pick()
        {
            foreach (var t in Moves3)
            {
                var g = DistrictLooks.General(t);
                for (int id = 0; id < 2000; id++)
                {
                    uint h = Hash(id);
                    string legacy = "v_" + g[(int)((h >> 18) % (uint)g.Length)] + "_" + (int)((h >> 9) % 3);
                    Assert.AreEqual(legacy, DistrictLooks.Pick(t, 0, h), $"{t} id {id}");
                }
            }
        }

        [Test] public void Each_New_Quarter_Mostly_Wears_Its_Own_Obstacles()
        {
            for (int q = 1; q < DistrictLooks.Quarters; q++)
                foreach (var t in Moves3)
                {
                    var own = new HashSet<string>(DistrictLooks.Own(t, q));
                    Assert.GreaterOrEqual(own.Count, 2, $"quarter {q} has at least two looks of its own for {t}");
                    int mine = 0, n = 3000; var seen = new HashSet<string>();
                    for (int id = 0; id < n; id++)
                    {
                        var p = DistrictLooks.Pick(t, q, Hash(id));
                        StringAssert.StartsWith("v_", p);
                        string look = p.Substring(2, p.LastIndexOf('_') - 2);
                        if (own.Contains(look)) { mine++; seen.Add(look); }
                        else CollectionAssert.Contains(DistrictLooks.General(t), look, "otherwise a general look");
                    }
                    double share = mine / (double)n;
                    Assert.That(share, Is.InRange(.58, .75), $"quarter {q} {t}: about two in three wear its own look");
                    Assert.AreEqual(own.Count, seen.Count, $"quarter {q} {t}: every own look comes by");
                }
        }

        [Test] public void Picks_Are_Deterministic_And_Only_For_The_Three_Moves()
        {
            for (int q = 0; q < 6; q++)
                for (int id = 0; id < 300; id++)
                    foreach (var t in Moves3) Assert.AreEqual(DistrictLooks.Pick(t, q, Hash(id)), DistrictLooks.Pick(t, q + 6, Hash(id)), "the quarter wraps");
            foreach (HazType t in Enum.GetValues(typeof(HazType)))
                if (Array.IndexOf(Moves3, t) < 0) Assert.AreEqual("", DistrictLooks.Pick(t, 3, 12345u), t + " keeps its own view");
        }

        [Test] public void Every_Look_Name_Is_Unique_And_Each_Quarter_Owns_Its_Own()
        {
            var all = new List<string>();
            all.AddRange(DistrictLooks.Jump); all.AddRange(DistrictLooks.Slide); all.AddRange(DistrictLooks.Block);
            for (int q = 0; q < DistrictLooks.Quarters; q++) { all.AddRange(DistrictLooks.OwnJump[q]); all.AddRange(DistrictLooks.OwnSlide[q]); all.AddRange(DistrictLooks.OwnBlock[q]); }
            Assert.AreEqual(all.Count, all.Distinct().Count(), "no look name twice: " + string.Join(",", all.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key)));
            foreach (var n in all) Assert.IsFalse(n.Contains("_") && !n.StartsWith("gas_"), n + ": the coat is read after the last underscore");
            Assert.AreEqual(0, DistrictLooks.OwnJump[0].Length + DistrictLooks.OwnSlide[0].Length + DistrictLooks.OwnBlock[0].Length, "the old lane is the street as it was");
            Assert.Greater(DistrictLooks.LookCount, 114, "more looks than before");
        }

        /// The Unity side cannot be compiled here, so check by text that HaraPalette has a builder case for every look name.
        [Test] public void Every_Look_Has_Its_Builder_In_The_Palette()
        {
            string dir = null; var d = new DirectoryInfo(Environment.CurrentDirectory);
            for (int i = 0; i < 8 && d != null && dir == null; i++, d = d.Parent)
                foreach (var rel in new[] { "Assets/MomNext/Runtime", "momnext/NextUnity/Assets/MomNext/Runtime", "NextUnity/Assets/MomNext/Runtime" })
                    if (Directory.Exists(Path.Combine(d.FullName, rel))) { dir = Path.Combine(d.FullName, rel); break; }
            Assert.IsNotNull(dir, "Runtime folder");
            var src = string.Concat(Directory.GetFiles(dir, "HaraPalette*.cs").Select(File.ReadAllText));
            var names = new List<string>();
            names.AddRange(DistrictLooks.Jump); names.AddRange(DistrictLooks.Slide); names.AddRange(DistrictLooks.Block);
            for (int q = 0; q < DistrictLooks.Quarters; q++) { names.AddRange(DistrictLooks.OwnJump[q]); names.AddRange(DistrictLooks.OwnSlide[q]); names.AddRange(DistrictLooks.OwnBlock[q]); }
            foreach (var n in names) StringAssert.Contains("case \"" + n + "\":", src, n + " has its builder");
        }

        // ---------------------------------------------------------------- light

        [Test] public void The_Old_Lane_Light_Is_The_Scene_s_Own()
        {
            foreach (var v in DistrictLooks.Tone(0).Values().Take(16)) Assert.AreEqual(1f, v, 1e-6f);
            Assert.AreEqual(0f, DistrictLooks.Tone(0).Lamp);
            foreach (double m in new[] { 0.0, 100, 479 }) CollectionAssert.AreEqual(DistrictLooks.Tone(0).Values(), DistrictLooks.ToneAt(m, -1).Values(), "the run starts in the old lane's light");
        }

        [Test] public void Each_Quarter_Has_Its_Own_Gentle_Light()
        {
            var tones = Enumerable.Range(0, 6).Select(q => DistrictLooks.Tone(q).Values()).ToList();
            for (int a = 0; a < 6; a++)
            {
                foreach (var v in tones[a].Take(16)) Assert.That(v, Is.InRange(.62f, 1.15f), $"quarter {a}: subtle enough to keep the street readable");
                Assert.That(tones[a][16], Is.InRange(0f, 1f), "lamp floor");
                for (int b = a + 1; b < 6; b++)
                    Assert.Greater(tones[a].Zip(tones[b], (x, y) => Math.Abs(x - y)).Sum(), .25, $"quarters {a} and {b} look different");
            }
            Assert.Greater(DistrictLooks.Tone(3).Lamp, DistrictLooks.Tone(1).Lamp, "the bazaar's lanterns glow, the seaside noon needs none");
        }

        [Test] public void The_Light_Blends_Over_Forty_Metres_At_Each_Border()
        {
            for (int k = 1; k <= 7; k++)
            {
                double border = k * LiveDistricts.Metres;
                int before = LiveDistricts.At(border - 1), after = LiveDistricts.At(border + 1);
                CollectionAssert.AreEqual(DistrictLooks.Tone(before).Values(), DistrictLooks.ToneAt(border - 21, -1).Values(), "before the blend");
                CollectionAssert.AreEqual(DistrictLooks.Tone(after).Values(), DistrictLooks.ToneAt(border + 21, -1).Values(), "after the blend");
                var mid = DistrictLooks.ToneAt(border, -1).Values(); var a = DistrictLooks.Tone(before).Values(); var b = DistrictLooks.Tone(after).Values();
                for (int i = 0; i < mid.Length; i++) Assert.AreEqual((a[i] + b[i]) / 2, mid[i], 1e-4, "half way at the border");
                float[] last = DistrictLooks.ToneAt(border - 30, -1).Values();
                for (double m = border - 30; m <= border + 30; m += .5)
                {
                    var v = DistrictLooks.ToneAt(m, -1).Values();
                    for (int i = 0; i < v.Length; i++) Assert.Less(Math.Abs(v[i] - last[i]), .03, $"smooth at {m:0.0} m");
                    last = v;
                }
            }
        }

        [Test] public void A_Stage_World_Keeps_Its_Light_All_The_Way()
        {
            for (int q = 0; q < 6; q++)
                foreach (double m in new[] { 0.0, 499, 500, 501, 2500 })
                    CollectionAssert.AreEqual(DistrictLooks.Tone(q).Values(), DistrictLooks.ToneAt(m, q).Values());
        }
    }
}
