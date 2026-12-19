using System.Collections.Generic;

namespace MomNext.Core
{
    /// «تيتا بتنقذك!» (the second-chance card), «شقف الحبقة» (the basil-pot shards) and «أرضيات الشارع» (the street floors), in
    /// all five languages: Arabic, English, Spanish, French, Turkish (the order of Lang).
    public static partial class UiText
    {
        public static IEnumerable<string> TetaTextKeys => TE5.Keys;

        static readonly Dictionary<string, string[]> TE5 = new Dictionary<string, string[]>
        {
            // ---- the second-chance card ----
            { "teta_title", new[] { "تيتا بتنقذك!", "Teta saves you!", "¡La abuela te salva!", "Mamie te sauve !", "Nine seni kurtarıyor!" } },
            { "teta_ad", new[] { "تيتا، نجّديني!", "Teta, help me!", "¡Abuela, ayúdame!", "Mamie, au secours !", "Nine, yetiş!" } },
            { "teta_no", new[] { "لا شكراً", "No thanks", "No, gracias", "Non merci", "Hayır, sağ ol" } },
            { "teta_record", new[] { "رقم جديد!", "New record!", "¡Nuevo récord!", "Nouveau record !", "Yeni rekor!" } },
            { "teta_left", new[] { "باقيلك {0} م للرقم", "{0} m to your record", "Te faltan {0} m para tu récord", "Plus que {0} m pour ton record", "Rekoruna {0} m kaldı" } },
            { "teta_dist", new[] { "ركضت {0} م · رقمك {1} م", "You ran {0} m · best {1} m", "Corriste {0} m · récord {1} m", "Tu as couru {0} m · record {1} m", "{0} m koştun · rekor {1} m" } },
            { "teta_first", new[] { "أول ركضة إلك، كل متر رقم جديد!", "Your first run: every metre is a record!", "Tu primera carrera: ¡cada metro es récord!", "Ta première course : chaque mètre est un record !", "İlk koşun: her metre bir rekor!" } },

            // ---- the basil-pot shards ----
            { "sh_pick", new[] { "شقفة {0}/{1}", "Shard {0}/{1}", "Trozo {0}/{1}", "Morceau {0}/{1}", "Parça {0}/{1}" } },
            { "sh_pick_full", new[] { "شقفة {0}/{1}! تيتا جاهزة تلزق القوّارة", "Shard {0}/{1}! Teta is ready to glue the pot", "¡Trozo {0}/{1}! La abuela ya puede pegar la maceta", "Morceau {0}/{1} ! Mamie va recoller le pot", "Parça {0}/{1}! Nine saksıyı yapıştırmaya hazır" } },
            { "sh_result", new[] { "شقف قوّارة الحبقة: {0}/{1}", "Basil pot shards: {0}/{1}", "Trozos de la maceta de albahaca: {0}/{1}", "Morceaux du pot de basilic : {0}/{1}", "Fesleğen saksısı parçaları: {0}/{1}" } },
            { "sh_result_run", new[] { "لقطت {0} شقفة بهالركضة · المجموع {1}/{2}", "{0} shards this run · now {1}/{2}", "{0} trozos en esta carrera · ahora {1}/{2}", "{0} morceaux pendant cette course · maintenant {1}/{2}", "Bu koşuda {0} parça · şimdi {1}/{2}" } },
            { "sh_pot_title", new[] { "تيتا لزقت القوّارة!", "Teta glued the pot!", "¡La abuela pegó la maceta!", "Mamie a recollé le pot !", "Nine saksıyı yapıştırdı!" } },
            { "sh_pot_line", new[] { "عشر شقف، ورجعت قوّارة الحبقة متل ما كانت… والماما ولا رح تحس!", "Ten shards, and the basil pot is whole again… Mom will never notice!", "Diez trozos y la maceta de albahaca está entera otra vez… ¡mamá ni se dará cuenta!", "Dix morceaux, et le pot de basilic est comme neuf… Maman n'y verra que du feu !", "On parça ve fesleğen saksısı eskisi gibi… Annen fark etmeyecek bile!" } },
            { "sh_pot_floor", new[] { "هدية تيتا: أرضية جديدة للشارع · {0}", "Teta's gift: a new street floor · {0}", "Regalo de la abuela: un suelo nuevo para la calle · {0}", "Cadeau de Mamie : un nouveau sol pour la rue · {0}", "Nine'nin hediyesi: sokağa yeni zemin · {0}" } },
            { "sh_pot_coins", new[] { "هدية تيتا: {0} قطعة", "Teta's gift: {0} coins", "Regalo de la abuela: {0} monedas", "Cadeau de Mamie : {0} pièces", "Nine'nin hediyesi: {0} altın" } },
            { "sh_pot_ok", new[] { "يسلمو إيديكي يا تيتا!", "Thank you, Teta!", "¡Gracias, abuela!", "Merci, Mamie !", "Eline sağlık, Nine!" } },
            { "sh_pot_result", new[] { "تيتا لزقت القوّارة! أرضية جديدة: {0}", "Teta glued the pot! New floor: {0}", "¡La abuela pegó la maceta! Suelo nuevo: {0}", "Mamie a recollé le pot ! Nouveau sol : {0}", "Nine saksıyı yapıştırdı! Yeni zemin: {0}" } },
            { "sh_pot_result_coins", new[] { "تيتا لزقت القوّارة! +{0} قطعة", "Teta glued the pot! +{0} coins", "¡La abuela pegó la maceta! +{0} monedas", "Mamie a recollé le pot ! +{0} pièces", "Nine saksıyı yapıştırdı! +{0} altın" } },

            // ---- the street floors (the shop's tab) ----
            { "fl_tab", new[] { "الأرضيات", "Floors", "Suelos", "Sols", "Zeminler" } },
            { "fl_note", new[] { "كل 10 شقف حبقة، تيتا بتلزق القوّارة وبتفتحلك أرضية · معك {0}/{1}", "Every 10 basil-pot shards Teta glues the pot and opens a floor · you have {0}/{1}", "Cada 10 trozos de la maceta la abuela la pega y te abre un suelo · tienes {0}/{1}", "Tous les 10 morceaux, Mamie recolle le pot et t'ouvre un sol · tu en as {0}/{1}", "Her 10 saksı parçasında Nine saksıyı yapıştırır ve bir zemin açar · sende {0}/{1}" } },
            { "fl_on", new[] { "مفروشة", "On the street", "En la calle", "Dans la rue", "Sokakta" } },
            { "fl_lay", new[] { "افرشها", "Lay it", "Ponerlo", "Le poser", "Döşe" } },
            { "fl_free", new[] { "ببلاش، من أول يوم", "Free, from day one", "Gratis, desde el primer día", "Gratuit, dès le premier jour", "Bedava, ilk günden" } },
            { "fl_or_pot", new[] { "أو ببلاش لما تيتا تلزق القوّارة", "or free when Teta glues the pot", "o gratis cuando la abuela pegue la maceta", "ou gratuit quand Mamie recolle le pot", "ya da Nine saksıyı yapıştırınca bedava" } },
            { "fl_next_pot", new[] { "هاي الجاية من تيتا!", "Teta's next gift!", "¡El próximo regalo de la abuela!", "Le prochain cadeau de Mamie !", "Nine'nin sıradaki hediyesi!" } },
            { "fl_laid", new[] { "انفرشت: {0}", "Laid: {0}", "Puesto: {0}", "Posé : {0}", "Döşendi: {0}" } },
            { "fl_stone", new[] { "حجر الحارة القديم", "Old lane stone", "Piedra del barrio", "Pierre du vieux quartier", "Eski mahalle taşı" } },
            { "fl_stone_d", new[] { "الشارع زي ما بتعرفه", "The street as you know it", "La calle de siempre", "La rue comme tu la connais", "Bildiğin sokak" } },
            { "fl_tiles", new[] { "بلاط أزرق", "Blue tiles", "Azulejos azules", "Carreaux bleus", "Mavi fayans" } },
            { "fl_tiles_d", new[] { "متل بلاط مطبخ تيتا", "Like the tiles in Teta's kitchen", "Como los azulejos de la cocina de la abuela", "Comme les carreaux de la cuisine de Mamie", "Nine'nin mutfağındaki fayanslar gibi" } },
            { "fl_brick", new[] { "طوب أحمر", "Red brick", "Ladrillo rojo", "Brique rouge", "Kırmızı tuğla" } },
            { "fl_brick_d", new[] { "مرصوف طوبة طوبة", "Laid brick by brick", "Puesto ladrillo a ladrillo", "Posé brique par brique", "Tuğla tuğla döşenmiş" } },
            { "fl_lanes", new[] { "خطوط مدهونة", "Painted lanes", "Carriles pintados", "Voies peintes", "Boyalı şeritler" } },
            { "fl_lanes_d", new[] { "البلدية دهنت الشارع جديد", "Freshly painted by the town", "Recién pintada por el ayuntamiento", "Repeinte à neuf par la mairie", "Belediye yeni boyadı" } },
            { "fl_carpet", new[] { "سجادة العيد", "Festival carpet", "Alfombra de fiesta", "Tapis de fête", "Bayram halısı" } },
            { "fl_carpet_d", new[] { "سجادة حمرا متل ليلة العرس", "A red carpet like a wedding night", "Una alfombra roja como en una boda", "Un tapis rouge comme un soir de mariage", "Düğün gecesi gibi kırmızı halı" } },
            { "fl_lights", new[] { "ليلة الفوانيس", "Lantern night", "Noche de farolillos", "Nuit des lanternes", "Fener gecesi" } },
            { "fl_lights_d", new[] { "أضواء صغيرة بتلمع عالرصيف", "Little lights twinkling on the kerb", "Lucecitas que brillan en el bordillo", "De petites lumières qui brillent sur le trottoir", "Kaldırımda parlayan küçük ışıklar" } },
        };
    }
}
