using System;
namespace MomNext.Core
{
    // Pure presentation math. Never increment the wallet during a reveal or replay.
    public static class ResultsDisplay
    {
        public static int Reveal(int total, float seconds, bool reduced)
        {
            if(reduced || seconds>=.72f) return total;
            if(seconds<=0) return 0;
            double left=1-seconds/.72;
            return (int)Math.Floor(total*(1-left*left*left));
        }
        public static string CopyLabel(Lang lang,uint seed,bool copied)
            => UiText.Format(copied?"copied_code":"copy_code",lang,ChallengeCode.Encode(seed));
    }
}
