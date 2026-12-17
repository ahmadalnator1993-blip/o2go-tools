using UnityEngine;
namespace MomNext
{
    // The simulation drives distance and lane changes. Keep the animated skeleton on its runner.
    public sealed class RunAnchor:MonoBehaviour
    {
        public Transform Hip;
        public Vector3 Rest;
        void LateUpdate(){
            if(!Hip||!transform.parent)return;
            var parent=transform.parent;
            var p=parent.InverseTransformPoint(Hip.position);
            p.x=Rest.x+Mathf.Clamp(p.x-Rest.x,-.085f,.085f);
            p.z=Rest.z+Mathf.Clamp(p.z-Rest.z,-.1f,.1f);
            Hip.position=parent.TransformPoint(p);
        }
    }
}
