using System;
namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        double nextToss=3.4,nextGold=.66;
        int goldLane=1,goldRow,goldPick;
        public bool ParryReady,ParryUsed,AlibiUsed;
        public bool PlayingMom; public float AlibiLeft,DadLeft;
        public bool DadUsed;
        public float Pace=>DadLeft>0?1.35f:1;
        public bool Assisted=>AlibiUsed||ParryUsed||DadUsed||Ride>0;
        public bool UseTool(int id){
            if(Finished||Mode==Sprint.Weekly)return false;
            if(id==2&&!DadUsed&&ActiveRide==0){
                DadUsed=true;DadLeft=6.75f;return true;
            }
            if(id==0&&!AlibiUsed){
                AlibiUsed=true;AlibiLeft=4;Gap=Math.Min(RunRules.MaxGap,Gap+24);
                Anger=Math.Max(0,Anger-30);return true;
            }
            if(id==1&&!ParryUsed){ParryUsed=ParryReady=true;return true;}
            return false;
        }
        // Convert a single obstruction, never a clear lane. Keep the original dodge options.
        int TossLane(PlannedRow row){
            if(PlayingMom||row.AllLanes)return -1;
            for(int l=0;l<3;l++)if(row.Row.Lanes[l]==HazType.Throw){
                nextToss=row.T+5.6;return -1;
            }
            if(row.T<nextToss||Mode==Sprint.SlipperSurvival||row.Tag=="shortcut")return -1;
            for(int i=_rowCur;i<Plan.Rows.Count&&Plan.Rows[i].T<row.T+2.2;i++)
                for(int l=0;l<3;l++)if(Plan.Rows[i].Row.Lanes[l]==HazType.Throw)return -1;
            int best=-1;
            for(int l=0;l<3;l++){
                var type=row.Row.Lanes[l];
                if(type!=HazType.Box&&type!=HazType.Wall&&type!=HazType.Cat&&type!=HazType.Melon&&type!=HazType.Stall&&type!=HazType.Crowd)continue;
                if(best<0||l==1)best=l;
            }
            if(best>=0)nextToss=row.T+5.6;
            return best;
        }
        void Gold(double t,int lane,string tag){
            double at=Plan.Kin.Dist(t);
            Hazards.Add(new Hazard{Id=_nextId++,Type=HazType.Pickup,Lane=lane,T=t,At=at,Dist=(float)(at-Distance),Tag=tag,Lit=Blackout});
        }
        // Additional trails use no random numbers and never invoke the power-up dealer.
        void GoldTrail(){
            while(Plan.Kin.Dist(nextGold)-Distance<=ViewAhead){
                double t=nextGold;nextGold+=.26;
                if(Plan.Stage!=null&&Plan.Kin.Dist(t)>=Plan.Stage.Metres-2)return;
                while(goldPick<Plan.Pickups.Count&&Plan.Pickups[goldPick].T<t-.20)goldPick++;
                while(goldRow<Plan.Rows.Count&&Plan.Rows[goldRow].T<t-.48)goldRow++;
                if(goldPick<Plan.Pickups.Count&&Plan.Pickups[goldPick].T<t+.20){
                    goldLane=Plan.Pickups[goldPick].Lane;continue;
                }
                if(goldRow<Plan.Rows.Count&&Plan.Rows[goldRow].T<t+.62){
                    var row=Plan.Rows[goldRow];
                    if(row.AllLanes)continue;
                    if(row.Row.Lanes[goldLane].HasValue){
                        goldLane=!row.Row.Lanes[1].HasValue?1:!row.Row.Lanes[0].HasValue?0:2;
                        if(row.Row.Lanes[goldLane].HasValue)continue;
                    }
                }
                if(OnDeck(Plan.Kin.Dist(t),goldLane)){
                    // Leave a lower line leading around the buses.
                    if(goldRow<Plan.Rows.Count&&Plan.Rows[goldRow].T<t+.65&&Plan.Rows[goldRow].Row.Lanes[1].HasValue)continue;
                    goldLane=1;
                }
                Gold(t,goldLane,"trail");
            }
        }
    }
}
