using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
using System;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        const string PassportKey="mom_passport_v1";
        Passport passport=new Passport();
        GameObject lobby;
        Button league,seasonClaim,tryPet,equipPet,trialCape,petLeft,petRight,backLeague;
        readonly Button[] races=new Button[5];
        Text travel,companionInfo,progressNote,heat;
        int selectedPet;
        static Sprint replaySprint;
        readonly string[] modeTitles={
            "حر|Free|Libre|Serbest|Libre",
            "ضد الوقت|Time attack|Contre-la-montre|Zamana karşı|Contrarreloj",
            "حمّى القطع|Coin rush|Ruée vers l’or|Altın avı|Fiebre del oro",
            "وابل الشباشب|Slipper survival|Pluie de claquettes|Terlik yağmuru|Lluvia de chanclas",
            "فوق الأسطح|Rooftop run|Sur les toits|Çatılarda|Azoteas",
            "سباق الأسبوع|Weekly race|Course hebdo|Haftalık yarış|Carrera semanal"};
        readonly string[] buddies={
            "بدون مرافق|Solo|Solo|Tek başına|Solo",
            "لولو · تلتقط قطعة قريبة|Lulu · collects nearby coins|Lulu · ramasse les pièces|Lulu · altın toplar|Lulu · recoge monedas",
            "برق · نقاط الاقتراب|Bolt · near miss points|Bolt · esquives|Bolt · yakın geçiş|Bolt · roce extra",
            "فلفل · حركات إضافية|Pepper · trick points|Pepper · figures|Pepper · hareket puanı|Pepper · acrobacias",
            "ريشة · إنذار مبكر|Sunny · early warning|Sunny · alerte rapide|Sunny · erken uyarı|Sunny · alerta previa",
            "عنتر · نقاط الشقاوة|Rocky · prank points|Rocky · farces|Rocky · şaka puanı|Rocky · travesuras"};
        void Calendar(){
            var now=DateTime.UtcNow;passport.ResetCalendar(now.Year*12+now.Month,TourPass.Today());
        }
        void SetupArcade(){
            dateTheme=ThemeFor(DateTime.UtcNow);passport=Restore<Passport>(PassportKey);passport.Repair();Calendar();
            selectedPet=passport.pet==0?1:passport.pet;
            lobby=Overlay("Arcade");
            league=KeyAt(Hud.StartPanel,"Arcade",.695f,.492f,.27f,.062f,yellow,OpenArcade);
            Stamp(league.transform,5,.04f,.2f,.22f,.6f);
            Box(league.GetComponentInChildren<Text>(),.255f,.06f,.71f,.88f);
            travel=Note(lobby,"",.04f,.901f,.92f,.084f,45,yellow);
            for(int i=0;i<5;i++){
                int id=i+1;
                races[i]=KeyAt(lobby,"Sprint"+id,.062f,.817f-i*.074f,.876f,.062f,i%2==0?aqua:snow,()=>Race((Sprint)id));
            }
            progressNote=Note(lobby,"",.04f,.422f,.92f,.094f,32,snow);
            seasonClaim=KeyAt(lobby,"Claim",.08f,.356f,.84f,.059f,yellow,()=>{
                Calendar();int gain=passport.Claim();if(gain<=0)return;
                _progress.BankedCoins+=gain;Persist();Sfx("yay",.7f);ShowLeague();
            });
            companionInfo=Note(lobby,"",.156f,.234f,.688f,.11f,32,snow);
            petLeft=KeyAt(lobby,"Prev",.034f,.255f,.114f,.065f,yellow,()=>PetStep(5));
            petRight=KeyAt(lobby,"Next",.852f,.255f,.114f,.065f,yellow,()=>PetStep(1));
            BtnLabel(petLeft,"<");BtnLabel(petRight,">");
            equipPet=KeyAt(lobby,"Pet",.06f,.167f,.423f,.06f,aqua,()=>{if(passport.Equip(selectedPet)){Persist();ShowLeague();}});
            tryPet=KeyAt(lobby,"Try",.516f,.167f,.423f,.06f,yellow,()=>TryItem(false));
            trialCape=KeyAt(lobby,"Cape",.12f,.093f,.76f,.054f,snow,()=>TryItem(true));
            backLeague=KeyAt(lobby,"Exit",.27f,.02f,.46f,.055f,snow,CloseLeague);
            heat=Note(Hud.StartPanel.transform.parent.gameObject,"",.093f,.699f,.814f,.059f,42,yellow);
            var edge=heat.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.02f,.04f,.16f);edge.effectDistance=new Vector2(3,-3);heat.gameObject.SetActive(false);
            SetupCards();ArcadeLabels();
        }
        void ArcadeLabels(){if(league)BtnLabel(league,T("تحديات|Arcade|Défis|Oyunlar|Retos"));}
        void TryItem(bool cape){
            if(offers.Busy)return;
            int which=selectedPet;currentAd=cape?trialCape:tryPet;
            RequestVideo(cape?Placement.OutfitTrial:Placement.PetTrial,()=>{
                if(cape)passport.styleTrial=2;else passport.trial=which;
                Persist();ShowLeague();
            });
        }
        void PetStep(int delta){selectedPet=(selectedPet+delta)%6;ShowLeague();}
        void OpenArcade(){
            Debug.Log("[Arcade] Open");
            if(offers.Busy)return;
            Hud.StartPanel.SetActive(false);lobby.SetActive(true);lobby.transform.SetAsLastSibling();ShowLeague();
        }
        void CloseLeague(){
            if(offers.Busy)return;
            lobby.SetActive(false);Hud.StartPanel.SetActive(true);RefreshHome();
        }
        void ShowLeague(){
            Calendar();BtnLabel(cards,T("الألبوم|Album|Album|Albüm|Álbum"));
            int hero=_cast.selected;
            ArabicLabel.Set(travel,Heroes.DisplayName((Hero)hero,Arabic)+"   Lv "+passport.HeroLevel(hero)+" / 10    "+passport.xp[hero]+" XP\n"+T("ألبوم الحارة|Street album|Album|Albüm|Álbum")+"   "+passport.Cards+" / 30");
            string[] goals={"620 m · 54 s","30 ● · 60 s","45 s","450 m","850 m"};
            for(int i=0;i<5;i++){
                int best=i==4?passport.weekBest:passport.records[i+1];
                BtnLabel(races[i],T(modeTitles[i+1])+"     "+goals[i]+(best>0?"    ★ "+best:""));
            }
            var now=DateTime.UtcNow;
            ArabicLabel.Set(progressNote,T(eventsList[dateTheme])+" · "+now.Month+"    "+passport.Tier+" / 30     "+passport.points+" XP\n"+
                T("ينتهي|Ends|Fin|Son|Fin")+" "+new DateTime(now.Year,now.Month,1).AddMonths(1).ToString("yyyy-MM-dd")+" UTC");
            BtnLabel(seasonClaim,T("استلم جوائز الموسم|Claim season rewards|Récompenses|Ödülleri al|Recoger premios")+"   "+passport.paid+"/"+passport.Tier);
            seasonClaim.interactable=passport.paid<passport.Tier;
            string[] unlock={"","2 · "+T("جولات|Runs|Courses|Koşu|Carreras"),"5 · "+T("تفادٍ ممتاز|Perfect|Parfait|Kusursuz|Perfecto"),
                "3 · "+T("بطاقات|Cards|Cartes|Kart|Cartas"),"12 · "+T("قفزات دقيقة|Vaults|Sauts|Atlayış|Saltos"),"1 · "+T("غضب الأم|Rage|Furie|Öfke|Furia")};
            bool has=(passport.owned&(1<<selectedPet))!=0;
            ArabicLabel.Set(companionInfo,T(buddies[selectedPet])+"\n"+(has?L("open"):unlock[selectedPet])+(passport.trial==selectedPet&&selectedPet!=0?"   ×1":""));
            BtnLabel(equipPet,passport.pet==selectedPet?"✓":L("equip"));equipPet.interactable=has&&passport.pet!=selectedPet;
            tryPet.gameObject.SetActive(!has&&passport.trial==0&&Available(Placement.PetTrial));
            BtnLabel(tryPet,OfferText(T("إعلان · جولة|Ad · one run|Pub · essai|Reklam · dene|Anuncio · prueba")));
            trialCape.gameObject.SetActive(passport.styleTrial==0&&Available(Placement.OutfitTrial));
            BtnLabel(trialCape,OfferText(T("إعلان · جرّب رداء العرس|Ad · try wedding cape|Pub · cape de fête|Reklam · pelerin|Anuncio · capa de fiesta")));
            BtnLabel(backLeague,L("room_back"));
        }
        void Race(Sprint mode){
            if(offers.Busy)return;
            lobby.SetActive(false);Hud.StartPanel.SetActive(false);Debug.Log("[Arcade] Start "+mode);
            _runSeed=mode==Sprint.Weekly?(uint)(0x520000+TourPass.Today()/7):Seed+(uint)UnityEngine.Random.Range(0,100000);
            _e=EndlessDirector.Challenge(mode,_runSeed,mode==Sprint.Weekly?Hero.Boy:ActiveHero);
            _e.Girl=Girl;
            if(Weather)Weather.SetTimeOfDay((int)mode%4);
            StartEndless();
            _music.clip=Resources.Load<AudioClip>("Audio/run-music");_music.Play();Hud.SetCue(T(modeTitles[(int)mode]),2);
        }
    }
}
