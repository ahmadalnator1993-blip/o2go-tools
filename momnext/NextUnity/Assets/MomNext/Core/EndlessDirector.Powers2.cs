// Worker rush5 on the endless director: the spring sandals' jump and the Eid balloons' flight (rules in PowersRush.cs), on the
// fixed tick so every frame rate and every replay gives the same run. EndlessDirector.cs only calls PowersRushTick once a
// tick (after the power's own clock, before the street's things are met) and asks PowerTime(kind, upgrades) at a pickup.
using System;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        /// How long a picked-up power lasts with the shop's upgrades: the sandals and the balloons have their own levels, the
        /// rest as before (the magnet makes the shawarma pull last longer).
        public static float PowerTime(PowerKind p, Upgrades u)
        {
            if (p == PowerKind.Spring) return SandalRules.Seconds(u.Spring);
            if (p == PowerKind.EidBalloon) return SkyRules.Seconds(u.Balloon);
            return PowerTime(p, u.Magnet);
        }

        // ---------- the spring sandals ----------
        /// Jumps taken in the sandals (the missions count them), and the sandal jump's landings (the picture's squash).
        public int SandalJumps, SandalLandings;
        int _jumpsSeen = -1; bool _sandalAir;

        // ---------- the Eid balloons ----------
        /// The flight: 0 none, 1 going up and along the sky, 2 coming down.
        public int SkyPhase;
        /// Seconds of the flight left (the descent included), how long the balloons waited for a clear stretch, and the flights.
        public float SkyLeft, SkyHeld; public int EidFlights, SkyCoins, SkyLandings;
        /// Flights start only in play: tests that compare a run with and without powers turn them off (a kid in the sky never
        /// meets the bumpers and puddles under him, so his lanes would differ from the walking kid's).
        public bool SkyFlightsOn = true;
        float _skyDownFrom, _skyDownT, _skyTotal, _skyY; int _skyHitsAt;
        public bool InSky => SkyPhase != 0;
        /// 0..1 of the flight still to go, for the ring on the screen.
        public float SkyFraction => SkyPhase == 0 || _skyTotal <= 0 ? 0 : Math.Min(1f, SkyLeft / _skyTotal);
        /// Hits taken during flights (always 0: the sky has nothing in it; tests read it).
        public int SkyHits;
        /// Ground the flights won back from Mom.
        public float SkyGapGained;

        /// Gives a power now, as if its box had been picked up (tests and the CI showcase). Off for equal-rules records: it is
        /// not recorded, so only call it where no replay must match.
        public void GivePower(PowerKind p)
        {
            if (p == PowerKind.None || Finished) return;
            if (Power != PowerKind.None) Fire("power_end:" + Power);
            Power = p; PowerLeft = PowerTime(p, Upg); PowersTaken++;
            Fire("power:" + p);
        }

        /// Once a tick, after the power's clock ran and before the street's things are met.
        void PowersRushTick(double now)
        {
            SandalTick();
            if (Power == PowerKind.EidBalloon && SkyPhase == 0 && Ride != RideKind.None && SkyFlightsOn) PowerLeft += Tick;   // the balloons wait for the ride to end
            else if (Power == PowerKind.EidBalloon && SkyPhase == 0 && PowerLeft > SkyRules.Descent && SkyFlightsOn) StartSky(now);
            if (Power == PowerKind.EidBalloon && !SkyFlightsOn) { Fire("power_end:" + Power); Power = PowerKind.None; PowerLeft = 0; }   // inert where flights are off
            if (SkyPhase != 0) SkyTick(now);
        }

        void SandalTick()
        {
            var r = Runner;
            bool on = Power == PowerKind.Spring && !Finished;
            if (on) r.JumpBoost = 1f;   // the sandals set the whole jump below; the old shoes' boost is not added on top
            if (_jumpsSeen < 0) _jumpsSeen = r.Jumps;
            bool tookOff = r.Jumps > _jumpsSeen && r.Airborne && !r.AirJumping && r.JumpT <= 2.5f * Tick;
            _jumpsSeen = r.Jumps;
            if (on && tookOff && SkyPhase == 0)
            {   // the take-off of this tick (from the street, a roof, a wall or a washing line) becomes a sandal jump
                r.Launch(SandalRules.Height, SandalRules.AirTime);
                SandalJumps++; _sandalAir = true; Fire("sandal_jump");
            }
            if (_sandalAir && !r.InAir) { _sandalAir = false; SandalLandings++; Fire("sandal_land"); }
            if (_sandalAir && (r.Hanging || r.WallRunning || r.Floating)) _sandalAir = false;
        }

        void StartSky(double now)
        {
            var r = Runner;
            _skyTotal = SkyLeft = Math.Max(SkyRules.Descent + .5f, PowerLeft);
            SkyHeld = 0; SkyPhase = 1; EidFlights++; Score += SkyRules.FlightScore; _skyHitsAt = Hits;
            r.Lift(SkyLeft);
            Grace = Math.Max(Grace, SkyRules.RiseGrace);
            // the sky lane: coins at the balloons' height, weaving across the lanes, until the descent
            float v = Math.Max(1f, Speed);
            double end = Distance + v * Math.Max(0, SkyLeft - SkyRules.Descent);
            int k = 0;
            for (double m = Distance + SkyRules.CoinLead; m < end; m += SkyRules.CoinGap, k++)
            {
                int lane = SkyRules.CoinLane(r.Lane, k);
                double t = now + (m - Distance) / v;
                Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Pickup, Lane = lane, T = t, At = m, Dist = (float)(m - Distance), Lit = Blackout, Height = RunRules.BalloonY });
                SkyCoins++;
            }
            Fire("sky_start");
        }

        void SkyTick(double now)
        {
            var r = Runner;
            if (Finished) { SkyPhase = 0; return; }
            float g0 = Gap; Gap = Math.Min(RunRules.MaxGap, Gap + SkyRules.GapPerSecond * Tick);   // Mom runs on below and falls behind
            SkyGapGained += Gap - g0;
            if (SkyPhase == 1)
            {
                SkyLeft -= Tick;
                if (Power == PowerKind.EidBalloon && PowerLeft > SkyLeft + .5f) { _skyTotal += PowerLeft - SkyLeft; SkyLeft = PowerLeft; }   // a second bunch on the way up: a longer flight
                r.FloatLeft = Math.Max(r.FloatLeft, .2f);   // the balloons hold on (a swipe down does not let them go)
                if (SkyLeft <= SkyRules.Descent)
                {
                    bool clear = !HurtAhead(r.Lane, now, SkyRules.Descent + SkyRules.LandSafe);
                    if (SkyRules.Commit(clear, SkyHeld))
                    {   // a clear stretch under him (or the balloons waited long enough): down he comes, gently
                        SkyPhase = 2; SkyLeft = SkyRules.Descent; _skyDownFrom = _skyY = r.Y; _skyDownT = 0;
                        r.FloatLeft = 0;
                        Grace = Math.Max(Grace, SkyRules.Descent + SkyRules.LandSafe);
                        Fire(clear ? "sky_down" : "sky_down_held");
                    }
                    else { SkyHeld += Tick; SkyLeft = SkyRules.Descent + Tick; _skyTotal += Tick; }   // wait for a clear stretch
                }
            }
            else
            {
                SkyLeft -= Tick; _skyDownT += Tick;
                if (!r.Airborne && !r.Hanging && !r.Floating && r.Y > r.Floor + .05f)
                {   // eased down to whatever is under him; a roof that ends under him never makes him drop faster than MaxDown
                    float want = SkyRules.DownY(_skyDownFrom, r.Floor, _skyDownT / SkyRules.Descent);
                    _skyY = r.Y = Math.Max(r.Floor, Math.Max(want, _skyY - SkyRules.MaxDown * Tick));
                }
                else _skyY = r.Y;
                if (SkyLeft <= 0 || !r.InAir)
                {
                    SkyPhase = 0; SkyLeft = 0; SkyLandings++;
                    SkyHits += Hits - _skyHitsAt;
                    if (Power == PowerKind.EidBalloon) { Fire("power_end:" + Power); Power = PowerKind.None; PowerLeft = 0; }
                    Fire("sky_land");
                    return;
                }
            }
            if (Power == PowerKind.EidBalloon) PowerLeft = Math.Max(Tick * 2, SkyLeft);   // the power's ring follows the flight
        }
    }
}
