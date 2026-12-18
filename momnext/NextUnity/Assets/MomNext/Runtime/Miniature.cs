using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
using System.Collections.Generic;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        Miniature tabletop;
        RawImage board;
        Vector2 pressAt;
        float yaw,zoom,previewUntil;
        bool turning,previewing;
        int previewAction;
        void SetupShowroom(){
            tabletop=gameObject.AddComponent<Miniature>();
            board=new GameObject("Diorama",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            board.transform.SetParent(atlas.transform,false);board.transform.SetSiblingIndex(1);
            Box(board,.005f,.225f,.99f,.61f);board.raycastTarget=false;
            foreach(var t in atlas.GetComponentsInChildren<Image>(true))if(t.name=="Trail")t.enabled=false;
        }
        void DrawMini(){
            if(!tabletop)return;
            tabletop.Map(page,book,board,Accent(Campaign.Stages[page*6]),hard);
            for(int i=0;i<6;i++){
                int idx=6*page+i;
                float x=i%2==0?.377f:.033f;
                var b=route[i];Box(b,x,.752f-.102f*i,.59f,.078f);
                Box(b.GetComponentInChildren<Text>(true),.02f,.04f,.71f,.92f);
                localArt[i].gameObject.SetActive(false);
                if(idx==book.OpenCount-1)Box(pawn,i%2==0?.027f:.84f,.755f-.102f*i,.131f,.073f);
            }
        }
        void ShowroomTick(){
            if(!tabletop)return;
            if(!atlas.activeSelf&&(!club.activeSelf||!garageTab)&&(!lobby.activeSelf||selectedPet==0||albumPanel.activeSelf))tabletop.Hide();
            if(lobby.activeSelf&&selectedPet!=0&&!albumPanel.activeSelf)tabletop.Companion(selectedPet,petPortrait,CamRig.ReducedMotion);
            if(!Picker.activeSelf){
                if(turning||yaw!=0||zoom!=0||previewing){
                    Kid.localRotation=Quaternion.identity;
                    if(previewing&&!_running)KidRig.Play("Idle");
                    turning=previewing=false;zoom=yaw=0;
                }
                return;
            }
            if(Input.touchCount==2){
                var a=Input.GetTouch(0);var b=Input.GetTouch(1);
                zoom=Mathf.Clamp(zoom+((a.position-b.position).magnitude-(a.position-b.position-a.deltaPosition+b.deltaPosition).magnitude)/Screen.height*3,-.31f,.44f);
                turning=false;
            }else{
                Vector2 p=Input.mousePosition;
                if(Input.GetMouseButtonDown(0)&&p.y>.405f*Screen.height&&p.y<.771f*Screen.height&&p.x>.2f*Screen.width&&p.x<.8f*Screen.width){
                    pressAt=p;turning=true;
                }
                if(turning&&Input.GetMouseButton(0)){
                    yaw=(p.x-pressAt.x)*300/Screen.width;
                    Kid.localRotation=Quaternion.Euler(0,yaw,0);
                }
                if(turning&&Input.GetMouseButtonUp(0)){
                    turning=false;
                    if((p-pressAt).magnitude<Screen.width*.04f){
                        previewAction=(previewAction+1)%3;
                        KidRig.Play(previewAction==1?"Run":previewAction==2?"Jump":"LookBackLaugh");
                        previewUntil=Time.unscaledTime+1.38f;previewing=true;
                    }else if(Mathf.Abs(yaw)>185&&!_watching)Browse(_choice+(yaw>0?15:1));
                }
            }
            if(!turning){yaw=Mathf.MoveTowards(yaw,0,Time.unscaledDeltaTime*280);Kid.localRotation=Quaternion.Euler(0,yaw,0);}
            if(previewing&&Time.unscaledTime>=previewUntil){KidRig.Play("Idle");previewing=false;}
        }
    }
    public sealed class Miniature:MonoBehaviour
    {
        Camera lens;
        RenderTexture target;
        Transform root,spin;
        WalkVisibility street;
        Material paint;
        int last=-1;
        bool still;
        readonly Dictionary<int,Mesh> shapes=new Dictionary<int,Mesh>();
        static readonly Vector3 offset=new Vector3(350,90,-500);
        void Init(int w,int h,RawImage output){
            if(!lens){
                lens=new GameObject("ModelCamera").AddComponent<Camera>();lens.orthographic=true;
                lens.cullingMask=1<<30;lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new Color(.04f,.085f,.21f,0);
                lens.nearClipPlane=.1f;lens.farClipPlane=40;lens.allowHDR=false;
                paint=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                street=FindFirstObjectByType<WalkVisibility>();
            }
            if(root){root.gameObject.SetActive(false);Destroy(root.gameObject);}
            if(!target||target.width!=w||target.height!=h){
                Free();target=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32);target.Create();
            }
            lens.enabled=true;lens.targetTexture=target;
            output.texture=target;
            root=new GameObject("Showroom").transform;root.position=offset;
            spin=null;
        }
        Transform Clone(string id,Vector3 p,float size){
            if(!street||street.Items==null)return null;
            foreach(var obj in street.Items){
                if(!obj||obj.name!="Walk_"+id)continue;
                var copy=Instantiate(obj,root);copy.SetActive(true);
                foreach(var t in copy.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
                copy.transform.localPosition=p;copy.transform.localScale=Vector3.one*size;
                copy.transform.localRotation=Quaternion.Euler(0,150,0);
                return copy.transform;
            }
            return null;
        }
        void Tint(Renderer r,Color c){
            var b=new MaterialPropertyBlock();b.SetColor("_BaseColor",c);r.SetPropertyBlock(b);
        }
        Transform Part(PrimitiveType type,Vector3 p,Vector3 size,Color c){
            if(!shapes.TryGetValue((int)type,out var shape)){
                var s=GameObject.CreatePrimitive(type);shape=s.GetComponent<MeshFilter>().sharedMesh;
                s.SetActive(false);Destroy(s);shapes[(int)type]=shape;
            }
            var g=new GameObject("Set",typeof(MeshFilter),typeof(MeshRenderer));g.layer=30;
            g.GetComponent<MeshFilter>().sharedMesh=shape;
            g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=size;
            var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=paint;Tint(r,c);
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }
        public void Map(int zone,MapSave data,RawImage output,Color tint,bool expert){
            int w=QualityTiers.Tier==0?256:480;
            Init(w,(int)(w*1.33f),output);last=-2;
            lens.orthographicSize=5; lens.aspect=1/1.33f;
            lens.transform.SetPositionAndRotation(offset+new Vector3(0,14,-10),Quaternion.LookRotation(new Vector3(0,-14,10)));
            var sea=Color.Lerp(new Color(.048f,.093f,.23f),tint,.26f);
            Part(PrimitiveType.Cube,new Vector3(0,-.45f,0),new Vector3(8,.5f,13),sea);
            var path=expert?new Color(.95f,.32f,.37f):new Color(1,.71f,.12f);
            Vector3 prev=default;
            for(int i=0;i<6;i++){
                int n=zone*6+i;
                float x=i%2==0?-1.99f:1.99f;
                var p=new Vector3(x,0,4.79f-i*2.04f);
                if(i>0){
                    var d=p-prev;
                    for(int k=0;k<10;k++){
                        float u=(k+.5f)/10;
                        var q=Vector3.Lerp(prev,p,u);q.x=Mathf.Lerp(prev.x,p.x,Mathf.SmoothStep(0,1,u));
                        var tile=Part(PrimitiveType.Cube,q-Vector3.up*.11f,new Vector3(.31f,.12f,.71f),n<data.OpenCount?path:Color.gray);
                        tile.localRotation=Quaternion.LookRotation(new Vector3(d.x*6*u*(1-u),0,d.z));
                    }
                }
                Part(PrimitiveType.Cylinder,p,new Vector3(1.48f,.14f,1.48f),n<data.OpenCount?path:Color.gray);
                Part(PrimitiveType.Cylinder,p+Vector3.up*.15f,new Vector3(1.27f,.025f,1.27f),tint);
                Clone(Campaign.Stages[n].Landmark,p+Vector3.up*.19f,.71f);
                for(int j=0;j<3;j++){
                    float h=.25f+.15f*((j+zone+i)%4);
                    var home=new Vector3(-x+.68f*(j-1),h*.5f-.19f,p.z+.22f);
                    Part(PrimitiveType.Cube,home,new Vector3(.62f,h,.75f),Color.Lerp(tint,Color.white,.55f));
                    Part(PrimitiveType.Cube,home+Vector3.up*h*.5f,new Vector3(.69f,.09f,.79f),zone%2==1?path:tint);
                }
                prev=p;
            }
        }
        public void Companion(int id,RawImage output,bool reduced){
            still=reduced;
            int key=100+id;
            if(last==key&&lens&&lens.enabled)return;
            int res=QualityTiers.Tier==0?128:256;
            Init(res,res,output);last=key;
            lens.orthographicSize=.52f;lens.aspect=1;
            var aim=new Vector3(0,.365f,0);var d=new Vector3(0,.86f,-4);
            lens.transform.SetPositionAndRotation(offset+aim+d,Quaternion.LookRotation(-d));
            Part(PrimitiveType.Cylinder,Vector3.down*.035f,new Vector3(.96f,.035f,.96f),new Color(.05f,.64f,.73f));
            spin=PetMaker.Create(id,street).transform;spin.SetParent(root,false);
            spin.localPosition=Vector3.zero;
            if(id<=2)spin.localScale*=1.33f;
            foreach(var t in spin.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            spin.localRotation=Quaternion.Euler(0,157,0);
        }
        public void Ride(int id,RawImage output,bool reduced){
            if(id==0){Hide();return;}
            still=reduced;
            if(last==id&&lens&&lens.enabled){output.texture=target;return;}
            int res=QualityTiers.Tier==0?256:512;
            Init(res,res,output);last=id;
            lens.orthographicSize=1;lens.aspect=1;
            var p=new Vector3(0,.54f,0);var d=new Vector3(0,1.6f,-4);
            lens.transform.SetPositionAndRotation(offset+p+d,Quaternion.LookRotation(-d));
            Part(PrimitiveType.Cylinder,Vector3.down*.05f,new Vector3(1.93f,.05f,1.93f),new Color(.13f,.42f,.61f));
            spin=Clone(Balance.Models[id],Vector3.zero,id==4?1.52f:1);
            if(spin&&id==7)foreach(var r in spin.GetComponentsInChildren<Renderer>())Tint(r,new Color(1.65f,1.07f,.16f));
        }
        void Update(){if(spin&&!still&&lens.enabled){
            if(last>=101&&last<=105)spin.localRotation=Quaternion.Euler(0,180+Mathf.Sin(Time.unscaledTime*1.7f)*32,0);
            else spin.Rotate(0,Time.unscaledDeltaTime*36,0);
        }}
        public void Hide(){if(!lens||!lens.enabled)return;lens.enabled=false;last=-1;if(root)root.gameObject.SetActive(false);}
        void Free(){if(target){lens.targetTexture=null;target.Release();Destroy(target);}}
        void OnDestroy(){Free();if(lens)Destroy(lens.gameObject);if(root)Destroy(root.gameObject);if(paint)Destroy(paint);}
    }
}
