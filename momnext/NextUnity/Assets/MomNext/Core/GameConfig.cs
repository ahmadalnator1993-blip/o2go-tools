// One place for the numbers that balance the game: stage distances, speed and difficulty, coin goals and rewards, chest
// thresholds, vehicle prices and seconds, daily-task targets. The defaults below are the shipped values; Resources/
// GameConfig.json (read by the game at start through GameConfig.Load) can override any of them without touching code.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public static class GameConfig
    {
        // ---- campaign
        // runner study v3 (d): a stage is 600 m + 35 m per stage (+300 m on a showdown); it starts at 12 m/s + 0.45 per stage
        // and speeds up 0.20 m/s every second to its start + 6 m/s, never above 31 m/s
        public static int StageBaseMetres = 600, StageStepMetres = 35, BossExtraMetres = 300;
        public static float StageBaseSpeed = 12f, StageSpeedStep = .45f, HardSpeedBonus = 2.5f;
        public static float StageAccel = .2f, StageSpeedRise = 6f, SpeedCeiling = 31f;
        // endless (v3 d): three speed bands like Canabalt's tiered acceleration, 13 -> 18 -> 24 -> 30 m/s
        public static float EndlessStartSpeed = 13f, EndlessBand1 = 18f, EndlessAccel1 = .25f, EndlessBand2 = 24f, EndlessAccel2 = .12f;
        public static float EndlessTopSpeed = 30f, EndlessAccel3 = .05f;
        public static float StageBaseDifficulty = .16f, StageDifficultyStep = .025f, StageDifficultySpan = .32f, HardDifficultyBonus = .26f;
        public static int CoinGoalBase = 4;              // coin star: stage number + 4 (spec), raised by tuning only
        public static int FirstWinBase = 40, FirstWinStep = 10, WorldEndCoins = 100;
        public static float HardRewardMul = 2f;
        public static int ChestStars = 12, ChestCoins = 150;
        public static float ReviveShieldSeconds = 3f;
        // ---- vehicles (garage): price in coins; 0 = the free one
        public static readonly Dictionary<string, int> VehiclePrice = new Dictionary<string, int>
        {
            { "Skate", 0 }, { "Bike", 1500 }, { "Scooter", 2500 }, { "Roller", 3500 }, { "Cart", 5000 }, { "EScooter", 8000 },
        };
        public static float GarageRideSeconds = 7f;      // the equipped vehicle, once per run from the HUD button
        // ---- daily tasks
        public static int DailyTaskCoins = 60, WeeklyChallengeCoins = 300, AllDailyBonusGems = 2;

        public static int StageMetres(int id, bool hard)
            => StageBaseMetres + StageStepMetres * (id - 1) + (id % 6 == 0 ? BossExtraMetres : 0) + (hard ? 80 : 0);
        public static float StageSpeed(int id, bool hard) => StageBaseSpeed + StageSpeedStep * (id - 1) + (hard ? HardSpeedBonus : 0);
        /// The fastest a stage gets: its start speed plus StageSpeedRise, never above SpeedCeiling.
        public static float StageTopSpeed(float start) => Math.Min(SpeedCeiling, start + StageSpeedRise);
        public static float StageDifficulty(int id, bool hard, bool end)
        {
            float d = StageBaseDifficulty + StageDifficultyStep * (id - 1) + (hard ? HardDifficultyBonus : 0) + (end ? StageDifficultySpan : 0);
            return Math.Max(0, Math.Min(1, d));
        }
        public static int CoinGoal(int id) => id + CoinGoalBase;
        public static int FirstWinBonus(int id, bool hard) => (int)Math.Round((FirstWinBase + id * FirstWinStep) * (hard ? HardRewardMul : 1f));

        /// Reads overrides from JSON ({"StageBaseMetres": 380, "VehiclePrice": {"Bike": 1200}, ...}). Unknown keys and bad
        /// values are ignored; returns the number of values applied.
        public static int Load(string json)
        {
            if (string.IsNullOrEmpty(json)) return 0;
            Dictionary<string, object> d;
            try { d = MiniJson.Parse(json) as Dictionary<string, object>; } catch { return 0; }
            if (d == null) return 0;
            int n = 0;
            foreach (var kv in d)
            {
                if (kv.Key == "VehiclePrice" && kv.Value is Dictionary<string, object> vp)
                {
                    foreach (var v in vp) if (VehiclePrice.ContainsKey(v.Key) && TryNum(v.Value, out var p) && p >= 0) { VehiclePrice[v.Key] = (int)p; n++; }
                    continue;
                }
                if (!TryNum(kv.Value, out var x)) continue;
                var f = typeof(GameConfig).GetField(kv.Key);
                if (f == null || !f.IsStatic) continue;
                if (f.FieldType == typeof(int)) { f.SetValue(null, (int)Math.Round(x)); n++; }
                else if (f.FieldType == typeof(float)) { f.SetValue(null, (float)x); n++; }
            }
            return n;
        }

        static bool TryNum(object o, out double v)
        {
            v = 0;
            switch (o)
            {
                case double dd: v = dd; return true;
                case long l: v = l; return true;
                case int i: v = i; return true;
                case string s: return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            }
            return false;
        }
    }
}
