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
    [TestCase(30)][TestCase(60)][TestCase(120)]
    public void GreenCueLeadsToActualReturn(int fps){
        var e=Fresh();
        var shoe=Add(e,900,HazType.Throw,1);
        var wall=Add(e,901,HazType.Wall,2.15,0);
        int cue=-1;
        for(int frame=0;frame<4*fps&&!shoe.Resolved;frame++){
            float left=(float)(shoe.T-e.Clock);
            if(cue<0&&e.CounterCue(1,left))cue=frame;
            if(cue>=0&&frame-cue==(int)System.Math.Ceiling(.39*fps))e.Input(Act.Slide);
            e.Update(e.LessonSpeed(1,left,false)/fps);
        }
        Assert.GreaterOrEqual(cue,0);
        Assert.AreEqual(1,e.Counters);
        Assert.AreEqual(1f,e.LessonSpeed(1,.2f,false));
        To(e,1.55);Assert.IsTrue(wall.Broken);
    }
    [TestCase(30)][TestCase(60)][TestCase(120)]
    public void OpeningStageHasAPlayableFirstCounter(int fps){
        var e=Fresh();
        int cue=-1;
        for(int frame=0;frame<16*fps&&!e.Finished&&e.Counters==0;frame++){
            var shoe=e.Hazards.Find(h=>h.Type==HazType.Throw&&!h.Resolved&&
                h.T>=e.Clock&&h.T-e.Clock<=h.Warn&&h.Lane==e.Runner.Lane);
            int lane=shoe?.Lane??-1;
            float left=shoe==null?0:(float)(shoe.T-e.Clock);
            if(cue<0&&e.CounterCue(lane,left))cue=frame;
            if(cue>=0&&frame-cue==(int)System.Math.Ceiling(.39*fps))e.Input(Act.Slide);
            e.Update(e.Pace*e.LessonSpeed(lane,left,false)/fps);
        }
        Assert.GreaterOrEqual(cue,0);
        Assert.AreEqual(1,e.Counters);
        Assert.GreaterOrEqual(e.ReturnTarget,0);
        int target=e.ReturnTarget;
        To(e,e.Clock+.55);
        Assert.IsTrue(e.Hazards.Exists(h=>h.Id==target&&h.Broken));
    }
    [Test]public void NoFalseGreenDuringJumpOrLaneChange(){
        var e=Fresh();
        Assert.IsFalse(e.CounterCue(1,0));
        Assert.IsFalse(e.CounterCue(1,.36f));
        Assert.IsTrue(e.CounterCue(1,.35f));
        Assert.AreEqual(1f,e.LessonSpeed(1,.2f,true));
        e.Input(Act.Right);e.Step();
        Assert.IsFalse(e.CounterCue(2,.2f));
        To(e,.33);Assert.IsTrue(e.CounterCue(2,.2f));
        e.Input(Act.Jump);To(e,.45);
        Assert.IsFalse(e.CounterCue(2,.2f));
        Assert.AreEqual(1f,e.LessonSpeed(2,.2f,false));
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

    [TestCase(1,30,150)][TestCase(1,30,300)][TestCase(2,60,200)]
    [TestCase(8,120,300)][TestCase(13,60,250)][TestCase(25,30,300)]
    public void FirstFlightCanBePerfectByFollowingSignals(int stage,int fps,int delayMs){
        var e=Fresh(stage);
        var last=EndlessDirector.SkySignal.None;
        int wait=-1;
        while(e.Clock<6.8&&!e.Finished){
            var signal=e.SkyGuide();
            if(signal!=last){
                last=signal;
                wait=(int)System.Math.Ceiling(delayMs*fps/1000.0);
            }
            if(wait--==0){
                switch(signal){
                    case EndlessDirector.SkySignal.Jump:
                    case EndlessDirector.SkySignal.Hop:e.Input(Act.Jump);break;
                    case EndlessDirector.SkySignal.Left:e.Input(Act.Left);break;
                    case EndlessDirector.SkySignal.Right:e.Input(Act.Right);break;
                }
            }
            for(int i=0;i<120/fps;i++)e.Step();
        }
        Assert.AreEqual(1,e.Flights);
        Assert.AreEqual(15,e.SkyCoins);
        Assert.AreEqual(0,e.Hits);
    }
    [Test]public void FirstSkyPreviewDoesNotPromptAnEarlyJump(){
        var e=Fresh();To(e,1.95);
        Assert.AreEqual(EndlessDirector.SkySignal.Balloon,e.SkyGuide());
        To(e,2.60);Assert.AreEqual(EndlessDirector.SkySignal.Jump,e.SkyGuide());
        e.Input(Act.Jump);To(e,2.72);
        Assert.AreEqual(EndlessDirector.SkySignal.None,e.SkyGuide());
    }

    [Test]public void MissingOneHookOnlyHidesItsOwnCoins(){
        var e=Fresh();To(e,3.21);
        var first=e.Hazards.Find(h=>h.Altitude>0&&h.T<6);
        Assert.IsNotNull(first);
        Assert.IsTrue(e.OffSkyRoute(first));
        To(e,5.4);
        var second=e.Hazards.Find(h=>h.Altitude>0&&h.T>9);
        Assert.IsNotNull(second);
        Assert.IsFalse(e.OffSkyRoute(second));
    }

    [TestCase(1,30)][TestCase(2,60)][TestCase(1,120)]
    public void DiveAfterLastCoinOnlyBreaksOneSafeTarget(int stage,int fps){
        var e=Fresh(stage);To(e,2.8);e.Input(Act.Jump);
        if(stage==1){
            To(e,4.16);e.Input(Act.Right);To(e,5.42);e.Input(Act.Left);
        }else{To(e,4.03);e.Input(Act.Jump);}
        To(e,6.24);
        Assert.AreNotEqual(EndlessDirector.SkySignal.Dive,e.SkyGuide());
        while(e.Clock<6.7&&e.SkyGuide()!=EndlessDirector.SkySignal.Dive)
            for(int i=0;i<120/fps;i++)e.Step();
        Assert.AreEqual(EndlessDirector.SkySignal.Dive,e.SkyGuide());
        Assert.AreEqual(15,e.SkyCoins);
        var side=Add(e,910,HazType.Box,6.8,0);
        var wide=Add(e,911,HazType.Box,6.81);wide.AllLanes=true;
        var cat=Add(e,912,HazType.Cat,6.82);
        var wall=Add(e,913,HazType.Wall,6.83);
        var spare=Add(e,914,HazType.Box,6.84);
        To(e,e.Clock+.26);e.Input(Act.Slide);To(e,7);
        Assert.AreEqual(1,e.DiveLandings);
        Assert.IsTrue(wall.Broken);
        Assert.IsFalse(side.Broken||wide.Broken||cat.Broken||spare.Broken);
        Assert.AreEqual(0,e.Hits);
    }
    [Test]public void EarlyDropIsProtectedButGivesNoBonus(){
        var e=Fresh();To(e,2.8);e.Input(Act.Jump);To(e,4);
        Add(e,921,HazType.Wall,4.36);
        e.Input(Act.Slide);To(e,4.6);
        Assert.AreEqual(0,e.Hits);Assert.AreEqual(0,e.DiveLandings);
        Assert.IsFalse(e.Aloft);
        Add(e,922,HazType.Wall,5.1);To(e,5.15);
        Assert.Greater(e.Hits,0);
    }
    [TestCase(false)][TestCase(true)]
    public void LaterHooksHaveOpenApproaches(bool hard){
        int count=0;
        foreach(var stage in Campaign.Stages){
            var e=EndlessDirector.ForStage(stage,Hero.Boy,hard);e.Safety=200;
            int last=-1;
            while(!e.Finished&&e.Clock<120){
                To(e,e.Clock+.2);
                foreach(var h in e.Hazards){
                    if((h.Skin!=500&&h.Skin!=501)||h.T<4||h.Id<=last)continue;
                    last=h.Id;count++;
                    foreach(var r in e.Plan.Rows)
                        if(r.T>=h.T-.58&&r.T<=h.T+.33)
                            Assert.IsFalse(r.AllLanes||r.Row.Lanes[h.Lane].HasValue);
                }
            }
        }
        Assert.Greater(count,60);
    }

    [TestCase(30)][TestCase(60)][TestCase(120)]
    public void TramLaunchFromVisibleSignals(int fps){
        var e=Fresh();var tram=Add(e,801,HazType.Wall,1);tram.Skin=102;
        int delay=-1;var previous=EndlessDirector.SkySignal.None;
        while(e.Clock<2.2&&!e.Finished){
            var cue=e.SkyGuide();
            if(cue!=previous){
                previous=cue;delay=(int)System.Math.Ceiling(.24*fps);
            }
            if(delay--==0&&(cue==EndlessDirector.SkySignal.Tram||cue==EndlessDirector.SkySignal.Kick))
                e.Input(Act.Jump);
            for(int i=0;i<120/fps;i++)e.Step();
        }
        Assert.AreEqual(1,e.TramRuns);Assert.AreEqual(1,e.TramKicks);
        Assert.AreEqual(0,e.Hits);Assert.AreEqual(0,e.DeckLift);
        Assert.IsFalse(e.OnTram);
    }
    [TestCase(false,1)][TestCase(true,0)]
    public void TramCanBeDodgedOrHit(bool dodge,int hits){
        var e=Fresh();var h=Add(e,801,HazType.Wall,1);h.Skin=218;
        To(e,.7);if(dodge)e.Input(Act.Left);To(e,1.15);
        Assert.AreEqual(hits,e.Hits);Assert.AreEqual(0,e.TramRuns);
    }
    [Test]public void WalkingOffRoofRestoresStreetCollisions(){
        var e=Fresh();var h=Add(e,801,HazType.Wall,1);h.Skin=106;
        To(e,.72);e.Input(Act.Jump);To(e,1.24);
        Assert.IsTrue(e.OnTram);Assert.Greater(e.DeckLift,2);
        Add(e,802,HazType.Wall,1.88);
        To(e,1.92);Assert.AreEqual(1,e.Hits);Assert.AreEqual(0,e.TramKicks);
    }
}
