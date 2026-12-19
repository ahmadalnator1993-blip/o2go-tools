using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The basil-pot shards and the street floors kept on the device (Core/Shards.cs, Core/StreetFloors.cs).
    public static class ShardStore
    {
        static ShardJar _jar; static FloorCloset _floors;
        public static ShardJar Jar => _jar ?? (_jar = ShardJar.Parse(PlayerPrefs.GetString(ShardJar.Key, "")));
        public static FloorCloset Floors => _floors ?? (_floors = FloorCloset.Parse(PlayerPrefs.GetString(FloorCloset.Key, "")));

        /// Both in one write, so a glued pot and the floor it gave are never saved apart.
        public static void Save()
        {
            PlayerPrefs.SetString(FloorCloset.Key, Floors.Serialize());
            PlayerPrefs.SetString(ShardJar.Key, Jar.Serialize());
            PlayerPrefs.Save();
            Wallet.Notify();
        }

        /// Buys a floor with run coins and lays it. False when owned already or the coins are short (nothing is taken then).
        public static bool Buy(string id)
        {
            int price = Floors.PriceOf(id);
            if (price < 0 || Wallet.Coins < price) return false;
            if (price > 0 && !Wallet.SpendCoins(price)) return false;
            int coins = price;
            if (!Floors.Buy(id, ref coins)) return false;
            Save(); FloorPaint.Apply(Floors.Equipped);
            return true;
        }

        public static bool Lay(string id)
        {
            if (!Floors.Equip(id)) return false;
            Save(); FloorPaint.Apply(Floors.Equipped);
            return true;
        }

        public static Color Hex(uint c) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    }

    /// Lays a street floor on the endless road: the road's material (and the kerb's) is swapped for a tinted copy, with a
    /// pattern drawn in code (blue tiles, red brick, the festival carpet) and marks on top of the road (painted lane lines,
    /// the carpet's gold edges, little lights along the kerb). The old stone puts the street's own materials back. Only the
    /// street chunks under StreetLoop are touched; the districts' colours (Districts.cs) never paint the road or the kerb.
    public static class FloorPaint
    {
        static readonly Dictionary<Renderer, Material> Orig = new Dictionary<Renderer, Material>();
        static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
        public static string Laid { get; private set; } = StreetFloors.Free;
        const string DecoName = "FloorDeco";

        /// The saved floor on the street as soon as the scene is up (the menu shows the street too).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { Laid = ""; Apply(ShardStore.Floors.Equipped); }

        public static void Apply(FloorDef f)
        {
            if (f == null) f = StreetFloors.Default;
            var loop = Object.FindFirstObjectByType<StreetLoop>();
            if (loop == null) return;
            var dead = new List<Renderer>(); foreach (var k in Orig.Keys) if (k == null) dead.Add(k);
            foreach (var k in dead) Orig.Remove(k);
            foreach (Transform chunk in loop.transform) Paint(chunk, f);
            Laid = f.Id;
        }

        static bool IsRoad(Renderer r, Material m) => r.name == "Road" || r.name == "Merged_road" || (m != null && m.name == "road" && r.name.StartsWith("Merged_"));
        static bool IsKerb(Renderer r, Material m) => r.name == "Kerb" || r.name == "Merged_Kerb" || (m != null && m.name == "Kerb" && r.name.StartsWith("Merged_"));

        static void Paint(Transform chunk, FloorDef f)
        {
            Material roadOrig = null;
            foreach (var r in chunk.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith(DecoName)) continue;   // our own marks
                if (!Orig.TryGetValue(r, out var o)) { o = r.sharedMaterial; if (!IsRoad(r, o) && !IsKerb(r, o)) continue; Orig[r] = o; }
                if (o == null) continue;
                bool road = IsRoad(r, o);
                if (road && roadOrig == null) roadOrig = o;
                bool plain = f.Pattern == FloorPattern.Stone;
                r.sharedMaterial = plain ? o : road ? RoadMat(o, f) : KerbMat(o, f);
            }
            // the marks on top of the road
            for (int i = chunk.childCount - 1; i >= 0; i--)
            {
                var c = chunk.GetChild(i);
                if (c.name.StartsWith(DecoName) && c.name != DecoName + f.Id) Object.Destroy(c.gameObject);
            }
            if (roadOrig == null || chunk.Find(DecoName + f.Id) != null) return;
            var rects = Marks(f);
            if (rects.Count == 0) return;
            var go = new GameObject(DecoName + f.Id); go.transform.SetParent(chunk, false);
            go.AddComponent<MeshFilter>().sharedMesh = Quads(rects, .02f);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = MarkMat(roadOrig, f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Plain(Material m)
        {
            if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
        }

        static Material RoadMat(Material o, FloorDef f)
        {
            string key = "road_" + f.Id + "_" + o.GetInstanceID();
            if (Made.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(o) { name = "floor_road_" + f.Id };
            var tex = Pattern(f);
            Color tint = ShardStore.Hex(f.Road);
            if (tex != null)
            {   // the pattern carries its own colours
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                Plain(m);
                tint = new Color(.95f, .95f, .95f);
            }
            else if (m.HasProperty("_BaseColor")) tint = m.GetColor("_BaseColor") * tint;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            Made[key] = m;
            return m;
        }

        static Material KerbMat(Material o, FloorDef f)
        {
            string key = "kerb_" + f.Id + "_" + o.GetInstanceID();
            if (Made.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(o) { name = "floor_kerb_" + f.Id };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", ShardStore.Hex(f.Kerb));
            Made[key] = m;
            return m;
        }

        static Material MarkMat(Material o, FloorDef f)
        {
            string key = "mark_" + f.Id;
            if (Made.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(o) { name = "floor_mark_" + f.Id };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            Plain(m);
            var c = ShardStore.Hex(f.Mark);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (f.Glow && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2.2f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            Made[key] = m;
            return m;
        }

        /// The marks of a floor, in a 30 m street chunk's own metres (x across the road, z along it).
        static List<Rect> Marks(FloorDef f)
        {
            var l = new List<Rect>();
            float a = (RunRules.LaneX(0) + RunRules.LaneX(1)) / 2f, b = (RunRules.LaneX(1) + RunRules.LaneX(2)) / 2f;
            switch (f.Pattern)
            {
                case FloorPattern.Lanes:
                    for (float z = .6f; z < 30f; z += 4f) { l.Add(new Rect(a - .06f, z, .12f, 1.8f)); l.Add(new Rect(b - .06f, z, .12f, 1.8f)); }
                    l.Add(new Rect(-3.02f, 0, .1f, 30f)); l.Add(new Rect(2.92f, 0, .1f, 30f));
                    break;
                case FloorPattern.Carpet:
                    l.Add(new Rect(-2.86f, 0, .18f, 30f)); l.Add(new Rect(2.68f, 0, .18f, 30f));
                    for (float z = 1f; z < 30f; z += 3f) { l.Add(new Rect(-3.1f, z, .12f, .12f)); l.Add(new Rect(2.98f, z, .12f, .12f)); }   // the tassels
                    break;
                case FloorPattern.Lights:
                    for (float z = .75f; z < 30f; z += 2.5f) { l.Add(new Rect(-3.08f, z, .17f, .17f)); l.Add(new Rect(2.91f, z + 1.25f, .17f, .17f)); }
                    break;
            }
            return l;
        }

        static Mesh Quads(List<Rect> rects, float y)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            foreach (var r in rects)
            {
                int i = v.Count;
                v.Add(new Vector3(r.xMin, y, r.yMin)); v.Add(new Vector3(r.xMin, y, r.yMax)); v.Add(new Vector3(r.xMax, y, r.yMax)); v.Add(new Vector3(r.xMax, y, r.yMin));
                for (int k = 0; k < 4; k++) n.Add(Vector3.up);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                tr.Add(i); tr.Add(i + 1); tr.Add(i + 2); tr.Add(i); tr.Add(i + 2); tr.Add(i + 3);   // facing up
            }
            var m = new Mesh { name = "FloorMarks" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            return m;
        }

        /// A floor's own 2 m tile of pattern (the road's UVs are in metres at half scale): null for the tinted ones.
        static Texture2D Pattern(FloorDef f)
        {
            if (f.Pattern != FloorPattern.Tiles && f.Pattern != FloorPattern.Brick && f.Pattern != FloorPattern.Carpet) return null;
            if (Tex.TryGetValue(f.Id, out var t) && t != null) return t;
            const int N = 128;
            var px = new Color32[N * N];
            Color road = ShardStore.Hex(f.Road), mark = ShardStore.Hex(f.Mark);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color c;
                    uint h = (uint)(x / 32 * 73856093 ^ y / 32 * 19349663);
                    switch (f.Pattern)
                    {
                        case FloorPattern.Tiles:
                        {
                            int tx = x % 32, ty = y % 32;
                            bool grout = tx < 2 || ty < 2;
                            bool alt = ((x / 32) + (y / 32)) % 2 == 0;
                            int dx = Mathf.Abs(tx - 17), dy = Mathf.Abs(ty - 17);
                            c = grout ? new Color(.88f, .9f, .92f) : alt ? road : Color.Lerp(road, mark, .45f);
                            if (!grout && dx + dy < 7) c = alt ? Color.Lerp(mark, Color.white, .15f) : new Color(.97f, .97f, 1f);   // the little star in each tile
                            else if (!grout && dx + dy < 9) c = Color.Lerp(c, Color.white, .5f);
                            break;
                        }
                        case FloorPattern.Brick:
                        {
                            int row = y / 16, ty = y % 16, tx = (x + (row % 2 == 0 ? 0 : 16)) % 32;
                            uint bh = (uint)(((x + (row % 2 == 0 ? 0 : 16)) / 32) * 83492791 ^ row * 2654435761u);
                            float k = .9f + ((bh >> 8) % 20) / 100f;
                            bool mortar = ty < 2 || tx < 2;
                            c = mortar ? new Color(.86f, .78f, .66f) : new Color(road.r * k, road.g * k * .96f, road.b * k * .94f);
                            break;
                        }
                        default:   // the festival carpet: deep red with a gold diamond lattice and a dot in each diamond
                        {
                            int p = (x + y) % 32, q = (x - y + N * 4) % 32;
                            bool line = Mathf.Abs(p - 16) < 2 || Mathf.Abs(q - 16) < 2;
                            bool dot = p < 3 && q < 3;
                            c = line ? new Color(.95f, .75f, .25f) : dot ? new Color(.98f, .9f, .6f) : Color.Lerp(mark, new Color(.45f, .05f, .1f), ((h >> 4) % 3) * .08f);
                            break;
                        }
                    }
                    px[y * N + x] = c;
                }
            t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4, name = "floor_" + f.Id };
            t.SetPixels32(px); t.Apply(true, false);
            Tex[f.Id] = t;
            return t;
        }
    }

    public sealed partial class HaraGame
    {
        int _shardsSeen; bool _shardsBanked;
        Material _shardClay, _shardLeaf;

        /// A run starts (HaraGame.Endings.cs OnRunStart): shards on a normal endless street, and the player's floor on the
        /// road (a campaign stage keeps the stone).
        void ShardsRunStart()
        {
            _shardsSeen = 0; _shardsBanked = false;
            if (_e == null) return;
            _e.ShardsOn = _chase == null && !_daily && !_seededRun && !_replaying && !InStage && _e.Level == null;
            FloorPaint.Apply(InStage ? StreetFloors.Default : ShardStore.Floors.Equipped);
        }

        /// Every frame of a run (HaraGame.Campaign.cs StageTick): the shard's own look on its coin, and «شقفة ٣/١٠» when one
        /// is picked up.
        void ShardsTick(float dt)
        {
            if (_e == null) return;
            foreach (var h in _e.Hazards)
            {
                if (h.Type != HazType.Pickup || !_views.TryGetValue(h.Id, out var g) || g == null) continue;
                ShardLook(g, h.Tag == EndlessDirector.ShardTag, dt);
            }
            if (_replaying || _e.ShardsTaken == _shardsSeen) return;
            _shardsSeen = _e.ShardsTaken;
            ShardCue(ShardStore.Jar.Total + _e.ShardsTaken);
            Sfx("yay", .75f);
        }

        void ShardCue(int total)
        {
            int shown = ShardRules.Shown(total);
            Hud.SetCue(UiText.Format(shown >= ShardRules.PerPot ? "sh_pick_full" : "sh_pick", _lang, shown, ShardRules.PerPot), 1.8f);
            if (Hud.Cue) UiTween.Pop(Hud.Cue.transform, 0, .6f);
        }

        /// The shard's view: a terracotta piece of the pot with a sprig of basil, turning where the coin would be. The coin's
        /// pooled view only wears it (ShardDress), and takes it off by itself when it comes back out of the pool.
        void ShardLook(GameObject g, bool on, float dt)
        {
            var d = g.GetComponent<ShardDress>();
            if (!on) { if (d) d.Set(false); return; }
            if (d == null)
            {
                var look = BuildShard(g.transform); if (look == null) return;
                look.gameObject.SetActive(false);
                d = g.AddComponent<ShardDress>(); d.Look = look;
            }
            d.Set(true);
            d.Look.Rotate(0, 140 * dt, 0, Space.World);
            d.Look.localPosition = new Vector3(0, .85f + Mathf.Sin(Time.time * 3.4f) * .12f, 0);
        }

        Transform BuildShard(Transform parent)
        {
            if (_shardClay == null)
            {
                Material basis = Art && Art.Pickup ? Art.Pickup : null;
                if (basis == null) { var any = parent.GetComponentInChildren<Renderer>(true); basis = any ? any.sharedMaterial : null; }
                if (basis == null) return null;
                _shardClay = ShardTinted(basis, new Color(.8f, .4f, .24f), new Color(.35f, .12f, .05f), "shard_clay");
                _shardLeaf = ShardTinted(basis, new Color(.3f, .7f, .25f), new Color(.08f, .25f, .05f), "shard_leaf");
            }
            var root = new GameObject("basil_shard").transform; root.SetParent(parent, false);
            root.localScale = Vector3.one * 1.25f;
            ShardPiece(PrimitiveType.Cube, root, new Vector3(0, 0, 0), new Vector3(.5f, .36f, .07f), new Vector3(0, 0, 18), _shardClay);
            ShardPiece(PrimitiveType.Cube, root, new Vector3(.2f, -.14f, .02f), new Vector3(.24f, .2f, .07f), new Vector3(0, 0, -30), _shardClay);
            ShardPiece(PrimitiveType.Cube, root, new Vector3(-.05f, .19f, 0), new Vector3(.54f, .06f, .09f), new Vector3(0, 0, 18), _shardClay);   // the pot's lip
            ShardPiece(PrimitiveType.Cylinder, root, new Vector3(-.08f, .36f, 0), new Vector3(.025f, .12f, .025f), Vector3.zero, _shardLeaf);   // the basil's stem
            ShardPiece(PrimitiveType.Sphere, root, new Vector3(-.17f, .46f, 0), new Vector3(.16f, .08f, .06f), new Vector3(0, 0, 30), _shardLeaf);
            ShardPiece(PrimitiveType.Sphere, root, new Vector3(.02f, .5f, 0), new Vector3(.16f, .08f, .06f), new Vector3(0, 0, -30), _shardLeaf);
            ShardPiece(PrimitiveType.Sphere, root, new Vector3(-.08f, .55f, 0), new Vector3(.12f, .07f, .05f), new Vector3(0, 0, 90), _shardLeaf);
            return root;
        }

        static Material ShardTinted(Material basis, Color c, Color glow, string name)
        {
            var m = new Material(basis) { name = name };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); }
            return m;
        }

        static void ShardPiece(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material m)
        {
            var g = GameObject.CreatePrimitive(p);
            var col = g.GetComponent<Collider>(); if (col) Destroy(col);
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// After an endless run (HaraGame.cs FinishEndless): the run's shards go in the jar, the count shows on the result
        /// screen, and every full pot is glued: a new floor (or coins), a line, and Teta's popup a moment later.
        void ShardsAfterRun()
        {
            if (_e == null || !_e.ShardsOn || _shardsBanked) return;
            _shardsBanked = true;
            var jar = ShardStore.Jar; var floors = ShardStore.Floors;
            int got = _e.ShardsTaken;
            jar.Add(got);
            var gifts = new List<string>(); int coins = 0;
            while (jar.ClaimPot())
            {
                var id = floors.UnlockNext();
                if (id != null) gifts.Add(id); else coins += ShardRules.PotCoins;
            }
            ShardStore.Save();
            if (coins > 0) Wallet.AddCoins(coins);
            foreach (var id in gifts) Hud.AppendResult(UiText.Format("sh_pot_result", _lang, UiText.Get(StreetFloors.Find(id).NameKey, _lang)));
            if (coins > 0) Hud.AppendResult(UiText.Format("sh_pot_result_coins", _lang, coins));
            Hud.AppendResult(got > 0 ? UiText.Format("sh_result_run", _lang, got, jar.Pieces, ShardRules.PerPot)
                : UiText.Format("sh_result", _lang, jar.Pieces, ShardRules.PerPot));
            if (gifts.Count > 0) FloorPaint.Apply(floors.Equipped);
            if ((gifts.Count > 0 || coins > 0) && _menu != null && !CaptureDriver.Capturing)
                StartCoroutine(ShardPotLater(gifts.Count > 0 ? gifts[gifts.Count - 1] : null, coins));
        }

        IEnumerator ShardPotLater(string floor, int coins)
        {
            float t = 0;
            while (t < 1.8f) { t += Time.unscaledDeltaTime; yield return null; }
            if (_menu != null && !_running) _menu.Push(ShardPotView.Open(_menu, floor, coins));
        }

        // ---------- for the capture driver ----------

        /// The second-chance card with Teta, the run's bar and the ring (record: past the best).
        public void TetaCardForCapture(bool record)
        {
            if (!EnsureCineUi()) return;
            _reviveUi.Show(_lang, Girl, true, 1, 3, false);
            int best = Mathf.Max(600, _progress.BestDistance);
            _reviveUi.SetRun(record ? best + 85 : best - 170, best);
            for (int i = 0; i < 60; i++) _reviveUi.Tick(.7f, 3f, 1f / 30f);
        }

        public void HideTetaForCapture() { if (_reviveUi) _reviveUi.Hide(); }

        /// A shard on the street just ahead of the kid, and the HUD's count as if he had picked one.
        public bool ShardForCapture()
        {
            if (_e == null) return false;
            if (!_e.Finished) _e.LayShardNow(1.4);
            ShardCue(ShardStore.Jar.Total + 3);
            return true;
        }

        /// Teta's glued-pot popup with the next floor she would give (nothing is granted).
        public void ShardPotForCapture()
        {
            if (_menu == null) return;
            _menu.Push(ShardPotView.Open(_menu, ShardStore.Floors.NextLocked() ?? StreetFloors.All[1].Id, 0));
        }
    }

    /// A coin's pooled view wearing the shard's look: the coin's own renderers are off while it does. Coming back out of
    /// the pool (a plain coin now, in any run or the story) it takes the look off; the game puts it back on a shard.
    public sealed class ShardDress : MonoBehaviour
    {
        public Transform Look;
        public bool On { get; private set; }

        void OnEnable() => Set(false);

        public void Set(bool on)
        {
            if (Look == null || On == on) return;
            On = on;
            Look.gameObject.SetActive(on);
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(Look)) r.enabled = !on;
        }
    }

    /// «تيتا لزقت القوّارة!»: the basil pot whole again (its cracks fade as the glue sets), Teta's line and her gift.
    public static class ShardPotView
    {
        public static GameObject Open(MenuHub hub, string floor, int coins)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "ShardPot", hub.T("sh_pot_title"), UiKit.Leaf, new Vector2(.06f, .24f), new Vector2(.94f, .76f), () => hub.Close(pop), out var body);
            bool rtl = hub.Rtl;
            // the pot, drawn: a terracotta body with a rim, soil and basil, and the cracks that disappear
            var pot = UiKit.Rect("Pot", body, new Vector2(.5f, .62f), new Vector2(.5f, .62f)); pot.sizeDelta = new Vector2(340, 340);
            var clay = new Color(.8f, .42f, .25f);
            var circle = UiKit.Spr("ui_circle");
            for (int i = 0; i < 7; i++)
            {
                var leaf = UiKit.Img(pot, "Leaf" + i, Vector2.zero, Vector2.zero, new Color(.28f, .66f + (i % 3) * .06f, .24f));
                leaf.sprite = circle; leaf.type = Image.Type.Simple;
                float a = -70 + i * 23.3f, rr = .2f + (i % 2) * .06f;
                var c = new Vector2(.5f + Mathf.Sin(a * Mathf.Deg2Rad) * rr, .72f + Mathf.Cos(a * Mathf.Deg2Rad) * rr * .8f);
                leaf.rectTransform.anchorMin = c - new Vector2(.09f, .06f); leaf.rectTransform.anchorMax = c + new Vector2(.09f, .06f);
                leaf.rectTransform.localEulerAngles = new Vector3(0, 0, -a);
            }
            UiKit.Img(pot, "Soil", new Vector2(.24f, .54f), new Vector2(.76f, .62f), new Color(.36f, .22f, .12f));
            UiKit.Img(pot, "Body", new Vector2(.26f, .08f), new Vector2(.74f, .58f), clay);
            UiKit.Img(pot, "Foot", new Vector2(.32f, .02f), new Vector2(.68f, .12f), new Color(.68f, .36f, .21f));
            UiKit.Img(pot, "Rim", new Vector2(.2f, .52f), new Vector2(.8f, .64f), new Color(.86f, .48f, .3f));
            UiKit.Img(pot, "Band", new Vector2(.26f, .3f), new Vector2(.74f, .35f), new Color(.95f, .85f, .55f));
            var cracks = UiKit.Rect("Cracks", pot, Vector2.zero, Vector2.one);
            var crackCol = new Color(.35f, .15f, .08f);
            Vector4[] lines = { new Vector4(.36f, .2f, .46f, .5f), new Vector4(.55f, .1f, .62f, .4f), new Vector4(.44f, .38f, .66f, .46f), new Vector4(.3f, .44f, .5f, .3f) };
            foreach (var l in lines)
            {
                var a = new Vector2(l.x, l.y); var b = new Vector2(l.z, l.w);
                var k = UiKit.Img(cracks, "Crack", (a + b) / 2, (a + b) / 2, crackCol);
                float len = Vector2.Distance(new Vector2(a.x * 340, a.y * 340), new Vector2(b.x * 340, b.y * 340));
                k.rectTransform.sizeDelta = new Vector2(len, 7);
                k.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2((b.y - a.y), (b.x - a.x)) * Mathf.Rad2Deg);
            }
            var cg = cracks.gameObject.AddComponent<CanvasGroup>();
            UiTween.Fade(cg, 1, 0, 1.1f, .5f);   // Teta's glue sets
            var shine = UiKit.Icon(pot, "Shine", "sparkle", new Vector2(.62f, .4f), new Vector2(.84f, .62f));
            UiTween.Pop(shine.transform, 1.5f, .2f);
            UiTween.Rotate(pot, -6, 0, .5f, UiEase.OutBack, .2f);

            var line = UiKit.Dark(body, "Line", new Vector2(.04f, .3f), new Vector2(.96f, .42f), 34);
            line.resizeTextForBestFit = true; line.resizeTextMinSize = 18; line.resizeTextMaxSize = 34;
            ArabicLabel.Set(line, hub.T("sh_pot_line"));
            var def = StreetFloors.Find(floor);
            var gift = UiKit.Row(body, "Gift", new Vector2(.04f, .17f), new Vector2(.96f, .29f));
            if (def != null)
            {
                var sw = UiKit.Img(gift.transform, "Swatch", Vector2.zero, Vector2.one, ShardStore.Hex(def.Road));
                UiKit.At(sw.rectTransform, new Vector2(.03f, .12f), new Vector2(.15f, .88f), rtl);
                var kerb = UiKit.Img(sw.transform, "Kerb", new Vector2(0, 0), new Vector2(1, .25f), ShardStore.Hex(def.Kerb));
                kerb.raycastTarget = false;
            }
            var gt = UiKit.Dark(gift.transform, "T", Vector2.zero, Vector2.one, 32, TextAnchor.MiddleCenter);
            UiKit.At(gt, new Vector2(def != null ? .17f : .03f, .05f), new Vector2(.97f, .95f), rtl);
            gt.resizeTextForBestFit = true; gt.resizeTextMinSize = 18; gt.resizeTextMaxSize = 32;
            ArabicLabel.Set(gt, def != null ? hub.F("sh_pot_floor", hub.T(def.NameKey)) : hub.F("sh_pot_coins", UiKit.Num(Mathf.Max(coins, ShardRules.PotCoins))));
            UiTween.Pop(gift.transform, 1.2f, .6f);

            var ok = UiKit.Btn(body, "Ok", Vector2.zero, Vector2.one, UiKit.Sun, 42);
            UiKit.At((RectTransform)ok.transform, new Vector2(.2f, .02f), new Vector2(.8f, .14f), rtl);
            UiKit.Label(ok, hub.T("sh_pot_ok"));
            ok.onClick.AddListener(() => hub.Close(pop));
            UiTween.After(ok, .6f, () => hub.Sfx("yay", .8f));
            return pop;
        }
    }
}
