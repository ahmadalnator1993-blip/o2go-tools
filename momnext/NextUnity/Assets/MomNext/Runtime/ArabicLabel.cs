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
            t.text = ArabicText.Display(logical ?? "");
        }
    }
}
