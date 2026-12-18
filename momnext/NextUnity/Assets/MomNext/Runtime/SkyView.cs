using MomNext.Core;
using UnityEngine;
namespace MomNext
{
    public sealed partial class HaraPalette
    {
        public void Balloons(Transform t){
            for(int i=-1;i<=1;i++){
                var cloth=i<0?Slipper:i==0?AmberBox:Awning;
                float y=i==0?1.37f:1.04f;
                Prim(PrimitiveType.Sphere,t,new Vector3(.44f*i,y,0),new Vector3(.62f,.78f,.62f),cloth);
                Prim(PrimitiveType.Sphere,t,new Vector3(.44f*i-.125f,y+.18f,-.238f),new Vector3(.09f,.135f,.04f),Limestone);
                Prim(PrimitiveType.Cube,t,new Vector3(i*.22f,(y-.31f)/2,0),new Vector3(.022f,i==0?1.12f:.89f,.022f),Asphalt,new Vector3(0,0,-i*31));
            }
        }
        public void Handle(Transform t){
            Prim(PrimitiveType.Cylinder,t,Vector3.zero,new Vector3(.078f,.42f,.078f),AmberBox,new Vector3(0,0,90));
            for(int i=-1;i<=1;i+=2)
                Prim(PrimitiveType.Cube,t,new Vector3(.31f*i,0,0),new Vector3(.19f,.087f,.09f),Asphalt);
        }
        void Hook(Transform t,bool line){
            var handle=new GameObject("Catch").transform;handle.SetParent(t,false);
            handle.localPosition=Vector3.up*2.62f;
            Handle(handle);
            if(!line)Balloons(handle);
            else{
                for(int i=0;i<20;i++){
                    var link=Prim(PrimitiveType.Cube,t,Vector3.zero,Vector3.one,Asphalt).transform;
                    if(i%3==1){
                        float side=i%2==0?1:-1;
                        Prim(PrimitiveType.Cube,link,new Vector3(6*side,-5,0),new Vector3(7,10,.22f),i%4==0?Festive:Awning);
                        Prim(PrimitiveType.Cube,link,new Vector3(6*side,-2,0),new Vector3(11,3.8f,.21f),i%4==0?Festive:Awning);
                        Prim(PrimitiveType.Cube,link,new Vector3(4*side,0,0),new Vector3(1,3,.03f),AmberBox);
                    }
                }
            }
            for(int i=-1;i<=1;i+=2)
                Prim(PrimitiveType.Cube,handle,new Vector3(.18f*i,-.53f,0),new Vector3(.5f,.12f,.11f),AmberBox,new Vector3(0,0,-i*39));
        }
    }
    public sealed partial class HaraGame
    {
        GameObject basket,trolley;
        float stumble;
        void DrawFlight(){
            if(_e.Aloft&&!basket){
                basket=new GameObject("Balloon rig");trolley=new GameObject("Laundry grip");
                basket.transform.SetParent(Kid,false);trolley.transform.SetParent(Kid,false);
                Art.Balloons(basket.transform);Art.Handle(basket.transform);Art.Handle(trolley.transform);
                basket.transform.localPosition=trolley.transform.localPosition=new Vector3(0,1.5f,.07f);
            }
            if(!basket)return;
            basket.SetActive(_e.HoldingBalloons&&!_e.Finished);
            trolley.SetActive(_e.Gripping&&!_e.Finished);
            basket.transform.localRotation=Quaternion.Euler(0,0,CamRig.ReducedMotion?0:6*Mathf.Sin(_e.Real*4));
        }
        void DrawCable(Hazard h,Transform t,float y){
            t.GetChild(0).gameObject.SetActive(!h.Resolved);
            if(h.Skin!=501)return;
            float x=RunRules.LaneX(h.Lane);
            Vector3 Point(int i){
                double elapsed=i*EndlessDirector.FlightDuration/20;
                double m=_e.Plan.Kin.Dist(h.T+elapsed);
                return new Vector3(0,1.5f+EndlessDirector.SkyHeight(SkyRide.Line,elapsed)+_e.FloorAt(m,x)-y,(float)(m-h.At));
            }
            var prev=Point(0);
            for(int i=1;i<=20;i++){
                var end=Point(i);var seg=t.GetChild(i);
                // Trim the line at the runner. No cable or laundry between camera and kid.
                float near=-h.Dist-.15f;
                bool visible=end.z>near&&(!h.Resolved||_e.Flight==SkyRide.Line);
                if(seg.gameObject.activeSelf!=visible)seg.gameObject.SetActive(visible);
                if(!visible){prev=end;continue;}
                if(prev.z<near)prev=Vector3.Lerp(prev,end,Mathf.InverseLerp(prev.z,end.z,near));
                seg.localPosition=(prev+end)*.5f;
                seg.localRotation=Quaternion.LookRotation(end-prev);
                seg.localScale=new Vector3(.059f,.059f,(end-prev).magnitude+.014f);
                prev=end;
            }
        }
    }
}

