// Round v4 feel (fifty-list 41): the rain's grip on the kid's shoes, set on the runner every tick (Feel.cs RainGrip).
namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        /// Off for the test bots' old measures that predate the slippery street; on in play.
        public bool RainSlipOn = true;

        /// How much the kid slips this tick: rain without Dana's rain boots, or nothing.
        float FeelSlip() => RainSlipOn ? RainGrip.SlipFor(Rain, Mods.PuddleImmune) : 0f;
    }
}
