using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        GameObject mount;
        Text gearTimer;
        bool reviveAsked;
        int mounted;
        float magnetic,rideBank;
        void SetupSecondChance(){
            SetupTools();
            gearTimer=Note(Hud.StartPanel.transform.parent.gameObject,"",.06f,.762f,.88f,.049f,33,yellow);
            gearTimer.enabled=false;
            offerTitle=Note(recover,"",.055f,.58f,.89f,.18f,54,yellow);
            watchRevive=KeyAt(recover,"Revive",.09f,.433f,.82f,.091f,aqua,()=>{
                currentAd=watchRevive;
                RequestVideo(Placement.Revive,()=>{
                    if(!_e.Revive())return;
                    recover.SetActive(false);_input.Reset();_running=true;_shown=false;
                    KidRig.Play("Run");MomRig.Play("Run");Hud.PlayHud(true);
                    Hud.SetCue(T("حماية 3 ثواني|Safe for 3s|Protection 3 s|3 sn koruma|Protección 3 s"),2);
                });
            });
            skipVideo=KeyAt(recover,"Settle",.17f,.32f,.66f,.074f,snow,Decline);
        }
        void Decline(){
            if(!recover.activeSelf||offers.Busy)return;
            recover.SetActive(false);
            if(stage!=null)EndMap();else{_shown=true;StartCoroutine(CaughtScene(FinishEndless));}
        }
        bool OfferRevive(){
            if(reviveAsked||Pilot!=null||_replaying||_chase!=null||_seededRun||_e.AfterStory||!_e.CanRevive||!Available(Placement.Revive))return false;
            reviveAsked=true;Debug.Log("[Tour] Revive offered");
            recover.SetActive(true);recover.transform.SetAsLastSibling();
            ArabicLabel.Set(offerTitle,UiText.Format("distance",_lang,_e.DistanceMetres)+"\n"+T("فرصة أخيرة؟|One last chance?|Dernière chance ?|Son şans?|¿Última oportunidad?"));
            BtnLabel(watchRevive,OfferText(T("إعلان للمتابعة مع حماية 3 ثواني|Ad · Continue with 3s protection|Pub · Reprendre avec 3 s de protection|Reklam · 3 sn korumayla devam|Anuncio · Continuar con protección 3 s")));
            BtnLabel(skipVideo,L("leave_run"));
            return true;
        }
        void EquipRun(){
            if(_e.Mode==Sprint.Weekly||Pilot!=null||_daily||_seededRun||_chase!=null||_e.AfterStory)return;
            mounted=pass.trial>0?pass.trial:pass.Has(pass.equipped)?pass.equipped:0;
            if(pass.magnets>0){magnetic=15;_e.MagnetLeft=magnetic;pass.magnets--;}
            if(stage==null&&!usedShield&&pass.shields>0){usedShield=true;pass.shields--;ArmShield(_e);}
            Persist();
        }
        void DeployRide(){
            if(mounted==0||_e.Ride!=0||_e.DadLeft>0)return;
            if(pass.TakeRide()!=mounted)return;
            _e.Mount(mounted);Persist();
            var street=FindFirstObjectByType<WalkVisibility>();
            if(!street)return;
            foreach(var item in street.Items){
                if(!item||item.name!="Walk_"+Balance.Models[mounted])continue;
                mount=Instantiate(item);mount.name="Vehicle";mount.SetActive(true);
                var anim=mount.GetComponentInChildren<Animator>();
                if(anim&&anim.runtimeAnimatorController&&anim.HasState(0,Animator.StringToHash("Roll")))anim.Play("Roll");
                if(mounted==7)foreach(var r in mount.GetComponentsInChildren<Renderer>()){
                    var props=new MaterialPropertyBlock();props.SetColor("_BaseColor",new Color(1.65f,1.07f,.16f));r.SetPropertyBlock(props);
                }
                if(mounted==4){
                    var other=Instantiate(mount,mount.transform);other.transform.localPosition=new Vector3(.26f,0,0);other.transform.localRotation=Quaternion.identity;
                }
                Sfx("ride",.6f);break;
            }
        }
        void DrawRide(){
            bool active=_running&&_e!=null&&!_paused&&!_cine&&!recover.activeSelf;
            if(mount){
                bool visible=active&&_e.ActiveRide!=0&&!_e.Runner.Sliding&&_carpetLift<.1f;
                if(mount.activeSelf!=visible)mount.SetActive(visible);
                if(visible){
                    var runner=_e.Runner;
                    float turn=Mathf.Clamp(RunRules.LaneX(runner.Lane)-runner.X,-1f,1f);
                    rideBank=CamRig.ReducedMotion?0:Mathf.MoveTowards(rideBank,turn,Time.deltaTime*8);
                    float tilt=runner.Airborne&&!CamRig.ReducedMotion?
                        -9*Mathf.Sin(2*Mathf.PI*ChaseBeat.JumpPhase(runner)):0;
                    mount.transform.position=Kid.position+Vector3.forward*(mounted==6?.64f:.015f)+Vector3.right*(mounted==4?-.13f:0);
                    float spin=mounted==5&&runner.Airborne&&!CamRig.ReducedMotion?360*Mathf.SmoothStep(0,1,ChaseBeat.JumpPhase(runner)):0;
                    float flip=mounted==5&&runner.Airborne&&!CamRig.ReducedMotion&&runner.Jumps%2==0?spin:0;
                    mount.transform.rotation=Quaternion.Euler(tilt,rideBank*11+spin-flip,(mounted==6?0:-rideBank*7)+flip);
                    float elevation=mounted==4?.16f:mounted==1?.28f:mounted==6?0:.115f;
                    Kid.position+=Vector3.up*elevation;
                    if(mounted==7&&!CamRig.ReducedMotion&&Time.frameCount%10==0&&Fx)Fx.Coin(mount.transform.position-Vector3.up);
                }
            }
            gearTimer.enabled=active&&(_e.ActiveRide!=0||_e.MagnetLeft>0||_e.Safety>0);
            if(gearTimer.enabled){
                var line=_e.ActiveRide!=0?RideName(_e.ActiveRide)+" "+Mathf.CeilToInt(_e.RideLeft)+"s":"";
                if(_e.MagnetLeft>0)line+="  "+T(rideSkills[3])+" "+Mathf.CeilToInt(_e.MagnetLeft)+"s";
                if(_e.Safety>0)line+="  +"+Mathf.CeilToInt(_e.Safety)+"s";
                ArabicLabel.Set(gearTimer,line);
            }
        }
        void Wear(){
            if(!readyHub||!KidRig.Anim)return;
            var head=KidRig.Anim.transform;
            var accessory=head.Find("VictoryCape");
            if(accessory)Destroy(accessory.gameObject);
            if(pass.style==0)return;
            Transform bone=null;
            foreach(var t in head.GetComponentsInChildren<Transform>(true))if(t.name.EndsWith("Spine2")){bone=t;break;}
            if(!bone)return;
            var piece=new GameObject("VictoryCape");piece.transform.SetParent(head,false);
            var follow=piece.AddComponent<CapeFollow>();follow.Spine=bone;follow.Runner=Kid;
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            follow.Fabric=new Material(shader){color=pass.style==1?new Color(.12f,.21f,.8f):new Color(.74f,.05f,.26f)};
            follow.Trim=new Material(shader){color=yellow};
            for(int i=0;i<3;i++){
                var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(strip.GetComponent<Collider>());
                strip.transform.SetParent(piece.transform,false);
                strip.transform.localScale=new Vector3(i==0?.41f:.026f,.4f,.028f);
                strip.transform.localPosition=new Vector3(i==0?0:i==1?-.169f:.169f,-.19f,i==0?0:-.014f);
                strip.GetComponent<Renderer>().sharedMaterial=i==0?follow.Fabric:follow.Trim;
            }
        }
        void TrackRun(){
            if(Pilot!=null||_replaying)return;gearTimer.enabled=false;if(mount)mount.SetActive(false);
            ReportArcade();pass.Refresh(TourPass.Today());pass.Record(_e.DistanceMetres,_e.PickedCoins);Persist();
        }
    }
    public sealed class CapeFollow:MonoBehaviour
    {
        public Transform Spine,Runner;
        public Material Fabric,Trim;
        void OnDestroy(){if(Fabric)Destroy(Fabric);if(Trim)Destroy(Trim);}
        void LateUpdate(){
            if(!Spine||!Runner)return;
            transform.position=Spine.position-Runner.forward*.15f;
            transform.rotation=Runner.rotation*Quaternion.Euler(16+6*Mathf.Sin(Time.time*7),0,0);
            var s=transform.parent.lossyScale;transform.localScale=new Vector3(1/Mathf.Max(.0001f,Mathf.Abs(s.x)),1/Mathf.Max(.0001f,Mathf.Abs(s.y)),1/Mathf.Max(.0001f,Mathf.Abs(s.z)));
        }
    }
}
