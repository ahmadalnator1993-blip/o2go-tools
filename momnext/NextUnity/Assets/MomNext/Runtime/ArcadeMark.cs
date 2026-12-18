using UnityEngine;
using UnityEngine.UI;
namespace MomNext
{
    public sealed class ArcadeMark:MaskableGraphic
    {
        public int Kind;
        protected override void OnPopulateMesh(VertexHelper v){
            v.Clear();var r=rectTransform.rect;
            float s=Mathf.Min(r.width,r.height);
            Color ink=new Color32(18,24,79,255),red=new Color32(249,56,89,255),gold=new Color32(255,199,27,255),
                white=Color.white,blue=new Color32(34,161,236,255),mint=new Color32(50,238,194,255);
            void P(float x,float y,Color c)=>v.AddVert(r.center+new Vector2((x-.5f)*(Kind==0?r.width:s),(y-.5f)*(Kind==0?r.height:s)),c,Vector2.zero);
            void Q(Color c,float a,float b,float d,float e,float f,float g,float h,float i){
                int n=v.currentVertCount;P(a,b,c);P(d,e,c);P(f,g,c);P(h,i,c);
                v.AddTriangle(n,n+1,n+2);v.AddTriangle(n,n+2,n+3);
            }
            void B(Color c,float x,float y,float w,float h)=>Q(c,x,y,x,y+h,x+w,y+h,x+w,y);
            void D(Color c,float x,float y,float w,float h){
                int n=v.currentVertCount;P(x,y,c);
                for(int j=0;j<=20;j++){float t=j*Mathf.PI*.1f;P(x+w*Mathf.Sin(t),y+h*Mathf.Cos(t),c);if(j>0)v.AddTriangle(n,n+j,n+j+1);}
            }
            void Star(float x,float y,float rad,Color c){
                int n=v.currentVertCount;P(x,y,c);
                for(int j=0;j<=10;j++){float t=j*Mathf.PI*.2f;float l=j%2==0?rad:rad*.48f;P(x+l*Mathf.Sin(t),y+l*Mathf.Cos(t),c);if(j>0)v.AddTriangle(n,n+j,n+j+1);}
            }
            switch(Kind){
                case 0:
                    Q(red,.02f,.12f,.094f,.82f,.99f,.86f,.925f,.08f);
                    Q(ink,.052f,.17f,.074f,.95f,.967f,.9f,.9f,.14f);
                    Q(blue,.057f,.4f,.09f,.91f,.948f,.86f,.881f,.32f);
                    Q(ink,.162f,.03f,.21f,.42f,.844f,.42f,.806f,.02f);
                    B(gold,.008f,.65f,.086f,.045f);B(white,.033f,.56f,.074f,.032f);
                    B(gold,.911f,.24f,.075f,.043f);break;
                case 1:
                    B(ink,.17f,.09f,.66f,.53f);B(gold,.24f,.15f,.52f,.42f);
                    Q(ink,.02f,.5f,.5f,.97f,.98f,.5f,.5f,.39f);
                    Q(red,.13f,.55f,.5f,.88f,.87f,.55f,.5f,.53f);B(ink,.41f,.14f,.19f,.27f);break;
                case 2:
                    B(ink,.07f,.09f,.86f,.76f);B(white,.14f,.16f,.72f,.58f);B(red,.13f,.64f,.74f,.15f);
                    B(ink,.24f,.71f,.09f,.23f);B(ink,.67f,.71f,.09f,.23f);Star(.5f,.4f,.23f,gold);break;
                case 3:
                    D(ink,.59f,.63f,.31f,.34f);D(ink,.39f,.3f,.26f,.28f);
                    D(red,.59f,.64f,.25f,.28f);D(red,.39f,.3f,.2f,.22f);
                    Q(white,.28f,.49f,.62f,.73f,.66f,.65f,.32f,.38f);
                    Q(white,.62f,.72f,.69f,.72f,.73f,.39f,.65f,.39f);D(gold,.64f,.69f,.067f,.067f);break;
                case 4:
                    D(ink,.33f,.77f,.2f,.17f);D(ink,.67f,.77f,.2f,.17f);
                    D(red,.33f,.77f,.119f,.09f);D(red,.67f,.77f,.119f,.09f);
                    B(ink,.09f,.07f,.82f,.63f);B(red,.16f,.13f,.68f,.47f);
                    B(ink,.046f,.45f,.908f,.25f);B(red,.1f,.51f,.8f,.13f);B(gold,.413f,.125f,.174f,.556f);break;
                case 5:
                    D(ink,.5f,.5f,.47f,.47f);D(blue,.5f,.5f,.396f,.396f);Star(.5f,.49f,.38f,gold);break;
                case 6:
                    for(int j=0;j<2;j++){float x=.29f+j*.42f;D(ink,x,.5f,.275f,.28f);D(mint,x,.5f,.137f,.138f);}break;
                case 7:
                    Q(ink,.03f,.11f,.03f,.83f,.34f,.95f,.34f,.22f);
                    Q(white,.09f,.19f,.09f,.79f,.33f,.88f,.33f,.28f);
                    Q(ink,.32f,.22f,.32f,.95f,.64f,.81f,.64f,.06f);
                    Q(mint,.36f,.27f,.36f,.86f,.62f,.74f,.62f,.15f);
                    Q(ink,.62f,.06f,.62f,.81f,.96f,.92f,.96f,.18f);
                    Q(white,.65f,.15f,.65f,.77f,.9f,.84f,.9f,.23f);
                    D(red,.56f,.65f,.228f,.224f);Q(red,.35f,.57f,.77f,.57f,.56f,.24f,.56f,.24f);D(white,.56f,.65f,.09f,.09f);break;
                case 9:
                    B(ink,.38f,.83f,.24f,.14f);D(ink,.5f,.46f,.43f,.43f);D(white,.5f,.46f,.35f,.35f);
                    B(ink,.46f,.42f,.08f,.31f);B(ink,.47f,.42f,.25f,.08f);D(red,.5f,.46f,.086f,.086f);break;
                case 10:
                    D(ink,.5f,.5f,.46f,.46f);D(gold,.5f,.5f,.397f,.397f);
                    D(new Color(1,.51f,.04f),.5f,.5f,.307f,.307f);Star(.5f,.5f,.284f,white);break;
                case 11:
                    B(ink,.07f,.08f,.86f,.14f);B(ink,.14f,.15f,.12f,.78f);
                    B(ink,.2f,.43f,.7f,.5f);
                    for(int j=0;j<4;j++)for(int k=0;k<2;k++)if((j+k)%2==0)B(white,.26f+j*.15f,.48f+k*.2f,.15f,.2f);break;
                case 12:case 13:case 14:case 15:
                    D(ink,.5f,.49f,.497f,.49f);D(white,.5f,.52f,.465f,.46f);
                    D(Kind==12?gold:Kind==13?mint:Kind==14?blue:red,.5f,.52f,.413f,.411f);
                    if(Kind==12){
                        D(ink,.5f,.55f,.314f,.222f);Q(ink,.34f,.44f,.53f,.41f,.32f,.22f,.32f,.22f);
                        for(int j=0;j<3;j++)D(white,.36f+.14f*j,.55f,.044f,.044f);
                    }else if(Kind==13){
                        Q(ink,.23f,.73f,.77f,.73f,.72f,.38f,.28f,.38f);
                        Q(ink,.28f,.39f,.72f,.39f,.5f,.19f,.5f,.19f);Star(.5f,.53f,.18f,gold);
                    }else if(Kind==14){
                        D(ink,.5f,.423f,.268f,.16f);D(ink,.5f,.627f,.195f,.213f);
                        D(gold,.5f,.59f,.152f,.147f);D(ink,.46f,.55f,.06f,.029f);D(ink,.54f,.55f,.06f,.029f);
                        D(ink,.45f,.63f,.019f,.024f);D(ink,.55f,.63f,.019f,.024f);
                    }else{
                        D(ink,.37f,.323f,.082f,.082f);D(ink,.69f,.446f,.082f,.082f);
                        Q(ink,.18f,.4f,.18f,.57f,.8f,.79f,.82f,.62f);
                        Q(gold,.23f,.48f,.23f,.54f,.77f,.73f,.77f,.67f);
                    }break;
                default:
                    D(ink,.5f,.5f,.47f,.47f);D(gold,.5f,.5f,.345f,.345f);D(ink,.5f,.5f,.26f,.26f);D(white,.5f,.5f,.09f,.09f);break;
            }
        }
    }
}
