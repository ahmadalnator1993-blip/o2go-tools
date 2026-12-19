// The play study on the endless director's fixed tick (research/runner-study-deep-2026-12-18.md section 4): Mom throws more
// when she is close and less when she is far (#1), she shouts the kid's name a beat before a throw and chained dodges build a
// multiplier (#2), her first slipper of a run never comes at the kid's lane (#4), Teta's house stops her (#7), her pillow is
// soft (#25), the spotter aunties at their windows (#27), the cat that follows a kid who just ate (#28), the golden letter
// (#21), the first-run boost (#31) and the cousins who change the world (#17). Every live decision keeps a free lane and the
// marked 1.3 s warning, and reads only the run's own state, so 30/60/120 Hz frames and ghosts still give the same run.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        // ---------- #1: the slipper rate follows the gap ----------
        /// Under LiveNear metres Mom throws extra slippers at the kid's lane, more often the closer she is; at LiveFar and
        /// more every other one of her planned street throws falls short.
        public const float LiveNear = 42f, LiveFar = 85f, LiveWarn = 1.3f;
        public const double LiveFrom = 14, LiveClear = 1.0, LiveEvery = 4.0, LiveEveryNear = 1.6;
        public bool LiveThrowsOn = true;
        public int LiveThrows, ShortThrows;
        double _liveAt = LiveFrom; bool _farSkip;

        // ---------- #2: her shout and the dodge chain ----------
        public const double ShoutLead = 0.45, ShoutEvery = 3.5;
        public int MomShouts, DodgeChain, BestDodgeChain;
        /// Multiplies the near-miss bonus: x2 from the second slipper dodged in a row, up to x5; a hit resets it.
        public int DodgeMul => Math.Max(1, Math.Min(5, DodgeChain));
        double _lastShout = -100;
        readonly HashSet<int> _shouted = new HashSet<int>();
        readonly HashSet<string> _weaponNew = new HashSet<string>();

        // ---------- #4: the first slipper ----------
        public const double FirstClear = 0.9;
        public int FirstThrowMoves;
        bool _firstThrow;

        // ---------- #7: Teta's house ----------
        public float TetaStop; public int TetaVisits;

        // ---------- #25: the pillow ----------
        public const float PillowSoft = 0.45f;
        public int PillowHits;

        // ---------- #27: the spotter aunties ----------
        public const float SpotterTime = 1.6f, SpotterRate = 2.6f;
        public const int AuntieCoins = 6, AuntieScore = 30;
        public float SpotterLeft; public int AuntieShouts, AuntieWaves;

        // ---------- #28: the cat that follows ----------
        public const double CatFoodWindow = 10, CatFollowTime = 1.3;
        public int CatFollows, CatTrips;
        double _lastFoodAt = -100, _catFollow;

        // ---------- #21: the golden letter ----------
        public const int LetterScore = 50, LetterCoins = 3;
        public int Letters;

        // ---------- #17: the cousins who change the world ----------
        /// "night": the night owl's street at night with lit windows; "rain": the rain lover's street stays wet (puddles).
        public string HeroWorld = "";
        bool _worldOn;

        // ---------- the long chase: Mom keeps pressing as an endless run goes on ----------
        public const float PressureRate = 0.08f; public const double PressureKm = 2.5;
        float Pressure => Level != null ? 0f : PressureRate * (float)Math.Min(PressureKm, Distance / 1000.0);

        // ---------- #31: the first-run boost ----------
        public bool Boosted;
        /// The very first run (endless or a stage): the magnet's pull and a bunch of balloons early on, with a line of coins
        /// up in the sky where they carry him. Call once, before the first tick.
        public void FirstRunBoost()
        {
            if (Boosted) return;
            Boosted = true;
            StartWith(Stash.Magnet);
            double t = Math.Max(0, Clock) + (Level != null ? 5.2 : 4.4);
            double m = Plan.Kin.Dist(t); int lane = Runner.Lane;
            var b = new Hazard { Id = _nextId++, Type = HazType.Balloon, Lane = lane, T = t, At = m, Dist = (float)(m - Distance), Lit = Blackout, Tag = "boost" };
            Hazards.Add(b); _extra.Add(b.Id);
            for (int c = 1; c <= 9; c++)
            {
                double tc = t + 0.3 + c * 0.28, mc = Plan.Kin.Dist(tc);
                Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Pickup, Lane = lane, T = tc, At = mc, Dist = (float)(mc - Distance), Lit = Blackout, Height = RunRules.BalloonY });
            }
            Log.Add("boost first run");
            Fire("first_run_boost");
        }

        // ---------- per tick (after the cast, before the street spawns) ----------
        void PlayTick(double now)
        {
            CountShort(now);
            if (!_worldOn)
            {
                _worldOn = true;
                if (HeroWorld == "rain") { Rain = true; Fire("world:rain"); }
                else if (HeroWorld == "night") Fire("world:night");
            }
            if (TetaStop > 0 && (TetaStop -= Tick) <= 0) { TetaStop = 0; Fire("teta_house_end"); }
            if (SpotterLeft > 0 && (SpotterLeft -= Tick) <= 0) SpotterLeft = 0;
            if (_catFollow > 0 && (_catFollow -= Tick) <= 0)
            {   // the cat that followed the kid for his food winds round Mom's feet: she trips
                _catFollow = 0; MomTrips++; CatTrips++;
                MomDown = Math.Max(MomDown, MomDownTime); AddGap(MomTripGap);
                Fire("mom_trip:cat_follow");
            }

            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Type != HazType.Throw || h.Resolved) continue;
                double left = h.T - now, lead = h.Warn + Mods.WarnLead;
                bool mom = Cast.Thrower(h.Tag) == "mom";
                if (mom && !_firstThrow && left <= lead + 2 * Tick)
                {
                    _firstThrow = true; _firstShots.Add(h.Id); FirstThrow(h);
                    foreach (var o in Hazards)   // one of hers landing before it, marked later, is a warning shot too
                        if (o != h && o.Type == HazType.Throw && !o.Resolved && Cast.Thrower(o.Tag) == "mom" && o.T < h.T) { _firstShots.Add(o.Id); FirstThrow(o); }
                    if (h.Resolved) continue;
                }
                if (mom && left <= lead + ShoutLead && _shouted.Add(h.Id) && now - _lastShout >= ShoutEvery && !ThrowStopped(h))
                {   // «ولَك يا ولد!» a beat before her arm goes
                    _lastShout = now; MomShouts++; Fire("mom_shout");
                }
                if (Cast.IsNewWeapon(h.Tag) && left <= lead + 2 * Tick && _weaponNew.Add(Cast.Weapon(h.Tag))) Fire("weapon_new:" + Cast.Weapon(h.Tag));
            }
            if (_shouted.Count > 256) _shouted.Clear();
            LiveThrow(now);
        }

        /// Her first slipper of the run is a warning shot: when it is marked in the kid's lane it moves to a lane next to him
        /// with nothing else round it; if there is none she throws it short.
        /// Mom's first slipper of the run (the warning shot, and any of hers landing before it), once she has aimed it.
        readonly HashSet<int> _firstShots = new HashSet<int>();
        bool IsFirstShot(Hazard h) => _firstShots.Contains(h.Id);
        bool FirstSlipperIn(int lane)
        {
            foreach (var h in Hazards) if (h.Type == HazType.Throw && !h.Resolved && h.Lane == lane && h.T - Clock < 2.0 && _firstShots.Contains(h.Id)) return true;
            return false;
        }

        void FirstThrow(Hazard h)
        {
            if (h.AllLanes || h.Lane != Runner.Lane) return;
            foreach (var o in Hazards) if (o != h && o.Type == HazType.Throw && !o.Resolved && Math.Abs(o.T - h.T) < 0.05) return;   // a double: leave it
            foreach (int to in new[] { h.Lane - 1, h.Lane + 1, h.Lane - 2, h.Lane + 2 })
            {
                if (to < 0 || to > 2 || !LaneSafe(to, h)) continue;
                h.Lane = to; FirstThrowMoves++; Fire("first_throw_wide");
                return;
            }
            h.Resolved = true; h.Cleared = true; ResolvedHazards++; ShortThrows++; Fire("throw_short");
        }

        /// The director's own extras (live throws, the boost's balloons) are not the plan's street: they do not count as
        /// resolved planned hazards, so "the director resolved the plan" still holds.
        readonly HashSet<int> _extra = new HashSet<int>();
        public Hazard LastLive;
        void Uncount(Hazard h) { if (_extra.Remove(h.Id)) ResolvedHazards--; }
        readonly Queue<double> _shortT = new Queue<double>(); readonly Queue<int> _shortN = new Queue<int>();
        void CountShort(double now) { while (_shortT.Count > 0 && now >= _shortT.Peek() - 1e-9) { _shortT.Dequeue(); ResolvedHazards += _shortN.Dequeue(); } }

        bool LaneSafe(int lane, Hazard h)
        {
            foreach (var o in Hazards)
            {
                if (o == h || o.Resolved) continue;
                // runner study v3: a parked run's lane is fine for a warning shot (it lands on the roofs), but not the minibus's
                if (o.Type == HazType.Minibus && o.Lane == lane && Math.Abs(o.T - h.T) < 1.5) return false;
                if (Moves.Harmless(o.Type) || Math.Abs(o.T - h.T) >= FirstClear) continue;
                if (o.AllLanes || o.Lane != Runner.Lane) return false;
            }
            return true;
        }

        /// An extra slipper at the kid's lane while Mom is close, in a plain street only, with nothing else within a second
        /// of it in any lane: he always has the 1.3 s mark and two open lanes.
        void LiveThrow(double now)
        {
            if (!LiveThrowsOn || Finished || now < _liveAt || Gap >= LiveNear) return;
            if (!_firstThrow) return;   // her first slipper is always a planned warning shot (the street is busy now: she is close sooner)
            if (ActiveEvent != null || MomDown > 0 || MomStop > 0 || TetaStop > 0 || ExcuseLeft > 0 || Hiding || DadLeft > 0 || Stun > 0) return;
            if (Current == null || (Current.Kind != SectionKind.Straight && Current.Kind != SectionKind.Bend && Current.Kind != SectionKind.Courtyard && Current.Kind != SectionKind.Parking)) return;
            if (Level != null && Distance > Plan.QuietFrom - 80) return;
            double t = now + ShoutLead + LiveWarn + Mods.WarnLead + 0.05, m = Plan.Kin.Dist(t);
            if (!LiveClearAt(t, m)) { _liveAt = now + 0.3; return; }
            var live = new Hazard { Id = _nextId++, Type = HazType.Throw, Lane = Runner.Lane, T = t, At = m, Dist = (float)(m - Distance), Warn = LiveWarn, Lit = Blackout, Tag = "mom" };
            Hazards.Add(live); _extra.Add(live.Id); LastLive = live;
            LiveThrows++; Fire("live_throw");
            float close = Math.Max(0f, Math.Min(1f, (LiveNear - Gap) / LiveNear));
            _liveAt = now + LiveEvery - LiveEveryNear * close;
        }

        bool LiveClearAt(double t, double m)
        {
            var sec = Plan.SectionAtTime(t);
            if (sec != Current) return false;   // the same plain street all the way
            foreach (var o in Hazards)
            {
                if (o.Resolved) continue;
                // a parked run in the kid's own lane keeps the slipper off it (the street is full of them now: only his lane counts)
                if (o.Length > 0 && (o.Lane == Runner.Lane || o.AllLanes || o.Type == HazType.Minibus) && m > o.At - o.RampLen - 8 && m < o.At + o.Length + 6) return false;
                if (!Moves.Harmless(o.Type) && Math.Abs(o.T - t) < LiveClear) return false;
            }
            for (int i = _rowCur; i < Plan.Rows.Count && Plan.Rows[i].T < t + LiveClear; i++)
                if (Math.Abs(Plan.Rows[i].T - t) < LiveClear) return false;
            foreach (var e in Plan.Events) if (t > e.T0 - 1.5 && t < e.T1 + 1.5) return false;
            return true;
        }

        /// Far ahead of her: every other one of her plain street throws falls short (it never comes).
        bool SkipThrow(PlannedRow r)
        {
            if (!LiveThrowsOn || r.Tag != "mom" || Gap < LiveFar) return false;
            _farSkip = !_farSkip;
            if (!_farSkip) return false;
            ShortThrows++; Fire("throw_short");
            int n = 0;   // it falls short: the planned row is done with when it would have landed, as if it had
            if (r.AllLanes) n = 1; else foreach (var l in r.Row.Lanes) if (l.HasValue) n++;
            _shortT.Enqueue(r.T); _shortN.Enqueue(n);
            return true;
        }

        // ---------- the letter and the aunties come with the coins ----------
        void SpawnSpecial(PlannedPickup p)
        {
            var t = p.Special == "letter" ? HazType.Letter : HazType.Auntie;
            Hazards.Add(new Hazard { Id = _nextId++, Type = t, Lane = p.Lane, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout, Height = p.Y, Tag = p.Special });
        }

        /// The play study's own answers at a hazard's arrival. True when it is fully handled here.
        bool PlayResolve(Hazard h, bool inLane, bool magnet)
        {
            if (h.Type == HazType.Letter)
            {
                if (inLane || magnet) { h.Cleared = true; Letters++; Score += LetterScore; GainCoins(LetterCoins); Fire("letter"); }
                return true;
            }
            if (h.Type == HazType.Auntie && Grace > 0) { h.Cleared = true; return true; }   // just revived: she does not see him
            if (h.Type == HazType.Auntie)
            {   // a jump (a wave) right under her window and she keeps quiet and throws him coins; otherwise «هيّو هون!»
                if (inLane && Runner.Airborne && !Runner.Floating && !Runner.Hanging) { h.Cleared = true; AuntieWaves++; GainCoins(AuntieCoins); Score += AuntieScore; Fire("auntie_wave"); }
                else { AuntieShouts++; SpotterLeft = SpotterTime; Fire("auntie_shout"); }
                return true;
            }
            return false;
        }

        /// A slipper dodged: the chain grows (its multiplier shows from x2).
        void PlayDodge()
        {
            DodgeChain++; BestDodgeChain = Math.Max(BestDodgeChain, DodgeChain);
            if (DodgeChain >= 2) Fire("dodge_chain:" + Math.Min(DodgeChain, 5));
        }

        /// Any knock ends the chain.
        void BreakChain()
        {
            if (DodgeChain >= 2) Fire("dodge_chain_lost");
            DodgeChain = 0;
        }

        /// A cat passed cleanly: if the kid ate something in the last seconds it follows his smell back to Mom.
        void CatPassed()
        {
            if (_catFollow > 0 || Clock - _lastFoodAt > CatFoodWindow) return;
            _catFollow = CatFollowTime; CatFollows++;
            Fire("cat_follow");
        }

        /// The play study's own answer to a hit (after shields and the cast): true when it replaces the stumble.
        bool PlayHit(Hazard h)
        {
            if (h.Type == HazType.Throw && Cast.Weapon(h.Tag) == "pillow")
            {   // a pillow only knocks the wind out of him
                PillowHits++;
                Gap -= RunRules.HitGapLoss * HitLossMul * PillowSoft;
                Stun = .25f * Mods.StunMul;
                Fire("pillow_hit");
                if (Gap <= 0 && !Invulnerable) { Gap = 0; Caught = true; Fire("caught"); }
                return true;
            }
            return false;
        }

        void TetaHouseStart()
        {
            TetaStop = (float)EndlessPlanner.TetaHouseLength - 0.4f; TetaVisits++;
            Fire("teta_house");
        }
    }
}
