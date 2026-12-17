using NUnit.Framework;
using MomNext.Core;
using System;
using System.Collections.Generic;
public class CampaignTests{
    [Test]public void Sequential(){
        var save=new MapSave();
        Assert.AreEqual(0,save.Win(2,0,99));Assert.AreEqual(1,save.OpenCount);
        Assert.AreEqual(50,save.Win(1,3,0));Assert.AreEqual(2,save.OpenCount);
        Assert.AreEqual(0,save.Win(1,2,5));Assert.AreEqual(2,save.Count(0));
        Assert.AreEqual(0,save.Win(1,0,1));Assert.AreEqual(3,save.Count(0));
        save.Win(1,1,0);Assert.AreEqual(3,save.Count(0));
    }
    [Test]public void CompleteCampaign(){
        var save=new MapSave();int total=0;
        for(int i=1;i<=30;i++){
            total+=save.Win(i,0,100);
            Assert.AreEqual(Math.Min(30,i+1),save.OpenCount);
            if(i%6==0){int d=i/6-1;Assert.AreEqual(18,save.District(d));Assert.AreEqual(150,save.Chest(d));Assert.AreEqual(0,save.Chest(d));}
        }
        Assert.AreEqual(6350,total);
    }
    [Test]public void AllLayouts(){
        var seen=new HashSet<string>();
        foreach(var s in Campaign.Stages){
            var e=EndlessDirector.ForStage(s,Hero.Zaid);
            Assert.IsTrue(seen.Add(s.Landmark));Assert.IsTrue(seen.Add(s.Pattern));
            var gen=new FairGenerator(1,0);double last=0;
            foreach(var r in e.Plan.Rows){
                Assert.IsTrue(gen.TryAccept(r.Row,(float)(r.T-last)),"Stage "+s.Id);last=r.T;
                Assert.Less(r.M,s.Metres);
            }
            Assert.GreaterOrEqual(e.Plan.Pickups.Count,s.Id+4);
        }
        Assert.AreEqual(60,seen.Count);
    }
    [TestCase(false)] [TestCase(true)]public void EveryStageCanBeWonWithBasicRunner(bool hard){
        foreach(var s in Campaign.Stages){
            var e=EndlessDirector.ForStage(s,Hero.Boy,hard);e.PowersOn=false;
            int row=0;
            while(!e.Finished&&e.Ticks<24000){
                if(row<e.Plan.Rows.Count){
                    var r=e.Plan.Rows[row];
                    if(r.T-e.Clock<(r.AllLanes?.27:.82)){
                        if(r.AllLanes)e.Input(Moves.Jump(r.Row.Lanes[1].Value)?Act.Jump:Act.Slide);
                        else{
                            var lane=e.Plan.Pickups[3*row].Lane;
                            if(lane!=e.Runner.Lane)e.Input(lane>e.Runner.Lane?Act.Right:Act.Left);
                        }
                        row++;
                    }
                }
                e.Step();
            }
            Assert.IsTrue(e.Won,"Stage "+s.Id);Assert.AreEqual(0,e.Hits,"Stage "+s.Id);
            Assert.GreaterOrEqual(e.PickedCoins,s.Id+4,"Stage "+s.Id);
        }
    }
}
