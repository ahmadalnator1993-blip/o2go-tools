using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The story (Core/Story.cs): a Prologue and 30 chapters tied to the 30 stages, every word in five languages, progress
    /// that follows the normal campaign's wins, the one-time Prologue, the pot that changes as the story moves on, and the
    /// Story row of the Modes sheet.
    public class StoryChapterTests
    {
        static CampaignSave WonUpTo(int last)
        {
            var c = new CampaignSave();
            for (int id = 1; id <= last; id++) Assert.IsTrue(c.Record(id, false, true, 0, 9).Won, "stage " + id);
            return c;
        }

        [Test]
        public void APrologueAndThirtyChaptersOnePerStage()
        {
            Assert.AreEqual(31, Story.All.Length);
            Assert.AreEqual(CampaignBook.Count, Story.Count);
            for (int i = 0; i <= Story.Count; i++)
            {
                var c = Story.Get(i);
                Assert.AreEqual(i, c.Index);
                Assert.AreEqual(i == 0, c.Prologue);
                Assert.IsTrue(c.Before.Length >= 1 && c.Before.Length <= 2, "chapter " + i + " has one or two bubbles");
                Assert.IsNotNull(c.Moment); Assert.IsNotNull(c.After);
                if (i > 0)
                {
                    Assert.AreEqual(CampaignBook.Get(i).World, c.World, "chapter " + i + " is in its stage's world");
                    Assert.AreEqual(CampaignBook.Get(i).Boss, c.Finale, "chapter " + i + " finale = the stage's showdown");
                }
            }
            Assert.IsNull(Story.Get(-1)); Assert.IsNull(Story.Get(31));
        }

        [Test]
        public void EveryChapterHasEveryTextInAllFiveLanguages()
        {
            foreach (var c in Story.All)
                foreach (var k in c.Keys)
                    foreach (var l in UiText.AllLangs)
                    {
                        Assert.IsTrue(UiText.Has(k, l), k + " " + l);
                        var s = UiText.Get(k, l);
                        Assert.AreNotEqual(k, s, k + " " + l);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(s), k + " " + l);
                    }
            foreach (var k in Story.AllKeys)
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(k, UiText.Get(k, l), k + " " + l);
            foreach (var kv in UiText.StoryRows)
            {
                Assert.AreEqual(5, kv.Value.Length, kv.Key);
                foreach (var s in kv.Value) Assert.IsFalse(string.IsNullOrWhiteSpace(s), kv.Key);
                Assert.IsFalse(kv.Value.Any(s => s.Contains("\"")), kv.Key + " has no straight double quote");
            }
            // every row of the table is used by the story, and every key the story uses is in the table
            var used = new HashSet<string>(Story.AllKeys);
            foreach (var kv in UiText.StoryRows) Assert.IsTrue(used.Contains(kv.Key), kv.Key + " is used");
            Assert.AreEqual(used.Count, UiText.StoryRows.Count());
        }

        [Test]
        public void ThePlaceholdersMatchInEveryLanguage()
        {
            foreach (var kv in UiText.StoryRows)
                for (int p = 0; p < 3; p++)
                {
                    bool ar = kv.Value[0].Contains("{" + p + "}");
                    foreach (var s in kv.Value) Assert.AreEqual(ar, s.Contains("{" + p + "}"), kv.Key + " {" + p + "}");
                }
        }

        [Test]
        public void TitlesAreTheirOwnAndNotTheStageNames()
        {
            foreach (var l in UiText.AllLangs)
            {
                var titles = Story.All.Select(c => UiText.Get(c.TitleKey, l)).ToList();
                Assert.AreEqual(titles.Count, titles.Distinct().Count(), "every chapter title once in " + l);
            }
            Assert.AreEqual("الفصل 3: البسّة والجزدان", Story.Title(3, Lang.Ar));
            Assert.AreEqual("Chapter 3: The Cat and the Purse", Story.Title(3, Lang.En));
            Assert.AreEqual("Prologue: The Basil Pot", Story.Title(0, Lang.En));
        }

        [Test]
        public void ThePotChangesAlongTheStory()
        {
            Assert.AreEqual(PotState.Whole, Story.Get(0).CarryBefore);
            Assert.AreEqual(PotState.Shards, Story.Get(0).CarryAfter, "the Prologue breaks the pot");
            for (int i = 1; i <= Story.Count; i++) Assert.AreEqual(Story.Get(i - 1).CarryAfter, Story.Get(i).CarryBefore, "chapter " + i + " starts with what the last one ended with");
            Assert.AreEqual(PotState.Pot, Story.Get(11).CarryAfter, "the new pot is bought in the market");
            Assert.AreEqual(PotState.Seedling, Story.Get(12).CarryAfter, "planted at the market's close");
            Assert.AreEqual(PotState.Pot, Story.Get(13).CarryAfter, "blown away over the roofs");
            Assert.AreEqual(PotState.Seedling, Story.Get(18).CarryAfter, "saved at the moon jump");
            Assert.AreEqual(PotState.Gift, Story.Get(22).CarryAfter, "gift-wrapped at the henna night");
            Assert.AreEqual(PotState.Home, Story.Get(30).CarryAfter, "delivered at Teta's door");
            for (int p = 0; p < Story.PotStates; p++) foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(Story.PotKey((PotState)p), l));
        }

        [Test]
        public void ProgressFollowsTheCampaignWins()
        {
            var c = new CampaignSave();
            Assert.AreEqual(0, Story.Next(c, false), "a new player starts with the Prologue");
            Assert.AreEqual(1, Story.Next(c, true), "then chapter 1");
            Assert.AreEqual(ChapterState.Current, Story.State(1, c, true));
            Assert.AreEqual(ChapterState.Locked, Story.State(2, c, true));
            c.Record(1, false, true, 0, 9);
            Assert.AreEqual(2, Story.Next(c, true));
            Assert.AreEqual(ChapterState.Done, Story.State(1, c, true));
            Assert.AreEqual(ChapterState.Current, Story.State(2, c, true));
            c.Record(2, false, false, 0, 9);   // caught: no progress
            Assert.AreEqual(2, Story.Next(c, true));
            c.Record(2, true, true, 0, 9);     // hard mode isn't open, and isn't the story
            Assert.AreEqual(2, Story.Next(c, true));
            var w = WonUpTo(7);
            Assert.AreEqual(8, Story.Next(w, true));
            Assert.AreEqual(8, Story.DoneCount(w, true));   // the Prologue and 7 chapters
            var all = WonUpTo(30);
            Assert.AreEqual(Story.Count + 1, Story.Next(all, true));
            Assert.IsTrue(Story.Complete(all));
            Assert.AreEqual(31, Story.DoneCount(all, true));
            for (int i = 0; i <= 30; i++) Assert.AreEqual(ChapterState.Done, Story.State(i, all, true));
            Assert.AreEqual(ChapterState.Locked, Story.State(31, all, true));
        }

        [Test]
        public void ThePrologueIsAOneTimeStep()
        {
            var c = new CampaignSave();
            Assert.IsFalse(Story.PrologueDone(c, false));
            Assert.AreEqual(ChapterState.Current, Story.State(0, c, false));
            Assert.AreEqual(ChapterState.Locked, Story.State(1, c, false), "chapter 1 waits for the Prologue");
            Assert.IsTrue(Story.PrologueDone(c, true));
            Assert.AreEqual(ChapterState.Done, Story.State(0, c, true));
            // an older save that already won stage 1 from the map never has to play the Prologue
            c.Record(1, false, true, 0, 9);
            Assert.IsTrue(Story.PrologueDone(c, false));
            Assert.AreEqual(2, Story.Next(c, false));
            Assert.AreEqual(ChapterState.Done, Story.State(0, c, false));
            Assert.AreEqual("momnext_story_prologue", Story.PrologueKey, "the saved flag's name never changes");
        }

        [Test]
        public void TheStoryRowSaysWhereYouAre()
        {
            var c = new CampaignSave();
            Assert.AreEqual("ابدأ القصة · البداية", Story.RowLabel(c, false, Lang.Ar));
            Assert.AreEqual("Prologue: The Basil Pot", Story.RowSub(c, false, Lang.En));
            Assert.AreEqual("كمّل القصة · العالم 1 · المرحلة 1", Story.RowLabel(c, true, Lang.Ar));
            var w = WonUpTo(7);
            Assert.AreEqual("كمّل القصة · العالم 2 · المرحلة 8", Story.RowLabel(w, true, Lang.Ar));
            Assert.AreEqual("Continue the story · World 2 · Stage 8", Story.RowLabel(w, true, Lang.En));
            Assert.AreEqual("Chapter 8: Uncle’s Sneeze", Story.RowSub(w, true, Lang.En));
            var all = WonUpTo(30);
            int stars = all.TotalStars(false);
            Assert.AreEqual("Story complete ★ " + stars + "/90", Story.RowLabel(all, true, Lang.En));
            foreach (var l in UiText.AllLangs)
            {
                StringAssert.Contains("90", Story.RowLabel(all, true, l));
                Assert.IsFalse(string.IsNullOrEmpty(Story.RowSub(all, true, l)));
                StringAssert.Contains("8", Story.RowLabel(w, true, l));
            }
        }
    }
}
