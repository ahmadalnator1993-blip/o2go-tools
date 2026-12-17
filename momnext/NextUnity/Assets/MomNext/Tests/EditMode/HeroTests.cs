using NUnit.Framework;
using MomNext.Core;
public class HeroTests {
 [Test] public void ThreeRoutes() {
  for(int i=0;i<16;i++){
   int t=i%8;
   var free=new HeroSave();
   if(t<2){Assert.IsTrue(free.Has(i));continue;}
   free.Record(Heroes.Metres[t]-1); Assert.IsFalse(free.Has(i));free.Record(1);Assert.IsTrue(free.Has(i));
   var coin=new HeroSave();int cash=Heroes.Cost[t]-1;Assert.IsFalse(coin.Buy(i,ref cash));cash++;
   Assert.IsTrue(coin.Buy(i,ref cash));Assert.AreEqual(0,cash);Assert.IsFalse(coin.Buy(i,ref cash));
   var watch=new HeroSave();for(int j=0;j<Heroes.Ads[t];j++){Assert.IsFalse(watch.Has(i));watch.CompletedTestView(i);}
   Assert.IsTrue(watch.Has(i));watch.CompletedTestView(i);Assert.AreEqual(Heroes.Ads[t],watch.views[i]);
  }
 }
 [Test] public void Bonus(){int total=0;for(int i=1;i<=100;i++)total+=Heroes.CoinYield(Hero.Yazan,i);Assert.AreEqual(115,total);}
 [Test] public void Speed(){var d=new EndlessDirector(37,false,Hero.Zaid);Assert.AreEqual(11.77f,d.Speed,.001f);}
 [Test] public void Jump(){var r=new RunnerSim{HeroId=Hero.Laith};r.Do(Act.Jump);r.Step(.33f);Assert.AreEqual(1.35f*1.18f,r.Y,.001f);}
 [Test] public void Twice(){var r=new RunnerSim{HeroId=Hero.Tala};r.Do(Act.Jump);r.Step(.33f);r.Do(Act.Jump);r.Step(.1f);Assert.Greater(r.Y,1.35f);Assert.IsFalse(r.CanDo(Act.Jump));r.Do(Act.Slide);r.Step(.2f);Assert.AreEqual(0,r.Y);r.Step(15);Assert.AreEqual(0,r.Cooldown);}
 [Test] public void Replay(){
  for(int i=0;i<16;i++){
   var hero=(Hero)i;var d=new EndlessDirector(193,false,hero){Recording=new GhostRecord{Seed=193,Powers=true}};
   for(int j=0;j<3600&&!d.Finished;j++){if(j%72==0)d.Input(Act.Jump);d.Step();}
   var g=new GhostRunner(d.Recording,hero);g.StepTo(d.Ticks);
   Assert.AreEqual(d.Score,g.Director.Score);Assert.AreEqual(d.Gap,g.Director.Gap);Assert.AreEqual(d.Distance,g.Director.Distance);
  }
 }
}
