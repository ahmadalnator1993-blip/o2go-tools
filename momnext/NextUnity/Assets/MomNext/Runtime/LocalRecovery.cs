using System;
using UnityEngine;
using MomNext.Core;
namespace MomNext
{
    public sealed partial class HaraGame
    {
        // Local corruption recovery only. No trusted payment data or online identity is inferred.
        static readonly string[] saveKeys={EndlessKey,HeroKey,PassKey,PassportKey,MapKey,HardKey,
            BedroomView.Key,BedroomView.WardrobeKey,BedroomView.MissionKey};
        const string backupKey="mom_snapshot_1";
        [Serializable] sealed class Snapshot{public int version;public string[] entries;}
        static bool Intact(int i,string data){
            if(string.IsNullOrEmpty(data))return false;
            try{
                switch(i){
                    case 0:return data.StartsWith("v")&&data.Contains(";coins=")&&data.Contains(";best=");
                    case 1:var h=JsonUtility.FromJson<HeroSave>(data);return h!=null&&h.Has(h.selected)&&h.views?.Length==16;
                    case 2:var passData=JsonUtility.FromJson<TourPass>(data);return passData!=null&&passData.signIndex>=0&&passData.signIndex<7;
                    case 3:var p=JsonUtility.FromJson<Passport>(data);return p!=null&&p.xp?.Length==16&&p.records?.Length==6;
                    case 4:case 5:return JsonUtility.FromJson<MapSave>(data)?.stars?.Length==30;
                    default:return data.Length>1;
                }
            }catch(ArgumentException){return false;}
        }
        static void RecoverData(){
            if(!PlayerPrefs.HasKey(backupKey))return;
            try{
                string value=PlayerPrefs.GetString(backupKey);
                if(value.Length<34||Hash128.Compute(value.Substring(32)).ToString()!=value.Substring(0,32))return;
                var s=JsonUtility.FromJson<Snapshot>(value.Substring(32));
                if(s==null||s.version!=1||s.entries?.Length!=saveKeys.Length)return;
                bool changed=false;
                for(int i=0;i<saveKeys.Length;i++){
                    var key=saveKeys[i];
                    if(!Intact(i,PlayerPrefs.GetString(key,""))&&Intact(i,s.entries[i])){
                        PlayerPrefs.SetString(key,s.entries[i]);changed=true;
                    }
                }
                if(changed)PlayerPrefs.Save();
            }catch(ArgumentException){Debug.LogWarning("[Save] Skipping invalid backup");}
        }
        static void SaveSnapshot(){
            var s=new Snapshot{version=1,entries=new string[saveKeys.Length]};
            for(int i=0;i<saveKeys.Length;i++)s.entries[i]=PlayerPrefs.GetString(saveKeys[i],"");
            var body=JsonUtility.ToJson(s);
            PlayerPrefs.SetString(backupKey,Hash128.Compute(body).ToString()+body);PlayerPrefs.Save();
        }
    }
}
