// Powers (Design/04-Roadmap.md step 2): grandma protection, phone distraction, shawarma sprint, flying carpet, backpack shield,
// soap slide and cat diversion. Every power only helps: none changes the speed curve, the lanes or the planned street, so the
// fairness proof of the street (Sections.cs, Fairness.cs) still holds with or without them.
using System;

namespace MomNext.Core
{
    public enum PowerKind { None, Grandma, Phone, Shawarma, Carpet, Backpack, Soap, Cat, Spring, EidBalloon }

    public static class Powers
    {
        /// Seconds each power lasts. Backpack and cat wait for the hit or the throw they stop, up to this long.
        public static float Duration(PowerKind p)
        {
            switch (p)
            {
                case PowerKind.Grandma: return 8f;    // hits don't close the gap: grandma stands between the kid and Mom
                case PowerKind.Phone: return 4f;      // Mom stops for a phone call: the gap opens 4 m a second
                case PowerKind.Shawarma: return 6f;   // double score and every coin flies to the kid
                case PowerKind.Carpet: return 5f;     // rides over everything; coins in all three lanes
                case PowerKind.Backpack: return 25f;  // absorbs the next hit
                case PowerKind.Soap: return 5f;       // slides under rugs and laundry and through boxes without a move
                case PowerKind.Cat: return 20f;       // the next slipper is chased off by a cat
                case PowerKind.Spring: return 10f;    // the spring sandals: every jump goes way up, over a bus roof (Core/PowersRush.cs)
                case PowerKind.EidBalloon: return 5f; // the Eid balloons: up over the rooftops along a sky lane of coins (PowersRush.cs)
            }
            return 0;
        }

        public static readonly PowerKind[] All = { PowerKind.Grandma, PowerKind.Phone, PowerKind.Shawarma, PowerKind.Carpet, PowerKind.Backpack, PowerKind.Soap, PowerKind.Cat, PowerKind.Spring, PowerKind.EidBalloon };

        /// Which coin pickups become a power box: one every 24 to 36 coins, the kind from a bag so the same one never repeats.
        public sealed class Dealer
        {
            readonly Rng _rng; int _until; readonly PowerKind[] _bag = (PowerKind[])All.Clone(); int _bagPos = 99; PowerKind _last;
            public Dealer(uint seed) { _rng = new Rng(seed ^ 0x5EEDu); _until = 8 + _rng.Range(0, 6); }

            int _mis = 9;
            static readonly string[] Kinds = { "football", "splash", "doorbell" };
            /// Called once per planned coin after Next(); every 15 to 25 coins an optional mischief on the other outside lane.
            public string Mischief()
            {
                if (--_mis > 0) return null;
                _mis = 15 + _rng.Range(0, 11);
                return Kinds[_rng.Range(0, Kinds.Length)];
            }

            /// Called once per planned coin; returns the power that rides on it, or None.
            public PowerKind Next()
            {
                if (--_until > 0) return PowerKind.None;
                _until = 24 + _rng.Range(0, 13);
                if (_bagPos >= _bag.Length)
                {
                    for (int i = _bag.Length - 1; i > 0; i--) { int j = _rng.Range(0, i + 1); var t = _bag[i]; _bag[i] = _bag[j]; _bag[j] = t; }
                    if (_bag[0] == _last) { var t = _bag[0]; _bag[0] = _bag[_bag.Length - 1]; _bag[_bag.Length - 1] = t; }
                    _bagPos = 0;
                }
                return _last = _bag[_bagPos++];
            }
        }
    }
}

namespace MomNext.Core
{
    /// V3 rides (reference/V3 Vehicles sheet): picked up like a power. While riding Mom falls behind, coins from the next lane
    /// fly in, and the first knock ends the ride with a small loss instead of a full hit. Rami rides 25% longer.
    public enum RideKind { None, Bike, Scooter, EScooter, Skate, Roller, Cart }

    public static class Rides
    {
        public const float GapPerSecond = 2.5f;
        public static readonly RideKind[] All = { RideKind.Bike, RideKind.Scooter, RideKind.EScooter, RideKind.Skate, RideKind.Roller, RideKind.Cart };

        public static float Seconds(RideKind k)
        {
            switch (k)
            {
                case RideKind.Bike: return 8; case RideKind.Scooter: return 7; case RideKind.EScooter: return 8;
                case RideKind.Skate: return 5; case RideKind.Roller: return 6; case RideKind.Cart: return 6;
                default: return 0;
            }
        }

        /// One value dealt per planned coin; about one coin in forty carries a ride.
        public static RideKind Deal(uint x) => x % 40u == 7u ? All[(x >> 20) % (uint)All.Length] : RideKind.None;
    }
}
