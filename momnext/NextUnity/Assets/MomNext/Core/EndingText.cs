using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    /// Text for the capture endings, the intro card and the revive offer, in the five languages (Arabic first, then
    /// English, Spanish, French, Turkish). Kept apart from UiText so the menu and gameplay tables can change without
    /// touching these. A key with a "_g" twin uses it when the hero is a girl.
    public static class EndingText
    {
        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // the big word over the kid when the slipper lands (one per ending)
            { "end_i_0", new[] { "طاااخ!", "SMACK!", "¡ZAS!", "PAF !", "ŞLAK!" } },
            { "end_i_1", new[] { "عالظهر!", "RIGHT IN THE BACK!", "¡EN LA ESPALDA!", "EN PLEIN DOS !", "TAM SIRTINA!" } },
            { "end_i_2", new[] { "رجعلك!", "BOOMERANG!", "¡BUMERÁN!", "BOOMERANG !", "BUMERANG!" } },
            { "end_i_3", new[] { "ماتريكس فاشل!", "NICE TRY, NEO!", "¡BUEN INTENTO, NEO!", "BIEN ESSAYÉ, NEO !", "İYİ DENEMEYDİ, NEO!" } },
            { "end_i_4", new[] { "من أذنه!", "BY THE EAR!", "¡DE LA OREJA!", "PAR L'OREILLE !", "KULAĞINDAN!" } },
            { "end_i_4_g", new[] { "من أذنها!", "BY THE EAR!", "¡DE LA OREJA!", "PAR L'OREILLE !", "KULAĞINDAN!" } },
            { "end_i_5", new[] { "بوينغ!", "BOING!", "¡BOING!", "BOING !", "BOYNG!" } },
            { "end_i_6", new[] { "زحلقة!", "WIPEOUT!", "¡PATINAZO!", "GLISSADE !", "KAYDI GİTTİ!" } },
            { "end_i_7", new[] { "شاف النجوم!", "SEEING STARS!", "¡VE ESTRELLAS!", "36 CHANDELLES !", "YILDIZLARI GÖRDÜ!" } },
            { "end_i_7_g", new[] { "شافت النجوم!", "SEEING STARS!", "¡VE ESTRELLAS!", "36 CHANDELLES !", "YILDIZLARI GÖRDÜ!" } },
            { "end_i_8", new[] { "نزل من السما!", "AIRSTRIKE!", "¡ATAQUE AÉREO!", "FRAPPE AÉRIENNE !", "HAVA SALDIRISI!" } },
            { "end_i_9", new[] { "في الصميم!", "BULLSEYE!", "¡EN EL BLANCO!", "DANS LE MILLE !", "TAM ON İKİDEN!" } },

            // the caption under the shot
            { "end_m_0", new[] { "طاااخ! الشبشب وصل", "SMACK! Special delivery", "¡ZAS! Entrega especial", "PAF ! Livraison spéciale", "ŞLAK! Özel teslimat" } },
            { "end_m_1", new[] { "وقع على وجهه!", "Face-plant!", "¡De cara al suelo!", "Face contre terre !", "Yüzüstü!" } },
            { "end_m_1_g", new[] { "وقعت على وجهها!", "Face-plant!", "¡De cara al suelo!", "Face contre terre !", "Yüzüstü!" } },
            { "end_m_2", new[] { "الشبشب دايماً برجع لصاحبته!", "The slipper always comes back!", "¡La chancla siempre vuelve!", "La tong revient toujours !", "Terlik hep geri döner!" } },
            { "end_m_3", new[] { "حاول يتفادى زي الأفلام", "Tried to dodge like the movies", "Intentó esquivarla como en las películas", "Une esquive de cinéma... ratée", "Filmlerdeki gibi kaçmaya çalıştı" } },
            { "end_m_3_g", new[] { "حاولت تتفادى زي الأفلام", "Tried to dodge like the movies", "Intentó esquivarla como en las películas", "Une esquive de cinéma... ratée", "Filmlerdeki gibi kaçmaya çalıştı" } },
            { "end_m_4", new[] { "تعال لهون يا حبيبي!", "Come here, you!", "¡Ven aquí!", "Viens ici, toi !", "Gel buraya sen!" } },
            { "end_m_4_g", new[] { "تعالي لهون يا حبيبتي!", "Come here, you!", "¡Ven aquí!", "Viens ici, toi !", "Gel buraya sen!" } },
            { "end_m_5", new[] { "نط متر لفوق!", "Jumped a meter high!", "¡Saltó un metro!", "Un bond d'un mètre !", "Bir metre zıpladı!" } },
            { "end_m_5_g", new[] { "نطّت متر لفوق!", "Jumped a meter high!", "¡Saltó un metro!", "Un bond d'un mètre !", "Bir metre zıpladı!" } },
            { "end_m_6", new[] { "تزحلق للآخر!", "Total wipeout!", "¡Patinazo total!", "Glissade totale !", "Kaydı da kaydı!" } },
            { "end_m_6_g", new[] { "تزحلقت للآخر!", "Total wipeout!", "¡Patinazo total!", "Glissade totale !", "Kaydı da kaydı!" } },
            { "end_m_7", new[] { "دايخ دايخ...", "Round and round...", "Vueltas y más vueltas...", "Ça tourne, ça tourne...", "Döndü de döndü..." } },
            { "end_m_7_g", new[] { "دايخة دايخة...", "Round and round...", "Vueltas y más vueltas...", "Ça tourne, ça tourne...", "Döndü de döndü..." } },
            { "end_m_8", new[] { "أمك بترمي من السما!", "Mom's air strike!", "¡Ataque aéreo de mamá!", "Frappe aérienne de maman !", "Annenin hava saldırısı!" } },
            { "end_m_9", new[] { "إصابة مباشرة من عيون أمك!", "Direct hit, through Mom's eyes!", "¡Directo, visto con los ojos de mamá!", "Dans le mille, vu par maman !", "Annenin gözünden tam isabet!" } },

            { "slowmo", new[] { "● لقطة بطيئة", "● Slow-mo", "● Cámara lenta", "● Ralenti", "● Ağır çekim" } },
            { "tap_skip", new[] { "اضغط للتخطي", "Tap to skip", "Toca para saltar", "Touche pour passer", "Geçmek için dokun" } },

            // the intro card before an endless run
            { "intro_q", new[] { "ليش أمك لاحقتك؟", "Why is Mom chasing you?", "¿Por qué te persigue mamá?", "Pourquoi maman te poursuit ?", "Annen seni neden kovalıyor?" } },
            { "reason_0", new[] { "كسرت المزهرية", "You broke the vase", "Rompiste el jarrón", "Tu as cassé le vase", "Vazoyu kırdın" } },
            { "reason_0_g", new[] { "كسرتي المزهرية", "You broke the vase", "Rompiste el jarrón", "Tu as cassé le vase", "Vazoyu kırdın" } },
            { "reason_1", new[] { "أكلت حلو الضيوف", "You ate the guests' sweets", "Te comiste los dulces de las visitas", "Tu as mangé les gâteaux des invités", "Misafirlerin tatlılarını yedin" } },
            { "reason_1_g", new[] { "أكلتي حلو الضيوف", "You ate the guests' sweets", "Te comiste los dulces de las visitas", "Tu as mangé les gâteaux des invités", "Misafirlerin tatlılarını yedin" } },
            { "reason_2", new[] { "قصّيت شعر أختك", "You cut your sister's hair", "Le cortaste el pelo a tu hermana", "Tu as coupé les cheveux de ta sœur", "Kardeşinin saçını kestin" } },
            { "reason_2_g", new[] { "قصّيتي شعر أختك", "You cut your sister's hair", "Le cortaste el pelo a tu hermana", "Tu as coupé les cheveux de ta sœur", "Kardeşinin saçını kestin" } },
            { "reason_3", new[] { "رسمت عالحيط بالألوان", "You drew all over the wall", "Pintaste toda la pared", "Tu as dessiné sur tout le mur", "Duvarın her yerine çizdin" } },
            { "reason_3_g", new[] { "رسمتي عالحيط بالألوان", "You drew all over the wall", "Pintaste toda la pared", "Tu as dessiné sur tout le mur", "Duvarın her yerine çizdin" } },
            { "reason_4", new[] { "حطّيت الريموت بالغسّالة", "You put the remote in the washing machine", "Metiste el mando en la lavadora", "Tu as mis la télécommande dans la machine à laver", "Kumandayı çamaşır makinesine koydun" } },
            { "reason_4_g", new[] { "حطّيتي الريموت بالغسّالة", "You put the remote in the washing machine", "Metiste el mando en la lavadora", "Tu as mis la télécommande dans la machine à laver", "Kumandayı çamaşır makinesine koydun" } },
            { "reason_5", new[] { "فتحت كيس الطحين بالصالون", "You opened the flour bag in the living room", "Abriste el saco de harina en el salón", "Tu as ouvert le sac de farine dans le salon", "Salonda un çuvalını açtın" } },
            { "reason_5_g", new[] { "فتحتي كيس الطحين بالصالون", "You opened the flour bag in the living room", "Abriste el saco de harina en el salón", "Tu as ouvert le sac de farine dans le salon", "Salonda un çuvalını açtın" } },
            { "because", new[] { "والسبب: {0}", "Because: {0}", "Motivo: {0}", "Raison : {0}", "Sebep: {0}" } },
            { "intro_run", new[] { "اهرب!!!", "RUN!!!", "¡¡¡CORRE!!!", "COURS !!!", "KAÇ!!!" } },
            { "intro_run_g", new[] { "اهربي!!!", "RUN!!!", "¡¡¡CORRE!!!", "COURS !!!", "KAÇ!!!" } },

            // voice bubbles (the web game's lines 2, 3, 4, 7, 10, 11, 18, 19, 20)
            { "who_aunt", new[] { "الخالة", "Aunt", "Tía", "Tante", "Teyze" } },
            { "who_uncle", new[] { "العم", "Uncle", "Tío", "Oncle", "Amca" } },
            { "v_gotcha", new[] { "مسكتك!", "Gotcha!", "¡Te pillé!", "Je te tiens !", "Yakaladım!" } },
            { "v_ouch", new[] { "آآآخ!", "Ouch!", "¡Ay!", "Aïe !", "Ay!" } },
            { "v_didnt", new[] { "والله ما عملت إشي!", "I swear I didn't do anything!", "¡Te juro que no hice nada!", "Je te jure, j'ai rien fait !", "Yemin ederim bir şey yapmadım!" } },
            { "v_intro_0", new[] { "والله لأوريك!", "Oh, you're gonna get it!", "¡Ya verás!", "Tu vas voir !", "Görürsün sen!" } },
            { "v_intro_1", new[] { "استنى ليجي أبوك!", "Just wait till your father gets home!", "¡Espera a que llegue tu padre!", "Attends que ton père rentre !", "Baban eve bir gelsin!" } },
            { "v_intro_1_g", new[] { "استني ليجي أبوكي!", "Just wait till your father gets home!", "¡Espera a que llegue tu padre!", "Attends que ton père rentre !", "Baban eve bir gelsin!" } },
            { "v_intro_2", new[] { "مين ربّاك؟", "Who raised you like this?!", "¿Quién te ha criado así?", "Qui t'a appris ça ?!", "Seni kim böyle yetiştirdi?!" } },
            { "v_intro_2_g", new[] { "مين ربّاكي؟", "Who raised you like this?!", "¿Quién te ha criado así?", "Qui t'a appris ça ?!", "Seni kim böyle yetiştirdi?!" } },
            { "v_sorry", new[] { "يمّا سامحيني!", "Mom, I'm sorry!", "¡Mamá, perdóname!", "Maman, pardon !", "Anne, özür dilerim!" } },
            { "v_aunt", new[] { "مسكناه يا أختي!", "We've got him, sis!", "¡Lo tenemos, hermana!", "On le tient, frangine !", "Yakaladık kardeşim!" } },
            { "v_aunt_g", new[] { "مسكناها يا أختي!", "We've got her, sis!", "¡La tenemos, hermana!", "On la tient, frangine !", "Yakaladık kardeşim!" } },
            { "v_uncle", new[] { "ولك وين رايح؟", "Hey kid, where are you going?", "Eh, ¿adónde vas?", "Hé, tu vas où comme ça ?", "Hey, nereye gidiyorsun?" } },
            { "v_uncle_g", new[] { "ولك وين رايحة؟", "Hey kiddo, where are you going?", "Eh, ¿adónde vas?", "Hé, tu vas où comme ça ?", "Hey, nereye gidiyorsun?" } },

            // the revive offer
            { "rev_title", new[] { "أمك رح تمسكك!", "Mom is about to get you!", "¡Mamá está a punto de pillarte!", "Maman va t'attraper !", "Annen seni yakalamak üzere!" } },
            { "rev_ad", new[] { "كمّل بإعلان", "Watch an ad to keep going", "Mira un anuncio y sigue", "Regarde une pub pour continuer", "Reklam izle, devam et" } },
            { "rev_coins", new[] { "كمّل بـ {0} قطعة", "Keep going for {0} coins", "Sigue por {0} monedas", "Continue pour {0} pièces", "{0} altınla devam et" } },
            { "rev_no", new[] { "لا، شكراً", "No thanks", "No, gracias", "Non merci", "Hayır, teşekkürler" } },
            { "rev_wait", new[] { "الإعلان مش جاهز، جرّب كمان شوي", "The ad is not ready, try again soon", "El anuncio no está listo, inténtalo pronto", "La pub n'est pas prête, réessaie bientôt", "Reklam hazır değil, birazdan tekrar dene" } },
            { "rev_left", new[] { "فرص باقية: {0}", "Chances left: {0}", "Oportunidades: {0}", "Chances restantes : {0}", "Kalan şans: {0}" } },
            { "rev_wallet", new[] { "قطعك: {0}", "Your coins: {0}", "Tus monedas: {0}", "Tes pièces : {0}", "Altınların: {0}" } },
            { "revived", new[] { "رجعت! يلا اهرب", "You're back! Run!", "¡Has vuelto! ¡Corre!", "Te revoilà ! Cours !", "Geri döndün! Kaç!" } },
            { "revived_g", new[] { "رجعتي! يلا اهربي", "You're back! Run!", "¡Has vuelto! ¡Corre!", "Te revoilà ! Cours !", "Geri döndün! Kaç!" } },

            // the slow-motion near miss
            { "close_call", new[] { "عالشعرة!", "That was close!", "¡Por un pelo!", "De justesse !", "Kıl payı!" } },
        };

        public static IEnumerable<string> Keys => T.Keys;

        public static bool Has(string key) => T.ContainsKey(key);

        public static string Get(string key, Lang lang, bool girl = false)
        {
            if (girl && T.TryGetValue(key + "_g", out var g)) return g[(int)lang];
            return T.TryGetValue(key, out var v) ? v[(int)lang] : key;
        }

        public static string Format(string key, Lang lang, bool girl, params object[] args) => string.Format(CultureInfo.InvariantCulture, Get(key, lang, girl), args);
    }
}
