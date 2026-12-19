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
        GameObject homeSheet;
        Button homeMore;
        void SetSheet(bool open){
            homeSheet.SetActive(open);
            if(open)homeSheet.transform.SetAsLastSibling();
        }
        void LogoWords(){
            if(!tagline)return;
            if(homeMore)BtnLabel(homeMore,T("المزيد|More|Plus|Diğer|Más"));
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
            Badge(Hud.Start,7,.132f);
            var playLabel=Hud.Start.GetComponentInChildren<Text>(true);
            playLabel.resizeTextForBestFit=true;playLabel.resizeTextMaxSize=62;
            playLabel.fontStyle=FontStyle.Bold;
            Box(playLabel,.19f,.09f,.76f,.82f);
            Badge(tabA,4);Badge(tabB,8);
            for(int i=0;i<tasks.Length;i++)Badge(tasks[i],i==0||i==8?4:i==6?5:i==9?3:i==7?6:2,.088f);
            Hud.Daily.image.color=new Color(.75f,.63f,1);
            Hud.AsMom.image.color=new Color(1,.52f,.6f);
            var menuBase=menu.Find("MenuBase").GetComponent<Image>();
            menuBase.gameObject.SetActive(false);
            var fog=new GameObject("Footlight",typeof(RectTransform),typeof(HomeFade)).GetComponent<HomeFade>();
            fog.transform.SetParent(menu,false);fog.transform.SetAsFirstSibling();Box(fog,0,0,1,.48f);fog.raycastTarget=false;
            // Leave the cast unobstructed. One primary action, a secondary run and a flat dock.
            Color midnight=new Color(.035f,.065f,.18f,.95f);
            void Quiet(Button b){
                b.image.color=midnight;
                b.GetComponentInChildren<Text>(true).color=Color.white;
            }
            Quiet(OpenPicker);Quiet(Hud.LangToggle);Quiet(Hud.Endless);
            Box(MenuBest,.15f,.296f,.70f,.045f);
            MenuBest.alignment=TextAnchor.MiddleCenter;
            var recordShadow=MenuBest.gameObject.AddComponent<Outline>();
            recordShadow.effectColor=midnight;recordShadow.effectDistance=new Vector2(2,-2);
            Box(Hud.Start,.061f,.191f,.878f,.096f);
            Hud.Start.image.color=new Color(1,.76f,.09f);
            Box(Hud.Endless,.115f,.11f,.77f,.068f);
            homeMore=NewKey(menu,"More",.8f,0,.2f,.1f,Color.clear);
            var dots=NewLabel(homeMore.transform,60,Color.white);
            Box(dots,.05f,.36f,.90f,.62f);dots.text="•••";
            void Dock(Button b,int slot){
                Box(b,.01f+slot*.196f,.009f,.192f,.092f);
                b.image.color=Color.clear;
                var emblem=b.transform.Find("Emblem");
                if(emblem)Box(emblem,.12f,.39f,.76f,.55f);
                var label=b.GetComponentInChildren<Text>(true);
                Box(label,.022f,.03f,.956f,.36f);label.color=Color.white;
                label.alignment=TextAnchor.MiddleCenter;
            }
            Dock(Hud.Room,0);Dock(Hud.Daily,1);Dock(Hud.AsMom,2);Dock(hub,3);Dock(homeMore,4);
            LogoWords();
            homeSheet=new GameObject("QuickMenu",typeof(RectTransform),typeof(Image));
            homeSheet.transform.SetParent(menu,false);Box(homeSheet.transform,0,0,1,1);
            homeSheet.GetComponent<Image>().color=new Color(.017f,.03f,.11f,.85f);
            var close=NewKey(homeSheet.transform,"Close",.78f,.715f,.15f,.07f,Color.white);
            BtnLabel(close,"×");close.onClick.AddListener(()=>SetSheet(false));
            homeMore.onClick.AddListener(()=>SetSheet(true));
            foreach(var item in new Component[]{league,shieldOffer,Hud.Skip,Hud.Code,CodeSwitch})
                item.transform.SetParent(homeSheet.transform,false);
            Box(league,.088f,.57f,.824f,.092f);
            Box(shieldOffer,.088f,.456f,.824f,.092f);
            Box(Hud.Skip,.059f,.337f,.428f,.082f);
            Box(Hud.Code,.055f,.337f,.719f,.082f);
            CodeSwitch.image.color=new Color(.67f,.84f,1);
            league.onClick.AddListener(()=>SetSheet(false));
            Hud.Skip.onClick.AddListener(()=>SetSheet(false));
            SetSheet(false);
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
