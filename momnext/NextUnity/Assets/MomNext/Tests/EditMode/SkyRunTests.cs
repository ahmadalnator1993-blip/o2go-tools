using MomNext.Core;
using NUnit.Framework;
using System.Collections.Generic;
public class SkyRunTests{
    static EndlessDirector Run(int index=0){
        var e=EndlessDirector.ForStage(Campaign.Stages[index],Hero.Boy);
        e.PowersOn=false;e.Safety=100;return e;
    }
    static void Till(EndlessDirector e,double t){
        while(!e.Finished&&e.Clock<t)e.Step();
    }
    [Test] public void SkipGateOnFoot(){
        var e=Run();Till(e,7);
        Assert.AreEqual(0,e.Flights);Assert.AreEqual(0,e.SkyCoins);
    }
    [Test] public void FlyGoldSlalom(){
        var e=Run();Till(e,2.8);e.Input(Act.Jump);Till(e,4.16);
        Assert.AreEqual(SkyRide.Balloon,e.Flight);
        e.Input(Act.Right);Till(e,5.42);e.Input(Act.Left);Till(e,7);
        Assert.AreEqual(15,e.SkyCoins);Assert.AreEqual(0,e.Lift);
    }
    [Test]public void GrabAndDrop(){
        var e=Run(1);Till(e,2.8);e.Input(Act.Jump);Till(e,4);
        Assert.AreEqual(SkyRide.Line,e.Flight);
        e.Input(Act.Slide);Till(e,4.52);
        Assert.IsFalse(e.Aloft);Assert.IsTrue(e.Runner.Sliding);
        Assert.Greater(e.SkyCoins,0);Assert.Less(e.SkyCoins,15);
    }
    [TestCase(false)][TestCase(true)] public void AllStreetSetsInPlay(bool hard){
        var seen=new HashSet<int>();
        foreach(var stage in Campaign.Stages){
            var e=EndlessDirector.ForStage(stage,Hero.Boy,hard);e.Safety=200;
            while(!e.Finished&&e.Clock<120){
                Till(e,e.Clock+.3);
                foreach(var h in e.Hazards)if(h.Skin>=100&&h.Skin<220)seen.Add(h.Skin);
            }
            Assert.AreEqual(stage.Id*4,seen.Count,"Stage "+stage.Id);
        }
    }
}
