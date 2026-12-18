using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// What the player sees and hears of the play study (research/runner-study-deep-2026-12-18.md section 4): Mom shouting
    /// the kid's name before a throw, the dodge chain, the new weapons' banners, Teta at her door holding Mom, the aunties at
    /// their windows, the cat that smelled the food, the golden letter, the first-run boost, the cousins' night and rain, the
    /// jumping shoes on the kid's feet, and the street's obstacles growing in with a dark rim so they read from far.
    public sealed partial class HaraGame
    {
        CastActor _tetaActor;
        GameObject _shoes;
        float _shoeSpark, _tetaLine;
        const string StageBoostKey = "momnext_play_stage_boost";   // the very first stage run gets the boost once
        public const float ScaleInMetres = 14f;                       // an obstacle grows from 60% to full over its first metres in view

        /// The dodge chain's multiplier for the run screen (RunHud): 1 when there is no chain.
        internal int RunDodgeChain => _e != null && _chase == null && !_e.Finished ? _e.DodgeMul : 1;

        /// End of StartEndless: a fresh run of the street (endless or a stage).
        void PlayRunStart()
        {
            _shoeSpark = 0; _tetaLine = -1;
            if (_tetaActor != null) _tetaActor.Show(false);
            if (_shoes) _shoes.SetActive(false);
            if (_e == null || _chase != null || _replaying) return;
            if (_e.Level != null && !_e.Boosted && PlayerPrefs.GetInt(StageBoostKey, 0) == 0)
            {   // #31: the first stage run starts strong too (the magnet's pull and the balloons)
                PlayerPrefs.SetInt(StageBoostKey, 1); PlayerPrefs.Save();
                _e.FirstRunBoost();
            }
        }

        /// The play study's events. True when handled here; "mom_trip" goes on to the cast for her fall and its sound.
        bool PlayOnEvent(string e, string k, string arg)
        {
            if (_e == null || _chase != null) return false;
            switch (k)
            {
                case "mom_shout":
                    SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get(Girl ? "play_shout_girl" : "play_shout_boy", _lang));
                    return true;
                case "dodge_chain":
                    {
                        int n;
                        if (int.TryParse(arg, out n)) { Hud.SetCue(UiText.Format("play_dodge_chain", _lang, n), .9f); Sfx("near", Mathf.Min(1f, .45f + .1f * n)); }
                        return true;
                    }
                case "dodge_chain_lost": case "live_throw": case "throw_short": case "first_throw_wide": return true;
                case "weapon_new": Hud.CueKey("weapon_new_" + arg, 2.4f); Sfx("warn", .7f); return true;
                case "pillow_hit": Hud.CueKey("play_pillow_hit", 1.4f); Sfx("thump", .6f); return true;
                case "teta_house":
                    if (MomRig) MomRig.Play("Idle");
                    if (_castRoot != null)
                    {   // Teta steps out at her door beside Mom straight away, so her line comes out of her own bubble
                        var tt = Actor(ref _tetaActor, "grandma", TetaColor, 1.55f);
                        tt.Show(true); tt.T.position = TetaSpot();
                    }
                    Hud.Say(UiText.Get("who_teta", _lang), UiText.Get("play_teta_hello", _lang), _tetaActor != null && _tetaActor.Visible ? _tetaActor.T : null);
                    _tetaLine = 1.4f;   // then Mom answers her
                    Sfx("yay", .5f);
                    return true;
                case "teta_house_end":
                    if (MomRig) MomRig.Play("Run");
                    if (_tetaActor != null) _tetaActor.Show(false);
                    _tetaLine = -1;
                    return true;
                case "auntie_shout":
                    Hud.Say(UiText.Get("who_auntie", _lang), UiText.Get(Girl ? "play_auntie_shout_girl" : "play_auntie_shout", _lang), AuntieAt());
                    Sfx("warn", .6f);
                    return true;
                case "auntie_wave":
                    Hud.Say(UiText.Get("who_auntie", _lang), UiText.Get("play_auntie_wave", _lang), AuntieAt());
                    Sfx("pick", .8f); if (Fx) Fx.Coin(Kid.position);
                    return true;
                case "cat_follow":
                    Hud.CueKey("play_cat_follow", 1.6f);
                    _catT = 0; _catSide = Kid.position.x < 0 ? -1 : 1;   // the cast's street cat dashes back between Mom's feet
                    return true;
                case "mom_trip":
                    if (arg == "cat_follow") SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get("play_cat_trip", _lang));
                    return false;
                case "world":
                    if (arg == "night" && Weather) { Weather.SetTimeOfDay(3); Hud.CueKey("world_night", 2.2f); }
                    else if (arg == "rain") Hud.CueKey("world_rain", 2.2f);
                    return true;
                case "letter":   // the golden letter: a sparkle and a word here, then the switch's sound and the word hunt's OnLetter
                    if (Fx) Fx.Coin(Kid.position + Vector3.up * .3f);
                    Hud.CueKey("play_letter", 1.2f);
                    return false;
                case "first_run_boost":
                    Hud.CueKey(_e.Level != null ? "first_stage_boost" : "first_run_boost", 2.4f);
                    return true;
            }
            return false;
        }

        /// Per frame, after the cast: Teta beside Mom at her door, and the jumping shoes on the kid's feet.
        void PlayUpdate(float dt)
        {
            var e = _e;
            if (e == null || _castRoot == null) return;
            if (e.TetaStop > 0 && !e.Finished)
            {
                var t = Actor(ref _tetaActor, "grandma", TetaColor, 1.55f);
                t.Show(true);
                t.T.position = TetaSpot();
                t.T.rotation = Quaternion.LookRotation(new Vector3(Mom.position.x - t.T.position.x, 0, Mom.position.z - t.T.position.z) + Vector3.forward * .01f);
                t.Play("Role"); t.Tick(dt, 0);
                if (_tetaLine > 0 && (_tetaLine -= dt) <= 0)
                    SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get("play_teta_mom", _lang));
            }
            else if (_tetaActor != null && _tetaActor.Visible) _tetaActor.Show(false);

            bool spring = e.Power == PowerKind.Spring && !e.Finished;
            if (spring && _shoes == null && Art) _shoes = Art.SpringShoes(Kid);
            if (_shoes && _shoes.activeSelf != spring) _shoes.SetActive(spring);
            if (spring && Fx && (_shoeSpark -= dt) <= 0) { _shoeSpark = .45f; Fx.Coin(Kid.position + Vector3.down * 1.0f); }   // green sparks at his feet
        }

        static readonly Color TetaColor = new Color(.62f, .45f, .85f);
        Vector3 TetaSpot() => new Vector3(Mathf.Clamp(Mom.position.x - 1.1f, -3.2f, 3.2f), Mom.position.y, Mom.position.z + .7f);

        /// The auntie's own figure for her bubble: the nearest auntie view on screen, else none (the plain caption).
        Transform AuntieAt()
        {
            Transform best = null; float bd = float.MaxValue;
            if (_e == null) return null;
            foreach (var h in _e.Hazards)
            {
                if (h.Type != HazType.Auntie || Mathf.Abs(h.Dist) >= bd) continue;
                if (!_views.TryGetValue(h.Id, out var g) || g == null || !g.activeSelf) continue;
                bd = Mathf.Abs(h.Dist); best = g.transform.Find("auntie");
            }
            return best;
        }

        /// Per hazard view, in SyncHazards after the cast's: rims and the grow-in (#33), the letter's turn, the auntie's
        /// balcony on the house front, the spring icon on the power box, the gas lorry's cylinders.
        void PlayView(Hazard h, GameObject g)
        {
            var t = g.transform;
            if (HaraPalette.Rimmed(h.Type)) Art.Rim(g);
            if (h.Type != HazType.Throw && h.Type != HazType.RoofGap && h.Type != HazType.Auntie && h.Length <= 0 && !h.AllLanes)
            {
                float k = Mathf.Clamp01(((float)EndlessDirector.ViewAhead - h.Dist) / ScaleInMetres);
                if (k < 1f) t.localScale = t.localScale * Mathf.Lerp(.6f, 1f, Mathf.SmoothStep(0f, 1f, k));
            }
            switch (h.Type)
            {
                case HazType.Letter:
                    {
                        var s = t.Find("spin");
                        if (s)
                        {
                            s.Rotate(0, 160 * Time.deltaTime, 0, Space.World);
                            s.localPosition = new Vector3(0, .35f + h.Height + Mathf.Sin(Time.time * 3 + h.Id) * .12f, 0);
                        }
                        if (h.Resolved && h.Dist < .5f && g.activeSelf) g.SetActive(false);
                        break;
                    }
                case HazType.Auntie:
                    {
                        float side = h.Lane == 0 ? -1 : 1;   // her balcony is on the houses beside her lane
                        t.position = new Vector3(side * 5.6f, t.position.y, t.position.z);
                        t.localScale = new Vector3(side, 1, 1);   // built for the right-hand houses
                        var a = t.Find("auntie");
                        if (a) a.localPosition = new Vector3(!h.Resolved && h.Dist < 40 ? -.55f : -.42f, 2.06f, 0);   // she leans out as he comes
                        break;
                    }
                case HazType.Power:
                    Art.PowerIcon(g, h.Tag);
                    break;
                case HazType.Car:
                case HazType.Ramp:
                    if (h.Bus) Art.GasLoad(g, h.Tag == "truck", h.Length, h.Lane == 0 ? -1 : 1);
                    break;
            }
        }
    }
}
