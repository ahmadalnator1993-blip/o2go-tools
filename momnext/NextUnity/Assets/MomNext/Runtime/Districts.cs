using UnityEngine;

namespace MomNext
{
    /// Made-up quarters along the run, so a long run does not look the same all the way: every 600 m the walls,
    /// shutters and awnings of the street chunks take another colour set. Only the look changes, never the street plan,
    /// and none of the quarters is a real place. A quarter's name shows once when the kid runs into it.
    public sealed class Districts : MonoBehaviour
    {
        public Transform Runner;
        public HaraHud Hud;
        public float Length = 600f;

        struct Look { public Color Plaster, Shutter, Awning, Stone; }
        static readonly Look[] Looks =
        {
            new Look { Plaster = Color.white, Shutter = Color.white, Awning = Color.white, Stone = Color.white },                           // the old lane
            new Look { Plaster = new Color(.92f, 1f, 1.12f), Shutter = new Color(.45f, .7f, 1.15f), Awning = new Color(.55f, 1f, 1f), Stone = new Color(.95f, .98f, 1.05f) },   // the seaside quarter
            new Look { Plaster = new Color(1.08f, .86f, .66f), Shutter = new Color(.62f, .95f, .55f), Awning = new Color(1.1f, .7f, .55f), Stone = new Color(1.05f, .92f, .8f) }, // the green market
        };

        float[] _painted; MaterialPropertyBlock _mpb; int _shown = -1;

        public static int Index(float z, float length) => z < 0 ? 0 : (int)(z / length) % Looks.Length;

        void Start()
        {
            _mpb = new MaterialPropertyBlock();
            _painted = new float[transform.childCount];
            for (int i = 0; i < _painted.Length; i++) _painted[i] = float.NaN;
        }

        Look? stageLook;
        public void SetStage(Color accent){
            stageLook=new Look{Plaster=Color.Lerp(Color.white,accent,.37f),Shutter=Color.Lerp(Color.white,accent,.71f),
              Awning=Color.Lerp(Color.white,accent,.67f),Stone=Color.Lerp(Color.white,accent,.18f)};
            if(_painted!=null)for(int i=0;i<_painted.Length;i++)_painted[i]=float.NaN;
        }
        void LateUpdate()
        {
            if (_painted == null) return;
            for (int i = 0; i < _painted.Length && i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c.position.z == _painted[i]) continue;
                _painted[i] = c.position.z;
                Paint(c, stageLook??Looks[Index(c.position.z + 15f, Length)]);
            }
            if (stageLook.HasValue||Runner == null || Hud == null) return;
            int d = Index(Runner.position.z, Length);
            if (d != _shown) { if (_shown >= 0) Hud.CueKey("district_" + d, 2.2f); _shown = d; }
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
