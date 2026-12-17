using MomNext.Core;
using NUnit.Framework;
public class GestureTests {
    Gesture g;
    [SetUp] public void Start(){g=new Gesture();g.Begin(3,100,200,0,40);}
    [TestCase(100,250,Act.Jump)]
    [TestCase(100,130,Act.Slide)]
    [TestCase(55,210,Act.Left)]
    [TestCase(150,200,Act.Right)]
    [TestCase(100,200,Act.Left)]
    [TestCase(130,200,Act.None)]
    public void ReleaseOnly(int x,int y,Act want) => Assert.AreEqual(want,g.Sample(3,x,y,.08f,500,true));
    [Test] public void OtherFingerDoesNotDrive(){
        g.Begin(1,450,500,.02f,40);
        Assert.AreEqual(Act.None,g.Sample(1,450,200,.05f,500,true));
        Assert.AreEqual(Act.Jump,g.Sample(3,100,270,.07f,500,false));
        Assert.AreEqual(Act.None,g.Sample(3,100,270,.08f,500,true));
    }
    [Test] public void Cancelled(){g.Reset();Assert.AreEqual(Act.None,g.Sample(3,100,280,.1f,500,true));}
    [Test] public void HoldIsNotATap()=>Assert.AreEqual(Act.None,g.Sample(3,100,201,1,500,true));
    [Test] public void RightTap(){g.Reset();g.Begin(4,400,200,2,40);Assert.AreEqual(Act.Right,g.Sample(4,405,204,2.1f,500,true));}
}
