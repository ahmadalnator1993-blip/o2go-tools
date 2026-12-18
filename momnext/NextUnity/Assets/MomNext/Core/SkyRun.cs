using System;
namespace MomNext.Core
{
    public enum SkyRide { Street, Balloon, Line }
    public sealed partial class EndlessDirector
    {
        public SkyRide Flight {get;private set;}
        public int SkyCoins,Flights;
        public float Lift {get;private set;}
        public bool Aloft=>Flight!=SkyRide.Street;
        double gateTime=3.10,launch,dropAt=-1;
        int hinted,hintedHook=-1;
        int gateIndex,chainSky;
        float dropFrom;
        public bool Gripping=>Flight==SkyRide.Line&&dropAt<0&&!Runner.Airborne;
        public bool HoldingBalloons=>Flight==SkyRide.Balloon&&dropAt<0;
        public int FlightCoins=>chainSky;
        int hopHits;
        bool hintedHop;
        public const double FlightDuration=3.62; const double Duration=FlightDuration;
        static float Smooth(double progress){
            float x=(float)Math.Max(0,Math.Min(1,progress));
            return x*x*(3-2*x);
        }
        public static float SkyHeight(SkyRide ride,double elapsed){
            float peak=ride==SkyRide.Line?2.96f:4.15f;
            float rise=Smooth(elapsed/.68);
            float bend=(float)Math.Sin(Math.PI*elapsed/Duration);
            return (1.12f+(peak-1.12f)*rise+(ride==SkyRide.Line?-.38f:.42f)*bend)*Smooth((Duration-elapsed)/.71);
        }
        void SkyPath(double now,Act action){
            if(PlayingMom||Mode!=Sprint.Free)return;
            while(Plan.Kin.Dist(gateTime)-Distance<54){
                double start=gateTime;
                if(Plan.Stage!=null&&Plan.Kin.Dist(start+Duration)>Plan.Stage.Metres-3)break;
                bool rope=((gateIndex+(Plan.Stage?.Id??1))%2)==0;
                int lane=1;
                if(gateIndex>0){
                    foreach(var row in Plan.Rows){
                        if(row.T<start-.46)continue;
                        if(row.T>start+.33)break;
                        if(!row.AllLanes&&row.Row.Lanes[lane].HasValue)
                            lane=!row.Row.Lanes[0].HasValue?0:2;
                    }
                }
                var ride=rope?SkyRide.Line:SkyRide.Balloon;
                Gold(start,lane,rope?"line":"balloon");
                var hook=Hazards[Hazards.Count-1];hook.Skin=rope?501:500;
                hook.Span=(float)(Plan.Kin.Dist(start+Duration)-hook.At);
                for(int i=1;i<=15;i++){
                    double offset=.21*i;
                    int target=lane;
                    if(!rope&&i>=6&&i<=11)target=lane==1?(gateIndex%3==0?2:0):1;
                    int chapter=((Plan.Stage?.Id??1)-1)/6;
                    if(!rope&&lane==1&&chapter>0){
                        int direction=((chapter+gateIndex)%2==0?1:-1);
                        target=i<4?1:i<7?1+direction:i<10?1:i<13?1-direction:1;
                    }
                    bool arc=rope&&i>=5&&i<=7;
                    Gold(start+offset,target,arc?"lineArc":i==15?"skyEnd":"sky");
                    Hazards[Hazards.Count-1].Altitude=SkyHeight(ride,offset)+(arc?(i==6?1.31f:.77f):0);
                }
                gateIndex++;gateTime+=5.35+(gateIndex%3)*.48;
            }
            if(hinted<gateIndex&&!Aloft){
                foreach(var h in Hazards)if(h.Skin>=500&&!h.Resolved&&h.T-now<1.24){
                    if(h.Id!=hintedHook){hintedHook=h.Id;hinted++;Fire(h.Skin==500?"balloon_hint":"rope_hint");}
                    break;
                }
            }
            if(!Aloft)return;
            if(Gripping&&!hintedHop&&now-launch>.19){hintedHop=true;Fire("hop_hint");}
            if(dropAt<0&&now-launch>.16&&(action==Act.Slide||action==Act.Jump&&Flight==SkyRide.Balloon||Flight==SkyRide.Line&&(action==Act.Left||action==Act.Right))){
                dropAt=now;dropFrom=Lift;

            }
            Lift=dropAt<0?SkyHeight(Flight,now-launch):dropFrom*Smooth(1-(now-dropAt)/.42);
            if(Lift<=.001f){
                Lift=0;Flight=SkyRide.Street;Safety=Math.Max(Safety,.42f);Fire("sky_land");
            }
        }
        bool SkyPickup(Hazard h,bool inLane){
            if(h.Skin==500||h.Skin==501){
                if(!Aloft&&inLane&&Runner.FeetY>.44f&&!Runner.Sliding){
                    Flight=h.Skin==500?SkyRide.Balloon:SkyRide.Line;
                    launch=Clock;Lift=Runner.Y;dropAt=-1;Flights++;chainSky=0;hintedHop=false;hopHits=0;
                    Runner.JumpT=-1;Runner.Y=0;Fire(h.Tag);
                }
                return true;
            }
            if(h.Altitude<=0)return false;
            if(Aloft&&dropAt<0&&inLane&&Math.Abs(Lift+Runner.Y-h.Altitude)<.66f){
                if(h.Tag=="lineArc"&&++hopHits==3){LineHops++;Score+=100;Trick();Fire("regrip");}
                BestFlight=Math.Max(BestFlight,chainSky+1);
                if(chainSky==11)Trick();
                PickedCoins++;Coins+=2;SkyCoins++;chainSky++;Fire("coin");
                if(h.Tag=="skyEnd"&&chainSky==15){Score+=250;Coins+=12;Fire("sky_combo");}
            }
            return true;
        }
    }
}

