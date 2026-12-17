// Banners and toasts for the chase cast (EndlessDirector.Cast.cs), in all five languages. Kept in its own file and merged
// into the UiText tables when the class loads, so the menu and ending work can change UiText.cs without touching these.
using System.Collections.Generic;

namespace MomNext.Core
{
    public static partial class UiText
    {
        static UiText()
        {
            foreach (var kv in CastT) T[kv.Key] = kv.Value;
            foreach (var kv in CastX) X[kv.Key] = kv.Value;
        }

        /// The toast key for a cast event fired by EndlessDirector ("mom_trip:cat", "ball_hit:uncle", "pillow_block"), or null.
        /// Placeholders: cast_bribe {0} = the food's name; cast_pet_cat / cast_pet_dog {0} = the food's name.
        public static string ForCast(string fired)
        {
            if (string.IsNullOrEmpty(fired)) return null;
            int c = fired.IndexOf(':');
            string head = c < 0 ? fired : fired.Substring(0, c), arg = c < 0 ? "" : fired.Substring(c + 1);
            switch (head)
            {
                case "mom_trip": return "cast_mom_trip";
                case "hide": return arg == "box" ? "cast_hide_box" : "cast_hide_tank";
                case "hide_end": return "cast_hidden";
                case "dabke": return "cast_dance";
                case "wedding_ok": return "cast_wedding_ok";
                case "kiss": return "cast_kiss";
                case "sister_bribe": return "cast_bribe";
                case "sister_tired": return "cast_sister_tired";
                case "noisy": return "cast_noisy";
                case "ball_hit": return arg == "uncle" ? "cast_ball_uncle" : arg == "aunt" ? "cast_ball_aunt" : "cast_ball_mom";
                case "dad_grab": return "cast_dad_grab";
                case "dad_leave": return "cast_dad_leave";
                case "dad_betrayal": return "cast_betray";
                case "dad_knock": return "cast_dad_knock";
                case "pillow_block": return "cast_pillow";
                case "pillow_back": return "cast_pillow_back";
                case "neighbour_stop": return "cast_neighbour";
                case "ride_hp": return "cast_ride_hp";
            }
            return null;
        }

