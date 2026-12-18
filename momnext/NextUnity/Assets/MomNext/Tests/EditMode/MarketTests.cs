using MomNext.Core;
using NUnit.Framework;
using System;
public class MarketTests
{
    [TestCase(true)] [TestCase(false)]
    public void UpperRouteRequiresAJumpForTheJackpot(bool jump){
        var e=EndlessDirector.ForStage(Campaign.Stages[0],Hero.Boy);
        e.PowersOn=false;e.Step();var p=e.Plan.Sections[0].Route;
        Assert.IsTrue(p.Bus);Assert.Greater(p.Leap,1.4);
        e.Input(p.Lane==0?Act.Left:Act.Right);
        bool tapped=false;
        while(e.Clock<p.Leap+.29&&!e.Finished){
            if(jump&&!tapped&&e.Clock>=p.Leap-.32){e.Input(Act.Jump);tapped=true;}
            e.Step();
        }
        Assert.AreEqual(jump?1:0,e.RoofChains);
        Assert.AreEqual(jump?0:1,e.Hits);
        Assert.GreaterOrEqual(e.RoofCoins,2);
    }
    [Test] public void EveryStageHasAnUpperRouteAndADescent(){
        foreach(var stage in Campaign.Stages){
            var e=EndlessDirector.ForStage(stage,Hero.Boy);e.Step();
            var p=e.Plan.Sections[0].Route;
            Assert.IsTrue(p.Bus);Assert.Greater(p.Leap,0,stage.Id.ToString());
            float x=RunRules.LaneX(p.Lane);
            Assert.AreEqual(0,e.FloorAt(p.Top,0));
            Assert.AreEqual(p.Height,e.FloorAt(p.Top,x),.001f);
            Assert.AreEqual(p.Height/2,e.FloorAt((p.Down+p.End)/2,x),.001f);
            Assert.AreEqual(0,e.FloorAt(p.End,x),.001f);
            var down=e.Plan.Sections[2].Route;
            Assert.IsFalse(down.Bus);
            for(int i=0;i<3;i++)Assert.AreEqual(down.Height,e.FloorAt(down.Down,RunRules.LaneX(i)),.001f);
        }
    }
    [Test] public void NoFullWidthBarrierBuriedInBus(){
        foreach(var stage in Campaign.Stages)foreach(bool hard in new[]{false,true}){
            var e=EndlessDirector.ForStage(stage,Hero.Zaid,hard);e.Step();
            foreach(var r in e.Plan.Rows)if(r.AllLanes)
                Assert.AreEqual(e.FloorAt(r.M,0),e.FloorAt(r.M,1.9f)+e.FloorAt(r.M,-1.9f)-e.FloorAt(r.M,0),.001f,stage.Id.ToString());
        }
    }
    [Test]public void GoldArcIsReachableAtEverySpeed(){
        foreach(var stage in Campaign.Stages)foreach(Hero hero in new[]{Hero.Lulu,Hero.Zaid,Hero.Boy}){
            var e=EndlessDirector.ForStage(stage,hero);e.Step();var deck=e.Plan.Sections[0].Route;
            e.Input(deck.Lane==0?Act.Left:Act.Right);
            while(e.Clock<deck.Leap-.32&&!e.Finished)e.Step();
            e.Input(Act.Jump);
            while(e.Clock<deck.Leap+.2&&!e.Finished)e.Step();
            Assert.AreEqual(1,e.RoofChains,stage.Id+" "+hero);
        }
    }
}
