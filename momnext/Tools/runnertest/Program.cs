using MomNext.Core;
using System;

// Offline design probes. No player telemetry or changes to real saves.
class Study
{
    static void Main(string[] args){
        if(args.Length>0&&args[0]=="timing"){Timing();return;}
        Console.WriteLine("policy,runs,wins,clean_wins,postcards,mean_gold,hits,counters,smashes,three_tricks,perfect_flights");
        foreach(string policy in new[]{"still","reply","early","late","line","hop"}){
            int runs=0,wins=0,clean=0,cards=0,gold=0,hits=0,counters=0,smashes=0,links=0,perfect=0;
            foreach(Hero hero in Enum.GetValues(typeof(Hero)))
            foreach(bool hard in new[]{false,true})
            foreach(var stage in Campaign.Stages){
                bool flight=policy=="line"||policy=="hop";
                if(flight&&stage.Id%2!=0)continue;
                var e=EndlessDirector.ForStage(stage,hero,hard);
                e.PowersOn=false;
                int row=0;
                while(!e.Finished&&e.Clock<(flight?6.9:120)){
                    if(flight){
                        if(e.Ticks==336||policy=="hop"&&e.Ticks==484)e.Input(Act.Jump);
                    }else if(policy=="reply"&&e.Ticks%4==0){
                        foreach(var h in e.Hazards){
                            if(h.Resolved||h.Type!=HazType.Throw||h.Lane!=1)continue;
                            double dt=h.T-e.Clock;
                            if(dt<.23&&dt>.19){e.Input(Act.Slide);break;}
                        }
                    }else if((policy=="early"||policy=="late")&&row<e.Plan.Rows.Count){
                        var r=e.Plan.Rows[row];
                        if(r.T-e.Clock<(r.AllLanes?.27:policy=="late"?.22:.82)){
                            if(r.AllLanes)e.Input(Moves.Jump(r.Row.Lanes[1].Value)?Act.Jump:Act.Slide);
                            else{
                                int lane=e.Plan.Pickups[row*3].Lane;
                                if(lane!=e.Runner.Lane)e.Input(lane>e.Runner.Lane?Act.Right:Act.Left);
                            }
                            row++;
                        }
                    }
                    e.Step();
                    foreach(var ev in e.Events)if(ev.StartsWith("smash:"))smashes++;
                    e.Events.Clear();
                }
                runs++;gold+=e.Coins;hits+=e.Hits;cards+=e.Postcards;
                if(e.Won){wins++;if(e.Hits==0)clean++;}
                if(e.SkyCoins==15)perfect++;
#if !BASELINE
                counters+=e.Counters;if(e.BestStyle>=3)links++;
#endif
            }
            Console.WriteLine(FormattableString.Invariant($"{policy},{runs},{wins},{clean},{cards},{(double)gold/runs:F2},{hits},{counters},{smashes},{links},{perfect}"));
        }
    }

    static void Timing(){
        Console.WriteLine("offset_ticks,hop15_of_480,reply_of_960");
        foreach(int offset in new[]{-30,-24,-18,-12,-6,0,6,12,18,24,30}){
            int perfect=0,reply=0;
            foreach(Hero hero in Enum.GetValues(typeof(Hero)))
            foreach(bool hard in new[]{false,true})
            foreach(var stage in Campaign.Stages){
                var e=EndlessDirector.ForStage(stage,hero,hard);e.PowersOn=false;
                e.Hazards.Add(new Hazard{Id=9000,Type=HazType.Throw,Lane=1,T=1,At=e.Plan.Kin.Dist(1),Warn=.9f});
                while(e.Ticks<121){
                    if(e.Ticks==99+offset)e.Input(Act.Slide);
                    e.Step();
                }
#if !BASELINE
                reply+=e.Counters;
#endif
                if(stage.Id%2!=0)continue;
                while(!e.Finished&&e.Ticks<828){
                    if(e.Ticks==336||e.Ticks==484+offset)e.Input(Act.Jump);
                    e.Step();
                }
                if(e.SkyCoins==15)perfect++;
            }
            Console.WriteLine($"{offset},{perfect},{reply}");
        }
    }
}
