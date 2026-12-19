using UnityEngine;

namespace MomNext
{
    /// Made-up quarters along the run, so a long run does not look the same all the way: every 500 m (Core LiveDistricts) the walls,
    /// shutters and awnings of the street chunks take another colour set, and (round v5, rush6) each chunk switches on its
    /// quarter's own buildings, pavement things and decor (DistrictLookSet), and the light blends into the quarter's own
    /// (DistrictLook.Tone, Weather.cs). A campaign stage keeps its world's quarter (DistrictLook.Fixed). Only the look changes, never the street plan,
    /// and none of the quarters is a real place. A quarter's name shows once when the kid runs into it, with its own live
    /// things on the street (Core/EndlessDirector.Live.cs: doors and balls in the old lane, cars at the seaside, carts in the
    /// market...) and a tip under the name (HaraGame.Live.cs).
    public sealed class Districts : MonoBehaviour
    {
        public Transform Runner;
        public HaraHud Hud;
        public float Length = Core.EndlessDirector.StageMetres;

        struct Look { public uint[] Walls, Shutters; public Color Awning, Stone; }
        // Round v5 (the street's new look): each quarter paints the houses' plaster (plaster_v0..5) and shutters (shutter_v0..3,
        // doors too) with its own set of colours, so houses side by side differ and each quarter has its own mood.
        static readonly Look[] Looks =
        {
            new Look { Walls = new uint[] { 0xF2E4C6, 0xF2B48E, 0xA9DCC4, 0xA6CDEB, 0xF4DC8C, 0xEBB1B4 }, Shutters = new uint[] { 0x2BA6A0, 0x4F9E5B, 0x3D73BD, 0x2E8FB0 },
                       Awning = Color.white, Stone = Color.white },                                                                                                    // the old lane: cream, peach, mint, sky, butter, rose
            new Look { Walls = new uint[] { 0xF5F2EA, 0x9ED0EE, 0x9FE0DA, 0xEED9B4, 0xC9E3F2, 0xB8E6D0 }, Shutters = new uint[] { 0x2F6FC9, 0x1E9DB0, 0x3C5FA8, 0x27A39A },
                       Awning = new Color(.55f, 1f, 1f), Stone = new Color(.95f, .98f, 1.05f) },                                                                         // the seaside quarter: whitewash and blues
            new Look { Walls = new uint[] { 0xF4B37E, 0xF3D27A, 0xDCD9A2, 0xA6D7A9, 0xE59B72, 0xF1E0BC }, Shutters = new uint[] { 0x3F8F46, 0x6E8F3A, 0x2BA6A0, 0xA04A32 },
                       Awning = new Color(1.1f, .7f, .55f), Stone = new Color(1.05f, .92f, .8f) },                                                                       // the green market: apricot, saffron, olive
            new Look { Walls = new uint[] { 0xE3967A, 0xE7B55E, 0xE7A1A6, 0xC9A2C4, 0xF2C66A, 0xF0DDBB }, Shutters = new uint[] { 0x3B4DA0, 0x2F7F5A, 0x8E3036, 0x2397A0 },
                       Awning = new Color(1.2f, .45f, .4f), Stone = new Color(1.02f, .93f, .88f) },                                                                      // the lantern bazaar: terracotta, ochre, rose
            new Look { Walls = new uint[] { 0xF2B6C6, 0xCDB9E6, 0xF6E8D2, 0xBFE5D2, 0xF5C2A0, 0xF7F3EE }, Shutters = new uint[] { 0x7D6BC2, 0x6FA58A, 0x4C8CCF, 0xC25B7E },
                       Awning = new Color(1.15f, .75f, .95f), Stone = new Color(1.05f, .97f, 1f) },                                                                      // jasmine quarter: pink, lilac, white
            new Look { Walls = new uint[] { 0xE9D4A9, 0xE3C28E, 0xF1E3C5, 0xF0C9A6, 0xD9CDB8, 0xF2DB98 }, Shutters = new uint[] { 0x2E8C85, 0x4E8F4E, 0x3F6FB0, 0x8A5A34 },
                       Awning = new Color(.85f, 1.05f, .75f), Stone = new Color(.95f, .88f, .75f) },                                                                     // the stone steps: honey limestone
        };
        public const int WallVariants = 6, ShutterVariants = 4;
        static Color Hex(uint h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);
        /// A quarter's colour for wall variant v (plaster_v{v}); quarter 0's are the materials' own colours.
        public static Color WallColor(int district, int v) { var w = Looks[district % Looks.Length].Walls; return Hex(w[((v % w.Length) + w.Length) % w.Length]); }
        public static Color ShutterColor(int district, int v) { var w = Looks[district % Looks.Length].Shutters; return Hex(w[((v % w.Length) + w.Length) % w.Length]); }

