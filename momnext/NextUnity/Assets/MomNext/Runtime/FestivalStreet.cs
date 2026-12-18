using UnityEngine;
using System.Collections.Generic;
namespace MomNext
{
    // Recycle street-side sets independently of the gameplay and obstacle colliders.
    public sealed class FestivalStreet:MonoBehaviour
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<int> indices=new List<int>();
        readonly List<Vector2> uv=new List<Vector2>();
        Transform target;
        Transform[] sets;
        Mesh mesh;Texture2D palette;Material material;
        int area;
        float origin,end;
        const float Interval=37;
        public void Build(Transform kid,int level,float start,float length,Color accent){
            target=kid;origin=start;end=start+length;area=(level-1)/6;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)return;
            palette=new Texture2D(8,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            palette.SetPixels(new Color[]{new Color32(25,36,77,255),new Color32(255,183,31,255),new Color32(255,245,193,255),
                accent,new Color32(253,72,86,255),new Color32(0,193,180,255),new Color32(138,67,210,255),new Color32(75,38,28,255)});
            palette.Apply(false,true);
            material=new Material(shader);material.SetTexture("_BaseMap",palette);material.SetFloat("_Smoothness",.22f);
            material.EnableKeyword("_EMISSION");material.SetTexture("_EmissionMap",palette);material.SetColor("_EmissionColor",Color.white*(area==3?.34f:.105f));
            for(int side=-1;side<=1;side+=2)Decor(side,level);
            if(area!=2){
                for(int j=-8;j<=8;j++){
                    float x=j*.41f,y=5.7f+.066f*x*x;
                    Rod(new Vector3(x-.21f,y-.028f*x,0),new Vector3(x+.21f,y+.028f*x,0),.022f,0);
                    if(area==3&&j%2==0)Lantern(new Vector3(x,y-.24f,0),.13f);
                    else if(area!=3) Flag(x,y,1+(j+level+8)%5);
                }
            }
            mesh=new Mesh{name="District props"};
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            sets=new Transform[QualityTiers.Tier==0?2:3];
            for(int i=0;i<sets.Length;i++){
                var part=new GameObject("Promenade",typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(transform,false);sets[i]=part.transform;
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var mr=part.GetComponent<MeshRenderer>();mr.sharedMaterial=material;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            LateUpdate();
        }
        void LateUpdate(){
            if(!target||sets==null)return;
            float z=target.position.z;
            int first=Mathf.Max(0,Mathf.CeilToInt((z-origin-33)/Interval));
            for(int i=0;i<sets.Length;i++){
                int k=first+i;
                var piece=sets[k%sets.Length];float p=origin+21+k*Interval;
                bool show=p<end-9;
                if(piece.gameObject.activeSelf!=show)piece.gameObject.SetActive(show);
                if(show&&piece.position.z!=p)piece.position=new Vector3(0,0,p);
            }
        }
        void Decor(int side,int level){
            float x=3.53f*side;
            Vector3 V(float y,float z=0)=>new Vector3(x,y,z);
            void Bar(float y,float width,float height,float depth,int c)=>Box(V(y),new Vector3(width,height,depth),Quaternion.identity,c);
            Bar(3.25f,.079f,6.15f,.079f,0);Bar(.43f,.3f,.54f,.31f,0);Bar(.72f,.32f,.08f,.32f,1);
            Bar(4.5f,.18f,.14f,.18f,1);
            if(area==0){
                Rod(V(3.85f),V(3.85f,-.65f),.08f,0);Rod(V(3.36f),V(3.85f,-.45f),.068f,0);
                Lantern(V(3.52f,-.55f),.21f);
            }else if(area==1){
                for(int i=0;i<6;i++){
                    var pos=V(2.63f,-1.95f+i*.34f)+Vector3.right*side*.29f;
                    Box(pos,new Vector3(1.28f,.095f,.35f),Quaternion.Euler(0,0,side*15),i%2==0?3:2);
                    Box(pos-Vector3.up*.28f-Vector3.right*side*.6f,new Vector3(.085f,.25f,.35f),Quaternion.identity,i%2==0?3:2);
                }
            }else if(area==2){
                for(int k=0;k<3;k++){
                    Vector3 center=V(3.95f+k*.82f,-.95f-k*.55f);
                    Rod(V(2),center,.026f,2);
                    Box(center,new Vector3(.58f,.58f,.065f),Quaternion.Euler(0,0,45),k==0?4:k==1?1:5);
                    Box(center-Vector3.forward*.04f,new Vector3(.23f,.23f,.04f),Quaternion.Euler(0,0,45),2);
                }
            }else if(area==3){
                for(int j=0;j<7;j++){
                    float t=j*.49f;
                    Box(V(2+.055f*j),new Vector3(.32f,3.45f,.075f),Quaternion.Euler(0,t*57,0),j%2==0?2:3);
                }
                Lantern(V(4.24f),.25f);
            }else{
                for(int i=0;i<10;i++)Bar(.96f+.32f*i,.26f,.32f,.26f,(i+level)%2==0?0:2);
                for(int i=0;i<3;i++){
                    var n=V(2.48f,-.7f-.71f*i);
                    Rod(n+new Vector3(0,.38f,.24f),n,.105f,1);
                    Rod(n+new Vector3(0,-.38f,.24f),n,.105f,1);
                }
            }
        }
        void Lantern(Vector3 p,float a){
            Box(p,new Vector3(a*1.5f,a*2,a*1.5f),Quaternion.Euler(0,45,0),2);
            foreach(int sign in new[]{-1,1})
                Box(p+Vector3.up*sign*a,new Vector3(a*1.83f,a*.42f,a*1.83f),Quaternion.Euler(0,45,0),1);
            Rod(p-Vector3.up*a,p-Vector3.up*a*1.77f,.054f,4);
        }
        void Rod(Vector3 a,Vector3 b,float size,int c)=>Box((a+b)*.5f,new Vector3(size,(b-a).magnitude,size),Quaternion.FromToRotation(Vector3.up,b-a),c);
        void Flag(float x,float y,int c){
            Vector3 a=new Vector3(x-.164f,y-.021f*x,0),b=new Vector3(x+.164f,y+.021f*x,0),d=new Vector3(x,y-.42f,0);
            Face(a,b,d,d,c);Face(b,a,d,d,c);
        }
        void Box(Vector3 p,Vector3 size,Quaternion q,int c){
            Vector3 x=q*Vector3.right*size.x*.5f,y=q*Vector3.up*size.y*.5f,z=q*Vector3.forward*size.z*.5f;
            void Side(Vector3 center,Vector3 u,Vector3 v)=>Face(center-u-v,center+u-v,center+u+v,center-u+v,c);
            Side(p+z,x,y);Side(p-z,y,x);Side(p+x,y,z);Side(p-x,z,y);Side(p+y,z,x);Side(p-y,x,z);
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color){
            int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            for(int i=0;i<4;i++)uv.Add(new Vector2((color+.5f)/8,.5f));
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            if(c==d)return;
            indices.Add(n);indices.Add(n+2);indices.Add(n+3);
        }
        void OnDestroy(){
            if(mesh)Destroy(mesh);if(material)Destroy(material);if(palette)Destroy(palette);
        }
    }
}
