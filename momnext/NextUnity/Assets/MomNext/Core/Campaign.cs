// The campaign: 30 stages in 5 worlds (Ahmad's spec, 17 Dec 2026). Every stage is a fixed, learnable street (its own seed),
// with its own name, look, music, events, set pieces, side cast, distance, finish line, goals and rewards. The sixth stage
// of each world is a showdown with a family member. Engine-free so every rule is tested in .NET (CampaignTests).
// Numbers come from GameConfig (Resources/GameConfig.json) so prices, distances and difficulty can be tuned without code.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    public sealed class StageDef
    {
        public int Id;                         // 1..30
        public int World => (Id - 1) / 6;      // 0..4
        public int InWorld => (Id - 1) % 6;    // 0..5
        public bool Boss => Id % 6 == 0;
        public string[] Names;                 // Ar, En, Es, Fr, Tr
        public EventKind[] Events;             // the breathing sections' events, in order (Storm = the slipper storm)
        public SectionKind[] Sets;             // the intense sections' set pieces, in order
        public int Light;                      // 0 morning, 1 day, 2 sunset, 3 night
        public bool Rain;
        public string Landmark;                // the side cast / prop that stands at the start and the finish
        public string Music;                   // Resources/Audio clip
        public string Name(Lang l) => Names[(int)l];

        public int Metres(bool hard) => GameConfig.StageMetres(Id, hard);
        public int CoinGoal => CampaignSave.StageGoal(Id);
        public int FirstWinBonus(bool hard) => CampaignSave.FirstWin(Id, hard);
        /// The boss stage (deep study #42) is a little faster and busier than the stages around it, Mom throws more
        /// (the busier street), the coin star asks more, the clean star allows one knock, and the first win pays double.
        public const float BossSpeedBonus = .6f, BossDifficultyBonus = .04f;
        public const int BossCoinBonus = 6, BossRewardMul = 2;
        public float StartSpeed(bool hard) => GameConfig.StageSpeed(Id, hard) + (Boss ? BossSpeedBonus : 0);
        public float D0(bool hard) => Math.Min(1f, GameConfig.StageDifficulty(Id, hard, false) + (Boss ? BossDifficultyBonus : 0));
        public float D1(bool hard) => Math.Min(1f, GameConfig.StageDifficulty(Id, hard, true) + (Boss ? BossDifficultyBonus : 0));
        /// The most knocks the clean star allows: none, one on a boss stage.
        public int CleanHits => CampaignSave.CleanHits(Id);
        /// The street's seed: the same street on every try (learnable); hard mode is a different street.
        public uint Seed(bool hard) => (hard ? 0xBADA5500u : 0xC1A70000u) + (uint)Id * 7919u;
        /// Hard mode looks different: the next time of day round, and the reddish sky (HaraGame tints it).
        public int LightFor(bool hard) => hard ? (Light + 2) % 4 : Light;
    }

    /// The rules a planner follows for one stage (EndlessPlanner.Stage).
    public sealed class StagePlan
    {
        public StageDef Def; public bool Hard;
        public int Metres; public float D0, D1;
        public StagePlan(StageDef d, bool hard) { Def = d; Hard = hard; Metres = d.Metres(hard); D0 = d.D0(hard); D1 = d.D1(hard); }
        /// No row or coin within this many metres of the finish line: the last stretch is the run-in to the finish arch.
        public const double RunIn = 22;
    }

    public static class CampaignBook
    {
        public const int Worlds = 5, PerWorld = 6, Count = 30;

        public static readonly string[][] WorldNames =
        {
            new[] { "الحارة", "The Neighbourhood", "El barrio", "Le quartier", "Mahalle" },
            new[] { "السوق", "The Market", "El mercado", "Le marché", "Çarşı" },
            new[] { "فوق المدينة", "Above the City", "Sobre la ciudad", "Au-dessus de la ville", "Şehrin Üstünde" },
            new[] { "ليالي العرس", "Wedding Nights", "Noches de boda", "Nuits de noces", "Düğün Geceleri" },
            new[] { "الهروب الكبير", "The Great Escape", "La gran fuga", "La grande évasion", "Büyük Kaçış" },
        };
        public static string WorldName(int w, Lang l) => WorldNames[w][(int)l];

        /// The exclusive reward for all 18 stars of a world (never needed to open the next world).
        public static readonly string[] WorldPrize = { "outfit_hara_hero", "ride_gold_bike", "ride_star_skate", "outfit_wedding", "ride_gold_scooter" };

        static EventKind E(string s) => (EventKind)Enum.Parse(typeof(EventKind), s);
        static SectionKind S(string s) => (SectionKind)Enum.Parse(typeof(SectionKind), s);

        // id; Ar|En|Es|Fr|Tr; events; set pieces; light; rain; landmark; music
        static readonly string[] Lines =
        {
            "01;الباب الأزرق|The Blue Door|La puerta azul|La porte bleue|Mavi Kapı;Cat,Hide;Straight,Bend;0;0;neighbor;run-music",
            "02;مخبز الصبح|Morning Bakery|La panadería del alba|La boulangerie du matin|Sabah Fırını;Chips,Fruit;Straight,Restaurant;0;0;kaak_seller;run-music",
            "03;زقاق القطط|Cat Alley|El callejón de los gatos|La ruelle aux chats|Kedi Sokağı;Cat,Sister,Cat;Bend,Clothesline;1;0;pet_cat;run-music",
            "04;حبال الغسيل|Washing Lines|Tendederos|Les cordes à linge|Çamaşır İpleri;Neighbour,Hide;Clothesline,Straight,Clothesline;1;0;neighbor;run-music",
            "05;جرس المدرسة|The School Bell|El timbre del cole|La cloche de l’école|Okul Zili;School,Football,School;Straight,Bend,Restaurant;0;0;football_kid2;run-music",
            "06;كمين الخالة|Auntie’s Ambush|La emboscada de la tía|L’embuscade de tata|Teyze Pususu;Aunt,Hide,Aunt,Storm;Straight,Clothesline,Bend;2;0;aunt;run-music",
            "07;سوق الخضرة|Vegetable Market|El mercado de verduras|Le marché aux légumes|Sebze Pazarı;Fruit,Chips;Straight,Restaurant;0;0;shopkeeper;run-music",
            "08;دكان البهارات|The Spice Shop|La tienda de especias|La boutique d’épices|Baharatçı Dükkânı;Uncle,Fruit,Neighbour;Restaurant,Bend;1;0;shopkeeper;run-music",
            "09;طلعة البطيخ|Watermelon Hill|La cuesta de las sandías|La montée des pastèques|Karpuz Yokuşu;Fruit,Fruit,Cat;Bend,Straight,Bend;1;0;shopkeeper;run-music",
            "10;زحمة التكاسي|Taxi Jam|Atasco de taxis|Bouchon de taxis|Taksi Trafiği;Dad,School,Chips;Straight,Bend,Straight;1;0;taxi_driver;run-music",
            "11;كعك وسمسم|Kaak and Sesame|Pan de sésamo|Galettes au sésame|Susamlı Halka;Chips,Teta,Fruit;Restaurant,Straight,Restaurant;2;0;kaak_seller;run-music",
            "12;إغلاق السوق|Market Closing|Cierre del mercado|Fermeture du marché|Pazar Kapanıyor;Uncle,Blackout,Fruit,Storm;Restaurant,Bend,Straight;2;0;uncle;run-music",
            "13;سطح الجيران|The Neighbours’ Roof|La azotea vecina|Le toit des voisins|Komşunun Damı;Neighbour,Cat;Rooftop,Straight;1;0;neighbor;run-music",
            "14;هوى الغروب|Sunset Breeze|Brisa del atardecer|Brise du couchant|Gün Batımı Rüzgârı;Aunt,Sister;Clothesline,Rooftop;2;0;neighbor;run-music",
            "15;مطر الشتا|Winter Rain|Lluvia de invierno|Pluie d’hiver|Kış Yağmuru;Rain,Cat,Rain;Bend,Rooftop,Straight;2;1;pet_dog;run-music",
            "16;برج الساعة|The Clock Tower|La torre del reloj|La tour de l’horloge|Saat Kulesi;Teta,Dad,Neighbour;Rooftop,Bend,Rooftop;3;0;grandpa;run-music",
            "17;سكة العجلات|Wheel Lane|El carril de ruedas|L’allée des roues|Tekerlek Yolu;School,Football,Chips;Straight,Bend,Restaurant;1;0;football_kid2;run-music",
            "18;قفزة القمر|Moon Jump|El salto lunar|Le saut de la lune|Ay Sıçrayışı;Blackout,Cat,Storm,Neighbour;Rooftop,Rooftop,Clothesline;3;0;neighbor;run-music",
            "19;ساحة العرس|Wedding Square|La plaza de la boda|La place des noces|Düğün Meydanı;Wedding,Chips;Straight,Restaurant;2;0;guest_woman1;run-music",
            "20;ممر الفوانيس|Lantern Passage|El pasaje de faroles|Le passage des lanternes|Fener Geçidi;Blackout,Wedding,Hide;Clothesline,Bend,Straight;3;0;guest_man1;run-music",
            "21;موكب العريس|The Groom’s Parade|El desfile del novio|Le cortège du marié|Damat Alayı;Wedding,Uncle,Wedding;Straight,Bend,Straight;3;0;guest_man2;run-music",
            "22;ليلة الحنة|Henna Night|La noche de henna|La nuit du henné|Kına Gecesi;Aunt,Wedding,Teta;Restaurant,Clothesline,Bend;3;0;guest_woman2;run-music",
            "23;دبكة الحارة|Neighbourhood Dabke|Dabke del barrio|La dabké du quartier|Mahalle Dabkesi;Wedding,Wedding,Football;Straight,Restaurant,Bend;3;0;guest_man1;run-music",
            "24;آخر المدعوين|The Last Guests|Los últimos invitados|Les derniers invités|Son Davetliler;Aunt,Uncle,Wedding,Storm;Bend,Clothesline,Restaurant,Straight;3;0;uncle;run-music",
            "25;سباق السكوتر|Scooter Race|Carrera de patinetes|Course de trottinettes|Scooter Yarışı;School,Chips,Football;Straight,Bend,Straight;0;0;football_kid2;run-music",
            "26;طريق البراميل|Barrel Road|El camino de barriles|La route des tonneaux|Varil Yolu;Fruit,Dad,Hide;Bend,Restaurant,Straight;1;0;shopkeeper;run-music",
            "27;شارع الكهرباء|Power Line Street|La calle de los cables|La rue électrique|Elektrik Sokağı;Blackout,Rain,Neighbour;Clothesline,Rooftop,Bend;3;1;neighbor;run-music",
            "28;عربة هاربة|Runaway Cart|El carrito desbocado|Le chariot fou|Kaçak Araba;Fruit,Chips,Uncle;Restaurant,Straight,Bend,Restaurant;2;0;shopkeeper;run-music",
            "29;مطاردة الأب|Dad’s Chase|La persecución de papá|La poursuite de papa|Babanın Takibi;Dad,Dad,Storm,Teta;Bend,Rooftop,Straight,Bend;2;0;dad;run-music",
            "30;آخر هروب|The Last Escape|La última fuga|La dernière évasion|Son Kaçış;Aunt,Uncle,Storm,Wedding,Dad,Storm;Rooftop,Clothesline,Restaurant,Bend,Rooftop;3;0;grandma;run-music",
        };

        public static readonly StageDef[] Stages = Build();

        static StageDef[] Build()
        {
            var a = new StageDef[Count];
            foreach (var line in Lines)
            {
                var p = line.Split(';');
                var d = new StageDef
                {
                    Id = int.Parse(p[0], CultureInfo.InvariantCulture),
                    Names = p[1].Split('|'),
                    Events = Array.ConvertAll(p[2].Split(','), E),
                    Sets = Array.ConvertAll(p[3].Split(','), S),
                    Light = int.Parse(p[4], CultureInfo.InvariantCulture),
                    Rain = p[5] == "1",
                    Landmark = p[6], Music = p[7],
                };
                if (d.Names.Length != 5) throw new FormatException(line);
                a[d.Id - 1] = d;
            }
            return a;
        }

        public static StageDef Get(int id) => id >= 1 && id <= Count ? Stages[id - 1] : null;
    }

    /// What one finished stage run paid and unlocked (shown on the result screen, in this order).
    public sealed class StageOutcome
    {
        public int Stage; public bool Hard, Won;
        public int StarsBefore, StarsNow, NewStars;     // bitmasks: 1 finish, 2 coin goal, 4 no hit
        public int FirstWinCoins;                        // the first win only (the world's end adds its 100)
        public bool OpenedNext;
        public int ChestReady = -1;                      // a world whose 12-star chest became ready to open
        public int PrizeReady = -1;                      // a world whose 18-star prize became ready
        public bool HardOpened;                          // the 30th stage was just won for the first time
        public bool NewBest;
        public static int Count(int mask) => (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
    }

    /// The campaign save: stars per goal (each goal kept on its own, never lost), first wins paid once, world chests and
    /// prizes claimed once, best coins and fewest hits per stage; normal and hard progress apart. Versioned text.
    public sealed class CampaignSave
    {
        public const int Version = 1;
        public readonly int[] Stars = new int[CampaignBook.Count], HardStars = new int[CampaignBook.Count];
        public readonly int[] BestCoins = new int[CampaignBook.Count], HardBestCoins = new int[CampaignBook.Count];
        public int ChestsClaimed, PrizesClaimed, HardChestsClaimed;   // bit per world
        public int Plays;

        int[] S(bool hard) => hard ? HardStars : Stars;

        public int StarsOf(int id, bool hard) => id >= 1 && id <= CampaignBook.Count ? S(hard)[id - 1] : 0;
        public int StarCount(int id, bool hard) => StageOutcome.Count(StarsOf(id, hard));
        public bool Won(int id, bool hard) => (StarsOf(id, hard) & 1) != 0;

        /// Stage 1 is open; winning a stage opens the next for good. Nothing else (no coins, no ads) is ever needed.
        public bool IsOpen(int id, bool hard)
        {
            if (id < 1 || id > CampaignBook.Count) return false;
            if (hard && !HardOpen) return false;
            return id == 1 || Won(id - 1, hard);
        }

        /// The furthest open stage (the one the map's hero stands on).
        public int Current(bool hard)
        {
            int id = 1;
            while (id < CampaignBook.Count && Won(id, hard)) id++;
            return id;
        }

        public bool HardOpen => Won(CampaignBook.Count, false);

        public int WorldStars(int w, bool hard)
        {
            int n = 0;
            for (int i = w * 6 + 1; i <= w * 6 + 6; i++) n += StarCount(i, hard);
            return n;
        }

        public int TotalStars(bool hard) { int n = 0; for (int w = 0; w < CampaignBook.Worlds; w++) n += WorldStars(w, hard); return n; }

        public bool ChestReady(int w, bool hard) => WorldStars(w, hard) >= GameConfig.ChestStars && ((hard ? HardChestsClaimed : ChestsClaimed) & (1 << w)) == 0;
        public bool ChestClaimed(int w, bool hard) => ((hard ? HardChestsClaimed : ChestsClaimed) & (1 << w)) != 0;
        public bool PrizeReady(int w) => WorldStars(w, false) >= 18 && (PrizesClaimed & (1 << w)) == 0;
        public bool PrizeClaimed(int w) => (PrizesClaimed & (1 << w)) != 0;

        /// Claims a ready chest once; returns its coins (0 when it isn't ready or was already claimed).
        public int ClaimChest(int w, bool hard)
        {
            if (!ChestReady(w, hard)) return 0;
            if (hard) HardChestsClaimed |= 1 << w; else ChestsClaimed |= 1 << w;
            return hard ? GameConfig.ChestCoins * 2 : GameConfig.ChestCoins;
        }

        /// Claims a ready world prize once; returns its id (CampaignBook.WorldPrize) or null.
        public string ClaimPrize(int w)
        {
            if (!PrizeReady(w)) return null;
            PrizesClaimed |= 1 << w;
            return CampaignBook.WorldPrize[w];
        }

        /// Records one finished stage run. Stars only ever add up; the first-win bonus is paid once per stage and mode.
        /// Coins picked up in the run are the caller's to bank (once per run, won or lost).
        public StageOutcome Record(int id, bool hard, bool won, int coins, int hits)
        {
            var o = new StageOutcome { Stage = id, Hard = hard, Won = won };
            if (!IsOpen(id, hard)) return o;   // a stage that isn't open (a broken save or a cheat) records nothing
            var s = S(hard); int i = id - 1;
            var best = hard ? HardBestCoins : BestCoins;
            bool hardBefore = HardOpen;
            int[] chestBefore = new int[CampaignBook.Worlds];
            for (int w = 0; w < CampaignBook.Worlds; w++) chestBefore[w] = WorldStars(w, hard);
            o.StarsBefore = s[i];
            Plays++;
            if (coins > best[i]) { o.NewBest = best[i] > 0 || won; best[i] = coins; }
            if (won)
            {
                int mask = 1 | (coins >= StageGoal(id) ? 2 : 0) | (hits <= CleanHits(id) ? 4 : 0);
                bool first = (s[i] & 1) == 0;
                s[i] |= mask;
                if (first)
                {
                    o.FirstWinCoins = FirstWin(id, hard) + (id % 6 == 0 ? GameConfig.WorldEndCoins * (hard ? 2 : 1) : 0);
                    o.OpenedNext = id < CampaignBook.Count;
                }
            }
            o.StarsNow = s[i]; o.NewStars = o.StarsNow & ~o.StarsBefore;
            int wd = (id - 1) / 6;
            if (chestBefore[wd] < GameConfig.ChestStars && ChestReady(wd, hard)) o.ChestReady = wd;
            if (!hard && chestBefore[wd] < 18 && PrizeReady(wd)) o.PrizeReady = wd;
            o.HardOpened = !hardBefore && HardOpen;
            return o;
        }

        public static int StageGoal(int id) => GameConfig.CoinGoal(id) + (id % 6 == 0 ? StageDef.BossCoinBonus : 0);
        public static int CleanHits(int id) => id % 6 == 0 ? 1 : 0;
        public static int FirstWin(int id, bool hard) => GameConfig.FirstWinBonus(id, hard) * (id % 6 == 0 ? StageDef.BossRewardMul : 1);

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append('v').Append(Version);
            sb.Append(";s=").Append(Join(Stars)).Append(";h=").Append(Join(HardStars));
            sb.Append(";b=").Append(Join(BestCoins)).Append(";hb=").Append(Join(HardBestCoins));
            sb.Append(";c=").Append(ChestsClaimed).Append(";hc=").Append(HardChestsClaimed).Append(";p=").Append(PrizesClaimed).Append(";n=").Append(Plays);
            return sb.ToString();
        }

        static string Join(int[] a)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i].ToString(CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        static void Read(string s, int[] into, int max)
        {
            var p = s.Split(',');
            for (int i = 0; i < into.Length && i < p.Length; i++)
                if (int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)) into[i] = Math.Max(0, Math.Min(max, v));
        }

        /// Reads a save; anything broken or unknown gives a fresh campaign (never an exception).
        public static CampaignSave Parse(string s)
        {
            var c = new CampaignSave();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("v")) return c;
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('='); if (eq <= 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n);
                switch (k)
                {
                    case "s": Read(v, c.Stars, 7); break;
                    case "h": Read(v, c.HardStars, 7); break;
                    case "b": Read(v, c.BestCoins, 100000); break;
                    case "hb": Read(v, c.HardBestCoins, 100000); break;
                    case "c": c.ChestsClaimed = n & 31; break;
                    case "hc": c.HardChestsClaimed = n & 31; break;
                    case "p": c.PrizesClaimed = n & 31; break;
                    case "n": c.Plays = Math.Max(0, n); break;
                }
            }
            // a gap in the chain (stage 5 won, stage 4 not) can only come from a broken save: keep the stars, the map still
            // opens stage by stage from the first unwon one
            return c;
        }
    }
}
