using UnityEngine;

namespace MomNext
{
    /// Decorative pieces (laundry, signs, balconies over the road) fade when they come between the camera and the runner.
    /// Interactive obstacles never use this, so they stay readable (Design/03-Art-Audio.md).
    public sealed class DecorFade : MonoBehaviour
    {
        public static Transform Runner; public static Camera Cam;
        public Material Faded;
        Renderer[] _r; Material[] _orig; bool _faded;

        void Awake() { _r = GetComponentsInChildren<Renderer>(); _orig = new Material[_r.Length]; for (int i = 0; i < _r.Length; i++) _orig[i] = _r[i].sharedMaterial; }

        void LateUpdate()
        {
            if (Runner == null || Cam == null || Faded == null) return;
            var c = Cam.transform.position; var p = Runner.position + Vector3.up;
            var b = _r.Length > 0 ? _r[0].bounds : new Bounds(transform.position, Vector3.one);
            for (int i = 1; i < _r.Length; i++) b.Encapsulate(_r[i].bounds);
            bool block = false;
            var ray = new Ray(c, (p - c).normalized);
            if (b.IntersectRay(ray, out float d) && d < Vector3.Distance(c, p) - 0.5f) block = true;
            if (block == _faded) return;
            _faded = block;
            for (int i = 0; i < _r.Length; i++) _r[i].sharedMaterial = block ? Faded : _orig[i];
        }
    }
}
