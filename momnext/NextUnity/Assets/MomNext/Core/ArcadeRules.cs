using System;
namespace MomNext.Core
{
    public enum Sprint { Free, TimeAttack, CoinRush, SlipperSurvival, Rooftops, Weekly }
    public sealed partial class EndlessDirector
    {
        public Sprint Mode;
        public int Pet,Level=1,Perfect,Rages,Hidden,Tricks,Postcards,RageAward,PetCoins;
        public int RageTicks{get;private set;}
        public bool Furious=>RageTicks>0;
        public bool Goal=>!Caught&&Mode!=Sprint.Free&&(Mode switch{
            Sprint.TimeAttack=>Distance>=620,
            Sprint.CoinRush=>PickedCoins>=30,
            Sprint.SlipperSurvival=>Ticks>=45*120,
            Sprint.Rooftops=>Distance>=450,
            _=>Distance>=850});
        public bool Timeout=>!Goal&&Mode!=Sprint.Free&&Ticks>=120*(Mode==Sprint.TimeAttack?54:Mode==Sprint.CoinRush?60:90);
        public int Rank=>Math.Min(5,Combo/5);
        int cooldown,firstCoin,lastMove=-100,lastSkill=-200,throwAt,nextPet,previousLane;
        Act recent;
        public static EndlessDirector Challenge(Sprint mode,uint seed,Hero hero){
            var e=mode==Sprint.Rooftops?ForStage(Campaign.Stages[17],hero):new EndlessDirector(seed,false,hero);
            if(mode==Sprint.SlipperSurvival){
                var course=new MapStage(29,"وابل الشباشب|Slipper survival|Pluie|Terlik|Chanclas;tbttJtSt;FF7B5E;1;None;Straight;mom");
                var plan=new EndlessPlanner(seed,0,1,false,false){Stage=course};
                course.Layout(plan,false);e=new EndlessDirector(plan,false){Runner={HeroId=hero}};
            }
            e.Mode=mode;
            if(mode==Sprint.SlipperSurvival)e.Anger=100;
            return e;
        }
        void RecordMove(Act move){
            recent=move;previousLane=Runner.Lane;lastMove=Ticks;
        }
        void RageStep(){
            if(cooldown>0)cooldown--;
            if(Caught){RageTicks=0;return;}
            if(Furious){
                if(--RageTicks==0){
                    RageAward=4*Math.Max(0,Coins-firstCoin);
                    Coins+=RageAward;Anger=12;Rages++;cooldown=120*22;Fire("rage_win:"+RageAward);
                }
            }else if(cooldown==0&&(Anger>=100||Mode==Sprint.SlipperSurvival)){
                RageTicks=1800;firstCoin=Coins;RageAward=0;throwAt=Ticks;Fire("rage_start");
            }
            if(!Furious&&Mode!=Sprint.SlipperSurvival)return;
            if(Ticks<throwAt)return;
            // Swap an existing blocked lane, preserving the safe path and the row arrival time.
            Hazard best=null;
            foreach(var h in Hazards){
                if(h.Resolved||h.AllLanes||h.T<Clock+1.25||h.T>Clock+3.7)continue;
                if(h.Type!=HazType.Wall&&h.Type!=HazType.Melon&&h.Type!=HazType.Stall&&h.Type!=HazType.Crowd&&h.Type!=HazType.Cat)continue;
                bool busy=false;
                foreach(var other in Hazards)
                    if(other!=h&&other.Type==HazType.Throw&&Math.Abs(h.T-other.T)<1.24){busy=true;break;}
                if(!busy&&(best==null||best.T>h.T))best=h;
            }
            if(best==null){throwAt=Ticks+18;return;}
            best.Type=HazType.Throw;best.Warn=1.2f;best.Tag="rage";best.Id=_nextId++;
            throwAt=(int)(120*best.T)+80;
        }
        void SkillBonus(Hazard h,bool inLane){
            if(lastMove<=lastSkill||Ticks-lastMove>34||Ticks-lastSkill<48)return;
            bool side=(recent==Act.Left||recent==Act.Right)&&previousLane==h.Lane&&!inLane;
            bool vault=inLane&&recent==Act.Jump&&Moves.Jump(h.Type)&&Runner.FeetY>=RunRules.BoxClear;
            bool duck=inLane&&recent==Act.Slide&&Moves.Slide(h.Type)&&Runner.HeadY<=RunRules.RugClear;
            if(!side&&!vault&&!duck)return;
            lastSkill=Ticks;Trick();Perfect++;Score+=40+Level*2;Coins+=2;Fire("precision");
            if(vault){Tricks++;Fire("vault");}
            if(duck&&(h.Type==HazType.Rug||h.Type==HazType.Laundry)){
                Hidden++;Gap=Math.Min(RunRules.MaxGap,Gap+3);Fire("hide");
            }
        }
        bool PetGrab(Hazard h){
            if(Pet!=1||Ticks<nextPet||Math.Abs(Runner.Lane-h.Lane)!=1)return false;
            nextPet=Ticks+360;PetCoins++;Fire("pet_coin");return true;
        }
    }

