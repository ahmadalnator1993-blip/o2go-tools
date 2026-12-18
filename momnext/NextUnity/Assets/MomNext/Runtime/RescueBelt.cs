using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        Button[] belt=new Button[4],shopTools=new Button[3];
        Text[] toolLabels=new Text[4];
        GameObject beltRoot;
        float nextBelt;
        int confirmTool=-1;
        GameObject helper;
        string ToolName(int i)=>i==0?T("عذر|Excuse|Excuse|Bahane|Excusa"):
            i==1?T("صدّة|Block|Parade|Kalkan|Bloqueo"):
            i==2?T("نادي بابا|Call Dad|Papa !|Baba!|¡Papá!"):RideName(mounted>0?mounted:5);
        void SetupTools(){
            var parent=Hud.StartPanel.transform.parent;
            beltRoot=new GameObject("RescueBelt",typeof(RectTransform));beltRoot.transform.SetParent(parent,false);
            Box(beltRoot.transform,0,0,1,1);beltRoot.SetActive(false);
            Box(skin,.085f,.092f,.83f,.048f);
            Box(trialButton,.085f,.235f,.83f,.06f);
            for(int i=0;i<4;i++){
                int id=i;
                if(i<3){
                    shopTools[i]=KeyAt(club,"Tool"+i,.035f+.314f*i,.15f,.299f,.073f,aqua,()=>BuyHelp(id));
                    Stamp(shopTools[i].transform,12+i,.016f,.25f,.237f,.5f);
                    Box(shopTools[i].GetComponentInChildren<Text>(true),.26f,.07f,.72f,.86f);
                }
                float x=.027f+i*.239f;
                var b=belt[i]=KeyAt(beltRoot,"Aid"+i,x,.043f,.227f,.108f,snow,()=>UseHelp(id));
                // Transparent button keeps the original thumb target around the smaller icon.
                b.image.color=Color.clear;b.image.raycastTarget=true;
                var disc=Stamp(b.transform,12+i,.098f,.02f,.804f,.78f);
                disc.raycastTarget=true;b.targetGraphic=disc;
                var tag=new GameObject("AidTag"+i,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                tag.transform.SetParent(beltRoot.transform,false);
                tag.sprite=Hud.Start.image.sprite;tag.type=Image.Type.Sliced;
                tag.color=new Color(.04f,.06f,.16f,.92f);tag.raycastTarget=false;
                Box(tag,x,.009f,.227f,.036f);
                var label=toolLabels[i]=Note(tag.gameObject,"",.035f,.05f,.93f,.9f,31,snow);
                label.raycastTarget=false;
                var edge=label.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.04f,.05f,.17f,1);edge.effectDistance=new Vector2(2,-2);
                b.gameObject.AddComponent<CanvasGroup>();
            }
            SetupWords();
        }
        void ShopTools(){
            for(int i=0;i<3;i++){
                var b=shopTools[i];b.gameObject.SetActive(garageTab);if(!garageTab)continue;
                bool owned=pass.HasTool(i);int price=TourPass.ToolPrice(i);
                b.interactable=!owned&&_progress.BankedCoins>=price;
                var colors=b.colors;colors.disabledColor=new Color(.75f,.82f,.95f,1);b.colors=colors;
                BtnLabel(b,(confirmTool==i?T("تأكيد|Confirm|Valider|Onayla|Confirmar"):ToolName(i))+"\n"+(owned?"✓":price.ToString()));
            }
        }
        void BuyHelp(int i){
            if(offers.Busy)return;
            if(confirmTool!=i){confirmTool=i;confirmGear=false;ShopTools();return;}
            if(pass.BuyTool(i,ref _progress.BankedCoins)){Persist();Sfx("yay",.7f);}
            confirmTool=-1;RenderClub();
        }
        bool BeltAllowed()=>_running&&_e!=null&&_chase==null&&!_daily&&!_seededRun&&Pilot==null&&!_replaying&&!_e.AfterStory&&_e.Mode==Sprint.Free&&!_e.Finished;
        void UseHelp(int i){
            if(!BeltAllowed()||_paused||_cine||recover.activeSelf)return;
            _input.Reset();
            if(i==3?mounted==0:!pass.HasTool(i)){
                Hud.SetCue(T("من المتجر ← الكراج|Shop · Garage|Boutique · Garage|Mağaza · Garaj|Tienda · Garaje")+"   "+ToolName(i)+"  "+(i==3?Balance.Cost[5]:TourPass.ToolPrice(i)),1.5f);
                return;
            }
            if(i==3){if(_e.Ride!=0||_e.DadLeft>0)return;DeployRide();}
            else{
                if(!_e.UseTool(i))return;
                if(i==2){
                    helper=Guest(6,Kid.position+Vector3.back*2);
                    if(helper)helper.AddComponent<DadAssist>().Begin(Kid,KidRig.Anim,_e);
                }
                Hud.SetCue(i==0?T("كنت بدرس والله!|I was studying!|Je révisais !|Ders çalışıyordum!|¡Estaba estudiando!"):
                    i==1?T("الصدّة جاهزة|Block ready|Parade prête|Kalkan hazır|Bloqueo listo"):
                    T("بابا معنا!|Dad’s here!|Papa est là !|Babam geldi!|¡Llegó papá!"),1.24f);
                Sfx("yay",.63f);
            }
            Debug.Log("[Aid] Used "+i);nextBelt=0;
        }
        void DrawTools(bool show){
            if(!beltRoot)return;
            bool active=show&&BeltAllowed();
            if(active!=beltRoot.activeSelf){beltRoot.SetActive(active);nextBelt=0;}
            if(helper&&(!_running||_e==null||_e.DadLeft<=0||_replaying))Destroy(helper);
            UpdateWords(show);
            if(!active||Time.unscaledTime<nextBelt)return;
            nextBelt=Time.unscaledTime+.12f;
            for(int i=0;i<4;i++){
                bool owned=i==3?mounted>0:pass.HasTool(i);
                bool used=i==0?_e.AlibiUsed:i==1?_e.ParryUsed:i==2?_e.DadUsed:_e.Ride>0;
                float left=i==0?_e.AlibiLeft:i==2?_e.DadLeft/_e.Pace:i==3?_e.RideLeft:0;
                bool ready=!used&&!(i==2&&_e.ActiveRide!=0||i==3&&_e.DadLeft>0);
                belt[i].interactable=ready;
                belt[i].GetComponent<CanvasGroup>().alpha=ready&&owned||left>0||i==1&&_e.ParryReady?1:.53f;
                string status=!owned?"  "+(i==3?Balance.Cost[5]:TourPass.ToolPrice(i)):left>0?" "+Mathf.CeilToInt(left)+"s":used?" ✓":" ×1";
                toolLabels[i].color=!owned?yellow:left>0||i==1&&_e.ParryReady?aqua:ready?snow:new Color(.7f,.73f,.8f);
                ArabicLabel.Set(toolLabels[i],ToolName(i)+status);
            }
        }
    }
}
