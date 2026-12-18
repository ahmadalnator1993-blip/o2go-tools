// The word hunt (idea 21): every day has one Arabic word. Each golden letter the kid picks up in a run (the director's
// "letter" event) fills the next missing letter of today's word; the whole word pays a daily prize that grows with the
// streak of days in a row, and every third day of a streak adds a sticker.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public static class WordHunt
    {
        /// Everyday words of the neighbourhood, plain letters only (no marks), 3 to 6 letters.
        public static readonly string[] Words =
        {
            "يلا", "شاطر", "حارة", "مصاري", "فلافل", "كعك", "تيتا", "شبشب", "زعتر", "صاحبي", "سطوح", "طابة", "حلوى", "بسكليت",
            "دكانة", "جنينة", "عصير", "شاورما", "مدرسة", "عيدية", "بلالين", "كنافة", "ملعب", "غسيل",
        };

        public const int BasePrize = 100, StreakStep = 50, StreakCap = 7, StickerEvery = 3;

        /// The word of a day (Economy.DayIndex): the same on every phone, never the same word two days running. Days step
        /// through the list by Stride, which shares no factor with its length, so every word comes round in turn.
        public const int Stride = 7;
        public static string WordFor(int day)
        {
            int n = Words.Length;
            long i = ((long)day * Stride + 5) % n; if (i < 0) i += n;
            return Words[(int)i];
        }

        /// The prize for finishing the word on the given day of a streak (1 = first day): 100, 150 ... 400 from day 7.
        public static int Prize(int streak) => BasePrize + StreakStep * (Math.Min(StreakCap, Math.Max(1, streak)) - 1);
        public static bool StickerDay(int streak) => streak > 0 && streak % StickerEvery == 0;
    }

    /// One player's hunt: today's letters, the streak and the last day the word was finished.
    public sealed class WordHuntState
    {
        public int Day = int.MinValue, Got, Streak, LastDone = int.MinValue;

        public void Roll(int day) { if (day != Day) { Day = day; Got = 0; } }

        public string Word => WordHunt.WordFor(Day);
        public int Length => Word.Length;
        public bool Done => Got >= Length;

        /// The streak as it stands today: it is lost once a whole day was missed.
        public int StreakOn(int day) => LastDone == day || LastDone == day - 1 ? Streak : 0;

        /// A letter picked up. True when it finished the word (prize = the coins, sticker = a gift sticker is due).
        public bool AddLetter(int day, out int prize, out bool sticker)
        {
            prize = 0; sticker = false;
            Roll(day);
            if (Done) return false;
            Got++;
            if (!Done) return false;
            Streak = LastDone == day - 1 ? Streak + 1 : 1;
            LastDone = day;
            prize = WordHunt.Prize(Streak); sticker = WordHunt.StickerDay(Streak);
            return true;
        }

        /// The next letter to find, or '\0' when the word is done.
        public char Next => Done ? '\0' : Word[Got];

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "w1;{0};{1};{2};{3}", Day, Got, Streak, LastDone);

        public static WordHuntState Parse(string s)
        {
            var w = new WordHuntState();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("w1;", StringComparison.Ordinal)) return w;
            var p = s.Split(';');
            if (p.Length < 5) return w;
            if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int d) &&
                int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int g) &&
                int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int st) &&
                int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ld) && g >= 0 && st >= 0)
            { w.Day = d; w.Streak = st; w.LastDone = ld; w.Got = Math.Min(g, WordHunt.WordFor(d).Length); }
            return w;
        }
    }
}
