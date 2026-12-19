using System.Collections.Generic;

namespace MomNext.Core
{
    /// The street's new things from runner study v3 (buses everywhere, oncoming minibuses, roof things, new movers), in all
    /// five languages: Arabic, English, Spanish, French, Turkish (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> ST5 = new Dictionary<string, string[]>
        {
            // the oncoming minibus: its name, and the cue when it honks before it drives into view
            { "haz_RoofThing", new[] { "إشي على سطح الباص", "Something on the bus roof", "Algo en el techo del bus", "Un truc sur le toit du bus", "Otobüs çatısında bir şey" } },
            { "haz_Minibus", new[] { "ميكروباص جاي بوجهك", "Oncoming minibus", "Microbús de frente", "Minibus en face", "Karşıdan gelen minibüs" } },
            { "street_minibus", new[] { "زامور! ميكروباص جاي، اطلع عالسيارات!", "Honk! A minibus is coming, get up on the cars!", "¡Pita! Viene un microbús, ¡súbete a los coches!", "Tût ! Un minibus arrive, monte sur les voitures !", "Korna! Minibüs geliyor, arabaların üstüne çık!" } },
            // the new movers of the introduction schedule (HaraGame shows "warn_" + the move when it comes)
            { "warn_roll", new[] { "جرّة غاز متدحرجة!", "Gas cylinder rolling!", "¡Bombona rodando!", "Bouteille de gaz qui roule !", "Tüp yuvarlanıyor!" } },
            { "warn_door", new[] { "باب التكسي انفتح!", "Taxi door opening!", "¡Se abre la puerta del taxi!", "La porte du taxi s’ouvre !", "Taksi kapısı açılıyor!" } },
            { "warn_slowcart", new[] { "العربانة بتبطّئ قدّامك!", "Cart slowing down ahead!", "¡El carro frena delante!", "La charrette ralentit devant !", "Öndeki araba yavaşlıyor!" } },
            // the ways up and the roofs
            { "street_bus_stairs", new[] { "درج لفوق الباص!", "Stairs up onto the bus!", "¡Escaleras al techo del bus!", "Un escalier vers le toit du bus !", "Otobüsün üstüne merdiven!" } },
            { "street_roof_hop", new[] { "نطّ من باص لباص!", "Jump from bus to bus!", "¡Salta de bus en bus!", "Saute de bus en bus !", "Otobüsten otobüse zıpla!" } },
            { "street_roof_thing", new[] { "دير بالك! في إشي عالسطح، نطّ!", "Watch out! Something on the roof, jump!", "¡Ojo! Algo en el techo, ¡salta!", "Attention ! Un truc sur le toit, saute !", "Dikkat! Çatıda bir şey var, zıpla!" } },
        };

        /// The street's new keys (runner study v3), for the coverage tests.
        public static IEnumerable<string> StreetKeys => ST5.Keys;
    }
}
