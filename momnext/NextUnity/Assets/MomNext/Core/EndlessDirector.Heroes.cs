// Round v4 heroes on the endless director: the button power (once per run, recorded like the excuse so ghosts repeat it),
// the hero's level, and the pet that warns: the cat miaows before a slipper comes into his lane, the dog barks before
// something he must dodge. All of it on the fixed tick, so every frame rate gives the same run.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        /// The hero's level for this run (1 for equal-rules runs, which apply no hero at all).
        public int HeroLevel => Mods.Level < 1 ? 1 : Mods.Level;
        public HeroPower HeroPowerKind => Mods.Button;
        public bool HeroPowerUsed; public int HeroPowersUsed;
        /// While a timed button power runs: its seconds left and its whole length (for the ring on the button).
        public float HeroPowerLeft, HeroPowerTotal;
        public float HeroPowerFraction => HeroPowerTotal <= 0 ? 0 : Math.Min(1f, HeroPowerLeft / HeroPowerTotal);
        public bool CanHeroPower => HeroPowerKind != HeroPower.None && !HeroPowerUsed && !Finished && !InputLocked;
        bool _heroPending;

        /// The pet's warnings (cat: slippers, dog: things to dodge), at most one per PetWarnGap seconds.
        public const float PetWarnEarly = .95f, PetWarnLate = .45f, PetWarnGap = 1.6f;
        public bool PetWarnOn = true; public int PetWarnings;
        readonly HashSet<int> _petWarned = new HashSet<int>();
        float _petWarnAt = -9f;

        /// The hero at a level (call before the first tick). Null or an equal-rules run keeps the classic, neutral kid.
        public void ApplyHero(HeroDef h, int level)
        {
            Mods = HeroMods.For(h, level); HeroId = h?.Id ?? ""; HeroWorld = h?.World ?? "";
            Mods.ApplyTo(Runner);
            Excuses = BaseExcuses + Mods.ExtraExcuses; Shields = Mods.Shields;
            if (h == null) return;
            HitLossMul = Mods.KnockMul;   // strength: a knock costs less of the gap (the classic starter's costs a little more)
            Log.Add("hero " + h.Id + (Mods.Level > 1 ? " level " + Mods.Level.ToString(CultureInfo.InvariantCulture) : ""));
        }

        /// A ghost's hero key ("tala@3", HeroKit.Key); "" keeps the run neutral.
        public void ApplyHeroKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            ApplyHero(HeroCatalog.Find(key), HeroKit.LevelOf(key));
        }

        void HeroInput() => _heroPending = true;

        /// Called once per tick after the street has moved.
        void HeroesTick(double now)
        {
            if (HeroPowerLeft > 0)
            {
                HeroPowerLeft -= Tick;
                if (HeroPowerLeft <= 0) { HeroPowerLeft = 0; Fire("hero_power_end:" + HeroPowerKind); }
            }
            if (_heroPending)
            {
                _heroPending = false;
                if (CanHeroPower) UseHeroPower();
            }
            if (PetWarnOn) PetWarnTick(now);
        }

        void UseHeroPower()
        {
            var p = HeroPowerKind; int lvl = HeroLevel;
            HeroPowerUsed = true; HeroPowersUsed++;
            float secs = HeroKit.PowerSeconds(p, lvl);
            switch (p)
            {
                case HeroPower.Dash:
                    Gap = Math.Min(RunRules.MaxGap, Gap + HeroKit.DashMetres(lvl)); Stun = 0;
                    break;
                case HeroPower.Chatter:
                    MomStop = Math.Max(MomStop, secs);
                    break;
                default:
                    var k = HeroKit.AsStreetPower(p);
                    if (Power != PowerKind.None) Fire("power_end:" + Power);
                    Power = k; PowerLeft = secs;
                    Fire("power:" + k);
                    break;
            }
            HeroPowerTotal = HeroPowerLeft = p == HeroPower.Dash || p == HeroPower.Backpack || p == HeroPower.Cat ? 0 : secs;
            Fire("hero_power:" + p);
        }

        void PetWarnTick(double now)
        {
            if (Pet == PetKind.None || Finished || Hiding || Real - _petWarnAt < PetWarnGap) return;
            bool cat = Pet == PetKind.Cat;
            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Resolved || _petWarned.Contains(h.Id)) continue;
                if (!(h.AllLanes || h.Lane == Runner.Lane)) continue;
                bool kind = cat ? h.Type == HazType.Throw : h.Type != HazType.Throw && !Moves.Harmless(h.Type) && h.Height <= .5f;
                if (!kind) continue;
                double left = h.T - now;
                if (left > PetWarnEarly || left < PetWarnLate) continue;
                _petWarned.Add(h.Id); PetWarnings++; _petWarnAt = Real;
                if (_petWarned.Count > 256) _petWarned.Clear();
                Fire("pet_warn:" + (cat ? "cat:" : "dog:") + h.Type);
                return;
            }
        }
    }
}
