using System.Collections.Generic;
using System.Text;

namespace MomNext.Core
{
    /// Joins Arabic letters into their presentation forms and puts the line in visual order,
    /// for UI text renderers that only draw left to right. Latin words and numbers keep their own order.
    public static class ArabicText
    {
        // isolated, final, initial, medial (0 = form does not exist)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>();
        static ArabicText()
        {
            void Two(char c, int iso) => Forms[c] = new[] { (char)iso, (char)(iso + 1), '\0', '\0' };
            void Four(char c, int iso) => Forms[c] = new[] { (char)iso, (char)(iso + 1), (char)(iso + 2), (char)(iso + 3) };
            Forms['ء'] = new[] { 'ﺀ', '\0', '\0', '\0' };
            Two('آ', 0xFE81); Two('أ', 0xFE83); Two('ؤ', 0xFE85); Two('إ', 0xFE87);
            Four('ئ', 0xFE89); Two('ا', 0xFE8D); Four('ب', 0xFE8F); Two('ة', 0xFE93);
            Four('ت', 0xFE95); Four('ث', 0xFE99); Four('ج', 0xFE9D); Four('ح', 0xFEA1);
            Four('خ', 0xFEA5); Two('د', 0xFEA9); Two('ذ', 0xFEAB); Two('ر', 0xFEAD);
            Two('ز', 0xFEAF); Four('س', 0xFEB1); Four('ش', 0xFEB5); Four('ص', 0xFEB9);
            Four('ض', 0xFEBD); Four('ط', 0xFEC1); Four('ظ', 0xFEC5); Four('ع', 0xFEC9);
            Four('غ', 0xFECD); Four('ف', 0xFED1); Four('ق', 0xFED5); Four('ك', 0xFED9);
            Four('ل', 0xFEDD); Four('م', 0xFEE1); Four('ن', 0xFEE5); Four('ه', 0xFEE9);
            Two('و', 0xFEED); Two('ى', 0xFEEF); Four('ي', 0xFEF1);
        }

        static bool Transparent(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool Tatweel(char c) => c == 'ـ';
        static bool Letter(char c) => Forms.ContainsKey(c) || Tatweel(c);
        static bool JoinsForward(char c) => Tatweel(c) || (Forms.TryGetValue(c, out var f) && f[2] != '\0');
        public static bool IsRtl(char c) => (c >= '֐' && c <= 'ࣿ') || (c >= 'ﭐ' && c <= '﻿');

        static char LamAlef(char alef, bool final)
        {
            switch (alef)
            {
                case 'آ': return final ? 'ﻶ' : 'ﻵ';
                case 'أ': return final ? 'ﻸ' : 'ﻷ';
                case 'إ': return final ? 'ﻺ' : 'ﻹ';
                case 'ا': return final ? 'ﻼ' : 'ﻻ';
            }
            return '\0';
        }

        /// Logical text in, joined letters out, still in logical order.
        public static string Join(string s)
        {
            var o = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Letter(c) || Tatweel(c)) { o.Append(c); continue; }
                int p = i - 1; while (p >= 0 && Transparent(s[p])) p--;
                int n = i + 1; while (n < s.Length && Transparent(s[n])) n++;
                bool fromPrev = p >= 0 && Letter(s[p]) && JoinsForward(s[p]);
                if (c == 'ل' && n < s.Length && LamAlef(s[n], false) != '\0')
                {
                    o.Append(LamAlef(s[n], fromPrev));
                    for (int k = i + 1; k < n; k++) o.Append(s[k]);
                    i = n; continue;
                }
                bool toNext = n < s.Length && Letter(s[n]) && JoinsForward(c);
                var f = Forms[c];
                char g = fromPrev && toNext && f[3] != '\0' ? f[3]
                       : fromPrev && f[1] != '\0' ? f[1]
                       : toNext && f[2] != '\0' ? f[2]
                       : f[0];
                o.Append(g);
            }
            return o.ToString();
        }

        /// Text for a left-to-right renderer: Arabic lines are joined and reordered, lines with no right-to-left letters stay as they are (English UI).
        /// Each line is ordered on its own, so a two-line Arabic label keeps its first line on top.
        public static string Display(string logical)
        {
            if (string.IsNullOrEmpty(logical)) return logical ?? "";
            var lines = logical.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                bool rtl = false;
                foreach (char c in lines[i]) if (IsRtl(c)) { rtl = true; break; }
                if (rtl) lines[i] = Visual(lines[i]);
            }
            return string.Join("\n", lines);
        }

        /// Joined letters in visual (left to right) order for a right-to-left line.
        public static string Visual(string logical)
        {
            string s = Join(logical);
            var runs = new List<string>();
            var cur = new StringBuilder(); bool? curLtr = null;
            foreach (char c in s)
            {
                bool ltr = char.IsLetterOrDigit(c) && !IsRtl(c);
                bool neutral = !char.IsLetterOrDigit(c) && !IsRtl(c);
                if (neutral && curLtr == true && (c == '.' || c == ',' || c == ':' || c == '%' || c == '/')) ltr = true;
                else if (neutral) ltr = false;
                if (curLtr.HasValue && curLtr.Value != ltr) { runs.Add((curLtr.Value ? "L" : "R") + cur); cur.Clear(); }
                curLtr = ltr; cur.Append(c);
            }
            if (cur.Length > 0) runs.Add((curLtr == true ? "L" : "R") + cur);
            var o = new StringBuilder();
            for (int r = runs.Count - 1; r >= 0; r--)
            {
                string body = runs[r].Substring(1);
                if (runs[r][0] == 'L') o.Append(body);
                else for (int k = body.Length - 1; k >= 0; k--) o.Append(Mirror(body[k]));
            }
            return o.ToString();
        }

        static char Mirror(char c)
        {
            switch (c) { case '(': return ')'; case ')': return '('; case '[': return ']'; case ']': return '['; case '«': return '»'; case '»': return '«'; }
            return c;
        }
    }
}
