using UnityEditor;
using UnityEngine;
using System.Linq;
namespace MomNext.EditorTools
{
    public static partial class HaraSceneBuilder
    {
        static void BakeLift(GameObject obj,SkinnedMeshRenderer r,bool mother=false)
        {
            var root=obj.transform.parent;
            var bones=obj.GetComponentsInChildren<Transform>(true);
            Transform Bone(string key)=>bones.FirstOrDefault(b=>b.name.EndsWith(key,System.StringComparison.OrdinalIgnoreCase));
            var prefix=mother?"Left":"Right";var hip=Bone("Hips");var arm=Bone(prefix+"Arm");var elbow=Bone(prefix+"ForeArm");var hand=Bone(prefix+"Hand");
            if(!hip||!arm||!elbow||!hand)throw new System.IO.InvalidDataException("Fahd rig");
            float side=Mathf.Sign(root.InverseTransformPoint(arm.position).x-root.InverseTransformPoint(hip.position).x);
            var rest=new Mesh();r.BakeMesh(rest,false);
            var copy=Object.Instantiate(r.sharedMesh);copy.ClearBlendShapes();
            var points=rest.vertices;var delta=new Vector3[points.Length];
            float waist=root.InverseTransformPoint(hip.position).y;
            int count=0;
            for(int i=0;i<points.Length;i++){
                var p=root.InverseTransformPoint(r.transform.TransformPoint(points[i]));
                // Smooth envelope leaves footwear, arms and the far side untouched.
                float s=p.x*side*(mother?.76f:1);
                float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.16f,s))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.137f,.235f,p.y))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(waist+.12f,waist-.08f,p.y))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.308f,.225f,s));
                if(w<=0)continue;
                float lift=Mathf.Lerp(.16f,.06f,Mathf.InverseLerp(.24f,waist,p.y));
                Vector3 d=new Vector3(side*((mother?.072f:.042f)+.009f*Mathf.Sin(p.y*54)),lift*(mother?1.22f:1),.018f)*w;
                delta[i]=r.transform.InverseTransformVector(root.TransformVector(d));count++;
            }
            Object.DestroyImmediate(rest);
            copy.AddBlendShapeFrame(mother?"GatherLeft":"GatherRight",100,delta,null,null);
            string path=Gen+(mother?"/MomCloth.asset":"/FahdCloth.asset");AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(copy,path);
            r.sharedMesh=copy;
            var liftRig=obj.AddComponent<ThobeLift>();
            liftRig.Mother=mother;liftRig.Arm=arm;liftRig.Elbow=elbow;liftRig.Hand=hand;liftRig.Cloth=r;liftRig.Hip=hip;liftRig.Side=side;
            Debug.Log("[Fahd] Gather vertices "+count);
        }
    }
}
