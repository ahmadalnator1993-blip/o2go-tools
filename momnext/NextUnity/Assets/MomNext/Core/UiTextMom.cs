using System.Collections.Generic;

namespace MomNext.Core
{
    /// Play as Mom: the slipper button, its first-time lesson and the throw's results, in all five languages:
    /// Arabic, English, Spanish, French, Turkish (the order of Lang). The player is Mom, so the Arabic speaks to her
    /// in the feminine, like the chase_* lines.
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> MO5 = new Dictionary<string, string[]>
        {
            // the big button and the reticle over the kid
            { "mom_throw_btn", new[] { "ارمي!", "Throw!", "¡Lanza!", "Lance !", "At!" } },
            { "mom_far", new[] { "بعيد!", "Too far!", "¡Muy lejos!", "Trop loin !", "Çok uzak!" } },
            { "mom_too_far", new[] { "بعيد كثير! قرّبي عليه", "Too far! Get closer to him", "¡Muy lejos! Acércate más", "Trop loin ! Rapproche-toi", "Çok uzak! Biraz daha yaklaş" } },
            { "mom_empty", new[] { "استني، الشبشب راجع...", "Wait, the slipper is coming back...", "Espera, la chancla está volviendo...", "Attends, la tong revient...", "Bekle, terlik geri geliyor..." } },
            { "mom_idle", new[] { "يلا ارمي الشبشب!", "Go on, throw the slipper!", "¡Venga, lanza la chancla!", "Allez, lance la tong !", "Hadi, terliği at!" } },
            // what a throw did
            { "mom_perfect", new[] { "طاخ! بالنص تمامًا!", "Whack! Dead centre!", "¡Zas! ¡En todo el centro!", "Bam ! En plein dans le mille !", "Şak! Tam on ikiden!" } },
            { "mom_hit", new[] { "طاخ! الشبشب جابه", "Whack! The slipper got him", "¡Zas! La chancla le dio", "Bam ! La tong l’a eu", "Şak! Terlik ona denk geldi" } },
            { "mom_dodge", new[] { "زاغ منه وضحك عليكي!", "He sidestepped it and laughed!", "¡Lo esquivó y se rio!", "Il l’a esquivée en rigolant !", "Yana kaçtı ve güldü!" } },
            { "mom_short", new[] { "وقع الشبشب قبله! قرّبي أكثر", "It fell short! Get closer", "¡Se quedó corta! Acércate más", "Trop court ! Rapproche-toi", "Kısa kaldı! Biraz yaklaş" } },
            { "mom_double", new[] { "شبشبين مع بعض! ما في مهرب", "Two slippers at once! Nowhere to run", "¡Dos chanclas a la vez! No hay escape", "Deux tongs d’un coup ! Aucune issue", "Aynı anda iki terlik! Kaçış yok" } },
            // the first-time lesson (shown once, then saved)
            { "mom_tut_tap", new[] { "اكبسي هون عشان ترمي الشبشب!", "Tap here to throw the slipper!", "¡Toca aquí para lanzar la chancla!", "Touche ici pour lancer la tong !", "Terliği atmak için buraya dokun!" } },
            { "mom_tut_or", new[] { "أو اكبسي بأي مكان عاليمين", "Or tap anywhere on the right", "O toca en cualquier sitio a la derecha", "Ou touche n’importe où à droite", "Ya da sağda herhangi bir yere dokun" } },
            { "mom_tut_swipe", new[] { "اسحبي يمين ويسار عشان تصيري بمسربه", "Swipe left and right to get in his lane", "Desliza a izquierda y derecha para ponerte en su carril", "Glisse à gauche et à droite pour te mettre dans sa voie", "Onun şeridine geçmek için sağa sola kaydır" } },
            { "mom_tut_green", new[] { "هلّأ! ارمي ع الأخضر", "Now! Throw on green", "¡Ahora! Lanza en verde", "Maintenant ! Lance sur le vert", "Şimdi! Yeşildeyken at" } },
            { "mom_tut_hold", new[] { "طوّلي الكبسة: شبشبين مع بعض!", "Hold the button: two slippers at once!", "Mantén pulsado: ¡dos chanclas a la vez!", "Reste appuyée : deux tongs d’un coup !", "Basılı tut: aynı anda iki terlik!" } },
        };

        /// Every key of the Mom table, for the five-language test.
        public static IEnumerable<string> MomKeys => MO5.Keys;
    }
}
