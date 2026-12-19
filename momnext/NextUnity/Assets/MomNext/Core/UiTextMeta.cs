using System.Collections.Generic;

namespace MomNext.Core
{
    /// The meta screens (round v4: box, key, chest, gems, daily shop, pass, weekly event, big challenge, streak, friends,
    /// league, record line, stats, beat-my-score, Mom's fridge, story steps) in all five languages: Arabic, English, Spanish,
    /// French, Turkish (the order of Lang). Written to read the same for a boy or a girl.
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> ME5 = new Dictionary<string, string[]>
        {
            // ---------- the hub ----------
            { "me_hub", new[] { "كل يوم", "Every day", "Cada día", "Chaque jour", "Her gün" } },
            { "me_hub_btn", new[] { "يوميات", "Daily", "Diario", "Du jour", "Günlük" } },
            { "me_open", new[] { "افتح", "Open", "Abrir", "Ouvrir", "Aç" } },
            { "me_ready", new[] { "جاهز!", "Ready!", "¡Listo!", "Prêt !", "Hazır!" } },
            { "me_done_today", new[] { "خلص لليوم، ارجع بكرا", "Done for today, come back tomorrow", "Hecho por hoy, vuelve mañana", "Fini pour aujourd’hui, reviens demain", "Bugünlük bitti, yarın gel" } },
            { "me_need_gems", new[] { "الجواهر ما بتكفي", "Not enough gems", "No tienes gemas suficientes", "Pas assez de gemmes", "Yeterli mücevher yok" } },
            { "me_need_coins", new[] { "المصاري ما بتكفي", "Not enough coins", "No tienes monedas suficientes", "Pas assez de pièces", "Yeterli altın yok" } },
            { "me_got", new[] { "أخذت: {0}", "You got: {0}", "Conseguiste: {0}", "Tu as eu : {0}", "Kazandın: {0}" } },

            // ---------- prizes and items ----------
            { "me_prize_coins", new[] { "{0} قطعة", "{0} coins", "{0} monedas", "{0} pièces", "{0} altın" } },
            { "me_prize_gems", new[] { "{0} جوهرة", "{0} gems", "{0} gemas", "{0} gemmes", "{0} mücevher" } },
            { "me_prize_items", new[] { "{0} ×{1}", "{0} ×{1}", "{0} ×{1}", "{0} ×{1}", "{0} ×{1}" } },
            { "me_item_key", new[] { "مفتاح", "Key", "Llave", "Clé", "Anahtar" } },

            // ---------- in the run ----------
            { "me_cue_box", new[] { "صندوق مفاجأة! بنفتحه بالآخر", "Surprise box! We open it at the end", "¡Caja sorpresa! La abrimos al final", "Boîte surprise ! On l’ouvre à la fin", "Sürpriz kutu! Sonunda açacağız" } },
            { "me_cue_key", new[] { "مفتاح! ({0}/{1}) لصندوق ستّك الكبير", "A key! ({0}/{1}) for Teta’s big chest", "¡Una llave! ({0}/{1}) para el gran cofre de la abuela", "Une clé ! ({0}/{1}) pour le grand coffre de Mamie", "Bir anahtar! ({0}/{1}) ninenin büyük sandığı için" } },
            { "me_cue_token", new[] { "{0}! النقاط ×{1}", "{0}! Score ×{1}", "¡{0}! Puntos ×{1}", "{0} ! Score ×{1}", "{0}! Puan ×{1}" } },
            { "me_cue_event", new[] { "{0}: لمّ {1} وكبّر نقاطك!", "{0}: grab the {1} for more points!", "{0}: ¡coge {1} para más puntos!", "{0} : attrape des {1} pour plus de points !", "{0}: daha çok puan için {1} topla!" } },
            { "me_cue_helped", new[] { "ماما تعبت من هالفصل... معك سبقة!", "Mom is worn out by this chapter... you get a head start!", "Mamá está agotada de este capítulo... ¡sales con ventaja!", "Maman est épuisée par ce chapitre... tu pars avec de l’avance !", "Annem bu bölümden yoruldu... önden başlıyorsun!" } },

            // ---------- the surprise box and the big chest ----------
            { "me_box_title", new[] { "صناديق المفاجأة", "Surprise boxes", "Cajas sorpresa", "Boîtes surprise", "Sürpriz kutular" } },
            { "me_box_tap", new[] { "المس الصندوق لتفتحه", "Tap the box to open it", "Toca la caja para abrirla", "Touche la boîte pour l’ouvrir", "Açmak için kutuya dokun" } },
            { "me_box_count", new[] { "لقيت {0} صندوق بهالجرية", "You found {0} boxes this run", "Encontraste {0} cajas en esta carrera", "Tu as trouvé {0} boîtes dans cette course", "Bu koşuda {0} kutu buldun" } },
            { "me_box_open_all", new[] { "افتحهم!", "Open them!", "¡Ábrelas!", "Ouvre-les !", "Aç onları!" } },
            { "me_box_collect", new[] { "خذهم", "Collect", "Recoger", "Récupérer", "Al" } },
            { "me_chest", new[] { "صندوق ستّك الكبير", "Teta’s big chest", "El gran cofre de la abuela", "Le grand coffre de Mamie", "Ninenin büyük sandığı" } },
            { "me_chest_keys", new[] { "المفاتيح: {0}/{1}", "Keys: {0}/{1}", "Llaves: {0}/{1}", "Clés : {0}/{1}", "Anahtarlar: {0}/{1}" } },
            { "me_chest_need", new[] { "دوّر عالمفاتيح بالجريات، بتطلع مرة كل كم جرية", "Look for keys in your runs: one turns up every few runs", "Busca llaves en tus carreras: aparece una cada pocas", "Cherche des clés dans tes courses : il en apparaît une de temps en temps", "Koşularında anahtar ara: birkaç koşuda bir çıkar" } },
            { "me_chest_open", new[] { "افتح الصندوق", "Open the chest", "Abrir el cofre", "Ouvrir le coffre", "Sandığı aç" } },
            { "me_chest_inside", new[] { "جوّاته: مصاري كثير، جواهر وصندوق مميز", "Inside: lots of coins, gems and a premium chest", "Dentro: muchas monedas, gemas y un cofre premium", "Dedans : plein de pièces, des gemmes et un coffre premium", "İçinde: bolca altın, mücevher ve özel sandık" } },
            { "me_chest_buy_key", new[] { "مفتاح بـ {0} جوهرة", "A key for {0} gems", "Una llave por {0} gemas", "Une clé pour {0} gemmes", "{0} mücevhere anahtar" } },

            // ---------- the daily shop ----------
            { "me_shop", new[] { "دكانة أبو العبد", "Abu Abed’s corner shop", "La tiendita de Abu Abed", "La petite boutique d’Abou Abed", "Ebu Abed’in bakkalı" } },
            { "me_shop_sub", new[] { "عروض جديدة كل يوم", "New offers every day", "Ofertas nuevas cada día", "De nouvelles offres chaque jour", "Her gün yeni fırsatlar" } },
            { "me_shop_free", new[] { "ببلاش بإعلان", "Free with an ad", "Gratis con un anuncio", "Gratuit avec une pub", "Reklamla bedava" } },
            { "me_shop_bought", new[] { "اشتريته", "Bought", "Comprado", "Acheté", "Alındı" } },
            { "me_shop_was", new[] { "بدل {0} · -{1}%", "was {0} · -{1}%", "antes {0} · -{1}%", "au lieu de {0} · -{1}%", "önce {0} · -{1}%" } },
            { "me_shop_reroll", new[] { "عروض ثانية ({0} جوهرة)", "New offers ({0} gems)", "Otras ofertas ({0} gemas)", "Autres offres ({0} gemmes)", "Yeni fırsatlar ({0} mücevher)" } },
            { "me_shop_tomorrow", new[] { "بتتغيّر العروض بكرا الصبح", "The offers change tomorrow morning", "Las ofertas cambian mañana por la mañana", "Les offres changent demain matin", "Fırsatlar yarın sabah değişir" } },

            // ---------- the big daily challenge ----------
            { "me_big", new[] { "التحدي الكبير", "The big challenge", "El gran desafío", "Le grand défi", "Büyük meydan okuma" } },
            { "me_big_metres", new[] { "اجري {0} م اليوم", "Run {0} m today", "Corre {0} m hoy", "Cours {0} m aujourd’hui", "Bugün {0} m koş" } },
            { "me_big_coins", new[] { "لمّ {0} قطعة اليوم", "Collect {0} coins today", "Junta {0} monedas hoy", "Ramasse {0} pièces aujourd’hui", "Bugün {0} altın topla" } },
            { "me_big_dodges", new[] { "زوغ من {0} شبشب اليوم", "Dodge {0} slippers today", "Esquiva {0} zapatillas hoy", "Esquive {0} chaussons aujourd’hui", "Bugün {0} terlikten kaç" } },
            { "me_big_jumps", new[] { "نطّ {0} نطّة اليوم", "Jump {0} times today", "Salta {0} veces hoy", "Saute {0} fois aujourd’hui", "Bugün {0} kez zıpla" } },
            { "me_big_runs", new[] { "العب {0} جريات اليوم", "Play {0} runs today", "Juega {0} carreras hoy", "Joue {0} courses aujourd’hui", "Bugün {0} koşu oyna" } },
            { "me_big_small", new[] { "وكمان خلّص تحدي اليوم الصغير", "And finish today’s small challenge too", "Y termina también el desafío pequeño de hoy", "Et termine aussi le petit défi du jour", "Bugünün küçük görevini de bitir" } },
            { "me_big_small_ok", new[] { "تحدي اليوم الصغير: خلص ✓", "Today’s small challenge: done ✓", "Desafío pequeño de hoy: hecho ✓", "Petit défi du jour : fait ✓", "Bugünün küçük görevi: tamam ✓" } },
            { "me_big_prize", new[] { "الجائزة الكبيرة: {0}", "Big prize: {0}", "Gran premio: {0}", "Gros lot : {0}", "Büyük ödül: {0}" } },
            { "me_big_claim", new[] { "خذ الجائزة", "Take the prize", "Coger el premio", "Prendre le prix", "Ödülü al" } },
            { "me_big_paid", new[] { "أخذت جائزة اليوم الكبيرة!", "You took today’s big prize!", "¡Ya cogiste el gran premio de hoy!", "Tu as pris le gros lot du jour !", "Bugünün büyük ödülünü aldın!" } },
            { "me_big_progress", new[] { "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}", "{0}/{1}" } },

            // ---------- the play streak ----------
            { "me_streak", new[] { "أيام ورا بعض", "Days in a row", "Días seguidos", "Jours d’affilée", "Art arda günler" } },
            { "me_streak_days", new[] { "{0} يوم ورا بعض", "{0} days in a row", "{0} días seguidos", "{0} jours d’affilée", "Art arda {0} gün" } },
            { "me_streak_best", new[] { "أطول سلسلة: {0}", "Longest streak: {0}", "Racha más larga: {0}", "Plus longue série : {0}", "En uzun seri: {0}" } },
            { "me_streak_next", new[] { "بعد {0} يوم: {1}", "In {0} days: {1}", "En {0} días: {1}", "Dans {0} jours : {1}", "{0} gün sonra: {1}" } },
            { "me_streak_today", new[] { "اليوم انحسب ✓", "Today counted ✓", "Hoy cuenta ✓", "Aujourd’hui compté ✓", "Bugün sayıldı ✓" } },
            { "me_streak_play", new[] { "العب جرية اليوم عشان ما تنقطع", "Play a run today to keep it going", "Juega una carrera hoy para no perderla", "Joue une course aujourd’hui pour la garder", "Seri bozulmasın diye bugün bir koşu oyna" } },
            { "me_streak_broken", new[] { "يا خسارة! فاتك يوم. رجّع سلسلة الـ{0} يوم", "Oh no, you missed a day! Get your {0}-day streak back", "¡Vaya, te saltaste un día! Recupera tu racha de {0} días", "Oh non, tu as raté un jour ! Récupère ta série de {0} jours", "Eyvah, bir gün kaçırdın! {0} günlük serini geri al" } },
            { "me_streak_ad", new[] { "رجّعها بإعلان", "Get it back with an ad", "Recupérala con un anuncio", "Récupère-la avec une pub", "Reklamla geri al" } },
            { "me_streak_gems", new[] { "بـ {0} جوهرة", "For {0} gems", "Por {0} gemas", "Pour {0} gemmes", "{0} mücevhere" } },
            { "me_streak_back", new[] { "رجعت السلسلة: {0} يوم!", "Streak back: {0} days!", "¡Racha recuperada: {0} días!", "Série récupérée : {0} jours !", "Seri geri geldi: {0} gün!" } },

            // ---------- Mom's fridge ----------
            { "me_fridge", new[] { "تلاجة الماما", "Mom’s fridge", "La nevera de mamá", "Le frigo de maman", "Annemin buzdolabı" } },
            { "me_fridge_sub", new[] { "اختار صحن واحد من التلاتة... شو مخبّية؟", "Pick one of the three... what’s she hiding?", "Elige uno de los tres... ¿qué esconde?", "Choisis-en un sur trois... qu’est-ce qu’elle cache ?", "Üçünden birini seç... ne saklıyor?" } },
            { "me_fridge_done", new[] { "فتحت التلاجة اليوم. بكرا في صحون جديدة", "You opened the fridge today. New dishes tomorrow", "Ya abriste la nevera hoy. Mañana hay platos nuevos", "Tu as ouvert le frigo aujourd’hui. De nouveaux plats demain", "Bugün buzdolabını açtın. Yarın yeni tabaklar" } },
            { "me_fridge_got", new[] { "لقيت: {0}!", "You found: {0}!", "Encontraste: {0}!", "Tu as trouvé : {0} !", "Buldun: {0}!" } },
            { "me_fridge_other", new[] { "وبالباقي كان: {0}", "And the others had: {0}", "Y en los otros había: {0}", "Et dans les autres : {0}", "Diğerlerinde: {0}" } },
            { "me_dish_0", new[] { "طنجرة مقلوبة", "Pot of maqluba", "Olla de maqluba", "Marmite de maqlouba", "Makluba tenceresi" } },
            { "me_dish_1", new[] { "صحن ملفوف بالقصدير", "Plate wrapped in foil", "Plato envuelto en papel de aluminio", "Assiette sous papier alu", "Folyoya sarılı tabak" } },
            { "me_dish_2", new[] { "علبة بلاستيك مسكّرة", "Closed plastic box", "Táper cerrado", "Boîte en plastique fermée", "Kapalı plastik kap" } },
            { "me_dish_3", new[] { "جاط حمّص", "Bowl of hummus", "Cuenco de hummus", "Bol de houmous", "Humus kâsesi" } },
            { "me_dish_4", new[] { "كاسة لبن", "Glass of yoghurt drink", "Vaso de yogur", "Verre de lait fermenté", "Bir bardak ayran" } },
            { "me_dish_5", new[] { "صينية كنافة", "Tray of knafeh", "Bandeja de knafeh", "Plateau de knafé", "Künefe tepsisi" } },

            // ---------- the weekly event ----------
            { "me_ev", new[] { "حدث الأسبوع", "This week’s event", "Evento de la semana", "L’événement de la semaine", "Haftanın etkinliği" } },
            { "me_ev_cats", new[] { "أسبوع البسس", "Cats week", "Semana de los gatos", "Semaine des chats", "Kedi haftası" } },
            { "me_ev_cats_sub", new[] { "البسس مالية الحارة! لمّ السمك", "Cats all over the street! Grab the fish", "¡Gatos por toda la calle! Coge los peces", "Des chats partout dans la rue ! Attrape les poissons", "Sokak kedi dolu! Balıkları topla" } },
            { "me_ev_football", new[] { "أسبوع الطابة", "Football week", "Semana del fútbol", "Semaine du foot", "Futbol haftası" } },
            { "me_ev_football_sub", new[] { "الطابات بتتدحرج بكل مكان! لمّ الطابات", "Balls rolling everywhere! Grab the balls", "¡Balones rodando por todas partes! Coge los balones", "Des ballons roulent partout ! Attrape les ballons", "Her yerde top yuvarlanıyor! Topları topla" } },
            { "me_ev_wedding", new[] { "أسبوع العرس", "Wedding week", "Semana de la boda", "Semaine du mariage", "Düğün haftası" } },
            { "me_ev_wedding_sub", new[] { "زفّة بالحارة! لمّ الورد", "A wedding parade in the street! Grab the roses", "¡Un desfile de boda en la calle! Coge las rosas", "Un cortège de mariage dans la rue ! Attrape les roses", "Sokakta düğün alayı! Gülleri topla" } },
            { "me_ev_rain", new[] { "أسبوع الشتا", "Rainy week", "Semana de lluvia", "Semaine de pluie", "Yağmur haftası" } },
            { "me_ev_rain_sub", new[] { "الأرض زلقة! لمّ الشماسي", "The ground is slippery! Grab the umbrellas", "¡El suelo resbala! Coge los paraguas", "Le sol glisse ! Attrape les parapluies", "Yer kaygan! Şemsiyeleri topla" } },
            { "me_ev_market", new[] { "أسبوع السوق", "Market week", "Semana del mercado", "Semaine du marché", "Pazar haftası" } },
            { "me_ev_market_sub", new[] { "عربايات الخضرة بكل الشوارع! لمّ البندورة", "Vegetable carts on every street! Grab the tomatoes", "¡Carritos de verdura en cada calle! Coge los tomates", "Des charrettes de légumes partout ! Attrape les tomates", "Her sokakta sebze arabası! Domatesleri topla" } },
            { "me_ev_kites", new[] { "أسبوع الطيارات الورق", "Kite week", "Semana de las cometas", "Semaine des cerfs-volants", "Uçurtma haftası" } },
            { "me_ev_kites_sub", new[] { "الولاد بطيّروا طيارات! لمّ الطيارات", "Kids are flying kites! Grab the kites", "¡Los niños vuelan cometas! Coge las cometas", "Les enfants font voler des cerfs-volants ! Attrape-les", "Çocuklar uçurtma uçuruyor! Uçurtmaları topla" } },
            { "me_tok_fish", new[] { "سمكة", "fish", "pez", "poisson", "balık" } },
            { "me_tok_ball", new[] { "طابة", "ball", "balón", "ballon", "top" } },
            { "me_tok_rose", new[] { "وردة", "rose", "rosa", "rose", "gül" } },
            { "me_tok_umbrella", new[] { "شمسية", "umbrella", "paraguas", "parapluie", "şemsiye" } },
            { "me_tok_tomato", new[] { "بندورة", "tomato", "tomate", "tomate", "domates" } },
            { "me_tok_kite", new[] { "طيارة ورق", "kite", "cometa", "cerf-volant", "uçurtma" } },
            { "me_ev_points", new[] { "نقاط الحدث: {0}", "Event points: {0}", "Puntos del evento: {0}", "Points de l’événement : {0}", "Etkinlik puanı: {0}" } },
            { "me_ev_mul", new[] { "كل {0} بتزيد نقاط الجرية ×0.1، لحد ×{1}", "Each {0} adds ×0.1 to the run’s score, up to ×{1}", "Cada {0} suma ×0,1 a los puntos, hasta ×{1}", "Chaque {0} ajoute ×0,1 au score, jusqu’à ×{1}", "Her {0} puana ×0,1 ekler, en fazla ×{1}" } },
            { "me_ev_goal", new[] { "{0} نقطة", "{0} points", "{0} puntos", "{0} points", "{0} puan" } },
            { "me_ev_paid", new[] { "أخذتها ✓", "Got it ✓", "Conseguido ✓", "Obtenu ✓", "Alındı ✓" } },
            { "me_ev_days", new[] { "باقي {0} يوم", "{0} days left", "Quedan {0} días", "Encore {0} jours", "{0} gün kaldı" } },
            { "me_ev_next", new[] { "الأسبوع الجاي: {0}", "Next week: {0}", "La semana que viene: {0}", "La semaine prochaine : {0}", "Gelecek hafta: {0}" } },

            // ---------- the Hara pass ----------
            { "me_pass", new[] { "باس الحارة", "Hara pass", "Pase del barrio", "Pass du quartier", "Mahalle kartı" } },
            { "me_pass_tier", new[] { "الدرجة {0}/{1}", "Tier {0}/{1}", "Nivel {0}/{1}", "Palier {0}/{1}", "Kademe {0}/{1}" } },
            { "me_pass_days", new[] { "بيخلص بعد {0} يوم", "Ends in {0} days", "Termina en {0} días", "Se termine dans {0} jours", "{0} gün sonra biter" } },
            { "me_pass_free", new[] { "ببلاش", "Free", "Gratis", "Gratuit", "Bedava" } },
            { "me_pass_paid", new[] { "الذهبي", "Gold", "Oro", "Or", "Altın" } },
            { "me_pass_buy", new[] { "افتح المسار الذهبي", "Unlock the gold track", "Desbloquear la pista de oro", "Débloquer la piste en or", "Altın yolu aç" } },
            { "me_pass_owned", new[] { "المسار الذهبي مفتوح ✓", "Gold track unlocked ✓", "Pista de oro desbloqueada ✓", "Piste en or débloquée ✓", "Altın yol açık ✓" } },
            { "me_pass_note", new[] { "المسار الذهبي هو باس الموسم من الدكانة", "The gold track is the season pass from the shop", "La pista de oro es el pase de temporada de la tienda", "La piste en or est le pass saison de la boutique", "Altın yol, mağazadaki sezon kartıdır" } },
            { "me_pass_claim", new[] { "خذ", "Take", "Coger", "Prendre", "Al" } },
            { "me_pass_xp", new[] { "كل جرية بتعطيك نقاط للباس", "Every run gives pass points", "Cada carrera da puntos del pase", "Chaque course donne des points de pass", "Her koşu kart puanı verir" } },
            { "me_pass_row", new[] { "{0}", "{0}", "{0}", "{0}", "{0}" } },

            // ---------- the league ----------
            { "me_league", new[] { "الدوري", "League", "Liga", "Ligue", "Lig" } },
            { "me_lg_bronze", new[] { "الدوري البرونزي", "Bronze league", "Liga de bronce", "Ligue de bronze", "Bronz lig" } },
            { "me_lg_silver", new[] { "الدوري الفضي", "Silver league", "Liga de plata", "Ligue d’argent", "Gümüş lig" } },
            { "me_lg_gold", new[] { "الدوري الذهبي", "Gold league", "Liga de oro", "Ligue d’or", "Altın lig" } },
            { "me_lg_week", new[] { "هالأسبوع سبقت {0} من {1} من أبطال الحارة", "This week you passed {0} of {1} street legends", "Esta semana pasaste a {0} de {1} leyendas", "Cette semaine tu as dépassé {0} des {1} légendes", "Bu hafta {1} efsaneden {0} tanesini geçtin" } },
            { "me_lg_up", new[] { "اسبق {0} عشان تطلع للدوري الأعلى", "Pass {0} to move up a league", "Pasa a {0} para subir de liga", "Dépasse-en {0} pour monter de ligue", "Lig atlamak için {0} tanesini geç" } },
            { "me_lg_keep", new[] { "اسبق {0} عشان ما تنزل", "Pass {0} to stay up", "Pasa a {0} para no bajar", "Dépasse-en {0} pour ne pas descendre", "Düşmemek için {0} tanesini geç" } },
            { "me_lg_safe", new[] { "إنت بأمان بهالدوري", "You’re safe in this league", "Estás a salvo en esta liga", "Tu es à l’abri dans cette ligue", "Bu ligde güvendesin" } },
            { "me_lg_moved_up", new[] { "طلعت للـ{0}! برافو", "Up to the {0}! Well done", "¡Subiste a la {0}! Bien hecho", "Tu montes en {0} ! Bravo", "{0} ligine çıktın! Aferin" } },
            { "me_lg_moved_down", new[] { "نزلت للـ{0}... الأسبوع الجاي بترجع", "Down to the {0}... you’ll be back next week", "Bajaste a la {0}... la próxima semana vuelves", "Tu descends en {0}... tu remonteras la semaine prochaine", "{0} ligine düştün... gelecek hafta dönersin" } },
            { "me_lg_stayed", new[] { "ضليت بالـ{0}", "You stayed in the {0}", "Te quedaste en la {0}", "Tu restes en {0}", "{0} liginde kaldın" } },
            { "me_lg_prize", new[] { "جائزة الأسبوع: {0}", "Week’s prize: {0}", "Premio de la semana: {0}", "Prix de la semaine : {0}", "Haftanın ödülü: {0}" } },
            { "me_lg_rules", new[] { "الأسبوع بيخلص الاثنين: كل ما تسبق أبطال أكثر بتطلع أعلى والجائزة بتكبر", "The week ends on Monday: pass more legends to go up and win more", "La semana acaba el lunes: pasa más leyendas para subir y ganar más", "La semaine finit lundi : dépasse plus de légendes pour monter et gagner plus", "Hafta pazartesi biter: daha çok efsane geç, yüksel ve daha çok kazan" } },
            { "me_lg_ladder", new[] { "أبطال الحارة", "Street legends", "Leyendas de la calle", "Légendes de la rue", "Sokak efsaneleri" } },

            // ---------- friends ----------
            { "me_friends", new[] { "صحابي", "My friends", "Mis amigos", "Mes amis", "Arkadaşlarım" } },
            { "me_fr_sub", new[] { "ضيف صحابك بالكود وشوف مين أبعد", "Add friends by code and see who runs furthest", "Añade amigos con su código y mira quién llega más lejos", "Ajoute tes amis avec leur code et vois qui va le plus loin", "Arkadaşlarını kodla ekle, en uzağa kim koşuyor gör" } },
            { "me_fr_mine", new[] { "كودك: {0}", "Your code: {0}", "Tu código: {0}", "Ton code : {0}", "Kodun: {0}" } },
            { "me_fr_copy", new[] { "انسخ", "Copy", "Copiar", "Copier", "Kopyala" } },
            { "me_fr_copied", new[] { "انسخ! ابعته لصاحبك", "Copied! Send it to your friend", "¡Copiado! Envíaselo a tu amigo", "Copié ! Envoie-le à ton ami", "Kopyalandı! Arkadaşına gönder" } },
            { "me_fr_code_hint", new[] { "كود صاحبك (FR-...)", "Friend’s code (FR-...)", "Código de tu amigo (FR-...)", "Code de ton ami (FR-...)", "Arkadaşının kodu (FR-...)" } },
            { "me_fr_name_hint", new[] { "اسمه", "Name", "Nombre", "Nom", "Adı" } },
            { "me_fr_add", new[] { "ضيف", "Add", "Añadir", "Ajouter", "Ekle" } },
            { "me_fr_added", new[] { "انضاف {0}!", "{0} added!", "¡{0} añadido!", "{0} ajouté !", "{0} eklendi!" } },
            { "me_fr_updated", new[] { "نتيجة {0} صارت {1} م", "{0}’s score is now {1} m", "La marca de {0} ahora es {1} m", "Le score de {0} est maintenant {1} m", "{0} artık {1} m" } },
            { "me_fr_same", new[] { "هاد نفس الكود اللي عندك", "That’s the code you already have", "Ese código ya lo tienes", "Tu as déjà ce code", "Bu kod zaten sende var" } },
            { "me_fr_lower", new[] { "هاد كود قديم، نتيجته الجديدة أعلى", "That’s an old code, their newer score is higher", "Es un código viejo, su marca nueva es mayor", "C’est un ancien code, son nouveau score est plus haut", "Bu eski bir kod, yeni skoru daha yüksek" } },
            { "me_fr_bad", new[] { "الكود مش صحيح", "That code isn’t right", "Ese código no es válido", "Ce code n’est pas bon", "Bu kod doğru değil" } },
            { "me_fr_self", new[] { "هاد كودك إنت!", "That’s your own code!", "¡Ese es tu propio código!", "C’est ton propre code !", "Bu senin kendi kodun!" } },
            { "me_fr_full", new[] { "القائمة مليانة (20 صاحب)", "The list is full (20 friends)", "La lista está llena (20 amigos)", "La liste est pleine (20 amis)", "Liste dolu (20 arkadaş)" } },
            { "me_fr_you", new[] { "إنت", "You", "Tú", "Toi", "Sen" } },
            { "me_fr_m", new[] { "{0} م", "{0} m", "{0} m", "{0} m", "{0} m" } },
            { "me_fr_empty", new[] { "لسّا ما ضفت حدا. اطلب كود صاحبك وضيفه هون", "No friends yet. Ask a friend for their code and add it here", "Aún no tienes amigos. Pide su código y añádelo aquí", "Pas encore d’amis. Demande son code et ajoute-le ici", "Henüz arkadaş yok. Kodunu iste ve buraya ekle" } },
            { "me_fr_place", new[] { "ترتيبك بين صحابك: {0}/{1}", "Your place among friends: {0}/{1}", "Tu puesto entre amigos: {0}/{1}", "Ta place parmi tes amis : {0}/{1}", "Arkadaşlar arasında sıran: {0}/{1}" } },
            { "me_fr_local", new[] { "كل شي محفوظ على تلفونك بس", "Everything stays on your phone", "Todo se guarda solo en tu móvil", "Tout reste sur ton téléphone", "Her şey sadece telefonunda kalır" } },

            // ---------- beat my score ----------
            { "me_beat_btn", new[] { "تحدّى صاحبك", "Challenge a friend", "Reta a un amigo", "Défie un ami", "Arkadaşına meydan oku" } },
            { "me_beat_title", new[] { "اهرب من أمك: تحدّاني!", "Run From Your Mom: beat me!", "Huye de tu madre: ¡supérame!", "Fuis ta maman : bats-moi !", "Annenden Kaç: beni geç!" } },
            { "me_beat_text", new[] { "هربت من أمي {0} م! بتقدر تسبقني بنفس الشارع؟ كود الشارع {1} · كود الصحبة {2}", "I ran {0} m from my mom! Can you beat me on the same street? Street code {1} · friend code {2}", "¡Corrí {0} m huyendo de mi madre! ¿Me ganas en la misma calle? Código de calle {1} · código de amigo {2}", "J’ai fui ma maman sur {0} m ! Tu me bats dans la même rue ? Code de rue {1} · code ami {2}", "Annemden {0} m kaçtım! Aynı sokakta beni geçebilir misin? Sokak kodu {1} · arkadaş kodu {2}" } },
            { "me_beat_text_nocode", new[] { "هربت من أمي {0} م! بتقدر تسبقني؟ كود الصحبة {1}", "I ran {0} m from my mom! Can you beat me? Friend code {1}", "¡Corrí {0} m huyendo de mi madre! ¿Me ganas? Código de amigo {1}", "J’ai fui ma maman sur {0} m ! Tu me bats ? Code ami {1}", "Annemden {0} m kaçtım! Beni geçebilir misin? Arkadaş kodu {1}" } },

            // ---------- the end screen ----------
            { "me_rec_left", new[] { "باقيلك {0} م على رقمك القياسي!", "{0} m left to your record!", "¡Te faltan {0} m para tu récord!", "Plus que {0} m pour ton record !", "Rekoruna {0} m kaldı!" } },
            { "me_rec_close", new[] { "قرّبت كثير! بس {0} م على رقمك القياسي!", "So close! Only {0} m to your record!", "¡Casi! ¡Solo {0} m para tu récord!", "Si près ! Plus que {0} m pour ton record !", "Çok yaklaştın! Rekoruna sadece {0} m!" } },
            { "me_res_streak", new[] { "اليوم {0} ورا بعض! {1}", "Day {0} in a row! {1}", "¡Día {0} seguido! {1}", "Jour {0} d’affilée ! {1}", "Art arda {0}. gün! {1}" } },
            { "me_res_gems", new[] { "+{0} جوهرة على المسافة", "+{0} gems for the distance", "+{0} gemas por la distancia", "+{0} gemmes pour la distance", "Mesafe için +{0} mücevher" } },
            { "me_res_pass", new[] { "باس الحارة: الدرجة {0}/{1} (+{2})", "Hara pass: tier {0}/{1} (+{2})", "Pase del barrio: nivel {0}/{1} (+{2})", "Pass du quartier : palier {0}/{1} (+{2})", "Mahalle kartı: kademe {0}/{1} (+{2})" } },
            { "me_res_pass_up", new[] { "درجة جديدة بالباس! في جوائز تستناك", "New pass tier! Prizes are waiting", "¡Nuevo nivel del pase! Hay premios esperando", "Nouveau palier ! Des prix t’attendent", "Yeni kademe! Ödüller seni bekliyor" } },
            { "me_res_event", new[] { "{0}: +{1} نقطة (×{2})", "{0}: +{1} points (×{2})", "{0}: +{1} puntos (×{2})", "{0} : +{1} points (×{2})", "{0}: +{1} puan (×{2})" } },
            { "me_res_event_goal", new[] { "جائزة الحدث: {0}", "Event prize: {0}", "Premio del evento: {0}", "Prix de l’événement : {0}", "Etkinlik ödülü: {0}" } },
            { "me_res_big", new[] { "خلّصت التحدي الكبير! {0}", "Big challenge done! {0}", "¡Gran desafío completado! {0}", "Grand défi réussi ! {0}", "Büyük görev tamam! {0}" } },
            { "me_res_big_wait", new[] { "التحدي الكبير جاهز، خلّص تحدي اليوم الصغير وخذ الجائزة", "The big challenge is full: finish today’s small one to get the prize", "El gran desafío está lleno: termina el pequeño para el premio", "Le grand défi est plein : termine le petit pour le prix", "Büyük görev doldu: ödül için küçüğü de bitir" } },
            { "me_res_key", new[] { "مفاتيح صندوق ستّك: {0}/{1}", "Teta’s chest keys: {0}/{1}", "Llaves del cofre: {0}/{1}", "Clés du coffre : {0}/{1}", "Sandık anahtarları: {0}/{1}" } },
            { "me_res_chest_ready", new[] { "معك 3 مفاتيح! افتح صندوق ستّك الكبير", "You have 3 keys! Open Teta’s big chest", "¡Tienes 3 llaves! Abre el gran cofre", "Tu as 3 clés ! Ouvre le grand coffre", "3 anahtarın var! Büyük sandığı aç" } },
            { "me_res_league", new[] { "{0}: {1}", "{0}: {1}", "{0}: {1}", "{0} : {1}", "{0}: {1}" } },
            { "me_res_step", new[] { "القصة: خطوة كمان على الفصل {0} ({1}/{2})", "Story: one more step on chapter {0} ({1}/{2})", "Historia: un paso más en el capítulo {0} ({1}/{2})", "Histoire : un pas de plus vers le chapitre {0} ({1}/{2})", "Hikâye: {0}. bölümde bir adım daha ({1}/{2})" } },
            { "me_res_step_full", new[] { "القصة: ماما تعبت! الفصل {0} بيبلّش معك سبقة", "Story: Mom is worn out! Chapter {0} now starts with a head start", "Historia: ¡mamá está agotada! El capítulo {0} empieza con ventaja", "Histoire : maman est épuisée ! Le chapitre {0} démarre avec de l’avance", "Hikâye: annem yoruldu! {0}. bölüm artık önden başlıyor" } },

            // ---------- story steps on the map ----------
            { "me_steps", new[] { "خطوات {0}/{1}", "Steps {0}/{1}", "Pasos {0}/{1}", "Pas {0}/{1}", "Adım {0}/{1}" } },
            { "me_steps_full", new[] { "ماما تعبت: معك سبقة", "Mom is tired: head start", "Mamá cansada: ventaja", "Maman fatiguée : avance", "Annem yorgun: önden başla" } },

            // ---------- stats ----------
            { "me_stats", new[] { "إحصائياتي", "My stats", "Mis estadísticas", "Mes statistiques", "İstatistiklerim" } },
            { "me_st_runs", new[] { "الجريات", "Runs", "Carreras", "Courses", "Koşular" } },
            { "me_st_best", new[] { "أطول جرية (م)", "Longest run (m)", "Carrera más larga (m)", "Plus longue course (m)", "En uzun koşu (m)" } },
            { "me_st_metres", new[] { "كل المسافة (م)", "Total distance (m)", "Distancia total (m)", "Distance totale (m)", "Toplam mesafe (m)" } },
            { "me_st_score", new[] { "أعلى نقاط", "Best score", "Mejor puntuación", "Meilleur score", "En yüksek puan" } },
            { "me_st_dodges", new[] { "شباشب زغت منها", "Slippers dodged", "Zapatillas esquivadas", "Chaussons esquivés", "Kaçılan terlikler" } },
            { "me_st_bestdodges", new[] { "أكثر شباشب بجرية وحدة", "Most slippers dodged in one run", "Más zapatillas esquivadas en una carrera", "Le plus de chaussons esquivés en une course", "Tek koşuda en çok kaçılan terlik" } },
            { "me_st_coins", new[] { "قطع لمّيتها", "Coins collected", "Monedas recogidas", "Pièces ramassées", "Toplanan altın" } },
            { "me_st_jumps", new[] { "نطّات", "Jumps", "Saltos", "Sauts", "Zıplamalar" } },
            { "me_st_near", new[] { "على الشعرة", "Near misses", "Por los pelos", "De justesse", "Kıl payı" } },
            { "me_st_hits", new[] { "ضربات أكلتها", "Hits taken", "Golpes recibidos", "Coups reçus", "Yenen darbeler" } },
            { "me_st_combo", new[] { "أعلى كومبو", "Best combo", "Mejor combo", "Meilleur combo", "En iyi kombo" } },
            { "me_st_stages", new[] { "مراحل ربحتها", "Stages won", "Niveles ganados", "Niveaux gagnés", "Kazanılan bölümler" } },
            { "me_st_days", new[] { "أيام لعبت فيها", "Days played", "Días jugados", "Jours joués", "Oynanan günler" } },
            { "me_st_streak", new[] { "أطول أيام ورا بعض", "Longest streak", "Racha más larga", "Plus longue série", "En uzun seri" } },
            { "me_st_boxes", new[] { "صناديق مفاجأة", "Surprise boxes", "Cajas sorpresa", "Boîtes surprise", "Sürpriz kutular" } },
            { "me_st_keys", new[] { "مفاتيح لقيتها", "Keys found", "Llaves encontradas", "Clés trouvées", "Bulunan anahtarlar" } },
            { "me_st_chests", new[] { "صناديق ستّك اللي فتحتها", "Big chests opened", "Grandes cofres abiertos", "Grands coffres ouverts", "Açılan büyük sandıklar" } },
            { "me_st_fridge", new[] { "مرات فتحت التلاجة", "Fridge raids", "Visitas a la nevera", "Visites au frigo", "Buzdolabı baskınları" } },
        };

        /// Every meta row, for the five-language test.
        public static IEnumerable<KeyValuePair<string, string[]>> MetaRows => ME5;
    }
}
