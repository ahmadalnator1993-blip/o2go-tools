using UnityEngine;

namespace MomNext
{
    /// Behind-and-above follow camera: speed-based field of view, small controlled shake, eases back when Mom is close.
    /// Reduced motion keeps the field of view stable and turns shake off.
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0, 4.35f, -7.0f);
        public float LookAhead = 5.25f;
        public bool ReducedMotion, NoShake;
        /// Visual ground height under the runner (endless rooftops). The runner's own jump height is never followed.
        public float BaseY,PullBack,Grade,Air;
        float flight;
        float slope;
        float _baseY;
        Camera _cam; float _shake, _near; Vector3 _vel;

        void Awake() { _cam = GetComponent<Camera>(); }
        public void Shake(float amount) { if (!NoShake && !ReducedMotion) _shake = Mathf.Max(_shake, amount); }

        public void Follow(float speed, float gap, float dt, bool calm)
        {
            if (Target == null) return;
            _near = Mathf.MoveTowards(_near, gap < 42 ? 1 : 0, dt * 1.5f);
            flight=Mathf.MoveTowards(flight,ReducedMotion?0:Air,dt*3.8f);
            var off = Offset + new Vector3(0,.68f,-1.12f)*flight + new Vector3(0, _near * .7f, -_near * 1.8f);
            _baseY = Mathf.Lerp(_baseY, BaseY, Mathf.Clamp01(dt * (BaseY<_baseY?9f:6f)));
            off+=new Vector3(0,.32f,-3.14f)*(ReducedMotion?.42f:1)*PullBack;
            var want = new Vector3(Target.position.x * .46f, _baseY, Target.position.z) + off;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _vel, .092f);
            slope=Mathf.Lerp(slope,ReducedMotion?0:Grade*.52f,Mathf.Clamp01(dt*4));
            var look = new Vector3(Target.position.x * .49f, 1.06f + _baseY+slope-flight*.82f, Target.position.z + LookAhead - _near * .8f);
            transform.rotation = Quaternion.LookRotation(look - transform.position);
            float fov = calm || ReducedMotion ? 60f : 59f + flight*5 + Mathf.Clamp((speed - 9.5f) * .42f, 0, 6);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, fov, dt * 3f);
            if(ReducedMotion)_shake=0;
            if (_shake > 0)
            {
                float t = Time.time * 31f;
                transform.position += new Vector3(Mathf.Sin(t) * _shake * .3f, Mathf.Sin(t * 1.3f) * _shake * .2f, 0);
                _shake = Mathf.MoveTowards(_shake, 0, dt * 1.6f);
            }
        }
    }
}
