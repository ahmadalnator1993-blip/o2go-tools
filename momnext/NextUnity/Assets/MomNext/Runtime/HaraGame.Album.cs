using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MomNext
{
    /// The album's part of the game (HaraGame.Hooks.cs): after every run the stickers it dropped and the failure trophies
    /// it earned (Core/Stickers.cs, Trophies.cs), the word hunt's letters during the run (Core/WordHunt.cs), the sibling
    /// race and a friend's ghost (Core/SiblingRace.cs) through the seeded-run path, and the share button on the result.
    public sealed partial class HaraGame
    {
        bool _siblingRun;
        Button _shareBtn; bool _sharing;
        /// Set before the scene reloads for the second player of a sibling race: the menu starts that run as it opens.
        internal static bool AlbumSiblingPending;
        const string BestCounter = "best";   // the album's own record of the best endless distance, in the trophy counters

        partial void AlbumAfterRun(bool stage)
        {
            if (_e == null || _chase != null) return;   // play as Mom has no album
            try { AlbumRun(stage); }
            catch (System.Exception ex) { Debug.LogException(ex); }   // the album never breaks the result screen
        }

        void AlbumRun(bool stage)
        {
            var l = _lang;
            var book = AlbumStore.Trophies; var album = AlbumStore.Stickers;
            int bestBefore = book.Counters.TryGetValue(BestCounter, out int b) ? b : _progress.BestDistance;   // first time: no new best is claimed
            bool won = stage && !_e.Caught;
            var facts = RunFacts.From(_e, bestBefore, stage, won);
            var outcome = AlbumAfter.Run(facts, album, book, new System.Random());
            if (!stage) book.Counters[BestCounter] = Mathf.Max(bestBefore, _e.DistanceMetres);
            AlbumStore.Save();
            if (outcome.Coins > 0) Wallet.AddCoins(outcome.Coins);

            var lines = new List<string>();
            foreach (var s in outcome.Stickers) lines.Add(AlbumStore.Line(s, l));
            foreach (var t in outcome.Trophies) lines.Add(UiText.Format("al_trophy_won", l, UiText.Get(t.Key, l), t.Coins));
            if (!stage)
            {
                foreach (var line in lines) Hud.AppendResult(line);
                AlbumOwnGhost();
                AlbumSiblingResult();
                AlbumShareButton(true);
            }
            else
            {
                AlbumShareButton(false);
                if (lines.Count > 0) StartCoroutine(AlbumToasts(lines));   // the stage result covers the hud: toasts over it
            }
            if (outcome.Stickers.Count > 0 || outcome.Trophies.Count > 0) Sfx("yay", .5f);
        }

        IEnumerator AlbumToasts(List<string> lines)
        {
            yield return new WaitForSecondsRealtime(.8f);
            foreach (var s in lines)
            {
                if (_menu) _menu.Toast(s);
                yield return new WaitForSecondsRealtime(2.1f);
            }
        }

        // ---------- the word hunt ----------
        partial void OnLetter()
        {
            try
            {
                var w = AlbumStore.Word;
                if (w.Done) { Hud.SetCue(UiText.Get("al_word_finished", _lang), 1.6f); return; }
                char c = w.Next;
                bool finished = w.AddLetter(Loadout.Today, out int prize, out bool sticker);
                AlbumStore.SaveWord(w);
                Sfx("pick", .8f);
                if (!finished) { Hud.SetCue(UiText.Format("al_word_letter", _lang, c.ToString(), w.Got, w.Length), 1.8f); return; }
                Wallet.AddCoins(prize);
                string cue = UiText.Format("al_word_done", _lang, prize);
                if (sticker) cue += "\n" + UiText.Get("al_streak_gift", _lang) + " " + AlbumStore.GiveSticker(_lang);
                Hud.SetCue(cue, 3f);
            }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }

        // ---------- a friend's ghost ----------
        /// The player's own best seeded run (daily route or challenge code), kept for the ghost code they can copy.
        void AlbumOwnGhost()
        {
            if (!_seededRun || _e.Recording == null || _e.Recording.At.Count == 0) return;
            var rec = _e.Recording; rec.Distance = _e.DistanceMetres; rec.Ticks = _e.Ticks;
            var old = GhostRecord.Parse(PlayerPrefs.GetString(AlbumKeys.Ghost, ""));
            if (old != null && old.Distance >= rec.Distance) return;
            PlayerPrefs.SetString(AlbumKeys.Ghost, rec.Serialize()); PlayerPrefs.Save();
        }

        /// Races a friend's ghost (from GhostCode.Decode): their street, their run beside the player's.
        internal void AlbumRaceGhost(GhostRecord g)
        {
            if (g == null || !g.Verify()) { Hud.CueKey("code_bad", 2f); return; }
            string key = GhostKey + g.Seed;
            bool had = PlayerPrefs.HasKey(key); string mine = PlayerPrefs.GetString(key, "");
            PlayerPrefs.SetString(key, g.Serialize());
            LoadGhost(g.Seed);                       // the game's own ghost loader reads it from its key
            if (had) PlayerPrefs.SetString(key, mine); else PlayerPrefs.DeleteKey(key);   // the player's own ghost of that street stays theirs
            PlayerPrefs.Save();
            _daily = false; _seededRun = true; _siblingRun = false;
            StartSeeded(g.Seed);
        }

        // ---------- the sibling race ----------
        /// Starts the run of whoever's turn it is in the saved sibling race (the second player races the first one's ghost).
        internal void AlbumSiblingBegin()
        {
            var r = AlbumStore.Sibling;
            if (!r.Active) return;
            _daily = false; _ghost = null;
            if (r.Turn > 1) LoadGhost(r.Seed);
            _seededRun = true; _siblingRun = true;
            StartSeeded(r.Seed);
            Hud.SetCue(UiText.Format("sib_go", _lang, r.Turn), 2f);
        }

        void AlbumSiblingResult()
        {
            if (!_siblingRun) return;
            _siblingRun = false;
            var r = AlbumStore.Sibling;
            if (r.Seed != _runSeed) return;   // not this race's street
            if (r.Record(_e.DistanceMetres, _e.Coins, _e.Score) < 0) return;
            AlbumStore.SaveSibling(r);
            StartCoroutine(AlbumSiblingPopup(r));
        }

        IEnumerator AlbumSiblingPopup(SiblingRace r)
        {
            yield return new WaitForSecondsRealtime(1.2f);   // the result screen first, then the race over it
            if (!_menu) yield break;
            if (r.Active) _menu.Push(SiblingView.Turn(_menu, r));
            else _menu.Push(SiblingView.Result(_menu, r));
        }

        /// The next player's run: through the result screen's ad gate (the forced ad every few runs stays), then a fresh scene.
        internal void AlbumSiblingNext()
        {
            AdGate.Then(() =>
            {
                AlbumSiblingPending = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        // ---------- share ----------
        /// The «شارك» button in the corner of the endless result (made once, inside the result panel).
        void AlbumShareButton(bool on)
        {
            if (_shareBtn == null)
            {
                if (!on || Hud.ResultPanel == null) return;
                var p = Hud.ResultPanel.transform;
                _shareBtn = UiKit.IconBtn(p, "Share", "chat", Vector2.zero, Vector2.one, UiKit.Sky, UiText.Get("sh_share", _lang), 26);
                _shareBtn.onClick.AddListener(() => { if (!_sharing) StartCoroutine(AlbumShare()); });
            }
            var r = (RectTransform)_shareBtn.transform.parent;
            UiKit.At(r, new Vector2(.86f, .775f), new Vector2(.99f, .875f), UiText.RightToLeft(_lang));
            r.SetAsLastSibling();
            var cap = UiKit.Caption(_shareBtn); if (cap) ArabicLabel.Set(cap, UiText.Get("sh_share", _lang));
            r.gameObject.SetActive(on);
            if (on) UiTween.Pop(r, .6f, .5f);
            if (on && _e != null && _progress.BestDistance == _e.DistanceMetres && _e.DistanceMetres > 0)
            {   // a best-run moment: the button calls for attention
                if (!r.GetComponent<UiPulse>()) r.gameObject.AddComponent<UiPulse>().Amount = .08f;
            }
            else { var pu = r.GetComponent<UiPulse>(); if (pu) { Destroy(pu); r.localScale = Vector3.one; } }
        }

        IEnumerator AlbumShare()
        {
            _sharing = true;
            var btn = _shareBtn ? _shareBtn.transform.parent.gameObject : null;
            if (btn) btn.SetActive(false);   // the picture without the button on it
            yield return new WaitForEndOfFrame();
            string text = UiText.Format("sh_text", _lang, _e != null ? _e.DistanceMetres : 0, ChallengeCode.Encode(_runSeed));
            bool ok = ShareKit.ShareScreen(text, UiText.Get("sh_share", _lang));
            if (btn) btn.SetActive(true);
            if (!ok && _menu) _menu.Toast(UiText.Get("sh_fail", _lang));
            yield return new WaitForSecondsRealtime(1f);
            _sharing = false;
        }
    }
}
