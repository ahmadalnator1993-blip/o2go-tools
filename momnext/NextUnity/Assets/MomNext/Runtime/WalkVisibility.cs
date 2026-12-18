using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    [DefaultExecutionOrder(250)]
    public sealed class WalkVisibility:MonoBehaviour
    {
        public GameObject[] Items;
        StreetLoop loop;
        CameraRig cameraRig;
        sealed class Actor
        {
            public Quaternion rest;
            public Vector3 home;
            public bool pet,point,flinch;
            public Transform head;
            public Animator anim;
            public RunnerActing.Chain arm;
            public Actor(GameObject go){
                string id=go.name;
                home=go.transform.localPosition;rest=go.transform.localRotation;
                pet=id.StartsWith("Walk_pet_");
                point=id=="Walk_aunt"||id=="Walk_dad"||id=="Walk_uncle";
                flinch=id=="Walk_grandpa"||id=="Walk_neighbor"||id=="Walk_shopkeeper";
                anim=go.GetComponentInChildren<Animator>(true);
                if(pet||!anim)return;
                string side=home.x>0?"Right":"Left";
                foreach(var t in go.GetComponentsInChildren<Transform>(true)){
                    bool Is(string suffix)=>t.name.EndsWith(suffix,System.StringComparison.OrdinalIgnoreCase);
                    if(Is("Head"))head=t;
                    if(Is(side+"Arm"))arm.first=t;
                    if(Is(side+"ForeArm"))arm.mid=t;
                    if(Is(side+"Hand"))arm.last=t;
                }
            }
            public void React(Transform root,Vector3 runner,float distance,bool reduced){
                float w=reduced?0:ChaseBeat.Audience(distance);
                if(w<=0){root.localPosition=home;root.localRotation=rest;return;}
                float beat=Mathf.Sin(Time.time*12+home.z);
                float recoil=Mathf.Max(0,1-Mathf.Abs(distance)/4);
                var away=Vector3.right*Mathf.Sign(home.x);
                root.localPosition=home+away*(w*recoil*(pet?.30f:flinch?.22f:.06f))
                    +Vector3.up*(pet?.18f*w*recoil:0);
                var to=runner-root.position;to.y=0;
                if(to.sqrMagnitude<.001f)return;
                root.localRotation=Quaternion.Slerp(rest,Quaternion.Inverse(root.parent.rotation)*Quaternion.LookRotation(to),w);
                if(!head||!anim||!anim.isInitialized||anim.speed==0)return;
                var side=root.right*(home.x>0?1:-1);
                Vector3 goal=point?head.position+root.forward*.6f-Vector3.up*.19f:
                    flinch?head.position+side*.12f+root.forward*.19f:
                    head.position+side*(.34f+.10f*beat)+Vector3.up*.13f;
                arm.Aim(goal,side-Vector3.up*2,w);
            }
        }
        Actor[] people;
        void Start(){
            loop=GetComponent<StreetLoop>();
            if(DecorFade.Cam)cameraRig=DecorFade.Cam.GetComponent<CameraRig>();
            people=new Actor[Items.Length];
            for(int i=0;i<Items.Length;i++){
                var item=Items[i];
                if(item&&!item.name.StartsWith("Walk_prop_")&&!item.name.StartsWith("Walk_ride_"))
                    people[i]=new Actor(item);
            }
        }
        void LateUpdate(){
            if(!loop||!loop.Runner||Time.deltaTime<=0)return;
            if(!cameraRig&&DecorFade.Cam)cameraRig=DecorFade.Cam.GetComponent<CameraRig>();
            var runner=loop.Runner.position;
            for(int i=0;i<Items.Length;i++){
                var item=Items[i];if(!item)continue;
                float delta=item.transform.position.z-runner.z;
                bool show=delta> -15&&delta<55;
                if(show!=item.activeSelf)item.SetActive(show);
                if(show)people[i]?.React(item.transform,runner,delta,cameraRig&&cameraRig.ReducedMotion);
            }
        }
    }
}
