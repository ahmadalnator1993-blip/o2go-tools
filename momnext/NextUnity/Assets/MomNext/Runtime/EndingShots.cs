using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// The ten capture endings of the web game (index.html "ENDS", ~3714-3889), as code-driven cinematics: each has its
    /// own slipper flight, impact, camera path and rest pose. Numbers are the web game's, written in its frame (x right,
    /// y up, z towards Mom, the kid at the origin) and turned into Unity's frame (z ahead) by V(), Apply() and Face().
    ///  0 back of the head   1 face-plant      2 boomerang     3 matrix dodge      4 ear grab
    ///  5 in the bum         6 trip and slide  7 seeing stars  8 sky-high squash   9 through Mom's eyes
    /// Plain C#: HaraGame steps it from a coroutine with unscaled time and shows the overlay (HaraGame.Endings.cs).
    public sealed class EndingShots
    {
        public enum Rest { Stand, Down, Own }

        struct Def
        {
            public float Cap, ToY, ToZ, Hold, End; public Rest Rest; public string Snd; public bool NoTarget;
            public Def(float cap, float toY, float toZ, Rest rest, float hold = .9f, float end = 0, string snd = null, bool noTarget = false)
            { Cap = cap; ToY = toY; ToZ = toZ; Rest = rest; Hold = hold; End = end > 0 ? end : hold + 1.1f; Snd = snd; NoTarget = noTarget; }
        }

        // Cap: seconds of flight in slow motion; To: where it lands on the kid (height, z towards Mom); End: seconds after
        // the hit until the result screen. A little shorter than the web game's so each ending is about 3 to 4 seconds.
        static readonly Def[] Defs =
        {
            new Def(1.5f, 1.5f, 0, Rest.Stand),
            new Def(1.4f, 1.1f, .18f, Rest.Down),
            new Def(2.0f, 1.45f, -.25f, Rest.Down),
            new Def(2.2f, 1.5f, 0, Rest.Down, noTarget: true),
            new Def(1.4f, 1.5f, 0, Rest.Own, end: 2.3f, snd: "slap"),
            new Def(1.3f, .82f, .2f, Rest.Stand, hold: 1.2f, snd: "thump"),
            new Def(1.2f, .2f, .25f, Rest.Down, snd: "hit"),
            new Def(1.5f, 1.5f, 0, Rest.Own, end: 2.4f),
            new Def(2.0f, 1.5f, 0, Rest.Stand, hold: 1.1f, snd: "thump"),
            new Def(1.25f, 1.5f, .1f, Rest.Down),
        };
        public const int Count = 10;

        // ---- the cast and the world, set by HaraGame before Begin ----
        public Transform Kid, Mom, Cam, Slipper;
        public CharacterRig KidRig, MomRig;
        public Camera Camera;
        public float Ground;
        public bool AuntJoined, UncleJoined;
        public Material StarMat;
        public System.Action<string, float> Sound;
        public System.Action<int> Buzz;   // vibration, milliseconds

        // ---- read by HaraGame ----
        public int Index { get; private set; }
        public float Time { get; private set; }
        public float Cap => _d.Cap;
        public float Length => _d.Cap + _d.End;
        public bool Hit { get; private set; }
        public bool JustHit { get; private set; }
        public bool Done => Time >= Length;
        public bool Quiet;    // skipped: no more sounds

        Def _d;
        Vector3 _o, _from, _to, _slipVel, _kidOff, _kidRot, _kidScale = Vector3.one, _scale0 = Vector3.one;
        Quaternion _momRot0;
        Transform _head, _aunt, _uncle; CharacterRig _auntRig, _uncleRig;
        float _s = .9f, _shake, _fov0 = 60, _slowT;
        Vector3[] _bez;
        readonly List<Transform> _stars = new List<Transform>();
        readonly HashSet<string> _once = new HashSet<string>();
        readonly List<Renderer> _momHidden = new List<Renderer>();

        static float Smo(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }

        /// The web game's frame: dx right of the kid, y up from the ground, dz towards Mom (behind the kid).
        Vector3 V(float dx, float y, float dz) => _o + new Vector3(dx, y, -dz);

        public void Begin(int index)
        {
            Index = Mathf.Clamp(index, 0, Count - 1); _d = Defs[Index];
            Time = 0; Hit = JustHit = Quiet = false; _once.Clear(); _shake = 0; _slowT = 0;
            var kp = Kid.position;
            _o = new Vector3(kp.x, Ground, kp.z);
            _scale0 = Kid.localScale.y > .8f ? Kid.localScale : Vector3.one;   // a slide squash (placeholder kid) is undone
            _kidOff = Vector3.zero; _kidRot = Vector3.zero; _kidScale = Vector3.one;
            Kid.rotation = Quaternion.identity; Apply();
            Mom.position = new Vector3(Mom.position.x, Ground, Mom.position.z);
            Mom.rotation = Quaternion.identity; _momRot0 = Mom.rotation;
            _head = FindHead(Kid);
            if (_head != null) _s = Mathf.Clamp((_head.position.y - Ground) / 1.5f, .6f, 1.2f);
            if (Camera) { _fov0 = Camera.fieldOfView; Camera.fieldOfView = 55; }

            _from = Mom.position + new Vector3(.35f, 0, 0); _from.y = Ground + 2.3f;
            _to = V(0, _d.ToY * _s, _d.ToZ);
            if (Slipper)
            {
                Slipper.gameObject.SetActive(Index != 4);
                Slipper.localScale = Vector3.one * (Index == 8 ? 1.6f : 1f);
                Slipper.position = _from;
            }
            if (Index == 2) _bez = new[] { _from, V(2.6f, 2.7f, -1.4f), V(-1.3f, 2.2f, -4.3f), _to };
            if (Index == 7) MakeStars();
            if (Index == 9)
            {   // through Mom's eyes: she is the camera, so she is hidden until the hit
                _from = Mom.position + new Vector3(.25f, 1.7f * _s, .4f);
                _momHidden.Clear();
                foreach (var r in Mom.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; _momHidden.Add(r); }
            }
            Sound?.Invoke("warn", .5f);
        }

        /// Jump to the end (a tap once an ending has been seen): the rest pose, no impact, no sounds.
        public void SkipToEnd()
        {
            Quiet = true;
            if (!Hit) { Hit = true; if (Slipper) Slipper.gameObject.SetActive(false); ShowMom(); }
            Time = Mathf.Max(Time, Length);
        }

        public void Step(float dt)
        {
            JustHit = false;
            Time += dt;
            float o = Time;
            if (o < _d.Cap)
            {
                float k = o / _d.Cap;
                Fly(k, Smo(k), dt);
            }
            else
            {
                if (!Hit) DoHit();
                float h = o - _d.Cap;
                if (Slipper && Slipper.gameObject.activeSelf)
                {
                    _slipVel.y -= 12 * dt; Slipper.position += _slipVel * dt; Slipper.Rotate(dt * 12 * Mathf.Rad2Deg, 0, 0, Space.Self);
                    if (Slipper.position.y < Ground + .05f) { var p = Slipper.position; p.y = Ground + .05f; Slipper.position = p; _slipVel = Vector3.zero; }
                }
                _shake = Mathf.Max(0, _shake - dt);
                if (_d.Rest == Rest.Own || h < _d.Hold) HitPose(h, dt);
                else if (_d.Rest == Rest.Down) { HitPose(h, dt); RestDown(h, dt); }
                else RestStand(h, dt);
                Extras(h, dt);
            }
            Apply();
        }

        void DoHit()
        {
            Hit = true; JustHit = true;
            if (!Quiet) { Sound?.Invoke("smack", 1f); if (_d.Snd != null) Sound?.Invoke(_d.Snd, .9f); Buzz?.Invoke(140); }
            _shake = .6f;
            _slipVel = new Vector3(Random.Range(-1.5f, 1.5f), 4, -3);
            ShowMom();
            if (Camera) Camera.fieldOfView = 58;
            if (AuntJoined && _aunt == null) _aunt = Extra("aunt", V(-1.4f, 0, 5f), out _auntRig);
            if (UncleJoined && _uncle == null) _uncle = Extra("uncle", V(2.2f, 0, 5.6f), out _uncleRig);
        }

        void ShowMom() { foreach (var r in _momHidden) if (r) r.enabled = true; _momHidden.Clear(); }

        /// Where the kid's head is now (for the stars, the impact word and the matrix dodge).
        public Vector3 HeadPos()
        {
            if (_head != null && _head.gameObject.activeInHierarchy) return _head.position;
            return Kid.position + Kid.rotation * (Vector3.up * (1.35f * _s * Kid.localScale.y));
        }

        // ------------------------------------------------------------------ the flight
        void Fly(float k, float e, float dt)
        {
            switch (Index)
            {
                case 0:
                    FlyArc(e, .9f); SlowRun(dt);
                    CamAt(Slipper.position + new Vector3(.12f, .2f, -.9f), _to + new Vector3(0, .05f, .4f));
                    break;
                case 1:
                    FlyArc(e, .7f); SlowRun(dt);
                    CamAt(V(4.6f, 1.9f, 1.5f - e * .4f), V(0, 1.4f, .9f - e * .5f));
                    break;
                case 2:
                    Slipper.position = Bez(_bez, e); Slipper.Rotate(0, dt * 22 * Mathf.Rad2Deg, 0, Space.World);
                    if (e < .55f) SlowRun(dt); else { Clip(KidRig, "LookBack", 1, "Idle"); MomSlowRun(dt, .2f); }
                    CamAt(V(-3.4f, 2.1f, -3.4f + e), V(-.45f, 1.3f, -.9f));
                    break;
                case 3:
                {   // leans back like the films, the camera circles him, it still gets him
                    float lean = .95f * Smo(k * 1.7f);
                    _kidRot = new Vector3(lean, 0, 0);
                    Clip(KidRig, "Pose_MockOutrage", 1, "Idle");
                    MomSlowRun(dt, .12f);
                    _to = HeadPos(); FlyArc(e, .6f, 9);
                    float a = -.35f + e * 2.7f;
                    CamAt(V(Mathf.Sin(a) * 3.8f, 1.5f, Mathf.Cos(a) * 3.8f), V(0, .75f, .4f));
                    break;
                }
                case 4:
                {   // no throw: she catches up and takes him by the ear
                    SlowRun(dt, .3f);
                    Mom.position = Vector3.Lerp(Mom.position, V(-.85f, 0, .2f), Mathf.Min(1, dt * 3.2f)); FaceKid(Mom);
                    Clip(MomRig, "Run", .95f);
                    CamAt(V(2.6f, 1.6f, -1.6f - e * .3f), V(-.3f, 1.1f, .8f));
                    break;
                }
                case 5:
                    FlyArc(e, .5f); SlowRun(dt);
                    CamAt(V(3.3f, .95f, 2.0f - e * .4f), V(0, .85f, .7f));
                    break;
                case 6:
                    FlyArc(e, .35f, 10); SlowRun(dt);
                    CamAt(V(1.1f, .45f, -3.9f + e * .3f), V(0, .65f, 0));
                    break;
                case 7:
                    FlyArc(e, .8f); SlowRun(dt);
                    CamAt(V(-2.5f, 1.85f, -2.6f), V(0, 1.35f, .5f));
                    break;
                case 8:
                {   // she throws it sky-high: a top-down shot
                    Slipper.position = Vector3.Lerp(_from, _to, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 9);
                    Slipper.localRotation = Quaternion.Euler(-e * 14 * Mathf.Rad2Deg, -17, 0);
                    if (e < .55f) SlowRun(dt); else { Clip(KidRig, "LookBack", 1, "Idle"); MomSlowRun(dt, .2f); }
                    CamAt(V(.2f, 8.2f, 2.3f), V(0, 0, 0));
                    break;
                }
                case 9:
                {   // Mom's eyes: she aims... bullseye
                    FlyArc(e, .25f, 11); SlowRun(dt);
                    if (e > .35f) Clip(KidRig, "LookBack", 1, "Run");
                    var eye = new Vector3(Mom.position.x, Ground + 1.85f * _s, Mom.position.z);
                    CamAt(Vector3.Lerp(eye, _to, e * .4f), _to);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ the hit and what follows
        void HitPose(float h, float dt)
        {
            switch (Index)
            {
                case 0:
                    _kidRot.z = Mathf.Lerp(_kidRot.z, .35f, Mathf.Min(1, dt * 6)); Clip(KidRig, "Stumble", 1);
                    CamAt(_to + new Vector3(.5f + h * 1.2f + Jit(1), .3f + h * .4f, -(1.4f + h * 1.5f)), _to + new Vector3(0, -.2f, 0));
                    break;
                case 1:
                    KidFall(h, -1); _kidOff.z = -.3f * Mathf.Clamp01(h / .45f);
                    if (h < .9f) CamAt(V(3.6f + h * .5f + Jit(.3f), 1.0f + h * .3f, -.3f), V(0, .6f, -.4f));
                    break;
                case 2:
                    KidFall(h, 1, .5f); _kidOff.z = .35f * Mathf.Clamp01(h / .5f);
                    if (h < .9f) CamAt(V(-1.5f - h * .4f, .95f + h * .3f, -2.5f - h * .3f), V(0, .5f, .5f));
                    break;
                case 3:
                {
                    float f = Mathf.Clamp01(h / .3f);
                    _kidRot.x = .95f + .55f * f; _kidOff.y = .12f * f;
                    if (f >= 1 && Once("land")) Land(.3f);
                    float a = 2.35f + Mathf.Min(h, .9f) * .3f;
                    if (h < .9f) CamAt(V(Mathf.Sin(a) * 2.4f, 1.2f - h * .3f, Mathf.Cos(a) * 2.4f), V(0, .4f, .9f));
                    break;
                }
                case 4:
                {   // she has him by the ear: he hops on the spot, she wags the other hand
                    float w = Mathf.Sin(Time * 16);
                    Mom.position = Vector3.Lerp(Mom.position, V(-.85f, 0, .1f), Mathf.Min(1, dt * 8)); FaceKid(Mom);
                    Scold(MomRig);
                    _kidRot.y = Mathf.Lerp(_kidRot.y, .25f, Mathf.Min(1, dt * 6)); _kidRot.z = Mathf.Lerp(_kidRot.z, .16f, Mathf.Min(1, dt * 6));
                    _kidOff = new Vector3(0, .1f + Mathf.Abs(w) * .025f, 0);
                    if (!Pose(KidRig, "Stumble", .3f + .2f * Mathf.Abs(w))) Clip(KidRig, "Idle", 1);
                    if (h > .5f && Once("shout")) Snd("warn", .8f);
                    CamAt(V(-.1f - h * .08f, 1.8f, -4.2f + h * .3f), V(-.4f, 1.3f, .05f));
                    break;
                }
                case 5:
                {   // a metre into the air
                    float j = Mathf.Clamp01(h / .8f);
                    float y = Mathf.Sin(j * Mathf.PI) * 1.15f + (j >= 1 ? Mathf.Abs(Mathf.Sin(h * 9)) * .12f * Mathf.Max(0, 1.3f - h) : 0);
                    _kidOff = new Vector3(0, y, -.6f * j); _kidRot.x = -.2f;
                    Clip(KidRig, j < 1 ? "DoubleJump" : "Stumble", 1, "Jump");
                    if (h < .05f && Once("boing")) Snd("jump", .9f);
                    CamAt(V(2.3f + h * .4f, .9f + y * .6f, .9f - h * .3f), V(0, .9f + y * .7f, -.6f * j));
                    break;
                }
                case 6:
                {   // tripped: down and sliding along the street
                    KidFall(h, -1, .35f);
                    float z = -1.9f * (1 - Mathf.Exp(-h * 2.4f));
                    _kidOff.z = z; _kidRot.y = Mathf.Sin(h * 3) * .25f * Mathf.Exp(-h);
                    if (h > .3f && Once("dust")) Snd("slide", .8f);
                    if (h < .9f) CamAt(V(1.3f, .4f, z - 3.0f), V(0, .3f, z + .3f));
                    break;
                }
                case 7:
                {   // spins, sees stars, slumps
                    float s = Smo((h - .7f) / .5f);
                    _kidRot.y += dt * 11 * Mathf.Exp(-h * 1.3f);
                    if (s > 0) Clip(KidRig, "Defeat", 1, "Stumble"); else Clip(KidRig, "Stumble", 1);
                    _kidOff.y = -.08f * s;
                    var hp = HeadPos();
                    for (int i = 0; i < _stars.Count; i++)
                    {
                        float a = Time * 4 + i * 2.1f;
                        _stars[i].position = hp + new Vector3(Mathf.Cos(a) * .38f, .32f, Mathf.Sin(a) * .38f);
                        _stars[i].Rotate(0, dt * 300, 0, Space.World);
                    }
                    if (h > .15f && Once("stars")) Snd("near", .8f);
                    if (h > 1)
                    {
                        Mom.position = Vector3.Lerp(Mom.position, V(.9f, 0, .9f), Mathf.Min(1, dt * 2.5f)); FaceKid(Mom);
                        if ((Mom.position - V(.9f, 0, .9f)).sqrMagnitude > .04f) Clip(MomRig, "Run", .35f); else Scold(MomRig);
                    }
                    if (h < .9f) CamAt(V(1.9f + Jit(.4f), 1.5f, -1.7f - h * .3f), V(0, 1.0f, 0));
                    else CamLerp(V(-1.9f, 1.45f, -2.1f), V(.3f, .75f, .3f), dt * 2);
                    break;
                }
                case 8:
                {   // squashed flat, then springs back
                    float d = Mathf.Exp(-h * 3.2f) * Mathf.Cos(h * 16);
                    _kidScale = new Vector3(1 + .38f * d, 1 - .48f * d, 1 + .38f * d);
                    Clip(KidRig, "Idle", 1);
                    CamLerp(V(.6f, 3.2f, -2.5f), V(0, .9f, 0), dt * 2.5f);
                    break;
                }
                case 9:
                    KidFall(h, -1); _kidOff.z = -.25f * Mathf.Clamp01(h / .45f);
                    if (h < .9f) CamAt(V(3.6f, 1.15f, .6f), V(0, .6f, -.5f));
                    break;
            }
        }

        /// The kid is down: Mom stands over the spot and tells him off; the aunt and uncle gather round when they ran too.
        void RestDown(float h, float dt)
        {
            var c = (Kid.position + HeadPos()) * .5f; c.y = Ground;
            var momTo = c + new Vector3(.85f, 0, -.45f);
            Mom.position = Vector3.Lerp(Mom.position, momTo, Mathf.Min(1, dt * 3)); Face(Mom, c);
            Scold(MomRig);
            CamLerp(c + new Vector3(-3.6f, 2.7f, 2.65f), c + new Vector3(.3f, .6f, -.15f), dt * 2.5f);
        }

        /// Still standing, hands on his head; Mom walks up behind him.
        void RestStand(float h, float dt)
        {
            float k = Mathf.Min(1, dt * 4);
            _kidRot.z = Mathf.Lerp(_kidRot.z, 0, k); _kidRot.x = Mathf.Lerp(_kidRot.x, 0, k);
            _kidOff.y = Mathf.Lerp(_kidOff.y, 0, Mathf.Min(1, dt * 6));
            _kidScale = Vector3.Lerp(_kidScale, Vector3.one, Mathf.Min(1, dt * 6));
            _kidRot.y = Mathf.Lerp(_kidRot.y, -.5f, k);
            Clip(KidRig, "Pose_MockOutrage", 1, "Stumble");
            var momTo = V(.9f, 0, .9f);
            Mom.position = Vector3.Lerp(Mom.position, momTo, Mathf.Min(1, dt * 3));
            if ((Mom.position - momTo).sqrMagnitude > .05f) { Clip(MomRig, "Run", .4f); FaceKid(Mom); }
            else { Scold(MomRig); FaceKid(Mom); }
            CamLerp(V(-2.2f, 2.3f, -4.6f), V(.4f, 1.0f, .6f), dt * 2);
        }

        /// The aunt and uncle (when they joined the run) walk up and stand by Mom.
        void Extras(float h, float dt)
        {
            var c = _o;
            if (_d.Rest == Rest.Down && h >= _d.Hold) { c = (Kid.position + HeadPos()) * .5f; c.y = Ground; }
            Gather(_aunt, _auntRig, c + new Vector3(-.9f, 0, -1.6f), c, dt, h);
            Gather(_uncle, _uncleRig, c + new Vector3(1.9f, 0, -1.6f), c, dt, h);
            if (h > .8f && _aunt && Once("aunt")) Sound?.Invoke("say:aunt", 0);
            else if (h > 1.4f && _uncle && Once("uncle")) Sound?.Invoke("say:uncle", 0);
        }

        void Gather(Transform t, CharacterRig r, Vector3 to, Vector3 look, float dt, float h)
        {
            if (t == null) return;
            var p = Vector3.MoveTowards(t.position, to, dt * 2.6f); p.y = Ground; t.position = p;
            Face(t, look);
            if ((t.position - to).sqrMagnitude > .02f) Clip(r, "Walk", 1.2f, "Run");
            else Clip(r, "Role", 1, "Idle");
            if (r && !r.HasClips) r.Tick(dt, 3, 0, false);
        }

        // ------------------------------------------------------------------ helpers
        void FlyArc(float e, float lift, float spin = 6.3f)
        {
            Slipper.position = Vector3.Lerp(_from, _to, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * lift);
            Slipper.localRotation = Quaternion.Euler((.6f - e * spin) * Mathf.Rad2Deg, -17, 0);
        }

        static Vector3 Bez(Vector3[] p, float t)
        {
            float u = 1 - t;
            return u * u * u * p[0] + 3 * u * u * t * p[1] + 3 * u * t * t * p[2] + t * t * t * p[3];
        }

        void SlowRun(float dt, float f = .22f)
        {
            _kidOff = Vector3.zero;
            Clip(KidRig, "Run", f * 1.4f);
            MomSlowRun(dt, f);
        }

        void MomSlowRun(float dt, float f) => Clip(MomRig, "Run", f * 1.4f);

        /// The kid falls flat: dir -1 on his face (forward), +1 on his back. Uses the Fall clip when the model has it.
        void KidFall(float h, int dir, float dur = .45f)
        {
            float f = Mathf.Clamp01(h / dur);
            if (dir < 0 && Pose(KidRig, "Fall", f * .65f)) { _kidRot.x = 0; _kidOff.y = 0; }
            else
            {
                _kidRot.x = -dir * 1.5f * f * f;   // the whole body tips over at the feet
                _kidOff.y = .12f * f;
                Clip(KidRig, "Stumble", 1);
            }
            if (f >= 1 && Once("land")) Land(.35f);
        }

        void Land(float shake)
        {
            if (!Quiet) { Snd("thump", .9f); Buzz?.Invoke(80); }
            _shake = Mathf.Max(_shake, shake);
        }

        /// Mom telling him off: the throw clip rocked back and forth reads as a wagging arm.
        void Scold(CharacterRig r)
        {
            if (!Pose(r, "Throw", Mathf.PingPong(Time * 1.8f, 1) * .55f)) Clip(r, "Role", 1, "Idle");
        }

        void Apply()
        {
            // web rotation (x pitch towards Mom, y turn, z lean) to Unity's frame
            Kid.position = _o + new Vector3(_kidOff.x, _kidOff.y, -_kidOff.z);
            Kid.rotation = Quaternion.Euler(-_kidRot.x * Mathf.Rad2Deg, -_kidRot.y * Mathf.Rad2Deg, _kidRot.z * Mathf.Rad2Deg);
            Kid.localScale = Vector3.Scale(_scale0, _kidScale);
            if (!KidRig.HasClips) KidRig.Tick(UnityEngine.Time.unscaledDeltaTime, 4, 0, false);
            if (!MomRig.HasClips) MomRig.Tick(UnityEngine.Time.unscaledDeltaTime, 4, 0, false);
        }

        void CamAt(Vector3 pos, Vector3 look)
        {
            Cam.position = pos + new Vector3(Jit(_shake * .5f), Jit(_shake * .25f), 0);
            var d = look - Cam.position; if (d.sqrMagnitude > 1e-6f) Cam.rotation = Quaternion.LookRotation(d);
        }

        void CamLerp(Vector3 pos, Vector3 look, float k)
        {
            k = Mathf.Clamp01(k);
            var p = Vector3.Lerp(Cam.position, pos, k);
            var d = look - p;
            Cam.position = p;
            if (d.sqrMagnitude > 1e-6f) Cam.rotation = Quaternion.Slerp(Cam.rotation, Quaternion.LookRotation(d), Mathf.Clamp01(k * 2));
        }

        float Jit(float a) => a <= 0 ? 0 : (Random.value - .5f) * a;

        void FaceKid(Transform t) => Face(t, _o);

        static void Face(Transform t, Vector3 at)
        {
            var d = at - t.position; d.y = 0;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d);
        }

        bool Once(string k) => _once.Add(k);
        void Snd(string n, float v) { if (!Quiet) Sound?.Invoke(n, v); }

        /// Plays the first of the states the model has, at the given speed.
        static void Clip(CharacterRig r, string a, float speed = 1, string b = null, string c = null)
        {
            if (r == null) return;
            string s = r.Has(a) ? a : b != null && r.Has(b) ? b : c != null && r.Has(c) ? c : a;
            r.Play(s, .12f);
            if (r.HasClips) r.Anim.speed = speed;
        }

        /// Holds a state at a normalized time (0..1) so a one-shot clip can be scrubbed: false when the model lacks it.
        static bool Pose(CharacterRig r, string state, float t)
        {
            if (r == null || !r.Has(state)) return false;
            r.Play(state, 0);
            r.Anim.speed = 0;
            r.Anim.Play(state, 0, Mathf.Clamp01(t));
            return true;
        }

        static Transform FindHead(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t.gameObject.activeInHierarchy && string.Equals(t.name, "head", System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        Transform Extra(string id, Vector3 at, out CharacterRig rig)
        {
            rig = null;
            var g = HeroModels.Spawn(id, null, at);
            if (g == null) return null;
            g.name = "Ending_" + id;
            rig = g.GetComponent<CharacterRig>(); if (rig == null) rig = g.AddComponent<CharacterRig>();
            Face(g.transform, _o);
            return g.transform;
        }

        void MakeStars()
        {
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("EndStar" + i);
                g.AddComponent<MeshFilter>().sharedMesh = StarMesh();
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = StarMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.transform.localScale = Vector3.one * .16f;
                _stars.Add(g.transform);
            }
        }

        static Mesh _star;
        static Mesh StarMesh()
        {
            if (_star != null) return _star;
            // a five-pointed star, flat, seen from both sides
            var v = new List<Vector3> { Vector3.zero };
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? 1f : .45f;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
            }
            var tri = new List<int>();
            for (int i = 0; i < 10; i++) { int a = 1 + i, b = 1 + (i + 1) % 10; tri.Add(0); tri.Add(a); tri.Add(b); tri.Add(0); tri.Add(b); tri.Add(a); }
            _star = new Mesh { name = "EndStar" }; _star.SetVertices(v); _star.SetTriangles(tri, 0); _star.RecalculateNormals(); _star.RecalculateBounds();
            return _star;
        }

        /// Everything the ending added goes; the kid and Mom stand normally again (a replay or a revive follows).
        public void Cleanup()
        {
            ShowMom();
            foreach (var s in _stars) if (s) Object.Destroy(s.gameObject);
            _stars.Clear();
            if (_aunt) Object.Destroy(_aunt.gameObject);
            if (_uncle) Object.Destroy(_uncle.gameObject);
            _aunt = _uncle = null;
            if (Slipper) Slipper.gameObject.SetActive(false);
            if (Kid) { Kid.rotation = Quaternion.identity; Kid.localScale = _scale0; }
            if (Mom) Mom.rotation = _momRot0;
            if (KidRig && KidRig.HasClips) KidRig.Anim.speed = 1;
            if (MomRig && MomRig.HasClips) MomRig.Anim.speed = 1;
            if (Camera) Camera.fieldOfView = _fov0;
        }
    }
}
