using System.Collections.Generic;

namespace MomNext.Core
{
    /// Missions from the family, the sorry revive, Mom's mood wheel, seasons, challenges, upgrades, in all five languages: Arabic, English, Spanish, French, Turkish (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> P5 = new Dictionary<string, string[]>
        {
            // the family's goals (Core/Missions.cs)
            { "fam_dad", new[] { "بابا", "Dad", "Papá", "Papa", "Baba" } },
            { "fam_sister", new[] { "أختي الكبيرة", "Big sister", "Hermana mayor", "Grande sœur", "Abla" } },
            { "fam_teta", new[] { "تيتا", "Grandma", "Abuela", "Mamie", "Nine" } },
            { "fam_short", new[] { "مهمة قصيرة", "Short goal", "Meta corta", "Défi court", "Kısa görev" } },
            { "fam_medium", new[] { "مهمة وسط", "Medium goal", "Meta media", "Défi moyen", "Orta görev" } },
            { "fam_long", new[] { "مهمة طويلة", "Long goal", "Meta larga", "Défi long", "Uzun görev" } },
            { "fam_tag", new[] { "{0} · +{1} حلوى", "{0} · +{1} sweets", "{0} · +{1} dulces", "{0} · +{1} bonbons", "{0} · +{1} şeker" } },
            { "fam_met", new[] { "{0} مبسوط منك! {1}  +{2} قطعة  +{3} حلوى", "{0} is proud of you! {1}  +{2} coins  +{3} sweets", "¡{0} está orgulloso! {1}  +{2} monedas  +{3} dulces", "{0} est fier de toi ! {1}  +{2} pièces  +{3} bonbons", "{0} seninle gurur duyuyor! {1}  +{2} altın  +{3} şeker" } },
            { "mission_ExactHits", new[] { "انضرب بالشبشب {0} مرات بالضبط", "Get hit by a slipper exactly {0} times", "Recibe exactamente {0} chanclazos", "Prends exactement {0} coups de claquette", "Tam {0} kez terlik ye" } },
            { "mission_Buses", new[] { "اطلع على {0} باصات", "Climb onto {0} buses", "Súbete a {0} autobuses", "Grimpe sur {0} bus", "{0} otobüsün üstüne çık" } },
            { "mission_Springs", new[] { "نطّ عن نابض {0} مرات", "Bounce off a spring {0} times", "Rebota en un muelle {0} veces", "Rebondis sur un ressort {0} fois", "Yaydan {0} kez zıpla" } },
            { "mission_RoofDodges", new[] { "اهرب من {0} شباشب وانت فوق السيارات", "Dodge {0} slippers while up on the cars", "Esquiva {0} chanclas encima de los coches", "Esquive {0} claquettes sur les voitures", "Arabaların üstündeyken {0} terlikten kaç" } },
            { "mission_CleanCoins", new[] { "اجمع {0} قطعة بدون ما تنضرب", "Collect {0} coins without getting hit", "Junta {0} monedas sin recibir un golpe", "Ramasse {0} pièces sans te faire toucher", "Hiç çarpılmadan {0} altın topla" } },

            // sweets
            { "sweets_name", new[] { "حلوى", "Sweets", "Dulces", "Bonbons", "Şeker" } },
            { "sweets_run", new[] { "+{0} حلوى بهالجولة · عندك {1}", "+{0} sweets this run · you have {1}", "+{0} dulces en esta carrera · tienes {1}", "+{0} bonbons cette course · tu en as {1}", "Bu koşuda +{0} şeker · {1} şekerin var" } },
            { "sweets_got", new[] { "+{0} حلوى", "+{0} sweets", "+{0} dulces", "+{0} bonbons", "+{0} şeker" } },

            // the sorry revive
            { "sorry_title", new[] { "بوس إيد أمك؟", "Kiss Mom's hand?", "¿Le besas la mano a mamá?", "Tu embrasses la main de maman ?", "Annenin elini öper misin?" } },
            { "sorry_sub", new[] { "بوسة وحدة وبتسامحك… مرة وحدة بس!", "One kiss and she forgives you… just once!", "Un beso y te perdona… ¡solo una vez!", "Un bisou et elle te pardonne… une seule fois !", "Bir öpücük ve seni affeder… sadece bir kez!" } },
            { "sorry_pay", new[] { "ادفع {0} حلوى", "Pay {0} sweets", "Paga {0} dulces", "Paie {0} bonbons", "{0} şeker öde" } },
            { "sorry_free", new[] { "بوسة ببلاش من الدولاب", "Free kiss from the wheel", "Beso gratis de la ruleta", "Bisou gratuit de la roue", "Çarktan bedava öpücük" } },
            { "sorry_ad", new[] { "شوف إعلان", "Watch an ad", "Ver un anuncio", "Regarder une pub", "Reklam izle" } },
            { "sorry_no", new[] { "لا، خلص", "No, that's it", "No, ya está", "Non, c'est bon", "Hayır, tamam" } },
            { "sorry_have", new[] { "عندك {0} حلوى", "You have {0} sweets", "Tienes {0} dulces", "Tu as {0} bonbons", "{0} şekerin var" } },

            // Mom's mood wheel
            { "mood_title", new[] { "دولاب مزاج الماما", "Mom's Mood Wheel", "La ruleta del humor de mamá", "La roue de l'humeur de maman", "Annemin Keyif Çarkı" } },
            { "mood_spin", new[] { "لفّ!", "Spin!", "¡Gira!", "Tourne !", "Çevir!" } },
            { "mood_spins", new[] { "عندك {0} لفّات", "{0} spins left", "Te quedan {0} giros", "Il te reste {0} tours", "{0} çevirme hakkın var" } },
            { "mood_none", new[] { "كل حلوى بتجيبها بالجولة بتعطيك لفّة", "Every sweet you earn in a run gives a spin", "Cada dulce que ganas en una carrera da un giro", "Chaque bonbon gagné en course donne un tour", "Koşuda kazandığın her şeker bir çevirme verir" } },
            { "mood_won", new[] { "طلعلك: {0}", "You got: {0}", "Te ha tocado: {0}", "Tu as gagné : {0}", "Kazandın: {0}" } },
            { "mood_button", new[] { "الدولاب ({0})", "Wheel ({0})", "Ruleta ({0})", "Roue ({0})", "Çark ({0})" } },
            { "mood_coins50", new[] { "50 قطعة", "50 coins", "50 monedas", "50 pièces", "50 altın" } },
            { "mood_coins120", new[] { "120 قطعة", "120 coins", "120 monedas", "120 pièces", "120 altın" } },
            { "mood_coins250", new[] { "250 قطعة", "250 coins", "250 monedas", "250 pièces", "250 altın" } },
            { "mood_headstart", new[] { "بداية قوية", "Head start", "Ventaja inicial", "Départ lancé", "Hızlı başlangıç" } },
            { "mood_freerevive", new[] { "بوسة ببلاش", "Free kiss", "Beso gratis", "Bisou gratuit", "Bedava öpücük" } },
            { "mood_forgiven", new[] { "الماما سامحتك", "Mom forgave you", "Mamá te ha perdonado", "Maman t'a pardonné", "Annen seni affetti" } },
            { "mood_sweet", new[] { "حلوى زيادة", "An extra sweet", "Un dulce más", "Un bonbon de plus", "Fazladan şeker" } },
            { "mood_later", new[] { "بتشتغل بالجولة الجاية", "Works in your next run", "Funciona en tu próxima carrera", "Marche à ta prochaine course", "Sonraki koşunda işe yarar" } },
            { "boost_headstart", new[] { "بداية قوية! الماما لسا بعيدة", "Head start! Mom is still far back", "¡Ventaja! Mamá aún está lejos", "Départ lancé ! Maman est encore loin", "Hızlı başlangıç! Annen hâlâ çok geride" } },
            { "boost_forgiven", new[] { "الماما سامحتك: قطع هالجولة دبل", "Mom forgave you: this run's coins count double", "Mamá te perdonó: monedas dobles en esta carrera", "Maman t'a pardonné : pièces doublées cette course", "Annen affetti: bu koşunun altınları iki kat" } },
            { "forgiven_paid", new[] { "الماما سامحتك: +{0} قطعة زيادة", "Mom forgave you: +{0} extra coins", "Mamá te perdonó: +{0} monedas extra", "Maman t'a pardonné : +{0} pièces en plus", "Annen affetti: +{0} fazladan altın" } },

            // the daily restriction challenge
            { "chal_title", new[] { "تحدي اليوم", "Today's challenge", "Reto de hoy", "Défi du jour", "Günün meydan okuması" } },
            { "chal_roofs", new[] { "اركض {0} متر فوق الأسطح والباصات", "Run {0} m on the car roofs and buses", "Corre {0} m sobre techos y autobuses", "Cours {0} m sur les toits et les bus", "Tavanlarda ve otobüslerde {0} m koş" } },
            { "chal_nocoin", new[] { "ولا قطعة لـ {0} متر", "Not a single coin for {0} m", "Ni una moneda durante {0} m", "Pas une seule pièce pendant {0} m", "{0} m boyunca tek altın alma" } },
            { "chal_nojump", new[] { "بدون نط لـ {0} متر", "No jumping for {0} m", "Sin saltar durante {0} m", "Sans sauter pendant {0} m", "{0} m boyunca zıplama" } },
            { "chal_reward", new[] { "+{0} قطعة و{1} حلوى", "+{0} coins and {1} sweet", "+{0} monedas y {1} dulce", "+{0} pièces et {1} bonbon", "+{0} altın ve {1} şeker" } },
            { "chal_done", new[] { "خلصت تحدي اليوم! +{0} قطعة و{1} حلوى", "Today's challenge done! +{0} coins and {1} sweet", "¡Reto de hoy superado! +{0} monedas y {1} dulce", "Défi du jour réussi ! +{0} pièces et {1} bonbon", "Günün meydan okuması tamam! +{0} altın ve {1} şeker" } },
            { "chal_progress", new[] { "تحدي اليوم: {0}/{1} متر", "Today's challenge: {0}/{1} m", "Reto de hoy: {0}/{1} m", "Défi du jour : {0}/{1} m", "Günün meydan okuması: {0}/{1} m" } },
            { "chal_where", new[] { "تحدي اليوم هون، تحت المهمات اليومية", "Today's challenge is here, under the daily goals", "El reto de hoy está aquí, bajo las metas diarias", "Le défi du jour est ici, sous les objectifs du jour", "Günün meydan okuması burada, günlük görevlerin altında" } },

            // new seasons (Core/Seasons.cs)
            { "season_snowday", new[] { "يوم الثلجة", "Snow Day", "Día de nieve", "Jour de neige", "Kar Tatili" } },
            { "season_backtoschool", new[] { "رجعة المدارس", "Back to School", "Vuelta al cole", "La rentrée", "Okula Dönüş" } },
            { "token_snowball", new[] { "كرات ثلج", "snowballs", "bolas de nieve", "boules de neige", "kar topu" } },
            { "token_pencil", new[] { "أقلام رصاص", "pencils", "lápices", "crayons", "kurşun kalem" } },
            { "season_snow_note", new[] { "ثلجت! ما في مدرسة اليوم", "It snowed! No school today", "¡Ha nevado! Hoy no hay cole", "Il a neigé ! Pas d'école aujourd'hui", "Kar yağdı! Bugün okul yok" } },

            // season outfits and the shop's events tab (Core/Wardrobe.cs)
            { "outfit_ev_lantern", new[] { "لبسة فانوس رمضان", "Ramadan lantern outfit", "Traje de farol de Ramadán", "Tenue lanterne du Ramadan", "Ramazan feneri kıyafeti" } },
            { "outfit_ev_eid", new[] { "لبسة العيد", "Eid outfit", "Traje del Eid", "Tenue de l'Aïd", "Bayramlık" } },
            { "outfit_ev_scarf", new[] { "لفحة الشتا", "Winter scarf", "Bufanda de invierno", "Écharpe d'hiver", "Kış atkısı" } },
            { "outfit_ev_snow", new[] { "جاكيت الثلجة", "Snow jacket", "Chaqueta de nieve", "Blouson de neige", "Kar montu" } },
            { "outfit_ev_school", new[] { "مريول المدرسة", "School uniform", "Uniforme escolar", "Uniforme d'école", "Okul forması" } },
            { "outfit_ev_wedding", new[] { "بدلة العرس", "Wedding suit", "Traje de boda", "Costume de mariage", "Düğün takımı" } },
            { "outfit_ev_beach", new[] { "لبسة البحر", "Beach outfit", "Traje de playa", "Tenue de plage", "Plaj kıyafeti" } },
            { "ev_tab", new[] { "المناسبات", "Events", "Eventos", "Fêtes", "Etkinlik" } },
            { "ev_note", new[] { "لبسات المواسم: هدية ببلاش بموسمها، وبعدين بتنشرى بالقطع", "Season outfits: free in their season, then yours for coins", "Trajes de temporada: gratis en su temporada, luego con monedas", "Tenues de saison : offertes pendant leur saison, puis en pièces", "Sezon kıyafetleri: sezonunda bedava, sonra altınla" } },
            { "ev_free_now", new[] { "هلأ {0}: كمّل أهداف الموسم وبتاخدها ببلاش", "Now {0}: finish the season goals and it's free", "Ahora {0}: completa las metas y es gratis", "En ce moment {0} : finis les objectifs et elle est offerte", "Şimdi {0}: sezon görevlerini bitir, bedava olsun" } },
            { "ev_from", new[] { "من موسم {0}", "From the {0} season", "De la temporada {0}", "De la saison {0}", "{0} sezonundan" } },
            { "ev_wear", new[] { "البس", "Wear", "Poner", "Porter", "Giy" } },
            { "ev_worn", new[] { "لابسها", "Wearing", "Puesto", "Portée", "Giyili" } },
            { "ev_got", new[] { "هدية الموسم: {0}", "Season gift: {0}", "Regalo de temporada: {0}", "Cadeau de saison : {0}", "Sezon hediyesi: {0}" } },

            // the garage's upgrades tab (Core/Progress.cs UpgradeLook)
            { "g_tab_rides", new[] { "المركبات", "Rides", "Vehículos", "Véhicules", "Araçlar" } },
            { "g_tab_upgrades", new[] { "الترقيات", "Upgrades", "Mejoras", "Améliorations", "Geliştirmeler" } },
            { "upl_none", new[] { "لسا ما اشتريت", "Not bought yet", "Aún sin comprar", "Pas encore acheté", "Henüz alınmadı" } },
            { "upl_magnet_1", new[] { "مغناطيس صغير", "Little magnet", "Imán pequeño", "Petit aimant", "Küçük mıknatıs" } },
            { "upl_magnet_2", new[] { "مغناطيس قوي", "Strong magnet", "Imán fuerte", "Aimant puissant", "Güçlü mıknatıs" } },
            { "upl_magnet_3", new[] { "مغناطيس خارق", "Super magnet", "Superimán", "Super aimant", "Süper mıknatıs" } },
            { "upl_pillow_1", new[] { "مخدة عادية", "Plain pillow", "Almohada normal", "Oreiller simple", "Sade yastık" } },
            { "upl_pillow_2", new[] { "مخدة ريش", "Feather pillow", "Almohada de plumas", "Oreiller en plumes", "Kuş tüyü yastık" } },
            { "upl_pillow_3", new[] { "مخدة ملكية", "Royal pillow", "Almohada real", "Oreiller royal", "Kraliyet yastığı" } },
            { "upl_ride_1", new[] { "سكوتر مستعمل", "Second-hand scooter", "Patinete usado", "Trottinette d'occasion", "İkinci el scooter" } },
            { "upl_ride_2", new[] { "سكوتر جديد", "New scooter", "Patinete nuevo", "Trottinette neuve", "Yeni scooter" } },
            { "upl_ride_3", new[] { "سكوتر صاروخ", "Rocket scooter", "Patinete cohete", "Trottinette fusée", "Roket scooter" } },
            { "upl_excuse_1", new[] { "حجة ضعيفة", "Weak excuse", "Excusa floja", "Excuse bancale", "Zayıf bahane" } },
            { "upl_excuse_2", new[] { "حجة مقنعة", "Good excuse", "Buena excusa", "Bonne excuse", "İkna edici bahane" } },
            { "upl_excuse_3", new[] { "حجة ما بتنرد", "Unbeatable excuse", "Excusa imbatible", "Excuse imparable", "Karşı konulmaz bahane" } },
            { "upl_food_1", new[] { "سندويشة زعتر", "Thyme sandwich", "Bocadillo de tomillo", "Sandwich au thym", "Kekikli sandviç" } },
            { "upl_food_2", new[] { "منقوشة جبنة", "Cheese manakish", "Manakish de queso", "Manakish au fromage", "Peynirli manakiş" } },
            { "upl_food_3", new[] { "طبخة تيتا", "Grandma's cooking", "La comida de la abuela", "La cuisine de mamie", "Ninenin yemeği" } },
            { "upl_dad_1", new[] { "بابا بيحكي كلمتين", "Dad says a word", "Papá dice algo", "Papa dit un mot", "Baba iki laf eder" } },
            { "upl_dad_2", new[] { "بابا بيوقف قدامها", "Dad steps in", "Papá se pone delante", "Papa s'interpose", "Baba araya girer" } },
            { "upl_dad_3", new[] { "بابا بيعزمها عالعشا", "Dad takes her to dinner", "Papá la invita a cenar", "Papa l'invite à dîner", "Baba onu yemeğe çıkarır" } },

            // the showdown stage (Core/Campaign.cs)
            { "c_goal_clean_boss", new[] { "اربح بضربة وحدة أو أقل", "Win with one hit or fewer", "Gana con un golpe o menos", "Gagne avec un choc au plus", "En fazla bir çarpmayla kazan" } },
            { "boss_card", new[] { "زعيم: أسرع، والماما بترمي أكثر، والجائزة دبل", "Showdown: faster, Mom throws more, double prize", "Duelo: más rápido, mamá lanza más, premio doble", "Duel : plus rapide, maman lance plus, prix doublé", "Kapışma: daha hızlı, annen daha çok atar, çift ödül" } },
        };
    }
}
