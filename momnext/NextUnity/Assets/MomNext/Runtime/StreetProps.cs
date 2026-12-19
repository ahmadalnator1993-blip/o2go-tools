using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraPalette
    {
        // Each neighbourhood supplies a silhouette, each encounter a chassis and clearance.
        void StreetProp(Transform root,int code){
            int k=(code-100)/4+1,f=code%4;
            var paint=k%5==0?AmberBox:k%5==1?Awning:k%5==2?Festive:k%5==3?PlumRug:Wall;
            var pale=Limestone;var dark=Asphalt;var gold=AmberBox;
            var red=Slipper;var sea=Awning;
            void Bar(float x,float y,float z,float w,float h,float d,Material mat,float angle=0){
                Prim(PrimitiveType.Cube,root,new Vector3(x,y,z),new Vector3(w,h,d),mat,new Vector3(0,0,angle));
            }
            void Wheel(float x,float y,float z,float r,Material mat){
                Prim(PrimitiveType.Cylinder,root,new Vector3(x,y,z),new Vector3(r,.06f,r),mat,new Vector3(90,0,0));
            }
            float panel;
            if(f==0){
                panel=EndlessDirector.Hurdle(code)*.5f;
                // Different jump profiles: pallet, pickets, cargo, axle and roadworks.
                switch(k%5){
                    case 0: Bar(0,panel,0,1.52f,2*panel,.51f,paint);break;
                    case 1: for(int j=-2;j<=2;j++)Bar(.29f*j,panel,0,.19f,panel*2,.26f,j%2==0?paint:pale);break;
                    case 2: for(int j=-1;j<=1;j++)Wheel(j*.48f,panel,-.05f,.52f,j==0?paint:gold);break;
                    case 3: Bar(0,panel,0,1.47f,.13f,.12f,dark);for(int j=-1;j<=1;j+=2)Wheel(.5f*j,panel,0,2*panel,dark);break;
                    case 4: for(int j=-2;j<=2;j++)Bar(j*.29f,panel,0,.23f,2*panel,.25f,j%2==0?red:pale,-18);break;
                }
                Bar(0,2*panel-.052f,0,1.65f,.10f,.6f,gold);
                foreach(int s in new[]{-1,1})Bar(s*.72f,panel,-.3f,.12f,panel*2,.09f,dark);
            }else if(f==1){
                float low=EndlessDirector.Clearance(code);panel=low+.54f;
                if(k%4==0){
                    for(int j=-2;j<=2;j++)Bar(.325f*j,panel,0,.301f,1.06f,.12f,j%2==0?paint:pale);
                }else if(k%4==1){
                    Wheel(0,panel,0,1.09f,paint);
                    for(int j=-1;j<=1;j+=2)Wheel(j*.57f,panel,0,.51f,gold);
                }else if(k%4==2){
                    for(int j=-1;j<=1;j+=2)Bar(0,panel,0,1.73f,.19f,.16f,paint,30*j);
                }else for(int j=-2;j<=2;j++)Bar(0,panel+.21f*j,0,1.65f,.17f,.21f,paint);
                for(int i=-3;i<=3;i++)Bar(i*.24f,low+.066f,-.17f,.24f,.132f,.1f,i%2==0?red:pale);
                for(int s=-1;s<=1;s+=2)Bar(.72f*s,panel+.81f,0,.045f,.65f,.05f,dark);
                Bar(0,panel+1.1f,0,1.76f,.1f,.16f,gold);
            }else if(f==2){
                // City tram with inset windscreen, destination panel and headlamps.
                panel=1.36f;
                Bar(0,1.12f,1.47f,1.61f,1.91f,3.52f,paint);
                Bar(0,1.38f,1.46f,1.64f,.88f,3.57f,Glass);
                Bar(0,2.08f,1.47f,1.69f,.14f,3.62f,pale);
                // Flat, marked deck shared by all districts.
                for(int side=-1;side<=1;side+=2){
                    Bar(.79f*side,2.16f,1.47f,.09f,.035f,3.56f,gold);
                    Bar(.18f*side,1.9f,-.4f,.47f,.09f,.06f,pale,-side*28);
                }
                Bar(0,2.16f,1.47f,1.39f,.02f,3.45f,sea);
                for(int j=-1;j<=1;j++)Bar(.51f*j,2.18f,1.47f,.075f,.02f,.71f,pale);
                Bar(0,1.4f,-.34f,.075f,.93f,.09f,paint);
                Bar(0,.27f,-.34f,1.7f,.22f,.15f,dark);
                for(int s=-1;s<=1;s+=2){
                    Wheel(s*.57f,.58f,-.34f,.22f,pale);
                    for(int j=0;j<4;j++)Bar(s*.82f,1.36f,.18f+j*.91f,.06f,.9f,.09f,paint);
                }
                Bar(0,.84f,-.32f,1.65f,.092f,.08f,gold);
            }else{
                panel=.98f;
                if(k%3==0){
                    Wheel(0,panel,0,1.78f,dark);Wheel(0,panel,-.08f,1.58f,paint);
                    for(int j=0;j<4;j++)Bar(0,panel,-.15f,1.69f,.085f,.1f,pale,45*j);
                }else if(k%3==1){
                    for(int j=-1;j<=1;j++)Bar(j*.52f,.87f,0,.49f,1.74f-.38f*Mathf.Abs(j),.78f,j==0?paint:dark);
                    Bar(0,.39f,-.44f,1.58f,.18f,.12f,gold);
                }else{
                    Bar(0,.35f,0,1.52f,.27f,1.2f,dark);
                    Bar(0,panel,0,1.32f,1.16f,.73f,paint);
                    Bar(0,1.62f,0,1.65f,.15f,1.1f,gold);
                    for(int s=-1;s<=1;s+=2)Wheel(s*.55f,.25f,-.57f,.46f,dark);
                }
            }
            // Payloads are built in the front plane of the prop.
            float depth=f==3?-.51f:f==2?-.385f:f==0?-.33f:-.23f;
            var icon=new GameObject("Cargo").transform;icon.SetParent(root,false);
            icon.localPosition=new Vector3(0,panel,depth);
            icon.localScale=new Vector3(f==3?1.14f:1,f==0?panel*1.75f:f==3?1.2f:.9f,1);
            void B(float x,float y,float w,float h,Material m,float a=0){
                Prim(PrimitiveType.Cube,icon,new Vector3(x,y,-.01f*icon.childCount),new Vector3(w,h,.09f),m,new Vector3(0,0,a));
            }
            void O(float x,float y,float w,float h,Material m){
                Prim(PrimitiveType.Sphere,icon,new Vector3(x,y,-.024f*icon.childCount),new Vector3(w,h,.13f),m);
            }
            void Ring(float x,float y,float d,Material m){
                O(x,y,d,d,m);O(x,y,d*.54f,d*.54f,dark);
            }
            void Pair(System.Action<int> make){make(-1);make(1);}
            switch(k){
                case 1: B(0,-.08f,.63f,.68f,sea);O(0,.2f,.63f,.55f,sea);Pair(i=>B(.37f*i,0,.09f,.84f,pale));O(.19f,-.08f,.1f,.1f,gold);break;
                case 2: O(0,0,1.04f,.55f,gold);for(int i=-1;i<=1;i++)B(i*.26f,.05f,.06f,.32f,pale,-30);break;
                case 3: O(0,-.03f,.78f,.65f,CatFur);Pair(i=>{B(i*.24f,.2f,.22f,.26f,CatFur,i*30);O(i*.14f,0,.1f,.14f,pale);});O(0,-.14f,.09f,.08f,red);break;
                case 4: B(0,0,.52f,.76f,pale);B(0,.2f,1,.28f,pale);B(0,.34f,.19f,.12f,red);B(0,-.16f,.52f,.09f,sea);break;
                case 5: O(0,-.29f,.17f,.17f,dark);O(0,.05f,.59f,.64f,gold);B(0,-.18f,.84f,.14f,gold);Ring(0,.34f,.17f,pale);break;
                case 6: O(0,0,.39f,.86f,red);Pair(i=>B(.087f*i,.04f,.083f,.4f,pale,27*i));break;
                case 7: for(int i=-1;i<=1;i++){O(.32f*i,-.09f,.35f,.39f,i==0?gold:red);B(.32f*i,.14f,.21f,.09f,Melon,26);}break;
                case 8: for(int i=-1;i<=1;i++){B(i*.34f,0,.28f,.53f,pale);B(i*.34f,.29f,.3f,.12f,dark);O(i*.34f,0,.24f,.23f,i==0?red:gold);}break;
                case 9: O(0,0,.94f,.79f,Melon);O(0,0,.79f,.65f,red);for(int i=-1;i<=1;i++)O(i*.2f,0,.06f,.14f,dark);break;
                case 10: B(0,0,1.09f,.45f,gold);for(int i=-2;i<=2;i++)B(.21f*i,(i%2==0?1:-1)*.09f,.2f,.19f,dark);B(0,.32f,.47f,.13f,pale);break;
                case 11: Ring(0,0,.83f,gold);for(int i=0;i<9;i++)O(.31f*Mathf.Cos(i*.7f),.31f*Mathf.Sin(i*.7f),.064f,.09f,pale);break;
                case 12: Ring(0,.14f,.51f,pale);B(0,-.12f,.7f,.48f,gold);O(0,-.1f,.15f,.19f,dark);break;
                case 13: B(0,-.14f,.61f,.48f,pale);Pair(i=>B(i*.21f,.18f,.64f,.15f,red,-i*33));B(0,-.22f,.19f,.32f,sea);break;
                case 14: O(.25f,.09f,.51f,.52f,gold);for(int i=-1;i<=1;i++)B(i*.09f,.17f*i-.14f,.86f,.064f,pale);break;
                case 15: O(0,.15f,1,.47f,sea);B(0,-.19f,.068f,.44f,gold);B(.08f,-.37f,.19f,.08f,gold);Pair(i=>O(.35f*i,-.22f,.12f,.26f,pale));break;
                case 16: O(0,0,.86f,.86f,pale);B(0,.13f,.06f,.31f,dark);B(.12f,0,.3f,.07f,red);break;
                case 17: Pair(i=>Ring(i*.32f,-.12f,.47f,pale));B(0,.05f,.74f,.08f,red);B(.28f,.14f,.09f,.47f,gold,21);break;
                case 18: O(0,0,.89f,.89f,gold);O(.16f,.09f,.74f,.74f,dark);B(.27f,.04f,.19f,.19f,pale,45);break;
                case 19: Pair(i=>Ring(.2f*i,.02f,.5f,gold));B(.19f,.31f,.16f,.16f,pale,45);break;
                case 20: B(0,0,.55f,.46f,gold,45);Pair(i=>B(0,.34f*i,.53f,.11f,dark));O(0,0,.2f,.38f,pale);break;
                case 21: B(0,-.06f,.81f,.59f,pale);B(0,-.06f,.15f,.59f,red);Pair(i=>O(i*.14f,.3f,.34f,.22f,red));break;
                case 22: for(int i=0;i<7;i++)O(.29f*Mathf.Cos(.9f*i),.29f*Mathf.Sin(.9f*i),.3f,.29f,red);O(0,0,.34f,.34f,gold);break;
                case 23: O(0,0,.81f,.8f,pale);Pair(i=>B(.22f*i,.04f,.08f,.82f,gold,i*39));O(0,-.05f,.23f,.21f,red);break;
                case 24: B(0,0,.97f,.65f,pale);Pair(i=>B(.21f*i,.14f,.6f,.064f,dark,i*30));O(0,0,.2f,.2f,red);break;
                case 25: Pair(i=>Ring(.37f*i,-.26f,.25f,dark));B(0,-.18f,.8f,.09f,sea);B(.3f,.05f,.08f,.6f,red,12);B(.25f,.33f,.31f,.07f,pale);break;
                case 26: B(0,0,.63f,.85f,red);Pair(i=>B(0,.24f*i,.7f,.1f,pale));B(0,0,.31f,.09f,gold);break;
                case 27: Pair(i=>B(-.09f*i,.18f*i,.21f,.55f,gold,-37));B(0,0,.51f,.12f,gold);break;
                case 28: B(0,0,.79f,.46f,sea);Pair(i=>Ring(.27f*i,-.29f,.22f,gold));B(-.42f,.19f,.11f,.41f,pale,27);break;
                case 29: Pair(i=>O(.2f*i,0,.53f,.28f,dark));Pair(i=>B(.38f*i,.09f,.23f,.14f,dark,36*i));B(0,.29f,.53f,.07f,gold);break;
                case 30: B(0,0,.95f,.79f,pale);for(int i=0;i<4;i++)for(int j=0;j<4;j++)if((i+j)%2==0)B(i*.235f-.35f,j*.19f-.29f,.24f,.2f,dark);break;
            }
        }
    }
    public sealed partial class HaraGame
    {
        void MoveStreetProp(Transform t,Hazard h,float left){
            float wind=Mathf.Clamp01(left/1.28f);
            int k=(h.Skin-100)/4+1;
            float wave=CamRig.ReducedMotion?0:Mathf.Sin(left*(2.3f+k%6))*wind;
            t.localRotation=Quaternion.identity;t.localPosition=Vector3.zero;t.localScale=Vector3.one;
            switch(h.Skin%4){
                case 0:t.localScale=new Vector3(1,1-wind*(.21f+.07f*(k%5)),1);break;
                case 1:t.localPosition=Vector3.up*(.24f+.05f*(k%4))*wind;t.localRotation=Quaternion.Euler(0,0,12*wave);break;
                case 2:t.localPosition=Vector3.forward*(.9f+(k%6)*.73f)*Mathf.Min(2,left);break;
                case 3:
                    if(k%3==0)t.Find("Cargo").localRotation=Quaternion.Euler(0,0,150*left);
                    else t.localPosition=Vector3.right*(h.Lane==0?-1:1)*.41f*wave;
                    break;
            }
        }
    }
}
