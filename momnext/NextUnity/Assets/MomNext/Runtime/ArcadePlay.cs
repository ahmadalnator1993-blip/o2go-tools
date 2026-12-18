using UnityEngine;
using UnityEngine.UI;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        float focusTime,nextFocus,heatRefresh;
        GameObject follower;
        bool finalPhase;
        int bonusBank;
        AudioSource drumming;
        AudioClip rageBeat;
        readonly string[] streaks={
            "حلو|Good|Bien|Güzel|Bien","رائع|Great|Super|Harika|Genial",
            "مدهش|Amazing|Génial|Müthiş|Increíble","خيالي|Incredible|Incroyable|İnanılmaz|Espectacular",
            "لا يوقف|Unstoppable|Imparable|Durdurulamaz|Imparable","أسطوري|Legendary|Légendaire|Efsane|Legendario"};
        string Fury=>T("غضب الأم|Mom rage|Furie de maman|Anne öfkesi|Furia de mamá");
        string RankText(int combo)=>T(streaks[Mathf.Clamp(combo/5,0,5)]);
        void StartArcadeRun(){
            if(_daily||_seededRun||_chase!=null||Pilot!=null||_e.AfterStory||_e.Mode==Sprint.Weekly)return;
            _e.Level=passport.HeroLevel(_cast.selected);
            _e.Pet=passport.trial!=0?passport.trial:passport.pet;passport.trial=0;
            if(_e.Pet>0){
                follower=PetMaker.Create(_e.Pet,FindFirstObjectByType<WalkVisibility>());
                follower.transform.position=Kid.position;
            }
            if(passport.styleTrial>0){
                int saved=pass.style;pass.style=passport.styleTrial;passport.styleTrial=0;Wear();pass.style=saved;
            }
            StreetLife();if(stage!=null&&stage.Id%6==0)_e.Anger=stage.Id==6?100:55;
        }
        void ArcadeStep(float dt){
            if(_replaying||_chase!=null)return;
            StreetsTick(dt);
            if(follower){
                float wobble=CamRig.ReducedMotion?0:Mathf.Abs(Mathf.Sin(_e.Real*10))*.13f;
                float side=_e.Runner.Lane==2?-1:1;
                var p=Kid.position+Vector3.right*side*.62f-Vector3.forward*.51f+Vector3.up*(wobble+(_e.Pet==4?1.18f:0));
                p.x=Mathf.Lerp(follower.transform.position.x,p.x,dt*10);
                follower.transform.position=p;
                follower.transform.rotation=Quaternion.Euler(0,Mathf.Clamp((Kid.position.x-p.x)*17,-22,22),0);
            }
            if(stage!=null&&!finalPhase&&stage.Id%6==0&&_e.Distance>stage.Metres*.53){
                finalPhase=true;_e.Anger=100;PulsePhone();Sfx("warn",.85f);
                Hud.SetCue(stage.Name(_lang)+"  ★",1.7f);
            }
            if(drumming)drumming.volume=Mathf.MoveTowards(drumming.volume,_e.Furious?.39f:0,dt*2);
            if(Time.unscaledTime<heatRefresh)return;
            heatRefresh=Time.unscaledTime+.11f;
            bool visible=_e.Furious||_e.Mode!=Sprint.Free;
            heat.gameObject.SetActive(visible&&!_e.Finished);
            if(!visible)return;
            string label="";
            if(_e.Furious)label=Fury+" ×5  "+Mathf.CeilToInt(_e.RageTicks/120f)+"s";
            if(_e.Mode!=Sprint.Free){
                int seconds=_e.Mode==Sprint.CoinRush?60:_e.Mode==Sprint.TimeAttack?54:_e.Mode==Sprint.SlipperSurvival?45:90;
                string amount=_e.Mode==Sprint.CoinRush?_e.PickedCoins+"/30":_e.Mode==Sprint.SlipperSurvival?"":_e.DistanceMetres+"/"+(_e.Mode==Sprint.Rooftops?450:_e.Mode==Sprint.Weekly?850:620)+" m";
                label+="   "+amount+"  "+Mathf.Max(0,seconds-_e.Ticks/120)+"s";
            }
            ArabicLabel.Set(heat,label);heat.color=_e.Furious?new Color(1,.42f,.3f):yellow;
        }
        void BeginFury(){
            Debug.Log("[Arcade] Rage");
            if(!drumming){
                drumming=gameObject.AddComponent<AudioSource>();drumming.loop=true;drumming.volume=0;
                rageBeat=CityMusic.Compose(stage?.Id??6,true);drumming.clip=rageBeat;drumming.pitch=1.18f;
            }
            if(!drumming.isPlaying)drumming.Play();
            CallOut(true);Hud.SetCue(Fury+"!",1.5f);PulsePhone();Sfx("warn",.84f);
            if(acting)acting.Alert(-2-_e.Rages);
        }
        void Focus(){
            if(CamRig.ReducedMotion||_daily||_seededRun||_replaying||_chase!=null||Time.unscaledTime<nextFocus)return;
            nextFocus=Time.unscaledTime+3.6f;focusTime=.19f;
        }
        void ReportArcade(){
            if(heat)heat.gameObject.SetActive(false);if(drumming)drumming.Stop();
            if(follower)follower.SetActive(false);
            Calendar();bonusBank=passport.Report(_e,_cast.selected,stage?.Id??0);
            _progress.BankedCoins+=bonusBank;
        }
        void FinishRace(){
            _shown=true;_running=false;Hud.PlayHud(false);
            TrackRun();_cast.Record(_e.DistanceMetres);_progress.BankedCoins+=_e.Coins;Persist();
            bool win=_e.Goal;
            KidRig.Play(win?"LookBackLaugh":"Stumble");MomRig.Play("Idle");Sfx(win?"yay":"lose",.8f);
            Hud.ResultPanel.SetActive(true);Hud.Replay.gameObject.SetActive(false);
            ArabicLabel.Set(Hud.ResultTitle,T(modeTitles[(int)_e.Mode])+(win?"  ★":""));
            ArabicLabel.Set(Hud.ResultBody,(win?T("أتممت التحدي|Complete|Réussi|Tamamlandı|Completado"):_e.Timeout?T("انتهى الوقت|Time up|Temps écoulé|Süre doldu|Tiempo agotado"):L("caught"))+
                "\n"+UiText.Format("distance",_lang,_e.DistanceMetres)+"\n"+UiText.Format("coins",_lang,_e.Coins+bonusBank)+"\n"+UiText.Format("banked",_lang,_progress.BankedCoins));
            if(win)StartCoroutine(Celebrate(3));
        }
    }
}
