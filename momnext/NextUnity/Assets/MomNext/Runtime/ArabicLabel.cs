using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Sets UI text with Arabic letters joined and in right-to-left order.
    public static class ArabicLabel
    {
        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = Resources.Load<Font>("MomNextArabic");
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans Arabic", "Noto Naskh Arabic", "Noto Sans Arabic UI", "Arial", "Roboto" }, 48);
                return _font;
            }
        }

        public static void Set(Text t, string logical)
        {
            if (t == null) return;
            if (t.font == null || t.font.name == "LegacyRuntime") t.font = Font;
            logical = logical ?? "";
            var wrap = t.GetComponent<RtlWrap>();
            // Unity wraps the already reversed line, so a long Arabic label would read its last words first:
            // wrapped Arabic is broken into lines here, in reading order, before it is reversed
            if (t.horizontalOverflow == HorizontalWrapMode.Wrap && HasRtl(logical))
            {
                if (wrap == null) wrap = t.gameObject.AddComponent<RtlWrap>();
                wrap.Show(logical);
                return;
            }
            if (wrap != null) wrap.Release();
            t.text = ArabicText.Display(logical);
        }

        static bool HasRtl(string s) { foreach (char c in s) if (ArabicText.IsRtl(c)) return true; return false; }
    }

    /// Keeps a wrapped right-to-left label in reading order: picks the largest size between the label's best-fit bounds
    /// at which its words, broken into lines from the start, fit the box, and lays it out again when the box changes.
    [DisallowMultipleComponent]
    public class RtlWrap : MonoBehaviour
    {
        string _logical, _shown;
        Text _t;
        bool _saved, _bestFit; int _size, _min, _max; float _w = -1, _h = -1;

        public void Show(string logical)
        {
            if (_t == null) _t = GetComponent<Text>();
            if (!_saved) { _saved = true; _bestFit = _t.resizeTextForBestFit; _size = _t.fontSize; _min = _t.resizeTextMinSize; _max = _t.resizeTextMaxSize; }
            var r = ((RectTransform)transform).rect;
            if (enabled && logical == _logical && _shown != null && _t.text == _shown && r.width == _w && r.height == _h) return;   // per-frame labels: nothing changed
            _logical = logical; enabled = true;
            Apply();
        }

        /// Hands the label back to plain best-fit text (an English string, or text set by other code).
        public void Release()
        {
            if (_t == null) _t = GetComponent<Text>();
            if (_saved && _t) { _t.resizeTextForBestFit = _bestFit; _t.fontSize = _size; _t.resizeTextMinSize = _min; _t.resizeTextMaxSize = _max; }
            _logical = null; _shown = null; enabled = false;
        }

        void OnRectTransformDimensionsChange()
        {
            if (!enabled || _logical == null || _t == null) return;
            if (_t.text != _shown) { Release(); return; }   // someone else set this text since
            Apply();
        }

        void Apply()
        {
            var r = ((RectTransform)transform).rect;
            _w = r.width; _h = r.height;
            float w = r.width * .94f, h = r.height;
            if (w <= 4f)
            {
                _shown = _t.text = ArabicText.Display(_logical);
                return;
            }
            int hi = _bestFit ? Mathf.Max(_max, 1) : _size, lo = _bestFit ? Mathf.Max(1, Mathf.Min(_min, hi)) : _size;
            float lineH = 1.18f * Mathf.Max(.5f, _t.lineSpacing);
            int paras = _logical.Split('\n').Length;
            string best = null; int bestSize = lo;
            // a short label (a title, a counter, a name) keeps one line while it can stay at 70% of its size or more
            for (int s = hi; s >= Mathf.Max(lo, Mathf.CeilToInt(hi * .7f)); s -= 2)
            {
                int lines; string text = Lines(_logical, s, w, out lines);
                if (lines == paras && (h <= 4f || lines * s * lineH <= h + .5f)) { best = text; bestSize = s; break; }
            }
            if (best == null)
            {
                // otherwise the largest size whose lines fit the box, going a little under the best-fit floor before overflowing it
                int floor = _bestFit ? Mathf.Max(12, Mathf.RoundToInt(lo * .7f)) : lo;
                for (int s = hi; s >= floor; s -= 2)
                {
                    int lines; string text = Lines(_logical, s, w, out lines);
                    best = text; bestSize = s;
                    if (h <= 4f || lines * s * lineH <= h + .5f) break;
                }
            }
            _t.resizeTextForBestFit = false;
            _t.fontSize = bestSize;
            _shown = _t.text = best;
        }

        string Lines(string logical, int size, float width, out int count)
        {
            var settings = _t.GetGenerationSettings(Vector2.zero);
            settings.fontSize = size; settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow; settings.verticalOverflow = VerticalWrapMode.Overflow;
            float ppu = Mathf.Max(.0001f, _t.pixelsPerUnit);
            var gen = _t.cachedTextGeneratorForLayout;
            var outLines = new System.Collections.Generic.List<string>();
            foreach (var para in logical.Split('\n'))
            {
                var words = para.Split(' ');
                string cur = "";
                foreach (var word in words)
                {
                    if (word.Length == 0) continue;
                    string cand = cur.Length == 0 ? word : cur + " " + word;
                    if (cur.Length == 0 || gen.GetPreferredWidth(ArabicText.Display(cand), settings) / ppu <= width) cur = cand;
                    else { outLines.Add(cur); cur = word; }
                }
                outLines.Add(cur);
            }
            count = outLines.Count;
            return ArabicText.Display(string.Join("\n", outLines));
        }
    }
}
