using System;
namespace MomNext.Core
{
    public static class Balance
    {
        public static readonly int[] Cost={0,650,1000,1800,2500,1400,3800,5200};
        public static readonly int[] Duration={0,18,16,19,22,20,15,25};
        public static readonly string[] Models={"","ride_bike","ride_scooter","ride_escooter","ride_roller","ride_skate","ride_cart","ride_escooter"};
        public static readonly int[] SignIn={50,0,100,0,150,0,300};
        public static readonly int[] Targets={3,35,600,5000,120,10000};
        public static readonly int[] Payouts={60,75,90,450,160,750};
        public const int Chest=150,DailyAd=75;
        public static int Length(int i)=>240+20*(i-1)+(i%6==0?15:0);
        public static int First(int i)=>40+i*10+(i%6==0?100:0);
    }
    [Serializable] public sealed class TourPass
    {
        public int version=1,day=-1,week=-1,signDay=-1,signIndex,trial,equipped,owned=1,prizes,style;
        public int runs,coins,metres,weekly,total,claims,shields,magnets,choice;
        public bool chest,extra;
        public int queuedGifts,tools;
        public static int ToolPrice(int id)=>id==0?120:id==1?200:450;
        public bool HasTool(int id)=>id>=0&&id<3&&(tools&(1<<id))!=0;
        public bool BuyTool(int id,ref int coins){
            if(id<0||id>2||HasTool(id)||coins<ToolPrice(id))return false;
            coins-=ToolPrice(id);tools|=1<<id;return true;
        }
        public static int ZoneCoins(int zone)=>zone==1?350:zone==2?600:zone==4?1200:0;
        public int TrialCount=> (trial>0?1:0)+queuedGifts;
        public static int Today()=> (int)(DateTime.UtcNow-new DateTime(2020,1,6)).TotalDays;
        public void Refresh(int utc){
            if(utc<=day)return;
            if(utc/7!=week){weekly=0;claims&=~8;week=utc/7;}
            runs=coins=metres=0;chest=extra=false;claims&=40;day=utc;
        }
        public int Sign(){
            if(signDay>=day)return -1;
            int n=signIndex;signDay=day;signIndex=(n+1)%7;
            if(n==1)magnets++;if(n==3)shields++;if(n==5){
                if(trial==0)trial=3;
                else queuedGifts++;
            }
            return Balance.SignIn[n];
        }
        public int Progress(int n)=>n switch{0=>runs,1=>coins,2=>metres,3=>weekly,4=>coins,_=>total};
        public bool Taken(int n)=>(claims&(1<<n))!=0;
        public int Claim(int n){
            if(n<0||n>=6||Taken(n)||(n==4&&!extra)||Progress(n)<Balance.Targets[n])return 0;
            claims|=1<<n;return Balance.Payouts[n];
        }
        public void Record(int dist,int picked){
            if(dist<1)return;
            runs++;coins+=Math.Max(0,picked);metres+=dist;weekly+=dist;
            total=(int)Math.Min(int.MaxValue,(long)total+dist);
        }
        public bool Earn(int zone,MapSave book){
            if(zone<0||zone>4||book.District(zone)!=18||(prizes&(1<<zone))!=0)return false;
            prizes|=1<<zone;
            return true;
        }
        public bool Has(int ride)=>ride>=0&&ride<8&&(owned&(1<<ride))!=0;
        public bool Equip(int ride,ref int wallet){
            if(ride<0||ride>=8)return false;
            if(!Has(ride)){
                int cost=Balance.Cost[ride];if(cost<=0||cost>wallet)return false;
                wallet-=cost;owned|=1<<ride;
            }
            equipped=ride;return true;
        }
        public int TakeRide(){
            int n=trial>0&&trial<8?trial:Has(equipped)?equipped:0;
            if(queuedGifts>0){trial=3;queuedGifts--;}
            else trial=0;
            return n;
        }
    }
}
