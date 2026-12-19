using System;

namespace MomNext.Core
{
    /// Round v5 (rush6), Ahmad 19 Dec: «كل طور وكل مرحلة وكل مدينة إلها عماراتها، حواجزها، سياراتها... الأضواء والزينة والشوارع
    /// بكل مرحلة تميز المرحلة عن الأخرى». Each of the six made-up quarters of the run (LiveDistricts, every 500 m; a campaign
    /// stage keeps its world's quarter all the way) wears its own obstacles and its own light. Only the look: the obstacle's
    /// move, footprint and height never change with its quarter (HaraPalette builds every look into its move's box).
    ///
    /// Presentation rules only, deterministic, so the run's seed never depends on them.
    public static class DistrictLooks
    {
        public const int Quarters = LiveDistricts.Count;

        /// The quarter whose look a thing at this many metres into the run wears: a campaign stage's world quarter when one is
        /// fixed (0..5), else the endless run's quarter at that distance.
        public static int QuarterAt(double metres, int fixedQuarter)
            => fixedQuarter >= 0 ? fixedQuarter % Quarters : LiveDistricts.At(metres);

        // ---------------------------------------------------------------- obstacles

        /// The street's general looks (HaraPalette.Variety.cs), shared by every quarter; the old lane draws only from these.
        public static readonly string[] Jump = { "crates", "sandbags", "melons", "gas_lying", "tyres", "bread", "pots", "bricks", "cones", "jerrycans", "pipes", "bike", "teatray", "bags" };
        public static readonly string[] Slide = { "bunting", "banner", "lanterns", "ladder", "awning", "carpet", "branch", "sign", "shade", "scaffold" };
        public static readonly string[] Block = { "vegcart", "falafel", "tank", "bin", "scooters", "sofa", "wardrobe", "freezer", "gascage", "mattress", "barrels", "clothes", "dish", "pallet" };

        /// Each quarter's own looks (HaraPalette.DistrictLooks.cs builds them): 0 the old lane (none of its own: the street as
        /// it was), 1 the seaside, 2 the green market, 3 the lantern bazaar, 4 the jasmine quarter, 5 the stone steps.
        public static readonly string[][] OwnJump =
        {
            new string[0],
            new[] { "cooler", "fishcrates", "nets" },
            new[] { "vegcrates", "sacks", "melonpile" },
            new[] { "carpetrolls", "copperpots", "spicesacks" },
            new[] { "planters", "barrow", "flowerbox" },
            new[] { "jars", "oiltins", "stonepile" },
        };
        public static readonly string[][] OwnSlide =
        {
            new string[0],
            new[] { "beachshade", "fishline" },
            new[] { "garlic", "marketshade" },
            new[] { "fabric", "brasslamps" },
            new[] { "pergola", "garland" },
            new[] { "olivebranch", "vine" },
        };
        public static readonly string[][] OwnBlock =
        {
            new string[0],
            new[] { "umbrellas", "fishstack", "dinghy" },
            new[] { "meloncart", "cratetower", "producecart" },
            new[] { "carpetrack", "potshelf", "spicecart" },
            new[] { "flowercart", "toolrack", "hedgebox" },
            new[] { "oldcart", "jarrack", "tinwall" },
        };

        /// Out of three obstacles in a quarter of its own, this many wear the quarter's own look; the rest keep a general one,
        /// so the shapes the player already knows still come by.
        public const int OwnShare = 2;
        public const int Coats = 3;

        public static string[] General(HazType t) => t == HazType.Box ? Jump : t == HazType.Rug ? Slide : t == HazType.Wall ? Block : null;

        public static string[] Own(HazType t, int quarter)
        {
            int q = ((quarter % Quarters) + Quarters) % Quarters;
            return t == HazType.Box ? OwnJump[q] : t == HazType.Rug ? OwnSlide[q] : t == HazType.Wall ? OwnBlock[q] : null;
        }

        /// The look name ("v_<look>_<coat>") for a jump, duck or dodge obstacle in this quarter, from its hash; "" for any other
        /// kind of hazard. The old lane keeps exactly its earlier pick (every general look, the quarter shifting which lead).
        public static string Pick(HazType t, int quarter, uint hash)
        {
            var general = General(t); if (general == null) return "";
            int q = ((quarter % Quarters) + Quarters) % Quarters;
            int coat = (int)((hash >> 9) % Coats);
            var own = Own(t, q);
            if (own.Length > 0 && (hash >> 24) % 3 < OwnShare)
                return "v_" + own[(int)(((hash >> 18) ^ (hash >> 3)) % (uint)own.Length)] + "_" + coat;
            int idx = (int)(((hash >> 18) + (uint)(q * 5)) % (uint)general.Length);
            return "v_" + general[idx] + "_" + coat;
        }

        /// Every look name of one move, general and own, each once.
        public static int LookCount
        {
            get
            {
                int n = Jump.Length + Slide.Length + Block.Length;
                for (int q = 0; q < Quarters; q++) n += OwnJump[q].Length + OwnSlide[q].Length + OwnBlock[q].Length;
                return n * Coats;
            }
        }

