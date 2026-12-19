// V3 heroes (reference/V3/Heroes.json, Claude-V3.txt): 9 boys (Fahd added 17 Dec) and 8 girls, each with one honest ability, and the ways to own
// them. Data-driven: Resources/Heroes.json is read through HeroCatalog.Load; the table below is the same data, kept so the core
// and its tests never depend on the engine. Nothing here touches a store, an ad network or the device.
// Unlock routes (any one is enough, ownership is permanent): lifetime eligible metres, coins (confirmed, atomic), completed
// rewarded ads (unique reward ids only), and for the six new boys a verified store purchase (sandbox only; never simulated).
// Progression never needs money or a network.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    public enum HeroStat
    {
        None, RunSpeed, JumpHeight, LaneDuration, ObstacleShield, RideDuration, RunCoins,
        WarningLead, StunDuration, PuddleImmunity, ExtraExcuses, NearMissScore, DoubleJump, Magnet, AirTime, StartBoost,
    }

    public sealed class HeroDef
    {
        public string Id, NameAr, NameEn, DescAr, DescEn, ProductId, Sheet;
        public bool Girl, Free;
        public HeroStat Stat; public float Value;
        public int LifetimeMetres, CoinCost, Rewarded, Gems;
        public bool HasMetres => LifetimeMetres > 0;
        public bool HasCoins => CoinCost > 0;
        public bool HasAds => Rewarded > 0;
        public bool HasPurchase => !string.IsNullOrEmpty(ProductId);
        public bool HasGems => Gems > 0;
        /// The cousins who change the world (play study #17): Nora the night owl runs at night, Daisy the rain lover in the rain.
        public string World => Id == "noor" ? "night" : Id == "dana" ? "rain" : "";
        public string Name(Lang l) => l == Lang.Ar ? NameAr : NameEn;   // Arabic names in Arabic, the English names in every other language
        public string Desc(Lang l) => l == Lang.Ar ? DescAr : l == Lang.En ? DescEn : UiText.Has("herodesc_" + Id, l) ? UiText.Get("herodesc_" + Id, l) : DescEn;
    }

    /// What a hero changes in a run. Neutral() is the classic kid; equal-rules runs (daily, challenge codes, ghosts of others)
    /// always use Neutral.
    public struct HeroMods
    {
        public const float StartBoostSeconds = 8f;   // Fahd's launch: the first seconds of a run only
        public float TimeScale, StartBoost, JumpHeightMul, AirMul, LaneMul, RideMul, CoinMul, WarnLead, StunMul, NearMissMul, DoubleJumpCooldown;
        /// Round v4 bars (HeroKit): speed wins the gap back faster, strength makes a knock cost less. 1 = the old classic kid.
        public float RegainMul, KnockMul;
        /// The once-per-run button power and the level it was used at (HeroKit).
        public HeroPower Button; public int Level;
        public int Shields, ExtraExcuses, MagnetLanes;
        public bool PuddleImmune;

        public static HeroMods Neutral => new HeroMods
        {
            TimeScale = 1, StartBoost = 1, JumpHeightMul = 1, AirMul = 1, LaneMul = 1, RideMul = 1, CoinMul = 1, StunMul = 1, NearMissMul = 1,
            RegainMul = 1, KnockMul = 1, Level = 1,
        };

        /// The hero at a level: the one ability (For(h)) plus the three bars and the button power of HeroKit. Null stays neutral.
        public static HeroMods For(HeroDef h, int level)
        {
            var m = For(h);
            if (h == null) return m;
            var p = HeroKit.Profile(h.Id); level = HeroKit.ClampLevel(level);
            m.Level = level; m.Button = p.Power;
            m.RegainMul = HeroKit.RegainMul(HeroKit.Pips(p.Speed, level));
            m.KnockMul = HeroKit.KnockMul(HeroKit.Pips(p.Strength, level));
            m.JumpHeightMul = Math.Min(1.4f, m.JumpHeightMul * HeroKit.JumpMul(HeroKit.Pips(p.Jump, level)));
            return m;
        }

        /// The three bars the select screen draws for a hero at a level, as fractions of a full bar (5 pips at level 1, the
        /// level growth shown on top up to 7.25).
        public static float[] Bars(HeroDef h, int level)
        {
            var p = HeroKit.Profile(h?.Id);
            float top = HeroKit.Pips(HeroKit.MaxPips, HeroKit.MaxLevel);
            return new[] { HeroKit.Pips(p.Speed, level) / top, HeroKit.Pips(p.Jump, level) / top, HeroKit.Pips(p.Strength, level) / top };
        }

        public static HeroMods For(HeroDef h)
        {
            var m = Neutral;
            if (h == null) return m;
            switch (h.Stat)
            {
                case HeroStat.RunSpeed: m.TimeScale = h.Value; break;
                case HeroStat.JumpHeight: m.JumpHeightMul = h.Value; break;
                case HeroStat.LaneDuration: m.LaneMul = h.Value; break;
                case HeroStat.ObstacleShield: m.Shields = (int)Math.Round(h.Value); break;
                case HeroStat.RideDuration: m.RideMul = h.Value; break;
                case HeroStat.RunCoins: m.CoinMul = h.Value; break;
                case HeroStat.WarningLead: m.WarnLead = h.Value; break;
                case HeroStat.StunDuration: m.StunMul = h.Value; break;
                case HeroStat.PuddleImmunity: m.PuddleImmune = h.Value > 0; break;
                case HeroStat.ExtraExcuses: m.ExtraExcuses = (int)Math.Round(h.Value); break;
                case HeroStat.NearMissScore: m.NearMissMul = h.Value; break;
                case HeroStat.DoubleJump: m.DoubleJumpCooldown = h.Value; break;
                case HeroStat.Magnet: m.MagnetLanes = (int)Math.Round(h.Value); break;
                case HeroStat.AirTime: m.AirMul = h.Value; break;
                case HeroStat.StartBoost: m.StartBoost = h.Value; break;
            }
            return m;
        }

        /// How fast the street goes at this moment of the run: the hero's pace, plus Fahd's launch in the first seconds.
        public float SpeedAt(double runSeconds) => TimeScale * (StartBoost > 0 && runSeconds < StartBoostSeconds ? StartBoost : 1f);

        /// The runner's own numbers (used by both the story and endless runners).
        public void ApplyTo(RunnerSim r)
        {
            r.JumpHeightM = RunRules.JumpHeight * JumpHeightMul;
            r.JumpTimeS = RunRules.JumpTime * AirMul;
            r.SlideTimeS = RunRules.SlideTime * AirMul;
            r.LaneTimeS = RunRules.LaneChangeTime * LaneMul;
            r.DoubleJumpCooldown = DoubleJumpCooldown;
        }

        /// Four honest stats for the select screen, as multipliers of the classic kid (1 = classic): speed, jump, agility, defence.
        public float[] Stats()
        {
            float jump = JumpHeightMul * (DoubleJumpCooldown > 0 ? RunnerSim.DoubleJumpPeakCap : 1f);
            float defence = (1f / Math.Max(.1f, StunMul)) * (1f + .5f * Shields);
            return new[] { TimeScale, jump, (1f / Math.Max(.1f, LaneMul)) * AirMul, defence };
        }
    }

    public static class HeroCatalog
    {
        public const string ClassicBoy = "classic_b", ClassicGirl = "classic_g";
        static List<HeroDef> _all = Builtin();

        public static IReadOnlyList<HeroDef> All => _all;
        /// Also takes a ghost's hero key ("tala@3", HeroKit.Key): the level part is ignored here.
        public static HeroDef Find(string id) { if (string.IsNullOrEmpty(id)) return null; id = HeroKit.IdOf(id); foreach (var h in _all) if (h.Id == id) return h; return null; }
        public static List<HeroDef> Of(bool girl) { var l = new List<HeroDef>(); foreach (var h in _all) if (h.Girl == girl) l.Add(h); return l; }

        static HeroDef D(string id, bool girl, string ar, string en, string dAr, string dEn, HeroStat s, float v, int m, int c, int ads, string pid, int gems = 0, bool free = false)
            => new HeroDef { Id = id, Girl = girl, NameAr = ar, NameEn = en, DescAr = dAr, DescEn = dEn, Stat = s, Value = v, LifetimeMetres = m, CoinCost = c, Rewarded = ads, ProductId = pid, Gems = gems, Free = free };

        static List<HeroDef> Builtin() => new List<HeroDef>
        {
            D(ClassicBoy, false, "الولد", "The boy", "الولد الأصلي، كل الطرق مفتوحة قدامه", "The original kid: every route is his", HeroStat.None, 0, 0, 0, 0, null, free: true),
            D("sami", false, "سامي", "Sam", "مغناطيس الكوينز بيوصل للمسرب اللي جنبه", "His coin magnet reaches the next lane", HeroStat.Magnet, 1, 0, 0, 0, null, gems: 30),
            D("zaid", false, "زيد", "Zack", "ركض أسرع ٧٪", "Run 7% faster", HeroStat.RunSpeed, 1.07f, 1000, 800, 3, "mom.hero.zaid"),
            D("laith", false, "ليث", "Leo", "قفزة أعلى ١٨٪", "Jump 18% higher", HeroStat.JumpHeight, 1.18f, 2500, 1200, 4, "mom.hero.laith"),
            D("karam", false, "كرم", "Kevin", "وقت تغيير المسرب أقل ٢٠٪", "Switch lanes in 20% less time", HeroStat.LaneDuration, .8f, 4500, 1600, 5, "mom.hero.karam"),
            D("fahd", false, "فهد", "Felix", "انطلاقة أسرع ١٥٪ بأول ٨ ثواني من كل جولة", "15% faster start for the first 8 seconds of every run", HeroStat.StartBoost, 1.15f, 6000, 1900, 5, null),
            D("omar", false, "عمر", "Oliver", "حماية من أول اصطدام بعائق", "Block the first obstacle hit", HeroStat.ObstacleShield, 1, 7500, 2200, 6, "mom.hero.omar"),
            D("rami", false, "رامي", "Ryan", "مدة الركوب أطول ٢٥٪", "Ride 25% longer", HeroStat.RideDuration, 1.25f, 11000, 2800, 7, "mom.hero.rami"),
            D("yazan", false, "يزن", "Jason", "كوينز الجولة أكثر ١٥٪", "Earn 15% more run coins", HeroStat.RunCoins, 1.15f, 16000, 3500, 8, "mom.hero.yazan"),
            D(ClassicGirl, true, "البنت", "The girl", "البنت الأصلية، كل الطرق مفتوحة قدامها", "The original girl: every route is hers", HeroStat.None, 0, 0, 0, 0, null, free: true),
            D("lulu", true, "لولو", "Lily", "وقت القفز والزحلقة أطول ٢٠٪", "Jumps and slides last 20% longer", HeroStat.AirTime, 1.2f, 0, 0, 0, null, gems: 30),
            D("noor", true, "نور", "Nora", "تنبيه قبل رمية الشبشب بنصف ثانية إضافية", "Half a second more slipper warning", HeroStat.WarningLead, .5f, 1000, 800, 3, null),
            D("salma", true, "سلمى", "Sally", "مدة التعثّر أقل ٣٠٪", "30% less stun time", HeroStat.StunDuration, .7f, 2500, 1200, 4, null),
            D("dana", true, "دانة", "Daisy", "ما بتتزحلق على برك المي", "Immune to puddle slips", HeroStat.PuddleImmunity, 1, 4500, 1600, 5, null),
            D("mira", true, "ميرا", "Mia", "عذر إضافي بكل جولة", "One extra excuse per run", HeroStat.ExtraExcuses, 1, 7500, 2200, 6, null),
            D("jana", true, "جنى", "Jenny", "ضعف نقاط التفادي بآخر لحظة", "Double near-miss points", HeroStat.NearMissScore, 2, 11000, 2800, 7, null),
            D("tala", true, "تالا", "Tina", "قفزة مزدوجة كل ١٥ ثانية", "A double jump every 15 seconds", HeroStat.DoubleJump, 15, 16000, 3500, 8, null),
        };

        /// Reads Heroes.json (version 3). Heroes it names replace the built-in values; ones it leaves out keep them.
        /// The classic kids, Sami and Lulu stay as built in (they are not in the file). Throws on a malformed file.
        public static void Load(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var list = Builtin();
            foreach (var o in (List<object>)root["heroes"])
            {
                var d = (Dictionary<string, object>)o;
                string id = (string)d["id"];
                var h = list.Find(x => x.Id == id);
                if (h == null) { h = new HeroDef { Id = id }; list.Add(h); }
                h.NameAr = S(d, "nameAr", h.NameAr); h.NameEn = S(d, "nameEn", h.NameEn);
                h.DescAr = S(d, "descriptionAr", h.DescAr); h.DescEn = S(d, "descriptionEn", h.DescEn);
                h.Sheet = S(d, "sheet", h.Sheet);
                h.Girl = S(d, "gender", h.Girl ? "g" : "b") == "g";
                h.Stat = StatFrom(S(d, "stat", ""), h.Stat);
                h.Value = F(d, "value", h.Value);
                h.LifetimeMetres = (int)F(d, "lifetimeMeters", h.LifetimeMetres);
                h.CoinCost = (int)F(d, "coinCost", h.CoinCost);
                h.Rewarded = (int)F(d, "rewardedCompletions", h.Rewarded);
                var methods = d.ContainsKey("unlockMethods") ? (List<object>)d["unlockMethods"] : null;
                bool buy = methods != null && methods.Contains("verifiedPurchase");
                h.ProductId = buy ? S(d, "proposedProductId", h.ProductId) : null;
            }
            _all = list;
        }

        public static void ResetToBuiltin() => _all = Builtin();

        static string S(Dictionary<string, object> d, string k, string def) => d.TryGetValue(k, out var v) && v is string s ? s : def;
        static float F(Dictionary<string, object> d, string k, float def) => d.TryGetValue(k, out var v) && v is double x ? (float)x : def;

        public static HeroStat StatFrom(string s, HeroStat def)
        {
            switch (s)
            {
                case "runSpeed": return HeroStat.RunSpeed;
                case "jumpHeight": return HeroStat.JumpHeight;
                case "laneDuration": return HeroStat.LaneDuration;
                case "obstacleShield": return HeroStat.ObstacleShield;
                case "rideDuration": return HeroStat.RideDuration;
                case "runCoins": return HeroStat.RunCoins;
                case "warningLeadSeconds": return HeroStat.WarningLead;
                case "stunDuration": return HeroStat.StunDuration;
                case "puddleImmunity": return HeroStat.PuddleImmunity;
                case "extraExcuses": return HeroStat.ExtraExcuses;
                case "nearMissScore": return HeroStat.NearMissScore;
                case "doubleJumpCooldownSeconds": return HeroStat.DoubleJump;
                case "startBoost": return HeroStat.StartBoost;
                default: return def;
            }
        }
    }

    public enum BuyResult { Ok, AlreadyOwned, NotConfirmed, NotEnough, NotForSale, Unknown, Duplicate, NotVerified }

    /// Who the player owns and wears, and the progress towards each free unlock. Saved with a version and a checksum.
    public sealed class HeroBook
    {
        public const int Version = 1;
        public const int RunMemory = 64;     // recent run ids kept so a re-sent result never counts twice

        public readonly HashSet<string> Owned = new HashSet<string> { HeroCatalog.ClassicBoy, HeroCatalog.ClassicGirl };
        public string EquippedBoy = HeroCatalog.ClassicBoy, EquippedGirl = HeroCatalog.ClassicGirl;
        public long LifetimeMetres;
        public int Gems;
        public bool LegacyMigrated;
        public readonly Dictionary<string, int> AdCount = new Dictionary<string, int>();
        public readonly HashSet<string> RewardIds = new HashSet<string>();
        public readonly HashSet<string> Transactions = new HashSet<string>();
        readonly List<string> _runIds = new List<string>();
        readonly Dictionary<string, int> _runMetres = new Dictionary<string, int>();

        public bool Owns(string id) => Owned.Contains(id);

        // ---------- round v4: levels 1..10 and the cards that pay for them ----------
        public readonly Dictionary<string, int> Levels = new Dictionary<string, int>();
        public readonly Dictionary<string, int> CardCount = new Dictionary<string, int>();
        public int Level(string id) => Levels.TryGetValue(id ?? "", out var n) ? HeroKit.ClampLevel(n) : 1;
        public int Cards(string id) => CardCount.TryGetValue(id ?? "", out var n) ? n : 0;
        /// The hero key a run with the equipped hero records (HeroKit.Key).
        public string KeyOf(string id) => HeroKit.Key(id, Level(id));

        /// Cards for a hero (a run with him, a prize box). Unknown heroes and non-positive counts are ignored.
        public bool AddCards(string id, int n)
        {
            if (n <= 0 || HeroCatalog.Find(id) == null) return false;
            id = HeroKit.IdOf(id);
            CardCount[id] = Cards(id) + n;
            return true;
        }

        public bool CanLevelUp(string id, EndlessProgress wallet)
        {
            int l = Level(id);
            return Owns(id) && l < HeroKit.MaxLevel && Cards(id) >= HeroKit.CardsToNext(l) && wallet != null && wallet.BankedCoins >= HeroKit.CoinsToNext(l);
        }

        /// One level up: owned hero, below 10, enough cards and coins, after the player confirmed. Takes both, all or nothing.
        public BuyResult LevelUp(string id, EndlessProgress wallet, bool confirmed)
        {
            var h = HeroCatalog.Find(id);
            if (h == null) return BuyResult.Unknown;
            if (!Owns(h.Id)) return BuyResult.NotForSale;
            int l = Level(h.Id);
            if (l >= HeroKit.MaxLevel) return BuyResult.AlreadyOwned;
            if (!confirmed) return BuyResult.NotConfirmed;
            int c = HeroKit.CardsToNext(l), coins = HeroKit.CoinsToNext(l);
            if (Cards(h.Id) < c || wallet == null || wallet.BankedCoins < coins) return BuyResult.NotEnough;
            CardCount[h.Id] = Cards(h.Id) - c; wallet.BankedCoins -= coins; Levels[h.Id] = l + 1;
            return BuyResult.Ok;
        }
        public string Equipped(bool girl) => girl ? EquippedGirl : EquippedBoy;
        public HeroDef EquippedDef(bool girl) => HeroCatalog.Find(Equipped(girl)) ?? HeroCatalog.Find(girl ? HeroCatalog.ClassicGirl : HeroCatalog.ClassicBoy);
        public int Ads(string id) => AdCount.TryGetValue(id, out var n) ? n : 0;
        public int RunCredited(string runId) => _runMetres.TryGetValue(runId, out var n) ? n : 0;

        public bool Equip(string id)
        {
            var h = HeroCatalog.Find(id);
            if (h == null || !Owns(id)) return false;
            if (h.Girl) EquippedGirl = id; else EquippedBoy = id;
            return true;
        }

        List<string> Unlock(HeroDef h, List<string> into)
        {
            if (h != null && Owned.Add(h.Id)) into.Add(h.Id);
            return into;
        }

        List<string> CheckMetres(List<string> into)
        {
            foreach (var h in HeroCatalog.All) if (h.HasMetres && !Owns(h.Id) && LifetimeMetres >= h.LifetimeMetres) Unlock(h, into);
            return into;
        }

        /// Credits a run's metres once. metresSoFar is the run's whole distance so far (send it again after a revive: only the
        /// new part counts). Training, previews, replays and ghosts are not eligible. Returns heroes this unlocked.
        public List<string> CreditRun(string runId, int metresSoFar, bool eligible)
        {
            var got = new List<string>();
            if (!eligible || string.IsNullOrEmpty(runId) || metresSoFar <= 0) return got;
            int before = RunCredited(runId);
            if (metresSoFar <= before) return got;
            if (!_runMetres.ContainsKey(runId)) { _runIds.Add(runId); if (_runIds.Count > RunMemory) { _runMetres.Remove(_runIds[0]); _runIds.RemoveAt(0); } }
            _runMetres[runId] = metresSoFar;
            LifetimeMetres += metresSoFar - before;
            return CheckMetres(got);
        }

        /// Coins: only after the player confirmed, and all or nothing.
        public BuyResult BuyWithCoins(string id, EndlessProgress wallet, bool confirmed)
        {
            var h = HeroCatalog.Find(id);
            if (h == null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (!h.HasCoins) return BuyResult.NotForSale;
            if (!confirmed) return BuyResult.NotConfirmed;
            if (wallet == null || wallet.BankedCoins < h.CoinCost) return BuyResult.NotEnough;
            wallet.BankedCoins -= h.CoinCost; Owned.Add(id);
            return BuyResult.Ok;
        }

        public BuyResult BuyWithGems(string id, bool confirmed)
        {
            var h = HeroCatalog.Find(id);
            if (h == null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (!h.HasGems) return BuyResult.NotForSale;
            if (!confirmed) return BuyResult.NotConfirmed;
            if (Gems < h.Gems) return BuyResult.NotEnough;
            Gems -= h.Gems; Owned.Add(id);
            return BuyResult.Ok;
        }

        /// A rewarded ad for this hero. Counts only when the ad reported a completed reward, once per reward id.
        public BuyResult CreditReward(string heroId, string rewardId, bool completed, List<string> unlocked = null)
        {
            var h = HeroCatalog.Find(heroId);
            if (h == null) return BuyResult.Unknown;
            if (Owns(heroId)) return BuyResult.AlreadyOwned;
            if (!h.HasAds) return BuyResult.NotForSale;
            if (!completed) return BuyResult.NotVerified;
            if (string.IsNullOrEmpty(rewardId) || !RewardIds.Add(rewardId)) return BuyResult.Duplicate;
            int n = Ads(heroId) + 1; AdCount[heroId] = n;
            if (n >= h.Rewarded) { Owned.Add(heroId); unlocked?.Add(heroId); }
            return BuyResult.Ok;
        }

        /// A store purchase, only after the store verified it. Only heroes with a product id; each transaction counts once.
        public BuyResult GrantPurchase(string heroId, string productId, string transactionId, bool verified)
        {
            var h = HeroCatalog.Find(heroId);
            if (h == null) return BuyResult.Unknown;
            if (!h.HasPurchase || productId != h.ProductId) return BuyResult.NotForSale;
            if (!verified) return BuyResult.NotVerified;
            if (string.IsNullOrEmpty(transactionId) || !Transactions.Add(transactionId)) return BuyResult.Duplicate;
            if (!Owned.Add(heroId)) return BuyResult.AlreadyOwned;
            return BuyResult.Ok;
        }

        /// Restore: the store lists the product ids it says the player owns (already verified by the store).
        public List<string> Restore(IEnumerable<string> ownedProductIds)
        {
            var got = new List<string>();
            foreach (var pid in ownedProductIds)
                foreach (var h in HeroCatalog.All)
                    if (h.HasPurchase && h.ProductId == pid) Unlock(h, got);
            return got;
        }

        /// The free unlock that is nearest by metres, or null when every metre unlock is owned.
        public HeroDef NextByMetres(out long remaining)
        {
            HeroDef best = null; remaining = 0;
            foreach (var h in HeroCatalog.All)
            {
                if (!h.HasMetres || Owns(h.Id)) continue;
                long r = h.LifetimeMetres - LifetimeMetres;
                if (best == null || r < remaining) { best = h; remaining = r; }
            }
            return best;
        }

        public string NextUnlockLine(Lang l)
        {
            var h = NextByMetres(out var r);
            if (h == null) return "";
            return UiText.Format("next_unlock", l, Math.Max(1, r), h.Name(l));
        }

        // ---------- legacy web save: ihrab_hero = {b:'', g:'', own:[]} ----------
        public bool MigrateLegacy(string legacyJson)
        {
            if (LegacyMigrated || string.IsNullOrEmpty(legacyJson)) return false;
            try
            {
                var d = MiniJson.Parse(legacyJson) as Dictionary<string, object>;
                if (d == null) return false;
                if (d.TryGetValue("own", out var own) && own is List<object> list)
                    foreach (var o in list) if (o is string id && HeroCatalog.Find(id) != null) Owned.Add(id);
                if (d.TryGetValue("b", out var b) && b is string bs && bs.Length > 0 && Owns(bs)) Equip(bs);
                if (d.TryGetValue("g", out var g) && g is string gs && gs.Length > 0 && Owns(gs)) Equip(gs);
            }
            catch (FormatException) { return false; }
            LegacyMigrated = true;
            return true;
        }

        // ---------- save ----------
        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("{\"v\":").Append(Version);
            Arr(sb, "own", Sorted(Owned));
            Str(sb, "eb", EquippedBoy); Str(sb, "eg", EquippedGirl);
            sb.Append(",\"m\":").Append(LifetimeMetres.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"gems\":").Append(Gems.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"leg\":").Append(LegacyMigrated ? 1 : 0);
            sb.Append(",\"ads\":{"); bool first = true;
            foreach (var k in Sorted(AdCount.Keys)) { if (!first) sb.Append(','); first = false; Q(sb, k).Append(':').Append(AdCount[k].ToString(CultureInfo.InvariantCulture)); }
            sb.Append('}');
            Arr(sb, "rw", Sorted(RewardIds)); Arr(sb, "tx", Sorted(Transactions));
            Map(sb, "lv", Levels); Map(sb, "cd", CardCount);
            sb.Append(",\"runs\":["); for (int i = 0; i < _runIds.Count; i++) { if (i > 0) sb.Append(','); sb.Append('['); Q(sb, _runIds[i]).Append(',').Append(_runMetres[_runIds[i]].ToString(CultureInfo.InvariantCulture)).Append(']'); }
            sb.Append(']');
            string body = sb.ToString();
            return body + ",\"sum\":" + Sum(body).ToString(CultureInfo.InvariantCulture) + "}";
        }

        /// Null when the text is not a valid, untampered save of a known version (the caller then tries the backup).
        public static HeroBook Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            int at = s.LastIndexOf(",\"sum\":", StringComparison.Ordinal);
            if (at < 0 || !s.EndsWith("}", StringComparison.Ordinal)) return null;
            if (!uint.TryParse(s.Substring(at + 7, s.Length - at - 8), NumberStyles.Integer, CultureInfo.InvariantCulture, out var sum) || sum != Sum(s.Substring(0, at))) return null;
            Dictionary<string, object> d;
            try { d = MiniJson.Parse(s) as Dictionary<string, object>; } catch (FormatException) { return null; }
            if (d == null || !(d.TryGetValue("v", out var v) && v is double ver) || (int)ver != Version) return null;
            var b = new HeroBook();
            foreach (var o in (List<object>)d["own"]) if (o is string id && HeroCatalog.Find(id) != null) b.Owned.Add(id);
            b.Equip((string)d["eb"]); b.Equip((string)d["eg"]);
            b.LifetimeMetres = (long)(double)d["m"]; b.Gems = (int)(double)d["gems"]; b.LegacyMigrated = (double)d["leg"] > 0;
            foreach (var kv in (Dictionary<string, object>)d["ads"]) b.AdCount[kv.Key] = (int)(double)kv.Value;
            foreach (var o in (List<object>)d["rw"]) b.RewardIds.Add((string)o);
            foreach (var o in (List<object>)d["tx"]) b.Transactions.Add((string)o);
            foreach (var o in (List<object>)d["runs"]) { var p = (List<object>)o; var id = (string)p[0]; b._runIds.Add(id); b._runMetres[id] = (int)(double)p[1]; }
            // round v4: levels and cards (older saves have neither and read as level 1 with no cards)
            if (d.TryGetValue("lv", out var lv) && lv is Dictionary<string, object> lvd)
                foreach (var kv in lvd) if (kv.Value is double x && HeroCatalog.Find(kv.Key) != null) b.Levels[kv.Key] = HeroKit.ClampLevel((int)x);
            if (d.TryGetValue("cd", out var cd) && cd is Dictionary<string, object> cdd)
                foreach (var kv in cdd) if (kv.Value is double x && x > 0 && HeroCatalog.Find(kv.Key) != null) b.CardCount[kv.Key] = (int)x;
            return b;
        }

        static List<string> Sorted(IEnumerable<string> s) { var l = new List<string>(s); l.Sort(StringComparer.Ordinal); return l; }
        static StringBuilder Q(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s ?? "") { if (c == '"' || c == '\\') sb.Append('\\'); if (c >= ' ') sb.Append(c); }
            return sb.Append('"');
        }
        static void Str(StringBuilder sb, string k, string v) { sb.Append(','); Q(sb, k).Append(':'); Q(sb, v); }
        static void Map(StringBuilder sb, string k, Dictionary<string, int> m)
        {
            sb.Append(','); Q(sb, k).Append(":{"); bool first = true;
            foreach (var key in Sorted(m.Keys)) { if (!first) sb.Append(','); first = false; Q(sb, key).Append(':').Append(m[key].ToString(CultureInfo.InvariantCulture)); }
            sb.Append('}');
        }
        static void Arr(StringBuilder sb, string k, List<string> l)
        {
            sb.Append(','); Q(sb, k).Append(":["); for (int i = 0; i < l.Count; i++) { if (i > 0) sb.Append(','); Q(sb, l[i]); } sb.Append(']');
        }
        static uint Sum(string s) { uint h = 2166136261u; foreach (char c in s) { h ^= c; h *= 16777619u; } return h; }
    }

    /// The key/value store the save lives in (PlayerPrefs on the device, a dictionary in the tests).
    public interface IKeyStore { string Get(string key); void Set(string key, string value); }

    /// Atomic-ish save with a last-known-good copy: write a temp key, read it back, keep the old good save as the backup,
    /// then replace the main key. Load falls back main -> backup -> temp -> fresh, and migrates the legacy web save once.
    public static class HeroSave
    {
        public const string Main = "momnext_heroes", Backup = "momnext_heroes_bak", Temp = "momnext_heroes_tmp", Legacy = "ihrab_hero";

        public static bool Save(IKeyStore kv, HeroBook b)
        {
            string s = b.Serialize();
            kv.Set(Temp, s);
            if (HeroBook.Parse(kv.Get(Temp)) == null) return false;
            var old = kv.Get(Main);
            if (HeroBook.Parse(old) != null) kv.Set(Backup, old);
            kv.Set(Main, s);
            return true;
        }

        public static HeroBook Load(IKeyStore kv, out string source)
        {
            var b = HeroBook.Parse(kv.Get(Main)); source = "main";
            if (b == null) { b = HeroBook.Parse(kv.Get(Backup)); source = "backup"; }
            if (b == null) { b = HeroBook.Parse(kv.Get(Temp)); source = "temp"; }
            if (b == null) { b = new HeroBook(); source = "new"; }
            if (b.MigrateLegacy(kv.Get(Legacy))) { source += "+legacy"; Save(kv, b); }
            return b;
        }
    }
}
