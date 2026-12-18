using System.Collections;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        const string PassKey="momnext_pass_v1",HardKey="momnext_hard_v1";
        TourPass pass=new TourPass();
        MapSave normal,expert;
        bool hard;
        static bool resumeHard;
        GameObject club,modal,recover;
        Button hub,tabA,tabB,exitClub,mode,gearAction,trialButton,skin,vibrate,collect,skipVideo,watchRevive;
        Button[] tasks=new Button[10];
        Text bank,gearInfo,caption,offerTitle;
        RawImage gearArt;
        int garage=1;
        bool garageTab,confirmGear,readyHub,haptics;
        float clubCheck;
        Button currentAd;
        readonly Color yellow=new Color(1,.8f,.16f),aqua=new Color(.23f,.96f,.81f),snow=new Color(.9f,.95f,1);
        string T(string strings)=>strings.Split('|')[(int)_lang];
        string ClubTitle=>T("المتجر|Shop|Boutique|Mağaza|Tienda");
        string GarageTitle=>T("الكراج|Garage|Garage|Garaj|Garaje");
        string ExpertTitle=>T("صعب|Hard|Difficile|Zor|Difícil");
        string NormalTitle=>T("عادي|Normal|Normal|Normal|Normal");
        string ThemePrize(int zone)=>zone==0?T("زي النجوم|Star outfit|Tenue étoile|Yıldız kıyafeti|Traje estelar"):
            zone==3?T("زي العرس|Wedding outfit|Tenue de fête|Düğün elbisesi|Traje de boda"):"+"+TourPass.ZoneCoins(zone)+" "+T("كوينز|coins|pièces|altın|monedas");
        static readonly string[] rideLabels={
            "بدون مركبة|On foot|À pied|Yaya|A pie",
            "بسكليت|Bike|Vélo|Bisiklet|Bici",
            "سكوتر|Scooter|Trottinette|Skuter|Patinete",
            "سكوتر كهربائي|E-scooter|Trottinette électrique|Elektrikli skuter|Patinete eléctrico",
            "باتيناج|Roller skates|Rollers|Paten|Patines",
            "سكيت|Skateboard|Skate|Kaykay|Monopatín",
            "عربة تسوّق|Shopping cart|Chariot|Market arabası|Carrito",
            "السكوتر الذهبي|Gold scooter|Trottinette dorée|Altın skuter|Patinete dorado"};
        static readonly string[] rideSkills={
            "الجري العادي|Standard run|Course classique|Normal koşu|Carrera normal",
            "يحمي من ضربة|Block one hit|Bloque un choc|Bir darbeyi önle|Bloquea un golpe",
            "يصد رمية|Deflect one throw|Bloque un lancer|Bir atışı engelle|Desvía un tiro",
            "مغناطيس|Coin magnet|Aimant|Mıknatıs|Imán",
            "اقتراب دقيق +75|Near miss +75|Frôlement +75|Kıl payı +75|Roce +75",
            "حركات بهلوانية +30|Tricks +30|Figures +30|Hareket +30|Trucos +30",
            "قطعة إضافية لكل قطعة|Extra coin per pickup|Pièce supplémentaire|Ek altın|Moneda extra",
            "درع ومغناطيس|Shield and magnet|Bouclier et aimant|Kalkan ve mıknatıs|Escudo e imán"};
        string RideName(int i)=>T(rideLabels[i]);
        GameObject Overlay(string label){
            var g=new GameObject(label,typeof(RectTransform),typeof(Image),typeof(CanvasGroup));
            g.transform.SetParent(Hud.StartPanel.transform.parent,false);
            var i=g.GetComponent<Image>();i.color=new Color(.035f,.054f,.15f,.985f);Box(i,0,0,1,1);
            g.SetActive(false);g.AddComponent<MenuArrival>().Owner=this;return g;
        }
        Button KeyAt(GameObject p,string name,float x,float y,float w,float h,Color c,UnityEngine.Events.UnityAction call){
            var b=NewKey(p.transform,name,x,y,w,h,c);b.gameObject.AddComponent<MenuPress>().Game=this;
            b.onClick.AddListener(call);return b;
        }
        Text Note(GameObject p,string val,float x,float y,float w,float h,int size,Color c){
            var t=NewLabel(p.transform,size,c);Box(t,x,y,w,h);ArabicLabel.Set(t,val);return t;
        }
        RawImage ArtAt(GameObject p,float x,float y,float w,float h){
            var raw=new GameObject("Preview",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(p.transform,false);raw.raycastTarget=false;Box(raw,x,y,w,h);
            var fit=raw.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.HeightControlsWidth;fit.aspectRatio=1;
            return raw;
        }
        Texture2D IconOf(string key)=>Resources.Load<Texture2D>("Tour/"+key);
        static V Restore<V>(string key) where V:class,new(){
            if(PlayerPrefs.HasKey(key))try{return JsonUtility.FromJson<V>(PlayerPrefs.GetString(key))??new V();}catch(System.ArgumentException){}
            return new V();
        }
        void Persist(){
            PlayerPrefs.SetString(PassportKey,JsonUtility.ToJson(passport));
            PlayerPrefs.SetString(PassKey,JsonUtility.ToJson(pass));
            PlayerPrefs.SetString(MapKey,JsonUtility.ToJson(normal));PlayerPrefs.SetString(HardKey,JsonUtility.ToJson(expert));
            SaveCast();
        }
        void SetupTour(){
            normal=book;expert=Restore<MapSave>(HardKey);
            if(expert.stars==null||expert.stars.Length!=30)expert=new MapSave();
            pass=Restore<TourPass>(PassKey);if(pass.signIndex<0||pass.signIndex>6)pass.signIndex=0;pass.Refresh(TourPass.Today());
            haptics=PlayerPrefs.GetInt("mom_haptic",0)==1;
            hard=normal.Complete&&resumeHard;resumeHard=false;book=hard?expert:normal;
            club=Overlay("Rewards");modal=Overlay("RouteCard");recover=Overlay("SecondChance");
            hub=KeyAt(Hud.StartPanel,"Club",.62f,.49f,.343f,.064f,yellow,()=>OpenClub(false));
            tabA=KeyAt(club,"Rewards",.05f,.873f,.44f,.064f,yellow,()=>OpenClub(false));
            tabB=KeyAt(club,"Garage",.51f,.873f,.44f,.064f,aqua,()=>OpenClub(true));
            exitClub=KeyAt(club,"Back",.25f,.019f,.5f,.057f,snow,CloseClub);
            bank=Note(club,"",.04f,.943f,.92f,.05f,38,yellow);
            for(int i=0;i<10;i++){int n=i;tasks[i]=KeyAt(club,"Task"+i,.055f,.79f-i*.076f,.89f,.065f,i==0?yellow:i<7?snow:aqua,()=>ClaimTask(n));}
            gearArt=ArtAt(club,.25f,.555f,.5f,.265f);
            gearInfo=Note(club,"",.06f,.397f,.88f,.151f,40,snow);
            gearAction=KeyAt(club,"Equip",.085f,.31f,.83f,.071f,yellow,Equip);
            trialButton=KeyAt(club,"Trial",.085f,.227f,.83f,.063f,aqua,()=>ClaimTask(10));
            skin=KeyAt(club,"Style",.085f,.139f,.83f,.064f,snow,CycleStyle);
            prevGear=KeyAt(club,"Previous",.03f,.645f,.135f,.08f,yellow,()=>ChangeRide(-1));
            nextGear=KeyAt(club,"Next",.835f,.645f,.135f,.08f,yellow,()=>ChangeRide(1));
            BtnLabel(prevGear,"<");BtnLabel(nextGear,">");
            vibrate=KeyAt(Welcome,"Haptic",.033f,.002f,.254f,.044f,snow,()=>{
                haptics=!haptics;PlayerPrefs.SetInt("mom_haptic",haptics?1:0);PlayerPrefs.Save();TourLabels();PulsePhone();
            });
            SetupCard();SetupSecondChance();readyHub=true;TourLabels();
        }
        Button prevGear,nextGear;
        void TourLabels(){
            if(!readyHub)return;
            BtnLabel(hub,ClubTitle);
            BtnLabel(vibrate,T("اهتزاز|Haptic|Vibreur|Titreşim|Vibración")+(haptics?" +":" –"));
        }
        void PulsePhone(){
#if UNITY_ANDROID || UNITY_IOS
            if(haptics)Handheld.Vibrate();
#endif
        }
        void OpenClub(bool gear){
            if(offers.Busy)return;
            Hud.StartPanel.SetActive(false);club.SetActive(true);club.transform.SetAsLastSibling();
            garageTab=gear;confirmTool=-1;confirmGear=false;RenderClub();
        }
        void CloseClub(){
            if(offers.Busy)return;
            club.SetActive(false);Hud.StartPanel.SetActive(true);RefreshHome();Wear();
        }
        void CycleStyle(){
            do{pass.style=(pass.style+1)%3;}while(pass.style==1&&(pass.prizes&1)==0||pass.style==2&&(pass.prizes&8)==0);
            Persist();RenderClub();
        }
        void ChangeRide(int delta){confirmTool=-1;garage=(garage+delta+8)%8;confirmGear=false;RenderClub();}
        void Equip(){
            confirmTool=-1;
            if(!pass.Has(garage)&&!confirmGear){confirmGear=true;RenderClub();return;}
            if(pass.Equip(garage,ref _progress.BankedCoins)){Persist();Sfx("yay",.55f);}
            confirmGear=false;RenderClub();
        }
        void RenderClub(){
            pass.Refresh(TourPass.Today());clubCheck=Time.unscaledTime+1;
            BtnLabel(tabA,ClubTitle);BtnLabel(tabB,GarageTitle);BtnLabel(exitClub,L("room_back"));
            tabA.image.color=garageTab?snow:yellow;tabB.image.color=garageTab?yellow:snow;
            ArabicLabel.Set(bank,UiText.Format("room_coins",_lang,_progress.BankedCoins)+"   "+RideName(pass.equipped));
            foreach(var b in new Component[]{gearArt,gearInfo,gearAction,trialButton,skin,prevGear,nextGear})b.gameObject.SetActive(garageTab);
            foreach(var b in tasks)b.gameObject.SetActive(!garageTab);
            ShopTools();
            if(garageTab){
                gearArt.texture=IconOf(garage==0?"boy":Balance.Models[garage]);
                gearArt.color=Color.white;if(tabletop)tabletop.Ride(garage,gearArt,CamRig.ReducedMotion);
                bool has=pass.Has(garage);int cost=Balance.Cost[garage];
                ArabicLabel.Set(gearInfo,RideName(garage)+"   "+Balance.Duration[garage]+"s\n"+T(rideSkills[garage])+"\n"+(pass.trial>0?T("تجربة قادمة|Next trial|Essai|Deneme|Prueba")+"  "+RideName(pass.trial)+(pass.queuedGifts>0?"  +"+pass.queuedGifts:""):T("المراحل والجري الحر|Maps and free runs|Cartes et course libre|Harita ve serbest|Mapas y libre")));
                BtnLabel(gearAction,has?(garage==pass.equipped?L("open")+"  +":L("equip")):cost>0?UiText.Format(confirmGear?"confirm":"outfit_buy",_lang,cost):"18 / 18   "+T("منطقة|Area|Zone|Bölge|Zona")+" "+(garage==1?2:garage==5?3:5));
                gearAction.interactable=has?garage!=pass.equipped:cost>0&&_progress.BankedCoins>=cost;
                trialButton.gameObject.SetActive(!has&&pass.trial==0&&Available(Placement.RideTrial));
                BtnLabel(trialButton,OfferText(T("إعلان لتجربة جولة|Ad · Try one run|Pub · Un essai|Reklam · Dene|Anuncio · Probar")));
                BtnLabel(skin,pass.prizes%2==0&&(pass.prizes&8)==0?T("الأزياء عند 18 نجمة|Outfits at 18 stars|Tenues à 18 étoiles|18 yıldızda kostüm|Trajes con 18 estrellas"):pass.style==0?T("الزي الأصلي|Classic outfit|Tenue classique|Klasik|Clásico"):ThemePrize(pass.style==1?0:3));return;
            }
            bool claimed=pass.day==pass.signDay;
            int d=claimed?(pass.signIndex+6)%7:pass.signIndex;
            string reward=d==1?T("مغناطيس|Magnet|Aimant|Mıknatıs|Imán"):d==3?T("درع|Shield|Bouclier|Kalkan|Escudo"):d==5?RideName(3):"+"+Balance.SignIn[d];
            BtnLabel(tasks[0],(claimed?T("استلمتها|Claimed|Reçu|Alındı|Recibido"):T("هدية اليوم|Daily gift|Cadeau du jour|Günlük hediye|Regalo diario"))+"  "+(d+1)+" / 7   "+reward);
            tasks[0].interactable=pass.day>pass.signDay;
            string[] goal={"اليوم · جولات|Daily · Runs|Jour · Courses|Gün · Koşu|Día · Carreras","اليوم · قطع|Daily · Coins|Jour · Pièces|Gün · Altın|Día · Monedas","اليوم · أمتار|Daily · Metres|Jour · Mètres|Gün · Metre|Día · Metros","الأسبوع · أمتار|Week · Metres|Semaine · Mètres|Hafta · Metre|Semana · Metros","إضافية · قطع|Bonus · Coins|Bonus · Pièces|Ek · Altın|Extra · Monedas","إنجاز · أمتار|Career · Metres|Total · Mètres|Toplam · Metre|Total · Metros"};
            for(int i=0;i<6;i++){
                var b=tasks[i+1];int target=Balance.Targets[i];bool ad=i==4&&!pass.extra;
                BtnLabel(b,ad?OfferText(T("إعلان لمهمة إضافية|Ad · Bonus mission|Pub · Mission bonus|Reklam · Ek görev|Anuncio · Misión extra")):
                    T(goal[i])+"  "+Mathf.Min(pass.Progress(i),target)+"/"+target+"   "+(pass.Taken(i)?T("تم|Done|Fait|Bitti|Listo"):"+"+Balance.Payouts[i]));
                b.interactable=ad?Available(Placement.BonusMission):!pass.Taken(i)&&pass.Progress(i)>=target;
                if(ad)b.gameObject.SetActive(b.interactable);
            }
            string[] gifts={"إعلان لمغناطيس 15 ثانية|Ad · Magnet 15s|Pub · Aimant 15s|Reklam · Mıknatıs 15s|Anuncio · Imán 15s","إعلان لصندوق +75|Ad · Chest +75|Pub · Coffre +75|Reklam · Sandık +75|Anuncio · Cofre +75","إعلان لدرع|Ad · Shield|Pub · Bouclier|Reklam · Kalkan|Anuncio · Escudo"};
            for(int i=0;i<3;i++){
                var b=tasks[i+7];int count=i==0?pass.magnets:i==1?(pass.chest?1:0):pass.shields+PlayerPrefs.GetInt(ShieldKey,0);
                bool ready=Available(i==0?Placement.Magnet:i==1?Placement.DailyChest:Placement.StartShield);
                b.gameObject.SetActive(count>0||ready);b.interactable=count==0&&ready;
                BtnLabel(b,count>0?(i==0?T("مغناطيس|Magnet|Aimant|Mıknatıs|Imán"):i==1?T("تم فتح الصندوق|Chest opened|Coffre ouvert|Sandık açıldı|Cofre abierto"):L("shield_ready"))+"  ×"+count:OfferText(T(gifts[i])));
            }
        }
        void ClaimTask(int n){
            if(offers.Busy)return;
            pass.Refresh(TourPass.Today());
            if(n==0||n<=6&&(n!=5||pass.extra)){
                int coins=n==0?pass.Sign():pass.Claim(n-1);if(coins<0)return;
                _progress.BankedCoins+=coins;Persist();Sfx("yay",.7f);RenderClub();UpdateOffers();return;
            }
            int selected=garage;
            currentAd=n==10?trialButton:tasks[n];
            RequestVideo(n==5?Placement.BonusMission:n==7?Placement.Magnet:n==8?Placement.DailyChest:n==9?Placement.StartShield:Placement.RideTrial,()=>{
                if(n==5)pass.extra=true;
                if(n==7&&pass.magnets==0)pass.magnets++;
                if(n==8&&!pass.chest){pass.chest=true;_progress.BankedCoins+=Balance.DailyAd;}
                if(n==9)PlayerPrefs.SetInt(ShieldKey,1);
                if(n==10&&pass.trial==0)pass.trial=selected;
                Persist();
            });
        }
    }
}
