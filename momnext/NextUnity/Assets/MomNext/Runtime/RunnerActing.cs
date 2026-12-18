using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        RunnerActing acting;
        void BindActing(int id){
            if(!KidRig.Anim)return;
            var a=KidRig.Anim.gameObject;
            acting=a.GetComponent<RunnerActing>();
            if(!acting)acting=a.AddComponent<RunnerActing>();
            acting.Bind(Kid,id);
        }
        void ActRun(RunnerSim runner){
            if(!acting)return;
            acting.Lean=Mathf.Clamp(RunRules.LaneX(runner.Lane)-runner.X,-1,1);
            acting.Ride=mount&&mount.activeSelf?mounted:0;
            acting.Hanging=_e!=null&&(_e.Gripping||_e.HoldingBalloons)&&!_e.Finished;acting.Air=runner.Airborne;acting.jump=ChaseBeat.JumpPhase(runner);
            acting.Slide=runner.Sliding;
            if(!runner.Airborne)acting.Vault=false;
            else if(_e!=null)foreach(var h in _e.Hazards)
                if(!h.Resolved&&Moves.Jump(h.Type)&&h.Dist>0&&h.Dist<9&&(h.AllLanes||runner.Lane==h.Lane)){acting.Vault=true;break;}
            acting.Reduced=CamRig.ReducedMotion;
            acting.Preview=false;
        }
    }
    [DefaultExecutionOrder(220)]
    public sealed class RunnerActing:MonoBehaviour
    {
        public float Lean,jump;
        public bool Hanging,Air,Slide,Preview,Reduced,Vault,HomePose;
        public int Ride;
        Transform basis,head,body,hip;
        Animator anim;
        int style,previous;
        bool airborne;
        float bank,landing,weight,elapsed;
        SkinnedMeshRenderer face;
        int fear=-1,warningId=-1;
        float nextLook,lookTime=2,taunt;
        public void Taunt(){if(!Reduced)taunt=.72f;}
        float scared,sideLook;
        public void Fright(float side){
            scared=1.13f;sideLook=side<0?-1:1;lookTime=0;nextLook=elapsed+4.2f;
        }
        public void Alert(int id){
            if(id==warningId)return;
            warningId=id;if(lookTime>1.35f)nextLook=0;
        }
        public struct Chain{
            public Transform first,mid,last;
            public void Aim(Vector3 end,Vector3 pole,float weight){
                if(!first||!mid||!last||weight<.001f)return;
                Vector3 start=first.position,axis=end-start;
                float a=(start-mid.position).magnitude,b=(mid.position-last.position).magnitude;
                if(a<.01f||b<.01f||axis.sqrMagnitude<.0001f)return;
                float d=Mathf.Clamp(axis.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);
                axis.Normalize();
                float u=(a*a-b*b+d*d)/(2*d);
                Vector3 bend=Vector3.ProjectOnPlane(pole,axis).normalized;
                Vector3 elbow=axis*u+bend*Mathf.Sqrt(Mathf.Max(0,a*a-u*u));
                var q=Quaternion.FromToRotation(mid.position-start,elbow);
                first.rotation=Quaternion.Slerp(Quaternion.identity,q,weight)*first.rotation;
                q=Quaternion.FromToRotation(last.position-mid.position,start+axis*d-mid.position);
                mid.rotation=Quaternion.Slerp(Quaternion.identity,q,weight)*mid.rotation;
            }
        }
        Chain[] arms,legs;
        public void Bind(Transform root,int id){
            basis=root;style=id;elapsed=0;Preview=true;weight=bank=landing=Lean=0;Ride=previous=0;
            if(anim)return;
            anim=GetComponent<Animator>();
            var nodes=GetComponentsInChildren<Transform>(true);
            Transform Bone(string s){
                foreach(var t in nodes)if(t.name.EndsWith(s,System.StringComparison.OrdinalIgnoreCase))return t;
                return null;
            }
            foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(!r.sharedMesh)continue;
                int index=r.sharedMesh.GetBlendShapeIndex("Startled");
                if(index>=0){face=r;fear=index;break;}
            }
            nextLook=2.1f+.11f*(style%5);
            head=Bone("Head");body=Bone("Spine2");hip=Bone("Hips");
            arms=new Chain[2];legs=new Chain[2];
            for(int i=0;i<2;i++){
                string side=i==0?"Left":"Right";
                arms[i]=new Chain{first=Bone(side+"Arm"),mid=Bone(side+"ForeArm"),last=Bone(side+"Hand")};
                legs[i]=new Chain{first=Bone(side+"UpLeg"),mid=Bone(side+"Leg"),last=Bone(side+"Foot")};
            }
        }
        void LateUpdate(){
            if(!anim||!anim.isInitialized||!basis||!hip||Time.deltaTime<=0||anim.speed==0)return;
            float dt=Time.deltaTime;elapsed+=dt;
            var state=anim.GetCurrentAnimatorStateInfo(0);
            var up=basis.up;var right=basis.right;var fwd=basis.forward;
            if(Hanging&&!Preview){
                for(int j=0;j<2;j++){
                    float sign=j==0?-1:1;
                    arms[j].Aim(basis.position+up*1.5f+right*sign*.3f+fwd*.07f,-up+right*sign,1);
                    legs[j].Aim(hip.position-up*.48f+right*sign*.14f-fwd*(.22f+sign*.1f*Mathf.Sin(elapsed*7)),fwd,.88f);
                }
                return;
            }
            if(Preview&&state.IsName("Idle")){
                if(Reduced)return;
                float t=elapsed*(1.65f+.13f*(style%5));
                // The kid interrupts the wave for a quick, nervous glance at Mom.
                float peek=HomePose?Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Cos((elapsed-2.4f)*1.35f)-.62f)/.32f)):0;
                if(face)face.SetBlendShapeWeight(fear,92f*peek);
                float look=Mathf.Sin(t+style)*7+peek*68;
                float greet=Mathf.Pow(Mathf.Max(0,Mathf.Sin(elapsed*1.3f+.43f)),4f);
                if(head)head.rotation=Quaternion.AngleAxis(look,up)*Quaternion.AngleAxis(4*Mathf.Sin(t*2),fwd)*head.rotation;
                if(body)body.rotation=Quaternion.AngleAxis(-look*.6f+peek*82,up)*body.rotation;
                int hand=style%2;float side=hand==0?-1:1;
                if(head&&arms[hand].first){
                    var wish=head.position+right*side*(.34f+.072f*Mathf.Sin(elapsed*14))+up*(.05f+.05f*(style%3))+fwd*.13f;
                    arms[hand].Aim(wish,right*side-up*2,greet*(1-peek));
                }
                return;
            }
            if(airborne&&!Air)landing=1;
            airborne=Air;
            landing=Mathf.MoveTowards(landing,0,dt*5);
            bank=Mathf.MoveTowards(bank,Lean,dt*7);
            if(Ride!=0)previous=Ride;
            weight=Mathf.MoveTowards(weight,Ride!=0?1:0,dt*9);
            bool safe=!Air&&!Slide&&state.IsName("Run")&&Mathf.Abs(bank)<.33f;
            if(!Preview&&safe&&elapsed>=nextLook&&lookTime>1.1f){
                nextLook=elapsed+4.4f+.29f*(style%4);lookTime=0;
            }
            lookTime+=dt;
            scared=Mathf.Max(0,scared-dt);
            float glance=(safe||scared>0&&!Slide&&!Air)?ChaseBeat.CheckBack(lookTime):0;
            if(face)face.SetBlendShapeWeight(fear,100*glance);
            if(Slide||state.IsName("Stumble")||state.IsName("LookBackLaugh"))return;
            if(glance>0&&body&&head){
                float sign=(scared>0?sideLook:style%2==0?1:-1)*glance*(Reduced?.45f:1);
                body.rotation=Quaternion.AngleAxis((scared>0?59:47)*sign,up)*body.rotation;
                head.rotation=Quaternion.AngleAxis(84*sign,up)*Quaternion.AngleAxis(-7*glance,right)*head.rotation;
            }
            if(!Reduced){
                float dip=Mathf.Sin(landing*Mathf.PI);
                hip.position-=up*(dip*.057f);
                if(body)body.rotation=Quaternion.AngleAxis(-bank*12,fwd)*Quaternion.AngleAxis(dip*13,right)*body.rotation;
                if(head)head.rotation=Quaternion.AngleAxis(bank*13,up)*head.rotation;
            }
            if(taunt>0){
                taunt-=dt;
                if(safe&&weight==0&&head)arms[0].Aim(head.position-right*.44f+up*.053f+fwd*.16f,-up-right,Mathf.Clamp01(Mathf.Sin(taunt*4.36f)));
            }
            if(!Preview&&state.IsName("Run")&&!Reduced&&body){
                float phaseRun=state.normalizedTime*6.2831853f;
                float swing=(1.7f+.32f*(style%5))*Mathf.Sin(phaseRun);
                if(weight==0&&safe&&glance==0&&taunt<=0&&style!=(int)Hero.Omar){
                    // Offset the original running clip without changing foot timing or collision.
                    float pump=style==(int)Hero.Zaid?16:5+(style*3)%9;
                    float spread=style==(int)Hero.Karam?16:3+style%6;
                    for(int i=0;i<2;i++){
                        float side=i==0?-1:1;
                        if(arms[i].first)arms[i].first.rotation=Quaternion.AngleAxis(side*spread,fwd)
                            *Quaternion.AngleAxis(side*pump*Mathf.Sin(phaseRun),right)*arms[i].first.rotation;
                    }
                }
                body.rotation=Quaternion.AngleAxis(swing,up)*Quaternion.AngleAxis((style%4)*1.3f,right)*body.rotation;
            }
            if(Air&&!Reduced&&body&&!Preview&&Ride==0&&Vault){
                float tuck=Mathf.Sin(jump*Mathf.PI);
                body.rotation=Quaternion.AngleAxis(31*tuck,right)*Quaternion.AngleAxis(-26*tuck,fwd)*body.rotation;
                arms[0].Aim(hip.position-right*.28f-up*.42f+fwd*.18f,-fwd-right,tuck);
                arms[1].Aim(hip.position+right*.65f+up*.35f,-fwd+right,tuck);
                for(int i=0;i<2;i++)legs[i].Aim(hip.position+right*(.3f+.19f*i)-up*.2f+fwd*(i==0?.27f:-.12f),fwd+up,tuck);
            }
            if(Air&&!Reduced&&body&&!Preview){
                float move=Mathf.Sin(jump*Mathf.PI);
                body.rotation=Quaternion.AngleAxis((style%2==0?1:-1)*move*(Ride==5?46:13),up)*body.rotation;
            }
            if(weight==0)return;
            float trick=Air&&!Reduced&&previous==5?Mathf.Sin(jump*Mathf.PI):0;
            hip.position-=up*(trick*.064f);
            bool bike=previous==1,cart=previous==6,board=previous==5,skates=previous==4;
            float phase=elapsed*9;
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                Vector3 V(float x,float y,float z)=>basis.position+right*x+up*y+fwd*z;
                if(!cart){
                    float z=bike?.09f+s*.13f*Mathf.Cos(phase):skates?s*.15f*Mathf.Cos(phase):s*.18f;
                    float y=bike?.119f+s*.121f*Mathf.Sin(phase):.072f+trick*(i==0?.18f:.115f);
                    legs[i].Aim(V(s*(board?.052f:.116f),y,z),fwd+right*s*.15f,weight);
                }
                if(board||skates){
                    arms[i].Aim(V(s*.61f,.83f+s*(.085f*Mathf.Sin(phase*.42f)+trick*.24f),-s*.13f),-up-fwd,weight*.82f);
                }else{
                    arms[i].Aim(V(.185f*s,bike?.69f:cart?.85f:.93f,cart?.31f:.4f),-up+right*s*.55f,weight);
                }
            }
        }
    }
}


