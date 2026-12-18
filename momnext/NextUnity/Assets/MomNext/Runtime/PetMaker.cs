using UnityEngine;
namespace MomNext
{
    public sealed class PetMaker:MonoBehaviour
    {
        Material paint;
        public static GameObject Create(int n,WalkVisibility street){
            if(n<=2&&street&&street.Items!=null){
                foreach(var o in street.Items)if(o&&o.name==(n==1?"Walk_pet_cat":"Walk_pet_dog")){
                    var copy=Instantiate(o);copy.transform.rotation=Quaternion.identity;
                    copy.SetActive(true);copy.transform.localScale*=.77f;return copy;
                }
            }
            var root=new GameObject("Buddy"+n);
            var style=root.AddComponent<PetMaker>();
            style.paint=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Color coat=n==4?new Color(.02f,.77f,.67f):n==5?new Color(.87f,.58f,.34f):new Color(.97f,.91f,.86f);
            Color ink=new Color(.055f,.052f,.15f),pink=new Color(1,.43f,.54f);
            Transform blob(string name,Vector3 xyz,Vector3 size,Color c){
                var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);Destroy(obj.GetComponent<Collider>());
                obj.name=name;obj.transform.SetParent(root.transform,false);obj.transform.localPosition=xyz;obj.transform.localScale=size;
                var renderer=obj.GetComponent<Renderer>();renderer.sharedMaterial=style.paint;
                var b=new MaterialPropertyBlock();b.SetColor("_BaseColor",c);renderer.SetPropertyBlock(b);
                return obj.transform;
            }
            blob("Body",new Vector3(0,.2f,0),new Vector3(.32f,.34f,.41f),coat);
            blob("Head",new Vector3(0,.42f,.16f),new Vector3(.41f,.37f,.36f),coat);
            blob("Nose",new Vector3(0,.39f,.34f),new Vector3(.075f,.074f,n==4?.15f:.06f),n==4?Color.yellow:pink);
            blob("Tail",new Vector3(0,.24f,-.21f),new Vector3(.123f,.124f,n==4?.28f:.13f),n==4?Color.blue:Color.white);
            for(int i=-1;i<=1;i+=2){
                blob("Eye",new Vector3(.091f*i,.46f,.316f),new Vector3(.052f,.067f,.044f),ink);
                blob("Foot",new Vector3(.09f*i,.062f,.04f),new Vector3(.12f,.117f,.22f),n==5?ink:coat);
                if(n!=4)blob("Ear",new Vector3(.12f*i,.624f,.135f),new Vector3(.098f,n==5?.16f:.32f,.082f),n==5?ink:pink).localRotation=Quaternion.Euler(-13,0,-i*15);
                else blob("Wing",new Vector3(.148f*i,.26f,0),new Vector3(.17f,.096f,.31f),Color.blue);
            }
            return root;
        }
        void OnDestroy(){if(paint)Destroy(paint);}
    }
}