        static readonly Dictionary<string, string[]> CastT = new Dictionary<string, string[]>
        {
            { "event_hide", new[] { "مخبأ قدّامك! خليك بمساره واختبئ", "A hiding spot ahead! Stay in its lane and hide" } },
            { "event_sister", new[] { "أختك الواشية لحقتك! أعطيها أكل لتسكت", "Your tattletale sister is after you! Bribe her with food" } },
            { "event_chips", new[] { "أبو سمير بوزّع شيبس ببلاش", "Abu Samir is handing out free chips" } },
            { "event_football", new[] { "أولاد الحارة شاطوا الطابة! خليها توصلك", "The street kids kicked the ball! Let it reach you" } },
            { "event_neighbour", new[] { "أم محمد طلعت عالباب", "Um Mohammad is at her door" } },
            { "event_teta", new[] { "تيتا عالباب! انتبه من صندلها", "Teta at her door! Watch out for her sandal" } },
            { "event_dad", new[] { "أبوك جاي! روح لعنده", "Dad's coming! Run to him" } },
            { "event_storm", new[] { "الشبشب الطاير! أمك معصّبة، زيح عن الضو الأحمر", "Flying slipper storm! Mom's furious, dodge the red marks" } },
            { "storm_survived", new[] { "نجوت من عاصفة الشباشب! +40 قرش", "You beat the slipper storm! +40 coins" } },
            { "storm_over", new[] { "خلصت العاصفة… أمك لسا وراك", "The storm's over… Mom's still behind you" } },
            { "haz_Dabke", new[] { "دبكة العرس", "the wedding dabke" } },
            { "cast_hide_tank", new[] { "اختبأت ورا خزّان المي!", "You hid behind the water tank!" } },
            { "cast_hide_box", new[] { "اختبأت بالكرتونة!", "You hid in the cardboard box!" } },
            { "cast_hidden", new[] { "مرّت جنبك وما شافتك!", "She walked right past you!" } },
            { "cast_mom_trip", new[] { "تعثّرت أمك بالقطة!", "Mom tripped over the cat!" } },
            { "cast_dance", new[] { "سحبوك عالدبكة!", "They pulled you into the dabke!" } },
            { "cast_wedding_ok", new[] { "نفدت من العرس", "You made it past the wedding" } },
            { "cast_kiss", new[] { "تيتا مسكتك وغرّقتك بوس!", "Teta caught you and smothered you in kisses!" } },
            { "cast_bribe", new[] { "أعطيت أختك {0} وسكتت", "You gave your sister {0} and she went quiet" } },
            { "cast_sister_tired", new[] { "تعبت أختك وراحت", "Your sister got tired and went home" } },
            { "cast_noisy", new[] { "كرمش كرمش! أمك سامعتك", "Crunch crunch! Mom can hear you" } },
            { "cast_ball_uncle", new[] { "الطابة جت بخالك! وقع", "The ball hit your uncle! He's down" } },
            { "cast_ball_aunt", new[] { "الطابة جت بخالتك! وقعت", "The ball hit your aunt! She's down" } },
            { "cast_ball_mom", new[] { "أمك تعثّرت بالطابة!", "Mom tripped over the ball!" } },
            { "cast_dad_grab", new[] { "أبوك مسك إيدك وهرّبك!", "Dad grabbed your hand and ran with you!" } },
            { "cast_dad_leave", new[] { "راح أبوك، انتبه!", "Dad's gone, careful!" } },
            { "cast_betray", new[] { "أبوك سلّمك لأمك! خيانة!", "Dad handed you over to Mom! Betrayal!" } },
            { "cast_dad_knock", new[] { "أبوك طيّرها من الطريق!", "Dad knocked it out of the way!" } },
            { "cast_pillow", new[] { "المخدّة صدّت الضربة!", "The pillow blocked the throw!" } },
            { "cast_pillow_back", new[] { "رجعت المخدّة!", "Your pillow is back!" } },
            { "cast_neighbour", new[] { "أم محمد مسكت أمك بالحكي", "Um Mohammad has Mom chatting" } },
            { "cast_ride_hp", new[] { "الركوبة تحمّلت الضربة!", "Your ride took the knock!" } },
            { "cast_pet_cat", new[] { "بسّتك جابت {0}", "Your cat grabbed {0}" } },
            { "cast_pet_dog", new[] { "كلبك جاب {0}", "Your dog grabbed {0}" } },
            { "cast_weapon_spoon", new[] { "معلقة طايرة!", "Flying spoon!" } },
            { "cast_weapon_pot", new[] { "طنجرة طايرة!", "Flying pot!" } },
            { "cast_weapon_broom", new[] { "مكنسة طايرة!", "Flying broom!" } },
            { "cast_weapon_sandal", new[] { "صندل تيتا!", "Teta's sandal!" } },
            { "who_aunt", new[] { "خالتك", "Aunt" } },
            { "who_uncle", new[] { "خالك", "Uncle" } },
            { "who_dad", new[] { "أبوك", "Dad" } },
            { "who_sister", new[] { "أختك", "Sister" } },
            { "who_shop", new[] { "أبو سمير", "Abu Samir" } },
            { "who_wed", new[] { "المعازيم", "Wedding guests" } },
            { "who_teta", new[] { "تيتا", "Teta" } },
            { "food_kaak", new[] { "كعكة بالسمسم", "sesame kaak" } },
            { "food_shawarma", new[] { "شاورما", "shawarma" } },
            { "food_chips", new[] { "شيبس", "chips" } },
            { "food_sandwich", new[] { "ساندويشة", "a sandwich" } },
            { "food_juice", new[] { "عصير", "juice" } },
            { "food_bottle", new[] { "قنينة عصير", "a bottle of juice" } },
            { "food_falafel", new[] { "فلافل", "falafel" } },
            { "food_knafeh", new[] { "كنافة", "knafeh" } },
        };

