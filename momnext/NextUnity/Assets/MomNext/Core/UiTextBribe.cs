using System.Collections.Generic;

namespace MomNext.Core
{
    /// Round v5 (rush2): the ka'ek tossed to Mom (EndlessDirector.Bribe.cs), the face chase bar and Mom's count to three at the
    /// start of a run. All five languages in one row (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> BR5 = new Dictionary<string, string[]>
        {
            // the ka'ek
            { "kaak_btn", new[] { "كعكة للماما", "Ka'ek for Mom", "Rosquilla para mamá", "Ka'ek pour maman", "Annene simit" } },
            { "kaak_take", new[] { "كعكة سخنة! {0}/3", "Warm ka'ek! {0}/3", "¡Rosquilla calentita! {0}/3", "Ka'ek tout chaud ! {0}/3", "Sıcak simit! {0}/3" } },
            { "kaak_full", new[] { "إيديك مليانين كعك! +{0}", "Your hands are full of ka'ek! +{0}", "¡Tienes las manos llenas de rosquillas! +{0}", "Les mains pleines de ka'ek ! +{0}", "Ellerin simit dolu! +{0}" } },
            { "kaak_tip", new[] { "اكبس عالكعكة وارميها للماما!", "Tap the ka'ek and toss it to Mom!", "¡Toca la rosquilla y lánzasela a mamá!", "Touche le ka'ek et lance-le à maman !", "Simite dokun, annene at!" } },
            { "kaak_quiet", new[] { "سكّتت الماما!", "Mom's busy munching!", "¡Mamá está ocupada comiendo!", "Maman est occupée à grignoter !", "Annem simitle oyalandı!" } },
            { "kaak_kid", new[] { "خدي يمّا، كعكة سخنة!", "Here Mom, a warm ka'ek!", "¡Toma, mamá, una rosquilla calentita!", "Tiens maman, un ka'ek tout chaud !", "Al anne, sıcak simit!" } },
            { "kaak_kid_girl", new[] { "خدي يمّا، كعكة سخنة!", "Here Mom, a warm ka'ek!", "¡Toma, mamá, una rosquilla calentita!", "Tiens maman, un ka'ek tout chaud !", "Al anne, sıcak simit!" } },
            { "kaak_mom", new[] { "مممم... طيبة! بس لا تفكّر إنك فلتت!", "Mmm... tasty! Don't think you got away!", "Mmm... ¡qué rica! ¡No creas que te escapaste!", "Mmm... délicieux ! Ne crois pas t’en tirer !", "Mmm... nefis! Kurtuldum sanma!" } },
            { "kaak_mom_girl", new[] { "مممم... طيبة! بس لا تفكّري إنك فلتّي!", "Mmm... tasty! Don't think you got away!", "Mmm... ¡qué rica! ¡No creas que te escapaste!", "Mmm... délicieux ! Ne crois pas t’en tirer !", "Mmm... nefis! Kurtuldum sanma!" } },
            { "mission_Kaak", new[] { "سكّت الماما بكعكة {0} مرات", "Bribe Mom with ka'ek {0} times", "Soborna a mamá con rosquillas {0} veces", "Soudoie maman avec du ka'ek {0} fois", "Annene {0} kez simit rüşveti ver" } },
            // Mom's count to three at the start of a run (a speech bubble over her)
            { "mom_count_1", new[] { "واحد...", "One...", "Uno...", "Un...", "Bir..." } },
            { "mom_count_2", new[] { "تنين...", "Two...", "Dos...", "Deux...", "İki..." } },
            { "mom_count_3", new[] { "تلاتة!", "Three!", "¡Tres!", "Trois !", "Üç!" } },
            { "mom_count_go", new[] { "اركض!", "Run!", "¡Corre!", "Cours !", "Koş!" } },
            { "mom_count_go_girl", new[] { "اركضي!", "Run!", "¡Corre!", "Cours !", "Koş!" } },
        };

        public static IEnumerable<string> BribeKeys => BR5.Keys;
    }
}
