using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        int pending;
        Button launch,cardBack;
        RawImage picture,pawn;
        Text description,placeTitle;
        readonly RawImage[] localArt=new RawImage[6];
        AtlasSky skyline;
        Sprite starIcon;
        readonly Image[,] medals=new Image[6,3];
        Sprite StarIcon(){
            if(starIcon)return starIcon;
            var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int j=0;j<64;j++)for(int i=0;i<64;i++){
                float x=i-31.5f,y=j-31.5f;float theta=Mathf.Atan2(x,y)+Mathf.PI*.2f;
                float phi=Mathf.Abs(Mathf.Repeat(theta,Mathf.PI*.4f)-Mathf.PI*.2f);
                float radius=31f*Mathf.Cos(1.18f)/Mathf.Cos(1.18f-phi);
                tex.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(x*x+y*y))));
            }
            tex.Apply();starIcon=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f);return starIcon;
        }
        Image Star(Transform p){
            var b=new GameObject("Star",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            b.transform.SetParent(p,false);b.sprite=StarIcon();b.preserveAspect=true;b.raycastTarget=false;return b;
        }
        void SetupCard(){
            skyline=new GameObject("District",typeof(RectTransform),typeof(AtlasSky)).GetComponent<AtlasSky>();
            skyline.transform.SetParent(atlas.transform,false);skyline.transform.SetAsFirstSibling();
            skyline.raycastTarget=false;Box(skyline,0,0,1,1);
            for(int j=0;j<6;j++){
                var b=route[j];var t=b.GetComponentInChildren<Text>(true);Box(t,.208f,.09f,.57f,.82f);
                localArt[j]=ArtAt(b.gameObject,.015f,.085f,.207f,.83f);
                for(int k=0;k<3;k++){
                    var gold=Star(b.transform);Box(gold,.762f+k*.072f,.33f,.071f,.38f);medals[j,k]=gold;
                }
            }
            pawn=ArtAt(atlas,.012f,.718f,.15f,.079f);
            mode=KeyAt(atlas,"Difficulty",.31f,.119f,.38f,.047f,aqua,()=>{
                hard=!hard;book=hard?expert:normal;DrawPage((book.OpenCount-1)/6);
            });
            picture=ArtAt(modal,.22f,.51f,.56f,.278f);
            placeTitle=Note(modal,"",.05f,.812f,.9f,.108f,60,yellow);
            var goals=new GameObject("Goals",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            goals.transform.SetParent(modal.transform,false);Box(goals,.053f,.242f,.894f,.269f);
            goals.sprite=Hud.Start.image.sprite;goals.type=Image.Type.Sliced;
            goals.raycastTarget=false;goals.color=new Color(.02f,.045f,.14f,.90f);
            description=Note(modal,"",.078f,.252f,.844f,.249f,39,snow);
            launch=KeyAt(modal,"Go",.11f,.138f,.78f,.085f,yellow,()=>{modal.SetActive(false);StartMap(pending);});
            cardBack=KeyAt(modal,"Return",.3f,.04f,.4f,.065f,snow,()=>modal.SetActive(false));
        }
        void SelectCard(int id){
            if(id>book.OpenCount)return;
            pending=id;var m=Campaign.Stages[id-1];
            modal.SetActive(true);modal.transform.SetAsLastSibling();
            picture.texture=IconOf(m.Landmark);placeTitle.color=Accent(m);
            ArabicLabel.Set(placeTitle,m.Id+"   "+m.Name(_lang));
            int mask=book.stars[id-1];string Mark(int bit)=>((mask&bit)!=0?"+  ":"–  ");
            var info=Mark(1)+UiText.Format("distance",_lang,m.Metres)+"\n"+Mark(2)+UiText.Format("coins",_lang,id+4)+"\n"+
                Mark(4)+T("اخلص بدون ضربة|Finish without a hit|Termine sans choc|Hasar almadan bitir|Termina sin golpes");
            if(mask==0)info+="\n"+T("مكافأة أول فوز|First clear|Première victoire|İlk zafer|Primera victoria")+"  +"+m.Bonus*(hard?2:1);
            info+="\n"+T("جائزة المنطقة|Area prize|Prix de zone|Bölge ödülü|Premio de zona")+"  "+book.District((id-1)/6)+"/18   "+ThemePrize((id-1)/6);
            info+="\n"+BadgeLine(id);
            ArabicLabel.Set(description,info);BtnLabel(cardBack,L("room_back"));BtnLabel(launch,L("start_story"));
        }
        void StyleAtlas(){
            mode.gameObject.SetActive(normal.Complete);
            BtnLabel(mode,hard?NormalTitle:ExpertTitle);
            Box(brief,.04f,normal.Complete?.17f:.115f,.92f,normal.Complete?.057f:.104f);
            skyline.SetPage(page,book.District(page),hard);
            chapter.color=hard?new Color(1,.62f,.79f):Color.white;
            if(hard)ArabicLabel.Set(chapter,ExpertTitle+"   "+DistrictName());
            int active=book.OpenCount-1-6*page;
            pawn.gameObject.SetActive(active>=0&&active<6);
            for(int j=0;j<6;j++){
                int index=page*6+j;var m=Campaign.Stages[index];
                localArt[j].texture=IconOf(m.Landmark);
                bool unlocked=route[j].interactable;
                if(!unlocked)route[j].image.color=new Color(.047f,.105f,.224f,.94f);
                else route[j].image.color=j==active?yellow:Color.Lerp(Accent(m),Color.white,.52f);
                var label=route[j].GetComponentInChildren<Text>(true);
                label.fontStyle=j==active?FontStyle.Bold:FontStyle.Normal;
                label.lineSpacing=1.08f;
                route[j].GetComponentInChildren<Text>(true).color=unlocked?new Color(.035f,.057f,.15f):new Color(.79f,.88f,1);
                localArt[j].color=unlocked?Color.white:new Color(.54f,.63f,.78f,.66f);
                string note=route[j].interactable?m.Metres+" m  "+(book.stars[index]==0?"+"+m.Bonus*(hard?2:1):""):T("أكمل|Finish|Termine|Bitir|Completa")+" "+index;
                BtnLabel(route[j],m.Id+"  "+m.Name(_lang)+"\n"+note);
                for(int k=0;k<3;k++)medals[j,k].color=(book.stars[index]&(1<<k))!=0?new Color(1,.69f,.04f):unlocked?new Color(.12f,.17f,.31f,.48f):new Color(.59f,.74f,.94f,.32f);
                if(j==active){
                    pawn.texture=IconOf(ActiveHero==Hero.Omar?"fahd":ActiveHero.ToString().ToLowerInvariant());
                    float x=route[j].GetComponent<RectTransform>().anchorMin.x;
                    Box(pawn,x>.119f?Mathf.Max(.002f,x-.123f):Mathf.Min(.878f,x+.764f),.753f-.103f*j,.12f,.078f);
                }
            }
        }
        void UpdateTour(){
            if(!readyHub)return;
            if(club.activeSelf&&!offers.Busy&&Time.unscaledTime>clubCheck)RenderClub();
            if(atlas.activeSelf&&pawn.gameObject.activeSelf)
                pawn.transform.localScale=Vector3.one*(CamRig.ReducedMotion?1:1.02f+.065f*Mathf.Sin(Time.unscaledTime*4));
            if(recover.activeSelf&&!offers.Busy&&!Available(Placement.Revive))Decline();
        }
        IEnumerator Celebrate(int medalCount){
            if(CamRig.ReducedMotion)yield break;
            var p=Hud.ResultPanel.transform;
            var root=new GameObject("Fiesta",typeof(RectTransform));root.transform.SetParent(p,false);Box(root.transform,0,0,1,1);
            var rng=new System.Random(717);int n=QualityTiers.Tier==0?18:42;
            var bits=new RectTransform[n];var origin=new Vector2[n];
            for(int i=0;i<n;i++){
                var bit=Star(root.transform);bit.color=i%3==0?yellow:i%3==1?aqua:new Color(1,.35f,.59f);
                origin[i]=new Vector2((float)rng.NextDouble(),1+(float)rng.NextDouble()*.65f);
                Box(bit,origin[i].x,origin[i].y,.037f,.022f);bits[i]=bit.rectTransform;
            }
            float start=Time.unscaledTime;int shown=0;
            while(Time.unscaledTime-start<2.1f&&Hud.ResultPanel.activeSelf){
                float t=Time.unscaledTime-start;
                for(int i=0;i<n;i++){
                    var r=bits[i];r.anchoredPosition=new Vector2(65*Mathf.Sin(i+t*4),-t*t*root.GetComponent<RectTransform>().rect.height*.4f);
                    r.localRotation=Quaternion.Euler(0,0,160*t+i*17);
                }
                if(shown<medalCount&&t>.2f+shown*.27f){
                    var star=Star(p);star.color=yellow;Box(star,.35f+shown*.105f,.88f,.091f,.055f);
                    shown++;Sfx("pick",.55f);
                }
                yield return null;
            }
            Destroy(root);
        }
    }
}
