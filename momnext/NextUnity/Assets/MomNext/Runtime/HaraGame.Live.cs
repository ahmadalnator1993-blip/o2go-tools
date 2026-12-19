using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The live street on screen (Core/EndlessDirector.Live.cs, round v4): each live thing moves the way LiveMotion says for the
    /// seconds left before it reaches the kid (the street's own clock, so it matches the rules at every frame rate), with its
    /// warning; the district's tip under its name; the secret side alley's glowing gap; the narrow alley's walls.
    public sealed partial class HaraGame
    {
        EndlessDirector _liveFor;
        GameObject _secretView;
        double _secretToldT = -1, _alleyToldT = -1;
        float _tipAt = -1; string _tipKey;
        bool _secretMissTold;
        readonly List<GameObject> _lineup = new List<GameObject>();

        /// The view a live thing gets (HazardProp asks this first), or null for the usual one.
        static string LiveProp(Hazard h)
        {
            if (h.Tag == "alley" && h.Type == HazType.Wall) return "live_alley";
            if (h.Move.Length == 0)   // the second lane of a crossing car: its partner draws the car across both lanes
                return h.Tag == "live" && h.Type == HazType.Wall ? "live_none" : null;
            switch (LiveKinds.Base(h.Move))
            {
                case LiveKinds.HouseDoor: return "live_door";
                case LiveKinds.Seller: return "live_seller";
                case LiveKinds.Ball: return "live_ball";
                case LiveKinds.Wash: return "live_wash";
                case LiveKinds.TwoWay: return "live_twoway";
                case LiveKinds.Shutter: return "live_shutter";
                case LiveKinds.Barrier: return "live_barrier";
                case LiveKinds.Car: return "live_car";
                case LiveKinds.CarIn: return "live_carin";
                case MoveKinds.Roll: return "live_roll";
                case MoveKinds.Door: return "live_taxi";
                case MoveKinds.SlowCart: return "live_slowcart";
            }
            return null;   // the bus at its stop keeps the bus's own view
        }

        /// Per hazard view, last in SyncHazards: the live thing's pose for the seconds left before it reaches the kid.
        void LiveView(Hazard h, GameObject g)
        {
            if (_e == null || g == null) return;
            if (h.Tag == "alley" && h.Type == HazType.Wall) { AlleyWall(g, _e.Speed); return; }
            if (h.Move.Length == 0 || !LiveKinds.Moving(h.Move)) return;
            LivePoseView(h, g, h.T - _e.Clock);
        }

        /// Puts a live view in its pose at tta seconds before it reaches the kid (also used by the capture's lineup).
        void LivePoseView(Hazard h, GameObject g, double tta)
        {
            int dir; string k = LiveKinds.Base(h.Move, out dir);
            var p = LiveMotion.Pose(h.Move, h.Lane, h.Id, tta);
            var t = g.transform; int side = LiveMotion.SideOf(h.Lane, h.Id);
            bool blink = p.Tell && Mathf.Repeat(Time.time * 3.2f, 1f) < .55f;
            switch (k)
            {
                case LiveKinds.HouseDoor:
                    {
                        Mirror(t, side);
                        var hinge = t.Find("side/hinge"); if (hinge) hinge.localRotation = Quaternion.Euler(0, -100f * p.Open, 0);
                        var who = t.Find("side/person"); if (who) who.localPosition = new Vector3(p.X * side, 0, .1f);
                        break;
                    }
                case LiveKinds.Seller:
                    {
                        t.position += new Vector3(p.X, 0, p.Z);
                        var a = t.Find("arrow");
                        if (a)
                        {
                            bool on = p.Arrow != 0;
                            if (a.gameObject.activeSelf != on) a.gameObject.SetActive(on);
                            if (on) a.localScale = new Vector3(p.Arrow, 1, 1) * (blink ? 1.1f : 1f);
                        }
                        break;
                    }
                case LiveKinds.Ball:
                    {
                        t.position += new Vector3(p.X, 0, 0);
                        var b = t.Find("ball"); if (b) { b.localPosition = new Vector3(0, .32f + p.Y, 0); b.localRotation = Quaternion.Euler(0, 0, -p.Spin * Mathf.Rad2Deg); }
                        var boy = t.Find("boy"); if (boy) boy.localPosition = new Vector3(side * 4.6f - p.X, 0, .5f);   // he stays on his pavement
                        break;
                    }
                case LiveKinds.Wash:
                    {
                        Mirror(t, side);
                        var w = t.Find("water"); if (w) { float s = Mathf.Lerp(.15f, 1f, p.Open); w.localScale = new Vector3(s, 1, s); w.localPosition = new Vector3(side * (1 - s) * .9f, .02f, 0); }
                        break;
                    }
                case LiveKinds.Shutter:
                    { var pn = t.Find("panel"); if (pn) pn.localPosition = new Vector3(0, Mathf.Lerp(2.6f, 1.0f, p.Open) + .85f, 0); break; }
                case LiveKinds.Barrier:
                    { var arm = t.Find("arm"); if (arm) arm.localRotation = Quaternion.Euler(0, 0, 80f * (1 - p.Open)); break; }
                case LiveKinds.Car:
                    {
                        var car = t.Find("car");
                        if (car)
                        {
                            car.localPosition = new Vector3(RunRules.LaneX(h.Lane + 1) - RunRules.LaneX(h.Lane), 0, 0) * .5f + new Vector3(p.X, 0, 0);
                            car.localScale = new Vector3(dir < 0 ? -1 : 1, 1, 1);   // built nose left: from the left it drives right
                            var l = car.Find("lights"); if (l && l.gameObject.activeSelf != (!p.Tell || blink)) l.gameObject.SetActive(!p.Tell || blink);
                        }
                        break;
                    }
                case LiveKinds.CarIn:
                    {   // across the street as it noses out, then turned along the lane, its lights blinking with the horn
                        t.position += new Vector3(p.X, 0, 0);
                        int from = dir != 0 ? dir : side;
                        var car = t.Find("car"); if (car) car.localRotation = Quaternion.Euler(0, 90f * from * (1 - p.Open), 0);
                        var l = car ? car.Find("lights") : null; if (l && l.gameObject.activeSelf != (!p.Tell || blink)) l.gameObject.SetActive(!p.Tell || blink);
                        break;
                    }
                case LiveKinds.Bus:
                    t.position += new Vector3(p.X, 0, 0);   // pulling out of its stop
                    break;
                case MoveKinds.Roll:
                    {
                        t.position += new Vector3(p.X, 0, 0);
                        var c = t.Find("cyl"); if (c) c.localRotation = Quaternion.Euler(0, 0, -p.Spin * Mathf.Rad2Deg);
                        break;
                    }
                case MoveKinds.Door:
                    {
                        Mirror(t, -side);   // the door opens toward the middle of the street
                        var d = t.Find("side/door"); if (d) d.localRotation = Quaternion.Euler(0, 55f * p.Open, 0);
                        var bl = t.Find("side/blink"); if (bl && bl.gameObject.activeSelf != blink) bl.gameObject.SetActive(blink);
                        break;
                    }
                case MoveKinds.SlowCart:
                    {
                        t.position += new Vector3(0, 0, p.Z);
                        foreach (Transform c in t) if (c.name == "wheel") c.Rotate(0, -360f * Time.deltaTime * Mathf.Clamp01(p.Z), 0, Space.Self);
                        break;
                    }
            }
        }

        static void Mirror(Transform root, int side)
        {
            var s = root.Find("side");
            if (s) s.localScale = new Vector3(side < 0 ? -1 : 1, 1, 1);
        }

        /// The narrow alley's walls: each row's wall reaches along the street to the next row (EndlessPlanner.AlleyStep on), so they read as one.
        static void AlleyWall(GameObject g, float speed)
        {
            var w = g.transform.Find("wall");
            if (w == null) return;
            float len = Mathf.Max(1f, (float)EndlessPlanner.AlleyStep * speed + .3f);
            w.localScale = new Vector3(1, 1, len);
            w.localPosition = new Vector3(0, 0, len * .5f);
        }

        /// The live street's events. True when handled here.
        bool LiveOnEvent(string e, string k, string arg)
        {
            if (_e == null || _chase != null) return false;
            switch (k)
            {
                case "move_warning":
                    if (!LiveKinds.Moving(arg)) return false;
                    OnSurpriseWarning(LiveKinds.Base(arg));   // the sound each time, the words the first time in a run
                    return true;
                case "live_tell":
                    {
                        int c = arg.IndexOf(':'); string kind = c < 0 ? arg : arg.Substring(0, c);
                        switch (kind)
                        {
                            case LiveKinds.HouseDoor: Sfx("warn", .3f); break;                    // the creak
                            case LiveKinds.Car: Sfx("ring", .55f); CamRig.Shake(.05f); break;      // the horn
                            case LiveKinds.Bus: Sfx("warn", .25f); break;                          // the blinker's tick
                            case LiveKinds.Seller: Sfx("swipe", .3f); break;
                            case LiveKinds.Barrier: case LiveKinds.Shutter: Sfx("crunch", .25f); break;
                        }
                        return true;
                    }
                case "live_slip": Hud.CueKey("live_slip", 1.4f); return true;
                case "live_heavy_end": return true;
                case "live_stall_top": Hud.CueKey("live_stall_top", .9f); Sfx("yay", .45f); if (Fx) Fx.Land(Kid.position, Kid.position.y); return true;
                case "secret_taken":
                    Hud.CueKey("live_secret_taken", 2.0f); Sfx("yay", .9f); Haptics.Buzz();
                    CamRig.Kick(new Vector3(arg == "0" ? -.3f : .3f, .05f, .25f));
                    if (Fx) { Fx.Coin(Kid.position); Fx.Coin(Kid.position + Vector3.up * .4f); }
                    return true;
                case "secret_missed":
                    if (!_secretMissTold) { _secretMissTold = true; Hud.CueKey("live_secret_missed", 1.4f); }
                    return true;
                case "district":
                    {   // the district's tip comes under its name, once the "stage" banner has had its moment
                        int n;
                        if (int.TryParse(arg, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n)) { _tipKey = LiveDistricts.TipKey(n); _tipAt = Time.time + 2.7f; }
                        return true;
                    }
            }
            return false;
        }

        /// Per frame, after the play study's: the run's own reset, the district tip, the secret alley's gap and the alley's word.
        void LiveUpdate(float dt)
        {
            var e = _e;
            if (e == null) return;
            if (e != _liveFor)
            {
                _liveFor = e; _secretToldT = -1; _alleyToldT = -1; _tipAt = -1; _secretMissTold = false;
                if (_secretView) _secretView.SetActive(false);
            }
            if (_tipAt > 0 && Time.time >= _tipAt) { _tipAt = -1; if (!string.IsNullOrEmpty(_tipKey)) Hud.CueKey(_tipKey, 2.4f); }
            double now = e.Clock;
            var s = e.NextSecret;
            bool show = s != null && s.T - now < 4.0 && s.T - now > -0.4 && !e.Finished && !_replaying;
            if (show && _secretView == null && Art) _secretView = Art.LiveSecret();
            if (_secretView)
            {
                if (_secretView.activeSelf != show) _secretView.SetActive(show);
                if (show)
                {
                    int side = s.Lane == 0 ? -1 : 1;
                    float y = e.Plan.VisualHeightAt(s.M);
                    _secretView.transform.position = new Vector3(RunRules.LaneX(s.Lane), y, _zBase + (float)s.M);
                    var sd = _secretView.transform.Find("side"); if (sd) sd.localScale = new Vector3(side, 1, 1);
                    var fr = _secretView.transform.Find("side/frame"); if (fr) fr.localScale = Vector3.one * (1f + .06f * Mathf.Sin(Time.time * 9f));
                    if (s.T - now < 2.0 && _secretToldT != s.T) { _secretToldT = s.T; Hud.CueKey("live_secret_tell", 1.4f); Sfx("ring", .35f); }
                }
            }
            foreach (var al in e.Plan.AlleySpans)
                if (al[0] - now < 1.6 && al[0] - now > 0 && _alleyToldT != al[0]) { _alleyToldT = al[0]; Hud.CueKey("live_alley", 1.6f); }
        }

        // ---------------------------------------------------------------- the capture

        /// Starts an endless run whose first streets show every live thing in turn, whatever the distance (the capture's
        /// "live street" shot; a normal run brings them in by district and stage).
        public void LiveStreetForCapture()
        {
            EndlessPlanner.LiveShowcase = true;
            try { BeginEndless(); }
            finally { EndlessPlanner.LiveShowcase = false; }
        }

        /// Lines up one view of every live thing in front of the kid, each posed as it would be tta seconds before it reaches
        /// him (2.0: on their way in, with their warnings; 0: in place). Call again to re-pose; ClearLiveLineupForCapture ends it.
        public void LiveLineupForCapture(float tta)
        {
            ClearLiveLineupForCapture();
            if (!Art) return;
            var kinds = new List<string>(LiveKinds.All) { LiveKinds.WithSide(LiveKinds.Seller, -1), MoveKinds.Roll, MoveKinds.Door, MoveKinds.SlowCart };
            kinds.Remove(LiveKinds.Seller);
            for (int i = 0; i < kinds.Count; i++)
            {
                var mv = kinds[i]; var kind = LiveKinds.Base(mv);
                int lane = LiveKinds.Side(kind) ? (i % 2 == 0 ? 0 : 2) : kind == LiveKinds.Car ? 0 : i % 3;
                if (kind == LiveKinds.Seller) lane = 1;
                var h = new Hazard { Id = 1000 + i, Type = LiveKinds.Type(kind), Lane = lane, Move = mv, Tag = "live" };
                var g = Art.Get(h.Type, LiveProp(h));
                g.transform.position = new Vector3(RunRules.LaneX(lane), 0, _z + 12f + 7f * i);
                g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one;
                LivePoseView(h, g, tta);
                _lineup.Add(g);
            }
        }

        public void ClearLiveLineupForCapture()
        {
            foreach (var g in _lineup) if (g) Art.Release(g.name, g);
            _lineup.Clear();
        }
    }
}
