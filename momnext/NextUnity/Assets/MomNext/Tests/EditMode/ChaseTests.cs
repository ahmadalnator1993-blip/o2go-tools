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
}
