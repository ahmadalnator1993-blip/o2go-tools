using System.Collections.Generic;

namespace MomNext.Core
{
    /// Round v4 heroes in all five languages (Arabic, English, Spanish, French, Turkish, the order of Lang): each kid's
    /// personality line, the button powers, the three bars, levels and cards, the looks, and the pet's warnings.
    public static partial class UiText
    {
        public static IEnumerable<string> HeroKeys => HR5.Keys;

        static readonly Dictionary<string, string[]> HR5 = new Dictionary<string, string[]>
        {
            // personality, one line each
            { "hr_line_classic_b", new[] { "ولد عادي من الحارة... بس إذا كبّرته بتشوف شو بيعمل", "A plain kid from the hara... level him up and see", "Un niño normal del barrio... súbele de nivel y verás", "Un gamin ordinaire du quartier... monte son niveau et tu verras", "Mahalleden sıradan bir çocuk... seviyesini yükselt, gör" } },
            { "hr_line_classic_g", new[] { "بنت عادية من الحارة... بس إذا كبّرتها بتطير", "A plain girl from the hara... level her up and she flies", "Una niña normal del barrio... súbela de nivel y volará", "Une fille ordinaire du quartier... monte son niveau et elle s’envole", "Mahalleden sıradan bir kız... seviyesini yükselt, uçsun" } },
            { "hr_line_sami", new[] { "عينه عالكوينز قبل ما تشوفها إنت", "He spots the coins before you do", "Ve las monedas antes que tú", "Il voit les pièces avant toi", "Paraları senden önce görür" } },
            { "hr_line_zaid", new[] { "أسرع ولد بالحارة، أمه بتلهث وراه", "The fastest kid in the hara: Mom is out of breath", "El niño más rápido del barrio: mamá jadea detrás", "Le plus rapide du quartier : maman est à bout de souffle", "Mahallenin en hızlısı: annesi nefes nefese" } },
            { "hr_line_laith", new[] { "رجليه زنبرك، بينطّ فوق الباص بلا سلم", "Spring legs: onto the bus roof with no ladder", "Piernas de muelle: al techo del bus sin escalera", "Des jambes à ressort : sur le toit du bus sans échelle", "Yay gibi bacaklar: merdivensiz otobüs tavanına" } },
            { "hr_line_karam", new[] { "بيتلوّى بين الناس زي الصابونة", "He slips through the crowd like soap", "Se escurre entre la gente como el jabón", "Il glisse dans la foule comme un savon", "Kalabalıkta sabun gibi kayar" } },
            { "hr_line_fahd", new[] { "لابس الثوب وطاير، ما حدا بيلحقه بالأول", "Robe on and off he flies: nobody catches his start", "Con su túnica sale volando: nadie alcanza su salida", "En robe il s’envole : personne ne rattrape son départ", "Cübbesiyle uçar: çıkışını kimse yakalayamaz" } },
            { "hr_line_omar", new[] { "قوي زي الحيط، الضربة ما بتهزّه", "Strong as a wall: a knock barely moves him", "Fuerte como un muro: un golpe casi no lo mueve", "Solide comme un mur : un choc le bouge à peine", "Duvar gibi güçlü: darbe onu zor sarsar" } },
            { "hr_line_rami", new[] { "حبيب ستّه، وستّه دايماً بتطلعله", "Teta’s favourite, and Teta always shows up for him", "El favorito de la abuela, y ella siempre aparece", "Le chouchou de Mamie, et elle arrive toujours", "Ninesinin gözdesi, ninesi hep yetişir" } },
            { "hr_line_yazan", new[] { "لسانه حلو، بيقنع أمه توقف تحكي مع الجارة", "Smooth talker: gets Mom chatting with the neighbour", "Pico de oro: deja a mamá charlando con la vecina", "Beau parleur : il fait bavarder maman avec la voisine", "Tatlı dilli: annesini komşuyla sohbete tutar" } },
            { "hr_line_lulu", new[] { "خفيفة زي الريشة، بتضل بالهوا", "Light as a feather, she hangs in the air", "Ligera como una pluma, se queda en el aire", "Légère comme une plume, elle reste en l’air", "Tüy gibi hafif, havada kalır" } },
            { "hr_line_noor", new[] { "بنت الليل، البسس صحباتها", "The night girl: the street cats are her friends", "La chica de la noche: los gatos son sus amigos", "La fille de la nuit : les chats sont ses amis", "Gecenin kızı: sokak kedileri arkadaşı" } },
            { "hr_line_salma", new[] { "بتوقع وبتقوم بثانية، ولا كأنه صار إشي", "Falls and is back up in a second, like nothing happened", "Se cae y se levanta en un segundo, como si nada", "Elle tombe et se relève en une seconde, comme si de rien n’était", "Düşer, bir saniyede kalkar, hiçbir şey olmamış gibi" } },
            { "hr_line_dana", new[] { "بتحب الشتا، والبرك صحباتها", "Loves the rain: puddles are her friends", "Ama la lluvia: los charcos son sus amigos", "Elle adore la pluie : les flaques sont ses amies", "Yağmuru sever: su birikintileri dostu" } },
            { "hr_line_mira", new[] { "عندها عذر لكل إشي، وأمها بتصدّق", "Has an excuse for everything, and Mom believes her", "Tiene una excusa para todo, y mamá se la cree", "Elle a une excuse pour tout, et maman la croit", "Her şeye bir bahanesi var, annesi de inanır" } },
            { "hr_line_jana", new[] { "بتحب اللحظة الأخيرة، والكوينز بتلحقها", "Lives for the last second, and the coins follow her", "Vive para el último segundo, y las monedas la siguen", "Elle vit pour la dernière seconde, et les pièces la suivent", "Son saniyeyi sever, paralar peşinden gelir" } },
            { "hr_line_tala", new[] { "بطلة النط، قفزتين بالهوا وما بتنزل", "The jump champion: two jumps in the air", "La campeona del salto: dos saltos en el aire", "La championne du saut : deux sauts en l’air", "Zıplama şampiyonu: havada iki zıplama" } },

            // the three bars
            { "hr_bar_speed", new[] { "السرعة", "Speed", "Velocidad", "Vitesse", "Hız" } },
            { "hr_bar_jump", new[] { "القفز", "Jump", "Salto", "Saut", "Zıplama" } },
            { "hr_bar_strength", new[] { "القوة", "Strength", "Fuerza", "Force", "Güç" } },

            // the permanent ability and the button power
            { "hr_always", new[] { "دايماً: {0}", "Always: {0}", "Siempre: {0}", "Toujours : {0}", "Her zaman: {0}" } },
            { "hr_button", new[] { "زر بالجولة: {0}", "Run button: {0}", "Botón en la carrera: {0}", "Bouton en course : {0}", "Koşu düğmesi: {0}" } },
            { "hr_power_Dash", new[] { "دعسة", "Dash", "Acelerón", "Sprint", "Atılış" } },
            { "hr_power_Chatter", new[] { "يا جارة!", "Hey, neighbour!", "¡Eh, vecina!", "Hé, voisine !", "Hey, komşu!" } },
            { "hr_power_Grandma", new[] { "ستّي!", "Teta!", "¡Abuela!", "Mamie !", "Nine!" } },
            { "hr_power_Phone", new[] { "رنّة تلفون", "Phone call", "Llamada", "Coup de fil", "Telefon" } },
            { "hr_power_Shawarma", new[] { "مغناطيس", "Magnet", "Imán", "Aimant", "Mıknatıs" } },
            { "hr_power_Carpet", new[] { "سجادة طايرة", "Flying carpet", "Alfombra voladora", "Tapis volant", "Uçan halı" } },
            { "hr_power_Backpack", new[] { "شنطة واقية", "Shield bag", "Mochila escudo", "Sac bouclier", "Kalkan çanta" } },
            { "hr_power_Soap", new[] { "صابونة", "Soap slide", "Jabón", "Savon", "Sabun" } },
            { "hr_power_Cat", new[] { "بسّة الحارة", "Street cat", "Gato callejero", "Chat de rue", "Sokak kedisi" } },
            { "hr_power_Spring", new[] { "شوز نطّاط", "Spring shoes", "Zapatos muelle", "Chaussures ressort", "Yaylı ayakkabı" } },
            { "hr_power_desc_Dash", new[] { "بتبعد عن أمك {0} متر بلحظة", "Pull {0} m away from Mom at once", "Aléjate {0} m de mamá de golpe", "Prends {0} m d’avance sur maman d’un coup", "Annenden bir anda {0} m uzaklaş" } },
            { "hr_power_desc_Chatter", new[] { "أمك بتوقف تحكي مع الجارة {0} ثانية", "Mom stops to chat for {0} s", "Mamá se para a charlar {0} s", "Maman s’arrête bavarder {0} s", "Annen {0} sn sohbete durur" } },
            { "hr_power_desc_Grandma", new[] { "ستّك بتوقف بوجه أمك {0} ثانية", "Teta stands in Mom’s way for {0} s", "La abuela frena a mamá {0} s", "Mamie bloque maman {0} s", "Nine annenin önünü {0} sn keser" } },
            { "hr_power_desc_Phone", new[] { "أمك بترد عالتلفون {0} ثانية", "Mom takes a call for {0} s", "Mamá contesta el teléfono {0} s", "Maman répond au téléphone {0} s", "Annen {0} sn telefona bakar" } },
            { "hr_power_desc_Shawarma", new[] { "كل الكوينز بتطير إلك {0} ثانية", "Every coin flies to you for {0} s", "Todas las monedas vuelan a ti {0} s", "Toutes les pièces volent vers toi {0} s", "{0} sn tüm paralar sana uçar" } },
            { "hr_power_desc_Carpet", new[] { "بتطير فوق كل إشي {0} ثانية", "Fly over everything for {0} s", "Vuela sobre todo {0} s", "Vole au-dessus de tout {0} s", "{0} sn her şeyin üstünden uç" } },
            { "hr_power_desc_Backpack", new[] { "بتصدّ أول ضربة جاية", "Blocks the next knock", "Para el próximo golpe", "Bloque le prochain choc", "Sıradaki darbeyi engeller" } },
            { "hr_power_desc_Soap", new[] { "بتتزحلق من تحت ومن خلال كل إشي {0} ثانية", "Slide under and through for {0} s", "Deslízate por debajo y a través {0} s", "Glisse dessous et à travers {0} s", "{0} sn altından ve içinden kay" } },
            { "hr_power_desc_Cat", new[] { "بسّة بتطرد الشبشب الجاي", "A cat chases off the next slipper", "Un gato espanta la próxima zapatilla", "Un chat chasse le prochain chausson", "Bir kedi sıradaki terliği kovalar" } },
            { "hr_power_desc_Spring", new[] { "كل نطّة لفوق الباص {0} ثانية", "Every jump reaches the bus roof for {0} s", "Cada salto llega al techo del bus {0} s", "Chaque saut atteint le toit du bus {0} s", "{0} sn her zıplama otobüs tavanına" } },
            { "hr_power_used", new[] { "يلّا {0}!", "{0}!", "¡{0}!", "{0} !", "{0}!" } },
            { "hr_power_hint", new[] { "زرّك مرة بالجولة: استعمله وقت الزنقة", "Your button works once a run: save it for a tight spot", "Tu botón sirve una vez por carrera: guárdalo para un apuro", "Ton bouton marche une fois par course : garde-le pour un coup dur", "Düğmen koşu başına bir kez: sıkışınca kullan" } },

            // levels and cards
            { "hr_level", new[] { "مستوى {0}/{1}", "Level {0}/{1}", "Nivel {0}/{1}", "Niveau {0}/{1}", "Seviye {0}/{1}" } },
            { "hr_power_levels", new[] { "{0} مستويات قوة", "{0} power levels", "{0} niveles de poder", "{0} niveaux de pouvoir", "{0} güç seviyesi" } },
            { "hr_cards", new[] { "كروت {0}/{1}", "Cards {0}/{1}", "Cartas {0}/{1}", "Cartes {0}/{1}", "Kart {0}/{1}" } },
            { "hr_cards_max", new[] { "أعلى مستوى!", "Top level!", "¡Nivel máximo!", "Niveau max !", "En üst seviye!" } },
            { "hr_level_up", new[] { "رقّي بـ {0}", "Level up: {0}", "Subir: {0}", "Monter : {0}", "Yükselt: {0}" } },
            { "hr_level_need", new[] { "بدك {0} كرت كمان. اركض فيه عشان تجمعهم", "{0} more cards needed: run with this hero to earn them", "Faltan {0} cartas: corre con este personaje", "Il manque {0} cartes : cours avec ce personnage", "{0} kart daha lazım: bu karakterle koş" } },
            { "hr_level_confirm", new[] { "ترقّي {0} لمستوى {1} بـ {2} كوينز و{3} كروت؟", "Level {0} up to {1} for {2} coins and {3} cards?", "¿Subir a {0} al nivel {1} por {2} monedas y {3} cartas?", "Monter {0} au niveau {1} pour {2} pièces et {3} cartes ?", "{0} seviye {1} olsun mu? {2} para ve {3} kart" } },
            { "hr_level_done", new[] { "صار مستوى {0}! أسرع وأقوى", "Level {0}! Faster and stronger", "¡Nivel {0}! Más rápido y fuerte", "Niveau {0} ! Plus vite, plus fort", "Seviye {0}! Daha hızlı, daha güçlü" } },
            { "hr_cards_won", new[] { "+{0} كرت لـ {1}", "+{0} cards for {1}", "+{0} cartas para {1}", "+{0} cartes pour {1}", "{1} için +{0} kart" } },
            { "hr_starter", new[] { "اللاعب العادي: اجمع كروت ورقّيه عشان يقوى", "The plain starter: collect cards and level up", "El inicial sencillo: junta cartas y sube de nivel", "Le débutant ordinaire : collecte des cartes et monte de niveau", "Sade başlangıç: kart topla ve yükselt" } },

            // locked heroes: a black silhouette, only the powers show
            { "hr_secret", new[] { "؟؟؟", "???", "???", "???", "???" } },
            { "hr_secret_hint", new[] { "شخصية سرّية: افتحها عشان تشوفها", "A secret hero: unlock to see who it is", "Un personaje secreto: desbloquéalo para verlo", "Un personnage secret : débloque-le pour le voir", "Gizli karakter: görmek için kilidini aç" } },

            // looks
            { "hr_looks", new[] { "الستايل", "Style", "Estilo", "Style", "Stil" } },
            { "hr_look_outfit", new[] { "اللبس", "Outfit", "Ropa", "Tenue", "Kıyafet" } },
            { "hr_look_slipper", new[] { "شبشب أمك", "Mom’s slipper", "Zapatilla de mamá", "Chausson de maman", "Annenin terliği" } },
            { "hr_look_trail", new[] { "الأثر وراك", "Trail", "Estela", "Traînée", "İz" } },
            { "hr_look_outfit_note", new[] { "اللبس للولد والبنت العاديين بس", "Outfits fit the plain kids only", "La ropa es solo para los niños sencillos", "Les tenues vont aux enfants ordinaires seulement", "Kıyafetler yalnız sade çocuklara" } },
            { "hr_look_buy", new[] { "اشتري بـ {0}", "Buy: {0}", "Comprar: {0}", "Acheter : {0}", "Al: {0}" } },
            { "hr_look_wear", new[] { "استعمله", "Use", "Usar", "Utiliser", "Kullan" } },
            { "hr_look_worn", new[] { "مستعمل", "In use", "En uso", "Utilisé", "Kullanımda" } },
            { "hr_look_confirm", new[] { "تشتري {0} بـ {1} كوينز؟", "Buy {0} for {1} coins?", "¿Comprar {0} por {1} monedas?", "Acheter {0} pour {1} pièces ?", "{0}, {1} paraya alınsın mı?" } },
            { "hr_slipper_classic", new[] { "التركواز الأصلي", "Classic turquoise", "Turquesa clásica", "Turquoise classique", "Klasik turkuaz" } },
            { "hr_slipper_rose", new[] { "الوردي", "Rose", "Rosa", "Rose", "Pembe" } },
            { "hr_slipper_leopard", new[] { "النمر", "Leopard", "Leopardo", "Léopard", "Leopar" } },
            { "hr_slipper_army", new[] { "العسكري", "Army", "Militar", "Militaire", "Asker" } },
            { "hr_slipper_gold", new[] { "الذهبي", "Gold", "Dorada", "Doré", "Altın" } },
            { "hr_slipper_galaxy", new[] { "المجرّة", "Galaxy", "Galaxia", "Galaxie", "Galaksi" } },
            { "hr_trail_none", new[] { "ولا إشي", "None", "Ninguna", "Aucune", "Yok" } },
            { "hr_trail_dust", new[] { "غبرة", "Dust", "Polvo", "Poussière", "Toz" } },
            { "hr_trail_bubbles", new[] { "فقاعات", "Bubbles", "Burbujas", "Bulles", "Baloncuk" } },
            { "hr_trail_rainbow", new[] { "قوس قزح", "Rainbow", "Arcoíris", "Arc-en-ciel", "Gökkuşağı" } },
            { "hr_trail_fire", new[] { "نار", "Fire", "Fuego", "Feu", "Ateş" } },
            { "hr_trail_stars", new[] { "نجوم", "Stars", "Estrellas", "Étoiles", "Yıldızlar" } },

            // the pet's warnings
            { "hr_pet_warn_cat", new[] { "مياو! شبشب جاي!", "Meow! Slipper coming!", "¡Miau! ¡Viene una zapatilla!", "Miaou ! Un chausson arrive !", "Miyav! Terlik geliyor!" } },
            { "hr_pet_warn_dog", new[] { "هاو! دير بالك قدامك!", "Woof! Watch out ahead!", "¡Guau! ¡Cuidado delante!", "Ouaf ! Attention devant !", "Hav! Önüne dikkat!" } },
        };
    }
}
