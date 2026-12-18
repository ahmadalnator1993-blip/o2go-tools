using NUnit.Framework;
using MomNext.Core;
public class ArcadeTests{
 [Test] public void PreviewAndClaimMatchEveryTier(){
    for(int i=0;i<=30;i++)for(int n=0;n<=i;n++){
        var p=new Passport{points=i*100,paid=n};int sum=0;
        for(int tier=n+1;tier<=i;tier++)sum+=tier%5==0?150:35;
        Assert.AreEqual(sum,p.PendingCoins);Assert.AreEqual(n,p.paid);
        Assert.AreEqual(sum,p.Claim());Assert.AreEqual(0,p.Claim());
    }
 }
 [TestCase(0,100)][TestCase(99,1)][TestCase(100,100)][TestCase(2999,1)][TestCase(3000,0)]
 public void NextTierDistance(int points,int expected){
    Assert.AreEqual(expected,new Passport{points=points}.NextTierXp);
 }
 [Test]public void RageOnlyPaysNewCoins(){
    var e=new EndlessDirector(1){Anger=100,Coins=900,Invulnerable=true,PowersOn=false};
    e.Step();Assert.AreEqual(1800,e.RageTicks);
    e.Coins+=6;
    for(int t=0;t<1799;t++)e.Step();
    int before=e.Coins;Assert.AreEqual(0,e.Rages);e.Step();
    Assert.AreEqual(900+(before-900)*5,e.Coins);
    Assert.AreEqual(1,e.Rages);e.Anger=100;e.Step();Assert.IsFalse(e.Furious);
 }
 [Test]public void NoRagePayoutAfterLoss(){
    var e=new EndlessDirector(9){Anger=100};e.Step();e.Coins=11;e.Caught=true;
    Assert.IsTrue(e.Revive());Assert.IsFalse(e.Furious);Assert.AreEqual(11,e.Coins);
 }
 [Test]public void SeasonBoundaries(){
    var p=new Passport();p.ResetCalendar(20,700);p.points=500;p.weekBest=120;
    Assert.AreEqual(290,p.Claim());Assert.AreEqual(0,p.Claim());
    p.ResetCalendar(19,699);Assert.AreEqual(500,p.points);
    p.ResetCalendar(21,707);Assert.AreEqual(0,p.points);Assert.AreEqual(0,p.weekBest);
 }
 [Test]public void PetsAndCards(){
    var p=new Passport();var e=EndlessDirector.ForStage(Campaign.Stages[0],Hero.Boy);
    e.Distance=241;e.Postcards=1;
    Assert.IsFalse(p.Equip(1));Assert.AreEqual(35,p.Report(e,0,1));
    Assert.AreEqual(0,p.Report(e,0,1));Assert.AreEqual(1,p.Cards);
    Assert.IsTrue(p.Equip(1));Assert.IsFalse(p.Equip(5));
    for(int i=0;i<110;i++)p.Report(e,0,1);
    Assert.AreEqual(10,p.HeroLevel(0));Assert.AreEqual(1,p.HeroLevel(1));
 }
 [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
 public void FiniteChallenges(int id){
    var e=EndlessDirector.Challenge((Sprint)id,28,Hero.Boy);e.Invulnerable=true;
    for(int t=0;t<=10800&&!e.Finished;t++)e.Step();
    Assert.IsTrue(e.Goal||e.Timeout);
 }
 [Test]public void PrecisionNeedsRealMove(){
    var e=new EndlessDirector(1);
    e.Hazards.Add(new Hazard{Id=9124,Lane=1,Type=HazType.Throw,T=.2,At=2.1});
    e.Input(Act.Left);for(int i=0;i<25;i++)e.Step();
    Assert.AreEqual(1,e.Perfect);Assert.AreEqual(2,e.Coins);
 }
}
