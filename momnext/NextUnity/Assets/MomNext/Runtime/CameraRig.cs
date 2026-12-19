using UnityEngine;

namespace MomNext
{
    /// Behind-and-above follow camera: speed-based field of view, small controlled shake, eases back when Mom is close.
    /// Reduced motion keeps the field of view stable and turns shake off.
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform Target;
        /// Lower and further back than before (6.2 high, 9.5 back): Mom, a few metres behind the kid, is in the picture,
        /// and the camera passes under the washing lines instead of through them.
        public Vector3 Offset = new Vector3(0, 5.3f, -10.8f);
        public float LookAhead = 5f;
        public bool ReducedMotion, NoShake;
        /// Visual ground height under the runner (endless rooftops). The runner's own jump height is never followed.
        public float BaseY;
        /// Round v4 (#20, the close chase): 0..1 swings the camera round beside the kid and looks back, so Mom on his heels
        /// is in the picture (HaraGame.Chase.cs eases it). Reduced motion leaves it straight.
        public float Turn;
        float _baseY;
        Camera _cam; float _shake, _near; Vector3 _vel, _kick;

        void Awake() { _cam = GetComponent<Camera>(); }
        public void Shake(float amount) { if (!NoShake && !ReducedMotion) _shake = Mathf.Max(_shake, amount); }
        /// A punch in one direction (a knock from the side pushes the picture the other way), springing back in a few frames.
        public void Kick(Vector3 dir) { if (!NoShake && !ReducedMotion) _kick = dir; }

        public void Follow(float speed, float gap, float dt, bool calm)
        {
            if (Target == null) return;
            _near = Mathf.MoveTowards(_near, gap < 42 ? 1 : 0, dt * 1.5f);
            var off = Offset + new Vector3(0, _near * .7f, -_near * 1.8f);
            float turn = ReducedMotion ? 0f : Mathf.Clamp01(Turn);
            if (turn > .001f) off = Quaternion.Euler(0, 42f * turn, 0) * off + new Vector3(0, -.8f * turn, 0);
            _baseY = Mathf.Lerp(_baseY, BaseY, Mathf.Clamp01(dt * 4f));
            var want = new Vector3(Target.position.x * .45f, _baseY, Target.position.z) + off;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _vel, .12f);
            var look = new Vector3(Target.position.x * .6f, 1.2f + _baseY, Target.position.z + LookAhead - _near * .8f - turn * (LookAhead + 2.5f));
            transform.rotation = Quaternion.LookRotation(look - transform.position);
            float fov = calm || ReducedMotion ? 60f : 60f + Mathf.Clamp((speed - 9.5f) * .55f, 0, 9);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, fov, dt * 3f);
            if (_kick.sqrMagnitude > 1e-5f) { transform.position += _kick; _kick = Vector3.Lerp(_kick, Vector3.zero, Mathf.Clamp01(dt * 14f)); }
            if (_shake > 0)
            {
                float t = Time.time * 31f;
                transform.position += new Vector3(Mathf.Sin(t) * _shake * .3f, Mathf.Sin(t * 1.3f) * _shake * .2f, 0);
                _shake = Mathf.MoveTowards(_shake, 0, dt * 1.6f);
            }
        }
    }
}
