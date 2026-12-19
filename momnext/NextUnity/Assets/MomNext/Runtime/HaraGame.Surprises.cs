using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The chase made to feel like one (Ahmad, 18 Dec): Mom is always in the picture behind the kid and lunges after a knock;
    /// a knock throws the thing aside instead of letting him run through it, and he stumbles for real; street surprises
    /// (the vegetable seller's cart, a neighbour crossing, a cart coming the wrong way, a pot falling off a balcony, a blanket
    /// dropping off the line) arrive on the move with a tell; Teta runs between him and Mom while her power lasts; the edges
    /// of the screen go red with a heartbeat when Mom is close.
    public sealed partial class HaraGame
    {
        float _momBack, _momLunge, _stumbleUntil, _grandmaBlockUntil;
        readonly Dictionary<int, float> _knocked = new Dictionary<int, float>();
        readonly Dictionary<int, GameObject> _dropShadows = new Dictionary<int, GameObject>();
        readonly HashSet<string> _surpriseTold = new HashSet<string>();
        CharacterRig _grandmaRig; MomRunPose _momPose; bool _momPoseLooked;
        Image _danger; float _dangerBeat;

        /// The view a hazard gets: its quarter's prop, or the surprise's own look.
        string HazardProp(Hazard h)
        {
            if (h.Type == HazType.Pickup && h.Tag == EndlessDirector.KaakTag) return HaraPalette.KaakProp;   // round v5: a golden ka'ek ring (HaraGame.Bribe.cs)
            var live = LiveProp(h); if (live != null) return live;   // the live street's own views (HaraGame.Live.cs)
            if (h.Bus) return "bus";
            switch (h.Move)
            {
                case MoveKinds.Cart: return HeroModels.Has("prop_veg_cart") ? "prop_veg_cart" : "";
                case MoveKinds.Oncoming: return HeroModels.Has("prop_bread_cart") ? "prop_bread_cart" : HeroModels.Has("prop_veg_cart") ? "prop_veg_cart" : "";
                case MoveKinds.Walker: return "walker";
                case MoveKinds.Drop: return HeroModels.Has("prop_pots") ? "prop_pots" : "";
            }
            return HaraPalette.Variant(h.Type, _e != null ? _e.Distance + h.Dist : 0, h.Id);
        }

        static int SurpriseSide(Hazard h) => h.Lane == 0 ? -1 : h.Lane == 2 ? 1 : (h.Id & 1) == 0 ? -1 : 1;

        /// Moves a surprise's view along its arrival: tta is the seconds left before it reaches the kid.
        void MoveView(Hazard h, GameObject g, float speed, float laneX)
        {
            if (string.IsNullOrEmpty(h.Move)) return;
            float tta = h.Resolved ? -1 : h.Dist / Mathf.Max(1f, speed);
            float tell = (float)EndlessPlanner.MoveTell;
            var t = g.transform; int side = SurpriseSide(h);
            switch (h.Move)
            {
                case MoveKinds.Cart:
                    {   // pushed in from the pavement, rattling, and stops right across the lane
                        float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tell + .9f, tell, tta));
                        t.position = new Vector3(Mathf.Lerp(side * 5.6f, laneX, k), t.position.y, t.position.z);
                        t.rotation = Quaternion.Euler(0, 0, k < 1 ? Mathf.Sin(Time.time * 30) * 2.5f : 0);
                        break;
                    }
                case MoveKinds.Walker:
                    {   // she steps off the pavement without looking, then stops dead in the lane when she sees him coming
                        float k = Mathf.InverseLerp(tell + 1.5f, tell, tta);
                        t.position = new Vector3(Mathf.Lerp(side * 5.2f, laneX, k), t.position.y + (k < 1 ? Mathf.Abs(Mathf.Sin(Time.time * 9)) * .06f : 0), t.position.z);
                        var w = t.Find("walker"); if (w) w.localRotation = Quaternion.Euler(0, k < 1 ? (side < 0 ? 90 : -90) : 180, 0);
                        break;
                    }
                case MoveKinds.Oncoming:
                    {   // coming down the lane the wrong way: it closes faster than the street
                        float extra = tta > 0 ? tta * 5f : 0;
                        t.position += new Vector3(0, 0, extra);
                        t.rotation = Quaternion.Euler(0, 180, tta > 0 ? Mathf.Sin(Time.time * 24) * 2f : 0);
                        break;
                    }
                case MoveKinds.Drop:
                    {   // the shadow grows on the lane first; then the pot falls the last metres and bounces where it lands
                        if (!_dropShadows.TryGetValue(h.Id, out var sh) || sh == null) { sh = Art.DropShadow(); _dropShadows[h.Id] = sh; }
                        float grow = Mathf.InverseLerp(tell + 1.2f, tell, tta);
                        bool falling = tta > 0 && tta < tell + .05f && tta > tell - .45f;
                        bool up = tta >= tell;
                        sh.SetActive(tta > 0 && !h.Resolved);
                        sh.transform.position = new Vector3(laneX, t.position.y + .04f, t.position.z);
                        sh.transform.localScale = Vector3.one * Mathf.Lerp(.4f, 1.6f, grow);
                        if (up) t.localScale = Vector3.zero;   // still on the balcony, out of the picture
                        else
                        {
                            float u = Mathf.InverseLerp(tell, tell - .45f, tta);   // 0 at the top of the fall, 1 on the ground
                            float fall = falling ? (1 - u * u) * 7f : 0;
                            float squash = !falling && tta > tell - .7f ? 1 - .25f * Mathf.Sin(Mathf.InverseLerp(tell - .45f, tell - .7f, tta) * Mathf.PI) : 1;
                            t.localScale = new Vector3(1 / Mathf.Sqrt(squash), squash, 1 / Mathf.Sqrt(squash));
                            t.position += new Vector3(0, fall, 0);
                            t.rotation = Quaternion.Euler(falling ? Time.time * 400 : 0, 0, 0);
                            if (!falling && !_knocked.ContainsKey(-h.Id) && tta < tell - .45f) { _knocked[-h.Id] = Time.time; Sfx("crunch", .5f); if (Fx) Fx.Land(t.position, t.position.y); }
                        }
                        break;
                    }
                case MoveKinds.Sheet:
                    {   // a blanket slips off the line above and drops to head height
                        float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tell + .5f, tell, tta));
                        t.position += new Vector3(0, (1 - k) * 3.2f, 0);
                        t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 8) * 6 * (1 - k), 0, 0);
                        break;
                    }
            }
        }

        static bool Knockable(HazType t) => t == HazType.Box || t == HazType.Wall || t == HazType.Rug || t == HazType.Melon || t == HazType.Stall
            || t == HazType.Crowd || t == HazType.Laundry || t == HazType.Cat;

        /// A knock sends the thing flying out of the lane (tumbling to the pavement), so the kid never runs through it.
        void KnockView(Hazard h, GameObject g)
        {
            if (!h.Resolved || h.Cleared || h.AllLanes || !Knockable(h.Type) || h.Dist > 1.5f) return;
            if (!_knocked.TryGetValue(h.Id, out var at)) { _knocked[h.Id] = at = Time.time; }
            float u = Time.time - at;
            int side = h.Lane == 0 ? -1 : h.Lane == 2 ? 1 : (_e != null && _e.Runner.X > 0 ? -1 : 1);
            var t = g.transform;
            float out_ = Mathf.Min(4.2f, u * 8f), hop = Mathf.Max(0, Mathf.Sin(Mathf.Min(u * 3.2f, Mathf.PI)) * 1.3f);
            t.position += new Vector3(side * out_, hop, Mathf.Min(3f, u * 6f));
            t.rotation = Quaternion.Euler(Mathf.Min(40, u * 120), 0, -side * Mathf.Min(85, u * 300));
            if (u < .02f && Fx) Fx.Hit(t.position + Vector3.up * .6f, CurrentSpeed);
            if (u < .02f && _life) _life.Burst(h.Type, t.position, CurrentSpeed);   // fruit, planks, cardboard or newspapers fly
        }

        void ForgetView(int id)
        {
            _knocked.Remove(id); _knocked.Remove(-id);
            if (_dropShadows.TryGetValue(id, out var sh)) { if (sh) Destroy(sh); _dropShadows.Remove(id); }
        }

        void ResetSurprises()
        {
            _knocked.Clear(); _surpriseTold.Clear();
            foreach (var kv in _dropShadows) if (kv.Value) Destroy(kv.Value);
            _dropShadows.Clear(); _momBack = 0; _momLunge = 0; _stumbleUntil = 0;
        }

        /// How far behind the kid Mom runs: always in the picture (3 to 7 m), right on his heels after a knock.
        float MomBack(float gap, float dt)
        {
            _momLunge = Mathf.MoveTowards(_momLunge, 0, dt * .9f);
            float want = Mathf.Lerp(3.3f, 7.2f, Mathf.Clamp01(gap / RunRules.MaxGap)) - _momLunge * 1.5f;
            _momBack = _momBack <= 0 ? want : Mathf.Lerp(_momBack, want, Mathf.Clamp01(dt * 3f));
            if (!_momPoseLooked && Mom) { _momPoseLooked = true; _momPose = Mom.GetComponentInChildren<MomRunPose>(); }
            if (_momPose) _momPose.Fury = Mathf.Clamp01(1 - gap / 60f) + _momLunge;
            if (_look) { _look.Fear = Mathf.Clamp01(1 - gap / 50f); if (_momLunge > .6f) _look.Glance(); }
            return _momBack;
        }

        /// Gives the Mom model in the scene her chase run: gown hem up in the left hand, slipper high in the right.
        void SetUpMomRun()
        {
            var a = MomRig ? MomRig.Anim : null;
            if (a == null) return;
            ThobeLift.Attach(a.gameObject, "Left");
            _momPose = MomRunPose.Attach(a.gameObject); _momPoseLooked = true;
            KidLayers();
        }
        KidLookBack _look; RunnerBody _bodyAct;

        /// The acting layers ride on whichever hero model is in (a hero swap puts a new model under the kid's root).
        void KidLayers()
        {
            if (!KidRig || !KidRig.Anim) return;
            var g = KidRig.Anim.gameObject;
            if (_look && _look.gameObject == g) return;
            _look = KidLookBack.Attach(g);   // he looks back at her every few seconds
            int style = HeroStore.Playing != null && HeroStore.Playing.Id != null ? (HeroStore.Playing.Id.Length * 7 + HeroStore.Playing.Id[0]) & 15 : 0;
            _bodyAct = RunnerBody.Attach(g, Kid, style);   // lane lean, landing dip, ride hands and feet, menu wave
        }

        /// The kid's knock: a real stumble (held for a moment, the body pitching forward) and Mom lunges at him.
        void OnKnock()
        {
            _stumbleUntil = Time.time + .75f; _momLunge = 1f;
            KidRig.Play("Stumble", .04f);
            if (MomRig) MomRig.Play("Run");
            Sfx("thump", .7f);
        }

        /// True while the stumble plays; tilts the kid so it reads even on models with a weak Stumble clip.
        bool StumblePose(float dt)
        {
            bool on = Time.time < _stumbleUntil || (_e != null && _e.Stun > 0);
            if (!on) { if (Kid.localRotation != Quaternion.identity) Kid.localRotation = Quaternion.Slerp(Kid.localRotation, Quaternion.identity, dt * 12); return false; }
            float u = 1 - Mathf.Clamp01((_stumbleUntil - Time.time) / .75f);
            Kid.localRotation = Quaternion.Euler(Mathf.Sin(u * Mathf.PI) * 24f, 0, Mathf.Sin(u * Mathf.PI * 3) * 9f);
            KidRig.Play("Stumble", .04f);
            return true;
        }

        /// Teta while her power lasts: she runs between the kid and Mom, arms out, and Mom has to get past her.
        void GrandmaTick(RunnerSim r, float baseY, float momBack, float v, float dt)
        {
            if (!Grandma || _e == null) return;
            if (_grandmaRig == null) _grandmaRig = Grandma.GetComponent<CharacterRig>();
            if (_e.Power == PowerKind.Grandma)
            {
                float z = _z - momBack * .5f;
                bool fresh = Grandma.position.z > _z + 50 || Grandma.position.z < _z - 30;
                float x = fresh ? r.X : Mathf.Lerp(Grandma.position.x, r.X * .6f, dt * 4);
                Grandma.position = new Vector3(x, baseY, z);
                Grandma.rotation = Quaternion.identity;
                if (_grandmaRig)
                {
                    _grandmaRig.NaturalRun = 6.5f; _grandmaRig.MaxRate = 2.0f;
                    _grandmaRig.Play(Time.time < _grandmaBlockUntil ? (_grandmaRig.Has("Wave") ? "Wave" : "Throw") : "Run");
                    _grandmaRig.Tick(dt, v, 0, false);
                }
            }
            else if (Grandma.position.z > _z - 40 && Grandma.position.z < _z) Grandma.position = new Vector3(0, 0, 999);
        }

        /// Surprise warnings: a sound each time, the words the first time each kind shows up in a run.
        void OnSurpriseWarning(string kind)
        {
            Sfx("warn", .45f);
            if (_surpriseTold.Add(kind)) Hud.CueKey("warn_" + kind, 1.4f);
        }

        /// Red edges and a heartbeat when Mom is close (gap under 40), stronger the closer she is.
        void DangerTick(float gap, float dt, bool on)
        {
            if (_danger == null)
            {
                var safe = Hud && Hud.StartPanel ? Hud.StartPanel.transform.parent : null;
                if (safe == null) return;
                var go = new GameObject("DangerEdges", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform; rt.SetParent(safe.parent != null ? safe.parent : safe, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                _danger = go.GetComponent<Image>(); _danger.raycastTarget = false; _danger.sprite = EdgeSprite(); _danger.color = new Color(1, .12f, .1f, 0);
                rt.SetAsFirstSibling();
            }
            float want = on ? Mathf.Clamp01((40f - gap) / 30f) : 0;
            if (want > 0) { _dangerBeat += dt * Mathf.Lerp(1.4f, 3f, want); }
            float pulse = .65f + .35f * Mathf.Pow(Mathf.Abs(Mathf.Sin(_dangerBeat * Mathf.PI)), 6);
            var c = _danger.color; c.a = Mathf.MoveTowards(c.a, want * .55f * pulse, dt * 2.5f); _danger.color = c;
            if (want > .5f && Mathf.Repeat(_dangerBeat, 1f) < dt * 3f && on) Haptics.Buzz();
        }

        static Sprite _edge;
        static Sprite EdgeSprite()
        {
            if (_edge) return _edge;
            const int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Abs(x - (n - 1) / 2f) / ((n - 1) / 2f), dy = Mathf.Abs(y - (n - 1) / 2f) / ((n - 1) / 2f);
                    float d = Mathf.Max(dx, dy);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1f, d))));
                }
            tex.Apply();
            _edge = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f));
            return _edge;
        }
    }
}
