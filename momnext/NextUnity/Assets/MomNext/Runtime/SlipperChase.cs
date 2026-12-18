using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        SlipperChase toss;
        float VisibleGap(float gap)=>Mathf.Lerp(1.42f,3.05f,Mathf.Clamp01(gap/85));
        void TrackThrow(Hazard h,Transform root,float speed,float floor){
            var item=root.Find("slipper");
            if(!item)return;
            if(!toss||!toss.Ready||_chase!=null){item.gameObject.SetActive(true);return;}
            if(item.gameObject.activeSelf)item.gameObject.SetActive(false);
            float remaining=_e==null?h.Dist/Mathf.Max(1,speed):(float)(h.T-_e.Clock);
            if(!h.Resolved&&remaining<=h.Warn){
                toss.Warn(h.Id,remaining,h.Warn,new Vector3(RunRules.LaneX(h.Lane),floor+.93f,_z));
                if(acting)acting.Alert(h.Id);
            }
        }
    }

    [DefaultExecutionOrder(260)]
    public sealed class SlipperChase:MonoBehaviour
    {
        RunnerActing.Chain arm;
        Transform mom,kid,shoe;
        TrailRenderer streak;
        Material trailPaint;
        void OnDestroy(){if(trailPaint)Destroy(trailPaint);}
        int active=-1,seen=-1;
        float left,warning,returning,clock;
        Vector3 goal,origin;
        Quaternion startRotation;
        bool launched;
        float side;
        public bool Running,Reduced;
        public void Setup(Transform mother,Transform hero,HaraPalette art){
            mom=mother;kid=hero;
            var bones=GetComponentsInChildren<Transform>(true);
            Transform Bone(string n){
                foreach(var t in bones)if(t.name.EndsWith(n,System.StringComparison.OrdinalIgnoreCase))return t;
                return null;
            }
            arm=new RunnerActing.Chain{first=Bone("RightArm"),mid=Bone("RightForeArm"),last=Bone("RightHand")};
            if(!arm.last||!arm.first||!arm.mid)return;
            side=Mathf.Sign(mom.InverseTransformPoint(arm.first.position).x);
            var temp=art.Get(HazType.Throw);
            var src=temp.transform.Find("slipper");
            shoe=new GameObject("Grip").transform;
            shoe.SetParent(mom,false);
            var particle=FindFirstObjectByType<Fx>();
            if(particle&&particle.Soft){
                streak=shoe.gameObject.AddComponent<TrailRenderer>();
                streak.emitting=false;streak.time=.23f;streak.startWidth=.137f;streak.endWidth=0;
                trailPaint=new Material(particle.Soft);streak.sharedMaterial=trailPaint;
                streak.startColor=new Color(1,.82f,.2f,.88f);streak.endColor=new Color(1,.4f,.16f,0);
            }
            var visual=Instantiate(src,shoe,false);visual.gameObject.SetActive(true);visual.localPosition=Vector3.zero;
            art.Release(HazType.Throw,temp);
            var rs=visual.GetComponentsInChildren<Renderer>();
            if(rs.Length>0){
                var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                var d=bounds.size;
                var center=shoe.InverseTransformPoint(bounds.center);
                var axis=d.y>d.x&&d.y>d.z?Vector3.up:d.x>d.z?Vector3.right:Vector3.forward;
                float size=.59f/Mathf.Max(.02f,Mathf.Max(d.x,d.y,d.z));
                var rot=Quaternion.FromToRotation(axis,Vector3.up);
                visual.localScale*=size;visual.localRotation=rot*visual.localRotation;
                visual.localPosition=Vector3.up*.14f-rot*(center*size);
            }
        }
        public bool Ready=>shoe!=null;
        public void Warn(int id,float remaining,float duration,Vector3 target){
            if(seen!=-1&&left<=remaining)return;
            seen=id;left=remaining;warning=duration;goal=target;
        }
        EndlessDirector counterRun;
        double kicked;
        Vector3 kickFrom,kickTo;
        public void Rebound(EndlessDirector run,Vector3 destination){
            counterRun=run;kicked=run.Clock;kickTo=destination;
            kickFrom=kid.position+Vector3.up*.67f;
            launched=false;active=seen=-1;
            if(streak)streak.Clear();
        }
        void LateUpdate(){
            if(!shoe||!mom||!kid||Time.deltaTime<=0)return;
            if(counterRun!=null){
                float u=(float)((counterRun.Clock-kicked)/.46);
                if(u<1&&Running&&!counterRun.Finished){
                    if(streak)streak.emitting=!Reduced;
                    shoe.localScale=Vector3.one*1.5f;
                    var pos=Vector3.Lerp(kickFrom,kickTo,u)+Vector3.up*(4*u*(1-u)*1.64f);
                    shoe.SetPositionAndRotation(pos,Quaternion.Euler(Reduced?45:720*u,20,45));
                    seen=-1;return;
                }
                counterRun=null;returning=.16f;
            }
            clock+=Time.deltaTime;
            if(seen!=active){
                if(launched)returning=.23f;
                active=seen;launched=false;
            }
            float t=active<0?0:ChaseBeat.Progress(left,warning);
            float wind=active<0?0:Mathf.Clamp01((warning-left)/Mathf.Max(.04f,warning-ChaseBeat.Flight(warning)));
            float swing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,wind));
            if(!Running){swing=0;wind=0;t=0;launched=false;}
            float bob=Reduced?0:.042f*Mathf.Sin(clock*10);
            Vector3 wanted=mom.TransformPoint(new Vector3(side*(.39f+.09f*wind),1.89f+bob-.16f*swing,.07f-.26f*wind+.68f*swing));
            arm.Aim(wanted,mom.right*side-mom.forward*.67f,1);
            if(launched&&t>.35f)arm.Aim(mom.TransformPoint(new Vector3(side*.34f,1.19f,.61f)),mom.right*side,Mathf.Sin((t-.35f)*Mathf.PI/.65f));
            var grip=arm.last.position+mom.forward*.025f;
            var rotation=mom.rotation*Quaternion.Euler(-13-32*wind+88*swing,14,-side*14);
            returning=Mathf.Max(0,returning-Time.deltaTime);
            if(streak){streak.emitting=launched&&!Reduced;if(!launched)streak.Clear();}
            if(!launched){
                shoe.SetPositionAndRotation(grip,rotation);
                shoe.localScale=Vector3.one*Mathf.SmoothStep(0,1,1-returning/.23f);
                if(t>0){
                    launched=true;origin=grip;origin.z-=kid.position.z;startRotation=rotation;
                    Debug.Log("[Chase] hand release "+active);
                }
            }else{
                var from=origin;from.z+=kid.position.z;
                var p=Vector3.Lerp(from,goal,t)+Vector3.up*(4*t*(1-t)*1.12f);
                shoe.SetPositionAndRotation(p,Quaternion.AngleAxis(t*(Reduced?90:630),mom.right)*startRotation);
                shoe.localScale=Vector3.one*(1+.87f*Mathf.Sin(t*Mathf.PI));
            }
            seen=-1;
        }
    }
}

