using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Round v4 heroes in the run (Core/HeroKit.cs, EndlessDirector.Heroes.cs): the hero at his level with his three bars,
    /// the button power in the dock, the cards he earns as he runs, the trail behind him, Mom's slipper skin and the pet's
    /// warnings. The select screen's levels and looks are wired here too.
    public sealed partial class HaraGame
    {
        TrailRenderer _kidTrail;
        int _cardsShown, _petCues; bool _powerHint;
        const string PowerHintKey = "momnext_hr_power_hint";

        /// Called at the end of SetupHeroes.
        void SetupHeroesV4()
        {
            _heroHud.OnPower = () => { if (_e != null && _chase == null && !_replaying && _running && !_resuming) _e.Input(Act.Hero); };
            _heroes.Clothes = () => Bedroom ? Bedroom.Clothes : null;
            _heroes.SaveClothes = () => { if (Bedroom && Bedroom.Clothes != null) { PlayerPrefs.SetString(BedroomView.WardrobeKey, Bedroom.Clothes.Serialize()); PlayerPrefs.Save(); } };
            _heroes.WoreOutfit = o => { if (ClassicPlaying) OutfitPaint.Apply(Kid, o); };
            _heroes.LooksChanged = ApplyLooks;
            ApplyLooks();
        }

        /// The trail behind the kid in the look he picked (off on the menus; it streaks only while he runs).
        void ApplyLooks()
        {
            _kidTrail = OutfitPaint.Trail(Kid, HeroStore.Looks.Current(LookKind.Trail));
            if (_kidTrail) { _kidTrail.emitting = false; _kidTrail.Clear(); }
        }

        /// The run's hero at his level (in place of ApplyHero): his bars, his button power, and the key his ghost records.
        void ApplyRunHero(HeroDef h)
        {
            int lvl = HeroStore.Level(h);
            _e.ApplyHero(h, lvl);
            if (_e.Recording != null) _e.Recording.Hero = h != null ? HeroKit.Key(h.Id, lvl) : "";
            if (_heroHud) _heroHud.ShowTags();
            if (_kidTrail) _kidTrail.Clear();
            _cardsShown = 0; _petCues = 0; _powerHint = false;
        }

        /// Every frame of an endless or stage run, after the hero dock's tick.
        void HeroesFrame(float dt)
        {
            bool live = _running && _e != null && !_e.Finished && _chase == null && !_replaying;
            if (_kidTrail && _kidTrail.emitting != live) _kidTrail.emitting = live;
            if (_e == null || _chase != null || _replaying) return;
            // the cards this run earned for its hero, as they come (one per 200 m)
            if (!string.IsNullOrEmpty(_runId) && HeroStore.LastCardsRun == _runId && HeroStore.LastCards > _cardsShown)
            {
                int n = HeroStore.LastCards - _cardsShown; _cardsShown = HeroStore.LastCards;
                var h = HeroCatalog.Find(HeroStore.LastCardsHero);
                if (h != null) Hud.SetCue(UiText.Format("hr_cards_won", _lang, n, h.Name(_lang)), 1.2f);
            }
            // the first runs teach the button: once, after eight seconds, if he has not pressed it yet
            if (!_powerHint && _heroRun && live && _e.HeroPowerKind != HeroPower.None && !_e.HeroPowerUsed && _e.Real > 8f)
            {
                _powerHint = true;
                int seen = PlayerPrefs.GetInt(PowerHintKey, 0);
                if (seen < 2) { PlayerPrefs.SetInt(PowerHintKey, seen + 1); PlayerPrefs.Save(); Hud.SetCue(UiText.Get("hr_power_hint", _lang), 2.4f); }
            }
        }

        /// The hero's and the pet's events; true when handled.
        bool HeroOnEvent(string k, string arg)
        {
            switch (k)
            {
                case "hero_power":
                    Hud.SetCue(UiText.Format("hr_power_used", _lang, UiText.Get("hr_power_" + arg, _lang)), 1.4f);
                    Sfx("yay", .8f); Haptics.Buzz();
                    if (Fx) Fx.Land(Kid.position, Kid.position.y);
                    CamRig.Kick(new Vector3(0, .15f, -.25f));
                    if (arg == "Dash" || arg == "Chatter") KidRig.Play("Tease");
                    return true;
                case "hero_power_end":
                    return true;
                case "pet_warn":   // the cat miaows before a slipper, the dog barks before something to dodge
                    if (_pet) _pet.Grab();
                    Sfx("warn", .4f);
                    if (++_petCues <= 3) Hud.SetCue(UiText.Get(arg.StartsWith("cat") ? "hr_pet_warn_cat" : "hr_pet_warn_dog", _lang), .9f);
                    return true;
            }
            return false;
        }

        // ---------- CI capture ----------
        /// The hero screen with its looks panel open (outfit, Mom's slipper, the trail).
        public HeroSelectView HeroLooksForCapture() { var v = HeroesForCapture(); if (v) v.LooksForCapture(); return v; }

        /// In a running endless or stage run: presses the hero's button power, as the dock would.
        public bool HeroPowerForCapture() { if (_e == null || _chase != null || !_e.CanHeroPower) return false; _e.Input(Act.Hero); return true; }

        /// Shows a hero at a level with cards in the select screen, for the picture only (nothing is saved).
        public HeroSelectView HeroLevelForCapture(bool girl, int index, int level, int cards)
        {
            var v = HeroesForCapture(); if (v == null) return null;
            var list = HeroCatalog.Of(girl); if (index < 0 || index >= list.Count) return v;
            var id = list[index].Id; var b = HeroStore.Book;
            b.Owned.Add(id); b.Levels[id] = HeroKit.ClampLevel(level); b.CardCount[id] = Mathf.Max(0, cards);
            v.ShowFor(girl, index);
            return v;
        }

        /// The pet's warning as it looks in a run (the cue and the pet's bark or pounce).
        public void HeroPetWarnForCapture(bool cat) { if (_pet) _pet.Grab(); Hud.SetCue(UiText.Get(cat ? "hr_pet_warn_cat" : "hr_pet_warn_dog", _lang), 2f); }
    }
}
