using System.Collections.Generic;

namespace MomNext.Core
{
    /// The rush study's popups (EndlessDirector.Rush.cs, HaraGame.Rush.cs): the close call, the slipper smash, the slipper
    /// dodge chain and the trick chain, in all five languages (Arabic, English, Spanish, French, Turkish). Short and loud.
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> RU5 = new Dictionary<string, string[]>
        {
            { "rush_close", new[] { "قربت!", "Close one!", "¡Uf, casi!", "Ouf, de peu !", "Az kalsın!" } },
            { "rush_smash", new[] { "طارت!", "Smashed!", "¡Volando!", "Envolé !", "Uçtu gitti!" } },
            { "rush_dodge_chain", new[] { "زوغان ×{0}", "Dodges x{0}", "Esquivas x{0}", "Esquives x{0}", "Kaçış x{0}" } },
            { "rush_trick_chain", new[] { "حركات ×{0}", "Tricks x{0}", "Trucos x{0}", "Figures x{0}", "Hareket x{0}" } },
        };
    }
}
