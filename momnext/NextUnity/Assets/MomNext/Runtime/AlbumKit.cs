using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The album's saves (Core/Stickers.cs, Trophies.cs, WordHunt.cs, Hara.cs, SiblingRace.cs), read once and written at
    /// once on every change, in PlayerPrefs under AlbumKeys.
    public static class AlbumStore
    {
        static StickerAlbum _stickers; static TrophyBook _trophies; static HaraState _hara;
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _stickers = null; _trophies = null; _hara = null; Changed = null; }

        public static StickerAlbum Stickers => _stickers ?? (_stickers = StickerAlbum.Parse(PlayerPrefs.GetString(AlbumKeys.Stickers, "")));
        public static TrophyBook Trophies => _trophies ?? (_trophies = TrophyBook.Parse(PlayerPrefs.GetString(AlbumKeys.Trophies, "")));
        public static HaraState Hara => _hara ?? (_hara = HaraState.Parse(PlayerPrefs.GetString(AlbumKeys.Hara, "")));

        /// Today's word hunt (rolled to today).
        public static WordHuntState Word
        {
            get { var w = WordHuntState.Parse(PlayerPrefs.GetString(AlbumKeys.Word, "")); w.Roll(Loadout.Today); return w; }
        }

        public static SiblingRace Sibling => SiblingRace.Parse(PlayerPrefs.GetString(AlbumKeys.Sibling, ""));

        public static void Save()
        {
            if (_stickers != null) PlayerPrefs.SetString(AlbumKeys.Stickers, _stickers.Serialize());
            if (_trophies != null) PlayerPrefs.SetString(AlbumKeys.Trophies, _trophies.Serialize());
            if (_hara != null) PlayerPrefs.SetString(AlbumKeys.Hara, _hara.Serialize());
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void SaveWord(WordHuntState w) { PlayerPrefs.SetString(AlbumKeys.Word, w.Serialize()); PlayerPrefs.Save(); Changed?.Invoke(); }

        public static void SaveSibling(SiblingRace r)
        {
            if (r == null) PlayerPrefs.DeleteKey(AlbumKeys.Sibling); else PlayerPrefs.SetString(AlbumKeys.Sibling, r.Serialize());
            PlayerPrefs.Save();
        }

        /// A gift sticker (the word hunt streak, a finished hara street): added, paid and saved. Returns the toast line.
        public static string GiveSticker(Lang l)
        {
            var g = Stickers.Add(StickerDrop.Pick(new System.Random(), Stickers));
            Save();
            if (g.Coins + g.PageBonus > 0) Wallet.AddCoins(g.Coins + g.PageBonus);
            return Line(g, l);
        }

        /// One sticker's line for the result screen or a toast.
        public static string Line(StickerGain g, Lang l)
        {
            if (g.Def == null) return "";
            string name = UiText.Get(g.Def.Key, l);
            string s = g.New ? UiText.Format("al_new_sticker", l, name) : UiText.Format("al_dup_sticker", l, name, g.Coins);
            if (g.PageBonus > 0) s += " · " + UiText.Format("al_page_done", l, UiText.Get(StickerBook.PageKeys[g.Def.Page], l), g.PageBonus);
            return s;
        }

        /// Read everything again (after a backup code was restored).
        public static void Reload() { _stickers = null; _trophies = null; _hara = null; Changed?.Invoke(); }
    }

    /// Small building blocks of the album's screens: a code field, a volume slider, a scrolling list and the clipboard.
    public static class AlbumKit
    {
        /// A white text field for a long code (ghost or save code), with a hint.
        public static InputField CodeField(RectTransform parent, string name, Vector2 min, Vector2 max, string hint)
        {
            var bg = UiKit.Rect(name, parent, min, max);
            var img = bg.gameObject.AddComponent<Image>(); img.color = Color.white;
            var sp = UiKit.Spr("ui_pill"); if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.6f; }
            var text = UiKit.Txt(bg, "Text", new Vector2(.06f, .1f), new Vector2(.94f, .9f), 28, TextAnchor.MiddleCenter, UiKit.TextDark);
            text.supportRichText = false; text.resizeTextForBestFit = false; text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ph = UiKit.Txt(bg, "Placeholder", new Vector2(.06f, .1f), new Vector2(.94f, .9f), 28, TextAnchor.MiddleCenter, new Color(.5f, .45f, .4f, .8f));
            ph.font = ArabicLabel.Font; ArabicLabel.Set(ph, hint);
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text; f.placeholder = ph; f.targetGraphic = img;
            f.characterLimit = 0; f.contentType = InputField.ContentType.Standard; f.lineType = InputField.LineType.SingleLine;
            return f;
        }

        /// A 0..1 slider (the track, a green fill and a round knob). In Arabic it fills from the right.
        public static Slider Volume(RectTransform parent, string name, Vector2 min, Vector2 max, float value, bool rtl, Action<float> changed)
        {
            var root = UiKit.Rect(name, parent, Vector2.zero, Vector2.one);
            UiKit.At(root, min, max, rtl);
            var track = UiKit.Rect("Track", root, new Vector2(0, .32f), new Vector2(1, .68f)).gameObject.AddComponent<Image>();
            track.color = new Color(.55f, .42f, .3f, .35f); track.raycastTarget = true;
            var sp = UiKit.Spr("ui_pill"); if (sp != null) { track.sprite = sp; track.type = Image.Type.Sliced; track.pixelsPerUnitMultiplier = 2.2f; }
            var fillArea = UiKit.Rect("FillArea", root, new Vector2(0, .32f), new Vector2(1, .68f));
            var fill = UiKit.Rect("Fill", fillArea, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            fill.color = UiKit.Leaf; fill.raycastTarget = false;
            var fs = UiKit.Spr("ui_pill_fill"); if (fs != null) { fill.sprite = fs; fill.type = Image.Type.Sliced; fill.pixelsPerUnitMultiplier = 1.6f; }
            var handleArea = UiKit.Rect("HandleArea", root, Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(24, 0); handleArea.offsetMax = new Vector2(-24, 0);
            var handle = UiKit.Rect("Handle", handleArea, Vector2.zero, new Vector2(0, 1));
            handle.sizeDelta = new Vector2(52, 0);
            var knob = handle.gameObject.AddComponent<Image>(); knob.color = Color.white; knob.raycastTarget = true; knob.preserveAspect = true;
            var ks = UiKit.Spr("ui_circle_btn"); if (ks != null) knob.sprite = ks;
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = (RectTransform)fill.transform; s.handleRect = handle; s.targetGraphic = knob;
            s.direction = rtl ? Slider.Direction.RightToLeft : Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.wholeNumbers = false;
            s.SetValueWithoutNotify(Mathf.Clamp01(value));
            s.onValueChanged.AddListener(v => changed?.Invoke(v));
            return s;
        }

        /// A vertical scrolling list inside parent: rows are laid out by anchors inside the returned content, which is
        /// `rows * rowPixels` tall.
        public static RectTransform Scroll(RectTransform parent, string name, Vector2 min, Vector2 max, int rows, float rowPixels)
        {
            var view = UiKit.Rect(name, parent, min, max);
            var vi = view.gameObject.AddComponent<Image>(); vi.color = new Color(1, 1, 1, 0); vi.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Rect("Content", view, new Vector2(0, 1), new Vector2(1, 1));
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, Mathf.Max(1, rows) * rowPixels); content.anchoredPosition = Vector2.zero;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.scrollSensitivity = 30;
            return content;
        }

        public static string Paste()
        {
            try { return GUIUtility.systemCopyBuffer ?? ""; } catch (Exception e) { Debug.LogWarning("[MomNext] paste: " + e.Message); return ""; }
        }

        public static bool Copy(string text)
        {
            try { GUIUtility.systemCopyBuffer = text ?? ""; return true; } catch (Exception e) { Debug.LogWarning("[MomNext] copy: " + e.Message); return false; }
        }

        /// A tab strip: one button per label; the chosen one is bright, the others dim. Returns the buttons.
        public static Button[] Tabs(RectTransform parent, Vector2 min, Vector2 max, string[] labels, Color c, bool rtl, Action<int> pick)
        {
            var strip = UiKit.Rect("Tabs", parent, min, max);
            int n = labels.Length; var bs = new Button[n];
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var b = UiKit.Btn(strip, "Tab" + i, Vector2.zero, Vector2.one, c, 30);
                UiKit.At((RectTransform)b.transform, new Vector2((float)i / n + .006f, 0), new Vector2((float)(i + 1) / n - .006f, 1), rtl);
                UiKit.Label(b, labels[i]);
                b.onClick.AddListener(() => pick(k));
                bs[i] = b;
            }
            return bs;
        }

        public static void ShowTab(Button[] tabs, int on, Color c)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!tabs[i]) continue;
                var img = tabs[i].GetComponent<Image>();
                if (img) img.color = i == on ? c : Color.Lerp(c, new Color(.55f, .5f, .6f), .65f);
            }
        }

        /// Destroys a container's children (a page about to be drawn again).
        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }
    }

    /// Saves PlayerPrefs when its popup goes (the volume sliders write without saving each step).
    public sealed class SaveOnDestroy : MonoBehaviour
    {
        void OnDestroy() { PlayerPrefs.Save(); }
    }
}
