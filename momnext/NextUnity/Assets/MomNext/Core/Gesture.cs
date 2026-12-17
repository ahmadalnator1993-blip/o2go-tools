using System;
namespace MomNext.Core
{
    // Resolve both motion samples and the last sample on release. Never emit twice.
    public sealed class Gesture
    {
        float x,y,time,threshold;
        int finger;
        public bool Tracking {get;private set;}
        public bool Owns(int id) => Tracking && id==finger;
        public void Reset() => Tracking=false;
        public void Begin(int id,float px,float py,float now,float min){
            if(Tracking)return;
            x=px;y=py;time=now;threshold=Math.Max(1,min);finger=id;Tracking=true;
        }
        public Act Sample(int id,float px,float py,float now,float width,bool release){
            if(!Owns(id))return Act.None;
            float dx=px-x,dy=py-y;
            if(Math.Max(Math.Abs(dx),Math.Abs(dy))>=threshold){
                Reset();
                return Math.Abs(dx)>Math.Abs(dy)?(dx>0?Act.Right:Act.Left):(dy>0?Act.Jump:Act.Slide);
            }
            if(!release)return Act.None;
            Reset();
            if(now-time>.32f || dx*dx+dy*dy>threshold*threshold*.36f)return Act.None;
            return x<width*.5f?Act.Left:Act.Right;
        }
    }
}
