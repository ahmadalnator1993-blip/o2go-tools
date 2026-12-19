// The chase cast from the web game (android/runfrommom index.html) in engine-free rules: food, weapons, pets, the shop
// upgrades, and the voice-line table shown in the speech bubble. EndlessDirector.Cast.cs applies them to a run.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public enum PetKind { None, Cat, Dog }

    public static class Cast
    {
        /// Food on the street: id and points (web PKP, plus falafel and knafeh). Coins = points / FoodCoinDiv.
        public static readonly string[] Foods = { "kaak", "shawarma", "chips", "sandwich", "juice", "bottle", "falafel", "knafeh" };
        static readonly int[] FoodPts = { 15, 25, 30, 30, 20, 20, 20, 35 };
        /// What the tattletale sister takes to keep quiet (everything but the noisy chips).
        public static readonly string[] Bribes = { "kaak", "shawarma", "sandwich", "juice", "bottle", "falafel", "knafeh" };
        /// The web game gives coins equal to the points; here coins come one per street coin, so food pays a fifth of that.
        public const int FoodCoinDiv = 5;

        /// What Mom throws instead of the slipper now and then after 25 s (tag "mom:spoon" and so on).
        public static readonly string[] Weapons = { "spoon", "pot", "broom" };
        /// Mom's arsenal as the run goes on (play study #25, tag "mom:double" and so on; "mom:double:new" the first time):
        /// two slippers at once, the boomerang slipper that curves into the next lane, the wooden spoons, the pillow.
        public static readonly string[] Arsenal = { "double", "boomerang", "spoon", "pillow" };

        public const int CatPrice = 1800, DogPrice = 2200;
        public const string PetKey = "momnext_pet";              // "cat" / "dog" / "" (set by the shop)
        public const string PetOwnedKeyPrefix = "momnext_pet_";  // + "cat" / "dog": 1 when owned

        public static int FoodPoints(string id)
        {
            int i = Array.IndexOf(Foods, id);
            return i < 0 ? 0 : FoodPts[i];
        }

        public static bool IsFood(string id) => Array.IndexOf(Foods, id) >= 0;

        public static PetKind ParsePet(string s)
            => s == "cat" ? PetKind.Cat : s == "dog" ? PetKind.Dog : PetKind.None;

        public static string PetId(PetKind p) => p == PetKind.Cat ? "cat" : p == PetKind.Dog ? "dog" : "";

        /// Who threw a Throw hazard, from its tag: "mom", "aunt", "uncle", "sandal" (Teta). "street" counts as Mom.
        public static string Thrower(string tag)
        {
            if (string.IsNullOrEmpty(tag) || tag == "street") return "mom";
            int c = tag.IndexOf(':');
            return c < 0 ? tag : tag.Substring(0, c);
        }

        /// What flies: "slipper", "spoon", "pot", "broom", "sandal", or one of the Arsenal.
        public static string Weapon(string tag)
        {
            if (tag == "sandal") return "sandal";
            int c = tag == null ? -1 : tag.IndexOf(':');
            if (c < 0) return "slipper";
            int e = tag.IndexOf(':', c + 1);
            return e < 0 ? tag.Substring(c + 1) : tag.Substring(c + 1, e - c - 1);
        }

        /// True for the throw that brings a weapon out for the first time in a run ("mom:boomerang:new").
        public static bool IsNewWeapon(string tag) => tag != null && tag.EndsWith(":new", StringComparison.Ordinal);

        /// The thing seen flying for a throw: the double and the boomerang are slippers, the rest fly as themselves.
        public static string Projectile(string tag)
        {
            string w = Weapon(tag);
            return w == "double" || w == "boomerang" ? "slipper" : w;
        }
    }

    /// The shop's six upgrades, 0..5 each (PlayerPrefs momnext_up_*). Values follow the web game's UPC table.
    public struct Upgrades
    {
        public int Magnet, Pillow, Ride, Excuse, Food, Dad;
        /// The spring sandals' and the Eid balloon's time (Core/PowersRush.cs UpgradeTimes), levels 0..5 like the rest.
        public int Spring, Balloon;
        public static readonly string[] Ids = { "magnet", "pillow", "ride", "excuse", "food", "dad", "spring", "balloon" };
        public const string KeyPrefix = "momnext_up_";
        public const int Max = 5;

        public int this[int i]
        {
            get { switch (i) { case 0: return Magnet; case 1: return Pillow; case 2: return Ride; case 3: return Excuse; case 4: return Food; case 6: return Spring; case 7: return Balloon; default: return Dad; } }
            set
            {
                int v = Math.Max(0, Math.Min(Max, value));
                switch (i) { case 0: Magnet = v; break; case 1: Pillow = v; break; case 2: Ride = v; break; case 3: Excuse = v; break; case 4: Food = v; break; case 6: Spring = v; break; case 7: Balloon = v; break; default: Dad = v; break; }
            }
        }

        /// Food magnet: how far sideways (metres) food is pulled in. Lanes are 1.9 m apart, so level 2 reaches the next lane
        /// and level 5 the whole street.
        public float FoodReach => Magnet <= 0 ? 0 : 0.95f + 0.6f * Magnet;
        /// Pillow: blocks this many slippers per run (level 3 and up: one comes back 40 s after it was used).
        public int Pillows => Pillow >= 2 ? 2 : Pillow > 0 ? 1 : 0;
        public bool PillowReturns => Pillow >= 3;
        public float RideSeconds => Ride;                 // added to every ride
        public int RideHp => Ride >= 3 ? 1 : 0;           // a ride takes one knock without crashing
        public float RideGapMul => 1f + 0.04f * Ride;     // web: (12..14 + .5 * level) gap per second
        public int ExtraExcuses => Excuse;
        public float FoodMul => 1f + 0.2f * Food;
        public float DadSeconds => Dad;                   // added to Dad's 6 s

        public override string ToString()
            => string.Format(CultureInfo.InvariantCulture, "mag{0} pil{1} ride{2} exc{3} food{4} dad{5}", Magnet, Pillow, Ride, Excuse, Food, Dad)
               + (Spring > 0 || Balloon > 0 ? string.Format(CultureInfo.InvariantCulture, " spr{0} bal{1}", Spring, Balloon) : "");
    }
}
