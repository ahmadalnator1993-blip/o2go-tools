using NUnit.Framework;
using MomNext.Core;
public class ChaseTests
{
    [TestCase(.75f)][TestCase(1.2f)][TestCase(2.5f)]
    public void ReleaseAfterWarning(float warning){
        Assert.AreEqual(0,ChaseBeat.Progress(warning,warning));
        Assert.AreEqual(0,ChaseBeat.Progress(ChaseBeat.Flight(warning),warning));
        Assert.AreEqual(.5f,ChaseBeat.Progress(ChaseBeat.Flight(warning)*.5f,warning),.001f);
        Assert.AreEqual(1,ChaseBeat.Progress(0,warning));
    }
    [Test]public void GlanceReturnsForward(){
        Assert.AreEqual(0,ChaseBeat.CheckBack(-.01f));Assert.AreEqual(1,ChaseBeat.CheckBack(.5f));
        Assert.AreEqual(0,ChaseBeat.CheckBack(1.06f));
    }
    [TestCase(-15,0)][TestCase(-6,0)][TestCase(0,1)][TestCase(8,1)][TestCase(14,0)][TestCase(55,0)]
    public void AudienceReturnsToRest(float d,float expected){
        Assert.AreEqual(expected,ChaseBeat.Audience(d),.001f);
    }
    [TestCase(Hero.Lulu,1.2f)][TestCase(Hero.Boy,1f)]
    public void TrickMatchesActualJump(Hero hero,float length){
        var r=new RunnerSim{HeroId=hero};
        Assert.AreEqual(0,ChaseBeat.JumpPhase(r));
        r.JumpT=RunRules.JumpTime*length*.5f;
        Assert.AreEqual(.5f,ChaseBeat.JumpPhase(r),.001f);
        r.DropT=.5f*RunRules.FastDropTime;
        Assert.AreEqual(.75f,ChaseBeat.JumpPhase(r),.001f);
        r.DropT=RunRules.FastDropTime;
        Assert.AreEqual(1,ChaseBeat.JumpPhase(r),.001f);
    }
}