    [Serializable] public sealed class Passport
    {
        public int version=1,season=-1,points,paid,week=-1,weekBest,pet,owned=1,trial,styleTrial,seasonWins;
        public int[] xp=new int[16],records=new int[6];
        public int album,totalRuns,perfect,rages,pranks,hide,tricks;
        public void Repair(){
            if(xp==null||xp.Length!=16)Array.Resize(ref xp,16);
            if(records==null||records.Length!=6)Array.Resize(ref records,6);
            if(pet<0||pet>5||(owned&(1<<pet))==0)pet=0;
            if(trial<0||trial>5)trial=0;
            paid=Math.Max(0,Math.Min(30,paid));points=Math.Max(0,Math.Min(3000,points));
        }
        public void ResetCalendar(int month,int utcDay){
            if(month>season){points=paid=seasonWins=0;season=month;}
            if(utcDay/7>week){week=utcDay/7;weekBest=0;}
        }
        public int HeroLevel(int hero)=>Math.Min(10,1+Math.Max(0,xp[hero])/400);
        public int Tier=>Math.Min(30,points/100);
        public int Cards{get{int n=0;for(int i=0;i<30;i++)n+=(album>>i)&1;return n;}}
        public int NextTierXp=>Tier>=30?0:100-points%100;
        public int PendingCoins{
            get{
                int steps=Math.Max(0,Tier-paid);
                return steps==0?0:steps*35+(Tier/5-paid/5)*115;
            }
        }
        public int Claim(){
            int reward=PendingCoins;if(paid<Tier)paid=Tier;
            return reward;
        }
        public int Report(EndlessDirector e,int hero,int stage){
            totalRuns++;int metres=Math.Max(0,e.DistanceMetres);
            int gain=Math.Min(220,metres/10+e.Perfect*2+(e.Won||e.Goal?30:0));
            int before=HeroLevel(hero);xp[hero]=Math.Min(3600,xp[hero]+gain);
            points=Math.Min(3000,points+gain);perfect+=e.Perfect;rages+=e.Rages;pranks+=e.Mischief;hide+=e.Hidden;tricks+=e.Tricks;
            int slot=(int)e.Mode;
            int metric=e.Mode==Sprint.CoinRush?e.PickedCoins:e.Mode==Sprint.SlipperSurvival?e.Score:metres;
            records[slot]=Math.Max(records[slot],metric);
            if(e.Mode==Sprint.Weekly)weekBest=Math.Max(weekBest,metres);
            if(e.Goal||e.Won)seasonWins++;
            int reward=50*(HeroLevel(hero)-before);
            if(stage>0&&stage<=30&&e.Won&&e.Postcards>0&&(album&(1<<(stage-1)))==0){
                album|=1<<(stage-1);reward+=Cards%6==0?200:35;
            }
            if(totalRuns>=2)owned|=2;if(perfect>=5)owned|=4;if(Cards>=3)owned|=8;
            if(tricks>=12)owned|=16;if(rages>0)owned|=32;
            return reward;
        }
        public bool Equip(int n){
            if(n<0||n>5||(owned&(1<<n))==0)return false;
            pet=n;return true;
        }
    }
}

