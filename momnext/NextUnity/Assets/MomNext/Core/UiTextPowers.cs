using System.Collections.Generic;

namespace MomNext.Core
{
    /// Worker rush5's strings, in all five languages in one row each (Arabic, English, Spanish, French, Turkish): the spring
    /// sandals and the Eid balloons, the shop's upgrade times, the "metres to pass" line of the weekly board, the festive
    /// street and the lantern cart.
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> PW5 = new Dictionary<string, string[]>
        {
            // the two powers: their banner when picked up, a word when the balloons set him down
            { "power_EidBalloon", new[] { "بالون العيد! طيّر فوق السطوح", "Eid balloons! Up over the rooftops", "¡Globos de fiesta! Por encima de los tejados", "Ballons de l'Aïd ! Au-dessus des toits", "Bayram balonları! Çatıların üstüne" } },
            { "sky_land", new[] { "نزلت على السليم!", "Safe landing!", "¡Aterrizaje perfecto!", "Atterrissage en douceur !", "Yumuşak iniş!" } },
            { "sky_hold", new[] { "البالونات بتدوّرلك على مكان فاضي...", "The balloons look for a clear spot...", "Los globos buscan un sitio libre...", "Les ballons cherchent une place libre...", "Balonlar boş bir yer arıyor..." } },
            { "mission_SandalJumps", new[] { "نطّ {0} نطّات بصندل النوابض", "Jump {0} times in the spring sandals", "Salta {0} veces con las sandalias de muelle", "Saute {0} fois avec les sandales à ressort", "Yaylı sandaletle {0} kez zıpla" } },
            { "mission_EidFlights", new[] { "طير ببالون العيد {0} مرات", "Fly with the Eid balloons {0} times", "Vuela con los globos de fiesta {0} veces", "Vole avec les ballons de l'Aïd {0} fois", "Bayram balonlarıyla {0} kez uç" } },

            // the shop: each timed upgrade's seconds now and at the next level
            { "m_upt", new[] { "هلأ {0} ث، الجاي {1} ث", "Now {0}s, next {1}s", "Ahora {0} s, después {1} s", "Maintenant {0} s, ensuite {1} s", "Şimdi {0} sn, sonra {1} sn" } },
            { "m_upt_max", new[] { "{0} ث، آخر مستوى", "{0}s, top level", "{0} s, nivel máximo", "{0} s, niveau max", "{0} sn, en üst seviye" } },
            { "upl_spring_1", new[] { "صندل بلاستيك", "Plastic sandals", "Sandalias de plástico", "Sandales en plastique", "Plastik sandalet" } },
            { "upl_spring_2", new[] { "صندل نوابض", "Spring sandals", "Sandalias de muelle", "Sandales à ressort", "Yaylı sandalet" } },
            { "upl_spring_3", new[] { "صندل الصاروخ", "Rocket sandals", "Sandalias cohete", "Sandales fusée", "Roket sandalet" } },
            { "upl_balloon_1", new[] { "بالونة وحدة", "One balloon", "Un globo", "Un ballon", "Tek balon" } },
            { "upl_balloon_2", new[] { "عنقود بالونات", "A bunch of balloons", "Un racimo de globos", "Une grappe de ballons", "Bir demet balon" } },
            { "upl_balloon_3", new[] { "بالونات العيد الملكية", "The royal Eid balloons", "Los globos reales de la fiesta", "Les ballons royaux de l'Aïd", "Kraliyet bayram balonları" } },

            // the weekly board during a run: the metres left to pass the next one, and the moment he passes them
            { "pass_left", new[] { "باقيلك {0} م لتسبق {1}", "{0} m to pass {1}", "{0} m para pasar a {1}", "{0} m pour dépasser {1}", "{1} için {0} m kaldı" } },
            { "pass_done", new[] { "سبقت {0}!", "You passed {0}!", "¡Pasaste a {0}!", "Tu as dépassé {0} !", "{0} geçtin!" } },
            { "pass_all", new[] { "سبقت الكل هالأسبوع!", "You passed everyone this week!", "¡Has pasado a todos esta semana!", "Tu as dépassé tout le monde cette semaine !", "Bu hafta herkesi geçtin!" } },

            // the festive street and its ride
            { "festive_ramadan", new[] { "شارع رمضان: فوانيس وقطايف!", "Ramadan street: lanterns and qatayef!", "Calle de Ramadán: ¡faroles y qatayef!", "Rue du Ramadan : lanternes et qatayef !", "Ramazan sokağı: fenerler ve katayef!" } },
            { "festive_eid", new[] { "شارع العيد: أضواء وحلو!", "Eid street: lights and sweets!", "Calle de fiesta: ¡luces y dulces!", "Rue de l'Aïd : lumières et douceurs !", "Bayram sokağı: ışıklar ve tatlılar!" } },
            { "lantern_cart", new[] { "عربية الفوانيس!", "The lantern cart!", "¡El carrito de faroles!", "La charrette aux lanternes !", "Fener arabası!" } },
        };

        public static IEnumerable<KeyValuePair<string, string[]>> PowerRows => PW5;
    }
}
