using UnityEngine;
namespace MomNext
{
    // The simulation drives distance and lane changes. Keep the animated skeleton on its runner.
    public sealed class RunAnchor:MonoBehaviour
    {
        public Transform Hip,Head;
        public Vector3 Forward;
        Animator animator;
        void Awake(){animator=GetComponent<Animator>();}
        public Vector3 Rest;
        void LateUpdate(){
            if(!Hip||!transform.parent)return;
            var parent=transform.parent;
            var p=parent.InverseTransformPoint(Hip.position);
            p.x=Rest.x+Mathf.Clamp(p.x-Rest.x,-.085f,.085f);
            p.z=Rest.z+Mathf.Clamp(p.z-Rest.z,-.1f,.1f);
            Hip.position=parent.TransformPoint(p);
            if(Head&&animator&&animator.isInitialized&&!animator.IsInTransition(0)&&animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")){
                var face=Vector3.ProjectOnPlane(Head.TransformDirection(Forward),parent.up);
                if(face.sqrMagnitude>.05f){
                    float yaw=Vector3.SignedAngle(parent.forward,face,parent.up);
                    float excess=yaw-Mathf.Clamp(yaw,-15f,20f);
                    Hip.rotation=Quaternion.AngleAxis(-excess*.65f,parent.up)*Hip.rotation;
                    Head.rotation=Quaternion.AngleAxis(-excess*.35f,parent.up)*Head.rotation;
                }
            }
        }
    }
}
