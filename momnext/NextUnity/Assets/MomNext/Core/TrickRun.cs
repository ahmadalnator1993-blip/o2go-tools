using System;
namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        public const int CounterWindow=42;
        public int Counters,LineHops,StyleChain,BestStyle,StyleBursts,BestFlight;
        public int StyleMask=>(RoofChains>0?1:0)|(BestFlight>=12?2:0)|(BestStyle>=3?4:0);
        public static int StampCount(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        public static int StampPrize(int saved,int run,bool won)=>won?20*StampCount(run&~saved):0;
        public int ReturnTarget=-1,ReturnLane;
        public double ReturnAt;
        int slideStamp=-1000,sideStamp=-1000,sideFrom=-1,lastTrick=-1000,lastCounter=-1000;
        Hazard incoming;
        double impact;
        public bool TricksOn=>!PlayingMom&&Mode==Sprint.Free;
        public bool CanCounter=>TricksOn&&!Aloft&&Power!=PowerKind.Carpet;
        // The destination lane changes before the runner physically gets there.
        public bool LinedForCounter(int lane) =>
            lane>=0 && CanCounter && !Runner.Airborne && Runner.Lane==lane &&
            Math.Abs(Runner.X-RunRules.LaneX(lane))<.95f;
        public bool CounterCue(int lane,float remaining) =>
            LinedForCounter(lane) && remaining>0 && remaining<=CounterWindow/120f;
        public float LessonSpeed(int lane,float remaining,bool hard){
            var stage=Plan.Stage;
            if(stage==null||stage.Id>3||hard||Counters!=0||remaining<=0||remaining>=.64f||
               !LinedForCounter(lane))return 1f;
            return stage.Id==1?.34f:stage.Id==2?.52f:.74f;
        }
        void CaptureMove(Act a){
            if(!TricksOn||Aloft)return;
            if(a==Act.Slide)slideStamp=Ticks;
            if(a==Act.Left||a==Act.Right){sideStamp=Ticks;sideFrom=Runner.Lane;}
        }
        void Trick(){
            if(!TricksOn||Ticks-lastTrick<48)return;
            StyleChain=Ticks-lastTrick<=120*6?StyleChain+1:1;
            lastTrick=Ticks;BestStyle=Math.Max(StyleChain,BestStyle);
            if(StyleChain%3!=0)return;
            StyleBursts++;MagnetLeft=Math.Max(MagnetLeft,3.25f);Score+=150;Fire("street_star");
        }
        bool Evaded(Hazard h,bool inLane){
            if(Aloft)return false;
            return !inLane&&sideFrom==h.Lane&&Ticks-sideStamp<=66 ||
                inLane&&h.Tag=="jump_throw"&&Runner.FeetY>=RunRules.BoxClear;
        }
        bool Counter(Hazard h,bool inLane){
            if(h.Type!=HazType.Throw||!inLane||!CanCounter||Runner.Airborne||!Runner.Sliding||
               Ticks-slideStamp>CounterWindow||slideStamp<=lastCounter)return false;
            lastCounter=Ticks;Counters++;Coins+=4;Score+=90;Anger=Math.Max(0,Anger-6);
            // The rebound never removes a required jump, a projectile, or a collectible.
            incoming=null;
            foreach(var next in Hazards){
                if(next.AllLanes||next.Resolved||next.T<Clock+.76||next.T>Clock+2.6||
                   next.Type==HazType.Throw||Moves.Harmless(next.Type)||next.Type==HazType.RoofGap||next.Type==HazType.Cat||next.Type==HazType.Crowd||next.Tag=="shortcut")continue;
                if(incoming==null||next.T<incoming.T)incoming=next;
            }
            ReturnTarget=incoming?.Id??-1;ReturnLane=incoming?.Lane??h.Lane;
            impact=Clock+.46;ReturnAt=incoming?.At??Plan.Kin.Dist(Clock+1.18);
            h.Cleared=true;Fire("counter");Trick();return true;
        }
        void TrickStep(){
            if(StyleChain!=0&&Ticks-lastTrick>720)StyleChain=0;
            if(incoming==null||Clock<impact)return;
            var h=incoming;incoming=null;
            if(h.Id!=ReturnTarget||h.Resolved||h.Type==HazType.Throw)return;
            h.Resolved=h.Cleared=true;h.Broken=true;
            Fire("smash:"+h.Id);
            for(int i=0;i<4;i++)Gold(h.T+i*.105,h.Lane,"return_gold");
        }
    }
}
