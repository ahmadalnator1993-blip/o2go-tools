using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Each quarter (Districts, one per EndlessDirector stage) has its own obstacles: the same three moves (jump, slide,
    /// change lane) with the quarter's own things in the way, Meshy props from momnext/Meshy/cast.json ("type": "prop").
    /// The old lane keeps the street kit. A prop is fitted into the box its move needs, so the rule never changes with the look.
    public sealed partial class HaraPalette
    {
        // per quarter 0..5; "" keeps the kit model or the primitive
        static readonly string[] JumpProps = { "", "prop_crates", "prop_sacks", "prop_pots", "prop_tyres", "prop_crates" };
        static readonly string[] BlockProps = { "", "prop_veg_cart", "prop_barrels", "prop_bread_cart", "prop_veg_cart", "prop_barrels" };
        static readonly string[] SlideProps = { "", "", "prop_lanterns", "prop_sign", "prop_lanterns", "prop_sign" };

        readonly Dictionary<string, Stack<GameObject>> _propPool = new Dictionary<string, Stack<GameObject>>();

        static string PropFor(HazType t, int quarter)
        {
            quarter = ((quarter % 6) + 6) % 6;
            switch (t)
            {
                case HazType.Box: return JumpProps[quarter];
                case HazType.Wall: return BlockProps[quarter];
                case HazType.Rug: return SlideProps[quarter];
            }
            return "";
        }

        /// The quarter's prop for an obstacle at this many metres into the run; about one in four keeps the kit look,
        /// so the quarter's things read as new without the player losing the shapes they already know.
        public static string Variant(HazType t, double metres, int id)
        {
            int q = DistrictLook.QuarterAt(metres);   // a campaign stage keeps its world's quarter (DistrictLook.Fixed)
            uint hash = (uint)id * 2654435761u;
            var p = PropFor(t, q);
            // the quarter's Meshy prop a third of the time, else one of its six built looks (HaraPalette.Variety.cs)
            if (p.Length > 0 && HeroModels.Has(p) && (hash >> 28) % 3 == 0) return p;
            return Look(t, q, hash);
        }

        public GameObject Get(HazType t, string prop)
        {
            if (string.IsNullOrEmpty(prop)) return Get(t);
            if (_root == null) _root = new GameObject("Hazards").transform;
            string key = t + "#" + prop;
            if (_propPool.TryGetValue(key, out var s) && s.Count > 0) { var g = s.Pop(); g.SetActive(true); return g; }
            var go = prop == "bus" ? BuildBus(t) : prop == "walker" ? BuildWalker() : prop == KaakProp ? BuildKaak() : prop.StartsWith("v_") ? BuildLook(t, prop)
                : prop.StartsWith("live_") ? BuildLive(t, prop) : BuildProp(t, prop);   // the live street's views (HaraPalette.Live.cs)
            if (go == null) return Get(t);
            go.transform.SetParent(_root, false); go.name = key; return go;
        }

        /// Releases a view by its name: "Box" for the usual look, "Box#prop_crates" for a quarter's prop.
        public void Release(string name, GameObject g)
        {
            int c = name.IndexOf('#');
            if (c < 0) { Release((HazType)System.Enum.Parse(typeof(HazType), name), g); return; }
            g.SetActive(false);
            if (!_propPool.TryGetValue(name, out var s)) _propPool[name] = s = new Stack<GameObject>();
            s.Push(g);
        }

        /// The dark spot on the lane that tells where a falling pot will land (MoveKinds.Drop).
        public GameObject DropShadow()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>());
            g.name = "dropShadow"; g.transform.localEulerAngles = new Vector3(90, 0, 0);
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = Or(Shadow, Warning);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return g;
        }

        /// A neighbour crossing the street with her shopping (MoveKinds.Walker): change lane, like a cart.
        GameObject BuildWalker()
        {
            var root = new GameObject(); var r = root.transform;
            var w = new GameObject("walker").transform; w.SetParent(r, false);
            int pick = Random.Range(0, 2);
            var p = Person(pick == 0 ? "guest_woman1" : "guest_man1", w, Vector3.zero, pick == 0 ? new Color(.85f, .3f, .45f) : new Color(.25f, .45f, .8f), "Walk");
            p.name = "person";
            foreach (var sx in new[] { -.42f, .42f })
            {   // a full shopping bag in each hand
                var bag = Prim(PrimitiveType.Cube, w, new Vector3(sx, .45f, .05f), new Vector3(.26f, .34f, .16f), Or(Awning, Festive));
                Tint(bag, sx < 0 ? new Color(.95f, .95f, .9f) : new Color(.3f, .7f, .35f));
                Prim(PrimitiveType.Sphere, w, new Vector3(sx, .66f, .05f), new Vector3(.2f, .12f, .14f), Or(Pickup, Glass));   // the vegetables on top
            }
            Ground(r, 2.6f);
            AddGlow(HazType.Wall, r);
            return root;
        }

        GameObject BuildProp(HazType t, string prop)
        {
            var prefab = HeroModels.Prefab(prop); if (prefab == null) return null;
            // the box each move needs: width across the lane, height, depth, and where its bottom sits
            Vector3 box; float bottom;
            switch (t)
            {
                case HazType.Box: box = new Vector3(1.5f, .72f, 1.0f); bottom = 0; break;
                case HazType.Wall: box = new Vector3(1.6f, 1.95f, 1.5f); bottom = 0; break;
                default: box = new Vector3(1.8f, .8f, .5f); bottom = 1.08f; break;   // Rug: above the slide, under the jump
            }
            var root = new GameObject(); var r = root.transform;
            var m = Instantiate(prefab, r, false);
            foreach (var a in m.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            var rs = m.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { Destroy(root); return null; }
            var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
            if (b.size.z > b.size.x * 1.15f) { m.transform.localRotation = Quaternion.Euler(0, 90, 0); b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); }
            float s = Mathf.Min(box.x / Mathf.Max(b.size.x, 1e-3f), box.y / Mathf.Max(b.size.y, 1e-3f), box.z / Mathf.Max(b.size.z, 1e-3f));
            if (t == HazType.Rug) s = Mathf.Min(box.x / Mathf.Max(b.size.x, 1e-3f), box.y / Mathf.Max(b.size.y, 1e-3f));   // a sign or a beam may be thin
            m.transform.localScale = Vector3.one * s;
            b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
            m.transform.localPosition += new Vector3(-b.center.x, bottom - b.min.y, -b.center.z);
            if (t == HazType.Rug)
            {   // two posts hold the overhead things, so it reads as something to duck under
                foreach (var px in new[] { -1.0f, 1.0f }) Prim(PrimitiveType.Cylinder, r, new Vector3(px, 1.0f, 0), new Vector3(.06f, 1.0f, .06f), Wall);
                Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1.98f, 0), new Vector3(.04f, 1.02f, .04f), Wall, new Vector3(0, 0, 90));
            }
            else Ground(r, t == HazType.Wall ? 2.6f : 2.2f);
            AddGlow(t, r);
            return root;
        }
    }
}
