using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The kid's new verbs on screen (Core/EndlessDirector.Moves.cs): the props (walls, trampolines, wires, handrails) laid
    /// to the rules, the two-handed hang (KidHangPose), the wall run's tilt, the flip's somersault, the grind's sparks, the
    /// perfect landing's punch, a small trick-chain readout at the side of the screen and the first-time hints.
    public sealed partial class HaraGame
    {
        readonly Dictionary<int, GameObject> _mvViews = new Dictionary<int, GameObject>();
        readonly Dictionary<MoveKind, Stack<GameObject>> _mvPool = new Dictionary<MoveKind, Stack<GameObject>>();
        readonly Dictionary<int, MoveKind> _mvHintFor = new Dictionary<int, MoveKind>();
        KidHangPose _hangPose;
        RectTransform _mvChainRoot; Text _mvChainMul, _mvChainN; Image _mvChainFill; CanvasGroup _mvChainGroup;
        Text _mvPop; CanvasGroup _mvPopGroup;
        float _mvRoll, _mvGrindX, _mvSparkT, _mvBusHintAt; int _mvAirCues;
        EndlessDirector _mvFor;
        const string MvHintKey = "momnext_mv_hint_";

        /// Every running endless frame, after the kid is posed (HaraGame.UpdateEndless).
        void MovesFrame(RunnerSim r, float baseY, float dt)
        {
            if (_e == null) return;
            if (_mvFor != _e) { _mvFor = _e; MovesClear(); _mvAirCues = 0; }
            MovesViews();
            if (_chase != null) return;   // Play as Mom: the props only, the kid is the autopilot's
            MovesPose(r, dt);
            MovesChainHud(dt);
            MovesBusHint();
        }

        void MovesClear()
        {
            foreach (var kv in _mvViews) MovesRelease(kv.Value);
            _mvViews.Clear(); _mvHintFor.Clear();
            if (_mvChainRoot) _mvChainRoot.gameObject.SetActive(false);
        }

        void MovesRelease(GameObject g)
        {
            if (!g) return;
            g.SetActive(false);
            var k = MoveKindOf(g.name);
            if (!_mvPool.TryGetValue(k, out var s)) _mvPool[k] = s = new Stack<GameObject>();
            s.Push(g);
        }

        static MoveKind MoveKindOf(string viewName)
        {
            foreach (MoveKind k in System.Enum.GetValues(typeof(MoveKind))) if (viewName == "Move_" + k) return k;
            return MoveKind.Wall;
        }

        GameObject MovesGet(MoveKind k)
        {
            if (_mvPool.TryGetValue(k, out var s) && s.Count > 0) { var g = s.Pop(); g.SetActive(true); return g; }
            return Art ? Art.MoveView(k) : null;
        }

        /// Lays each prop in view on the street: the wall mirrored to its side, the trampoline on its bus roof, the wire's
        /// cable from the roof mast down to the pavement post, the handrail on the lane's outer edge.
        void MovesViews()
        {
            var plan = _e.Plan; var live = new HashSet<int>();
            foreach (var p in _e.MoveProps)
            {
                double rel = p.At - _e.Distance;
                if (rel > EndlessDirector.ViewAhead + 5 || rel + p.Length < -14) continue;
                live.Add(p.Id);
                if (!_mvViews.TryGetValue(p.Id, out var g)) { g = MovesGet(p.Kind); if (!g) continue; _mvViews[p.Id] = g; }
                float x = RunRules.LaneX(p.Lane), y = plan.VisualHeightAt(p.At);
                var t = g.transform;
                t.position = new Vector3(x, y + (p.Kind == MoveKind.Trampoline ? p.Height : 0f), _zBase + (float)p.At);
                float side = p.Kind == MoveKind.Wall ? p.Side : p.Lane == 0 ? -1 : 1;
                t.localScale = new Vector3(side < 0 ? -1 : 1, 1, p.Kind == MoveKind.Wall ? p.Length / (MovesRules.WallBefore + MovesRules.WallAfter)
                                                             : p.Kind == MoveKind.Rail ? p.Length / MovesRules.RailLength : 1f);
                // a prop placed close in front grows in rather than popping
                float grow = Mathf.Clamp01((float)(EndlessDirector.ViewAhead + 5 - rel) / 12f);
                if (grow < 1) t.localScale = Vector3.Scale(t.localScale, new Vector3(1, Mathf.Max(.05f, grow), 1));
                if (p.Kind == MoveKind.Wire) WireLay(p, t, side);
                if (p.Kind == MoveKind.Trampoline)
                {   // the mat dips when he lands on it
                    var mat = t.childCount > 1 ? t.GetChild(1) : null;
                    if (mat) mat.localScale = new Vector3(1.25f, .05f, 1.35f) * 1f + (p.Used && rel > -3 ? Vector3.down * .03f : Vector3.zero);
                }
                if (!_mvHintFor.ContainsKey(p.Id)) _mvHintFor[p.Id] = p.Kind;
                MovesHint(p, rel);
            }
            var dead = new List<int>();
            foreach (var kv in _mvViews) if (!live.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (var id in dead) { MovesRelease(_mvViews[id]); _mvViews.Remove(id); _mvHintFor.Remove(id); }
        }

        /// The wire's mast at the roof end, the cable down to its post, and the handle: on the kid's hands while he zips.
        void WireLay(MoveProp p, Transform t, float side)
        {
            float L = p.Length, h0 = p.H0 + .05f, h1 = p.H1 + .05f;
            var mast = t.Find("mast"); if (mast) mast.localPosition = new Vector3(0, p.Height, 0);
            var post = t.Find("post");
            if (post) { post.localPosition = new Vector3(0, 0, L); post.localScale = new Vector3(1, h1 + .2f, 1); }
            var arm = t.Find("arm"); if (arm) arm.localPosition = new Vector3(0, h1 + .15f, L);
            var cable = t.Find("cable");
            if (cable)
            {
                var a = new Vector3(0, h0, 0); var b = new Vector3(0, h1, L); var d = b - a;
                cable.localPosition = (a + b) * .5f;
                cable.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                cable.localScale = new Vector3(1, d.magnitude * .5f, 1);
            }
            var handle = t.Find("handle");
            if (handle)
            {
                double rel = _e.OnWire == p ? _e.Distance - p.At : p.Used ? p.Length : 0;   // left at the bottom once he has ridden it
                handle.localPosition = new Vector3(0, p.WireHands(rel) + .05f, (float)rel);
            }
        }

        /// The kid's body for each move: hands on the line or the wire, tilted along a wall, round in a flip, on the rail.
        void MovesPose(RunnerSim r, float dt)
        {
            if (KidRig && KidRig.Anim)
            {
                var g = KidRig.Anim.gameObject;
                if (_hangPose == null || _hangPose.gameObject != g) _hangPose = KidHangPose.Attach(g, Kid);
            }
            bool hang = r.Hanging && _chase == null;
            if (_hangPose)
            {
                _hangPose.Active = hang;
                _hangPose.Mode = _e.OnWire != null ? KidHangPose.Grip.Wire : KidHangPose.Grip.Line;
                _hangPose.RopeY = Kid.position.y + RunRules.LineReach + (_e.OnWire != null ? -.15f : .05f);   // the wire's handle bar hangs under its cable
                _hangPose.Reduced = CamRig && CamRig.ReducedMotion;
            }
            if (_bodyAct) _bodyAct.HandsUp = r.Floating || (r.Hanging && !_hangPose);   // the balloons keep the old hands-up; lines are KidHangPose's

            // grinding: he rides along the rail on the lane's edge, sparks flying
            float gx = _e.Grinding ? (r.Lane == 0 ? -.62f : .62f) : 0f;
            _mvGrindX = Mathf.MoveTowards(_mvGrindX, gx, dt * 6f);
            if (Mathf.Abs(_mvGrindX) > .001f) Kid.position += new Vector3(_mvGrindX, 0, 0);
            if (_e.Grinding && Fx && (_mvSparkT -= dt) <= 0) { _mvSparkT = .08f; Fx.Coin(Kid.position - Vector3.up * .95f); }

            // the wall run: tilted along the wall with the feet on it; a flip: a somersault round the middle of the body
            int wall = r.WallRunSide;
            float roll = wall != 0 ? wall * 58f : 0f;
            _mvRoll = Mathf.MoveTowards(_mvRoll, roll, dt * 420f);
            Quaternion q = Quaternion.identity; bool posed = false;
            if (Mathf.Abs(_mvRoll) > .5f)
            {
                q = Quaternion.Euler(0, 0, _mvRoll); posed = true;
                Kid.position += new Vector3(_mvRoll / 58f * .5f, 0, 0);   // over toward the wall, the feet on its face
            }
            if (r.Flipping)
            {
                float u = Mathf.Clamp01(r.FlipT / RunRules.FlipTime);
                float a = 360f * (u * u * (3 - 2 * u));
                q = q * Quaternion.Euler(a, 0, 0); posed = true;
            }
            if (posed)
            {
                var c = Vector3.up * .65f;
                Kid.localRotation = q;
                Kid.position += c - q * c;   // turn round the waist, not the feet
            }
        }

        // ---------------------------------------------------------------- the chain readout and the pops

        void MovesChainHud(float dt)
        {
            bool show = _chase == null && !_replaying && !_e.Finished && _e.Chain >= 3;
            if (_mvChainRoot == null)
            {
                if (!show || !Hud || !Hud.StartPanel) return;
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _mvChainRoot = UiKit.Rect("MovesChain", safe, new Vector2(.015f, .60f), new Vector2(.2f, .648f));
                var bg = UiKit.Img(_mvChainRoot, "Bg", Vector2.zero, Vector2.one, new Color(.12f, .08f, .2f, .72f));
                bg.raycastTarget = false;
                _mvChainMul = UiKit.Txt(_mvChainRoot, "Mul", new Vector2(.04f, .2f), new Vector2(.46f, .98f), 40, TextAnchor.MiddleCenter, UiKit.Sun);
                _mvChainMul.font = UiKit.Heavy; UiKit.Outlined(_mvChainMul, 2f);
                _mvChainN = UiKit.Txt(_mvChainRoot, "N", new Vector2(.46f, .2f), new Vector2(.97f, .98f), 32, TextAnchor.MiddleCenter, Color.white);
                _mvChainFill = UiKit.Meter(_mvChainRoot, "Next", new Vector2(.08f, .02f), new Vector2(.92f, .2f), UiKit.Sun);
                _mvChainGroup = _mvChainRoot.gameObject.AddComponent<CanvasGroup>(); _mvChainGroup.blocksRaycasts = false; _mvChainGroup.interactable = false;
            }
            if (_mvChainRoot.gameObject.activeSelf != show) _mvChainRoot.gameObject.SetActive(show);
            if (!show) return;
            bool rtl = UiText.RightToLeft(_lang);
            UiKit.At(_mvChainRoot, new Vector2(.015f, .60f), new Vector2(.2f, .648f), rtl);
            _mvChainMul.text = "×" + _e.ChainMul;
            ArabicLabel.Set(_mvChainN, UiText.Get("mv_chain", _lang) + " " + _e.Chain);
            UiKit.SetMeter(_mvChainFill, MovesRules.ChainFraction(_e.Chain));
            _mvChainGroup.alpha = Mathf.MoveTowards(_mvChainGroup.alpha, 1f, dt * 4f);
        }

        /// A short word over the street for a trick ("Flip! +40"), under the combo's big word.
        void MovesPop(string text, Color c)
        {
            if (!Hud || !Hud.StartPanel) return;
            if (_mvPop == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _mvPop = UiKit.Title(safe, "MovesPop", new Vector2(.1f, .4f), new Vector2(.9f, .46f), 58, UiKit.Sun);
                _mvPop.raycastTarget = false;
                _mvPopGroup = _mvPop.gameObject.AddComponent<CanvasGroup>(); _mvPopGroup.blocksRaycasts = false;
            }
            _mvPop.transform.SetAsLastSibling();
            _mvPop.color = c;
            ArabicLabel.Set(_mvPop, text);
            _mvPop.gameObject.SetActive(true); _mvPopGroup.alpha = 1;
            UiTween.Pop(_mvPop.transform, 0, .5f);
            UiTween.Fade(_mvPopGroup, 1, 0, .4f, .7f, () => { if (_mvPop) _mvPop.gameObject.SetActive(false); });
        }

        // ---------------------------------------------------------------- first-time hints

        static bool HintDue(string kind) => PlayerPrefs.GetInt(MvHintKey + kind, 0) < 2;
        static void HintShown(string kind) { PlayerPrefs.SetInt(MvHintKey + kind, PlayerPrefs.GetInt(MvHintKey + kind, 0) + 1); PlayerPrefs.Save(); }

        /// About two seconds before a prop, the first two times ever, a word on how to use it.
        void MovesHint(MoveProp p, double rel)
        {
            if (_chase != null || _replaying || p.Used) return;
            float v = Mathf.Max(1f, _e.GroundSpeed);
            if (rel < 0 || rel / v > 2.2f || rel / v < 1.6f) return;
            string kind = p.Kind.ToString().ToLowerInvariant();
            if (!HintDue(kind) || _mvHintFor.TryGetValue(-p.Id, out _)) return;
            if (p.Kind == MoveKind.Rail && _e.Ride == RideKind.None) return;
            _mvHintFor[-p.Id] = p.Kind;
            Hud.CueKey(p.Kind == MoveKind.Wall ? "mv_wall_hint" : p.Kind == MoveKind.Wire ? "mv_wire_hint" : p.Kind == MoveKind.Trampoline ? "mv_trampoline_hint" : "mv_rail_hint", 2.2f);
            HintShown(kind);
        }

        /// The first times a bus with no way up comes at him in his lane: swipe up twice.
        void MovesBusHint()
        {
            if (_chase != null || _replaying || Time.time < _mvBusHintAt) return;
            if (!HintDue("double")) { _mvBusHintAt = float.MaxValue; return; }   // shown twice already: never read the setting again
            var r = _e.Runner; float v = Mathf.Max(1f, _e.GroundSpeed);
            foreach (var h in _e.Hazards)
            {
                if (h.Type != HazType.Car || !h.Bus || h.Lane != r.Lane || h.Resolved || r.Floor > 0) continue;
                float tt = h.Dist / v;
                if (tt < 1.2f || tt > 1.9f) continue;
                _mvBusHintAt = Time.time + 20f; HintShown("double");
                Hud.CueKey("mv_double_hint", 2f);
                return;
            }
        }

        // ---------------------------------------------------------------- events

        /// The moves' events (EndlessDirector.Moves.cs); true when it was one of them.
        bool MovesOnEvent(string k, string arg)
        {
            if (_chase != null) return false;   // Play as Mom: her run's moves get no kid's cues
            int mul = _e != null ? _e.ChainMul : 1;
            switch (k)
            {
                case "air_jump":
                    _djUntil = Time.time + .6f; if (KidRig) KidRig.Play("DoubleJump"); Sfx("jump", .75f);
                    if (Fx) Fx.Land(Kid.position, Kid.position.y);   // a puff under his feet, mid-air
                    if (++_mvAirCues <= 2) MovesPop(UiText.Get("mv_double", _lang), UiKit.Sky);
                    return true;
                case "flip": MovesPop(UiText.Format("mv_flip", _lang, MovesRules.FlipScore * mul), UiKit.Sun); Sfx("near", .6f); return true;
                case "flip_miss": Hud.CueKey("mv_flip_miss", 1.4f); Sfx("thump", .6f); if (CamRig) CamRig.Shake(.15f); return true;
                case "wall_run": MovesPop(UiText.Get("mv_wall", _lang), UiKit.Leaf); Sfx("swipe", .8f); return true;
                case "wall_jump": MovesPop(UiText.Get("mv_wall_jump", _lang), UiKit.Leaf); Sfx("jump", .8f); return true;
                case "wall_end": return true;
                case "trampoline":
                    Sfx("swipe", .9f); Sfx("yay", .6f); Haptics.Buzz();
                    if (CamRig) CamRig.Kick(new Vector3(0, .35f, -.25f));
                    MovesPop(UiText.Get("mv_trampoline", _lang), UiKit.Sky);
                    if (HintDue("flip")) { HintShown("flip"); Hud.CueKey("mv_flip_hint", 1.8f); }
                    return true;
                case "wire": MovesPop(UiText.Get("mv_wire", _lang), UiKit.Sky); Sfx("swipe", .7f); HangHint(); return true;
                case "wire_end": case "wire_off": Sfx("pick", .5f); return true;
                case "grind": MovesPop(UiText.Get("mv_grind", _lang), UiKit.Orange); Sfx("near", .5f); return true;
                case "grind_end": return true;
                case "perfect_land":
                    MovesPop(UiText.Format("mv_perfect", _lang, MovesRules.PerfectScore * mul), UiKit.Sun);
                    Sfx("yay", .8f); Haptics.Buzz(); HitStop(.06f);
                    if (CamRig) { CamRig.Shake(.12f); CamRig.Kick(new Vector3(0, -.18f, -.12f)); }
                    if (Fx) { Fx.Land(Kid.position, Kid.position.y); Fx.Coin(Kid.position); }
                    return true;
                case "chain_up": MovesPop(UiText.Format("mv_chain_up", _lang, arg), UiKit.Pink); Sfx("ring", .6f); return true;
                case "chain_lost": Hud.SetCue(UiText.Format("mv_chain_lost", _lang, arg), 1.2f); return true;
                case "move_prop": return true;
                case "hang": HangHint(); Sfx("swipe", .6f); return false;   // others may want the line's grab too
            }
            return false;
        }

        void HangHint() { if (HintDue("hang")) { HintShown("hang"); Hud.CueKey("mv_hang_hint", 1.8f); } }

        // ---------------------------------------------------------------- capture

        /// For the capture: during an endless run, puts the kid into one of the moves where he is ("line", "wire", "wall",
        /// "trampoline", "grind", "flip", "double", "perfect", "chain"); false when no run is going.
        public bool MovesForCapture(string what)
        {
            if (_e == null || !_running || _chase != null) return false;
            bool ok = _e.MovesDemo(what);
            if (ok && what == "grind") ShowRide(_e.Ride);
            return ok;
        }
    }
}
