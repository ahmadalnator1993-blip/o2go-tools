using UnityEngine;
using MomNext.Core;
using System;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        Transform[] parade;
        float nextDusk=55,seasonAt;
        int dateTheme;
        void StreetLife(){
            if(stage==null||stage.Id%6!=0)return;
            var visitors=stage.Id switch{
                6=>new[]{5},12=>new[]{5,1},18=>new[]{3,7},24=>new[]{7,6,9,5},_=>new[]{5,6,9,7,3}};
            parade=new Transform[visitors.Length];
            for(int i=0;i<visitors.Length;i++){
                var actor=Guest(visitors[i],Mom.position);
                if(actor){actor.SetActive(false);parade[i]=actor.transform;}
            }
        }
        void StreetsTick(float dt){
            if(Weather&&stage==null&&_e.Mode==Sprint.Free&&_e.Real>nextDusk){
                nextDusk+=55;Weather.Blend((Weather.TimeOfDay+1)%4);
            }
            if(parade!=null){
                float metres=(float)_e.Distance-stage.Metres*.46f;
                for(int i=0;i<parade.Length;i++){
                    var actor=parade[i];if(!actor)continue;
                    // Each guest waits beside the route, reacts, then falls behind.
                    float spacing=stage.Metres*.41f/Mathf.Max(1,parade.Length);
                    bool wedding=stage.Id==24;
                    float cue=wedding?(i/2)*spacing*2:i*spacing;
                    float passed=metres-cue;
                    float pace=wedding?0:stage.Id==30?.67f-.055f*i:stage.Id==18?.47f:.36f;
                    float z=-passed*(1-pace);
                    bool show=z<46&&z> -12;
                    if(actor.gameObject.activeSelf!=show)actor.gameObject.SetActive(show);
                    if(!show)continue;
                    int sign=i%2==0?-1:1;
                    float near=ChaseBeat.Audience(z);
                    float beat=CamRig.ReducedMotion?0:Mathf.Sin(_e.Real*(wedding?7:9)+i);
                    float bob=(wedding?.14f:.06f)*Mathf.Abs(beat)*near;
                    float x=sign*(3.89f+near*(wedding?.18f*beat:-.28f));
                    actor.position=new Vector3(x,CamRig.BaseY+.17f+bob,Kid.position.z+z);
                    actor.rotation=Quaternion.Euler(0,-sign*(wedding?90:Mathf.Lerp(148,36,Mathf.InverseLerp(12,-3,z))),wedding?beat*9:0);
                }
            }
            if(_e.Real>=seasonAt&&Fx&&!CamRig.ReducedMotion){
                seasonAt=_e.Real+4;
                Fx.Festival(Kid.position+Vector3.forward*9,seasonColors[dateTheme]);
            }
        }
        static readonly Color[] seasonColors={new Color(1,.68f,.1f),new Color(.03f,.92f,.84f),new Color(1,.45f,.22f),
            new Color(.74f,.9f,1),new Color(.96f,.09f,.21f),new Color(1,.79f,.18f),new Color(.36f,1,.38f),new Color(1,.5f,.8f)};
        static readonly string[] eventsList={
            "ليالي رمضان|Ramadan nights|Nuits du Ramadan|Ramazan|Ramadán",
            "فرحة العيد|Eid|Aïd|Bayram|Eid",
            "الصيف|Summer|Été|Yaz|Verano",
            "الشتا|Winter|Hiver|Kış|Invierno",
            "الميلاد|Christmas|Noël|Noel|Navidad",
            "رأس السنة|New Year|Nouvel An|Yeni yıl|Año nuevo",
            "الكأس|Cup|Coupe|Kupa|Copa",
            "موسم العرس|Wedding|Noces|Düğün|Boda"};
        int ThemeFor(DateTime utc){
            int overrideId=PlayerPrefs.GetInt("festival_override",-1);
            if(overrideId>=0&&overrideId<8)return overrideId;
            if(utc.Month==12&&utc.Day>28||utc.Month==1&&utc.Day<6)return 5;
            if(utc.Month==12&&utc.Day>=19)return 4;
            try{
                var lunar=new System.Globalization.HijriCalendar();
                int m=lunar.GetMonth(utc),d=lunar.GetDayOfMonth(utc);
                if(m==9)return 0;
                if(m==10&&d<=3||m==12&&d>=10&&d<=13)return 1;
            }catch(ArgumentException){}
            return utc.Month switch{12 or 1 or 2=>3,6 or 7=>2,5 or 8 or 9=>7,_=>6};
        }
    }
}
