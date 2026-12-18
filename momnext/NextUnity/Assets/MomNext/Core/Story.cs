// The story (runner study v3, part e): the kid's football smashes Mom's basil pot, and the 30 campaign stages become the
// chapters of the plan to make it up to her (buy a pot, plant a seedling, chase it over the roofs, gift-wrap it at the
// wedding, and reach Teta's door). The 90-second chase is the Prologue. Each chapter has a title, a short "before" comic
// (one or two speech bubbles, never a name label), one moment shouted half-way through the stage, an "after" consequence
// line and a teaser for the next chapter; and the pot or seedling the kid carries changes as the story moves on.
// Story progress is campaign progress (the first stage not yet won, normal mode); the Prologue is a one-time flag the
// game keeps in PlayerPrefs (Story.PrologueKey). All the words are in UiTextStory.cs, in five languages.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// Who says a line (the comic panel shows each as a round portrait, never with a name).
    public enum StoryWho { Mom, Kid, Neighbour, Seller, Auntie, Teta, Dad, Brother, Sister, Cat, Uncle, Driver, Guest }

    /// What the kid carries: the basil pot from whole, to shards, to a new empty pot, to a planted seedling, to a gift, home.
    public enum PotState { Whole, Shards, Pot, Seedling, Gift, Home }

    public enum ChapterState { Locked, Current, Done }

    public sealed class StoryLine
    {
        public StoryWho Who; public string Key;
        public StoryLine(StoryWho who, string key) { Who = who; Key = key; }
    }

    public sealed class StoryChapter
    {
        public int Index;                              // 0 = the Prologue, 1..30 = the campaign stage of the same number
        public bool Prologue => Index == 0;
        public int Stage => Index;
        public int World => Index <= 0 ? 0 : (Index - 1) / CampaignBook.PerWorld;
        public bool Finale => Index > 0 && Index % CampaignBook.PerWorld == 0;
        public StoryLine[] Before;                     // the comic panel before the run, in reading order
        public StoryLine Moment;                       // shouted once, about half-way through the stage
        public StoryLine After;                        // the consequence, on the panel after a win
        public PotState CarryBefore, CarryAfter;

        public string TitleKey => "sy_" + Index + "_t";
        public string TeaserKey => "sy_" + Index + "_n";

        /// Every text key the chapter uses.
        public IEnumerable<string> Keys
        {
            get
            {
                yield return TitleKey;
                foreach (var b in Before) yield return b.Key;
                yield return Moment.Key;
                yield return After.Key;
                yield return TeaserKey;
            }
        }
    }

    public static class Story
    {
        public const int Count = CampaignBook.Count;          // chapters after the Prologue, one per stage
        public const string PrologueKey = "momnext_story_prologue";

        // index; before speakers (one each, in order); moment speaker; after speaker; what the kid carries after it
        static readonly string[] Lines =
        {
            "0;Kid,Mom;Mom;Kid;Shards",
            "1;Mom,Kid;Neighbour;Kid;Shards",
            "2;Kid,Seller;Mom;Kid;Shards",
            "3;Kid,Cat;Kid;Kid;Shards",
            "4;Neighbour,Mom;Neighbour;Kid;Shards",
            "5;Kid,Neighbour;Mom;Kid;Shards",
            "6;Auntie,Kid;Auntie;Auntie;Shards",
            "7;Seller,Kid;Mom;Seller;Shards",
            "8;Uncle,Kid;Uncle;Kid;Shards",
            "9;Seller,Kid;Mom;Kid;Shards",
            "10;Driver,Dad;Driver;Kid;Shards",
            "11;Seller,Kid;Teta;Seller;Pot",
            "12;Brother,Kid;Brother;Brother;Seedling",
            "13;Kid,Neighbour;Kid;Kid;Pot",
            "14;Auntie,Sister;Sister;Kid;Pot",
            "15;Mom,Kid;Mom;Kid;Pot",
            "16;Dad,Kid;Teta;Kid;Pot",
            "17;Neighbour,Kid;Kid;Kid;Pot",
            "18;Sister,Kid;Sister;Sister;Seedling",
            "19;Guest,Kid;Mom;Kid;Seedling",
            "20;Guest,Kid;Mom;Kid;Seedling",
            "21;Uncle,Kid;Guest;Kid;Seedling",
            "22;Auntie,Kid;Auntie;Kid;Gift",
            "23;Guest,Kid;Mom;Kid;Gift",
            "24;Auntie,Kid;Uncle;Kid;Gift",
            "25;Kid,Neighbour;Kid;Kid;Gift",
            "26;Dad,Kid;Dad;Kid;Gift",
            "27;Neighbour,Kid;Kid;Kid;Gift",
            "28;Seller,Kid;Uncle;Kid;Gift",
            "29;Dad,Kid;Mom;Kid;Gift",
            "30;Mom,Kid;Teta;Mom;Home",
        };

        public static readonly StoryChapter[] All = Build();

        static StoryWho W(string s) => (StoryWho)Enum.Parse(typeof(StoryWho), s);

        static StoryChapter[] Build()
        {
            var a = new StoryChapter[Count + 1];
            PotState carry = PotState.Whole;
            foreach (var line in Lines)
            {
                var p = line.Split(';');
                int i = int.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture);
                var who = p[1].Split(',');
                var before = new StoryLine[who.Length];
                for (int k = 0; k < who.Length; k++) before[k] = new StoryLine(W(who[k]), "sy_" + i + "_b" + (k + 1));
                var c = new StoryChapter
                {
                    Index = i, Before = before,
                    Moment = new StoryLine(W(p[2]), "sy_" + i + "_m"),
                    After = new StoryLine(W(p[3]), "sy_" + i + "_a"),
                    CarryBefore = carry,
                    CarryAfter = (PotState)Enum.Parse(typeof(PotState), p[4]),
                };
                carry = c.CarryAfter;
                if (a[i] != null) throw new FormatException(line);
                a[i] = c;
            }
            for (int i = 0; i < a.Length; i++) if (a[i] == null) throw new FormatException("chapter " + i + " missing");
            return a;
        }

        public static StoryChapter Get(int i) => i >= 0 && i <= Count ? All[i] : null;

        // ---------- progress (= the normal campaign, plus the one-time Prologue) ----------

        /// The Prologue counts as done once its flag is set, or once stage 1 was won some other way (an older save).
        public static bool PrologueDone(CampaignSave c, bool prologueFlag) => prologueFlag || (c != null && c.Won(1, false));

        public static bool Complete(CampaignSave c) => c != null && c.Won(Count, false);

        /// The chapter to play next: 0 the Prologue, 1..30 the first stage not yet won, Count + 1 when the story is over.
        public static int Next(CampaignSave c, bool prologueFlag)
        {
            if (c == null) c = new CampaignSave();
            if (!PrologueDone(c, prologueFlag)) return 0;
            if (Complete(c)) return Count + 1;
            return c.Current(false);
        }

        /// Done: won (or the Prologue seen). Current: open and not won yet (after the Prologue). Locked: everything else.
        public static ChapterState State(int i, CampaignSave c, bool prologueFlag)
        {
            if (c == null) c = new CampaignSave();
            bool pro = PrologueDone(c, prologueFlag);
            if (i == 0) return pro ? ChapterState.Done : ChapterState.Current;
            if (i < 1 || i > Count) return ChapterState.Locked;
            if (c.Won(i, false)) return ChapterState.Done;
            return pro && c.IsOpen(i, false) ? ChapterState.Current : ChapterState.Locked;
        }

        /// Chapters done, out of 31 (the Prologue and the 30 stages).
        public static int DoneCount(CampaignSave c, bool prologueFlag)
        {
            int n = 0;
            for (int i = 0; i <= Count; i++) if (State(i, c, prologueFlag) == ChapterState.Done) n++;
            return n;
        }

        // ---------- words ----------

        public static string Text(string key, Lang l) => UiText.Get(key, l);

        /// "Chapter 3: The Cat and the Purse", or "Prologue: The Basil Pot".
        public static string Title(int i, Lang l)
        {
            var c = Get(i); if (c == null) return "";
            return c.Prologue ? UiText.Format("sy_prologue_title", l, UiText.Get(c.TitleKey, l))
                              : UiText.Format("sy_chapter_title", l, i, UiText.Get(c.TitleKey, l));
        }

        /// The Story row of the Modes sheet: start, continue (world and stage of the next chapter) or complete with stars.
        public static string RowLabel(CampaignSave c, bool prologueFlag, Lang l)
        {
            if (c == null) c = new CampaignSave();
            int n = Next(c, prologueFlag);
            if (n == 0) return UiText.Get("sy_row_start", l);
            if (n > Count) return UiText.Format("sy_row_done", l, c.TotalStars(false), Count * 3);
            var d = CampaignBook.Get(n);
            return UiText.Format("sy_row_continue", l, d.World + 1, n);
        }

        /// The Story row's second line: the next chapter's title, or the invitation to replay once it is over.
        public static string RowSub(CampaignSave c, bool prologueFlag, Lang l)
        {
            int n = Next(c, prologueFlag);
            if (n > Count) return UiText.Get("sy_row_done_sub", l);
            return Title(n, l);
        }

        public static string PotKey(PotState p) => "sy_pot_" + (int)p;
        public static readonly int PotStates = Enum.GetValues(typeof(PotState)).Length;

        /// Every key the story uses (the chapters, the pot states, the menu and panel words), for the five-language test.
        public static IEnumerable<string> AllKeys
        {
            get
            {
                foreach (var c in All) foreach (var k in c.Keys) yield return k;
                for (int p = 0; p < PotStates; p++) yield return PotKey((PotState)p);
                foreach (var k in UiKeys) yield return k;
            }
        }

        public static readonly string[] UiKeys =
        {
            "sy_prologue_title", "sy_chapter_title", "sy_row_start", "sy_row_continue", "sy_row_done", "sy_row_done_sub",
            "sy_chapters", "sy_tap", "sy_goals", "sy_prologue_goal", "sy_carry", "sy_next_label", "sy_first_chapter",
            "sy_next_chapter", "sy_replay", "sy_locked", "sy_done", "sy_chapter_done", "sy_prologue_done", "sy_continue",
            "sy_count", "sy_the_end", "sy_finale",
        };
    }
}
