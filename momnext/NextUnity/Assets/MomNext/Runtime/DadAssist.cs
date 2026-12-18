using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    [DefaultExecutionOrder(290)]
    public sealed class DadAssist:MonoBehaviour
    {
        Transform kid;
        EndlessDirector run;
        RunnerActing.Chain adult,child;
        float side;
        Animator anim;
        static RunnerActing.Chain Arm(Transform root,string prefix){
            var arm=new RunnerActing.Chain();
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                if(t.name.EndsWith(prefix+"Arm"))arm.first=t;
                if(t.name.EndsWith(prefix+"ForeArm"))arm.mid=t;
                if(t.name.EndsWith(prefix+"Hand"))arm.last=t;
            }
            return arm;
        }
        public void Begin(Transform target,Animator actor,EndlessDirector state){
            kid=target;run=state;side=state.HeroId==Hero.Omar||target.position.x>0?-1:1;
            adult=Arm(transform,side>0?"Left":"Right");
            child=Arm(actor?actor.transform:target,side>0?"Right":"Left");
            anim=GetComponentInChildren<Animator>();
            if(anim&&anim.HasState(0,Animator.StringToHash("Run")))anim.Play("Run");
            Debug.Log("[Aid] Dad arm rigs "+(adult.last&&child.last));
        }
        void LateUpdate(){
            if(!kid||run==null||Time.deltaTime<=0)return;
            float w=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(6.75f-run.DadLeft,run.DadLeft)/.48f));
            var right=Vector3.right*side;
            transform.SetPositionAndRotation(kid.position+right*.82f-Vector3.forward*(1-w)*2.3f,Quaternion.identity);
            if(anim)anim.speed=Mathf.Clamp(run.Speed/9,1.14f,1.8f);
            if(!adult.first||!child.first||run.Runner.Sliding)return;
            var hand=Vector3.Lerp(child.first.position,adult.first.position,.46f)-Vector3.up*.245f+Vector3.forward*.18f;
            child.Aim(hand,-Vector3.forward-Vector3.up,w);
            adult.Aim(hand,Vector3.back+right*.24f,w);
        }
    }
}
