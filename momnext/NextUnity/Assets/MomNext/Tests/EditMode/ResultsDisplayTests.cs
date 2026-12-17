using NUnit.Framework;
using MomNext.Core;
public class ResultsDisplayTests
{
    [TestCase(0)] [TestCase(13)] [TestCase(int.MaxValue)]
    public void RevealNeverExceedsAward(int total){
        int previous=0;
        for(int t=0;t<=80;t++){
            int shown=ResultsDisplay.Reveal(total,t*.01f,false);
            Assert.That(shown,Is.InRange(previous,total));
            previous=shown;
        }
        Assert.AreEqual(total,previous);
    }
    [Test] public void MotionOffIsInstant(){
        Assert.AreEqual(374,ResultsDisplay.Reveal(374,0,true));
    }
    [TestCase(Lang.Ar)] [TestCase(Lang.En)] [TestCase(Lang.Fr)] [TestCase(Lang.Tr)] [TestCase(Lang.Es)]
    public void CopyButtonRetainsPlayableCode(Lang lang){
        const uint seed=0xfe412233;
        var label=ResultsDisplay.CopyLabel(lang,seed,false);
        var done=ResultsDisplay.CopyLabel(lang,seed,true);
        StringAssert.Contains(ChallengeCode.Encode(seed),label);
        StringAssert.Contains(ChallengeCode.Encode(seed),done);
        Assert.AreNotEqual(label,done);
    }
}
