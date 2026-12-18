using MomNext.Core;
using UnityEngine;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        int previousStyle,stampPrize;
        string RunKey(int id)=>"momnext_tricks_v1_"+(hard?"h":"n")+id;
        string NextStamp(int mask){
            if((mask&1)==0)return T("اقفز بين الباصين|Jump between buses|Saute entre les bus|Otobüsler arası atla|Salta entre buses");
            if((mask&2)==0)return T("اجمع 12 بطلعة جوية|12 coins in one flight|12 pièces en un vol|Tek uçuşta 12 altın|12 monedas en un vuelo");
            if((mask&4)==0)return T("اربط 3 حركات|Link 3 tricks|Enchaîne 3 figures|3 hareket bağla|Enlaza 3 trucos");
            return T("بطل الحارة|Street ace|As du quartier|Sokak ustası|As del barrio");
        }
        string BadgeLine(int id){
            var key=RunKey(id);int mask=PlayerPrefs.GetInt(key)&7;
            return EndlessDirector.StampCount(mask)+"/3   "+NextStamp(mask)+(mask==7?"":"   +20");
        }
        void BankStamps(bool won){
            string key=RunKey(stage.Id);
            int saved=PlayerPrefs.GetInt(key)&7;
            previousStyle=PlayerPrefs.GetInt(key+"_best");
            stampPrize=0;
            if(Pilot!=null||_replaying)return;
            stampPrize=EndlessDirector.StampPrize(saved,_e.StyleMask,won);
            if(won)PlayerPrefs.SetInt(key,saved|_e.StyleMask);
            if(_e.BestStyle>previousStyle)PlayerPrefs.SetInt(key+"_best",_e.BestStyle);
        }
        string StyleLine(){
            var best=Mathf.Max(previousStyle,_e.BestStyle);
            string prefix=_e.BestStyle>previousStyle?T("رقم جديد|New best|Record|Yeni rekor|Récord"):T("حركات|Tricks|Figures|Hareket|Trucos");
            return prefix+"  "+_e.BestStyle+" / "+best+(stampPrize>0?"   ★ +"+stampPrize:"");
        }
        void ShowCounter(){
            var end=new Vector3(RunRules.LaneX(_e.ReturnLane),0,_zBase+(float)_e.ReturnAt);
            end.y=.91f+_e.FloorAt(_e.ReturnAt,end.x);
            Debug.Log("[Trick] Returned to "+_e.ReturnTarget);
            if(toss&&toss.Ready)toss.Rebound(_e,end);
            if(Fx)Fx.Festival(Kid.position+Vector3.up*.78f,aqua);
            Sfx("pick",.85f);Focus();PulsePhone();
            Hud.SetCue(T("رجعتها!|Sent back!|Renvoyée !|Geri döndü!|¡Devuelta!")+"  +4",.78f);
        }
    }
}
