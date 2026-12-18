// Missions (Design/04-Roadmap.md step 1, "missions and rewards"): three goals at a time, each met inside one run and paid in
// coins. When one is met the next in a fixed, endless sequence takes its slot, so the same save always shows the same goals.
// Every goal is something a player can do on purpose; none asks for a hit, a loss or for spending.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public enum MissionKind { Metres, Coins, Combo, Powers, Mischief, Clean, Storms, Stage, Roofs, Lines, Balloons, Dodges }

    public sealed class Mission
    {
        public MissionKind Kind; public int Target, Reward, Index;
        public string Key => "mission_" + Kind;   // UiText: "{0}" is the target
    }

    /// What one finished run achieved, as the missions see it.
    public struct RunStats
    {
        public int Metres, Coins, BestCombo, Powers, Mischief, CleanMetres, Storms, Stage, Roofs, Lines, Balloons, Dodges;
        public static RunStats From(EndlessDirector e) => new RunStats
        {
            Metres = e.DistanceMetres, Coins = e.Coins, BestCombo = e.BestCombo, Powers = e.PowersTaken, Mischief = e.Mischief, CleanMetres = e.CleanMetres,
            Storms = e.StormsSurvived, Stage = e.Stage,
            Roofs = e.RoofRuns, Lines = e.Runner.Hangs, Balloons = e.Runner.Balloons, Dodges = e.SlipperDodges
        };
    }

    public sealed class MissionBook
    {
        public const int Version = 2, Slots = 3;   // 2: the upper-level and dodge goals joined the sequence
        // the upper level and the slipper dodges come in among the classic goals (deep study: missions that use the new moves)
        static readonly MissionKind[] Order = { MissionKind.Metres, MissionKind.Coins, MissionKind.Combo, MissionKind.Powers, MissionKind.Roofs, MissionKind.Mischief, MissionKind.Lines, MissionKind.Clean, MissionKind.Dodges, MissionKind.Storms, MissionKind.Balloons, MissionKind.Stage };
        public static int Kinds => Order.Length;

        public readonly int[] Active = new int[Slots];   // sequence indexes in the slots
        public int Next = Slots, Done;

        public MissionBook() { for (int i = 0; i < Slots; i++) Active[i] = i; }

        /// The mischief level (deep study: sets of three goals raise a lasting multiplier): one level for every three goals met.
        public int Level => Done / Slots;
        /// The level's score bonus for a run: 10% a level, up to double.
        public static float BonusFor(int level) => Math.Min(1f, 0.1f * Math.Max(0, level));
        /// Goals still to meet before the next level.
        public int ToNextLevel => Slots - Done % Slots;

        /// The i-th mission of the sequence: kinds rotate, every full round raises the bar a step.
        public static Mission At(int i)
        {
            var k = Order[i % Order.Length]; int tier = i / Order.Length;
            int target;
            switch (k)
            {
                case MissionKind.Metres: target = 300 + tier * 250; break;
                case MissionKind.Coins: target = 15 + tier * 10; break;
                case MissionKind.Combo: target = 10 + tier * 5; break;
                case MissionKind.Powers: target = 1 + tier; break;
                case MissionKind.Mischief: target = 1 + tier; break;
                case MissionKind.Storms: target = 1 + tier; break;
                case MissionKind.Stage: target = 1 + tier; break;
                case MissionKind.Roofs: target = 2 + tier * 2; break;
                case MissionKind.Lines: target = 1 + tier; break;
                case MissionKind.Balloons: target = 1 + tier; break;
                case MissionKind.Dodges: target = 2 + tier * 2; break;
                default: target = 150 + tier * 150; break;   // Clean: metres in a row without a hit
            }
            return new Mission { Kind = k, Target = target, Reward = 40 + tier * 20, Index = i };
        }

        public Mission Slot(int s) => At(Active[s]);

        public static int Value(MissionKind k, RunStats r)
        {
            switch (k)
            {
                case MissionKind.Metres: return r.Metres;
                case MissionKind.Coins: return r.Coins;
                case MissionKind.Combo: return r.BestCombo;
                case MissionKind.Powers: return r.Powers;
                case MissionKind.Mischief: return r.Mischief;
                case MissionKind.Storms: return r.Storms;
                case MissionKind.Stage: return r.Stage;
                case MissionKind.Roofs: return r.Roofs;
                case MissionKind.Lines: return r.Lines;
                case MissionKind.Balloons: return r.Balloons;
                case MissionKind.Dodges: return r.Dodges;
                default: return r.CleanMetres;
            }
        }

        /// Checks a finished run against the three goals; met ones pay their coins into the wallet and are replaced.
        public List<Mission> Apply(RunStats r, EndlessProgress wallet)
        {
            var met = new List<Mission>();
            for (int s = 0; s < Slots; s++)
            {
                var m = Slot(s);
                if (Value(m.Kind, r) < m.Target) continue;
                met.Add(m); wallet.BankedCoins += m.Reward; Done++; Active[s] = Next++;
            }
            return met;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "m{0};{1},{2},{3};{4};{5}", Version, Active[0], Active[1], Active[2], Next, Done);

        public static MissionBook Parse(string s)
        {
            var b = new MissionBook();
            if (string.IsNullOrEmpty(s)) return b;
            var p = s.Split(';');
            if (p.Length != 4 || p[0] != "m" + Version) return b;
            var a = p[1].Split(',');
            if (a.Length != Slots) return b;
            var act = new int[Slots];
            for (int i = 0; i < Slots; i++) if (!int.TryParse(a[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out act[i]) || act[i] < 0) return b;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var next) || !int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var done)) return b;
            Array.Copy(act, b.Active, Slots); b.Next = Math.Max(next, Slots); b.Done = Math.Max(0, done);
            return b;
        }
    }
}
