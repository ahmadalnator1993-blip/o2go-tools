using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Round v4, Mom and the chase (Core/EndlessDirector.Chase.cs): the skateboard button's rule (free the first time, then a
    /// rewarded ad) and its lead on the gap meter, the camera turning in a close chase, Mom ducking into an alley and standing
    /// ahead of the kid, Dad's pickup with its open bed, the weekly boss Um Mohammad's start and reward, and Mom's new lines
    /// in speech bubbles.
    public sealed partial class HaraGame
    {
        float _camTurn, _alleyX; bool _momAheadShown, _skateAdBusy; int _bossSec;
        Transform _pickupView; CastActor _pickupDad; float _pickupOff = -14f; readonly Transform[] _pickupWheels = new Transform[4];

        // ---------- run start (HaraGame.cs, beside PlayRunStart) ----------
        void ChaseRunStart()
        {
            _camTurn = 0; _bossSec = 0; _momAheadShown = false;
            if (CamRig) CamRig.Turn = 0;
            if (_pickupView) _pickupView.gameObject.SetActive(false);
            if (_pickupDad != null) _pickupDad.Show(false);
            if (Mom) Mom.rotation = Quaternion.identity;
            if (_e == null || _chase != null || _replaying) return;
            if (_e.Level != null || _daily || _seededRun || _ghost != null) return;   // stages, daily routes and codes stay equal rules
            int week = WeeklyBoss.Week(System.DateTime.Now);
            if (WeeklyBoss.Due(PlayerPrefs.GetInt(WeeklyBoss.BeatenKey, int.MinValue), week)) _e.StartBoss();
        }

        // ---------- the garage button (HaraGame.Campaign.cs OnRide) ----------
        /// The skateboard is free the first time; every ride after that is earned with a rewarded ad. The run waits under the
        /// ad (no pause menu over it) and comes back with a three-two-one.
        void ChaseRide(RideKind k)
        {
            if (_e == null || !_running || _e.GarageRideUsed || _e.Finished || _skateAdBusy) return;
            if (!SkateRule.NeedsAd(k, PlayerPrefs.GetInt(SkateRule.FreeKey, 0)))
            {
                if (_e.UseGarageRide(k) && SkateRule.IsSkate(k) && !_replaying) { PlayerPrefs.SetInt(SkateRule.FreeKey, 1); PlayerPrefs.Save(); }
                return;
            }
            if (!Monetize.RewardedReady) { Hud.CueKey("chase_skate_no_ad", 1.6f); return; }
            var run = _e;
            _skateAdBusy = true; _cine = true; AudioListener.pause = true;
            Monetize.ShowRewarded(RewardPlacements.SkateRide, ok =>
            {
                _skateAdBusy = false; AudioListener.pause = false;
                if (this == null) return;
                _cine = false; _input.Reset();
                if (!_running || _e != run || run.Finished) return;
                if (ok) run.UseGarageRide(k);
                Time.timeScale = 0; StartCoroutine(ResumeCount());   // back in with a three-two-one, frozen meanwhile
            });
        }

        /// The ride button's badge: true when the next skateboard ride needs an ad (StageHud).
        internal static bool SkateNeedsAd(RideKind k) => SkateRule.NeedsAd(k, PlayerPrefs.GetInt(SkateRule.FreeKey, 0));

        // ---------- every frame (UpdateEndless, after the street and the HUD) ----------
        void ChaseUpdate(float dt)
        {
            var e = _e;
            if (e == null || _chase != null) return;
            float want = e.CloseChase && !_replaying ? 1f : 0f;   // #20: swing round to show her on his heels
            _camTurn = Mathf.MoveTowards(_camTurn, want, dt * (want > _camTurn ? 1.6f : 1.1f));
            if (CamRig) CamRig.Turn = Mathf.SmoothStep(0f, 1f, _camTurn);
            MomAheadView(e, dt);
            PickupView(e, dt);
            if (e.BossUp)
            {
                int s = Mathf.CeilToInt(e.BossLeft);
                if (s != _bossSec && s > 0 && s % 10 == 0) { _bossSec = s; Hud.SetCue(UiText.Format("chase_boss_left", _lang, s), 1.2f); }
            }
        }

        /// #19: into the alley at the side of the street, then standing in his lane ahead, facing him with her arms out.
        void MomAheadView(EndlessDirector e, float dt)
        {
            var h = e.Ahead;
            if (h != null && _views.TryGetValue(h.Id, out var g) && g.activeSelf) g.SetActive(false);   // she is the obstacle, not a cart
            if (e.AlleyPhase == 1)
            {
                float side = h != null && h.Lane == 0 ? 1f : -1f;
                _alleyX = Mathf.MoveTowards(_alleyX, side * 7.5f, dt * 9f);
                Mom.position = new Vector3(_alleyX, Mom.position.y, Mom.position.z);
                _momAheadShown = true;
                return;
            }
            if (e.AlleyPhase == 2 && h != null && !(h.Resolved && h.Dist < -2.5f))
            {
                Mom.position = new Vector3(RunRules.LaneX(h.Lane), e.Plan.VisualHeightAt(h.At), _z + h.Dist);
                Mom.rotation = Quaternion.Euler(0, 180, 0);
                MomRig.Play(h.Resolved ? "Run" : "Idle");
                _momAheadShown = true;
                return;
            }
            if (_momAheadShown)
            {   // back behind him
                _momAheadShown = false; Mom.rotation = Quaternion.identity; MomRig.Play("Run");
            }
            _alleyX = Mom.position.x;
        }

        // ---------- #22: Dad's pickup ----------
        void PickupView(EndlessDirector e, float dt)
        {
            if (e.PickupPhase == 0 || e.PickupLane < 0 || e.Finished)
            {
                if (_pickupView && _pickupView.gameObject.activeSelf) _pickupView.gameObject.SetActive(false);
                if (_pickupDad != null) _pickupDad.Show(false);
                _pickupOff = -14f;
                return;
            }
            if (!_pickupView) _pickupView = BuildPickup();
            if (!_pickupView.gameObject.activeSelf) { _pickupView.gameObject.SetActive(true); _pickupOff = -14f; }
            var r = e.Runner;
            float target;
            switch (e.PickupPhase)
            {
                case 1: target = Mathf.Lerp(-14f, -1.5f, 1f - e.PickupLeft / EndlessDirector.PickupTell); _pickupOff = target; break;
                case 2: target = r.Lane == e.PickupLane && !r.Airborne ? -3.4f : .9f; break;   // waits just behind him when he is in its lane on foot
                case 3: target = .9f; break;                                                // he stands in the bed
                default: target = _pickupOff + dt * 16f; break;                             // drives off ahead
            }
            _pickupOff = e.PickupPhase == 1 ? target : Mathf.MoveTowards(_pickupOff, target, dt * (e.PickupPhase >= 4 ? 16f : 7f));
            float baseY = e.Plan.VisualHeightAt(e.Distance);
            _pickupView.position = new Vector3(RunRules.LaneX(e.PickupLane), baseY, _z + _pickupOff);
            _pickupView.rotation = Quaternion.identity;
            float spin = (e.GroundSpeed + (e.PickupPhase == 1 || e.PickupPhase >= 4 ? 6f : 0f)) / .38f * Mathf.Rad2Deg * dt;
            foreach (var w in _pickupWheels) if (w) w.Rotate(spin, 0, 0, Space.Self);
            var d = Actor(ref _pickupDad, "dad", new Color(.3f, .45f, .7f), 1.85f);
            d.Show(true);
            d.T.position = _pickupView.position + new Vector3(-.35f, .55f, 1.45f);
            d.T.rotation = Quaternion.identity; d.T.localScale = Vector3.one * .72f;
            d.Play("Idle"); d.Tick(dt, 0);
        }

        /// An original little pickup from primitives: a white body, a teal cab with an open window, an open bed behind it.
        Transform BuildPickup()
        {
            var root = new GameObject("DadPickup").transform;
            root.SetParent(_castRoot, false);
            var body = new Color(.93f, .92f, .88f); var cab = new Color(.2f, .55f, .58f); var dark = new Color(.15f, .15f, .17f);
            Box(root, "Chassis", new Vector3(0, .62f, 0), new Vector3(1.8f, .42f, 4.8f), body);
            Box(root, "BedL", new Vector3(-.86f, 1.12f, -.9f), new Vector3(.08f, .5f, 2.6f), body);
            Box(root, "BedR", new Vector3(.86f, 1.12f, -.9f), new Vector3(.08f, .5f, 2.6f), body);
            Box(root, "Tail", new Vector3(0, 1.12f, -2.18f), new Vector3(1.8f, .5f, .08f), body);
            Box(root, "CabLow", new Vector3(0, 1.1f, 1.45f), new Vector3(1.76f, .55f, 1.7f), cab);
            Box(root, "CabRoof", new Vector3(0, 1.98f, 1.35f), new Vector3(1.76f, .1f, 1.4f), cab);
            Box(root, "PostL", new Vector3(-.82f, 1.6f, 2.05f), new Vector3(.08f, .7f, .08f), cab);
            Box(root, "PostR", new Vector3(.82f, 1.6f, 2.05f), new Vector3(.08f, .7f, .08f), cab);
            Box(root, "PostBL", new Vector3(-.82f, 1.6f, .68f), new Vector3(.08f, .7f, .08f), cab);
            Box(root, "PostBR", new Vector3(.82f, 1.6f, .68f), new Vector3(.08f, .7f, .08f), cab);
            Box(root, "Bumper", new Vector3(0, .5f, 2.45f), new Vector3(1.86f, .2f, .12f), dark);
            var lamp = Box(root, "Lamp", new Vector3(.6f, .78f, 2.42f), new Vector3(.3f, .14f, .06f), new Color(1f, .95f, .6f));
            lamp.transform.localScale = new Vector3(.3f, .14f, .06f);
            int i = 0;
            foreach (var p in new[] { new Vector3(-.9f, .38f, 1.5f), new Vector3(.9f, .38f, 1.5f), new Vector3(-.9f, .38f, -1.5f), new Vector3(.9f, .38f, -1.5f) })
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(w.GetComponent<Collider>());
                w.name = "Wheel" + i; w.transform.SetParent(root, false); w.transform.localPosition = p;
                w.transform.localRotation = Quaternion.Euler(0, 0, 90); w.transform.localScale = new Vector3(.76f, .14f, .76f);
                if (Art && Art.Limestone) w.GetComponent<Renderer>().sharedMaterial = Art.Limestone;
                HaraPalette.Tint(w, dark);
                _pickupWheels[i++] = w.transform;
            }
            root.gameObject.SetActive(false);
            return root;
        }

        GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Color c)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            if (Art && Art.Limestone) g.GetComponent<Renderer>().sharedMaterial = Art.Limestone;
            HaraPalette.Tint(g, c);
            return g;
        }

        // ---------- the director's events (OnEndlessEvent, before the play study and the cast) ----------
        bool ChaseOnEvent(string e, string k, string arg)
        {
            if (_e == null || _chase != null) return false;
            switch (k)
            {
                case "momline":
                    ShowMomLine(ChaseLines.Parse(e));
                    return true;
                case "skate_lead":
                    {
                        int n; if (!int.TryParse(arg, out n)) n = (int)EndlessDirector.SkateBurst;
                        Hud.SetCue(UiText.Format("chase_skate_lead", _lang, n), 1.8f); Sfx("yay", .7f);
                        if (Hud.GapFill) UiTween.Pop(Hud.GapFill.transform.parent, 0, .7f);   // the gap meter jumps
                        if (Fx) Fx.Land(Kid.position, Kid.position.y);
                        return true;
                    }
                case "close_chase": Hud.CueKey("chase_close", 2f); Sfx("warn", .8f); Haptics.Buzz(); return true;
                case "close_chase_escaped": Hud.SetCue(UiText.Format("chase_close_escaped", _lang, EndlessDirector.CloseScore), 1.6f); Sfx("yay", .8f); return true;
                case "alley_cut": _alleyX = Mom.position.x; Hud.CueKey("chase_alley", 1.4f); Sfx("swipe", .6f); return true;
                case "mom_ahead": Hud.CueKey("chase_ahead", 2f); Sfx("warn", 1f); Haptics.Buzz(); CamRig.Shake(.15f); return true;
                case "mom_ahead_dodged": Hud.SetCue(UiText.Format("chase_ahead_dodged", _lang, EndlessDirector.AheadScore), 1.4f); Sfx("near", .9f); return true;
                case "mom_ahead_grab":
                    Hud.CueKey("chase_ahead_grab", 1.6f); Sfx("hit", .9f); Haptics.Buzz(); CamRig.Shake(.5f); KidRig.Play("Stumble");
                    if (Fx) Fx.Hit(Kid.position, CurrentSpeed);
                    return true;
                case "mom_back": return true;
                case "pickup_coming": Hud.CueKey("chase_pickup_coming", 1.5f); Sfx("warn", .6f); Haptics.Buzz(); return true;
                case "pickup_window": Hud.CueKey(Girl ? "chase_pickup_window_girl" : "chase_pickup_window", EndlessDirector.PickupWindow); Sfx("swipe", .6f); return true;
                case "pickup_board": Hud.CueKey("chase_pickup_board", 2f); Sfx("yay", .9f); Haptics.Buzz(); if (Fx) Fx.Land(Kid.position, Kid.position.y); return true;
                case "pickup_drop": case "pickup_off": Hud.SetCue(UiText.Format("chase_pickup_drop", _lang, EndlessDirector.PickupScore), 1.6f); Sfx("yay", .7f); return true;
                case "pickup_missed": Hud.CueKey("chase_pickup_missed", 1.4f); return true;
                case "pickup_sweep": Sfx("crunch", .5f); return true;
                case "boss_join": Hud.CueKey("chase_boss_join", 2.6f); Sfx("warn", 1f); CamRig.Shake(.3f); Haptics.Buzz(); return true;
                case "boss_beaten":
                    Hud.SetCue(UiText.Format("chase_boss_beaten", _lang, EndlessDirector.BossCoins), 3f); Sfx("yay", 1f); if (Fx) Fx.Coin(Kid.position);
                    if (!_replaying) { PlayerPrefs.SetInt(WeeklyBoss.BeatenKey, WeeklyBoss.Week(System.DateTime.Now)); PlayerPrefs.Save(); }
                    return true;
                case "throw_warning":
                    if (Cast.Thrower(arg) != "umm") return false;
                    Sfx("warn", .8f); if (_chasers) _chasers.Throw("umm");   // her wooden spoon, from her own hand
                    return true;
            }
            return false;
        }

        /// One of the new lines over whoever says it (Mom, or Um Mohammad beside her); one bubble at a time.
        void ShowMomLine(int n)
        {
            if (n <= 0 || _replaying || Time.time < _lineUntil) return;
            _lineUntil = Time.time + 2.2f;
            bool umm = ChaseLines.Speaker(n) == "umm";
            var who = umm ? (_chasers ? _chasers.Umm : null) : Mom;
            Hud.Say(UiText.Get(umm ? "who_umm" : "who_mom", _lang), ChaseLines.Line(n, _lang, Girl), who);
        }

        // ---------- for the capture (CaptureDriver): moments a normal capture run may not reach ----------
        /// The skateboard's lead now, without the ad (the gap meter jumps).
        public bool SkateLeadForCapture() => _e != null && _running && _e.UseGarageRide(RideKind.Skate);
        /// Mom right behind him: the close chase starts on the next tick and the camera turns to show her.
        public void CloseChaseForCapture() { if (_e != null && _running) _e.Gap = 12f; }
        /// Mom ducks into the alley now and stands ahead of him about 1.4 s later (false when the street has no room here).
        public bool MomAheadForCapture() => _e != null && _running && _e.StartAlleyCutNow();
        /// Dad's pickup drives up now (false when no lane is free); the kid jumps into its lane to ride.
        public bool PickupForCapture() => _e != null && _running && _e.StartPickupNow();
        /// Um Mohammad joins the chase now (an endless run).
        public void BossForCapture() { if (_e != null && _running) _e.JoinBossNow(); }
        /// One of Mom's new lines in a bubble over her now (n from 1 to ChaseLines.Count; 0 picks one).
        public void MomLineForCapture(int n = 0) { _lineUntil = 0; ShowMomLine(n > 0 ? n : Random.Range(1, ChaseLines.Count + 1)); }
        /// Marks the free skateboard ride as used, so the ride button shows its ad badge from the next run.
        public void SkateAdBadgeForCapture() { PlayerPrefs.SetInt(SkateRule.FreeKey, 1); PlayerPrefs.Save(); }
    }
}