        /// World z where the endless run's metre 0 is (HaraGame sets it), so the looks change where the stages do.
        public float Origin;

        float[] _painted; MaterialPropertyBlock _mpb;
        DistrictLookSet[][] _sets;
        float _originSeen = float.NaN; int _fixedSeen = -2;

        public static int Index(float z, float length) => z < 0 ? 0 : (int)(z / length) % Looks.Length;
        public static int Count => Looks.Length;

        /// The quarter a chunk starting near this z (metres into the run) shows: the stage world's when one is fixed.
        int QuarterOf(float metres) => DistrictLook.Fixed >= 0 ? DistrictLook.Fixed % Looks.Length : Index(metres, Length);

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _painted = new float[transform.childCount];
            _sets = new DistrictLookSet[_painted.Length][];
            for (int i = 0; i < _painted.Length; i++)
            {
                _painted[i] = float.NaN;
                _sets[i] = transform.GetChild(i).GetComponentsInChildren<DistrictLookSet>(true);
            }
        }

        void LateUpdate()
        {
            if (_painted == null) return;
            if (Origin != _originSeen || DistrictLook.Fixed != _fixedSeen)
            {   // a new run (or a stage world): every chunk shows its quarter again, even where it has not moved
                _originSeen = Origin; _fixedSeen = DistrictLook.Fixed;
                for (int i = 0; i < _painted.Length; i++) _painted[i] = float.NaN;
            }
            for (int i = 0; i < _painted.Length && i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.position.z == _painted[i]) continue;
                _painted[i] = c.position.z;
                int q = QuarterOf(c.position.z + 15f - Origin);
                Show(i, q);
                Paint(c, Looks[q]);
            }
            // the quarter's light where the runner is, blended across each border (Weather.cs applies it)
            if (Runner) DistrictLook.Tone = Core.DistrictLooks.ToneAt(Runner.position.z - Origin, DistrictLook.Fixed);
            // the banner comes from the director's "stage:N" (HaraGame), with the stage's reward
        }

        /// Switches a chunk to its quarter's own dressing (the old lane's when it has none for this quarter).
        void Show(int i, int q)
        {
            var sets = _sets[i];
            if (sets == null || sets.Length == 0) return;
            bool has = false;
            foreach (var s in sets) if (s != null && s.Quarter == q) has = true;
            int want = has ? q : 0;
            foreach (var s in sets)
            {
                if (s == null) continue;
                bool on = s.Quarter == want;
                if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on);
            }
        }

        void Paint(Transform chunk, Look look)
        {
            foreach (var r in chunk.GetComponentsInChildren<MeshRenderer>(false))   // the base and the quarter's own dressing (the others are off)
            {
                var m = r.sharedMaterial;
                if (m == null || !r.name.StartsWith("Merged_") || !m.HasProperty("_BaseColor")) continue;
                var k = m.name;
                int v = Variant(k);
                if (v >= 0)
                {   // the house colours: absolute, one per variant
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor", k[0] == 'p' ? Hex(look.Walls[v % look.Walls.Length]) : Hex(look.Shutters[v % look.Shutters.Length]));
                    r.SetPropertyBlock(_mpb);
                    continue;
                }
                Color tint = k.StartsWith("awning") || k.StartsWith("fabric") ? look.Awning
                    : k == "stone" ? look.Stone : Color.white;
                if (tint == Color.white) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                r.SetPropertyBlock(_mpb);
            }
        }

        /// The variant number of a district material ("plaster_v3" -> 3, "shutter_v1" -> 1), or -1.
        static int Variant(string name)
        {
            if ((name.StartsWith("plaster_v") || name.StartsWith("shutter_v")) && name.Length > 9 && char.IsDigit(name[9])) return name[9] - '0';
            return -1;
        }
    }
}