        static readonly Dictionary<string, string[]> CastX = new Dictionary<string, string[]>
        {
            { "event_hide", new[] { "¡Un escondite delante! Quédate en su carril y escóndete", "Une cachette devant ! Reste dans sa voie et cache-toi", "İleride saklanma yeri! Şeridinde kal ve saklan" } },
            { "event_sister", new[] { "¡Tu hermana chivata te persigue! Sobórnala con comida", "Ta sœur rapporteuse te suit ! Soudoie-la avec à manger", "Ispiyoncu kardeşin peşinde! Yiyecekle sustur" } },
            { "event_chips", new[] { "Abu Samir regala patatas fritas", "Abu Samir distribue des chips", "Ebu Samir bedava cips dağıtıyor" } },
            { "event_football", new[] { "¡Los chicos patearon el balón! Deja que te llegue", "Les gamins ont tiré le ballon ! Laisse-le venir à toi", "Mahalle çocukları topu vurdu! Sana gelsin" } },
            { "event_neighbour", new[] { "Um Mohammad sale a su puerta", "Oum Mohammad sort sur le pas de sa porte", "Ümmü Muhammed kapıya çıktı" } },
            { "event_teta", new[] { "¡La abuela en su puerta! Cuidado con su sandalia", "Mamie sur le pas de sa porte ! Attention à sa sandale", "Nine kapıda! Sandaletine dikkat" } },
            { "event_dad", new[] { "¡Viene papá! Corre hacia él", "Papa arrive ! Cours vers lui", "Baban geliyor! Ona koş" } },
            { "event_storm", new[] { "¡Tormenta de chanclas! Mamá está furiosa, esquiva las marcas rojas", "Tempête de chaussons ! Maman est furieuse, évite les marques rouges", "Terlik fırtınası! Annen çok kızgın, kırmızı işaretlerden kaç" } },
            { "storm_survived", new[] { "¡Superaste la tormenta de chanclas! +40 monedas", "Tu as survécu à la tempête de chaussons ! +40 pièces", "Terlik fırtınasını atlattın! +40 altın" } },
            { "storm_over", new[] { "Pasó la tormenta… mamá sigue detrás", "La tempête est finie… maman te suit toujours", "Fırtına bitti… annen hâlâ arkanda" } },
            { "haz_Dabke", new[] { "el dabke de la boda", "la dabké du mariage", "düğün halayı" } },
            { "cast_hide_tank", new[] { "¡Te escondiste tras el depósito de agua!", "Tu t'es caché derrière la citerne !", "Su deposunun arkasına saklandın!" } },
            { "cast_hide_box", new[] { "¡Te escondiste en la caja de cartón!", "Tu t'es caché dans le carton !", "Karton kutuya saklandın!" } },
            { "cast_hidden", new[] { "¡Pasó a tu lado y no te vio!", "Elle est passée sans te voir !", "Yanından geçti, seni görmedi!" } },
            { "cast_mom_trip", new[] { "¡Mamá tropezó con el gato!", "Maman a trébuché sur le chat !", "Annen kediye takıldı!" } },
            { "cast_dance", new[] { "¡Te metieron en el dabke!", "On t'a entraîné dans la dabké !", "Seni halaya çektiler!" } },
            { "cast_wedding_ok", new[] { "Pasaste la boda", "Tu as passé le mariage", "Düğünü atlattın" } },
            { "cast_kiss", new[] { "¡La abuela te atrapó y te llenó de besos!", "Mamie t'a attrapé et couvert de bisous !", "Nine seni yakaladı, öpücüğe boğdu!" } },
            { "cast_bribe", new[] { "Le diste {0} a tu hermana y se calló", "Tu as donné {0} à ta sœur et elle s'est tue", "Kardeşine {0} verdin, sustu" } },
            { "cast_sister_tired", new[] { "Tu hermana se cansó y se fue a casa", "Ta sœur s'est fatiguée et est rentrée", "Kardeşin yoruldu, eve gitti" } },
            { "cast_noisy", new[] { "¡Cronch cronch! Mamá te oye", "Crac crac ! Maman t'entend", "Kıtır kıtır! Annen seni duyuyor" } },
            { "cast_ball_uncle", new[] { "¡El balón le dio a tu tío! Está en el suelo", "Le ballon a touché ton oncle ! Il est à terre", "Top dayına çarptı! Yere düştü" } },
            { "cast_ball_aunt", new[] { "¡El balón le dio a tu tía! Está en el suelo", "Le ballon a touché ta tante ! Elle est à terre", "Top teyzene çarptı! Yere düştü" } },
            { "cast_ball_mom", new[] { "¡Mamá tropezó con el balón!", "Maman a trébuché sur le ballon !", "Annen topa takıldı!" } },
            { "cast_dad_grab", new[] { "¡Papá te tomó de la mano y corrió contigo!", "Papa t'a pris la main et court avec toi !", "Baban elini tuttu, seninle koşuyor!" } },
            { "cast_dad_leave", new[] { "Papá se fue, ¡cuidado!", "Papa est parti, attention !", "Baban gitti, dikkat!" } },
            { "cast_betray", new[] { "¡Papá te entregó a mamá! ¡Traición!", "Papa t'a livré à Maman ! Trahison !", "Baban seni annene teslim etti! İhanet!" } },
            { "cast_dad_knock", new[] { "¡Papá lo apartó del camino!", "Papa l'a écarté du chemin !", "Baban onu yoldan savurdu!" } },
            { "cast_pillow", new[] { "¡La almohada paró el golpe!", "L'oreiller a bloqué le tir !", "Yastık atışı durdurdu!" } },
            { "cast_pillow_back", new[] { "¡Tu almohada ha vuelto!", "Ton oreiller est revenu !", "Yastığın geri geldi!" } },
            { "cast_neighbour", new[] { "Um Mohammad tiene a mamá charlando", "Oum Mohammad retient Maman à bavarder", "Ümmü Muhammed anneni lafa tuttu" } },
            { "cast_ride_hp", new[] { "¡Tu vehículo aguantó el golpe!", "Ta monture a encaissé le choc !", "Aracın darbeyi kaldırdı!" } },
            { "cast_pet_cat", new[] { "Tu gato atrapó {0}", "Ton chat a attrapé {0}", "Kedin {0} kaptı" } },
            { "cast_pet_dog", new[] { "Tu perro atrapó {0}", "Ton chien a attrapé {0}", "Köpeğin {0} kaptı" } },
            { "cast_weapon_spoon", new[] { "¡Cuchara volando!", "Cuillère volante !", "Uçan kaşık!" } },
            { "cast_weapon_pot", new[] { "¡Olla volando!", "Casserole volante !", "Uçan tencere!" } },
            { "cast_weapon_broom", new[] { "¡Escoba volando!", "Balai volant !", "Uçan süpürge!" } },
            { "cast_weapon_sandal", new[] { "¡La sandalia de la abuela!", "La sandale de Mamie !", "Ninenin sandaleti!" } },
            { "who_aunt", new[] { "Tía", "Tante", "Teyze" } },
            { "who_uncle", new[] { "Tío", "Oncle", "Dayı" } },
            { "who_dad", new[] { "Papá", "Papa", "Baba" } },
            { "who_sister", new[] { "Hermana", "Sœur", "Kardeş" } },
            { "who_shop", new[] { "Abu Samir", "Abou Samir", "Ebu Samir" } },
            { "who_wed", new[] { "Invitados", "Invités", "Davetliler" } },
            { "who_teta", new[] { "Abuela", "Mamie", "Nine" } },
            { "food_kaak", new[] { "kaak de sésamo", "un kaak au sésame", "susamlı kaak" } },
            { "food_shawarma", new[] { "shawarma", "un shawarma", "döner" } },
            { "food_chips", new[] { "patatas fritas", "des chips", "cips" } },
            { "food_sandwich", new[] { "un bocadillo", "un sandwich", "sandviç" } },
            { "food_juice", new[] { "zumo", "du jus", "meyve suyu" } },
            { "food_bottle", new[] { "una botella de zumo", "une bouteille de jus", "bir şişe meyve suyu" } },
            { "food_falafel", new[] { "falafel", "des falafels", "falafel" } },
            { "food_knafeh", new[] { "knafeh", "une knafeh", "künefe" } },
        };
    }

