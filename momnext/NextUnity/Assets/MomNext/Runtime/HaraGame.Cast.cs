using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The chase cast on screen (rules in Core/EndlessDirector.Cast.cs): the aunt and the uncle following Mom, the pet beside
    /// the kid, Mom's slipper (or spoon, pot, broom) in her right hand and flying from it, the street cat tripping her, Um
    /// Mohammad stopping her, Dad running with the kid, the sister on his heels, Teta's kiss, the hiding places, the football
    /// flying back, and everyone's lines in the speech bubble. HaraGame.cs only calls the hooks below.
    public sealed partial class HaraGame
    {
        Transform _castRoot;
        Chasers _chasers; PetCompanion _pet; MomWeapons _weapons;
        CastActor _dadActor, _sisterActor, _neighbourActor, _streetCat;
        float _catT = -1, _catSide = 1, _lineUntil, _flyT = -1;
        Transform _flyBall; string _flyTo = "";
        bool _momDownShown, _kissShown;

        /// The shop's upgrades and pet (PlayerPrefs written by the shop), for a normal endless run only: daily routes and
        /// challenge codes stay equal rules for everyone. The replay gets the same through the recording.
        void CastSetup()
        {
            if (_e == null) return;
            var u = new Upgrades();
            for (int i = 0; i < Upgrades.Ids.Length; i++) u[i] = PlayerPrefs.GetInt(Upgrades.KeyPrefix + Upgrades.Ids[i], 0);
            var pet = Cast.ParsePet(PlayerPrefs.GetString(Cast.PetKey, ""));
            if (pet != PetKind.None && PlayerPrefs.GetInt(Cast.PetOwnedKeyPrefix + Cast.PetId(pet), 0) != 1) pet = PetKind.None;   // only a pet that was bought
            if (_heroRun)
            {   // one-run rewards from a rewarded ad (RunBoost): every upgrade at the top, or a pet to try
                if (RunBoost.TakeSuperRun()) { u = RunBoost.Max(); Hud.CueKey("super_on", 2.2f); }
                var tp = RunBoost.TakeTrialPet(); if (tp != PetKind.None) pet = tp;
            }
            if (!u.Equals(default(Upgrades))) _e.ApplyUpgrades(u);
            if (pet != PetKind.None) _e.SetPet(pet);
            if (_e.Recording != null) { _e.Recording.Upg = u; _e.Recording.Pet = pet; }
        }

        /// A new endless run: the cast's holders, everyone off the street, a fresh slipper in Mom's hand.
        void CastBegin()
        {
            if (_castRoot == null)
            {
                _castRoot = new GameObject("ChaseCast").transform;
                _chasers = _castRoot.gameObject.AddComponent<Chasers>(); _chasers.Art = Art;
                _pet = _castRoot.gameObject.AddComponent<PetCompanion>(); _pet.Art = Art;
                _weapons = _castRoot.gameObject.AddComponent<MomWeapons>(); _weapons.Art = Art;
            }
            _chasers.Clear();
            _pet.Set(_e != null && _chase == null ? _e.Pet : PetKind.None);
            _weapons.Bind(Mom);   // Play as Mom too: she always has the turquoise slipper in her hand (Family.png)
            foreach (var a in new[] { _dadActor, _sisterActor, _neighbourActor, _streetCat }) if (a != null) a.Show(false);
            if (_flyBall) _flyBall.gameObject.SetActive(false);
            _catT = _flyT = -1; _lineUntil = 0; _momDownShown = _kissShown = false;
        }

        CastActor Actor(ref CastActor a, string id, Color fallback, float height = 1.7f)
        {
            if (a == null) a = CastActor.Make(id, _castRoot, Art, fallback, height);
            return a;
        }

        /// While the kid dances at the wedding, gets Teta's kiss or hides, the kid's pose is the cast's (called from Animate).
        bool CastKidPose(RunnerSim r, float v, float dt)
        {
            if (_e == null || _chase != null || _e.Finished) return false;
            string pose = _e.DanceLeft > 0 ? "Tease" : _e.KissLeft > 0 || _e.Hiding ? "Idle" : null;
            if (pose == null) return false;
            KidRig.Play(pose);
            KidRig.Tick(dt, _e.DanceLeft > 0 ? v : 0, r.Y, false);
            MomRig.Tick(dt, v, 0, false);
            return true;
        }

        void CastUpdate(float dt, float baseY)
        {
            var e = _e;
            if (e == null || _castRoot == null) return;
            _chasers.Tick(e, Mom, dt);
            _pet.Tick(e, _z, baseY, dt);
            _weapons.Tick();
            float kidX = Kid.position.x;

            // Mom on the ground (the cat, the football) or held at Um Mohammad's door
            bool momDown = e.MomDown > 0 || e.MomStop > 0;
            if (momDown != _momDownShown)
            {
                _momDownShown = momDown;
                MomRig.Play(e.MomDown > 0 ? "Fall" : momDown ? "Idle" : _momOnPhone || e.ExcuseLeft > 0 ? "Idle" : "Run");
            }
            _weapons.SetVisible(e.MomDown <= 0);

            // hiding: the kid is inside the tank or the box; Mom walks by
            if (e.Hiding && !e.Finished) Kid.localScale = Vector3.zero;

            // Dad runs beside the kid while he holds the hand
            if (e.DadHolding && !e.Finished)
            {
                var d = Actor(ref _dadActor, "dad", new Color(.3f, .45f, .7f), 1.85f);
                d.Show(true);
                d.T.position = new Vector3(Mathf.Clamp(kidX + .75f, -2.9f, 2.9f), Kid.position.y, _z + .1f);
                d.T.rotation = Quaternion.identity;
                d.Play(e.BetrayLeft > 0 && e.BetrayLeft < 1f ? "Role" : "Run"); d.Tick(dt, e.Speed);
            }
            else if (_dadActor != null) _dadActor.Show(false);

            // the tattletale sister on the kid's heels
            if (e.SisterLeft > 0 && !e.Finished)
            {
                var s = Actor(ref _sisterActor, "little_sister", new Color(.95f, .5f, .7f), 1.1f);
                s.Show(true);
                var p = s.T.position;
                s.T.position = new Vector3(Mathf.Lerp(p.z < _z - 30 ? kidX : p.x, kidX - .5f, Mathf.Clamp01(dt * 5)), Kid.position.y, _z - 1.7f);
                s.T.rotation = Quaternion.identity;
                s.Play("Run"); s.Tick(dt, e.Speed);
            }
            else if (_sisterActor != null) _sisterActor.Show(false);

            // Um Mohammad talking to Mom at her door
            if (e.MomStop > 0 && !e.Finished && e.KaakLeft <= 0)   // round v5: not for a ka'ek, she stops to eat it on her own
            {
                var n = Actor(ref _neighbourActor, "neighbor", new Color(.7f, .45f, .6f));
                n.Show(true);
                n.T.position = new Vector3(Mathf.Clamp(Mom.position.x + 1.1f, -3.2f, 3.2f), Mom.position.y, Mom.position.z + .7f);
                n.T.rotation = Quaternion.LookRotation(new Vector3(Mom.position.x - n.T.position.x, 0, Mom.position.z - n.T.position.z) + Vector3.forward * .01f);
                n.Play("Role"); n.Tick(dt, 0);
            }
            else if (_neighbourActor != null) _neighbourActor.Show(false);

            // the street cat dashes from the pavement between Mom's feet, then away
            if (_catT >= 0)
            {
                _catT += dt;
                var c = Actor(ref _streetCat, "street_cat", new Color(.55f, .5f, .45f), .4f);
                c.Show(true);
                float k = Mathf.Clamp01(_catT / EndlessDirector.CatTripAt);
                float x = _catT <= EndlessDirector.CatTripAt ? Mathf.Lerp(_catSide * 3.8f, Mom.position.x, k)
                                                              : Mathf.Lerp(Mom.position.x, -_catSide * 4.5f, (_catT - EndlessDirector.CatTripAt) / 1f);
                c.T.position = new Vector3(x, Mom.position.y, Mom.position.z + .9f);
                c.T.rotation = Quaternion.Euler(0, (_catT <= EndlessDirector.CatTripAt ? -_catSide : _catSide) * 90, 0);
                c.Play("Run"); c.Tick(dt, 6);
                if (_catT > EndlessDirector.CatTripAt + 1f || e.Finished) { _catT = -1; c.Show(false); }
            }

            // Teta's kiss: she holds the kid for a moment (the scene's grandma, when her power is not on)
            if (Grandma && e.Power != PowerKind.Grandma)
            {
                if (e.KissLeft > 0 && !e.Finished) { _kissShown = true; Grandma.position = new Vector3(kidX + .55f, Kid.position.y, _z + .35f); }
                else if (_kissShown) { _kissShown = false; Grandma.position = new Vector3(0, 0, 999); }
            }

            // the football flying back over the kid's head at whoever it hits
            if (_flyT >= 0 && _flyBall)
            {
                _flyT += dt / .7f;
                var to = _flyTo == "aunt" && _chasers.Aunt ? _chasers.Aunt.position : _flyTo == "uncle" && _chasers.Uncle ? _chasers.Uncle.position : Mom.position;
                var from = Kid.position + Vector3.up * .3f;
                float k = Mathf.Clamp01(_flyT);
                _flyBall.position = Vector3.Lerp(from, to + Vector3.up * 1.4f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2f;
                _flyBall.Rotate(600 * dt, 0, 0, Space.World);
                if (_flyT >= 1) { _flyT = -1; _flyBall.gameObject.SetActive(false); }
            }
        }

        /// Lane views of the cast (called from SyncHazards for every live hazard).
        void CastView(Hazard h, GameObject g, float speed)
        {
            if (_e == null) return;
            float dt = Time.deltaTime;
            switch (h.Type)
            {
                case HazType.Hide:
                    {
                        bool box = h.Tag == "box";
                        var tank = g.transform.Find("tank"); var bx = g.transform.Find("box");
                        if (tank && tank.gameObject.activeSelf == box) tank.gameObject.SetActive(!box);
                        if (bx && bx.gameObject.activeSelf != box) bx.gameObject.SetActive(box);
                        var inside = box ? bx : tank;
                        if (inside) inside.localScale = _e.Hiding && h.Resolved ? new Vector3(1, 1 + Mathf.Sin(Time.time * 11) * .03f, 1) : Vector3.one;   // a little wobble with the kid inside
                        break;
                    }
                case HazType.Dad:
                    {   // once he has the kid's hand he runs beside them (CastUpdate), so the one waiting in the lane goes
                        var d = g.transform.Find("dad");
                        bool gone = h.Resolved && h.Dist < .5f && _e.DadHolding;
                        if (d && d.gameObject.activeSelf == gone) d.gameObject.SetActive(!gone);
                        if (d && !gone) d.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 2 + h.Id) * 12, 0);
                        break;
                    }
                case HazType.Ball:
                    {
                        var b = g.transform.Find("ball");
                        if (!b) break;
                        bool gone = h.Resolved && h.Dist < .5f;
                        if (b.gameObject.activeSelf == gone) b.gameObject.SetActive(!gone);
                        if (!gone) b.Rotate(-520 * dt, 0, 0, Space.World);
                        break;
                    }
                case HazType.Food:
                    {
                        var s = g.transform.Find("spin");
                        if (!s) break;
                        bool eaten = h.Resolved && h.Dist < .5f;
                        if (s.gameObject.activeSelf == eaten) s.gameObject.SetActive(!eaten);
                        foreach (Transform c in s) { bool want = c.name == h.Tag; if (c.gameObject.activeSelf != want) c.gameObject.SetActive(want); }
                        s.Rotate(0, 160 * dt, 0, Space.World);
                        s.localPosition = new Vector3(0, .85f + Mathf.Sin(Time.time * 3 + h.Id) * .1f, 0);
                        break;
                    }
                case HazType.Dabke:
                    {
                        var d = g.transform.Find("dancers");
                        if (d) d.localPosition = new Vector3(Mathf.Sin(Time.time * 3 + h.Id) * .12f, Mathf.Abs(Mathf.Sin(Time.time * 6 + h.Id)) * .08f, 0);
                        break;
                    }
                case HazType.Throw: if (_chase == null) ThrowView(h, g, speed); break;
            }
        }

        /// A throw leaves the thrower's hand when its warning starts and lands on the marked spot: Mom's slipper (or her
        /// spoon, pot, broom), the aunt's or the uncle's, or Teta's sandal from her door. A cancelled throw never flies.
        void ThrowView(Hazard h, GameObject g, float speed)
        {
            string weapon = Cast.Projectile(h.Tag), arm = Cast.Weapon(h.Tag);   // the double and the boomerang fly as slippers
            bool slipper = weapon == "slipper";
            var sl = g.transform.Find("slipper");
            Transform holder = slipper ? g.transform.Find("weapon") : Art.WeaponHolder(g);
            Transform proj = slipper ? sl : null;
            if (holder)
            {
                if (holder.gameObject.activeSelf == slipper) holder.gameObject.SetActive(!slipper);
                foreach (Transform c in holder) { bool want = c.name == weapon; if (c.gameObject.activeSelf != want) c.gameObject.SetActive(want); if (want) proj = c; }
            }
            if (sl && sl.gameObject.activeSelf != slipper) sl.gameObject.SetActive(slipper);
            if (!proj) return;

            float lead = Mathf.Max(1f, (h.Warn + _e.Mods.WarnLead) * speed);
            bool flying = !h.Resolved && h.Dist < lead;
            bool show = !_e.ThrowStopped(h) && (flying || h.Resolved && h.Dist > -6f);   // after landing it lies on the spot a moment
            if (proj.gameObject.activeSelf != show) proj.gameObject.SetActive(show);
            if (!show) return;
            var spot = g.transform.position + Vector3.up * .15f;
            if (!flying) { proj.position = spot; return; }
            float k = Mathf.Clamp01(1 - h.Dist / lead);
            string who = Cast.Thrower(h.Tag);
            if (who != "aunt" && who != "uncle" && who != "sandal" && who != "umm" && _momPose && _momPose.Live)
            {   // Mom's own: it stays in her raised hand through the wind-up and leaves it as her arm whips forward
                float kRel = Mathf.Clamp(MomRunPose.ReleaseAt * speed / lead, 0, .6f);
                if (k < kRel) { proj.gameObject.SetActive(false); return; }
                k = (k - kRel) / (1 - kRel);
            }
            var from = ThrowFrom(h.Tag, spot);
            float arc = arm == "pillow" ? 1.2f : 2.2f;   // the cushion floats in low and lazy
            proj.position = Vector3.Lerp(from, spot, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
            if (arm == "boomerang") proj.position += Vector3.right * Mathf.Sin(k * Mathf.PI) * (spot.x <= 0 ? -1.6f : 1.6f);   // it swings out wide and comes back in
            if (!slipper) proj.Rotate(540 * Time.deltaTime, 0, 0, Space.World);   // the slipper already spins (SyncHazards)
        }

        Vector3 ThrowFrom(string tag, Vector3 spot)
        {
            switch (Cast.Thrower(tag))
            {
                case "aunt": { var p = _chasers ? _chasers.AuntHand : Vector3.zero; if (p != Vector3.zero) return p; break; }
                case "uncle": { var p = _chasers ? _chasers.UncleHand : Vector3.zero; if (p != Vector3.zero) return p; break; }
                case "umm": { var p = _chasers ? _chasers.UmmHand : Vector3.zero; if (p != Vector3.zero) return p; break; }   // round v4: the weekly boss
                case "sandal": return new Vector3(-EventCast.Pavement, spot.y + 1.5f, spot.z + 3f);   // Teta at her door (EventCast puts her on the left)
            }
            var hand = _weapons ? _weapons.Hand : Vector3.zero;
            return hand != Vector3.zero ? hand : Mom.position + Vector3.up * 1.4f;
        }

        /// The cast's fired events. True when handled here, so OnEndlessEvent stops; false lets it carry on as before.
        bool CastOnEvent(string e, string k, string arg)
        {
            if (_e == null || _chase != null) return false;
            int line = CastLines.Parse(e);
            if (line > 0)
            {   // one bubble at a time; quips never cover a line that is still on screen
                if (_replaying || Time.time < _lineUntil) return true;
                _lineUntil = Time.time + 2.2f;
                var whoKey = CastLines.WhoKey(line, Girl);
                SayAs(whoKey, UiText.Get(whoKey, _lang), CastLines.Line(line, _lang, Girl));
                return true;
            }
            switch (k)
            {
                case "event":
                    switch (arg)
                    {
                        case "cat": _catT = 0; _catSide = Random.value < .5f ? -1 : 1; break;
                        case "hide": Sfx("warn", .5f); break;
                        case "sister": Sfx("near", .6f); break;
                        case "chips": Sfx("yay", .5f); break;
                        case "football": Sfx("kick", .7f); break;
                        case "neighbour": Sfx("ring", .6f); break;
                        case "teta": Sfx("warn", .6f); break;
                    }
                    return false;   // the toast, the event sound and the people on the pavement as before
                case "throw_warning":
                    {
                        string who = Cast.Thrower(arg), weapon = Cast.Projectile(arg);
                        if (who == "aunt" || who == "uncle") { Sfx("warn", .8f); _chasers.Throw(who); return true; }
                        if (who == "sandal") { Sfx("warn", .8f); Hud.CueKey("cast_weapon_sandal", 1.2f); return true; }
                        if (_e.MomDown > 0 || _e.MomStop > 0 || _e.TetaStop > 0) return true;   // on the ground or talking: nothing leaves her hand
                        string arm = Cast.Weapon(arg);
                        if (arm != "slipper" && !Cast.IsNewWeapon(arg)) Hud.CueKey("cast_weapon_" + arm, 1.2f);   // a new one has its own banner
                        MomArmThrow();
                        if (_weapons) _weapons.Throw(weapon);
                        return false;   // the warning sound and her throw swing as before
                    }
                case "throw_cancel": Sfx("near", .5f); return true;
                case "aunt_join": case "uncle_join": Sfx("warn", .7f); return true;
                case "mom_trip": Sfx("thump", .9f); CamRig.Shake(.2f); Hud.CueKey("cast_mom_trip", 1.8f); return true;
                case "hide": Sfx("hide", .8f); Hud.CueKey(UiText.ForCast(e), 1.8f); if (_pet) _pet.Hide(); return true;
                case "hide_end": Hud.CueKey("cast_hidden", 1.6f); return true;
                case "dabke": Sfx("yay", .7f); Hud.CueKey("cast_dance", 1.8f); return true;
                case "wedding_ok": Sfx("yay", .5f); Hud.CueKey("cast_wedding_ok", 1.4f); return true;
                case "kiss": Sfx("smack", .9f); Hud.CueKey("cast_kiss", 1.8f); KidRig.Play("Idle"); return true;
                case "ball_hit":
                    {
                        Sfx("kick", .9f); Hud.CueKey(UiText.ForCast(e), 1.8f);
                        if (_flyBall == null)
                        {
                            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(b.GetComponent<Collider>());
                            b.name = "FlyBall"; b.transform.SetParent(_castRoot, false); b.transform.localScale = Vector3.one * .44f;
                            if (Art && Art.Limestone) b.GetComponent<Renderer>().sharedMaterial = Art.Limestone;
                            _flyBall = b.transform;
                        }
                        _flyBall.gameObject.SetActive(true); _flyT = 0; _flyTo = arg;
                        return true;
                    }
                case "food": Sfx("crunch", .6f); if (Fx) Fx.Coin(Kid.position); return true;
                case "pet_grab":
                    if (_pet) _pet.Grab();
                    Sfx("pick", .4f);
                    if (arg != "coin" && _e.Pet != PetKind.None)
                        Hud.SetCue(UiText.Format("cast_pet_" + Cast.PetId(_e.Pet), _lang, UiText.Get("food_" + arg, _lang)), 1.4f);
                    return true;
                case "sister_bribe": Sfx("yay", .6f); Hud.SetCue(UiText.Format("cast_bribe", _lang, UiText.Get("food_" + arg, _lang)), 1.8f); return true;
                case "sister_tired": Hud.CueKey("cast_sister_tired", 1.6f); return true;
                case "noisy": Sfx("crunch", .9f); Hud.CueKey("cast_noisy", 1.8f); return true;
                case "dad_grab": Sfx("dad", .8f); Hud.CueKey("cast_dad_grab", 1.8f); return true;
                case "dad_ring": Sfx("ring", .8f); return true;
                case "dad_betrayal": Sfx("slap", .8f); CamRig.Shake(.3f); Hud.CueKey("cast_betray", 2f); return true;
                case "dad_leave": Hud.CueKey("cast_dad_leave", 1.6f); return true;
                case "dad_knock": Sfx("smack", .7f); Hud.CueKey("cast_dad_knock", 1.4f); return true;
                case "pillow_block": Sfx("thump", .7f); Hud.CueKey("cast_pillow", 1.4f); return true;
                case "pillow_back": Hud.CueKey("cast_pillow_back", 1.4f); return true;
                case "neighbour_stop": Hud.CueKey("cast_neighbour", 1.8f); return true;
                case "ride_hp": Sfx("hit", .5f); Hud.CueKey("cast_ride_hp", 1.4f); return true;
                case "mom_up": case "aunt_up": case "uncle_up": case "dance_end": case "kiss_end": case "noisy_end": case "neighbour_end":
                case "dad_missed": case "ball_missed": case "ball_coming": case "dad_wait": case "hide_spot": case "wedding_free":
                    return true;
            }
            return false;
        }

        /// A line said by someone in the scene: out of a speech bubble over their head when they're on screen, else the plain
        /// caption with their name (SpeechBubble, Ahmad 18 Dec).
        void SayAs(string whoKey, string name, string text)
        {
            var at = SpeakerOf(whoKey);
            Hud.Say(name, text, at);
            if (_sayLogs < 12) { _sayLogs++; Debug.Log("[MomNext] say " + whoKey + " over " + (at ? at.name : "none") + ": " + text); }
        }
        int _sayLogs;

        Transform SpeakerOf(string whoKey)
        {
            switch (whoKey)
            {
                case "who_mom": return Mom;
                case "who_boy": case "who_girl": return Kid;
                case "who_grandma": case "who_teta": return Grandma && Grandma.gameObject.activeInHierarchy ? Grandma : null;
                case "who_aunt": return _chasers ? _chasers.Aunt : null;
                case "who_uncle": return _chasers ? _chasers.Uncle : null;
                case "who_dad": return _dadActor != null && _dadActor.T ? _dadActor.T : null;
                case "who_sister": case "who_sis": return _sisterActor != null && _sisterActor.T ? _sisterActor.T : null;
            }
            return null;
        }
    }
}
