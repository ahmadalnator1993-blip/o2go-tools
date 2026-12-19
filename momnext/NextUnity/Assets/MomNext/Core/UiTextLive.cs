using System.Collections.Generic;

namespace MomNext.Core
{
    /// The live street (round v4, EndlessDirector.Live.cs) in all five languages: Arabic, English, Spanish, French, Turkish
    /// (the order of Lang). The warnings are said the first time each thing shows up in a run ("warn_" + its kind).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> LV5 = new Dictionary<string, string[]>
        {
            { "warn_housedoor", new[] { "الباب بيزيّق... رح ينفتح!", "A door is creaking open!", "¡Una puerta se abre chirriando!", "Une porte s’ouvre en grinçant !", "Bir kapı gıcırdayarak açılıyor!" } },
            { "warn_seller", new[] { "بيّاع الخضرة بغيّر مسربه!", "The veggie seller is changing lane!", "¡El verdulero cambia de carril!", "Le marchand de légumes change de voie !", "Manav şerit değiştiriyor!" } },
            { "warn_kickball", new[] { "طابة الولاد جاية!", "Here comes the kids’ ball!", "¡Ahí viene la pelota de los niños!", "Attention au ballon des gamins !", "Çocukların topu geliyor!" } },
            { "warn_washstep", new[] { "الجارة بتشطف الدرج... زلق!", "She’s washing her steps: slippery!", "¡Está fregando la escalera: resbala!", "Elle lave ses marches : ça glisse !", "Merdiveni yıkıyor: kaygan!" } },
            { "warn_stopbus", new[] { "الباص طالع من الموقف!", "The bus is pulling out!", "¡El autobús sale de la parada!", "Le bus quitte l’arrêt !", "Otobüs duraktan çıkıyor!" } },
            { "warn_twoway", new[] { "بسطة! وطّي تحتها أو نطّ فوقها", "A stall! Duck under it or jump on top", "¡Un puesto! Agáchate debajo o salta encima", "Un étal ! Glisse dessous ou saute dessus", "Tezgâh! Altından kay ya da üstüne zıpla" } },
            { "warn_shutter", new[] { "باب المحل الحديد نازل! وطّي", "A shop shutter is coming down! Duck", "¡Baja la persiana de la tienda! Agáchate", "Le rideau du magasin descend ! Baisse-toi", "Dükkân kepengi iniyor! Eğil" } },
            { "warn_barrier", new[] { "الحاجز بنزل وبطلع... وطّي!", "The barrier bobs up and down: duck!", "¡La barrera sube y baja: agáchate!", "La barrière monte et descend : baisse-toi !", "Bariyer inip kalkıyor: eğil!" } },
            { "warn_carin", new[] { "سيارة لافّة من الحارة! زمّور", "A car is turning in from a side street!", "¡Un coche gira desde una calle lateral!", "Une voiture débouche d’une ruelle !", "Yan sokaktan bir araba dönüyor!" } },
            { "warn_carcross", new[] { "سيارة قاطعة الشارع! دير بالك", "A car is pulling out across the street!", "¡Un coche sale cruzando la calle!", "Une voiture sort en travers de la rue !", "Bir araba yolun karşısına çıkıyor!" } },
            // each district's own street, said under its name when the kid runs into it
            { "live_tip_0", new[] { "أبواب بتنفتح فجأة وولاد بلعبوا طابة", "Doors swing open and kids kick balls", "Puertas que se abren y niños con la pelota", "Des portes qui s’ouvrent et des gamins au ballon", "Aniden açılan kapılar, top oynayan çocuklar" } },
            { "live_tip_1", new[] { "سيارات قاطعة وحواجز بتنزل", "Cars pulling out and barriers coming down", "Coches que salen y barreras que bajan", "Des voitures qui sortent et des barrières qui descendent", "Yola çıkan arabalar, inen bariyerler" } },
            { "live_tip_2", new[] { "عربايات خضرة ماشية وبسطات بالنص", "Veggie carts on the move and stalls in the way", "Carros de verdura en marcha y puestos en medio", "Des charrettes de légumes et des étals en travers", "Hareket eden sebze arabaları, yolda tezgâhlar" } },
            { "live_tip_3", new[] { "بسطات وأبواب محلات نازلة", "Stalls and shop shutters coming down", "Puestos y persianas que bajan", "Des étals et des rideaux de fer qui descendent", "Tezgâhlar ve inen kepenkler" } },
            { "live_tip_4", new[] { "يوم الشطف! الأرض زلقة", "Washing day! The steps are slippery", "¡Día de fregar! El suelo resbala", "Jour de lessive ! Les marches glissent", "Yıkama günü! Basamaklar kaygan" } },
            { "live_tip_5", new[] { "جرار غاز متدحرجة عالدرج", "Gas cylinders rolling down the steps", "Bombonas rodando escaleras abajo", "Des bouteilles de gaz qui dévalent les marches", "Merdivenden yuvarlanan tüpler" } },
            // the secret side alley, the stall's table, the soapy step, the narrow alley
            { "live_secret_tell", new[] { "زقاق سري! نطّ فيه", "A secret alley! Jump into it", "¡Un callejón secreto! Salta dentro", "Une ruelle secrète ! Saute dedans", "Gizli bir ara sokak! İçine zıpla" } },
            { "live_secret_taken", new[] { "قطعت من الزقاق! ماما لفّت عالطويل", "Through the alley! Mom has to go the long way round", "¡Por el callejón! Mamá tiene que dar la vuelta", "Par la ruelle ! Maman doit faire le grand tour", "Ara sokaktan geçtin! Annen uzun yoldan dolaşıyor" } },
            { "live_secret_missed", new[] { "كان لازم تنطّ عالزقاق!", "You had to jump into the alley!", "¡Tenías que saltar al callejón!", "Il fallait sauter dans la ruelle !", "Ara sokağa zıplaman gerekiyordu!" } },
            { "live_stall_top", new[] { "فوق البسطة!", "Up on the stall!", "¡Encima del puesto!", "Sur l’étal !", "Tezgâhın üstünde!" } },
            { "live_slip", new[] { "زلقت! رجليك صاروا تقال", "Slipped! Your legs feel heavy", "¡Resbalón! Te pesan las piernas", "Glissade ! Tes jambes sont lourdes", "Kaydın! Bacakların ağırlaştı" } },
            { "live_alley", new[] { "زقاق ضيّق! مسرب واحد بس", "Narrow alley! Only one lane", "¡Callejón estrecho! Un solo carril", "Ruelle étroite ! Une seule voie", "Dar sokak! Tek şerit" } },
        };

        public static IEnumerable<string> LiveKeys => LV5.Keys;
    }
}
