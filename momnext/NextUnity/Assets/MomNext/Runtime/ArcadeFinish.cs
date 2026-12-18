using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
namespace MomNext
{
    // Sliced faces keep their border geometry, including on narrow safe areas.
    public sealed class ArcadeFinish:BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper v){
            if(!IsActive())return;
            var rect=graphic.rectTransform.rect;
            UIVertex p=default;
            for(int i=0;i<v.currentVertCount;i++){
                v.PopulateUIVertex(ref p,i);
                float t=Mathf.InverseLerp(rect.yMin,rect.yMax,p.position.y);
                Color c=p.color;
                var q=Color.Lerp(c*new Color(.82f,.69f,.76f),c,Mathf.SmoothStep(0,1,t*2.5f));
                q=Color.Lerp(q,Color.white,.19f*t*t);q.a=c.a;p.color=q;v.SetUIVertex(p,i);
            }
        }
    }
    public sealed partial class HaraGame
    {
        Text tagline;
        void LogoWords(){
            if(!tagline)return;
            var words=L("title").Split('\n');
            ArabicLabel.Set(Hud.Title,words[0]);ArabicLabel.Set(tagline,words.Length>1?words[1]:"");
        }
        ArcadeMark Stamp(Transform root,int style,float x,float y,float w,float h){
            var obj=new GameObject("Emblem",typeof(RectTransform),typeof(ArcadeMark));
            obj.transform.SetParent(root,false);
            var mark=obj.GetComponent<ArcadeMark>();mark.Kind=style;mark.raycastTarget=false;
            Box(mark,x,y,w,h);return mark;
        }
        void ThemeMenus(){
            var menu=Hud.StartPanel.transform;
            var sign=menu.Find("TitleBase");
            var title=Hud.Title;
            sign.gameObject.SetActive(false);
            var crest=Stamp(menu,0,.036f,.781f,.928f,.135f);
            crest.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
            crest.transform.localRotation=Quaternion.Euler(0,0,3);
            Box(title,.105f,.813f,.79f,.095f);
            title.transform.localRotation=crest.transform.localRotation;
            title.color=new Color(1,.88f,.2f);title.fontStyle=FontStyle.Bold;
            title.resizeTextMaxSize=94;title.fontSize=94;
            var edge=title.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.055f,.035f,.22f);edge.effectDistance=new Vector2(4,-4);
            tagline=NewLabel(menu,35,Color.white);Box(tagline,.17f,.782f,.66f,.043f);
            tagline.transform.localRotation=crest.transform.localRotation;
            LogoWords();
            void Badge(Button b,int kind,float width=.20f){
                Stamp(b.transform,kind,.035f,.13f,width,.74f);
                var t=b.GetComponentInChildren<Text>(true);if(t)Box(t,.045f+width,.05f,.91f-width,.9f);
            }
            Badge(Hud.Room,1);Badge(Hud.Daily,2);Badge(Hud.AsMom,3);
            Badge(hub,4);Badge(OpenPicker,5,.226f);Badge(Hud.Endless,6,.116f);
            Stamp(Hud.Start.transform,7,.032f,.1f,.121f,.8f);
            Badge(tabA,4);Badge(tabB,8);
            for(int i=0;i<tasks.Length;i++)Badge(tasks[i],i==0||i==8?4:i==6?5:i==9?3:i==7?6:2,.088f);
            Hud.Daily.image.color=new Color(.75f,.63f,1);
            Hud.AsMom.image.color=new Color(1,.52f,.6f);
            var menuBase=menu.Find("MenuBase").GetComponent<Image>();
            menuBase.gameObject.SetActive(false);
            var fog=new GameObject("Footlight",typeof(RectTransform),typeof(HomeFade)).GetComponent<HomeFade>();
            fog.transform.SetParent(menu,false);fog.transform.SetAsFirstSibling();Box(fog,0,0,1,.515f);fog.raycastTarget=false;
            void Tile(Button b,float x,float y,float w,float h){
                Box(b,x,y,w,h);
                var emblem=b.transform.Find("Emblem");
                if(emblem)Box(emblem,.1f,.37f,.8f,.59f);
                var caption=b.GetComponentInChildren<Text>(true);
                if(caption)Box(caption,.035f,.03f,.93f,.36f);
            }
            Tile(Hud.Room,.036f,.304f,.222f,.116f);
            Tile(Hud.Daily,.276f,.304f,.216f,.116f);
            Tile(Hud.AsMom,.509f,.304f,.216f,.116f);
            Tile(hub,.744f,.304f,.218f,.116f);
            Box(MenuBest,.246f,.429f,.508f,.051f);
            Box(Hud.Start,.065f,.033f,.87f,.103f);
            Box(Hud.Endless,.13f,.151f,.74f,.071f);
            Box(Hud.Skip,.059f,.236f,.428f,.053f);
            Box(Hud.Code,.055f,.236f,.719f,.055f);
            CodeSwitch.image.color=new Color(.67f,.84f,1);
            var plate=new GameObject("Record",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            plate.transform.SetParent(menu,false);plate.transform.SetSiblingIndex(MenuBest.transform.GetSiblingIndex());
            plate.sprite=Hud.Start.image.sprite;plate.type=Image.Type.Sliced;plate.raycastTarget=false;
            plate.color=new Color(.03f,.065f,.2f,.86f);Box(plate,.238f,.429f,.524f,.051f);
            RefreshHome();
            foreach(Transform pane in new[]{menu,albumPanel.transform,lobby.transform,Welcome.transform,club.transform,Picker.transform,Hud.ResultPanel.transform,atlas.transform,modal.transform,recover.transform}){
                foreach(var b in pane.GetComponentsInChildren<Button>(true)){
                    if(!b.image||b.GetComponent<ArcadeFinish>())continue;
                    b.gameObject.AddComponent<ArcadeFinish>();
                    var sh=b.GetComponent<Shadow>();if(!sh)sh=b.gameObject.AddComponent<Shadow>();sh.effectDistance=new Vector2(0,-6);sh.effectColor=new Color(.012f,.015f,.09f,.76f);
                    if(!b.GetComponent<MenuPress>())b.gameObject.AddComponent<MenuPress>().Game=this;
                }
            }
            foreach(var root in new[]{club,modal,Welcome,lobby}){
                var bg=new GameObject("Night",typeof(RectTransform),typeof(AtlasSky)).GetComponent<AtlasSky>();
                bg.transform.SetParent(root.transform,false);bg.transform.SetAsFirstSibling();
                Box(bg,0,0,1,1);bg.raycastTarget=false;bg.SetPage(root==club?2:root==modal?1:0,-1,false);
            }
        }
    }
}
