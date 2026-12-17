using System;
namespace MomNext.Core
{
    // Stable save order. Keep the legacy Omar identifier for Fahd and his guard perk.
    public enum Hero { Boy, Sami, Zaid, Laith, Karam, Omar, Rami, Yazan, Girl, Lulu, Noor, Salma, Dana, Mira, Jana, Tala }
    public static class Heroes
    {
        public static readonly string[] Ar = {"النشمي","سامي","زيد","ليث","كرم","فهد","رامي","يزن","النشمية","لولو","نور","سلمى","دانا","ميرا","جنى","تالا"};
        // UI names only. The enum order is also used by saves and FBX lookups.
        public static readonly string[] En = {"Max","Oliver","Leo","Finn","Blake","Oscar","Riley","Felix","Mia","Lily","Chloe","Ruby","Skylar","Grace","Zoe","Ivy"};
        public static string DisplayName(Hero hero, bool arabic) => (arabic ? Ar : En)[(int)hero];
        public static readonly string[] PerkAr = {"متوازن","يجمع من المسرب المجاور","بداية أسرع ٧٪","قفزة أعلى ١٨٪","تبديل المسرب بوقت أقل ٢٠٪","يحميك من أول عائق","بساط أطول ٢٥٪","عملات إضافية ١٥٪","متوازنة","قفز وانزلاق أطول ٢٠٪","تحذير أبكر بنصف ثانية","ضرر أقل ٣٠٪","حماية وقت المطر","نجاة أخيرة مرة واحدة","نقاط مضاعفة لتفادي الرمية","قفزة ثانية كل ١٥ ثانية"};
        public static readonly string[] PerkEn = {"Balanced","Collect adjacent coins","+7% starting speed","+18% jump height","20% shorter lane change","Block first obstacle","+25% carpet time","+15% coins","Balanced","+20% jump and slide time","0.5s earlier warning","30% less damage","Rain protection","One last escape","Double throw dodge score","Air jump every 15s"};
        public static readonly int[] Metres={0,0,1000,2500,4500,7500,11000,16000};
        public static readonly int[] Cost={0,0,800,1200,1600,2200,2800,3500};
        public static readonly int[] Ads={0,0,3,4,5,6,7,8};
        public static float SpeedFactor(Hero h) => h == Hero.Zaid ? 1.07f : 1f;
        public static int CoinYield(Hero h,int n) => 1 + (h == Hero.Yazan ? n*3/20 - (n-1)*3/20 : 0);
    }
    [Serializable]
    public sealed class HeroSave
    {
        public int owned=771, metres, selected;
        public int[] views=new int[16];
        public bool Has(int i) => i>=0 && i<16 && (owned & (1<<i))!=0;
        public void Record(int m) {
            metres=(int)Math.Min(int.MaxValue,(long)Math.Max(0,metres)+Math.Max(0,m));
            for(int i=0;i<16;i++)if(metres>=Heroes.Metres[i%8]) owned |= 1<<i;
        }
        public bool Buy(int i,ref int wallet) {
            if(i<0||i>=16||Has(i)||wallet<Heroes.Cost[i%8]) return false;
            wallet-=Heroes.Cost[i%8]; owned|=1<<i;return true;
        }
        public void CreditRewardedView(int i) {
            if(i<0||i>=16||Has(i))return;
            if(++views[i]>=Heroes.Ads[i%8])owned|=1<<i;
        }
    }
}
