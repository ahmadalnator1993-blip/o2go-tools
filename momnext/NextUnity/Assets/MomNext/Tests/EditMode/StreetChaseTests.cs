using NUnit.Framework;
using MomNext.Core;
public class StreetChaseTests
{
    [Test]public void FirstMapIntroducesCoinsSlippersAndParkour(){
        var e=EndlessDirector.ForStage(Campaign.Stages[0],Hero.Boy);e.Invulnerable=true;e.PowersOn=false;
        int calls=0;bool jump=false;
        while(!e.Finished){
            e.Step();
            foreach(var s in e.Events)if(s.StartsWith("throw_warning"))calls++;
            e.Events.Clear();
            if(e.Ticks==240)Assert.GreaterOrEqual(e.PickedCoins,4);
            foreach(var h in e.Hazards)if(h.Tag=="vault")jump=true;
        }
        Assert.IsTrue(jump);Assert.GreaterOrEqual(calls,2);
    }
    [Test]public void FreeRunThrowsOutsideRage(){
        int early=0;
        for(uint seed=1;seed<=60;seed++){
            var e=new EndlessDirector(seed){Invulnerable=true,PowersOn=false,MischiefOn=false};
            for(int t=0;t<120*15;t++){
                e.Step();
                if(e.Events.Exists(s=>s.StartsWith("throw_warning"))){early++;break;}
                e.Events.Clear();
            }
        }
        Assert.GreaterOrEqual(early,54);
    }
    [Test]public void PurchasesArePermanent(){
        var p=new TourPass();
        for(int i=1;i<=7;i++){
            int coins=Balance.Cost[i]-1;Assert.Greater(coins,0);Assert.IsFalse(p.Equip(i,ref coins));
            coins++;Assert.IsTrue(p.Equip(i,ref coins));Assert.AreEqual(0,coins);Assert.IsTrue(p.Equip(i,ref coins));
        }
        for(int i=0;i<3;i++){
            int coins=TourPass.ToolPrice(i)-1;Assert.IsFalse(p.BuyTool(i,ref coins));
            coins++;Assert.IsTrue(p.BuyTool(i,ref coins));Assert.AreEqual(0,coins);
            coins=1000;Assert.IsFalse(p.BuyTool(i,ref coins));Assert.AreEqual(1000,coins);
        }
    }
    [Test]public void DadProtectsAndReturnsToNormalPace(){
        var e=new EndlessDirector(1);Assert.IsTrue(e.UseTool(2));Assert.Greater(e.Pace,1);
        e.Hazards.Add(new Hazard{Type=HazType.Throw,Lane=1,Id=999,T=.05});
        for(int n=0;n<820;n++)e.Step();
        Assert.AreEqual(1,e.Pace);Assert.IsFalse(e.UseTool(2));Assert.IsTrue(e.Assisted);
    }
    [Test]public void ParryBlocksOnlyOneImpactAndAlibiAddsDistance(){
        var e=new EndlessDirector(4){Gap=40};Assert.IsTrue(e.UseTool(0));Assert.AreEqual(64,e.Gap);
        Assert.IsFalse(e.UseTool(0));Assert.IsTrue(e.UseTool(1));Assert.IsFalse(e.UseTool(1));
        e.Hazards.Add(new Hazard{Type=HazType.Throw,Lane=1,Id=999,T=.05});
        for(int i=0;i<8;i++)e.Step();Assert.IsFalse(e.ParryReady);Assert.AreEqual(0,e.Hits);
        e.Hazards.Add(new Hazard{Type=HazType.Throw,Lane=1,Id=1000,T=.10});
        for(int i=0;i<8;i++)e.Step();Assert.AreEqual(1,e.Hits);
    }
}
