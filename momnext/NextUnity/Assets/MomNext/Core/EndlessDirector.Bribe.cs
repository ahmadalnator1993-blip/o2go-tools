// Round v5 (rush2, Ahmad 19 Dec): «كعكة للماما», a bribe for Mom. Now and then a short trail of golden ka'ek rings (the
// sesame bread ring from the corner cart) lies on the street. The kid keeps up to three; a tap on the small round button beside
// the chase bar tosses one back over his shoulder: Mom stops to catch it and munch (KaakTime seconds, through MomStop, so
// her slippers and shouts stop like any stop) and the gap grows by KaakGap at once, never past RunRules.MaxGap.
//
// The rings are never placed on their own: a ka'ek takes the place of a coin the planner already laid, so every fairness
// rule for pickups holds for it too (a coin trail never sits on a row, under a parked run or too close to a hazard), and on
// top of that no ka'ek is laid right before something that hurts (Street.BonusClear, the rule of the bonus props). Every
// decision reads the run's own seed and state, so 30/60/120 Hz frames, ghosts and replays give the same run.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        /// The hazard tag of a golden ka'ek ring (a HazType.Pickup), and the HUD's / view's name for it.
        public const string KaakTag = "kaak_gold";
        /// Most rings the kid can hold; rings in one trail; seconds Mom stops to munch; metres she drops back at once.
        public const int KaakMax = 3, KaakTrail = 3;
        public const float KaakTime = 1.2f, KaakGap = 8f;
        /// Mom this close (metres) is "danger": the bribe button pulses and the chase bar shakes.
        public const float KaakDangerGap = 25f;
        /// When trails come: the first not before KaakFrom seconds, then one every KaakEvery + up to KaakJitter seconds.
        public const double KaakFrom = 18, KaakEvery = 26, KaakJitter = 18;
        /// Two rings of one trail are never further apart than this (seconds); a trail that can't go on just ends.
        public const double KaakLink = 0.8;
        /// A ring picked up with all three slots full is eaten on the spot: a little score.
        public const int KaakFullScore = 40;

        /// Off for Play as Mom and for tests that study the plain street.
        public bool KaakOn = true;
        /// Rings held now (0..KaakMax); seconds left of Mom's munch (0 when she isn't eating one).
        public int KaakHeld; public float KaakLeft;
        /// Counted for the missions and the stats: rings tossed to Mom, rings picked up, trails laid, rings eaten when full.
        public int KaakBribes, KaakTaken, KaakTrails, KaakEatenFull;
        public float KaakFraction => KaakLeft <= 0 ? 0 : Math.Min(1f, KaakLeft / KaakTime);

        bool _kaakPending; int _kaakSeen, _kaakRun, _kaakLane = -1; double _kaakLastT, _kaakNext = -1;
        Rng _kaakRng;
        Rng KaakRng => _kaakRng ??= new Rng(Plan.Seed ^ 0x6AA6Eu);

        /// Mom is really running after him: not stopped (a chat, Teta, a ka'ek), not on the ground, not hiding from him, not in
        /// the alley or standing ahead, not left behind by Dad's pickup or Dad's hand, not while he rides, not after the run.
        public bool MomChasing => !Finished && ChaseOn && MomStop <= 0 && MomDown <= 0 && TetaStop <= 0 && ExcuseLeft <= 0 && !Hiding
            && AlleyPhase == 0 && PickupPhase != 3 && DadLeft <= 0 && Ride == RideKind.None;

        /// A ring can be tossed now (the button lights up).
        public bool CanBribe => KaakOn && KaakHeld > 0 && KaakLeft <= 0 && MomChasing;

        /// Mom is close: the button pulses when a ring can be tossed, the chase bar shakes.
        public bool KaakDanger => !Finished && Gap < KaakDangerGap;

        /// The button: handled on the next tick, recorded like any input so ghosts and replays repeat it.
        void BribeInput()
        {
            _kaakPending = true; Recording?.Add(Ticks, Act.Kaak);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, Act.Kaak));
        }

        /// Once per tick, after the coins in view were laid: the tap, the munch, and ka'ek in place of some new coins.
        void BribeTick(double now)
        {
            if (KaakLeft > 0 && (KaakLeft -= Tick) <= 0) { KaakLeft = 0; Fire("bribe_end"); }   // first, so it ends on MomStop's tick
            if (_kaakPending)
            {
                _kaakPending = false;
                if (CanBribe)
                {
                    KaakHeld--; KaakBribes++; KaakLeft = KaakTime;
                    MomStop = Math.Max(MomStop, KaakTime);   // she stops to catch it: no slippers, no shouts, the usual stop
                    Gap = Math.Min(RunRules.MaxGap, Gap + KaakGap);
                    Fire("bribe:" + KaakHeld);
                }
            }
            KaakLay(now);
        }

        /// Turns a few of the coins that just came into view into golden ka'ek rings.
        void KaakLay(double now)
        {
            if (_kaakNext < 0) _kaakNext = KaakFrom + KaakRng.Value() * KaakJitter * .5;
            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Id <= _kaakSeen) continue;
                _kaakSeen = h.Id;
                if (h.Type != HazType.Pickup || h.Resolved || !string.IsNullOrEmpty(h.Tag) || !KaakOn || !ChaseOn) continue;
                bool ground = h.Height <= .2f;
                bool token = ActiveSeason != Season.None && Seasons.IsToken(h.Id);   // the season's tokens stay coins
                if (_kaakRun > 0)
                {
                    if (h.T - _kaakLastT > KaakLink) { _kaakRun = 0; }   // that trail is over
                    else if (h.Lane != _kaakLane) continue;              // a coin in another lane beside the trail
                    else
                    {
                        if (token) continue;   // the trail goes on past it
                        if (!ground || HurtAhead(h.Lane, h.T, Street.BonusClear)) { _kaakRun = 0; continue; }
                        MakeKaak(h); _kaakRun--; _kaakLastT = h.T;
                        continue;
                    }
                }
                if (h.T < _kaakNext || token || !ground || KaakHeld >= KaakMax || Level != null && h.At > Level.Metres - 40) continue;
                if (HurtAhead(h.Lane, h.T, Street.BonusClear) || !TrailAhead(h)) continue;
                MakeKaak(h); KaakTrails++;
                _kaakRun = KaakTrail - 1; _kaakLane = h.Lane; _kaakLastT = h.T;
                _kaakNext = h.T + KaakEvery + KaakRng.Value() * KaakJitter;
            }
        }

        void MakeKaak(Hazard h) => h.Tag = KaakTag;

        /// A trail starts only on a coin with two more plain street coins right behind it in its lane, each with nothing that
        /// hurts right after it, so the trail is three rings (the plan holds the coins still to come into view).
        bool TrailAhead(Hazard h)
        {
            var list = Plan.Pickups; int i = Math.Max(0, _pickCur - 1);
            while (i > 0 && list[i].T > h.T - 1e-9) i--;
            for (; i < list.Count; i++) if (list[i].Lane == h.Lane && Math.Abs(list[i].T - h.T) < 1e-9 && list[i].Food == null && list[i].Special == null) break;
            if (i >= list.Count) return false;
            double last = h.T; int need = KaakTrail - 1;
            for (int j = i + 1; j < list.Count && need > 0; j++)
            {
                var p = list[j];
                if (p.T - last > KaakLink) break;
                if (p.Lane != h.Lane || p.Food != null || p.Special != null) continue;
                if (p.Y > .2f || HurtAhead(p.Lane, p.T, Street.BonusClear)) return false;
                need--; last = p.T;
            }
            return need == 0;
        }

        /// The ring reached the kid's spot: picked up (like a coin: in his lane, pulled by a magnet or on a ride), or missed.
        /// True when the hazard was a ring (it never pays a coin).
        bool BribeResolve(Hazard h, bool inLane, bool magnet)
        {
            if (h.Type != HazType.Pickup || h.Tag != KaakTag) return false;
            bool level = Runner.FeetY < 2.2f;
            bool ride = Ride != RideKind.None && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 2.9f;
            if (magnet || (level && (inLane || ride))) TakeKaak();
            return true;
        }

        void TakeKaak()
        {
            if (KaakHeld < KaakMax) { KaakHeld++; KaakTaken++; Fire("kaak:" + KaakHeld); }
            else { KaakEatenFull++; Score += KaakFullScore; Fire("kaak_full"); }
        }

        // ---------- for tests and the capture ----------
        /// Gives the kid rings at once (tests, the showcase capture).
        public void GiveKaakForTest(int n) { KaakHeld = Math.Max(0, Math.Min(KaakMax, KaakHeld + n)); }
        /// A ring picked up now, as if one reached him in his lane (tests).
        public void PickKaakForTest() => TakeKaak();
    }
}
