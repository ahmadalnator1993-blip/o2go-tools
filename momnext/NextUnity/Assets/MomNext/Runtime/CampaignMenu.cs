using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        const string MapKey="momnext_maps_1";
        static int resumeMap;
        MapSave book=new MapSave();
        MapStage stage;
        GameObject atlas;
        Button[] route=new Button[6];
        Button pageBack,pageNext,mapBack,story,nextLeg;
        Text chapter,starsLine,brief;
        int page;
        string Local(string ar,string en,string fr,string tr,string es)=>new[]{ar,en,fr,tr,es}[(int)_lang];
        string MapTitle()=>Local("خريطة المراحل","Play 30 stages","Jouer · 30 niveaux","30 bölüm oyna","Jugar 30 niveles");
        string DistrictName()=>new[]{
            Local("حارتنا","Our block","Notre quartier","Mahalle","El barrio"),
            Local("السوق","Market","Le marché","Pazar","Mercado"),
            Local("فوق المدينة","Above town","Sur la ville","Şehrin üstü","Sobre la ciudad"),
            Local("ليالي العرس","Wedding nights","Noces","Düğün geceleri","Noches de boda"),
            Local("الهروب الكبير","Final escape","La grande fuite","Son kaçış","Gran fuga")}[page];
        Color Accent(MapStage m){ColorUtility.TryParseHtmlString("#"+m.Accent,out var c);return c;}
        void SetupMap(){
            if(PlayerPrefs.HasKey(MapKey)){
                try{book=JsonUtility.FromJson<MapSave>(PlayerPrefs.GetString(MapKey));}
                catch(System.ArgumentException){book=null;}
                if(book==null||book.stars==null||book.stars.Length!=30)book=new MapSave();
            }
            var holder=Hud.StartPanel.transform.parent;
            atlas=new GameObject("EscapeAtlas",typeof(RectTransform),typeof(Image));atlas.transform.SetParent(holder,false);
            var bg=atlas.GetComponent<Image>();bg.color=new Color(.026f,.05f,.16f,.98f);Box(bg,0,0,1,1);
            var p=atlas.transform;
            var ice=new Color(.89f,.96f,1);
            chapter=NewLabel(p,53,Color.white);Box(chapter,.16f,.903f,.68f,.071f);
            starsLine=NewLabel(p,34,Color.white);Box(starsLine,.04f,.85f,.92f,.05f);
            pageBack=NewKey(p,"Prev",.027f,.909f,.12f,.057f,ice);
            pageNext=NewKey(p,"Next",.852f,.909f,.12f,.057f,ice);
            BtnLabel(pageBack,"<");BtnLabel(pageNext,">");
            pageBack.onClick.AddListener(()=>DrawPage(page-1));
            pageNext.onClick.AddListener(()=>DrawPage(page+1));
            for(int j=0;j<6;j++){
                int slot=j;float x=.119f+.073f*Mathf.Sin(j*1.31f);
                float y=.748f-.103f*j;
                if(j<5){
                    var line=new GameObject("Trail",typeof(RectTransform),typeof(Image));
                    line.transform.SetParent(p,false);var im=line.GetComponent<Image>();im.raycastTarget=false;
                    im.color=new Color(.3f,.68f,.85f);Box(im,.49f,y-.017f,.02f,.017f);
                }
                route[j]=NewKey(p,"Stage"+j,x,y,.762f,.086f,ice);
                route[j].onClick.AddListener(()=>SelectCard(page*6+slot+1));
            }
            brief=NewLabel(p,32,Color.white);Box(brief,.047f,.11f,.906f,.115f);
            mapBack=NewKey(p,"Return",.058f,.028f,.35f,.071f,ice);
            story=NewKey(p,"Story",.439f,.028f,.503f,.071f,new Color(1,.79f,.14f));
            mapBack.onClick.AddListener(HideMap);
            story.onClick.AddListener(()=>{atlas.SetActive(false);Begin(false);});
            nextLeg=NewKey(Hud.ResultPanel.transform,"NextLeg",.15f,.21f,.7f,.07f,new Color(.24f,.96f,.79f));
            nextLeg.gameObject.SetActive(false);
            nextLeg.onClick.AddListener(()=>ReloadStage(stage.Id==30?-1:stage.Id+1));
            atlas.SetActive(false);atlas.AddComponent<MenuArrival>().Owner=this;
            foreach(var b in atlas.GetComponentsInChildren<Button>(true))b.gameObject.AddComponent<MenuPress>().Game=this;
            nextLeg.gameObject.AddComponent<MenuPress>().Game=this;
            BtnLabel(Hud.Start,MapTitle());Hud.Start.onClick.AddListener(OpenMap);
        }
        void OpenMap(){
            Hud.StartPanel.SetActive(false);atlas.SetActive(true);atlas.transform.SetAsLastSibling();DrawPage((book.OpenCount-1)/6);
        }
        void HideMap(){atlas.SetActive(false);Hud.StartPanel.SetActive(true);RefreshHome();}
        void DrawPage(int index){
            page=Mathf.Clamp(index,0,4);
            pageBack.interactable=page>0;pageNext.interactable=page<4;
            chapter.color=Accent(Campaign.Stages[page*6]);
            ArabicLabel.Set(chapter,(page+1)+" / 5   "+DistrictName());
            string chest=Local("صندوق","Chest","Coffre","Sandık","Cofre");
            ArabicLabel.Set(starsLine,book.District(page)+" / 18   "+Local("نجوم","Stars","Étoiles","Yıldız","Estrellas")+"    "+chest+"  "+((book.chests&(1<<page))!=0?"+150":Mathf.Min(12,book.District(page))+" / 12"));
            for(int j=0;j<6;j++){
                int i=6*page+j;var m=Campaign.Stages[i];var b=route[j];
                b.interactable=m.Id<=book.OpenCount;
                var palette=b.colors;palette.disabledColor=Color.white;b.colors=palette;
                b.image.color=book.stars[i]>0?new Color(.3f,.92f,.76f):b.interactable?yellow:new Color(.62f,.72f,.86f,.97f);
                var line= b.interactable?book.Count(i)+" / 3     "+(book.stars[i]==0?"+"+m.Bonus:""):Local("أكمل","Finish","Termine","Bitir","Completa")+" "+i;
                BtnLabel(b,m.Id+"   "+m.Name(_lang)+"    "+m.Metres+" m\n"+line);
            }
            ArabicLabel.Set(brief,Local("الوصول للنهاية يفتح المرحلة التالية\nنجمتان إضافيتان لجمع القطع وإنهاء الركضة بلا ضربة","Reach the finish to advance.\nExtra stars for coins and a clean run.","Termine pour avancer.\nÉtoiles bonus pour les pièces et la course sans choc.","Bitir ve ilerle.\nAltınlar ve hasarsız koşu için ek yıldızlar.","Llega a la meta para avanzar.\nEstrellas extra por monedas y correr sin golpes."));
            StyleAtlas();DrawMini();BtnLabel(mapBack,L("room_back"));BtnLabel(story,Local("طور القصة","Story run","Histoire","Hikâye","Historia"));
        }
        void ReloadStage(int id){resumeHard=hard;resumeMap=id;SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
        void StartMap(int id){
            if(id<1||id>book.OpenCount)return;
            stage=Campaign.Stages[id-1];atlas.SetActive(false);
            _e=EndlessDirector.ForStage(stage,ActiveHero,hard);_e.Girl=Girl;
            _runSeed=stage.Seed;
            if(Weather)Weather.SetTimeOfDay(hard?(stage.Light+2)%4:stage.Light);
            var area=FindFirstObjectByType<Districts>();if(area)area.SetStage(hard?Color.Lerp(Accent(stage),Color.magenta,.4f):Accent(stage));
            StartEndless();
            cityLoop=CityMusic.Compose(stage.Id,hard);_music.clip=cityLoop;_music.loop=true;_music.Play();
            Hud.SetCue(stage.Name(_lang)+"\n"+UiText.Format("coins",_lang,stage.Id+4),2.8f);
            FinishArch();
            Debug.Log("[Maps] Start "+id);
        }
        void FinishArch(){
            var root=new GameObject("Finish").transform;
            root.position=Vector3.forward*(_zBase+stage.Metres);
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            var dark=new Material(shader){color=new Color(.04f,.08f,.17f)};
            var light=new Material(shader){color=Accent(stage)};
            void Block(float x,float y,float w,float h,Material m){
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(obj.GetComponent<Collider>());
                obj.transform.SetParent(root,false);obj.transform.localPosition=new Vector3(x,y,0);
                obj.transform.localScale=new Vector3(w,h,.18f);obj.GetComponent<Renderer>().sharedMaterial=m;
            }
            Block(-3.12f,2,.2f,4,light);Block(3.12f,2,.2f,4,light);
            for(int j=0;j<16;j++)for(int k=0;k<2;k++)Block(-3f+.4f*j,3.8f+.4f*k,.4f,.4f,(j+k)%2==0?dark:light);
            Block(0,.012f,6.2f,.02f,light);
            var walkers=FindFirstObjectByType<WalkVisibility>();
            if(walkers)foreach(var obj in walkers.Items)if(obj&&obj.name=="Walk_"+stage.Landmark){
                var flag=Instantiate(obj,root);flag.transform.localPosition=new Vector3(-4,.17f,-3);
                flag.transform.localRotation=Quaternion.Euler(0,122,0);flag.SetActive(true);break;
            }
        }
        void EndMap(){
            if(_shown)return;
            _shown=true;_running=false;
            bool won=_e.Won;
            int bonus=won?book.Win(stage.Id,_e.Hits,_e.PickedCoins):0;
            int chest=won?book.Chest((stage.Id-1)/6):0;
            if(hard)bonus*=2;
            bool prize=won&&pass.Earn((stage.Id-1)/6,book);
            BankStamps(won);
            _progress.BankedCoins+=stampPrize+_e.Coins+bonus+chest+(prize?TourPass.ZoneCoins((stage.Id-1)/6):0);
            _cast.Record(_e.DistanceMetres);
            TrackRun();
            KidRig.Play(won?"LookBackLaugh":"Stumble");MomRig.Play("Idle");
            Sfx(won?"yay":"lose",.84f);
            Hud.PlayHud(false);Hud.ResultPanel.SetActive(true);Hud.Replay.gameObject.SetActive(false);
            nextLeg.gameObject.SetActive(won);BtnLabel(nextLeg,stage.Id==30?MapTitle():Local("المرحلة التالية","Next stage","Étape suivante","Sonraki bölüm","Siguiente nivel"));
            ArabicLabel.Set(Hud.ResultTitle,won?(stage.Id==30?Local("خلصت المغامرة!","Campaign complete!","Aventure terminée !","Macera bitti!","¡Aventura completa!"):stage.Name(_lang)):L("caught"));
            string score=book.Count(stage.Id-1)+" / 3   "+Local("نجوم","Stars","Étoiles","Yıldız","Estrellas");
            string details=UiText.Format("distance",_lang,_e.DistanceMetres)+" / "+stage.Metres+"\n"+score+"\n"+UiText.Format("coins",_lang,_e.Coins);
            details+="\n"+StyleLine();
            if(_e.TramRuns+_e.DiveLandings>0)details+="\n"+Local("ترام","Tram","Tram","Tramvay","Tranvía")+"  "+_e.TramRuns+"   "+Local("هبوط قوي","Dives","Plongeons","Dalış","Picados")+"  "+_e.DiveLandings;
            if(bonus>0)details+="\n"+Local("أول فوز","First clear","Première victoire","İlk zafer","Primera victoria")+" +"+bonus;
            if(chest>0)details+="\n"+Local("صندوق","Chest","Coffre","Sandık","Cofre")+" +"+chest;
            details+="\n"+UiText.Format("banked",_lang,_progress.BankedCoins);
            if(bonusBank>0)details+="\n★ +"+bonusBank;
            if(prize)details+="\n"+ThemePrize((stage.Id-1)/6);
            if(won&&stage.Id==30&&!hard)details+="\n"+ExpertTitle+"  +";
            ArabicLabel.Set(Hud.ResultBody,details);
            if(won){PulsePhone();StartCoroutine(Celebrate(book.Count(stage.Id-1)));}
            Debug.Log("[Maps] End "+stage.Id+" won="+won);
        }
    }
}
