using UnityEngine;
using UnityEngine.UI;
namespace MomNext
{
    public sealed class HomeFade:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();var r=rectTransform.rect;
            for(int i=0;i<3;i++){
                float y=r.yMin+r.height*(i==0?0:i==1?.61f:1f);
                Color c=new Color(.014f,.032f,.13f,i==0?.99f:i==1?.84f:0);
                vh.AddVert(new Vector3(r.xMin,y,0),c,Vector2.zero);
                vh.AddVert(new Vector3(r.xMax,y,0),c,Vector2.zero);
                if(i>0){int n=i*2;vh.AddTriangle(n-2,n,n+1);vh.AddTriangle(n-2,n+1,n-1);}
            }
        }
    }
}
