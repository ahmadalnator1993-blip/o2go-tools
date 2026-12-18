using System;
namespace MomNext.Core
{
    public static class ChaseBeat
    {
        public static float Flight(float warning)=>Math.Min(.78f,Math.Max(.12f,warning*.64f));
        public static float Progress(float remaining,float warning)=>Math.Max(0,Math.Min(1,1-remaining/Flight(warning)));
        public static float CheckBack(float time){
            float x=Math.Max(0,Math.Min(1,Math.Min(time/.32f,(1.05f-time)/.38f)));
            return x*x*(3-2*x);
        }
    }
}