        // ---------------------------------------------------------------- light

        /// How far before and after a quarter's border its light blends into the next one's (metres, in all).
        public const double BlendMetres = 40;

        /// Each quarter's light, as gentle multipliers on the time of day's own (Weather.cs keeps night and rain working on top):
        /// sun colour and strength, the sky, horizon and ground ambient, the fog, the skybox tint, and a floor for the lamps'
        /// glow (the bazaar's lanterns are lit even by day). 0 the old lane is the scene's own warm afternoon.
        public static DistrictTone Tone(int quarter)
        {
            switch (((quarter % Quarters) + Quarters) % Quarters)
            {
                case 1: return new DistrictTone(.95f, 1f, 1.08f, 1.1f, .98f, 1.03f, 1.1f, .95f, 1f, 1.06f, .9f, .97f, 1.06f, .88f, 1f, 1.12f, 0f);         // the seaside: bright cool noon
                case 2: return new DistrictTone(1.03f, .98f, .88f, 1.04f, 1.03f, 1f, .92f, 1.04f, .99f, .9f, 1.02f, .99f, .9f, 1f, .98f, .94f, 0f);          // the green market: warm morning
                case 3: return new DistrictTone(1.08f, .88f, .7f, .94f, 1.05f, .92f, .8f, 1.07f, .93f, .8f, 1.06f, .9f, .74f, 1.06f, .92f, .82f, .55f);       // the lantern bazaar: golden late afternoon
                case 4: return new DistrictTone(1.05f, .86f, .92f, .9f, 1.04f, .92f, 1.02f, 1.05f, .9f, .97f, 1.05f, .88f, .95f, 1.04f, .9f, 1f, .3f);         // the jasmine quarter: soft pink evening
                case 5: return new DistrictTone(1.1f, .87f, .64f, .93f, 1.06f, .93f, .8f, 1.07f, .92f, .78f, 1.07f, .9f, .72f, 1.08f, .9f, .8f, .35f);         // the stone steps: honey sunset
                default: return DistrictTone.Identity;                                                                                                    // the old lane: warm afternoon as built
            }
        }

        /// The light at this many metres into the run: the quarter's own, blended over BlendMetres across each border.
        public static DistrictTone ToneAt(double metres, int fixedQuarter)
        {
            if (fixedQuarter >= 0) return Tone(fixedQuarter);
            double L = LiveDistricts.Metres, half = BlendMetres * .5;
            if (metres < L - half) return Tone(0);
            double border = Math.Round(metres / L) * L;   // the nearest border
            double d = metres - border;
            if (d < -half || d > half) return Tone(LiveDistricts.At(metres));
            double u = (d + half) / BlendMetres;
            u = u * u * (3 - 2 * u);
            return DistrictTone.Lerp(Tone(LiveDistricts.At(border - 1)), Tone(LiveDistricts.At(border + 1)), (float)u);
        }
    }

    /// Multipliers on the light (1 keeps the time of day's own), and the lamps' glow floor (0..1).
    public struct DistrictTone
    {
        public float SunR, SunG, SunB, SunPow, SkyR, SkyG, SkyB, EqR, EqG, EqB, FogR, FogG, FogB, TintR, TintG, TintB, Lamp;

        public DistrictTone(float sunR, float sunG, float sunB, float sunPow, float skyR, float skyG, float skyB, float eqR, float eqG, float eqB,
            float fogR, float fogG, float fogB, float tintR, float tintG, float tintB, float lamp)
        {
            SunR = sunR; SunG = sunG; SunB = sunB; SunPow = sunPow; SkyR = skyR; SkyG = skyG; SkyB = skyB; EqR = eqR; EqG = eqG; EqB = eqB;
            FogR = fogR; FogG = fogG; FogB = fogB; TintR = tintR; TintG = tintG; TintB = tintB; Lamp = lamp;
        }

        public static readonly DistrictTone Identity = new DistrictTone(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0);

        /// The multipliers as one list (Lamp last), for the tests and the blends.
        public float[] Values() => new[] { SunR, SunG, SunB, SunPow, SkyR, SkyG, SkyB, EqR, EqG, EqB, FogR, FogG, FogB, TintR, TintG, TintB, Lamp };

        public static DistrictTone Lerp(DistrictTone a, DistrictTone b, float t)
        {
            float L(float x, float y) => x + (y - x) * t;
            return new DistrictTone(L(a.SunR, b.SunR), L(a.SunG, b.SunG), L(a.SunB, b.SunB), L(a.SunPow, b.SunPow), L(a.SkyR, b.SkyR), L(a.SkyG, b.SkyG), L(a.SkyB, b.SkyB),
                L(a.EqR, b.EqR), L(a.EqG, b.EqG), L(a.EqB, b.EqB), L(a.FogR, b.FogR), L(a.FogG, b.FogG), L(a.FogB, b.FogB), L(a.TintR, b.TintR), L(a.TintG, b.TintG), L(a.TintB, b.TintB), L(a.Lamp, b.Lamp));
        }
    }
}
