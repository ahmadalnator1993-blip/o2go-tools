using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The story's side of the game (Core/Story.cs, StoryViews.cs): the 90-second chase played from the Story menu is the
    /// Prologue (when it ends, escaped or caught, its after-panel leads into chapter 1 instead of an endless run); a
    /// normal-mode stage opens with its chapter's comic panel, shouts its moment half-way, and a win shows the chapter's
    /// consequence before the result. Hard mode and the CI capture go straight to the run.
    public sealed partial class HaraGame
    {
        bool _storyPrologue, _storyMomentShown;
        static int _storyLastPanel;   // the chapter whose panel was shown last: a retry of it goes straight in

        /// The Story menu's Prologue: the 90-second chase, ending in its own after-panel.
        internal void MenuPlayPrologue() { _storyPrologue = true; Begin(false); }

        /// Called first thing in BeginStage. True while the chapter's comic panel is up: it calls BeginStage again when it closes.
        bool StoryBeforeStage(int id, bool hard, string[] boosts)
        {
            _storyMomentShown = false;
            if (hard || _menu == null || CaptureDriver.Capturing || _storyLastPanel == id) return false;
            if (Story.Get(id) == null || !CampaignStore.Campaign.IsOpen(id, false)) return false;
            _storyLastPanel = id;
            CampaignStore.LoadConfig();   // the goals on the panel use the tuned numbers
            Hud.StartPanel.SetActive(false);
            StoryViews.Before(_menu, id, () => { if (this) BeginStage(id, hard, boosts); });
            return true;
        }

        /// Every stage frame (from StageTick): the chapter's moment, once, about half-way to the finish.
        void StoryTick()
        {
            if (_storyMomentShown || _stageId <= 0 || _stageHard || !_running || _e == null || _chase != null || _replaying) return;
            var def = CampaignBook.Get(_stageId); var ch = Story.Get(_stageId);
            if (def == null || ch == null || _e.DistanceMetres * 2 < def.Metres(false)) return;
            _storyMomentShown = true;
            Hud.SetCue(UiText.Get(ch.Moment.Key, _lang), 2.8f);
            Sfx("ring", .5f);
        }

        /// A won normal-mode stage: the chapter's after-panel first, then the result (whose Next opens the next chapter).
        bool StoryAfterStage(StageOutcome o, System.Action then)
        {
            if (o == null || !o.Won || o.Hard || _menu == null || CaptureDriver.Capturing || Story.Get(o.Stage) == null) return false;
            _menu.CloseAll();
            StoryViews.After(_menu, o.Stage, UiText.Get("sy_continue", _lang), then, null, null, 5f);
            return true;
        }

        /// The Prologue's end, escaped or caught: the best score is kept, the one-time step is saved, and the after-panel
        /// offers chapter 1 (or home).
        void StoryPrologueEnd(bool caught)
        {
            _shown = true; _running = false;
            int best = Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), _d != null ? _d.Score : 0);
            PlayerPrefs.SetInt(BestKey, best);
            StoryStore.MarkPrologue();   // saves PlayerPrefs
            Hud.PlayHud(false);
            KidRig.Play(caught ? "Stumble" : "LookBackLaugh"); MomRig.Play("Idle");
            AdGate.RunEnded(GetInstanceID());   // the forced ad (if due) shows when the player leaves the panel
            if (_menu == null) { Finish(); return; }
            var hub = _menu;
            StoryViews.After(hub, 0, UiText.Get("sy_first_chapter", _lang), () => StageNext(1, false),
                UiText.Get("m_home", _lang), () => AdGate.Then(hub.Home));
            if (_d != null) Debug.Log("[MomNext] prologue " + (caught ? "caught" : "escaped") + " score " + _d.Score);
        }

        // ---------- for the capture driver ----------

        /// Shows a chapter's before-panel (stays until tapped) or its after-panel, over whatever is on screen.
        public void StoryPanelForCapture(int chapter, bool after)
        {
            if (_menu == null || Story.Get(chapter) == null) return;
            if (after) StoryViews.After(_menu, chapter, UiText.Get(chapter == 0 ? "sy_first_chapter" : "sy_continue", _lang), null);
            else StoryViews.Before(_menu, chapter, null, 0f);
        }

        /// Opens the Chapters list.
        public void StoryChaptersForCapture() { if (_menu) _menu.OpenChapters(); }
    }
}