    /// The web game's voice lines (1-20, Mom's rage lines 21-25) for the speech bubble, in five languages, with the girl's
    /// versions where the words change. EndlessDirector fires "line:N"; the runtime shows Line(N) through Hud.Say.
    /// Kept apart from Design/Voices.csv, whose eight recorded lines stay as they are.
    public static class CastLines
    {
        public const int Count = 25;

        // speaker, ar, en, es, fr, tr
        static readonly string[][] L =
        {
            null,
            new[] { "mom", "تعال هون يا ولد!", "Get back here, young man!", "¡Vuelve aquí, jovencito!", "Reviens ici, jeune homme !", "Buraya gel, delikanlı!" },
            new[] { "mom", "والله لأوريك!", "Oh, you're gonna get it!", "¡Ya verás cuando te pille!", "Tu vas voir ce que tu vas voir !", "Görürsün sen!" },
            new[] { "mom", "استنى لييجي أبوك!", "Just wait till your father gets home!", "¡Espera a que llegue tu padre!", "Attends que ton père rentre !", "Baban eve gelsin de gör!" },
            new[] { "mom", "مين ربّاك؟", "Who raised you like this?!", "¿Quién te ha educado así?", "Qui t'a élevé comme ça ?", "Seni kim böyle yetiştirdi?" },
            new[] { "mom", "وقّف قبل ما أوصلك!", "Stop before I catch you!", "¡Para antes de que te alcance!", "Arrête-toi avant que je t'attrape !", "Yakalamadan dur!" },
            new[] { "mom", "الشبشب جاي!", "Here comes the slipper!", "¡Ahí va la chancla!", "Attention, la pantoufle arrive !", "Terlik geliyor!" },
            new[] { "mom", "مسكتك!", "Gotcha!", "¡Te pillé!", "Je t'ai eu !", "Yakaladım!" },
            new[] { "mom", "يا رجل اترك الولد!", "Let go of the boy, man!", "¡Suelta al niño, hombre!", "Lâche le petit, enfin !", "Bırak çocuğu adam!" },
            new[] { "mom", "لوين رايح؟ أنا شايفتك!", "Where do you think you're going? I can see you!", "¿Adónde crees que vas? ¡Te estoy viendo!", "Tu crois aller où ? Je te vois !", "Nereye gidiyorsun? Seni görüyorum!" },
            new[] { "aunt", "مسكناه يا أختي!", "We've got him, sis!", "¡Lo tenemos, hermana!", "On le tient, sœurette !", "Yakaladık onu kardeşim!" },
            new[] { "uncle", "ولا، وين بتروح؟", "Hey kid, where are you going?", "¡Eh, chaval! ¿Adónde vas?", "Hé, petit, tu vas où ?", "Hey ufaklık, nereye?" },
            new[] { "teta", "تعال يا حبيبي بوسني!", "Come here and give Grandma a kiss!", "¡Ven a darle un beso a la abuela!", "Viens faire un bisou à Mamie !", "Gel de ninene bir öpücük ver!" },
            new[] { "sis", "ماما هون هون!", "Mom! He's over here!", "¡Mamá! ¡Está aquí!", "Maman ! Il est là !", "Anne! Burada!" },
            new[] { "dad", "يلا اركض معي!", "Come on, run with me!", "¡Vamos, corre conmigo!", "Allez, cours avec moi !", "Hadi, benimle koş!" },
            new[] { "dad", "آسف يا بابا، أمك اتصلت!", "Sorry buddy, your mom called!", "Lo siento, campeón, ¡llamó tu madre!", "Désolé, mon grand, ta mère a appelé !", "Kusura bakma evlat, annen aradı!" },
            new[] { "shop", "خود هالشيبس، عليّ!", "Here, chips on the house!", "¡Toma, patatas invita la casa!", "Tiens, les chips, c'est offert !", "Al bu cipsleri, benden!" },
            new[] { "wed", "يلا ادبك معنا!", "Come on, dance with us!", "¡Vamos, baila con nosotros!", "Allez, danse avec nous !", "Hadi, bizimle halay çek!" },
            new[] { "kid", "والله ما عملت إشي!", "I swear I didn't do anything!", "¡Te juro que no hice nada!", "Je te jure que j'ai rien fait !", "Yemin ederim bir şey yapmadım!" },
            new[] { "kid", "يا ماما سامحيني!", "Mom, I'm sorry!", "¡Mamá, perdóname!", "Maman, pardon !", "Anne, özür dilerim!" },
            new[] { "kid", "آآآه!", "Ouch!", "¡Ay!", "Aïe !", "Ah!" },
            new[] { "mom", "ولك تعال والله ما أضربك!", "Come here, I swear I won't hit you!", "¡Ven aquí, te juro que no te pego!", "Viens ici, je jure que je ne te tape pas !", "Gel buraya, yemin ederim vurmayacağım!" },
            new[] { "mom", "طوّلت بالي عليك كثير!", "I've been way too patient with you!", "¡He tenido demasiada paciencia contigo!", "J'ai été bien trop patiente avec toi !", "Sana çok sabrettim!" },
            new[] { "mom", "والله لأخلّي الشبشب يحكي!", "I swear the slipper's gonna do the talking!", "¡Te juro que la chancla va a hablar!", "Je te jure, la pantoufle va parler !", "Yemin ederim terlik konuşacak!" },
            new[] { "mom", "إذا مسكتك ما حدا رح يخلّصك!", "When I catch you, nobody's saving you!", "¡Cuando te pille, nadie te salva!", "Quand je t'attrape, personne ne te sauvera !", "Seni yakalarsam kimse kurtaramaz!" },
            new[] { "mom", "يا ويلك يا سواد ليلك!", "Oh, you are in SO much trouble!", "¡Ay, la que te espera!", "Oh, tu vas avoir de GROS ennuis !", "Ah, başın çok belada!" },
        };

