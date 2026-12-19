using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Worker rush5 on the run's picture (rules: Core/PowersRush.cs, Core/EndlessDirector.Powers2.cs):
    ///  - the spring sandals: a green coil under each foot that squashes on every landing, and the kid's springy squash;
    ///  - the Eid balloons: a big bright bunch with a gold crescent over the kid while he flies, and its small bunch on the box;
    ///  - a ring on the left of the screen while any picked-up power runs (its icon, time left as a ring and in seconds);
    ///  - «باقيلك X م لتسبق فلان» under the meters, and «سبقت فلان!» when he passes them;
    ///  - the festive street and the lantern cart (Runtime/FestiveStreet.cs), and the start count's voice (VoiceLines.cs).
    /// HaraGame.Feel.cs calls Powers2Begin from MarkersBegin (every run start) and Powers2Tick from MarkersTick (every frame).
    public sealed partial class HaraGame
    {
        GameObject _coils, _eidBunch; Transform _coilRoot; float _squashT = 9f, _stretchT = 9f;
        RectTransform _pwRoot; Image _pwRing, _pwIcon; Text _pwSecs; PowerKind _pwShown = PowerKind.None; float _pwTotal = 1f, _pwLastLeft; int _pwSecsShown = -1;
        Text _passLine, _passPop; CanvasGroup _passGroup; Rival[] _passRivals; int _passIdx = -1, _passShownM = -1; string _passKey;
        FestiveStreet _festive; bool _cartDressed; float _festiveCueAt = -1;

        /// A run starts (also a replay of the last seconds, and Play as Mom): everything of rush5's is put back.
        void Powers2Begin()
        {
            _squashT = _stretchT = 9f; _pwShown = PowerKind.None; _pwTotal = 1f; _pwSecsShown = -1; _cartDressed = false; _passShownM = -1;
            if (_coils) _coils.SetActive(false);
            if (_eidBunch) _eidBunch.SetActive(false);
            if (_pwRoot) _pwRoot.gameObject.SetActive(false);
            if (_passLine) _passLine.gameObject.SetActive(false);
            // the weekly board: the next one ahead of this run, for the line under the meters and the road's blue line
            _passRivals = null; _passIdx = -1;
            if (_e != null && _chase == null && !InStage && _heroRun)
            {
                var lad = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, "")); lad.Roll(WeeklyLadder.ThisWeek());
                _passRivals = lad.Rivals;
                _passIdx = PassLine.Next(_passRivals, lad.Beaten, _e.DistanceMetres);
                _passKey = _passIdx >= 0 ? _passRivals[_passIdx].NameKey : null;
            }
            // the festive street: Ramadan and the Eids (the season the run was given), or the CI showcase
            var season = _e != null && _chase == null ? _e.ActiveSeason : Season.None;
            if (_festive == null) _festive = FestiveStreet.Make();
            var plan = _e != null ? _e.Plan : null;
            _festive.Begin(_zBase, _e != null ? _e.Distance : 0, season, plan == null ? null : (System.Func<double, float>)(m => plan.VisualHeightAt(m)));
            _festiveCueAt = _festive.On && _chase == null ? Time.time + 3f : -1;   // after the season's own title
            // the start count's voice, when a recording of it is in the build
            if (_e != null && _chase == null && _e.Ticks == 0 && !_e.AfterStory) VoiceLines.Play("countdown");
        }

        /// Every frame of an endless run (not Play as Mom).
        void Powers2Tick()
        {
            var e = _e;
            if (e == null) return;
            float dt = Time.deltaTime;
            foreach (var ev in e.Events)
                switch (ev)
                {
                    case "sandal_land":
                        _squashT = 0;
                        if (Fx && Kid) Fx.Land(Kid.position, Kid.position.y);
                        Sfx("pick", .3f);
                        break;
                    case "sandal_jump": _stretchT = 0; break;
                    case "sky_start": Sfx("yay", .7f); if (Fx && Kid) Fx.Confetti(Kid.position + Vector3.up * 2.5f, 60); break;
                    case "sky_hold": Hud.CueKey("sky_hold", 1.4f); break;
                    case "sky_land": Hud.CueKey("sky_land", 1.3f); Sfx("pick", .7f); if (Fx && Kid) Fx.Land(Kid.position, Kid.position.y); break;
                }
            SandalsView(e, dt);
            EidView(e);
            PowerRingTick(e);
            PassTick(e);
            FestiveTick(e);
        }

        // ---------- the spring sandals ----------
        void SandalsView(EndlessDirector e, float dt)
        {
            bool on = e.Power == PowerKind.Spring && !e.Finished && Kid;
            if (on && _coils == null) BuildCoils();
            if (_coils && _coils.activeSelf != on) _coils.SetActive(on);
            _squashT += dt; _stretchT += dt;
            float sq = SandalRules.Squash(_squashT), st = SandalRules.Squash(_stretchT * .8f);
            if (_coilRoot) _coilRoot.localScale = new Vector3(1, Mathf.Clamp(1f - .65f * sq + .6f * st, .3f, 1.8f), 1);
            if (!on || (CamRig && CamRig.ReducedMotion) || (sq <= 0 && st <= 0) || e.Finished) return;
            // a springy squash on landing and a stretch at take-off, on top of whatever scale the kid has this frame
            Kid.localScale = Vector3.Scale(Kid.localScale, new Vector3(1 + .2f * sq - .07f * st, 1 - .26f * sq + .12f * st, 1 + .2f * sq - .07f * st));
        }

        void BuildCoils()
        {
            _coils = new GameObject("SandalCoils");
            _coils.transform.SetParent(Kid, false);
            _coilRoot = new GameObject("coils").transform; _coilRoot.SetParent(_coils.transform, false);
            var green = RushArt.Mat(new Color(.35f, 1f, .45f), true); var sole = RushArt.Mat(new Color(1f, .55f, .2f), false);
            foreach (var x in new[] { -.12f, .12f })
            {
                for (int i = 0; i < 4; i++)
                    RushArt.Prim(PrimitiveType.Cylinder, _coilRoot, new Vector3(x + (i % 2 == 0 ? -.012f : .012f), .015f + i * .03f, .03f), new Vector3(.11f, .008f, .11f), green);
                RushArt.Prim(PrimitiveType.Cube, _coilRoot, new Vector3(x, .135f, .03f), new Vector3(.14f, .03f, .3f), sole);
                RushArt.Prim(PrimitiveType.Cube, _coilRoot, new Vector3(x, .17f, .1f), new Vector3(.15f, .025f, .05f), sole);   // the sandal's strap
            }
        }

        // ---------- the Eid balloons ----------
        static readonly Color[] EidColours = { new Color(1f, .35f, .55f), new Color(1f, .8f, .2f), new Color(.3f, .9f, .5f), new Color(.3f, .75f, 1f), new Color(.7f, .45f, 1f), new Color(1f, .45f, .3f), new Color(.95f, .95f, 1f) };

        void EidView(EndlessDirector e)
        {
            bool sky = e.SkyPhase != 0 && !e.Finished && Kid;
            if (sky && _eidBunch == null) BuildEidBunch();
            if (_eidBunch)
            {
                if (_eidBunch.activeSelf != sky) _eidBunch.SetActive(sky);
                if (sky) _eidBunch.transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.4f) * 5f, Time.time * 25f, Mathf.Sin(Time.time * 1.9f) * 6f);
            }
            // the power box of the Eid balloons carries a little bunch of its own
            foreach (var h in e.Hazards)
            {
                if (h.Type != HazType.Power || !_views.TryGetValue(h.Id, out var g) || g == null) continue;
                var spin = g.transform.Find("spin"); if (spin == null) continue;
                bool want = h.Tag == "EidBalloon";
                var icon = spin.Find("icon_eid");
                if (icon == null)
                {
                    if (!want) continue;
                    icon = new GameObject("icon_eid").transform; icon.SetParent(spin, false); icon.localPosition = new Vector3(0, .55f, 0);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * Mathf.PI * 2 / 3;
                        RushArt.Prim(PrimitiveType.Sphere, icon, new Vector3(Mathf.Cos(a) * .12f, .22f + (i == 0 ? .08f : 0), Mathf.Sin(a) * .12f), new Vector3(.2f, .24f, .2f), RushArt.Mat(EidColours[i], true));
                    }
                    RushArt.Prim(PrimitiveType.Cylinder, icon, new Vector3(0, .05f, 0), new Vector3(.01f, .1f, .01f), RushArt.Mat(Color.white, false));
                }
                if (icon.gameObject.activeSelf != want) icon.gameObject.SetActive(want);
            }
        }

        void BuildEidBunch()
        {
            _eidBunch = new GameObject("EidBalloons");
            _eidBunch.transform.SetParent(Kid, false);
            var knot = new Vector3(0, RunRules.LineReach, 0);   // his hands are up, as on the street's balloons
            var str = RushArt.Mat(new Color(.9f, .9f, .9f), false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2 / 7;
                var pos = new Vector3(Mathf.Cos(a) * .5f, 2.85f + (i % 3) * .28f, Mathf.Sin(a) * .5f);
                RushArt.Prim(PrimitiveType.Sphere, _eidBunch.transform, pos, new Vector3(.55f, .66f, .55f), RushArt.Mat(EidColours[i], false));
                var s = RushArt.Prim(PrimitiveType.Cylinder, _eidBunch.transform, (pos + knot) / 2, new Vector3(.012f, (pos - knot).magnitude / 2, .012f), str);
                s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pos - knot);
            }
            // a gold crescent and star on top
            var gold = RushArt.Mat(new Color(1f, .82f, .3f), true);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-140f, 140f, i / 8f) * Mathf.Deg2Rad;
                RushArt.Prim(PrimitiveType.Sphere, _eidBunch.transform, new Vector3(-Mathf.Cos(a) * .28f, 3.9f + Mathf.Sin(a) * .28f, 0), Vector3.one * Mathf.Lerp(.06f, .12f, 1 - Mathf.Abs(i - 4) / 4f), gold);
            }
            for (int i = 0; i < 2; i++)
            {
                var st = RushArt.Prim(PrimitiveType.Cube, _eidBunch.transform, new Vector3(.14f, 3.9f, 0), new Vector3(.14f, .14f, .03f), gold);
                st.transform.localRotation = Quaternion.Euler(0, 0, 45 * i);
            }
        }

        // ---------- the power ring ----------
        static string PowerIcon(PowerKind p)
        {
            switch (p)
            {
                case PowerKind.Grandma: return "heart";
                case PowerKind.Phone: return "chat";
                case PowerKind.Shawarma: return "magnet";
                case PowerKind.Carpet: return "star";
                case PowerKind.Backpack: return "shield";
                case PowerKind.Soap: return "sparkle";
                case PowerKind.Cat: return "cat";
                case PowerKind.Spring: return "shoe";
                case PowerKind.EidBalloon: return "gift";
            }
            return "star";
        }

        void PowerRingTick(EndlessDirector e)
        {
            bool show = e.Power != PowerKind.None && !e.Finished && _running && !_replaying && Hud.Score && Hud.Score.gameObject.activeSelf;
            if (!show) { if (_pwRoot && _pwRoot.gameObject.activeSelf) _pwRoot.gameObject.SetActive(false); _pwShown = PowerKind.None; return; }
            if (_pwRoot == null) BuildPowerRing();
            if (!_pwRoot.gameObject.activeSelf) _pwRoot.gameObject.SetActive(true);
            if (e.Power != _pwShown || e.PowerLeft > _pwLastLeft + .05f)
            {   // a new power, or the same one again: the ring starts full
                bool changed = e.Power != _pwShown;
                _pwShown = e.Power; _pwTotal = Mathf.Max(.01f, e.PowerLeft);
                var sp = UiKit.IconSprite(PowerIcon(e.Power)); if (sp != null) _pwIcon.sprite = sp;
                var c = PowerColor(e.Power.ToString()); _pwRing.color = new Color(c.r, c.g, c.b, .95f);
                if (changed) UiTween.Pop(_pwRoot, 0, .5f);
            }
            _pwLastLeft = e.PowerLeft;
            float k = e.Power == PowerKind.EidBalloon && e.SkyPhase != 0 ? e.SkyFraction : Mathf.Clamp01(e.PowerLeft / _pwTotal);
            _pwRing.fillAmount = k;
            int secs = Mathf.CeilToInt(e.PowerLeft);
            if (secs != _pwSecsShown) { _pwSecsShown = secs; _pwSecs.text = secs.ToString(); }
        }

        void BuildPowerRing()
        {
            var safe = (RectTransform)Hud.StartPanel.transform.parent;
            _pwRoot = UiKit.Rect("PowerRing", safe, new Vector2(.02f, .64f), new Vector2(.16f, .71f));
            var face = UiKit.Img(_pwRoot, "Face", new Vector2(.06f, .06f), new Vector2(.94f, .94f), HeroRunHud.Face);
            var fs = UiKit.Spr("ui_circle_btn"); if (fs != null) { face.sprite = fs; face.type = Image.Type.Simple; }
            face.preserveAspect = true;
            _pwRing = UiKit.Rect("Ring", _pwRoot, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            _pwRing.sprite = UiKit.Spr("ui_circle"); _pwRing.type = Image.Type.Filled; _pwRing.fillMethod = Image.FillMethod.Radial360; _pwRing.fillOrigin = 2;
            _pwRing.raycastTarget = false; _pwRing.preserveAspect = true; _pwRing.fillAmount = 1;
            _pwRing.transform.SetAsFirstSibling();
            _pwIcon = UiKit.Icon(_pwRoot, "Icon", "star", new Vector2(.22f, .26f), new Vector2(.78f, .86f));
            _pwIcon.preserveAspect = true; _pwIcon.raycastTarget = false;
            _pwSecs = UiKit.Txt(_pwRoot, "Secs", new Vector2(.55f, -.12f), new Vector2(1.2f, .36f), 30, TextAnchor.MiddleCenter, Color.white);
            _pwSecs.font = UiKit.Heavy; _pwSecs.raycastTarget = false; UiKit.Outlined(_pwSecs, 3f);
        }

        // ---------- «باقيلك X م لتسبق فلان» ----------
        void PassTick(EndlessDirector e)
        {
            int m = e.DistanceMetres;
            if (_passRivals != null && _passIdx >= 0 && !_replaying && !e.Finished && m >= _passRivals[_passIdx].Metres)
            {   // passed: «سبقت فلان!», then the next one on the board
                string passed = UiText.Format("pass_done", _lang, UiText.Get(_passRivals[_passIdx].NameKey, _lang));
                _passIdx = PassLine.Next(_passRivals, _passIdx + 1, m);
                _passKey = _passIdx >= 0 ? _passRivals[_passIdx].NameKey : null;
                PassPop(_passIdx < 0 ? passed + "\n" + UiText.Get("pass_all", _lang) : passed);
                Sfx("yay", .9f); Haptics.Buzz();
                if (Fx && Kid) { Fx.Coin(Kid.position); Fx.Coin(Kid.position + Vector3.up * .5f); }
                _rivalNear = false; _passShownM = -1;
            }
            bool show = _passRivals != null && _passIdx >= 0 && _running && !e.Finished && !_replaying && e.Ride == RideKind.None
                && Hud.Score && Hud.Score.gameObject.activeSelf;
            if (show && _passLine == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _passLine = UiKit.Txt(safe, "PassLine", new Vector2(.16f, .79f), new Vector2(.84f, .816f), 30, TextAnchor.MiddleCenter, new Color(.72f, .9f, 1f));
                _passLine.font = UiKit.Heavy; _passLine.raycastTarget = false; UiKit.Outlined(_passLine, 3f);
            }
            if (_passLine == null) return;
            if (_passLine.gameObject.activeSelf != show) _passLine.gameObject.SetActive(show);
            if (!show) return;
            int left = PassLine.Left(_passRivals, _passIdx, m);
            if (left == _passShownM) return;
            _passShownM = left;
            ArabicLabel.Set(_passLine, UiText.Format("pass_left", _lang, left, UiText.Get(_passKey, _lang)));
        }

        void PassPop(string text)
        {
            if (_passPop == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _passPop = UiKit.Title(safe, "PassPop", new Vector2(.06f, .6f), new Vector2(.94f, .7f), 66, UiKit.Sky);
                _passPop.raycastTarget = false;
                _passGroup = _passPop.gameObject.AddComponent<CanvasGroup>(); _passGroup.blocksRaycasts = false; _passGroup.interactable = false;
            }
            _passPop.transform.SetAsLastSibling();
            ArabicLabel.Set(_passPop, text);
            _passPop.gameObject.SetActive(true); _passGroup.alpha = 1;
            UiTween.Pop(_passPop.transform, 0, .35f);
            UiTween.Fade(_passGroup, 1, 0, .5f, 1.3f, () => { if (_passPop) _passPop.gameObject.SetActive(false); });
        }

        /// The metres where the road's blue line stands for the next one on the board (-1: none).
        int PassTargetMetres => _passRivals != null && _passIdx >= 0 ? _passRivals[_passIdx].Metres : -1;
        string PassTargetName => _passKey != null ? UiText.Get(_passKey, _lang) : "";

        // ---------- the festive street ----------
        void FestiveTick(EndlessDirector e)
        {
            if (_festive == null || !_festive.On) return;
            _festive.Tick(e.Distance, Time.time);
            if (_festiveCueAt > 0 && Time.time >= _festiveCueAt && !e.Finished)
            {
                _festiveCueAt = -1;
                Hud.SetCue(UiText.Get(_festive.Season == Season.Eid ? "festive_eid" : "festive_ramadan", _lang), 2.2f);
            }
            bool cart = e.Ride == RideKind.Cart && _rideView != null;
            if (cart && !_cartDressed) { _cartDressed = true; FestiveStreet.DressCart(_rideView); Hud.CueKey("lantern_cart", 1.8f); }
            if (!cart) _cartDressed = false;
        }

        // ---------- the CI showcase (CaptureDriver) ----------
        /// The spring sandals on, and a jump taken now.
        public bool SandalsForCapture() { if (_e == null || _chase != null) return false; _e.GivePower(PowerKind.Spring); _e.Input(Act.Jump); return true; }
        public bool SandalJumpForCapture() { if (_e == null || _e.Power != PowerKind.Spring) return false; _e.Input(Act.Jump); return true; }
        /// The Eid balloons, as if their box had been picked up.
        public bool BalloonForCapture() { if (_e == null || _chase != null) return false; _e.GivePower(PowerKind.EidBalloon); return true; }
        /// A neighbour of the board just ahead, so the line under the meters shows.
        public bool PassLineForCapture()
        {
            if (_e == null || _chase != null) return false;
            _passRivals = WeeklyLadder.For(WeeklyLadder.ThisWeek());
            int m = _e.DistanceMetres;
            for (int i = 0; i < _passRivals.Length; i++) _passRivals[i].Metres = m + 140 + 60 * i;
            _passIdx = 0; _passKey = _passRivals[0].NameKey; _passShownM = -1;
            return true;
        }
        /// The street dressed for Ramadan from here on, and the lantern cart under the kid.
        public bool FestiveForCapture(bool cart)
        {
            if (_e == null || _chase != null) return false;
            FestiveStreet.Force = true;
            if (_festive == null) _festive = FestiveStreet.Make();
            var plan = _e.Plan;
            _festive.Begin(_zBase, _e.Distance - 10, Season.Ramadan, m => plan.VisualHeightAt(m));
            if (cart) _e.StartRide(RideKind.Cart);
            return true;
        }
    }
}
