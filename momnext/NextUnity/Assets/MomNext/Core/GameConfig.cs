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
        public static int StageBaseMetres = 560, StageStepMetres = 40, BossExtraMetres = 200;
        public static float StageBaseSpeed = 13.5f, StageSpeedStep = .22f, HardSpeedBonus = 2.6f;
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