        // the girl's versions (same numbers)
        static readonly Dictionary<int, string[]> G = new Dictionary<int, string[]>
        {
            { 1, new[] { "mom", "تعالي هون يا بنت!", "Get back here, young lady!", "¡Vuelve aquí, jovencita!", "Reviens ici, jeune fille !", "Buraya gel, küçük hanım!" } },
            { 8, new[] { "mom", "يا رجل اترك البنت!", "Let go of the girl, man!", "¡Suelta a la niña, hombre!", "Lâche la petite, enfin !", "Bırak kızı adam!" } },
            { 10, new[] { "aunt", "مسكناها يا أختي!", "We've got her, sis!", "¡La tenemos, hermana!", "On la tient, sœurette !", "Yakaladık onu kardeşim!" } },
            { 11, new[] { "uncle", "ولك وين رايحة؟", "Hey kiddo, where are you going?", "¡Eh, niña! ¿Adónde vas?", "Hé, petite, tu vas où ?", "Hey küçük hanım, nereye?" } },
            { 13, new[] { "sis", "ماما هون هون!", "Mom! She's over here!", "¡Mamá! ¡Está aquí!", "Maman ! Elle est là !", "Anne! Burada!" } },
            { 14, new[] { "dad", "يلا اركضي معي!", "Come on, run with me!", "¡Vamos, corre conmigo!", "Allez, cours avec moi !", "Hadi, benimle koş!" } },
            { 15, new[] { "dad", "آسف يا بابا، أمك اتصلت!", "Sorry sweetie, your mom called!", "Lo siento, cariño, ¡llamó tu madre!", "Désolé, ma chérie, ta mère a appelé !", "Kusura bakma tatlım, annen aradı!" } },
            { 21, new[] { "mom", "ولِك تعالي والله ما أضربك!", "Come here, I swear I won't hit you!", "¡Ven aquí, te juro que no te pego!", "Viens ici, je jure que je ne te tape pas !", "Gel buraya, yemin ederim vurmayacağım!" } },
        };

