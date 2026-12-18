using System;
namespace MomNext.Core
{
    public static class ChaseBeat
    {
        public static float Flight(float warning)=>Math.Min(.78f,Math.Max(.12f,warning*.64f));
        public static float Progress(float remaining,float warning)=>Math.Max(0,Math.Min(1,1-remaining/Flight(warning)));
        public static float Audience(float metres){
            float x=Math.Max(0,Math.Min(1,Math.Min((14-metres)/6,(metres+6)/5)));
            return x*x*(3-2*x);
        }
        public static float JumpPhase(RunnerSim r){
            if(!r.Airborne)return 0;
            float t=r.JumpT/(RunRules.JumpTime*(r.HeroId==Hero.Lulu?1.2f:1f));
            if(r.DropT>=0)t+=(1-t)*Math.Min(1,r.DropT/RunRules.FastDropTime);
            return Math.Max(0,Math.Min(1,t));
        }
        public static float CheckBack(float time){
            float x=Math.Max(0,Math.Min(1,Math.Min(time/.32f,(1.05f-time)/.38f)));
            return x*x*(3-2*x);
        }
    }
}
