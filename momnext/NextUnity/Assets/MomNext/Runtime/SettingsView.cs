using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Settings: music, sound and vibration switches (PlayerPrefs momnext_music / momnext_sfx / momnext_vibe), language,
    /// graphics and performance mode, remove ads and restore purchases, the privacy choices (only where the consent form says they are
    /// required), the training again, a challenge code, and credits. The rarer start-screen buttons of the old menu live here.
    public static class SettingsView
    {
        public static GameObject Open(MenuHub hub)
        {
            var g = hub.Game; bool rtl = hub.Rtl; var l = hub.Lang;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Settings", hub.T("m_settings"), UiKit.Sky, new Vector2(.03f, .05f), new Vector2(.97f, .9f), () => hub.Close(pop), out var body);

            bool inRun = g.MenuInRun || g.Paused;
            bool noAds = SafeNoAds(), privacy = SafePrivacy();
            int rows = 5 + (noAds ? 1 : 2) + (privacy ? 1 : 0) + (inRun ? 0 : 2) + 1 + 1 + (inRun ? 0 : 1) + 1;   // + the music style, the backup code, performance mode
            pop.AddComponent<SaveOnDestroy>();   // the volume sliders save when the settings close
            float h = 1f / rows; int i = 0;
            System.Func<float> top = () => 1 - h * i - .006f;
            System.Func<float> bottom = () => 1 - h * (i + 1) + .006f;

            // sound and touch
            var music = MenuRow.Card(body, "Music", bottom(), top(), GameSettings.Music ? "music" : "music_off", hub.T("m_music"), null, rtl, .4f); i++;
            UiKit.Switch(music, "Switch", new Vector2(.76f, .22f), new Vector2(.96f, .78f), GameSettings.Music, rtl, v => GameSettings.Music = v);
            Mirror(music.Find("Switch"), rtl);
            AlbumKit.Volume(music, "Volume", new Vector2(.41f, .2f), new Vector2(.73f, .8f), GameSettings.MusicVolume, rtl, v => GameSettings.MusicVolume = v);
            var sound = MenuRow.Card(body, "Sound", bottom(), top(), "sound_on", hub.T("m_sound"), null, rtl, .4f); i++;
            UiKit.Switch(sound, "Switch", new Vector2(.76f, .22f), new Vector2(.96f, .78f), GameSettings.Sfx, rtl, v => GameSettings.Sfx = v);
            Mirror(sound.Find("Switch"), rtl);
            AlbumKit.Volume(sound, "Volume", new Vector2(.41f, .2f), new Vector2(.73f, .8f), GameSettings.SfxVolume, rtl, v => GameSettings.SfxVolume = v);
            // the music style: the original pairing, calm or fast (Core/MusicTheme.cs, applied by RunAudio)
            var theme = MenuRow.Card(body, "Theme", bottom(), top(), "music", hub.T("au_theme"), null, rtl); i++;
            var tb = MenuRow.End(theme, "Cycle", UiKit.Pink, hub.T(MusicTheme.NameKey(GameSettings.Theme)), null, rtl, .3f);
            tb.onClick.AddListener(() =>
            {
                GameSettings.Theme = (GameSettings.Theme + 1) % MusicTheme.Count;
                UiKit.Label(tb, hub.T(MusicTheme.NameKey(GameSettings.Theme)));
                var ra = UnityEngine.Object.FindFirstObjectByType<RunAudio>(); if (ra) ra.ThemeChanged();
            });
            var vibe = MenuRow.Card(body, "Vibration", bottom(), top(), "vibrate", hub.T("m_vibration"), null, rtl); i++;
            UiKit.Switch(vibe, "Switch", new Vector2(.76f, .22f), new Vector2(.96f, .78f), GameSettings.Vibe, rtl, v => { GameSettings.Vibe = v; if (v) Haptics.Buzz(); });
            Mirror(vibe.Find("Switch"), rtl);

            // language and graphics
            var lang = MenuRow.Card(body, "Language", bottom(), top(), "globe", hub.T("m_language"), UiText.NativeName(l), rtl); i++;
            MenuRow.End(lang, "Change", UiKit.Sky, hub.T("m_change"), null, rtl, .3f).onClick.AddListener(() => { hub.CloseAll(); g.MenuLanguage(); });
            var gfx = MenuRow.Card(body, "Graphics", bottom(), top(), "sparkle", hub.T("m_graphics"), null, rtl); i++;
            var gb = MenuRow.End(gfx, "Cycle", UiKit.Purple, Quality(l), null, rtl, .3f);
            gb.onClick.AddListener(() => { g.MenuQuality(); UiKit.Label(gb, Quality(hub.Lang)); });
            // performance mode for weaker phones (QualityTiers, Core/Feel.cs PerfRules; on by itself on a weak phone)
            var perf = MenuRow.Card(body, "Performance", bottom(), top(), "sparkle", hub.T("feel_perf"), hub.T("feel_perf_sub"), rtl, .62f); i++;
            UiKit.Switch(perf, "Switch", new Vector2(.76f, .22f), new Vector2(.96f, .78f), g.MenuPerfOn, rtl, v => { g.MenuPerfMode(v); UiKit.Label(gb, Quality(hub.Lang)); });
            Mirror(perf.Find("Switch"), rtl);

            // ads and purchases
            if (!noAds)
            {
                var ads = MenuRow.Card(body, "RemoveAds", bottom(), top(), "noads", hub.T("m_remove_ads"), hub.T("m_noads_sub"), rtl); i++;
                var buy = MenuRow.End(ads, "Buy", UiKit.Leaf, SafePrice(Economy.NoAds), null, rtl, .3f);
                buy.onClick.AddListener(() => Money.Buy(Economy.NoAds, ok => { if (hub) hub.Toast(hub.T(ok ? "m_thanks" : "m_buy_failed")); }));
            }
            var restore = MenuRow.Card(body, "Restore", bottom(), top(), noAds ? "check" : "replay", hub.T(noAds ? "m_ads_removed" : "m_restore"), null, rtl); i++;
            MenuRow.End(restore, "Go", UiKit.Sky, hub.T("m_restore"), null, rtl, .3f).onClick.AddListener(() =>
                Money.Restore(n => { if (hub) hub.Toast(hub.F("m_restored", n)); }));
            if (privacy)
            {
                var pr = MenuRow.Card(body, "Privacy", bottom(), top(), "shield", hub.T("m_privacy"), null, rtl); i++;
                MenuRow.End(pr, "Open", UiKit.Slate, hub.T("m_open"), null, rtl, .3f).onClick.AddListener(() => { try { Money.PrivacyOptions(); } catch (System.Exception e) { Debug.LogWarning("[MomNext] privacy: " + e.Message); } });
            }

            // the training again and a friend's challenge code (not in the middle of a run)
            if (!inRun)
            {
                // the lesson is the ghost hand of the next run now (HaraGame.Feel2.cs), not a separate training run
                var tut = MenuRow.Card(body, "Tutorial", bottom(), top(), "hand", hub.T("feel_coach_row"), null, rtl); i++;
                MenuRow.End(tut, "Play", UiKit.Leaf, hub.T("m_play"), "play", rtl, .3f).onClick.AddListener(() => { g.MenuCoachAgain(); hub.Toast(hub.T("feel_coach_again")); hub.Go(g.MenuPlayEndless); });
                var code = MenuRow.Card(body, "Code", bottom(), top(), "ticket", hub.T("m_code"), null, rtl, .38f); i++;
                var field = Field(code, rtl);
                MenuRow.End(code, "Go", UiKit.Sun, hub.T("m_go"), null, rtl, .2f).onClick.AddListener(() =>
                {
                    var c = field.text;
                    if (string.IsNullOrEmpty(c) || !ChallengeCode.TryDecode(c.Trim(), out _)) { hub.Toast(hub.T("m_bad_code")); return; }
                    hub.Go(() => g.MenuPlayCode(c));
                });
            }
            if (!inRun)
            {   // the offline save code (AlbumCodes.cs BackupView)
                var bk = MenuRow.Card(body, "Backup", bottom(), top(), "book", hub.T("bk_title"), null, rtl); i++;
                MenuRow.End(bk, "Open", UiKit.Purple, hub.T("m_open"), null, rtl, .3f).onClick.AddListener(hub.OpenBackup);
            }
            var cr = MenuRow.Card(body, "Credits", bottom(), top(), "heart", hub.T("m_credits"), null, rtl); i++;
            MenuRow.End(cr, "Open", UiKit.Pink, hub.T("m_open"), null, rtl, .3f).onClick.AddListener(hub.OpenCredits);

            int k = 0; foreach (Transform t in body) UiTween.Pop(t, .03f + .025f * k++, .75f);
            return pop;
        }

        public static GameObject Credits(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Credits", hub.T("m_credits"), UiKit.Pink, new Vector2(.08f, .22f), new Vector2(.92f, .76f), () => hub.Close(pop), out var body);
            var t = UiKit.Dark(body, "Body", new Vector2(.03f, .03f), new Vector2(.97f, .97f), 34);
            t.font = ArabicLabel.Font; t.alignment = TextAnchor.MiddleCenter;
            ArabicLabel.Set(t, hub.T("m_credits_body"));
            return pop;
        }

        static string Quality(Lang l) => UiText.Get("quality_" + Mathf.Clamp(QualityTiers.Tier, 0, 2), l);

        // The switches are laid out at the end of the row: mirrored for Arabic like everything else in the row.
        static void Mirror(Transform sw, bool rtl)
        {
            if (sw == null) return;
            UiKit.At((RectTransform)sw, new Vector2(.76f, .22f), new Vector2(.96f, .78f), rtl);
        }

        static InputField Field(RectTransform row, bool rtl)
        {
            var bg = UiKit.Rect("Field", row, Vector2.zero, Vector2.one);
            UiKit.At(bg, new Vector2(.4f, .16f), new Vector2(.76f, .86f), rtl);
            var img = bg.gameObject.AddComponent<Image>(); img.color = Color.white;
            var sp = UiKit.Spr("ui_pill"); if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.6f; }
            var text = UiKit.Txt(bg, "Text", new Vector2(.08f, .08f), new Vector2(.92f, .92f), 34, TextAnchor.MiddleCenter, UiKit.TextDark);
            text.supportRichText = false; text.resizeTextForBestFit = false;
            var ph = UiKit.Txt(bg, "Placeholder", new Vector2(.08f, .08f), new Vector2(.92f, .92f), 30, TextAnchor.MiddleCenter, new Color(.5f, .45f, .4f, .8f));
            ph.text = "MOM-XXXXXXXX";
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.targetGraphic = img;
            f.characterLimit = 14; f.contentType = InputField.ContentType.Standard; f.lineType = InputField.LineType.SingleLine;
            return f;
        }

        // Monetize is written alongside; while it is not there the settings still open.
        static bool SafeNoAds() { try { return Money.NoAds; } catch { return false; } }
        static bool SafePrivacy() { try { return Money.PrivacyRequired; } catch { return false; } }
        static string SafePrice(string id) { try { return Money.Price(id); } catch { return "…"; } }
    }
}
