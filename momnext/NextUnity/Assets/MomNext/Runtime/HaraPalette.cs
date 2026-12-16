using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Materials from Design/03-Art-Audio.md, made by the editor builder so they are referenced (and included) in the build.
    /// limestone streets, petrol-blue awnings, cyan pickups, amber striped low boxes, plum overhead rugs with chevrons.
    public sealed class HaraPalette : MonoBehaviour
    {
        public Material Limestone, Asphalt, Awning, Pickup, AmberBox, PlumRug, Wall, Melon, Slipper, Warning, Door, Glass, Fade;

        readonly Dictionary<HazType, Stack<GameObject>> _pool = new Dictionary<HazType, Stack<GameObject>>();
        Transform _root;

        public GameObject Get(HazType t)
        {
            if (_root == null) { _root = new GameObject("Hazards").transform; }
            if (_pool.TryGetValue(t, out var s) && s.Count > 0) { var g = s.Pop(); g.SetActive(true); return g; }
            var go = Build(t); go.transform.SetParent(_root, false); go.name = t.ToString(); return go;
        }

        public void Release(HazType t, GameObject g)
        {
            g.SetActive(false);
            if (!_pool.TryGetValue(t, out var s)) _pool[t] = s = new Stack<GameObject>();
            s.Push(g);
        }

        static GameObject Prim(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(p);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        GameObject Build(HazType t)
        {
            var root = new GameObject(); var r = root.transform;
            switch (t)
            {
                case HazType.Box:       // amber striped low box: jump
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .25f, 0), new Vector3(1.5f, .5f, .9f), AmberBox);
                    for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .5f, .26f, -.46f), new Vector3(.18f, .52f, .02f), Wall);
                    break;
                case HazType.Rug:       // plum rug hanging overhead with chevrons: slide
                    Prim(PrimitiveType.Cube, r, new Vector3(0, 1.45f, 0), new Vector3(1.7f, .9f, .06f), PlumRug);
                    for (int i = -2; i <= 2; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .32f, 1.2f, -.04f), new Vector3(.22f, .06f, .02f), Pickup, new Vector3(0, 0, 45));
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1.92f, 0), new Vector3(.03f, 1.1f, .03f), Wall, new Vector3(0, 0, 90));
                    break;
                case HazType.Wall:      // cart or stacked crates: change lane
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .8f, 0), new Vector3(1.5f, 1.6f, 1.2f), Wall);
                    Prim(PrimitiveType.Cube, r, new Vector3(0, 1.65f, 0), new Vector3(1.6f, .1f, 1.3f), Awning);
                    break;
                case HazType.Throw:     // slipper with a red shadow warning on the lane
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, .02f, 0), new Vector3(1.3f, .01f, 1.3f), Warning).name = "shadow";
                    Prim(PrimitiveType.Capsule, r, new Vector3(0, 1.2f, 0), new Vector3(.25f, .12f, .55f), Slipper, new Vector3(90, 0, 0)).name = "slipper";
                    break;
                case HazType.Melon:
                    Prim(PrimitiveType.Sphere, r, new Vector3(0, .45f, 0), Vector3.one * .9f, Melon).name = "melon";
                    break;
                case HazType.Pickup:
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, .9f, 0), new Vector3(.45f, .04f, .45f), Pickup, new Vector3(90, 0, 0)).name = "spin";
                    break;
                case HazType.Bell:      // a neighbour's door with a bell on the outside lane
                    Prim(PrimitiveType.Cube, r, new Vector3(1.4f, 1.2f, 0), new Vector3(.2f, 2.4f, 1.3f), Door);
                    Prim(PrimitiveType.Sphere, r, new Vector3(1.25f, 1.35f, -.4f), Vector3.one * .16f, AmberBox).name = "bell";
                    break;
            }
            return root;
        }
    }
}
