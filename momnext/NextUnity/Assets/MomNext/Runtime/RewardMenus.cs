using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace MomNext
{
    public sealed partial class HaraGame
    {
        public static IRewardVideo Ads;
        const string ShieldKey="momnext_shield_ready";
        readonly RewardGate offers=new RewardGate();
        Button shieldOffer,doubleOffer,copy;
        Text total,earned;
        MenuPress startPress;
        AudioSource tap;
        AudioClip click;
        bool claimed,usedShield,copied;
        int runCoins,addedCoins,finalDistance;
        float nextCheck;
        int lastVideoState=-1;
        public void PlayTap(){if(tap&&click)tap.PlayOneShot(click,.18f);}
        static void Box(Component element,float x,float y,float w,float h){
            var r=element.GetComponent<RectTransform>();
            r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(x+w,y+h);r.offsetMin=r.offsetMax=Vector2.zero;
        }
        Button NewKey(Transform parent,string id,float x,float y,float w,float height,Color color){
            var node=new GameObject(id,typeof(RectTransform),typeof(Image),typeof(Button));
            node.transform.SetParent(parent,false);
            var b=node.GetComponent<Button>();var bg=node.GetComponent<Image>();
            bg.sprite=Hud.Start.image.sprite;bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=1.5f;
            bg.color=color;b.targetGraphic=bg;Box(b,x,y,w,height);
            var t=NewLabel(node.transform,34,new Color(.045f,.073f,.21f));Box(t,.04f,.04f,.92f,.92f);
            return b;
        }
        static Text NewLabel(Transform parent,int size,Color color){
            var node=new GameObject("Caption",typeof(RectTransform),typeof(Text));node.transform.SetParent(parent,false);
            var t=node.GetComponent<Text>();t.font=ArabicLabel.Font;t.fontStyle=FontStyle.Bold;t.color=color;
            t.raycastTarget=false;t.alignment=TextAnchor.MiddleCenter;t.resizeTextForBestFit=true;
            t.fontSize=size;t.resizeTextMaxSize=size;t.resizeTextMinSize=14;
            return t;
        }
        void SetupMenus(){
#if MOM_REWARD_QA
            Ads=new PreviewVideo(this);
#endif
            var result=Hud.ResultPanel.transform;
            var mint=new Color(.19f,.94f,.84f);
            shieldOffer=NewKey(Hud.StartPanel.transform,"ShieldOffer",.049f,.49f,.39f,.065f,mint);
            doubleOffer=NewKey(result,"DoubleOffer",.105f,.385f,.79f,.058f,new Color(1,.79f,.13f));
            copy=NewKey(result,"CopyChallenge",.105f,.317f,.79f,.058f,mint);
            total=NewLabel(result,55,mint);Box(total,.075f,.608f,.85f,.08f);
            earned=NewLabel(result,39,new Color(1,.85f,.26f));Box(earned,.065f,.55f,.87f,.061f);
            total.gameObject.SetActive(false);earned.gameObject.SetActive(false);
            copy.gameObject.SetActive(false);doubleOffer.gameObject.SetActive(false);
            shieldOffer.onClick.AddListener(()=>RequestVideo(Placement.StartShield,()=>{
                PlayerPrefs.SetInt(ShieldKey,1);PlayerPrefs.Save();
            }));
            doubleOffer.onClick.AddListener(()=>RequestVideo(Placement.DoubleRunCoins,()=>{
                var bonus=RewardGate.Bonus(runCoins,_progress.BankedCoins,claimed);
                if(bonus==0)return;
                claimed=true;addedCoins=bonus;_progress.BankedCoins+=bonus;SaveCast();PaintAward(1);
            }));
            copy.onClick.AddListener(()=>{
                GUIUtility.systemCopyBuffer=ChallengeCode.Encode(_runSeed);
                copied=true;BtnLabel(copy,ResultsDisplay.CopyLabel(_lang,_runSeed,true));
            });
            tap=gameObject.AddComponent<AudioSource>();tap.ignoreListenerPause=true;
            var samples=new float[2205];
            for(int i=0;i<samples.Length;i++){
                float u=(float)i/samples.Length;
                samples[i]=Mathf.Sin(u*6.283185f*(39-14*u))*Mathf.Sin(Mathf.PI*u)*(1-u)*(1-u);
            }
            click=AudioClip.Create("MenuTap",samples.Length,1,44100,false);click.SetData(samples,0);
            foreach(var b in Hud.GetComponentsInChildren<Button>(true)){
                var press=b.gameObject.AddComponent<MenuPress>();press.Game=this;if(b==Hud.Start)startPress=press;
            }
            foreach(var panel in new[]{Welcome,Hud.StartPanel,Picker,Hud.ResultPanel,BreakPanel}){
                var fade=panel.AddComponent<MenuArrival>();fade.Owner=this;
            }
            UpdateOffers();
        }
        bool Available(Placement p)=>Ads!=null&&Ads.Ready(p);
        string OfferText(string value){
#if MOM_REWARD_QA
            return L("demo")+" · "+value;
#else
            return value;
#endif
        }
        void RequestVideo(Placement slot,System.Action credit){
            if(offers.Busy)return;
            offers.Request(Ads,slot,()=>{if(this)credit();},()=>{if(this){UpdateOffers();if(club&&club.activeSelf)RenderClub();if(lobby&&lobby.activeSelf)ShowLeague();}});
            UpdateOffers();
        }
        void UpdateOffers(){
            if(!shieldOffer)return;
            _watching=offers.Busy;
            bool saved=PlayerPrefs.GetInt(ShieldKey,0)==1||pass.shields>0;
            shieldOffer.gameObject.SetActive(saved||Available(Placement.StartShield));
            shieldOffer.interactable=!saved&&!_watching;
            BtnLabel(shieldOffer,saved?L("shield_ready"):OfferText(L("start_shield")));
            if(Picker.activeSelf)RefreshCast();
            if(total.gameObject.activeSelf){
                int bonus=RewardGate.Bonus(runCoins,_progress.BankedCoins,claimed);
                bool show=bonus==runCoins&&bonus>0&&Available(Placement.DoubleRunCoins);
                doubleOffer.gameObject.SetActive(show);doubleOffer.interactable=!_watching;
                BtnLabel(doubleOffer,OfferText(UiText.Format("double_video",_lang,bonus)));
                float bottom=show?.449f:.385f;
                Box(Hud.ResultBody,.078f,bottom,.844f,.55f-bottom);
            }
            if(lobby)lobby.GetComponent<CanvasGroup>().interactable=!_watching;
            if(club)club.GetComponent<CanvasGroup>().interactable=!_watching;
            if(recover)recover.GetComponent<CanvasGroup>().interactable=!_watching;
            foreach(var panel in new[]{Hud.StartPanel,Picker,Hud.ResultPanel}){
                var group=panel.GetComponent<CanvasGroup>();if(group)group.interactable=!_watching;
            }
        }
        void PollOffers(){
            if(offers.Busy||Time.unscaledTime<nextCheck)return;
            nextCheck=Time.unscaledTime+.5f;
            // Keep time-sensitive rewards warm before the runner crashes.
            Available(Placement.Revive);
            if(_running){Available(Placement.DoubleRunCoins);return;}
            int state=(Available(Placement.StartShield)?1:0)+(Available(Placement.DoubleRunCoins)?2:0)+(Available(Placement.HeroStep)?4:0);
            if(lobby&&lobby.activeSelf){
                state|=8;
                if(Available(Placement.PetTrial))state|=16;
                if(Available(Placement.OutfitTrial))state|=32;
            }
            if(lastVideoState!=state){
                lastVideoState=state;UpdateOffers();
                if(lobby&&lobby.activeSelf)ShowLeague();
            }
        }
        void ShowAwards(){
            finalDistance=_e.DistanceMetres;runCoins=_e.Coins;claimed=false;addedCoins=0;
            total.gameObject.SetActive(true);earned.gameObject.SetActive(true);
            copy.gameObject.SetActive(true);BtnLabel(copy,ResultsDisplay.CopyLabel(_lang,_runSeed,copied));
            UpdateOffers();StartCoroutine(CountAward());
        }
        IEnumerator CountAward(){
            float at=Time.unscaledTime;
            while(!CamRig.ReducedMotion&&Time.unscaledTime-at<.72f&&Hud.ResultPanel.activeSelf){
                PaintAward(Time.unscaledTime-at);yield return new WaitForSecondsRealtime(.04f);
            }
            PaintAward(1);
        }
        void PaintAward(float time){
            ArabicLabel.Set(total,UiText.Format("distance",_lang,ResultsDisplay.Reveal(finalDistance,time,CamRig.ReducedMotion)));
            ArabicLabel.Set(earned,UiText.Format("coins",_lang,ResultsDisplay.Reveal(runCoins+addedCoins,time,CamRig.ReducedMotion))+"    "+UiText.Format("banked",_lang,_progress.BankedCoins));
        }
        void ArmShield(EndlessDirector run){
            run.Power=PowerKind.Backpack;run.PowerLeft=Powers.Duration(run.Power);
        }
#if MOM_REWARD_QA
        sealed class PreviewVideo:IRewardVideo{
            readonly HaraGame game;
            public PreviewVideo(HaraGame owner){game=owner;}
            public bool Ready(Placement slot)=>game!=null;
            public void Show(Placement slot,System.Action earned,System.Action closed){
                game.StartCoroutine(game.Preview(slot,earned,closed));
            }
        }
        IEnumerator Preview(Placement slot,System.Action credit,System.Action close){
            var key=slot==Placement.HeroStep?WatchHero:slot==Placement.StartShield&& !club.activeSelf?shieldOffer:slot==Placement.DoubleRunCoins?doubleOffer:currentAd;
            yield return null;
            for(int n=3;n>0;n--){BtnLabel(key,L("test_ad")+" "+n);yield return new WaitForSecondsRealtime(1);}
            credit();close();
        }
#endif
    }
}
