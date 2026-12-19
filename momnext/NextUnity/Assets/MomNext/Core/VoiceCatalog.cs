// Voice hooks (rush5): every line the run's speech bubbles show, each under a key that names its recording. The game makes
// no voices: Ahmad records a line and drops it in as Resources/Audio/voice/<key>.ogg (momnext/VOICE-LINES.md lists every key
// with its Arabic words), and Runtime/VoiceLines.cs plays it when its line shows; a line with no recording stays silent.
// The bubbles are given text, so the catalogue also answers "which key is this line" from the text in any language.
using System.Collections.Generic;

namespace MomNext.Core
{
    public static class VoiceCatalog
    {
        public sealed class Line
        {
            public string Key, Speaker, Ar;
            public bool Girl;   // the girl's version of a line that changes with her
        }

        /// The ending's and the revive's spoken lines (EndingText), the play study's and the HUD's (UiText), and the start count.
        static readonly string[] EndingKeys = { "v_gotcha", "v_ouch", "v_didnt", "v_intro_0", "v_intro_1", "v_intro_2", "v_sorry", "v_aunt", "v_uncle" };
        static readonly string[][] UiKeys =
        {
            new[] { "play_shout_boy", "mom" }, new[] { "play_shout_girl", "mom" }, new[] { "play_teta_mom", "mom" }, new[] { "play_cat_trip", "mom" },
            new[] { "meter_chat_mom", "mom" }, new[] { "excuse_used", "kid" }, new[] { "play_teta_hello", "teta" },
            new[] { "play_auntie_shout", "auntie" }, new[] { "play_auntie_shout_girl", "auntie" }, new[] { "play_auntie_wave", "auntie" },
            new[] { "countdown", "kid" },
        };

        static List<Line> _all;

        /// Every line once, in a fixed order: the cast's (cast_N), Mom's chase lines (chase_N), the ending's (v_*), the play
        /// study's and the HUD's (their UiText key). A line with a girl's version has a second key ending in _g.
        public static IReadOnlyList<Line> All
        {
            get
            {
                if (_all != null) return _all;
                var l = new List<Line>();
                for (int n = 1; n <= CastLines.Count; n++)
                {
                    string b = CastLines.Line(n, Lang.Ar, false), g = CastLines.Line(n, Lang.Ar, true);
                    if (string.IsNullOrEmpty(b)) continue;
                    l.Add(new Line { Key = "cast_" + n, Speaker = CastLines.Speaker(n), Ar = b });
                    if (g != b) l.Add(new Line { Key = "cast_" + n + "_g", Speaker = CastLines.Speaker(n), Ar = g, Girl = true });
                }
                for (int n = 1; n <= ChaseLines.Count; n++)
                {
                    string b = ChaseLines.Line(n, Lang.Ar, false), g = ChaseLines.Line(n, Lang.Ar, true);
                    if (string.IsNullOrEmpty(b)) continue;
                    l.Add(new Line { Key = "chase_" + n, Speaker = ChaseLines.Speaker(n), Ar = b });
                    if (g != b) l.Add(new Line { Key = "chase_" + n + "_g", Speaker = ChaseLines.Speaker(n), Ar = g, Girl = true });
                }
                foreach (var k in EndingKeys)
                {
                    string b = EndingText.Get(k, Lang.Ar, false), g = EndingText.Get(k, Lang.Ar, true);
                    string who = k == "v_gotcha" || k.StartsWith("v_intro") ? "mom" : k == "v_aunt" ? "aunt" : k == "v_uncle" ? "uncle" : "kid";
                    l.Add(new Line { Key = k, Speaker = who, Ar = b });
                    if (g != b) l.Add(new Line { Key = k + "_g", Speaker = who, Ar = g, Girl = true });
                }
                foreach (var u in UiKeys) l.Add(new Line { Key = u[0], Speaker = u[1], Ar = UiText.Get(u[0], Lang.Ar), Girl = u[0].EndsWith("_girl") });
                return _all = l;
            }
        }

        /// The line's own words in a language (the girl's version for a _g key).
        public static string Text(Line line, Lang lang)
        {
            string k = line.Key;
            if (k.StartsWith("cast_")) return CastLines.Line(Num(k, 5), lang, line.Girl);
            if (k.StartsWith("chase_")) return ChaseLines.Line(Num(k, 6), lang, line.Girl);
            if (k.StartsWith("v_")) return EndingText.Get(line.Girl ? k.Substring(0, k.Length - 2) : k, lang, line.Girl);
            return UiText.Get(k, lang);
        }

        static int Num(string key, int from)
        {
            int n = 0;
            for (int i = from; i < key.Length && key[i] >= '0' && key[i] <= '9'; i++) n = n * 10 + (key[i] - '0');
            return n;
        }

        static Lang _mapLang = (Lang)(-1);
        static Dictionary<string, string> _map;

        /// The key of the line whose words in this language are `text` (the first one, if two lines read the same), or null.
        public static string KeyFor(string text, Lang lang)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (_map == null || _mapLang != lang)
            {
                _map = new Dictionary<string, string>();
                foreach (var line in All)
                {
                    var t = Text(line, lang);
                    if (!string.IsNullOrEmpty(t) && !_map.ContainsKey(t)) _map[t] = line.Key;
                }
                _mapLang = lang;
            }
            return _map.TryGetValue(text, out var k) ? k : null;
        }
    }
}
