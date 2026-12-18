using MomNext.Core;
using NUnit.Framework;
using System;
public class RewardGateTests {
    sealed class Video:IRewardVideo{
        public bool available=true;
        public Action give,close;
        public bool Ready(Placement p)=>available;
        public void Show(Placement p,Action earned,Action closed){give=earned;close=closed;}
    }
    [TestCase(Placement.StartShield)] [TestCase(Placement.DoubleRunCoins)] [TestCase(Placement.HeroStep)]
    [TestCase(Placement.Revive)] [TestCase(Placement.Magnet)] [TestCase(Placement.RideTrial)]
    [TestCase(Placement.DailyChest)] [TestCase(Placement.BonusMission)] [TestCase(Placement.PetTrial)]
    [TestCase(Placement.OutfitTrial)]
    public void OnlyOneCredit(Placement slot){
        var gate=new RewardGate();var v=new Video();int count=0,done=0;
        Assert.IsTrue(gate.Request(v,slot,()=>count++,()=>done++));
        Assert.IsFalse(gate.Request(v,slot,()=>count++,()=>done++));
        v.give();v.give();v.close();v.close();v.give();
        Assert.AreEqual(1,count);Assert.AreEqual(1,done);Assert.IsFalse(gate.Busy);
    }
    [Test] public void AbortAndLateCallback(){
        var g=new RewardGate();var v=new Video();int n=0;
        v.available=false;Assert.IsFalse(g.Request(v,Placement.HeroStep,()=>n++,()=>{}));
        v.available=true;g.Request(v,Placement.HeroStep,()=>n++,()=>{});
        var old=v.give;v.close();
        g.Request(v,Placement.StartShield,()=>n++,()=>{});old();v.close();
        Assert.AreEqual(0,n);
    }
    [Test] public void BonusOnlyMatchesCollectedCoins(){
        Assert.AreEqual(13,RewardGate.Bonus(13,200,false));
        Assert.AreEqual(0,RewardGate.Bonus(13,200,true));
        Assert.AreEqual(1,RewardGate.Bonus(13,int.MaxValue-1,false));
        Assert.AreEqual(0,RewardGate.Bonus(-1,0,false));
    }
    [Test] public void NeverSpendInChallengeOrBot(){
        Assert.IsTrue(RewardGate.CanUseShield(true,false,false,false));
        for(int i=1;i<8;i++)Assert.IsFalse(RewardGate.CanUseShield(true,(i&1)!=0,(i&2)!=0,(i&4)!=0));
    }
}
