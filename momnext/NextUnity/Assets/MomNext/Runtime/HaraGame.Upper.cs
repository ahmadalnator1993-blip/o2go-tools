using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The upper level's pictures (Core/Upper.cs, HaraPalette.Upper.cs): how many cars a run shows, the washing line's
    /// length, the balloons bobbing, and the bunch the kid holds while they carry him over the street.
    public sealed partial class HaraGame
    {
        GameObject _kidBalloons;
        static readonly string[] RoofThingNames = { "dish", "tank", "sign" };
        int _horns;

        /// An oncoming minibus honks before it drives into view (Core EndlessDirector "minibus_horn"): the horn, a buzz, and
        /// the first two times a word on screen.
        void MinibusHorn(string lane)
        {
            Sfx("warn", .9f); Haptics.Buzz(); CamRig.Shake(.12f);
            if (++_horns <= 2) Hud.CueKey("street_minibus", 1.6f);
        }

        void UpperView(Hazard h, GameObject g)
        {
            var t = g.transform;
            switch (h.Type)
            {
                case HazType.Car:
                case HazType.Ramp:
                    if (h.Bus)
                    {
                        int nb = Mathf.Min(HaraPalette.MaxBuses, Upper.Buses(h.Length));
                        for (int i = 0; i < HaraPalette.MaxBuses; i++)
                        {
                            var c = t.Find("bus" + i);
                            if (c && c.gameObject.activeSelf != (i < nb)) c.gameObject.SetActive(i < nb);
                        }
                        bool steps = h.Tag == "bus_stairs";   // runner study v3: the stairs street way up instead of the ladder
                        var bp = t.Find("plank");
                        if (bp && bp.gameObject.activeSelf != (h.Type == HazType.Ramp && !steps)) bp.gameObject.SetActive(h.Type == HazType.Ramp && !steps);
                        var bs = t.Find("stairs");
                        if (bs && bs.gameObject.activeSelf != (h.Type == HazType.Ramp && steps)) bs.gameObject.SetActive(h.Type == HazType.Ramp && steps);
                        break;
                    }
                    {
                        int n = Mathf.Min(HaraPalette.MaxCars, Upper.Cars(h.Length));
                        for (int i = 0; i < HaraPalette.MaxCars; i++)
                        {
                            var c = t.Find("car" + i);
                            if (c && c.gameObject.activeSelf != (i < n)) c.gameObject.SetActive(i < n);
                        }
                        var p = t.Find("plank");
                        if (p && p.gameObject.activeSelf != (h.Type == HazType.Ramp)) p.gameObject.SetActive(h.Type == HazType.Ramp);
                        break;
                    }
                case HazType.Line:
                    {
                        var p1 = t.Find("pole1"); if (p1) p1.localPosition = new Vector3(0, 0, h.Length);
                        var rope = t.Find("rope"); if (rope) rope.localScale = new Vector3(1, 1, h.Length);
                        var pegs = t.Find("pegs");
                        if (pegs) foreach (Transform k in pegs) { bool on = k.localPosition.z < h.Length - .6f; if (k.gameObject.activeSelf != on) k.gameObject.SetActive(on); }
                        break;
                    }
                case HazType.Minibus:
                    {   // runner study v3: it drives at the kid on top of the street's own speed, wheels turning, lights flashing
                        float v = _e != null ? Mathf.Max(1f, _e.GroundSpeed) : 15f;
                        float tta = h.Resolved ? 0f : Mathf.Max(0f, h.Dist / v);
                        t.position += new Vector3(0, 0, tta * MomNext.Core.Street.MinibusSpeed);   // the field Street is the EndlessStreet view
                        var wheels = t.Find("wheels");
                        if (wheels) foreach (Transform w in wheels) w.localRotation = Quaternion.Euler(Time.time * -720f, 0, 0);
                        var lights = t.Find("lights");
                        bool on = tta > 2.2f || Mathf.Repeat(Time.time * 5f, 1f) < .65f;
                        if (lights && lights.gameObject.activeSelf != on) lights.gameObject.SetActive(on);
                        break;
                    }
                case HazType.RoofThing:
                    {   // up on the bus roof; the tag names which ("roof_dish", "roof_tank", "roof_sign")
                        t.position += new Vector3(0, h.Height, 0);
                        string want = h.Tag.StartsWith("roof_") ? h.Tag.Substring(5) : "tank";
                        foreach (var n in RoofThingNames)
                        {
                            var c = t.Find(n);
                            if (c && c.gameObject.activeSelf != (n == want)) c.gameObject.SetActive(n == want);
                        }
                        break;
                    }
                case HazType.Balloon:
                    {
                        var b = t.Find("bunch");
                        if (b) b.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2.2f + h.Id) * .08f, 0);
                        bool taken = h.Resolved && h.Dist < .8f && _e != null && _e.Runner.Floating;
                        if (b && b.gameObject.activeSelf == taken) b.gameObject.SetActive(!taken);
                        break;
                    }
            }
        }

        /// While the balloons carry him, he holds a bunch of them over his hands.
        void KidBalloons(RunnerSim r)
        {
            bool on = r.Floating && Art && Kid;
            if (on && _kidBalloons == null)
            {
                _kidBalloons = new GameObject("KidBalloons");
                _kidBalloons.transform.SetParent(Kid, false);
                Art.Balloons(_kidBalloons.transform, .8f);
                // the strings meet at 1.35 m * 0.8; his hands are up at LineReach
                _kidBalloons.transform.localPosition = new Vector3(0, RunRules.LineReach - 1.35f * .8f, 0);
            }
            if (_kidBalloons && _kidBalloons.activeSelf != on) _kidBalloons.SetActive(on);
            if (on) _kidBalloons.transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 3f) * 4f, 0, Mathf.Sin(Time.time * 2.3f) * 5f);
        }
    }
}
