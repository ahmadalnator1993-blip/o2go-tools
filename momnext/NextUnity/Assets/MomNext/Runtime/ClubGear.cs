using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    // Single-material Meshy skins use attached gear instead of tinting the face and hair.
    public sealed class ClubGear:MonoBehaviour
    {
        Material cloth;
        Transform bag;
        string last;
        void OnDestroy(){if(cloth)Destroy(cloth);}
        public void Change(Outfit item){
            if(last==item.Id)return;last=item.Id;
            if(bag){bag.gameObject.SetActive(false);Destroy(bag.gameObject);}
            if(item.Id=="classic")return;
            Transform spine=null;
            foreach(var bone in GetComponentsInChildren<Transform>(false))
                if(bone.name.EndsWith("Spine2")){spine=bone;break;}
            if(!spine)return;
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)return;
            if(!cloth)cloth=new Material(shader);
            bag=new GameObject("SchoolBag").transform;
            bag.SetParent(transform,false);
            var follow=bag.gameObject.AddComponent<BagAnchor>();follow.Spine=spine;follow.Owner=transform;
            void Piece(Vector3 position,Vector3 scale,uint color,PrimitiveType shape){
                var obj=GameObject.CreatePrimitive(shape);Destroy(obj.GetComponent<Collider>());
                obj.transform.SetParent(bag,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
                var r=obj.GetComponent<Renderer>();r.sharedMaterial=cloth;
                var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
                if(item.Id=="night")block.SetColor("_EmissionColor",Color.cyan*.3f);
                r.SetPropertyBlock(block);
            }
            Piece(new Vector3(0,-.08f,-.167f),new Vector3(.37f,.44f,.214f),item.Top,PrimitiveType.Sphere);
            Piece(new Vector3(0,-.155f,-.241f),new Vector3(.29f,.194f,.096f),item.Bottom,PrimitiveType.Sphere);
            Piece(new Vector3(0,-.016f,-.263f),Vector3.one*.076f,item.Shoe,PrimitiveType.Sphere);
            foreach(int side in new[]{-1,1})Piece(new Vector3(.125f*side,-.047f,.012f),new Vector3(.046f,.305f,.326f),item.Bottom,PrimitiveType.Sphere);
        }
    }
    public sealed class BagAnchor:MonoBehaviour{
        public Transform Spine,Owner;
        void LateUpdate(){if(Spine&&Owner)transform.SetPositionAndRotation(Spine.position,Owner.rotation);}
    }
}
