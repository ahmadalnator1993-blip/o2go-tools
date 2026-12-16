using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public sealed class Beat { public float Start, End; public string Id, Cue; public bool Safe; }
    public sealed class Route { public string Id; public int Entry; public Act[] Actions; public int Bonus; }

    /// Design/Hara.json as typed data.
    public sealed class HaraData
    {
        public float Duration;
        public List<Beat> Beats = new List<Beat>();
        public List<Route> Routes = new List<Route>();

        public static HaraData FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var d = new HaraData { Duration = F(root["duration"]) };
            foreach (Dictionary<string, object> b in (List<object>)root["beats"])
                d.Beats.Add(new Beat { Start = F(b["start"]), End = F(b["end"]), Id = (string)b["id"], Cue = (string)b["cue"], Safe = (bool)b["safe"] });
            foreach (Dictionary<string, object> r in (List<object>)root["routes"])
            {
                var acts = new List<Act>();
                foreach (string a in (List<object>)r["actions"]) acts.Add(ParseAct(a));
                d.Routes.Add(new Route { Id = (string)r["id"], Entry = (int)F(r["entry"]), Actions = acts.ToArray(), Bonus = (int)F(r["bonus"]) });
            }
            d.Validate();
            return d;
        }

        static float F(object o) => Convert.ToSingle(o, System.Globalization.CultureInfo.InvariantCulture);

        public static Act ParseAct(string a)
        {
            switch (a)
            {
                case "jump": return Act.Jump;
                case "slide": return Act.Slide;
                case "move": return Act.Left;   // "move" = change lane; direction comes from the authored obstacle
                default: throw new FormatException("unknown action " + a);
            }
        }

        public Beat BeatAt(float t)
        {
            foreach (var b in Beats) if (t >= b.Start && t < b.End) return b;
            return Beats[Beats.Count - 1];
        }

        public Beat Get(string id) { foreach (var b in Beats) if (b.Id == id) return b; throw new KeyNotFoundException(id); }
        public Route RouteById(string id) { foreach (var r in Routes) if (r.Id == id) return r; throw new KeyNotFoundException(id); }

        /// Beats must be contiguous from 0 to Duration, and each route has three actions.
        public void Validate()
        {
            float t = 0;
            foreach (var b in Beats)
            {
                if (Math.Abs(b.Start - t) > 1e-3) throw new FormatException("gap before beat " + b.Id);
                if (b.End <= b.Start) throw new FormatException("empty beat " + b.Id);
                t = b.End;
            }
            if (Math.Abs(t - Duration) > 1e-3) throw new FormatException("beats end at " + t + " not " + Duration);
            foreach (var r in Routes) if (r.Actions.Length != 3) throw new FormatException("route " + r.Id + " needs 3 actions");
        }
    }

    public sealed class VoiceLine { public string Id, Speaker, Event, Delivery, Ar, En; }

    /// Design/Voices.csv. Lines are recorded with consent; until then the game shows the text as a bubble.
    public sealed class VoiceTable
    {
        public readonly List<VoiceLine> Lines = new List<VoiceLine>();
        public static VoiceTable FromCsv(string csv)
        {
            var t = new VoiceTable();
            var rows = csv.Replace("\r", "").Split('\n');
            for (int i = 1; i < rows.Length; i++)
            {
                if (rows[i].Trim().Length == 0) continue;
                var c = rows[i].Split(',');
                if (c.Length < 6) throw new FormatException("voice row " + i + " has " + c.Length + " columns");
                t.Lines.Add(new VoiceLine { Id = c[0], Speaker = c[1], Event = c[2], Delivery = c[3], Ar = c[4], En = string.Join(",", c, 5, c.Length - 5) });
            }
            return t;
        }
        public VoiceLine ForEvent(string ev) { foreach (var l in Lines) if (l.Event == ev) return l; return null; }
    }
}
