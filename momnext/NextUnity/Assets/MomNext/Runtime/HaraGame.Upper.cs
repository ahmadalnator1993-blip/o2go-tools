using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The upper level's pictures (Core/Upper.cs, HaraPalette.Upper.cs): how many cars a run shows, the washing line's
    /// length, the balloons bobbing, and the bunch the kid holds while they carry him over the street.
    public sealed partial class HaraGame
    {
        GameObject _kidBalloons;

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
                        var bp = t.Find("plank");
                        if (bp && bp.gameObject.activeSelf != (h.Type == HazType.Ramp)) bp.gameObject.SetActive(h.Type == HazType.Ramp);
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
