using UnityEngine;

namespace MomNext
{
    /// Acting layers (MomRunPose, ThobeLift, RunnerBody) add rotations on top of what the animator wrote this frame. When the
    /// animator does not write a bone (it was culled for a frame, the clip has no curve for that bone, or the state is in a
    /// transition), "rotation = extra * rotation" piles up frame after frame and the body or the hand spins (Ahmad's phone,
    /// 18 Dec: Mom twisting backwards with the slipper turning in her hand). A guard remembers what the layer wrote and the
    /// animated value under it, and puts the animated value back first whenever the animator left the bone untouched.
    public struct PoseGuard
    {
        Transform _t; Quaternion _base, _written; bool _have;

        public PoseGuard(Transform t) { _t = t; _base = _written = t ? t.localRotation : Quaternion.identity; _have = false; }

        /// Call before changing the bone this frame.
        public void Begin()
        {
            if (!_t) return;
            var now = _t.localRotation;
            if (_have && Quaternion.Angle(now, _written) < .01f) _t.localRotation = _base;   // nothing animated it since: undo ours
            _base = _t.localRotation;
        }

        /// Call after the layer is done with the bone this frame.
        public void End() { if (!_t) return; _written = _t.localRotation; _have = true; }

        /// Undo this frame's change (the layer eased out).
        public void Reset() { if (_t && _have) { _t.localRotation = _base; _have = false; } }
    }
}
