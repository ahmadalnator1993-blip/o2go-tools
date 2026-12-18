using UnityEngine;
using MomNext.Core;
using System.Collections.Generic;
namespace MomNext
{
    // Batch the solid surfaces into one mesh per material. Use the same metre marks as the simulation.
    public sealed class MarketScenery:MonoBehaviour
    {
        readonly Dictionary<Material,List<CombineInstance>> parts=new Dictionary<Material,List<CombineInstance>>();
        readonly List<Mesh> meshes=new List<Mesh>();
        static Mesh cube,round;
        static Mesh Shape(PrimitiveType type){
            var obj=GameObject.CreatePrimitive(type);obj.SetActive(false);
            var m=obj.GetComponent<MeshFilter>().sharedMesh;Destroy(obj);return m;
        }
        void Add(Material mat,Vector3 pos,Vector3 size,float tilt=0,bool wheel=false){
            if(!mat)return;
            if(!parts.TryGetValue(mat,out var batch))parts.Add(mat,batch=new List<CombineInstance>());
            batch.Add(new CombineInstance{mesh=wheel?round:cube,transform=Matrix4x4.TRS(pos,Quaternion.Euler(tilt,0,wheel?90:0),size)});
        }
        void OnDestroy(){foreach(var mesh in meshes)if(mesh)Destroy(mesh);}
        public void Make(MarketRoute p,EndlessPlanner plan,HaraPalette art){
            if(!cube)cube=Shape(PrimitiveType.Cube);
            if(!round)round=Shape(PrimitiveType.Cylinder);
            float x=p.Bus?RunRules.LaneX(p.Lane):0,w=p.Bus?1.79f:6.36f,h=p.Height;
            float a=(float)(p.Top-p.Start),b=(float)(p.Down-p.Start),c=(float)(p.End-p.Start);
            var paint=p.Style==0?art.Awning:p.Style==1?art.Festive:art.Slipper;
            var trim=art.AmberBox;
            void Box(Material m,float dx,float y,float z,float wide,float high,float len){
                Add(m,new Vector3(x+dx,y,z),new Vector3(wide,high,len));
            }
            void Grade(float z,float len,bool up){
                float angle=(up?-1:1)*Mathf.Atan2(h,len)*Mathf.Rad2Deg;
                float diag=Mathf.Sqrt(h*h+len*len);
                var face=p.Bus?paint:art.Limestone;
                Add(face,new Vector3(x,h*.5f-.055f,z+len*.5f),new Vector3(w,.11f,diag),angle);
                foreach(int side in new[]{-1,1})
                    Add(trim,new Vector3(x+side*(w*.5f-.05f),h*.5f+.016f,z+len*.5f),new Vector3(.085f,.025f,diag),angle);
                int count=Mathf.CeilToInt(len/1.2f);
                for(int i=0;i<count;i++){
                    float u=(i+.5f)/count,y=h*(up?u:1-u);
                    Box(art.Asphalt,0,(y-.12f)*.5f,z+u*len,w-.05f,Mathf.Max(.01f,y-.12f),len/count);
                    if(i%2==0)Add(art.Limestone,new Vector3(x,y+.014f,z+u*len),new Vector3(.13f,.026f,.6f),angle);
                }
            }
            if(p.Stairs){
                int n=Mathf.CeilToInt(h/.18f);
                for(int i=0;i<n;i++){
                    float y=h*(i+1)/n;
                    Box(i%2==0?art.Limestone:art.AmberBox,0,y*.5f,(i+.5f)*a/n,w,y,a/n+.002f);
                    Box(paint,0,y-.05f,i*a/n,w,.09f,.022f);
                }
            }else Grade(0,a,true);
            Grade(b,c-b,false);
            void Bus(float from,float to,int id){
                float z=(from+to)*.5f,len=to-from;var coat=id==0?paint:trim;
                Box(coat,0,.78f,z,w,1.29f,len);
                Box(art.Asphalt,0,.24f,z,w+.03f,.16f,len);
                Box(art.Glass,0,1.08f,z,w+.025f,.58f,len+.04f);
                Box(art.Limestone,0,h-.13f,z,w+.06f,.26f,len);
                Box(art.Asphalt,0,h+.006f,z,w-.24f,.013f,len-.07f);
                for(float at=from+.14f;at<to;at+=1.38f)Box(coat,0,1.07f,at,w+.055f,.68f,.1f);
                foreach(int side in new[]{-1,1}){
                    Box(art.Festive,.63f*side,.53f,from-.03f,.26f,.2f,.07f);
                    Box(trim,.79f*side,h+.016f,z,.052f,.03f,len);
                    foreach(float at in new[]{from+1.05f,to-1.05f}){
                        Add(art.Asphalt,new Vector3(x+.87f*side,.31f,at),new Vector3(.61f,.06f,.61f),0,true);
                        Add(art.Limestone,new Vector3(x+.94f*side,.31f,at),new Vector3(.29f,.021f,.29f),0,true);
                    }
                }
            }
            if(p.Bus){
                float mid=p.Leap>0?(float)(plan.Kin.Dist(p.Leap)-p.Start):(a+b)*.5f;
                float space=p.Leap>0?MarketRoute.HalfGap:.03f;
                Bus(a,mid-space,0);Bus(mid+space,b,1);
                if(p.Leap>0){
                    Box(trim,0,h+.042f,mid-space-.18f,w,.075f,.32f);
                    Box(art.Awning,0,h+.042f,mid+space+.18f,w,.075f,.32f);
                }
            }else{
                // Cross-street underpass with a walkable deck and open sides.
                Box(art.Asphalt,0,h-.17f,(a+b)*.5f,w,.32f,b-a);
                Box(art.Limestone,0,h-.025f,(a+b)*.5f,w,.05f,b-a);
                foreach(float end in new[]{a+.28f,b-.28f}){
                    Box(art.Wall,0,(h-.30f)/2,end,w,h-.30f,.58f);
                    for(int side=-1;side<=1;side+=2){
                        Box(trim,side*3.19f,h*.45f,end,.15f,h*.9f,.68f);
                        Box(paint,side*3.2f,h-.36f,end,.24f,.38f,1.41f);
                    }
                }
                for(float z=a+1;z<b-1;z+=3.5f){
                    Box(trim,0,h-.34f,z,w,.09f,.21f);
                    for(int side=-1;side<=1;side+=2)Box(paint,side*3.1f,h+.32f,z,.075f,.64f,.075f);
                }
                for(int side=-1;side<=1;side+=2)Box(paint,side*3.1f,h+.63f,(a+b)*.5f,.08f,.09f,b-a);
                for(int i=-1;i<=1;i+=2)Box(paint,i*3.08f,h+.06f,(a+b)*.5f,.12f,.15f,b-a);
                for(float z=a+.5f;z<b-.4f;z+=2.4f)
                    for(int side=-1;side<=1;side+=2)Box(trim,side*.95f,h+.013f,z,.058f,.026f,1.2f);
            }
            foreach(var kv in parts){
                var mesh=new Mesh{name="MarketSurface"};meshes.Add(mesh);mesh.CombineMeshes(kv.Value.ToArray());
                var piece=new GameObject("Street",typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(transform,false);piece.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=piece.GetComponent<MeshRenderer>();r.sharedMaterial=kv.Key;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            parts.Clear();
        }
    }
}

