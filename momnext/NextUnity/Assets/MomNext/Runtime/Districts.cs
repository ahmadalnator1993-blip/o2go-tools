using UnityEngine;

namespace MomNext
{
    /// Made-up quarters along the run, so a long run does not look the same all the way: every 500 m (Core LiveDistricts) the walls,
    /// shutters and awnings of the street chunks take another colour set. Only the look changes, never the street plan,
    /// and none of the quarters is a real place. A quarter's name shows once when the kid runs into it, with its own live
    /// things on the street (Core/EndlessDirector.Live.cs: doors and balls in the old lane, cars at the seaside, carts in the
    /// market...) and a tip under the name (HaraGame.Live.cs).
    public sealed class Districts : MonoBehaviour
    {
        public Transform Runner;
        public HaraHud Hud;
        public float Length = Core.EndlessDirector.StageMetres;

        struct Look { public Color Plaster, Shutter, Awning, Stone; }
        static readonly Look[] Looks =
        {
            new Look { Plaster = Color.white, Shutter = Color.white, Awning = Color.white, Stone = Color.white },                           // the old lane
            new Look { Plaster = new Color(.92f, 1f, 1.12f), Shutter = new Color(.45f, .7f, 1.15f), Awning = new Color(.55f, 1f, 1f), Stone = new Color(.95f, .98f, 1.05f) },   // the seaside quarter
            new Look { Plaster = new Color(1.08f, .86f, .66f), Shutter = new Color(.62f, .95f, .55f), Awning = new Color(1.1f, .7f, .55f), Stone = new Color(1.05f, .92f, .8f) }, // the green market
            new Look { Plaster = new Color(.78f, .74f, 1f), Shutter = new Color(1.15f, .8f, .35f), Awning = new Color(1.2f, .45f, .4f), Stone = new Color(.85f, .82f, .95f) },     // the lantern bazaar
            new Look { Plaster = new Color(1.1f, .9f, .95f), Shutter = new Color(.75f, .55f, .95f), Awning = new Color(1.15f, .75f, .95f), Stone = new Color(1.05f, .97f, 1f) },  // jasmine quarter
            new Look { Plaster = new Color(1.02f, .93f, .78f), Shutter = new Color(.5f, .75f, .7f), Awning = new Color(.85f, 1.05f, .75f), Stone = new Color(.95f, .88f, .75f) },   // the stone steps
        };
        /// World z where the endless run's metre 0 is (HaraGame sets it), so the looks change where the stages do.
        public float Origin;

        float[] _painted; MaterialPropertyBlock _mpb;

        public static int Index(float z, float length) => z < 0 ? 0 : (int)(z / length) % Looks.Length;
        public static int Count => Looks.Length;

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _painted = new float[transform.childCount];
            for (int i = 0; i < _painted.Length; i++) _painted[i] = float.NaN;
        }

        void LateUpdate()
        {
            if (_painted == null) return;
            for (int i = 0; i < _painted.Length && i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.position.z == _painted[i]) continue;
                _painted[i] = c.position.z;
                Paint(c, Looks[Index(c.position.z + 15f - Origin, Length)]);
            }
            // the banner comes from the director's "stage:N" (HaraGame), with the stage's reward
        }

        void Paint(Transform chunk, Look look)
        {
            foreach (var r in chunk.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (m == null || !r.name.StartsWith("Merged_") || !m.HasProperty("_BaseColor")) continue;
                var k = m.name;
                Color tint = k.StartsWith("plaster") || k == "white" ? look.Plaster
                    : k.StartsWith("shutter") ? look.Shutter
                    : k.StartsWith("awning") || k.StartsWith("fabric") ? look.Awning
                    : k == "stone" ? look.Stone : Color.white;
                if (tint == Color.white) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
