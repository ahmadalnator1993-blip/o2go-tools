using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace MomNext.EditorTools
{
    public static partial class HaraSceneBuilder
    {
        // One set per reusable street chunk. The outer lanes end at x = +/-3.2.
        static void PopulateWalks(StreetLoop road, Material shadow)
        {
            int count=0;
            void Place(int chunk,int side,float z,string id,float size,float up=0){
                var root=new GameObject("Walk_"+id).transform;
                root.SetParent(road.transform.GetChild(chunk),false);
                root.localPosition=new Vector3(side*4.18f,.17f+up,z);
                string path=Chars+"/Side/"+id;
                var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(path+".fbx");
                bool prop=id.StartsWith("prop_"),ride=id.StartsWith("ride_");
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path+(prop?".png":".jpg"));
                if(!fbx||!tex)throw new FileNotFoundException(path);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(fbx);
                model.transform.SetParent(root,false);
                var material=Mat("Walk_"+id,Color.white,.82f,tex);
                var renderers=model.GetComponentsInChildren<Renderer>(true);
                var bounds=new Bounds();
                bool first=true;
                void Include(Vector3 v){
                    var p=root.InverseTransformPoint(v);
                    if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);
                }
                foreach(var r in renderers){
                    r.sharedMaterials=Enumerable.Repeat(material,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();
                    r.shadowCastingMode=ShadowCastingMode.Off;
                    if(r is SkinnedMeshRenderer sr){
                        var mesh=new Mesh();sr.BakeMesh(mesh,false);
                        foreach(var v in mesh.vertices)Include(sr.transform.TransformPoint(v));
                        Object.DestroyImmediate(mesh);sr.quality=SkinQuality.Bone2;
                    }else {Include(r.bounds.min);Include(r.bounds.max);}
                }
                if(first||bounds.size.magnitude<.0001f)throw new InvalidDataException(id);
                float maxDim=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
                float scale=size/Mathf.Max(.001f,prop||ride?maxDim:bounds.size.y);
                scale=Mathf.Min(scale,1.58f/Mathf.Max(.001f,new Vector2(bounds.size.x,bounds.size.z).magnitude));
                var floor=bounds.center;floor.y=bounds.min.y;
                model.transform.localPosition=(model.transform.localPosition-floor)*scale;
                model.transform.localScale*=scale;
                root.localRotation=Quaternion.Euler(0,-side*(ride?28f:prop?93f:123f),0);
                if(!prop&&!ride){
                    var anim=model.GetComponent<Animator>();if(!anim)anim=model.AddComponent<Animator>();
                    anim.runtimeAnimatorController=Controller(id,path+".fbx");
                    anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.CullCompletely;
                }
                if(up==0){
                    var q=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.transform.SetParent(root,false);q.transform.localPosition=Vector3.up*.016f;
                    q.transform.localRotation=Quaternion.Euler(90,0,0);
                    q.transform.localScale=Vector3.one*Mathf.Min(1.4f,size*.8f);
                    var r=q.GetComponent<Renderer>();r.sharedMaterial=shadow;r.shadowCastingMode=ShadowCastingMode.Off;
                }
                var visibility=road.gameObject.GetComponent<WalkVisibility>();
                visibility.Items[count++]=root.gameObject;
            }
            road.gameObject.AddComponent<WalkVisibility>().Items=new GameObject[30];
            Place(0,-1,6,"aunt",1.63f);Place(0,-1,9,"pet_cat",.58f);
            Place(0,1,21,"dad",1.8f);Place(0,1,24,"ride_bike",1.45f);
            Place(1,1,6,"kaak_seller",1.74f);Place(1,1,9,"prop_bread_cart",1.85f);
            Place(1,-1,21,"football_kid2",1.41f);Place(1,-1,24,"ride_skate",.88f);
            Place(2,-1,6,"grandpa",1.62f);Place(2,-1,9,"pet_dog",.66f);
            Place(2,1,21,"neighbor",1.66f);Place(2,1,24,"ride_scooter",1.13f);
            Place(3,1,6,"shopkeeper",1.7f);Place(3,1,9,"prop_veg_cart",1.55f);
            Place(3,-1,21,"prop_crates",1.12f);Place(3,-1,24,"prop_sacks",1.21f);
            Place(4,-1,6,"guest_man1",1.78f);Place(4,-1,9,"guest_woman1",1.7f);
            Place(4,1,21,"guest_man2",1.78f);Place(4,1,24,"guest_woman2",1.7f);
            Place(4,1,22,"prop_lanterns",1.8f,2.65f);
            Place(5,1,6,"taxi_driver",1.72f);Place(5,1,9,"prop_tyres",1.15f);
            Place(5,-1,21,"ride_escooter",1.3f);Place(5,-1,24,"prop_barrels",1.33f);
            Place(6,-1,6,"uncle",1.77f);Place(6,-1,9,"ride_cart",1.13f);
            Place(6,1,21,"ride_roller",.52f);Place(7,1,6,"prop_pots",1.3f);
            Place(7,-1,21,"prop_sign",1.25f,2.37f);
            Debug.Log("[StreetCast] Loaded "+count);
        }
    }
}
