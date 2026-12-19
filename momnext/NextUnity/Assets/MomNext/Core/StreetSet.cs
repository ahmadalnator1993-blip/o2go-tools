namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        int streetIndex;
        // One busy side of a fork at a time. Keep the path suggested by the map,
        // all mandatory rows, and the mother's scheduled throws intact.
        void DressFork(Hazard h){
            if(PlayingMom||h.Type==HazType.Throw||Mode!=Sprint.Free)return;
            int district=Plan.Stage?.Id??(1+_rowCur/5%30);
            int form=(streetIndex++ + district)%4;
            if(Plan.Stage==null){
                // Free runs include authored puzzle rows. Preserve the solver's move.
                if(h.Type==HazType.Cat||h.Type==HazType.Melon||h.Type==HazType.RoofGap||_rowCur%4==0)return;
                form=Moves.Jump(h.Type)?0:Moves.Slide(h.Type)?1:2+streetIndex%2;
            }
            h.Skin=100+4*(district-1)+form;
            if(Plan.Stage!=null)h.Type=form==0?HazType.Box:form==1?HazType.Rug:form==2?HazType.Wall:HazType.Stall;
        }
        public static float Hurdle(int skin)=>.48f+(skin-100)/4%5*.08f;
        public static float Clearance(int skin)=>.82f+(skin-100)/4%4*.08f;

        // Board at the nose, run along the roof and jump off the tail.
        public int TramRuns, TramKicks;
        public float DeckLift {get;private set;}
        double boarded=-10,exitAt=-10;
        int deckLane;
        float exitHeight;
        public bool OnTram=>exitAt<boarded;
        public static bool IsTram(Hazard h)=>h.Type==HazType.Wall&&h.Skin>=100&&h.Skin<220&&h.Skin%4==2&&!h.AllLanes;
        public bool TramPrompt{
            get{
                if(!TricksOn||Aloft||Runner.Airborne||OnTram)return false;
                foreach(var h in Hazards)
                    if(!h.Resolved&&h.Lane==Runner.Lane&&h.T-Clock>.14&&h.T-Clock<=.55&&IsTram(h))return true;
                return false;
            }
        }
        public bool KickPrompt=>OnTram&&Clock-boarded<.37;
        bool Board(Hazard h){
            if(!TricksOn||Aloft||OnTram||!IsTram(h)||!Runner.Airborne||
                Runner.FeetY<.66f||Runner.Sliding||Runner.Lane!=h.Lane)return false;
            Runner.JumpT=-1;Runner.Y=0;
            boarded=Clock;deckLane=h.Lane;DeckLift=2.16f;
            TramRuns++;Score+=80;Trick();Fire("tram");
            return true;
        }
        void DeckStep(Act move){
            if(Aloft){exitAt=Clock;exitHeight=DeckLift=0;return;}
            if(OnTram){
                if(move==Act.Jump&&Clock-boarded<=.4){
                    TramKicks++;Score+=140;Coins+=5;Fire("kick");
                }
                if(Clock-boarded<.4&&Runner.Lane==deckLane&&move!=Act.Jump)return;
                exitAt=Clock;exitHeight=DeckLift;
            }
            DeckLift=exitHeight*Smooth(1-(Clock-exitAt)/.34);
            if(!Runner.Airborne||Runner.Sliding||!TricksOn)return;
            foreach(var h in Hazards){
                double left=h.T-Clock;
                if(h.Resolved||h.Lane!=Runner.Lane||left<0||left>.2||!IsTram(h))continue;
                DeckLift=System.Math.Max(DeckLift,System.Math.Max(0,2.16f-Runner.Y)*Smooth(1-left/.2)*Smooth(Runner.Y/.66f));
            }
        }
    }
}
