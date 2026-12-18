using System;
namespace MomNext.Core
{
    // A run along the roofs of two market minibuses, or a wide terraced street.
    // One profile drives the scenery, target heights, landing markers and pickups.
    public sealed class MarketRoute
    {
        public readonly int Lane,Style;
        public readonly double Start,Top,Down,End,Leap;
        public readonly float Height;
        public readonly bool Stairs;
        public bool Bus=>Lane>=0;
        public const float HalfGap=1.12f;
        MarketRoute(EndlessPlanner plan,Section s,int variant,bool bus){
            Style=variant%3;
            Lane=bus?((variant&1)==0?2:0):-1;
            Stairs=bus?Style!=2:Style!=1;
            Height=bus?1.64f:Style==0?3.25f:2.65f;
            Start=s.M0+(s.Index==0?7:4);
            End=bus?Math.Min(s.M1-5,Start+Math.Min(58,plan.Kin.Speed(s.T0)*3.18)):s.M1-5;
            if(bus)foreach(var row in plan.Rows){
                if(row.M>=End+3)break;
                if(row.AllLanes&&row.M>Start-2){End=Math.Min(End,row.M-3);break;}
            }
            double ramp=bus?Math.Min(10,(End-Start)*.213):(End-Start)*.35;
            Top=Start+ramp;Down=End-ramp;
            if(!bus)return;
            // Offer an optional airborne line only when it has a clear takeoff and landing.
            double best=double.MaxValue;
            for(double t=s.T0+.75;t<s.T1;t+=.05){
                double m=plan.Kin.Dist(t);
                if(m<Top+4.2||m>Down-4.2)continue;
                double cost=Math.Abs(m-(Top+Down)*.5);
                if(cost>=best)continue;
                bool free=true;
                foreach(var row in plan.Rows){
                    if(row.T>t+.83)break;
                    if(row.T>t-.83&&(row.AllLanes||row.Row.Lanes[Lane].HasValue)){free=false;break;}
                }
                if(free){Leap=t;best=cost;}
            }
        }
        public static MarketRoute Build(EndlessPlanner plan,Section s){
            if(s.M1-s.M0<43||s.Kind==SectionKind.Rooftop||s.Kind==SectionKind.Restaurant||s.Kind==SectionKind.Clothesline)return null;
            int variant=(int)(plan.Seed%6)+s.Index*5;
            bool bus=s.Index==0||s.Kind==SectionKind.Courtyard||s.Index%3==0;
            var p=new MarketRoute(plan,s,variant,bus);
            return p.Bus&&p.End-p.Start<21?null:p;
        }
        public float Rise(double m){
            if(m<=Start||m>=End)return 0;
            if(m<Top)return Height*(float)((m-Start)/(Top-Start));
            if(m>Down)return Height*(float)((End-m)/(End-Down));
            return Height;
        }
        public float Floor(double m,float x){
            if(!Bus)return Rise(m);
            float blend=Math.Max(0,Math.Min(1,(1.65f-Math.Abs(x-RunRules.LaneX(Lane)))/1.35f));
            return Rise(m)*blend*blend*(3-2*blend);
        }
    }

    public sealed partial class EndlessDirector
    {
        int builtRoutes,bonusRoute;
        public int RoofChains,RoofCoins;
        void PrepareMarkets(){
            while(builtRoutes<Plan.Sections.Count){
                var s=Plan.Sections[builtRoutes++];
                if(!PlayingMom)s.Route=MarketRoute.Build(Plan,s);
            }
            while(bonusRoute<builtRoutes&&Plan.Sections[bonusRoute].M0<Distance+ViewAhead){
                var p=Plan.Sections[bonusRoute++].Route;
                if(p==null||!p.Bus)continue;
                for(double m=p.Start+1.1;m<p.End-.65;m+=2.55){
                    double t=TimeAt(m);
                    if(p.Leap>0&&Math.Abs(t-p.Leap)<.42)continue;
                    bool clear=true;
                    foreach(var row in Plan.Rows){
                        if(row.T>t+.62)break;
                        if(row.T>t-.44&&row.Row.Lanes[p.Lane].HasValue){clear=false;break;}
                    }
                    if(clear)foreach(var coin in Plan.Pickups){
                        if(coin.T>t+.16)break;
                        if(coin.T>t-.16&&coin.Lane==p.Lane){clear=false;break;}
                    }
                    if(clear)Gold(t,p.Lane,"upper");
                }
                if(p.Leap<=0)continue;
                if(bonusRoute==1&&p.Leap<2.72&&Plan.Stage!=null){
                    var at=Plan.Kin.Dist(p.Leap);
                    Hazards.Add(new Hazard{Id=_nextId++,Type=HazType.Box,Tag="roofstep",Skin=1,Lane=p.Lane,T=p.Leap,At=at,Dist=(float)(at-Distance),Lit=Blackout});
                }
                Gold(p.Leap-.17,p.Lane,"launch");
                Gold(p.Leap,p.Lane,"crest");
                Gold(p.Leap+.17,p.Lane,"land");

            }
        }
        double TimeAt(double m){
            var k=Plan.Kin;
            if(k.A<=0)return m/k.V0;
            if(m>k.Dist(k.CapT))return k.CapT+(m-k.Dist(k.CapT))/RunRules.MaxSpeed;
            return 2*m/(k.V0+Math.Sqrt(k.V0*k.V0+2*k.A*m));
        }
        public float FloorAt(double m,float x){
            for(int i=Plan.Sections.Count-1;i>=0;i--){
                var s=Plan.Sections[i];if(s.M0>m)continue;
                return s.Route!=null?s.Route.Floor(m,x):s.VisualHeight(m);
            }
            return 0;
        }
        public float FloorFor(Hazard h){
            if(h.AllLanes)return FloorAt(h.At,0);
            return FloorAt(h.At,RunRules.LaneX(h.Lane));
        }
        public bool OnDeck(double m,int lane){
            for(int i=Plan.Sections.Count-1;i>=0;i--){
                var s=Plan.Sections[i];if(s.M0>m)continue;
                var route=s.Route;
                return route!=null&&route.Lane==lane&&m>route.Start&&m<route.End;
            }
            return false;
        }
        int chain;
        void CollectRoof(Hazard h,bool inLane){
            bool on=inLane&&Math.Abs(Runner.X-RunRules.LaneX(h.Lane))<.76f;
            if(h.Tag=="upper"){
                if(on){Coins+=2;PickedCoins++;RoofCoins++;Fire("coin");}
                return;
            }
            if(h.Tag=="launch")chain=0;
            if(!on||Runner.FeetY<(h.Tag=="crest"?.91f:.38f)){chain=0;return;}
            Coins+=2;PickedCoins++;RoofCoins++;Fire("coin");
            if(h.Tag=="launch")chain=1;
            else if(h.Tag=="crest")chain=chain==1?2:0;
            else if(chain==2){chain=0;RoofChains++;Trick();Coins+=9;Score+=120;Fire("roof_chain");}
        }
    }
}

