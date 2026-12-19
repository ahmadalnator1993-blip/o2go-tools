using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Round v5 (rush2, Core/EndlessDirector.Bribe.cs): the golden ka'ek rings. Picking one up fills a slot beside the chase bar
    /// (RunHud); the small round button there tosses one back over the kid's shoulder in an arc to Mom, who stops, holds it up
    /// and munches it with a nodding head (KaakMunch) while «سكّتت الماما!» pops up. Also Mom's count to three at the start of a
    /// run, said in a speech bubble over her head in place of the plain "3 2 1 Go!" line.
    public sealed partial class HaraGame
    {
        const float KaakFlightTime = .5f;
        Transform _kaakFly, _kaakHeld; float _kaakFlyT = -1; Vector3 _kaakFrom; KaakMunch _munch; bool _kaakTipShown;
        int _kaakTaken;   // rings picked up this session: the first one teaches the button
        const string KaakTipKey = "momnext_kaak_tip";

        /// The ka'ek button on the run screen (RunHud): true when a toss was asked for.
        internal bool BribeTap()
        {
            if (_e == null || _chase != null || _replaying || !_running || _resuming || Paused || !_e.CanBribe) return false;
            _e.Input(Act.Kaak);
            return true;
        }

        /// What the run screen shows for the ka'ek: hidden outside the kid's endless runs and stages.
        internal bool KaakShown => _e != null && _chase == null && !_replaying && MenuInRun && _e.KaakOn && _e.ChaseOn;

        bool BribeOnEvent(string e, string k, string arg)
        {
            switch (k)
            {
                case "kaak":
                    Sfx("pick", .9f); Sfx("yay", .35f); if (Fx) Fx.Coin(Kid.position + Vector3.up * .3f); Haptics.Buzz();
                    _kaakTaken++;
                    if (!_kaakTipShown && _kaakTaken == 1 && PlayerPrefs.GetInt(KaakTipKey, 0) < 3)
                    {   // the first few runs that find one say what the button is for
                        _kaakTipShown = true; PlayerPrefs.SetInt(KaakTipKey, PlayerPrefs.GetInt(KaakTipKey, 0) + 1); PlayerPrefs.Save();
                        Hud.CueKey("kaak_tip", 2.2f);
                    }
                    else Hud.SetCue(UiText.Format("kaak_take", _lang, arg), 1f);
                    return true;
                case "kaak_full":
                    Sfx("pick", .7f); Hud.SetCue(UiText.Format("kaak_full", _lang, EndlessDirector.KaakFullScore), 1.1f);
                    return true;
                case "bribe":
                    KaakToss();
                    return true;
                case "bribe_end":
                    if (_munch) _munch.Munching = false;
                    if (_kaakHeld) _kaakHeld.gameObject.SetActive(false);
                    return true;
            }
            return false;
        }

        /// The kid turns and lobs a ring back over his shoulder; it lands in Mom's hands (BribeFrame).
        void KaakToss()
        {
            if (Art == null) return;
            if (_kaakFly == null) { _kaakFly = new GameObject("KaakToss").transform; Art.KaakRing(_kaakFly, .22f); }
            _kaakFrom = Kid.position + Vector3.up * 1.25f;
            _kaakFly.position = _kaakFrom; _kaakFly.gameObject.SetActive(true); _kaakFlyT = 0;
            KidRig.Play("Tease");   // the cheeky look back the excuse uses
            Sfx("swipe", .8f); Haptics.Buzz();
            SayAs(Girl ? "who_girl" : "who_boy", UiText.Get(Girl ? "who_girl" : "who_boy", _lang), UiText.Get(Girl ? "kaak_kid_girl" : "kaak_kid", _lang));
        }

        Vector3 MomHands => Mom.position + Vector3.up * 1.55f + Vector3.right * .32f;

        /// Every frame of an endless run (UpdateEndless): the ring in the air, then in Mom's hands while she munches.
        void BribeFrame(float dt)
        {
            if (_e == null) return;
            if (_kaakFlyT >= 0 && _kaakFly)
            {
                _kaakFlyT += dt / KaakFlightTime;
                float k = Mathf.Clamp01(_kaakFlyT);
                var to = MomHands;
                _kaakFly.position = Vector3.Lerp(_kaakFrom, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.2f;
                _kaakFly.rotation = Quaternion.Euler(0, 0, -k * 540f);   // spinning like a thrown ring
                if (_kaakFlyT >= 1)
                {
                    _kaakFlyT = -1; _kaakFly.gameObject.SetActive(false);
                    KaakCaught();
                }
            }
            bool eating = _e.KaakLeft > 0 && !_e.Finished;
            if (_kaakHeld && _kaakHeld.gameObject.activeSelf)
            {
                if (!eating) _kaakHeld.gameObject.SetActive(false);
                else
                {   // held up beside her face, a bite smaller every quarter second
                    _kaakHeld.position = MomHands + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 12f)) * .05f;
                    _kaakHeld.rotation = Quaternion.Euler(0, 0, 18f);
                    float left = Mathf.Ceil(_e.KaakFraction * 4f) / 4f;
                    _kaakHeld.localScale = Vector3.one * Mathf.Lerp(.55f, 1f, left);
                }
            }
            if (!eating && _munch && _munch.Munching) _munch.Munching = false;
        }

        void KaakCaught()
        {
            if (_e == null || _e.Finished) return;
            if (_kaakHeld == null && Art) { _kaakHeld = new GameObject("KaakHeld").transform; Art.KaakRing(_kaakHeld, .2f); }
            if (_kaakHeld) { _kaakHeld.gameObject.SetActive(_e.KaakLeft > 0); _kaakHeld.position = MomHands; }
            if (_munch == null && MomRig && MomRig.Anim) _munch = KaakMunch.Attach(MomRig.Anim.gameObject);
            if (_munch) _munch.Munching = _e.KaakLeft > 0;
            if (MomRig) MomRig.Play("Idle");
            Hud.CueKey("kaak_quiet", 1.4f);
            Sfx("pick", .8f);
            if (Fx) Fx.Coin(MomHands - Vector3.up * .9f);
            CamRig.Kick(new Vector3(0, .08f, -.12f));
            SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get(Girl ? "kaak_mom_girl" : "kaak_mom", _lang));
        }

        /// How far the ring in the air is on its way to Mom (0..1), or -1 when none is flying (the capture waits on it).
        public float KaakFlight => _kaakFlyT;

        /// The capture's showcase: three rings in the slots, then one in the air on its way to Mom.
        public bool BribeForCapture(bool toss)
        {
            if (_e == null || _chase != null || !_running) return false;
            _e.GiveKaakForTest(EndlessDirector.KaakMax);
            if (!toss) return true;
            _e.Gap = Mathf.Min(_e.Gap, 22f);   // Mom close, so the button pulses and the bar shows red first
            return BribeTap();
        }

        // ---------- Mom's count to three (in place of the plain "3 2 1 Go!" line) ----------
        float _countT = -1; int _countStep;

        /// The run starts: «واحد...» now, «تنين...» half a second later, then a big «اركض!» (and «تلاتة!» from her if the kid
        /// is still standing). The same 1.5 s the old line was on screen.
        void MomCountStart()
        {
            _countT = 0; _countStep = 0;
            MomCountSay("mom_count_1");
        }

        void MomCountSay(string key) => SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get(key, _lang));

        /// Every frame of a run (HaraGame.Update).
        void MomCountFrame(float dt)
        {
            if (_countT < 0) return;
            _countT += dt;
            if (_countStep == 0 && _countT >= .5f) { _countStep = 1; MomCountSay("mom_count_2"); }
            if (_countStep == 1 && _countT >= 1f)
            {
                _countStep = 2;
                bool standing = _e != null ? _e.GroundSpeed < .5f : !_running;
                if (standing) MomCountSay("mom_count_3");
                Hud.CueKey(Girl ? "mom_count_go_girl" : "mom_count_go", .9f);
                Sfx("warn", .45f);
                _countT = -1;
            }
        }
    }
}
