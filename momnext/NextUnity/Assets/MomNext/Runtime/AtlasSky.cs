using UnityEngine;
using UnityEngine.UI;
namespace MomNext
{
    // One static mesh per district view, rebuilt on page and canvas size changes.
    public sealed class AtlasSky:MaskableGraphic
    {
        int district,earned;
        bool expert;
        static readonly Color32[] dusk={
            new Color32(22,109,173,255),new Color32(16,133,125,255),
            new Color32(89,82,175,255),new Color32(167,58,116,255),new Color32(193,79,43,255)};
        public void SetPage(int page,int stars,bool hard){
            district=page;earned=stars;expert=hard;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();
            Rect r=rectTransform.rect;
            if(r.height<=0||r.width<=0)return;
            float aspect=r.width/r.height;
            void V(float x,float y,Color c)=>vh.AddVert(new Vector3(r.x+x*r.width,r.y+y*r.height,0),c,Vector2.zero);
            void Quad(float x,float y,float w,float h,Color lower,Color upper){
                int n=vh.currentVertCount;V(x,y,lower);V(x,y+h,upper);V(x+w,y+h,upper);V(x+w,y,lower);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            void RectFill(float x,float y,float w,float h,Color c)=>Quad(x,y,w,h,c,c);
            void Disk(float x,float y,float radius,Color c){
                int n=vh.currentVertCount;V(x,y,c);
                for(int k=0;k<=32;k++){
                    float a=k*Mathf.PI/16;
                    V(x+radius*Mathf.Sin(a),y+radius*aspect*Mathf.Cos(a),c);
                    if(k>0)vh.AddTriangle(n,n+k,n+k+1);
                }
            }
            Color navy=new Color(.027f,.051f,.15f),sun=new Color(1,.78f,.23f);
            Color sky=expert?Color.Lerp(dusk[district],new Color(.68f,.08f,.28f),.55f):dusk[district];
            Quad(0,0,1,.48f,navy,sky);Quad(0,.48f,1,.52f,sky,navy);
            var rng=new System.Random(179+district);
            float F()=>(float)rng.NextDouble();
            for(int k=0;k<83;k++)RectFill(.005f+.986f*F(),.39f+.6f*F(),.004f,.004f*aspect,new Color(1,1,1,.45f));
            float cx=district%2==0?.897f:.103f;
            Disk(cx,.734f,.101f,new Color(1,.86f,.6f,.12f));
            Disk(cx,.734f,.074f,new Color(1,.84f,.54f,.85f));
            for(int depth=0;depth<2;depth++){
                Color wall=Color.Lerp(navy,sky,depth==0?.52f:.14f);
                float w=depth==0?.08f:.112f;
                for(float x=0;x<1;x+=w){
                    float h=.24f+F()*.29f-depth*.12f;
                    float span=Mathf.Min(w,1-x);
                    RectFill(x,0,span,h,wall);
                    if(span<w*.9f)continue;
                    if(district==1||district==3)Disk(x+w*.5f,h,w*.43f,wall);
                    else RectFill(x+.34f*w,h,w*.18f,.02f+F()*.045f,wall);
                    for(float y=h-.023f;y>.215f;y-=.026f)
                        for(int a=0;a<3;a++)if(F()>.45f)
                            RectFill(x+w*(.12f+a*.29f),y,.013f,.011f,new Color(1,.81f,.36f,.48f));
                }
            }
            Quad(0,0,1,.28f,navy,new Color(navy.r,navy.g,navy.b,0));
            if(earned<0)return;
            for(int j=0;j<18;j++){
                float x=.14f+j*.04f;
                RectFill(x,.841f,.035f,.006f,j<earned?sun:new Color(1,1,1,.22f));
            }
        }
    }
}
