// The street's upper level (Ahmad, 18 Dec: "we can't just keep running on the ground... balloons that fly, the washing
// line to hang from, up onto things, jump, come down"): parked cars to run across, plank ramps, washing lines, balloons.
// Pure C#, no engine types: the shapes here are the rules, and the picture (ParkedCars.cs) is built to the same numbers.
using System;

namespace MomNext.Core
{
    public static class Upper
    {
        /// One parked car is CarLength metres long with CarGap between bumpers. The top along a car, from its front bumper:
        /// bonnet, windscreen up to the roof, roof, rear window down to the boot.
        public const float CarLength = 4.4f, CarGap = 0.5f, CarPeriod = CarLength + CarGap;
        public const float Bonnet = 0.82f, CarTop = 1.22f, Boot = 0.92f;
        public const float RampLen = 6f;          // the plank leaning on the first car's bonnet
        public const float LineHeight = 2.75f;    // the washing line, hands height when hanging
        public const float HangFeet = LineHeight - RunRules.LineReach;

        /// Height of the car tops at rel metres past the front bumper of a run of cars (rel < 0: on the plank, if any).
        public static float CarProfile(double rel, float rampLen)
        {
            if (rel < 0) return rampLen > 0 && rel >= -rampLen ? (float)(Bonnet * (rel + rampLen) / rampLen) : 0f;
            double u = rel % CarPeriod;
            if (u >= CarLength) return Bonnet;                              // over the gap between two cars: stride across
            if (u < 1.05) return Bonnet;
            if (u < 1.55) return Lerp(Bonnet, CarTop, (u - 1.05) / 0.5);    // up the windscreen
            if (u < 3.25) return CarTop;                                    // the roof
            if (u < 3.6) return Lerp(CarTop, Boot, (u - 3.25) / 0.35);      // down the rear window
            return Boot;
        }

        static float Lerp(float a, float b, double t) => (float)(a + (b - a) * Math.Max(0, Math.Min(1, t)));

        /// How many cars cover a run of this many metres (at least one).
        public static int Cars(float length) => Math.Max(1, (int)Math.Round((length + CarGap) / CarPeriod));
        /// The exact length of n cars bumper to bumper.
        public static float Length(int cars) => cars * CarPeriod - CarGap;
    }
}
