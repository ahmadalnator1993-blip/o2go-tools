using UnityEngine;
namespace MomNext
{
    // Eight-bar loops for the five districts. A plucked double course, low strings and a hand drum.
    public static class CityMusic
    {
        const int Rate=22050;
        static readonly string[] Lines={
            "0.234.2.04.5.42.0.234.574.2.10..",
            "0.14.31.0.15.43.5.74.31.41.0.0..",
            "7..54.2.3.4.5...7.9.75..4.2.0...",
            "0.024.4.5.457.7.7.754.2.3.210.0.",
            "007.540.023.454.007.579.754.320."};
        static readonly int[][] Modes={
            new[]{0,2,3,5,7,9,10},new[]{0,1,4,5,7,8,10},new[]{0,2,4,5,7,9,11},
            new[]{0,2,3,5,7,8,11},new[]{0,1,4,5,7,8,11}};
        static readonly int[] Drum={0,6,8,11,16,20,22,27,30};
        public static AudioClip Compose(int stage,bool hard){
            int area=(stage-1)/6;
            int step=Mathf.RoundToInt(Rate*15f/(103+area*7+stage%6+(hard?10:0)));
            var a=new float[128*step];
            var rng=new System.Random(91+stage);
            float F(int n)=>146.83f*Mathf.Pow(2,(Modes[area][n%7]+12*(n/7))/12f);
            void Strike(int tick,float hz,float gain,int type){
                int start=tick*step;
                int count=type==3?Rate/14:type==2?Rate/5:Rate/2;
                float phase=0;
                for(int j=0;j<count;j++){
                    float t=(float)j/Rate;
                    phase+=6.283185f*(hz+(type==2?112*Mathf.Exp(-43*t):0))/Rate;
                    float x=type==3?(float)rng.NextDouble()*2-1:Mathf.Sin(phase);
                    if(type==0)x+=.36f*Mathf.Sin(phase*2.004f)+.17f*Mathf.Sin(phase*3.01f);
                    x*=gain*Mathf.Min(1,j/38f)*Mathf.Exp(-t*(type==3?73:type==2?23:9))*Mathf.Min(1,(count-j)/200f);
                    a[(start+j)%a.Length]+=x;
                }
            }
            for(int i=0;i<128;i++){
                int k=i%32;
                if(k%4==2)Strike(i,0,.066f,3);
                if(System.Array.IndexOf(Drum,k)>=0)Strike(i,k%8==0?78:124,.29f,2);
                if(i%8==0)Strike(i,F(i%32<16?0:i%32<24?3:4)*.5f,.205f,1);
                char c=Lines[area][k];
                if(c=='.')continue;
                int note=c-'0'+(i/32==2?3:i/32==1&&k<16?2:0);
                Strike(i,F(note)*2,.246f,0);Strike(i+3,F(note)*2,.048f,0);
            }
            var clip=AudioClip.Create("District "+area,a.Length,1,Rate,false);
            clip.SetData(a,0);return clip;
        }
    }
}
