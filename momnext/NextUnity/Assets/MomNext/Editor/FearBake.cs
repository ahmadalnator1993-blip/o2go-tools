using UnityEditor;
using UnityEngine;
namespace MomNext.EditorTools
{
    public static partial class HaraSceneBuilder
    {
        static void FearPose(GameObject obj,SkinnedMeshRenderer r,string id,Transform head){
            if(!head)return;
            var root=obj.transform.parent;
            var mesh=new Mesh();r.BakeMesh(mesh,false);
            var v=mesh.vertices;Object.DestroyImmediate(mesh);
            if(v.Length==0)return;
            var pivot=root.InverseTransformPoint(head.position);
            var delta=new Vector3[v.Length];float top=0,front=0;
            for(int i=0;i<v.Length;i++){
                v[i]=root.InverseTransformPoint(r.transform.TransformPoint(v[i]))-pivot;
                top=Mathf.Max(top,v[i].y);
                if(v[i].y>0)front=Mathf.Max(front,v[i].z);
            }
            if(top<.1f||front<.05f)return;
            int count=0;
            for(int i=0;i<v.Length;i++){
                var p=v[i];float y=p.y/top,x=Mathf.Abs(p.x)/top;
                if(x>.48f||y<-.04f||y>.73f||p.z<front*.46f)continue;
                float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.86f,p.z/front))*(1-Mathf.SmoothStep(0,1,x/.48f));
                float B(float center,float width)=>Mathf.Exp(-Mathf.Pow((y-center)/width,2));
                float lift=top*mask*(.054f*B(.48f,.119f)-.025f*B(.294f,.072f)-.033f*B(.12f,.085f));
                if(Mathf.Abs(lift)<.00008f)continue;
                delta[i]=r.transform.InverseTransformVector(root.TransformVector(Vector3.up*lift));count++;
            }
            if(count<12)return;
            var copy=Object.Instantiate(r.sharedMesh);copy.AddBlendShapeFrame("Startled",100,delta,null,null);
            var path=Gen+"/Startled_"+id+".asset";
            AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(copy,path);r.sharedMesh=copy;
            Debug.Log("[Chase] expression "+id+" vertices "+count);
        }
    }
}
