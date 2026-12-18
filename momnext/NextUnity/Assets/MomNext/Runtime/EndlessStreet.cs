using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Places the endless section set pieces along the street as the plan reaches view, and recycles them behind the runner.
    /// The base street (road, houses, shops) keeps leapfrogging in StreetLoop; these pieces sit on top of it.
    /// Prefabs are built from primitives by HaraSceneBuilder. Lanes never bend: a bend is the picture only.
    public sealed class EndlessStreet : MonoBehaviour
    {
        [Tooltip("Corner houses and turn chevrons at the end of a bend, built turning right; mirrored for left.")]
        public GameObject Bend;
        [Tooltip("30 m module: tiled square, trees, benches, lanterns, arch over the entrance.")]
        public GameObject Courtyard;
        [Tooltip("Stairs climbing 1 m in z to Section.RoofHeight; scaled to the ramp length.")]
        public GameObject RoofRamp;
        [Tooltip("1 m roof deck with parapets and the house wall under it; scaled along z between gaps.")]
        public GameObject RoofDeck;
        [Tooltip("Restaurant front with a lit sign, built for the right-hand lane; mirrored for the left.")]
        public GameObject RestaurantFront;
        [Tooltip("1 m of awning and string lights over the shortcut lane; scaled along z.")]
        public GameObject RestaurantCanopy;
        [Tooltip("A pair of washing-line poles with high decorative lines, placed at each low line.")]
        public GameObject ClothesPoles;

        /// Set by HaraGame: the see-through material decor switches to when it comes between the camera and the runner.
        public Material FadeMat;
        public const float GapHalf = 1.1f;      // half the drop between roofs, matches the RoofGap hazard picture
        public float ViewAhead = 170f, KeepBehind = 40f;

        readonly Dictionary<int, List<GameObject>> _placed = new Dictionary<int, List<GameObject>>();
        readonly Dictionary<GameObject, Stack<GameObject>> _pool = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Dictionary<GameObject, GameObject> _source = new Dictionary<GameObject, GameObject>();
        readonly List<int> _done = new List<int>();

        public void Sync(EndlessPlanner plan, double distance, float zOrigin)
        {
            foreach (var s in plan.Sections)
            {
                if (s.M0 - distance > ViewAhead) break;
                if (s.M1 - distance < -KeepBehind || _placed.ContainsKey(s.Index)) continue;
                _placed[s.Index] = Place(plan, s, zOrigin);
            }
            _done.Clear();
            foreach (var kv in _placed)
            {
                var s = plan.Sections[kv.Key];
                if (s.M1 - distance < -KeepBehind) _done.Add(kv.Key);
            }
            foreach (var i in _done) { foreach (var g in _placed[i]) Release(g); _placed.Remove(i); }
        }

        public void Clear()
        {
            foreach (var kv in _placed) foreach (var g in kv.Value) Release(g);
            _placed.Clear();
        }

        List<GameObject> Place(EndlessPlanner plan, Section s, float z0)
        {
            var list = new List<GameObject>();
            float a = z0 + (float)s.M0, b = z0 + (float)s.M1;
            switch (s.Kind)
            {
                case SectionKind.Bend:
                    {
                        var g = Take(Bend, list); if (g == null) break;
                        g.transform.position = new Vector3(0, 0, b - 6f);
                        g.transform.localScale = new Vector3(s.Side < 0 ? -1 : 1, 1, 1);
                        break;
                    }
                case SectionKind.Courtyard:
                    for (float z = a; z < b - 1f; z += 30f)
                    {
                        var g = Take(Courtyard, list); if (g == null) break;
                        g.transform.position = new Vector3(0, 0, z);
                        g.transform.localScale = new Vector3(1, 1, Mathf.Min(1f, (b - z) / 30f));
                    }
                    break;
                case SectionKind.Rooftop:
                    {
                        float up = z0 + (float)s.RampUp, down = z0 + (float)s.RampDown;
                        var r1 = Take(RoofRamp, list);
                        if (r1 != null) { r1.transform.position = new Vector3(0, 0, a); r1.transform.rotation = Quaternion.identity; r1.transform.localScale = new Vector3(1, 1, up - a); }
                        var r2 = Take(RoofRamp, list);
                        if (r2 != null) { r2.transform.position = new Vector3(0, 0, b); r2.transform.rotation = Quaternion.Euler(0, 180, 0); r2.transform.localScale = new Vector3(1, 1, b - down); }
                        // roof decks between the gaps; the gaps themselves are the RoofGap hazards (edges + landing preview)
                        float from = up;
                        foreach (var row in plan.Rows)
                        {
                            if (row.Section < s.Index) continue;
                            if (row.Section > s.Index) break;
                            if (row.Tag != "roof") continue;
                            float gz = z0 + (float)row.M;
                            Deck(list, from, gz - GapHalf);
                            from = gz + GapHalf;
                        }
                        Deck(list, from, down);
                        break;
                    }
                case SectionKind.Restaurant:
                    {
                        float mirror = s.Side == 0 ? -1 : 1;
                        var f = Take(RestaurantFront, list);
                        if (f != null)
                        {
                            f.transform.position = new Vector3(0, 0, a + 1f); f.transform.localScale = new Vector3(mirror, 1, 1);
                            var sign = f.transform.Find("SignText"); if (sign) sign.localScale = new Vector3(mirror, 1, 1);   // text never reads mirrored
                        }
                        var c = Take(RestaurantCanopy, list);
                        if (c != null) { c.transform.position = new Vector3(0, 0, a + 1f); c.transform.localScale = new Vector3(mirror, 1, Mathf.Max(1f, b - a - 2f)); }
                        break;
                    }
                case SectionKind.Stairs:
                    {   // the staircase street: the roof stairs squashed to the climb, a landing, then one deck per step down
                        float top = EndlessPlanner.StairTop, sy = top / Section.RoofHeight;
                        int n = EndlessPlanner.StairSteps;
                        float up = z0 + (float)s.RampUp, down = z0 + (float)s.RampDown;
                        var r1 = Take(RoofRamp, list);
                        if (r1 != null) { r1.transform.position = new Vector3(0, 0, a); r1.transform.localScale = new Vector3(1, sy, Mathf.Max(.5f, up - a)); }
                        StepDeck(list, up, down, sy);
                        float stepLen = (b - down) / n;
                        for (int k = 0; k < n - 1; k++)
                            StepDeck(list, down + k * stepLen, down + (k + 1) * stepLen, sy * (n - 1 - k) / n);
                        break;
                    }
                case SectionKind.Clothesline:
                    foreach (var row in plan.Rows)
                    {
                        if (row.Section < s.Index) continue;
                        if (row.Section > s.Index) break;
                        if (row.Tag != "laundry") continue;
                        var g = Take(ClothesPoles, list); if (g == null) break;
                        if (FadeMat && !g.GetComponent<DecorFade>()) g.AddComponent<DecorFade>().Faded = FadeMat;   // the camera never drives through the sheets
                        g.transform.position = new Vector3(0, 0, z0 + (float)row.M);
                    }
                    break;
            }
            return list;
        }

        void Deck(List<GameObject> list, float z0, float z1)
        {
            if (z1 - z0 < 0.2f) return;
            var d = Take(RoofDeck, list); if (d == null) return;
            d.transform.position = new Vector3(0, 0, z0);
            d.transform.localScale = new Vector3(1, 1, z1 - z0);
        }

        void StepDeck(List<GameObject> list, float z0, float z1, float sy)
        {
            if (z1 - z0 < 0.2f || sy <= 0.01f) return;
            var d = Take(RoofDeck, list); if (d == null) return;
            d.transform.position = new Vector3(0, 0, z0);
            d.transform.localScale = new Vector3(1, sy, z1 - z0);
        }

        GameObject Take(GameObject prefab, List<GameObject> into)
        {
            if (prefab == null) return null;
            GameObject g;
            if (_pool.TryGetValue(prefab, out var s) && s.Count > 0) { g = s.Pop(); g.SetActive(true); }
            else { g = Instantiate(prefab, transform); _source[g] = prefab; }
            g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            into.Add(g); return g;
        }

        void Release(GameObject g)
        {
            g.SetActive(false);
            if (!_source.TryGetValue(g, out var p)) { Destroy(g); return; }
            if (!_pool.TryGetValue(p, out var s)) _pool[p] = s = new Stack<GameObject>();
            s.Push(g);
        }
    }
}
