#if MOM_ADMOB && !MOM_REWARD_QA
using System;
using System.Collections.Generic;
using System.Threading;
using GoogleMobileAds.Api;
using MomNext.Core;

namespace MomNext.Ads
{
    // Install on Unity's main thread only after privacy checks and SDK initialization.
    // The application owns this instance across scene changes. Dispose on opt-out.
    public sealed class MomRewardVideo : IRewardVideo, IDisposable
    {
        sealed class Slot
        {
            public string Unit;
            public RewardedAd Loaded;
            public bool Loading;
            public DateTime Expire,Retry;
            public int Failures;
        }
        readonly Dictionary<Placement,Slot> slots=new Dictionary<Placement,Slot>();
        readonly SynchronizationContext unity;
        bool stopped;
        Action cancel;
        public MomRewardVideo(string hero,string shield,string coins,
            string revive=null,string magnet=null,string rideTrial=null,
            string dailyChest=null,string bonusMission=null,string petTrial=null,string outfitTrial=null)
        {
            unity=SynchronizationContext.Current ?? throw new InvalidOperationException("Install from Unity main thread");
            Add(Placement.HeroStep,hero);
            Add(Placement.StartShield,shield);
            Add(Placement.DoubleRunCoins,coins);
            Add(Placement.Revive,revive);
            Add(Placement.Magnet,magnet);
            Add(Placement.RideTrial,rideTrial);
            Add(Placement.DailyChest,dailyChest);
            Add(Placement.BonusMission,bonusMission);
            Add(Placement.PetTrial,petTrial);Add(Placement.OutfitTrial,outfitTrial);
        }
        // Called by the existing game's consent/initialization callback on Unity's main thread.
        static MomRewardVideo installed;
        public static void Connect(string defaultRewardedUnit, IDictionary<Placement,string> overrides=null)
        {
            string Id(Placement p) => overrides!=null && overrides.TryGetValue(p,out var id)
                ? id : defaultRewardedUnit;
            var next=new MomRewardVideo(Id(Placement.HeroStep),Id(Placement.StartShield),
                Id(Placement.DoubleRunCoins),Id(Placement.Revive),Id(Placement.Magnet),
                Id(Placement.RideTrial),Id(Placement.DailyChest),Id(Placement.BonusMission),
                Id(Placement.PetTrial),Id(Placement.OutfitTrial));
            Disconnect();
            installed=next;
            HaraGame.Ads=next;
            next.Ready(Placement.Revive);
        }
        public static void Disconnect()
        {
            var old=installed;
            installed=null;
            if(HaraGame.Ads==old)HaraGame.Ads=null;
            old?.Dispose();
        }
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetProvider()=>Disconnect();

        readonly Dictionary<string,Slot> units=new Dictionary<string,Slot>();
        void Add(Placement key,string id)
        {
            if(string.IsNullOrWhiteSpace(id))return;
            id=id.Trim();
            if(!units.TryGetValue(id,out var slot))units.Add(id,slot=new Slot{Unit=id});
            slots.Add(key,slot);
        }
        static void Delay(Slot s)
        {
            s.Loading=false;
            s.Failures=Math.Min(6,s.Failures+1);
            s.Retry=DateTime.UtcNow.AddSeconds(5*(1<<(s.Failures-1)));
        }
        void Fill(Slot s)
        {
            if(stopped||s.Loading||s.Loaded!=null||DateTime.UtcNow<s.Retry)return;
            s.Loading=true;
            try{
                RewardedAd.Load(s.Unit,new AdRequest(),(ad,error)=>unity.Post(_=>{
                    s.Loading=false;
                    if(stopped||error!=null||ad==null){
                        ad?.Destroy();if(!stopped)Delay(s);return;
                    }
                    s.Failures=0;s.Loaded=ad;s.Expire=DateTime.UtcNow.AddMinutes(50);
                },null));
            }catch(Exception){Delay(s);}
        }
        public bool Ready(Placement key)
        {
            if(stopped||cancel!=null||!slots.TryGetValue(key,out var s))return false;
            if(s.Loaded!=null){
                if(DateTime.UtcNow<s.Expire&&s.Loaded.CanShowAd())return true;
                s.Loaded.Destroy();s.Loaded=null;
            }
            Fill(s);return false;
        }
        public void Show(Placement key,Action earned,Action closed)
        {
            if(!Ready(key)){closed();return;}
            var s=slots[key];var ad=s.Loaded;s.Loaded=null;
            bool done=false,paid=false;
            void Close(){
                if(done)return;
                done=true;cancel=null;
                try{ad.Destroy();}finally{closed();Fill(s);}
            }
            cancel=Close;
            ad.OnAdFullScreenContentClosed+=()=>unity.Post(_=>Close(),null);
            ad.OnAdFullScreenContentFailed+=error=>unity.Post(_=>Close(),null);
            try{
                ad.Show(reward=>unity.Post(_=>{
                    if(stopped||paid||done)return;
                    paid=true;earned();
                },null));
            }catch(Exception){Close();}
        }
        public void Dispose()
        {
            if(stopped)return;
            stopped=true;
            cancel?.Invoke();
            foreach(var s in units.Values){s.Loaded?.Destroy();s.Loaded=null;}
        }
    }
}
#endif
