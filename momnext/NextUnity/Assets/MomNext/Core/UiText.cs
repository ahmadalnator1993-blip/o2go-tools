using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public enum Lang { Ar, En, Fr, Tr, Es }

    /// Localized UI strings for the endless mode and the menu (shown through ArabicLabel, which joins Arabic
    /// and leaves English lines as they are). Original neighbourhood comedy wording; no real place names.
    public static class UiText
    {
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "duel", new[] {"كود التحدي", "Challenge code", "Code défi", "Yarış kodu", "Código del reto"} },
            { "pause_title", new[] {"استراحة", "Paused", "Pause", "Duraklatıldı", "Pausa"} },
            { "resume", new[] {"كمّل الركضة", "Resume", "Reprendre", "Devam et", "Continuar"} },
            { "leave_run", new[] {"إنهاء الجولة", "End run", "Quitter la course", "Koşuyu bitir", "Salir de la carrera"} },
            { "leave_confirm", new[] {"خروج بدون مكافآت؟", "Leave without rewards?", "Quitter sans récompense ?", "Ödülsüz çıkılsın mı?", "¿Salir sin premios?"} },
            { "motion_low", new[] {"حركة مخفّفة", "Reduced motion", "Mouvements réduits", "Az hareket", "Menos movimiento"} },
            { "motion_full", new[] {"حركة كاملة", "Full motion", "Mouvements normaux", "Tam hareket", "Movimiento completo"} },
            { "streak", new[] {"تتابع {0}", "Combo {0}", "Combo {0}", "Kombo {0}", "Combo {0}"} },
            { "unlocked_now", new[] {"فتحت {0}", "Unlocked {0}", "Débloqué : {0}", "{0} açıldı", "Desbloqueaste a {0}"} },
            { "title", new[] { "اهرب من أمك\nالحارة", "Run From Mom\nThe Neighbourhood", "Échappe à maman !\nLe quartier", "Annenden Kaç!\nMahalle", "¡Escapa de mamá!\nEl barrio" } },
            { "start_story", new[] { "يلا اهرب!", "Run!", "Cours !", "Koş!", "¡Corre!" } },
            { "start_skip", new[] { "ابدأ من الثانية 20", "Start at second 20", "Commencer à 20 s", "20. saniyeden başla", "Empezar en el segundo 20" } },
            { "start_endless", new[] { "جري بلا نهاية", "Endless run", "Course sans fin", "Sonsuz koşu", "Carrera infinita" } },
            { "start_daily", new[] { "تحدي اليوم", "Daily challenge", "Défi du jour", "Günlük görev", "Reto diario" } },
            { "code_hint", new[] { "كود تحدي من صاحبك", "A friend's challenge code", "Code défi d’un ami", "Arkadaşının kodu", "Código de un amigo" } },
            { "code_bad", new[] { "الكود مش صحيح", "That code isn't right", "Code incorrect", "Geçersiz kod", "Código incorrecto" } },
            { "challenge_code", new[] { "كود التحدي: {0}", "Challenge code: {0}", "Code du défi : {0}", "Yarış kodu: {0}", "Código del reto: {0}" } },
            { "daily_best", new[] { "أفضل نتيجة لتحدي اليوم {0} م (على جهازك)", "Today's best {0} m (on this phone)", "Record du jour sur ce téléphone : {0} m", "Bu cihazda günün rekoru: {0} m", "Récord de hoy en este móvil: {0} m" } },
            { "ghost_on", new[] { "شبحك من أحسن جرية بيجري معك", "Your best run's ghost runs with you", "Ton meilleur parcours te suit !", "En iyi koşunun hayaleti yanında!", "¡Te acompaña el fantasma de tu mejor carrera!" } },
            { "ghost_caught", new[] { "شبحك انمسك هون!", "Your ghost got caught here!", "Ton fantôme s’est fait attraper ici !", "Hayaletin burada yakalandı!", "¡Aquí atraparon a tu fantasma!" } },
            { "quality", new[] { "الرسم: {0}", "Graphics: {0}", "Graphismes : {0}", "Grafik: {0}", "Gráficos: {0}" } },
            { "quality_0", new[] { "خفيف", "light", "bas", "düşük", "bajos" } },
            { "quality_1", new[] { "متوسط", "medium", "moyens", "orta", "medios" } },
            { "quality_2", new[] { "عالي", "high", "élevés", "yüksek", "altos" } },
            { "lang_toggle", new[] { "الإعدادات", "Settings", "Réglages", "Ayarlar", "Ajustes" } },
            { "retry", new[] { "مرة كمان", "Again", "Rejouer", "Tekrar", "Otra vez" } },
            { "caught", new[] { "مسكتك!", "Gotcha!", "Je t’ai eu !", "Yakaladım!", "¡Te pillé!" } },
            { "new_best", new[] { "رقم جديد!", "New best!", "Nouveau record !", "Yeni rekor!", "¡Nuevo récord!" } },
            { "story_done", new[] { "وصلت لدار ستّك... بس أمك لسّا وراك!", "Made it to Grandma's... but Mom is still coming!", "Chez mamie… et maman te suit toujours !", "Anneannene geldin ama annen hâlâ peşinde!", "¡Llegaste a casa de la abuela y mamá sigue detrás!" } },
            { "countdown", new[] { "٣  ٢  ١  يلا!", "3  2  1  Go!", "3  2  1  Partez !", "3  2  1  Başla!", "3  2  1  ¡Ya!" } },
            { "story_result", new[] { "وصلت لدار ستّك!", "Made it to Grandma's!", "Te voilà chez mamie !", "Anneannene ulaştın!", "¡Llegaste a casa de la abuela!" } },
            { "best_score", new[] { "أفضل نتيجة {0}", "Best score {0}", "Record : {0}", "Rekor: {0}", "Récord: {0}" } },
            { "prank_bell", new[] { "المقلب: رنّيت الجرس", "Prank: you rang the bell", "Farce : tu as sonné", "Şaka: Zile bastın", "Broma: tocaste el timbre" } },
            { "route_stairs", new[] { "طلعت عالدرج!", "Up the stairs!", "Par les escaliers !", "Merdivenlerden yukarı!", "¡Por las escaleras!" } },
            { "route_market", new[] { "دخلت السوق!", "Into the market!", "Au marché !", "Pazara girdin!", "¡Al mercado!" } },
            { "who_mom", new[] { "الأم", "Mom", "Maman", "Anne", "Mamá" } },
            { "who_grandma", new[] { "الستّ", "Grandma", "Mamie", "Anneanne", "Abuela" } },
            { "who_boy", new[] { "الولد", "Boy", "Garçon", "Oğlan", "Niño" } },
            { "who_girl", new[] { "البنت", "Girl", "Fille", "Kız", "Niña" } },
            { "cue_move", new[] { "المس يمين أو شمال", "Tap right or left", "Touche à droite ou à gauche", "Sağa veya sola dokun", "Toca a la derecha o a la izquierda" } },
            { "cue_jump", new[] { "اسحب لفوق ونطّ فوق الصندوق", "Swipe up and jump the box", "Glisse vers le haut pour sauter la caisse", "Kutuyu aşmak için yukarı kaydır", "Desliza arriba para saltar la caja" } },
            { "cue_slide", new[] { "اسحب لتحت ومرّ من تحت السجادة", "Swipe down and slide under the rug", "Glisse vers le bas pour passer sous le tapis", "Halının altından geçmek için aşağı kaydır", "Desliza abajo para pasar bajo la alfombra" } },
            { "cue_dodge", new[] { "شفت ظل الشبشب؟ غيّر مسربك", "See the slipper's shadow? Change lane", "L’ombre de la tong ? Change de voie !", "Terliğin gölgesi mi? Şerit değiştir!", "¿Ves la sombra de la chancla? ¡Cambia de carril!" } },
            { "cue_bakery", new[] { "ريحة الخبز وصلت لآخر الحارة", "The bakery smell reached the end of the street", "Ça sent le pain dans toute la rue !", "Bütün sokak ekmek kokuyor!", "¡Toda la calle huele a pan!" } },
            { "cue_fork", new[] { "الدرج ولا السوق؟", "Stairs or market?", "Escaliers ou marché ?", "Merdiven mi, pazar mı?", "¿Escaleras o mercado?" } },
            { "cue_merge", new[] { "يمّا كيف سبقتيني؟", "Mom, how did you get ahead of me?", "Maman, comment tu m’as doublé ?", "Anne, beni nasıl geçtin?", "Mamá, ¿cómo me adelantaste?" } },
            { "cue_prank", new[] { "ترنّ الجرس وتهرب؟", "Ring the bell and run?", "Tu sonnes et tu files ?", "Zile basıp kaçıyor musun?", "¿Tocas el timbre y te vas?" } },
            { "cue_chase", new[] { "ولك تعال والله ما أضربك", "Come here, I promise I won't smack you", "Viens, promis, je ne te ferai rien !", "Gel, söz sana bir şey yapmam!", "¡Ven, prometo que no te haré nada!" } },
            { "cue_grandma", new[] { "وصلت لدار ستّك!", "Made it to Grandma's!", "Te voilà chez mamie !", "Anneannene ulaştın!", "¡Llegaste a casa de la abuela!" } },
            { "score", new[] { "النقاط {0}", "Score {0}", "Score {0}", "Puan {0}", "Puntos {0}" } },
            { "coins", new[] { "القطع {0}", "Coins {0}", "Pièces {0}", "Altın {0}", "Monedas {0}" } },
            { "distance", new[] { "المسافة {0} م", "Distance {0} m", "Distance {0} m", "Mesafe {0} m", "Distancia {0} m" } },
            { "best_distance", new[] { "أبعد مسافة {0} م", "Best {0} m", "Record {0} m", "Rekor {0} m", "Récord {0} m" } },
            { "banked", new[] { "قطعك كلها {0}", "All coins {0}", "Total : {0} pièces", "Toplam altın: {0}", "Total: {0} monedas" } },
            { "last_hit", new[] { "آخر خبطة: {0}", "Last hit: {0}", "Dernier choc : {0}", "Son çarpışma: {0}", "Último golpe: {0}" } },
            { "mood", new[] { "مزاج الأم: {0}", "Mom's mood: {0}", "Humeur de maman : {0}", "Annenin ruh hâli: {0}", "Humor de mamá: {0}" } },
            { "section_rooftop", new[] { "عالسطوح! شوف وين بتنزل", "Rooftops! Watch the landing", "Sur les toits ! Vise bien !", "Çatılardasın! İnişe dikkat!", "¡Azoteas! Cuidado al aterrizar" } },
            { "section_restaurant", new[] { "اختصر من المطعم؟", "Shortcut through the restaurant?", "Raccourci par le resto ?", "Lokantadan kestirelim mi?", "¿Atajo por el restaurante?" } },
            { "section_clothesline", new[] { "حبال الغسيل! انزل لتحت", "Washing lines! Slide under", "Du linge ! Baisse-toi !", "Çamaşır ipi! Eğil!", "¡Tendederos! ¡Agáchate!" } },
            { "section_courtyard", new[] { "استراحة بالحوش", "A breather in the courtyard", "Petite pause dans la cour", "Avluda kısa bir mola", "Un respiro en el patio" } },
            { "landing", new[] { "انزل هون", "Land here", "Atterris ici", "Buraya in", "Aterriza aquí" } },
            { "shortcut_bonus", new[] { "اختصار نظيف +30", "Clean shortcut +30", "Raccourci parfait +30", "Kusursuz kestirme +30", "Atajo perfecto +30" } },
            { "event_wedding", new[] { "عرس بالحارة! دبكة وزحمة", "A wedding in the street! Dabke and crowds", "Mariage de quartier ! Place à la dabké !", "Sokakta düğün var! Halaya dikkat!", "¡Boda en la calle! ¡Baile y gente!" } },
            { "event_cat", new[] { "بسّة قطعت الطريق!", "Cat crossing!", "Un chat traverse !", "Kedi geçiyor!", "¡Cruza un gato!" } },
            { "event_aunt", new[] { "خالتك انضمّت للمطاردة!", "Your aunt joined the chase!", "Ta tante te poursuit aussi !", "Teyzen de peşinde!", "¡Tu tía también te persigue!" } },
            { "event_uncle", new[] { "وعمّك كمان!", "Your uncle too!", "Et ton oncle aussi !", "Amcan da geldi!", "¡Y tu tío también!" } },
            { "event_dad_helper", new[] { "أبوك مسك أمك شوي", "Dad is holding Mom back", "Papa retient maman", "Baban anneni oyalıyor", "Papá distrae a mamá" } },
            { "event_dad_betrayal", new[] { "أبوك دلّها عليك!", "Dad gave you away!", "Papa t’a dénoncé !", "Baban yerini söyledi!", "¡Papá te delató!" } },
            { "event_school", new[] { "طلعة المدارس!", "School's out!", "Sortie des classes !", "Okul çıkışı!", "¡Salida del colegio!" } },
            { "event_rain", new[] { "شتا! الأرض بتلمع", "Rain! The street is shining", "Il pleut, la rue brille !", "Yağmur! Sokak parlıyor!", "¡Llueve! La calle brilla" } },
            { "event_blackout", new[] { "قطعت الكهربا!", "Power cut!", "Coupure de courant !", "Elektrikler kesildi!", "¡Apagón!" } },
            { "event_fruit", new[] { "البطيخ هرب من البسطة!", "Runaway fruit!", "Pastèque en fuite !", "Karpuz kaçıyor!", "¡Sandía a la fuga!" } },
            { "start_room", new[] { "غرفتي", "My room", "Ma chambre", "Odam", "Mi cuarto" } },
            { "mission_Metres", new[] { "اركض {0} متر بجولة وحدة", "Run {0} m in one run", "Parcours {0} m en une course", "Tek koşuda {0} m git", "Recorre {0} m en una carrera" } },
            { "mission_Coins", new[] { "اجمع {0} قطعة بجولة وحدة", "Collect {0} coins in one run", "Ramasse {0} pièces en une course", "Tek koşuda {0} altın topla", "Recoge {0} monedas en una carrera" } },
            { "mission_Combo", new[] { "وصّل كومبو {0}", "Reach a {0} combo", "Atteins un combo de {0}", "{0} kombo yap", "Consigue un combo de {0}" } },
            { "mission_Powers", new[] { "خذ {0} من القوى الخاصة", "Take {0} power-ups", "Ramasse {0} bonus", "{0} güçlendirici al", "Recoge {0} poderes" } },
            { "mission_Mischief", new[] { "اعمل {0} مقلب", "Pull {0} pranks", "Fais {0} farces", "{0} şaka yap", "Haz {0} bromas" } },
            { "mission_Clean", new[] { "اركض {0} متر بدون ولا ضربة", "Run {0} m without a hit", "Parcours {0} m sans choc", "Çarpmadan {0} m koş", "Corre {0} m sin golpes" } },
            { "missions_title", new[] { "المهمات", "Missions", "Missions", "Görevler", "Misiones" } },
            { "mission_line", new[] { "{0}  (+{1} قطعة)", "{0}  (+{1} coins)", "{0} (+{1} pièces)", "{0} (+{1} altın)", "{0} (+{1} monedas)" } },
            { "mission_met", new[] { "مهمة خلصت: {0}  +{1} قطعة", "Mission done: {0}  +{1} coins", "Mission réussie : {0} +{1} pièces", "Görev tamamlandı: {0} +{1} altın", "Misión cumplida: {0} +{1} monedas" } },
            { "outfit_classic", new[] { "الطقم الأصلي", "Classic", "Classique", "Klasik", "Clásico" } },
            { "outfit_school", new[] { "مريول المدرسة", "School uniform", "Uniforme scolaire", "Okul forması", "Uniforme escolar" } },
            { "outfit_football", new[] { "طقم الكورة", "Football kit", "Maillot de foot", "Futbol forması", "Equipación de fútbol" } },
            { "outfit_night", new[] { "طقم الليل", "Night runner", "Course de nuit", "Gece koşusu", "Carrera nocturna" } },
            { "outfit_golden", new[] { "الطقم الذهبي", "Golden", "Tenue dorée", "Altın kıyafet", "Conjunto dorado" } },
            { "outfit_next", new[] { "الطقم: {0}", "Outfit: {0}", "Tenue : {0}", "Kıyafet: {0}", "Conjunto: {0}" } },
            { "outfit_wear", new[] { "البسه", "Wear it", "Enfiler", "Giy", "Usar" } },
            { "outfit_worn", new[] { "لابسه", "Wearing", "Équipée", "Giyildi", "En uso" } },
            { "outfit_buy", new[] { "اشتريه بـ {0} قطعة", "Buy for {0} coins", "Acheter pour {0} pièces", "{0} altına al", "Comprar por {0} monedas" } },
            { "start_mom", new[] { "العب دور الأم", "Play as Mom", "Jouer la maman", "Anne ol", "Jugar como mamá" } },
            { "chase_start", new[] { "امسكيه قبل ما يوصل باب المدرسة!", "Catch him before the school gate!", "Attrape-le avant l’école !", "Okula varmadan yakala!", "¡Atrápalo antes del colegio!" } },
            { "chase_won", new[] { "مسكتيه! بوسة وقرصة أذن", "Caught him! A hug and an ear pinch", "Attrapé ! Un gros câlin !", "Yakaladın! Kocaman sarıl!", "¡Lo atrapaste! ¡Un abrazo!" } },
            { "chase_lost", new[] { "وصل المدرسة قبلك!", "He made it to school first!", "Il est arrivé avant toi !", "Okula senden önce vardı!", "¡Llegó al colegio antes que tú!" } },
            { "chase_gap", new[] { "{0} متر", "{0} m", "{0} m", "{0} m", "{0} m" } },
            { "chase_best", new[] { "أسرع مسكة: {0} ثانية", "Fastest catch: {0} s", "Record de capture : {0} s", "En hızlı yakalama: {0} sn", "Mejor captura: {0} s" } },
            { "chase_time", new[] { "مسكتيه بـ {0} ثانية", "Caught in {0} s", "Attrapé en {0} s", "{0} sn içinde yakaladın", "Captura en {0} s" } },
            { "escape_chapter", new[] { "فلت منها هالمرة! بس الحارة لسا طويلة", "Got away this time! But the lane goes on", "Tu as filé, mais la rue continue !", "Kurtuldun ama yol uzun!", "¡Escapaste, pero la calle sigue!" } },
            { "district_0", new[] { "الحارة القديمة", "The old lane", "La vieille ruelle", "Eski sokak", "El callejón" } },
            { "district_1", new[] { "حي البحر", "The seaside quarter", "Le front de mer", "Sahil mahallesi", "Barrio costero" } },
            { "district_2", new[] { "سوق الخضرة", "The green market", "Le marché aux légumes", "Sebze pazarı", "Mercado de verduras" } },
            { "replay", new[] { "شوف آخر 10 ثواني", "Watch the last 10 s", "Revoir les 10 dernières secondes", "Son 10 saniyeyi izle", "Ver los últimos 10 s" } },
            { "replay_on", new[] { "إعادة بالبطيء", "Slow-motion replay", "Ralenti", "Ağır çekim", "Cámara lenta" } },
            { "room_back", new[] { "رجوع", "Back", "Retour", "Geri", "Volver" } },
            { "room_coins", new[] { "قطعك: {0}", "Coins: {0}", "Pièces : {0}", "Altın: {0}", "Monedas: {0}" } },
            { "room_blanket", new[] { "حرام جديد", "New blanket", "Nouvelle couverture", "Yeni battaniye", "Manta nueva" } },
            { "room_poster", new[] { "بوستر عالحيط", "Wall poster", "Affiche murale", "Duvar posteri", "Póster" } },
            { "room_starlamp", new[] { "لمبة نجوم", "Star lamp", "Lampe étoilée", "Yıldızlı lamba", "Lámpara de estrellas" } },
            { "room_buy", new[] { "{0} - {1} قطعة", "{0} - {1} coins", "{0} : {1} pièces", "{0} - {1} altın", "{0} - {1} monedas" } },
            { "room_owned", new[] { "{0} (عندك)", "{0} (owned)", "{0} (acquis)", "{0} (sende var)", "{0} (en propiedad)" } },
            { "room_need", new[] { "بدك قطع أكثر", "You need more coins", "Pas assez de pièces", "Altın yetersiz", "Faltan monedas" } },
            { "room_trophies", new[] { "كؤوس: {0} من 3   البسّة: {1}", "Trophies: {0} of 3   Cat: {1}", "Trophées : {0}/3   Chat : {1}", "Kupalar: {0}/3   Kedi: {1}", "Trofeos: {0}/3   Gato: {1}" } },
            { "room_cat_yes", new[] { "عندك", "moved in", "installé", "yerleşti", "en casa" } },
            { "room_cat_no", new[] { "بعد 10 جريات", "after 10 runs", "après 10 courses", "10 koşudan sonra", "tras 10 carreras" } },
            { "mischief_football", new[] { "شوطت الطابة! +25", "Kicked the ball! +25", "Tir au but ! +25", "Şut! +25", "¡Disparo! +25" } },
            { "mischief_splash", new[] { "طرطشت المي! +25", "Splash! +25", "Éclaboussure ! +25", "Su sıçrattın! +25", "¡Salpicón! +25" } },
            { "mischief_doorbell", new[] { "رنّيت الجرس وهربت! +25", "Ding-dong dash! +25", "Sonne et file ! +25", "Zile basıp kaçtın! +25", "¡Toca y corre! +25" } },
            { "boil_over", new[] { "أمك فاضت! ديير بالك", "Mom is boiling over! Careful", "Maman explose ! Attention !", "Annen köpürdü! Dikkat!", "¡Mamá explota! ¡Cuidado!" } },
            { "milestone", new[] { "{0} متر! كمّل", "{0} m! Keep going", "{0} m ! Continue !", "{0} m! Devam!", "¡{0} m! ¡Sigue!" } },
            { "power_Grandma", new[] { "ستّك بتحميك!", "Grandma has your back!", "Mamie te protège !", "Anneannen seni koruyor!", "¡La abuela te protege!" } },
            { "power_Phone", new[] { "أمك ردّت عالتلفون!", "Mom took a phone call!", "Maman répond au téléphone !", "Annen telefona baktı!", "¡Mamá contestó el teléfono!" } },
            { "power_Shawarma", new[] { "شاورما! نقاط دبل", "Shawarma! Double points", "Chawarma ! Points doublés", "Şavurma! Çift puan", "¡Shawarma! Puntos dobles" } },
            { "power_Carpet", new[] { "البساط الطاير!", "Flying carpet!", "Tapis volant !", "Uçan halı!", "¡Alfombra voladora!" } },
            { "power_Backpack", new[] { "الشنتة بتحميك من ضربة", "Backpack blocks one hit", "Le sac bloque un choc", "Çanta bir darbeyi engeller", "La mochila bloquea un golpe" } },
            { "power_Soap", new[] { "زحلقة صابون!", "Soap slide!", "Glissade savonnée !", "Sabun kaydırağı!", "¡Resbalón de jabón!" } },
            { "power_Cat", new[] { "البسّة رح تلهي الشبشب", "The cat will distract the slipper", "Le chat détourne la tong", "Kedi terliği oyalayacak", "El gato distrae la chancla" } },
            { "power_block", new[] { "انحميت!", "Blocked!", "Coup bloqué !", "Engellendi!", "¡Bloqueado!" } },
            { "haz_Box", new[] { "صندوق", "box", "caisse", "kutu", "caja" } },
            { "haz_Rug", new[] { "سجادة", "rug", "tapis", "halı", "alfombra" } },
            { "haz_Wall", new[] { "عربة", "cart", "chariot", "araba", "carrito" } },
            { "haz_Throw", new[] { "الشبشب", "the slipper", "tong", "terlik", "chancla" } },
            { "haz_Melon", new[] { "بطيخة", "melon", "pastèque", "karpuz", "sandía" } },
            { "haz_RoofGap", new[] { "فتحة بين السطوح", "gap between roofs", "vide entre les toits", "çatı boşluğu", "hueco entre azoteas" } },
            { "haz_Laundry", new[] { "حبل غسيل", "washing line", "fil à linge", "çamaşır ipi", "tendedero" } },
            { "haz_Cat", new[] { "بسّة", "cat", "chat", "kedi", "gato" } },
            { "haz_Stall", new[] { "بسطة العرس", "wedding stall", "stand de mariage", "düğün tezgâhı", "puesto de boda" } },
            { "haz_Crowd", new[] { "حاجز المدرسة", "school barrier", "barrière de l’école", "okul bariyeri", "barrera escolar" } },
            { "mood_0", new[] { "رايقة", "calm", "calme", "sakin", "tranquila" } },
            { "mood_1", new[] { "شاكّة", "suspicious", "méfiante", "şüpheli", "desconfiada" } },
            { "mood_2", new[] { "معصّبة", "annoyed", "agacée", "sinirli", "molesta" } },
            { "mood_3", new[] { "غضبانة", "angry", "en colère", "kızgın", "enfadada" } },
            { "mood_4", new[] { "فاضت", "boiling over", "furieuse", "öfkeli", "furiosa" } },
            { "choose", new[] { "اختر لغتك", "Choose your language", "Choisis ta langue", "Dilini seç", "Elige tu idioma" } },
            { "heroes", new[] { "الأبطال", "Heroes", "Héros", "Kahramanlar", "Héroes" } },
            { "menu", new[] { "الرئيسية", "Menu", "Menu", "Menü", "Menú" } },
            { "open", new[] { "مفتوح", "Unlocked", "Débloqué", "Açık", "Desbloqueado" } },
            { "metres", new[] { "{0} من {1} متر", "{0} / {1} m", "{0} / {1} m", "{0} / {1} m", "{0} / {1} m" } },
            { "free_perk", new[] { "القدرات في الجري الحر", "Perks in free endless runs", "Bonus en course libre", "Serbest koşuda yetenekler", "Ventajas en carrera libre" } },
            { "equip", new[] { "اختيار", "Select", "Choisir", "Seç", "Elegir" } },
            { "confirm", new[] { "تأكيد مقابل {0} قطعة", "Confirm for {0} coins", "Confirmer pour {0} pièces", "{0} altına onayla", "Confirmar por {0} monedas" } },
            { "test_ad", new[] { "محاكاة إعلان", "Test ad", "Pub test", "Test reklamı", "Anuncio de prueba" } },
            { "demo", new[] { "تجربة", "Demo", "Démo", "Deneme", "Prueba" } },
            { "sound_on", new[] { "الصوت مفعّل", "Sound on", "Son activé", "Ses açık", "Sonido activado" } },
            { "sound_off", new[] { "الصوت مغلق", "Sound off", "Son coupé", "Ses kapalı", "Sonido desactivado" } },
            { "perk_0", new[] { "متوازن", "Balanced", "Équilibré", "Dengeli", "Equilibrado" } },
            { "perk_1", new[] { "يجمع من المسرب المجاور", "Collect adjacent coins", "Pièces des voies voisines", "Yan şeritlerden altın toplar", "Recoge monedas del carril vecino" } },
            { "perk_2", new[] { "بداية أسرع ٧٪", "+7% starting speed", "Vitesse initiale +7 %", "Başlangıç hızı +%7", "Velocidad inicial +7 %" } },
            { "perk_3", new[] { "قفزة أعلى ١٨٪", "+18% jump height", "Saut 18 % plus haut", "%18 daha yüksek zıplar", "Salto un 18 % más alto" } },
            { "perk_4", new[] { "تبديل المسرب بوقت أقل ٢٠٪", "20% shorter lane change", "Changement de voie 20 % plus court", "Şerit değiştirme süresi %20 kısa", "Cambia de carril en un 20 % menos de tiempo" } },
            { "perk_5", new[] { "يحميك من أول عائق", "Block first obstacle", "Bloque le premier obstacle", "İlk engeli savuşturur", "Bloquea el primer obstáculo" } },
            { "perk_6", new[] { "بساط أطول ٢٥٪", "+25% carpet time", "Tapis volant +25 % de durée", "Halı süresi +%25", "La alfombra dura un 25 % más" } },
            { "perk_7", new[] { "عملات إضافية ١٥٪", "+15% coins", "Pièces +15 %", "%15 ek altın", "15 % más monedas" } },
            { "perk_8", new[] { "متوازنة", "Balanced", "Équilibrée", "Dengeli", "Equilibrada" } },
            { "perk_9", new[] { "قفز وانزلاق أطول ٢٠٪", "+20% jump and slide time", "Saut et glissade +20 % de durée", "Zıplama ve kayma süresi +%20", "Salto y deslizamiento un 20 % más largos" } },
            { "perk_10", new[] { "تحذير أبكر بنصف ثانية", "0.5s earlier warning", "Alerte 0,5 s plus tôt", "Yarım saniye erken uyarı", "Aviso 0,5 s antes" } },
            { "perk_11", new[] { "ضرر أقل ٣٠٪", "30% less damage", "Dégâts réduits de 30 %", "%30 daha az hasar", "30 % menos daño" } },
            { "perk_12", new[] { "حماية وقت المطر", "Rain protection", "Protection sous la pluie", "Yağmurda korunur", "Protección bajo la lluvia" } },
            { "perk_13", new[] { "نجاة أخيرة مرة واحدة", "One last escape", "Une dernière chance", "Son bir şans", "Una última oportunidad" } },
            { "perk_14", new[] { "نقاط مضاعفة لتفادي الرمية", "Double throw dodge score", "Points doublés en esquivant la tong", "Terlikten kaçınca çift puan", "Puntos dobles al esquivar la chancla" } },
            { "perk_15", new[] { "قفزة ثانية كل ١٥ ثانية", "Air jump every 15s", "Double saut toutes les 15 s", "15 saniyede bir çift zıplama", "Doble salto cada 15 s" } },
            { "voice_m01", new[] { "ولك تعال والله ما أضربك", "Come here! I promise I won't smack you!", "Viens, promis, je ne te ferai rien !", "Gel, söz sana bir şey yapmam!", "¡Ven, prometo que no te haré nada!" } },
            { "voice_m02", new[] { "كل هالدرج عشانك؟", "All these stairs for you?", "Toutes ces marches pour toi ?", "Senin için bu kadar merdiven mi çıktım?", "¿Tantas escaleras por ti?" } },
            { "voice_m03", new[] { "يا خالتي سكّري عليه الطريق!", "Block the way for me!", "Bloque le passage !", "Teyze, yolunu kes!", "¡Córtale el paso!" } },
            { "voice_k01", new[] { "يمّا كيف سبقتيني؟", "Mom how did you get here first?", "Maman, comment tu es arrivée avant moi ?", "Anne, nasıl benden önce geldin?", "Mamá, ¿cómo llegaste antes que yo?" } },
            { "voice_m04", new[] { "أنا اللي علّمتك هالطريق!", "I taught you that shortcut!", "C’est moi qui t’ai montré le raccourci !", "O kestirmeyi sana ben öğrettim!", "¡Yo te enseñé ese atajo!" } },
            { "voice_m05", new[] { "ناقصنا كمان الجيران؟", "Now the neighbors too?", "Les voisins aussi, maintenant ?", "Şimdi de komşular mı?", "¿Ahora también los vecinos?" } },
            { "voice_g01", new[] { "خلّيه بحاله لسه ما تغدّى!", "Leave him alone! He hasn't had lunch!", "Laisse-le, il n’a pas encore déjeuné !", "Bırak çocuğu, daha öğle yemeğini yemedi!", "¡Déjalo, aún no ha comido!" } },
            { "voice_g02", new[] { "خلّيها بحالها لسه ما تغدّت!", "Leave her alone! She hasn't had lunch!", "Laisse-la, elle n’a pas encore déjeuné !", "Bırak kızı, daha öğle yemeğini yemedi!", "¡Déjala, aún no ha comido!" } },
        };

        public static readonly string[] NativeNames = {"العربية","English","Français","Türkçe","Español"};
        public static Lang Language(int index) => (uint)index<5u ? (Lang)index : Lang.Ar;
        public static IEnumerable<string> Keys => T.Keys;

        public static string Get(string key, Lang lang)
        {
            if (!T.TryGetValue(key, out var v)) return key;
            return v[(uint)lang < 5u ? (int)lang : 0];
        }

        public static string Format(string key, Lang lang, object arg) => string.Format(CultureInfo.InvariantCulture, Get(key, lang), arg);

        /// Banner key for an event fired by EndlessDirector ("event:wedding", "event:dad:helper"), or null.
        public static string ForEvent(string firedEvent)
        {
            if (firedEvent == null || !firedEvent.StartsWith("event:")) return null;
            var k = "event_" + firedEvent.Substring(6).Replace(':', '_');
            return T.ContainsKey(k) ? k : null;
        }

        /// Banner key when a section starts ("section:rooftop:intense"), or null for plain streets.
        public static string ForSection(string firedEvent)
        {
            if (firedEvent == null || !firedEvent.StartsWith("section:")) return null;
            var rest = firedEvent.Substring(8); int c = rest.IndexOf(':');
            var k = "section_" + (c < 0 ? rest : rest.Substring(0, c));
            return T.ContainsKey(k) ? k : null;
        }
    }
}
