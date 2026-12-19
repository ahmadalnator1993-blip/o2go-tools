using System.Collections.Generic;

namespace MomNext.Core
{
    /// Round v4 feel (Feel.cs, Runtime/HaraGame.Feel2.cs): the slippery rain, the dark street, the ghost hand of the first run,
    /// the slow-motion replay, today's free chance and performance mode, in all five languages (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> FE5 = new Dictionary<string, string[]>
        {
            // 41: the weather that changes play
            { "feel_rain_slip", new[] { "الأرض بتزحلق! اللفّة بالشتا أتقل", "Slippery! Lane changes slide in the rain", "¡Resbala! Con lluvia los cambios de carril patinan", "Ça glisse ! Sous la pluie, on dérape en changeant de voie", "Kaygan! Yağmurda şerit değiştirirken kayıyorsun" } },
            { "feel_night", new[] { "الدنيا عتمت! عينك عالضو قدّامك", "It's getting dark! Eyes on the lights ahead", "¡Se hace de noche! Mira las luces de delante", "Il fait nuit ! Regarde les lumières devant", "Hava karardı! Gözün öndeki ışıklarda olsun" } },
            // 46: the ghost hand of the first run
            { "feel_coach_left", new[] { "اسحب شمال!", "Swipe left!", "¡Desliza a la izquierda!", "Glisse à gauche !", "Sola kaydır!" } },
            { "feel_coach_right", new[] { "اسحب يمين!", "Swipe right!", "¡Desliza a la derecha!", "Glisse à droite !", "Sağa kaydır!" } },
            { "feel_coach_jump", new[] { "اسحب لفوق ونُطّ!", "Swipe up to jump!", "¡Desliza arriba para saltar!", "Glisse vers le haut pour sauter !", "Zıplamak için yukarı kaydır!" } },
            { "feel_coach_slide", new[] { "اسحب لتحت ووَطّي!", "Swipe down to duck!", "¡Desliza abajo para agacharte!", "Glisse vers le bas pour te baisser !", "Eğilmek için aşağı kaydır!" } },
            { "feel_coach_done", new[] { "يا سلام! هيك بتهرب من أمك", "That's it! That's how you get away from Mom", "¡Eso es! Así se escapa de mamá", "C'est ça ! Voilà comment on échappe à maman", "İşte bu! Anneden böyle kaçılır" } },
            { "feel_coach_again", new[] { "بالجولة الجاي الإيد رح تعلّمك وانت بتلعب", "Next run, the hand will coach you as you play", "En la próxima partida, la mano te guiará mientras juegas", "À la prochaine course, la main te guidera en jouant", "Sonraki koşuda el sana oynarken öğretecek" } },
            { "feel_coach_row", new[] { "تعلّم وانت بتلعب", "Learn as you play", "Aprende jugando", "Apprendre en jouant", "Oynarken öğren" } },
            // 47: the slow-motion replay of the knock
            { "feel_replay", new[] { "إعادة بالبطيء", "Slow-mo replay", "Repetición a cámara lenta", "Ralenti", "Ağır çekim tekrar" } },
            { "feel_replay_what", new[] { "شوف شو وقّعك!", "See what got you!", "¡Mira qué te pilló!", "Regarde ce qui t'a eu !", "Bak seni ne yakaladı!" } },
            { "feel_replay_by", new[] { "وقّعك: {0}", "You hit: {0}", "Chocaste con: {0}", "Tu as heurté : {0}", "Çarptığın: {0}" } },
            { "feel_replay_skip", new[] { "اكبس عشان تكمّل", "Tap to go on", "Toca para seguir", "Touche pour continuer", "Devam için dokun" } },
            // 48: today's free chance
            { "feel_daily_free", new[] { "فرصة اليوم ببلاش!", "Today's free chance!", "¡Oportunidad gratis de hoy!", "Chance gratuite du jour !", "Bugünün bedava şansı!" } },
            { "feel_daily_used", new[] { "أخدت فرصة اليوم. بكرا في وحدة جديدة", "Today's free chance is used. A new one tomorrow", "Ya usaste la de hoy. Mañana hay otra", "Chance du jour utilisée. Une nouvelle demain", "Bugünün şansı kullanıldı. Yarın yenisi var" } },
            // 45: weak phones
            { "feel_perf", new[] { "وضع الأداء", "Performance mode", "Modo rendimiento", "Mode performance", "Performans modu" } },
            { "feel_perf_sub", new[] { "للموبايلات الضعيفة: أخف وأنعم", "For weaker phones: lighter and smoother", "Para móviles modestos: más ligero y fluido", "Pour les petits téléphones : plus léger et fluide", "Zayıf telefonlar için: daha hafif ve akıcı" } },
            { "feel_perf_auto", new[] { "الموبايل تعبان شوي، شغّلنا وضع الأداء", "Your phone was struggling, so we switched on performance mode", "Tu móvil iba justo: activamos el modo rendimiento", "Ton téléphone peinait : mode performance activé", "Telefonun zorlanıyordu, performans modunu açtık" } },
        };
    }
}