        static string[] Row(int n, bool girl)
        {
            if (n < 1 || n > Count) return null;
            return girl && G.TryGetValue(n, out var g) ? g : L[n];
        }

        /// Who says line n: mom, aunt, uncle, teta, sis, dad, shop, wed, kid (null for an unknown number).
        public static string Speaker(int n) => Row(n, false)?[0];

        public static string Line(int n, Lang lang, bool girl = false)
        {
            var r = Row(n, girl);
            return r == null ? "" : r[1 + (int)lang];
        }

        /// The UiText key naming who says line n in the speech bubble.
        public static string WhoKey(int n, bool girl)
        {
            switch (Speaker(n))
            {
                case "aunt": return "who_aunt";
                case "uncle": return "who_uncle";
                case "teta": return "who_teta";
                case "sis": return "who_sister";
                case "dad": return "who_dad";
                case "shop": return "who_shop";
                case "wed": return "who_wed";
                case "kid": return girl ? "who_girl" : "who_boy";
            }
            return "who_mom";
        }

        /// Parses a fired "line:N" event; -1 if it is not one.
        public static int Parse(string fired)
        {
            if (fired == null || !fired.StartsWith("line:", System.StringComparison.Ordinal)) return -1;
            return int.TryParse(fired.Substring(5), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= Count ? n : -1;
        }

        /// Mom's shouts for her anger band (web RAGE_LN), used by the quips.
        public static int[] RageLines(int band)
            => band >= 4 ? new[] { 23, 24, 25 } : band == 3 ? new[] { 21, 23, 24 } : band == 2 ? new[] { 21, 22 } : new int[0];
    }
}
