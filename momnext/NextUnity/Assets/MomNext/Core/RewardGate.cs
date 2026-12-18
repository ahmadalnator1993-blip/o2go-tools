using System;
namespace MomNext.Core
{
    public enum Placement { HeroStep, StartShield, DoubleRunCoins, Revive, Magnet, RideTrial, DailyChest, BonusMission, PetTrial, OutfitTrial }
    // Supply a provider only after SDK initialization and audience/consent checks.
    // All callbacks must run on Unity's main thread.
    public interface IRewardVideo
    {
        bool Ready(Placement slot);
        void Show(Placement slot,Action earned,Action closed);
    }
    public sealed class RewardGate
    {
        public bool Busy {get;private set;}
        int serial;
        public bool Request(IRewardVideo video,Placement slot,Action credit,Action finish)
        {
            if(Busy||video==null||!video.Ready(slot))return false;
            int id=++serial;Busy=true;
            bool issued=false;
            void Earn(){
                if(id!=serial||!Busy||issued)return;
                issued=true;credit();
            }
            void Close(){
                if(id!=serial||!Busy)return;
                Busy=false;finish();
            }
            try{video.Show(slot,Earn,Close);}
            catch{Close();throw;}
            return true;
        }
        public static bool CanUseShield(bool saved,bool daily,bool seeded,bool bot)
            => saved&&!daily&&!seeded&&!bot;
        public static int Bonus(int earned,int bank,bool claimed)
            => claimed||bank<0?0:Math.Min(Math.Max(0,earned),int.MaxValue-bank);
    }
}
