using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Mom never runs through the street (Ahmad, 18 Dec: «لازم الام كمان تنط فوق للحواجز ما تخترقهم»). She follows the
    /// kid's line, steps into a free lane ahead of anything tall (a wall, a stall, a crowd, a neighbour), jumps what is low
    /// (a box, a melon, a gap, a puddle) with her Jump clip while she keeps the slipper up and the hem gathered, and ducks
    /// under what hangs (a rug, a washing line across the whole alley). Things she has passed go out of the picture so a
    /// stall never stands between her and the camera. Picture only: the director's rules do not move.
    public sealed partial class HaraGame
    {
        float _momJumpT = -1, _momDuck, _momLaneX; bool _momLaneSet; int _momLogs; readonly System.Collections.Generic.HashSet<int> _momPassed = new System.Collections.Generic.HashSet<int>(); ThobeLift _momHem; bool _momHemLooked;
        const float MomJumpLen = .7f, MomJumpHigh = 1.15f;

        static bool MomJumps(HazType t) => (Moves.Jump(t) && t != HazType.Car) || t == HazType.Melon || t == HazType.Ball || t == HazType.Cat || t == HazType.Food;
        static bool MomDucks(HazType t) => Moves.Slide(t);
        static bool MomAvoids(HazType t) => t == HazType.Car || t == HazType.Ramp || t == HazType.Wall || t == HazType.Stall || t == HazType.Crowd || t == HazType.Dabke || t == HazType.Dad || t == HazType.Hide;

        /// Where Mom runs this frame (x and the lift over the ground) for the endless chase.
        Vector3 MomPath(RunnerSim r, float groundY, float momZ, float dt)
        {
            if (!_momLaneSet) { _momLaneX = Mom.position.x; _momLaneSet = true; }
            float follow = r.X * .7f;
            int want = 0; float best = 99;
            for (int l = 0; l < 3; l++) { float d = Mathf.Abs(RunRules.LaneX(l) - follow); if (d < best) { best = d; want = l; } }

            // a tall thing in her lane soon: pick the nearest lane that is clear for the next few metres
            bool Blocked(int lane)
            {
                foreach (var h in _e.Hazards)
                {
                    if (!MomAvoids(h.Type) || (!h.AllLanes && h.Lane != lane)) continue;
                    float rel = _z + h.Dist - momZ;
                    if (rel > -.9f - h.Length && rel < 7f + h.RampLen) return true;   // a run of cars: the whole run
                }
                return false;
            }
            float x = follow;
            if (Blocked(want))
            {
                int pick = -1; float pd = 99;
                for (int l = 0; l < 3; l++) if (!Blocked(l)) { float d = Mathf.Abs(RunRules.LaneX(l) - Mom.position.x); if (d < pd) { pd = d; pick = l; } }
                if (pick >= 0) x = RunRules.LaneX(pick);
            }
            _momLaneX = Mathf.MoveTowards(_momLaneX, x, dt * 7f);
            float mx = Mathf.Lerp(Mom.position.x, _momLaneX, Mathf.Clamp01(dt * 8));

            // low things right in front of her: jump; hanging ones across her path: duck
            bool duck = false;
            bool free = _e.MomDown <= 0 && _e.MomStop <= 0 && !_momOnPhone;
            if (_momJumpT < 0 && free)
                foreach (var h in _e.Hazards)
                {
                    if (h.Type == HazType.Throw || h.Type == HazType.Pickup) continue;
                    bool inPath = h.AllLanes || Mathf.Abs((h.AllLanes ? 0 : RunRules.LaneX(h.Lane)) - mx) < 1.1f;
                    if (!inPath) continue;
                    float rel = _z + h.Dist - momZ;
                    if (MomJumps(h.Type) && rel > .1f && rel < Mathf.Max(2f, _e.GroundSpeed * .3f)) { _momJumpT = 0; if (_momLogs++ < 12) Debug.Log($"[MomNext] Mom jumps {h.Type} rel={rel:0.0} speed={_e.GroundSpeed:0.0}"); break; }
                }
            foreach (var h in _e.Hazards)
            {
                if (!MomDucks(h.Type)) continue;
                bool inPath = h.AllLanes || Mathf.Abs(RunRules.LaneX(h.Lane) - mx) < 1.1f;
                float rel = _z + h.Dist - momZ;
                if (free && inPath && rel > -.6f && rel < 1.6f) { duck = true; break; }
            }
            _momDuck = Mathf.MoveTowards(_momDuck, duck ? 1 : 0, dt * 7);

            float lift = 0;
            if (_momJumpT >= 0)
            {
                _momJumpT += dt; float u = _momJumpT / MomJumpLen;
                if (u >= 1) { _momJumpT = -1; if (MomRig) MomRig.Play("Run", .08f); }
                else { lift = Mathf.Sin(u * Mathf.PI) * MomJumpHigh; if (MomRig && MomRig.Has("Jump") && u < .1f) MomRig.Play("Jump", .05f); }
            }
            bool air = _momJumpT >= 0;
            if (_momLogs < 24)
                foreach (var h in _e.Hazards)
                {
                    if (!MomJumps(h.Type) || _momPassed.Contains(h.Id)) continue;
                    float rel = _z + h.Dist - momZ;
                    if (rel > 0) continue;
                    _momPassed.Add(h.Id); _momLogs++;
                    Debug.Log($"[MomNext] Mom passes {h.Type} lane={h.Lane} all={h.AllLanes} momX={mx:0.0} lift={lift:0.00} jumping={air} free={free} speed={_e.GroundSpeed:0.0}");
                }
            if (!_momPoseLooked && Mom) { _momPoseLooked = true; _momPose = Mom.GetComponentInChildren<MomRunPose>(); }
            if (_momPose) _momPose.Airborne = air;
            if (!_momHemLooked && Mom) { _momHemLooked = true; _momHem = Mom.GetComponentInChildren<ThobeLift>(); }
            if (_momHem) _momHem.Airborne = air;
            // ducking: she bends forward and bobs down (her model has no slide clip)
            Mom.localScale = new Vector3(1, 1 - .22f * _momDuck, 1);
            return new Vector3(mx, groundY + lift, momZ);
        }

        /// A hazard view she has already passed leaves the picture, so it never covers her from the camera behind her.
        /// Tall things (a wall, a stall, a rug or washing line, a crowd) go just before she reaches them, so the camera
        /// behind her never looks through one; low ones go once they are under her heels.
        bool BehindMom(Vector3 at, HazType t) => _chase == null && _e != null && Mom && at.z < Mom.position.z + (Tall(t) ? .3f : -.15f);

        /// A tall prop (stall, hanging rug, wall) is hidden once any part of it reaches Mom, not only its middle:
        /// a deep stall or a rug seen from the chase camera otherwise covers her while its centre is still ahead.
        bool BehindMom(GameObject g, HazType t) => BehindMom(g, t, 0);
        bool BehindMom(GameObject g, HazType t, float length)
        {
            var at = g.transform.position + new Vector3(0, 0, length);   // a run of cars or a washing line goes once its far end is behind her
            if (BehindMom(at, t)) return true;
            if (length > 0) return false;
            if (!Tall(t) || _chase != null || _e == null || !Mom || !g.activeSelf) return false;
            float momZ = Mom.position.z;
            if (at.z > momZ + 4f) return false;
            _rends.Clear(); g.GetComponentsInChildren(false, _rends);
            foreach (var r in _rends) if (r.enabled && r.bounds.min.z < momZ + .45f) return true;
            return false;
        }
        readonly System.Collections.Generic.List<Renderer> _rends = new();
        static bool Tall(HazType t) => MomAvoids(t) || MomDucks(t);
    }
}
