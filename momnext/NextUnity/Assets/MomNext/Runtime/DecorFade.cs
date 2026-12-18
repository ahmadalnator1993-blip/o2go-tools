using UnityEngine;

namespace MomNext
{
    /// Decorative pieces (laundry, signs, balconies over the road) fade when they come between the camera and the runner.
    /// Interactive obstacles never use this, so they stay readable (Design/03-Art-Audio.md).
    public sealed class DecorFade : MonoBehaviour
    {
        public static Transform Runner; public static Camera Cam;
        public Material Faded;
        Renderer[] _r; Material[][] _orig; Material[][] _fade; bool _faded;

        Quaternion resting;
        bool fabric;
        CameraRig rig;
        void Update(){
            if(!fabric||!Runner)return;
            if(!rig&&Cam)rig=Cam.GetComponent<CameraRig>();
            if(QualityTiers.Tier==0||(rig&&rig.ReducedMotion)||Mathf.Abs(Runner.position.z-transform.position.z)>49){
                transform.localRotation=resting;return;
            }
            transform.localRotation=resting*Quaternion.Euler(2.75f*Mathf.Sin(Time.time*2+transform.position.z),0,0);
        }
        void Awake()
        {
            resting=transform.localRotation;
            var id=name.ToLowerInvariant();
            fabric=id.Contains("laundry")||id.Contains("bunting")||id.Contains("highline");
            _r = GetComponentsInChildren<Renderer>(); _orig = new Material[_r.Length][]; _fade = new Material[_r.Length][];
            for (int i = 0; i < _r.Length; i++)
            {   // kit models carry several materials each: every slot fades, not just the first
                _orig[i] = _r[i].sharedMaterials; _fade[i] = new Material[_orig[i].Length];
            }
        }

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
            for (int i = 0; i < _r.Length; i++)
            {
                if (block) { for (int k = 0; k < _fade[i].Length; k++) _fade[i][k] = Faded; _r[i].sharedMaterials = _fade[i]; }
                else _r[i].sharedMaterials = _orig[i];
            }
        }
    }
}
