using NUnit.Framework;
using MomNext.Core;
public class TrickRunTests
{
    static EndlessDirector Fresh(int stage=1){
        var e=EndlessDirector.ForStage(Campaign.Stages[stage-1],Hero.Boy);
        e.PowersOn=false;return e;
    }
    static void To(EndlessDirector e,double t){
        while(e.Clock<t&&!e.Finished)e.Step();
    }
    static Hazard Add(EndlessDirector e,int id,HazType type,double t,int lane=1){
        var h=new Hazard{Id=id,Type=type,Lane=lane,T=t,At=e.Plan.Kin.Dist(t),Warn=1};
        e.Hazards.Add(h);return h;
    }
    [TestCase(.10,false)][TestCase(.35,true)][TestCase(.52,true)]
    public void SlideMustBeTimed(double at,bool success){
        var e=Fresh();Add(e,900,HazType.Throw,.60);
        var wide=Add(e,901,HazType.Box,1.46);wide.AllLanes=true;
        var wall=Add(e,902,HazType.Wall,1.75,0);
        To(e,at);e.Input(Act.Slide);To(e,.8);
        Assert.AreEqual(success?1:0,e.Counters);
        Assert.IsFalse(wall.Broken);To(e,1.17);
        Assert.AreEqual(success,wall.Broken);Assert.IsFalse(wide.Broken);
        Assert.AreEqual(success?4:0,e.Hazards.FindAll(h=>h.Tag=="return_gold").Count);
        Assert.AreEqual(success?0:1,e.Hits);
    }
    [Test]public void PassivePassDoesNotTaunt(){
        var e=Fresh();Add(e,900,HazType.Throw,.6,0);To(e,.8);
        Assert.IsFalse(e.Events.Contains("perfect_dodge"));Assert.AreEqual(0,e.StyleChain);
    }
    [Test]public void LineHopRegrips(){
        var e=Fresh(2);To(e,2.8);e.Input(Act.Jump);To(e,4.03);
        Assert.IsTrue(e.Gripping);e.Input(Act.Jump);To(e,4.24);
        Assert.IsFalse(e.Gripping);To(e,5);
        Assert.IsTrue(e.Gripping);Assert.AreEqual(1,e.LineHops);
        To(e,6.9);Assert.AreEqual(15,e.BestFlight);
    }
    [Test]public void CounterDoesNotConsumePurchasedBlock(){
        var e=Fresh();e.UseTool(1);
        Add(e,900,HazType.Throw,.5);Add(e,901,HazType.Throw,.64);
        To(e,.3);e.Input(Act.Slide);To(e,.59);Assert.IsTrue(e.ParryReady);
        To(e,.8);Assert.AreEqual(1,e.Counters);Assert.IsFalse(e.ParryReady);
    }
    [Test]public void ThreeRealActionsChargeMagnet(){
        var e=Fresh();
        for(int i=0;i<3;i++){
            double t=.54+i*.88;Add(e,900+i,HazType.Throw,t);
            To(e,t-.24);e.Input(Act.Slide);To(e,t+.03);
        }
        Assert.AreEqual(3,e.BestStyle);Assert.Greater(e.MagnetLeft,3);
        Assert.AreEqual(1,e.StyleBursts);
    }
    [Test]public void StampsAreOneTimeAndRequireAWin(){
        Assert.AreEqual(0,EndlessDirector.StampPrize(0,7,false));
        Assert.AreEqual(60,EndlessDirector.StampPrize(0,7,true));
        Assert.AreEqual(20,EndlessDirector.StampPrize(5,6,true));
        Assert.AreEqual(0,EndlessDirector.StampPrize(7,7,true));
    }
}
