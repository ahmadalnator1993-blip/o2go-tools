using NUnit.Framework;
using MomNext.Core;
public class TourTests
{
    [Test]public void UtcRollover(){
        var p=new TourPass();p.Refresh(700);Assert.AreEqual(50,p.Sign());
        p.Record(5000,120);p.extra=true;
        for(int i=1;i<=5;i++)if(i!=5)Assert.Greater(p.Claim(i),0);
        p.Refresh(699);Assert.AreEqual(-1,p.Sign());p.Refresh(701);p.Sign();
        Assert.AreEqual(1,p.magnets);Assert.IsFalse(p.extra);Assert.IsTrue(p.Taken(3));
        Assert.AreEqual(0,p.Claim(3));p.Refresh(707);Assert.IsFalse(p.Taken(3));
        Assert.AreEqual(0,p.weekly);Assert.AreEqual(5000,p.total);
    }
    [Test]public void StreakGifts(){
        var p=new TourPass();int coins=0;
        for(int i=0;i<7;i++){p.Refresh(10+i);coins+=p.Sign();Assert.AreEqual(-1,p.Sign());}
        Assert.AreEqual(600,coins);Assert.AreEqual(1,p.shields);Assert.AreEqual(1,p.magnets);
        Assert.AreEqual(3,p.TakeRide());Assert.AreEqual(0,p.TakeRide());
    }
    [Test]public void GiftKeepsAdTrialAndResumesEquippedRide(){
        var p=new TourPass{trial=4,signIndex=5};int coins=1000;
        Assert.IsTrue(p.Equip(2,ref coins));
        for(int i=0;i<8;i++){p.Refresh(i+700);p.Sign();Assert.AreEqual(-1,p.Sign());}
        Assert.AreEqual(3,p.TrialCount);
        Assert.AreEqual(4,p.TakeRide());
        Assert.AreEqual(3,p.TakeRide());Assert.AreEqual(3,p.TakeRide());
        Assert.AreEqual(0,p.TrialCount);Assert.AreEqual(2,p.TakeRide());
    }
    [Test]public void ExistingSaveWithPendingTrial(){
        var p=new TourPass{trial=1};Assert.AreEqual(1,p.TrialCount);
        Assert.AreEqual(1,p.TakeRide());Assert.AreEqual(0,p.TakeRide());
    }
    [Test]public void PrizeAndEquipment(){
        var b=new MapSave();var p=new TourPass();int wallet=2000;
        Assert.IsFalse(p.Equip(1,ref wallet));Assert.IsFalse(p.Earn(1,b));
        for(int i=1;i<=30;i++)b.Win(i,0,60);
        for(int i=0;i<5;i++){Assert.IsTrue(p.Earn(i,b));Assert.IsFalse(p.Earn(i,b));}
        Assert.IsTrue(b.Complete);Assert.IsTrue(p.Equip(1,ref wallet));Assert.IsTrue(p.Equip(2,ref wallet));
        Assert.IsTrue(p.Equip(2,ref wallet));Assert.AreEqual(1000,wallet);
        p.trial=4;Assert.AreEqual(4,p.TakeRide());Assert.AreEqual(2,p.TakeRide());
    }
    [Test]public void Recovery(){
        var run=new EndlessDirector(23);Assert.IsFalse(run.Revive());run.Caught=true;
        Assert.IsTrue(run.Revive());Assert.AreEqual(3,run.Safety);run.Step();
        Assert.IsFalse(run.Caught);run.Caught=true;Assert.IsFalse(run.Revive());
    }
    [Test]public void AllRideTimers(){
        for(int i=1;i<=7;i++){
            var e=new EndlessDirector(81){Invulnerable=true};e.Mount(i);
            Assert.AreEqual(i,e.ActiveRide);
            for(int j=0;j<=Balance.Duration[i]*120+2;j++)e.Step();
            Assert.AreEqual(0,e.ActiveRide);
        }
    }
}
