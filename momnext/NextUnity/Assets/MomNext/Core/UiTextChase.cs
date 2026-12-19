using System.Collections.Generic;

namespace MomNext.Core
{
    /// Round v4, Mom and the chase (EndlessDirector.Chase.cs): the skateboard's lead and its ad, the close chase, Mom ahead
    /// of the kid, Dad's pickup, the weekly boss Um Mohammad. All five languages in one row (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> CH5 = new Dictionary<string, string[]>
        {
            // the skateboard (free the first time, then with a rewarded ad)
            { "chase_skate_lead", new[] { "عالسكيت! ماما بعدت {0} م", "Skateboard! Mom drops {0} m back", "¡Monopatín! Mamá se queda {0} m atrás", "Skate ! Maman recule de {0} m", "Kaykay! Annem {0} m geride kaldı" } },
            { "chase_skate_free", new[] { "أول مرة ببلاش!", "First ride free!", "¡La primera vez, gratis!", "La première fois, c’est gratuit !", "İlk sürüş bedava!" } },
            { "chase_skate_ad", new[] { "إعلان", "Ad", "Anuncio", "Pub", "Reklam" } },
            { "chase_skate_no_ad", new[] { "ما في إعلان هلأ، جرّب بعد شوي", "No ad right now, try again in a bit", "No hay anuncio ahora, prueba en un rato", "Pas de pub pour l’instant, réessaie bientôt", "Şu an reklam yok, birazdan tekrar dene" } },
            // the close chase (#20)
            { "chase_close", new[] { "ماما وراك بالضبط! اصمد ٥ ثواني", "Mom's right behind you! Hold on 5 seconds", "¡Mamá te pisa los talones! Aguanta 5 segundos", "Maman est juste derrière ! Tiens 5 secondes", "Annem tam arkanda! 5 saniye dayan" } },
            { "chase_close_escaped", new[] { "فلّتت منها! +{0}", "Got away from her! +{0}", "¡Te escapaste! +{0}", "Échappé ! +{0}", "Kurtuldun! +{0}" } },
            // Mom through the alley, then ahead (#19)
            { "chase_alley", new[] { "ماما دخلت الزاروب... وين راحت؟", "Mom ducked into an alley... where did she go?", "Mamá se metió en un callejón... ¿adónde fue?", "Maman a filé dans une ruelle... où est-elle ?", "Annem ara sokağa daldı... nereye gitti?" } },
            { "chase_ahead", new[] { "ماما قدّام! عالمسرب التاني بسرعة!", "Mom's ahead! Other lane, quick!", "¡Mamá está delante! ¡Al otro carril, rápido!", "Maman est devant ! Change de voie, vite !", "Annem önde! Hemen diğer şeride!" } },
            { "chase_ahead_dodged", new[] { "فلتة حلوة! +{0}", "Slipped past her! +{0}", "¡Te escurriste! +{0}", "Esquivée ! +{0}", "Yanından sıyrıldın! +{0}" } },
            { "chase_ahead_grab", new[] { "ماما مسكت قبّة القميص!", "Mom grabbed your collar!", "¡Mamá te agarró del cuello!", "Maman t’a attrapé par le col !", "Annem yakandan tuttu!" } },
            { "haz_MomAhead", new[] { "ماما اللي طلعتلك من قدّام", "Mom popping up ahead", "Mamá apareciendo delante", "Maman surgie devant", "Önünden çıkan annem" } },
            // Dad's pickup (#22)
            { "chase_pickup_coming", new[] { "بيب بيب! بابا جاي بالبكب", "Beep beep! Dad's coming in the pickup", "¡Pi, pi! Papá viene en la camioneta", "Bip bip ! Papa arrive en pick-up", "Düt düt! Babam kamyonetle geliyor" } },
            { "chase_pickup_window", new[] { "نطّ عالبكب!", "Jump into the pickup!", "¡Salta a la camioneta!", "Saute dans le pick-up !", "Kamyonete atla!" } },
            { "chase_pickup_window_girl", new[] { "نطّي عالبكب!", "Jump into the pickup!", "¡Salta a la camioneta!", "Saute dans le pick-up !", "Kamyonete atla!" } },
            { "chase_pickup_board", new[] { "بالبكب مع بابا! ماما ضلّت ورا", "In the pickup with Dad! Mom's left behind", "¡En la camioneta con papá! Mamá se queda atrás", "Dans le pick-up avec Papa ! Maman est loin derrière", "Babamla kamyonette! Annem geride kaldı" } },
            { "chase_pickup_drop", new[] { "مشوار حلو! +{0}", "Nice ride! +{0}", "¡Buen viaje! +{0}", "Belle balade ! +{0}", "Güzel yolculuk! +{0}" } },
            { "chase_pickup_missed", new[] { "راح البكب... المرة الجاي!", "Missed the pickup... next time!", "Se fue la camioneta... ¡la próxima!", "Raté le pick-up... la prochaine fois !", "Kamyoneti kaçırdın... bir dahakine!" } },
            // the weekly boss (#21)
            { "chase_boss_join", new[] { "بوس الأسبوع: أم محمد صارت مع ماما!", "Weekly boss: Um Mohammad joins Mom!", "Jefa de la semana: ¡Um Mohammad se une a Mamá!", "Boss de la semaine : Um Mohammad rejoint Maman !", "Haftanın patronu: Um Mohammad annemle birlikte!" } },
            { "chase_boss_left", new[] { "اصمد قدّام أم محمد: {0} ث", "Outlast Um Mohammad: {0} s", "Aguanta a Um Mohammad: {0} s", "Tiens face à Um Mohammad : {0} s", "Um Mohammad’a dayan: {0} sn" } },
            { "chase_boss_beaten", new[] { "غلبت أم محمد! +{0} قرش", "You beat Um Mohammad! +{0} coins", "¡Venciste a Um Mohammad! +{0} monedas", "Tu as battu Um Mohammad ! +{0} pièces", "Um Mohammad’ı yendin! +{0} altın" } },
            { "chase_boss_week", new[] { "أم محمد بترجع بعد {0} يوم", "Um Mohammad is back in {0} days", "Um Mohammad vuelve en {0} días", "Um Mohammad revient dans {0} jours", "Um Mohammad {0} gün sonra dönüyor" } },
            { "haz_Boss", new[] { "أم محمد", "Um Mohammad", "Um Mohammad", "Um Mohammad", "Um Mohammad" } },
            { "who_umm", new[] { "أم محمد", "Um Mohammad", "Um Mohammad", "Um Mohammad", "Um Mohammad" } },
        };
    }

    /// Mom's new lines (#43) and Um Mohammad's, by the moment they fit, shown as speech bubbles over whoever says them.
    /// Original, family friendly, everyday Levantine. Each row: speaker, group, Arabic, Arabic for the girl (null: the same),
    /// English, Spanish, French, Turkish. Fired as "momline:N".
    public static class ChaseLines
    {
        static readonly string[][] L =
        {
            null,
            // calm: any moment of the chase
            new[] { "mom", "calm", "يا ولد الغدا برد!", "يا بنت الغدا برد!", "Lunch is getting cold!", "¡La comida se enfría!", "Le déjeuner refroidit !", "Yemek soğuyor!" },
            new[] { "mom", "calm", "مين اللي أكل آخر حبّة كبّة؟!", null, "Who ate the last kibbeh?!", "¿Quién se comió la última croqueta?", "Qui a mangé la dernière boulette ?!", "Son içli köfteyi kim yedi?!" },
            new[] { "mom", "calm", "الحارة كلها بتتفرّج علينا!", null, "The whole street is watching us!", "¡Toda la calle nos está mirando!", "Toute la rue nous regarde !", "Bütün sokak bizi izliyor!" },
            new[] { "mom", "calm", "والله لأحكي لستّك!", null, "I swear I'm telling your grandma!", "¡Te juro que se lo cuento a tu abuela!", "Je jure que je le dis à ta grand-mère !", "Yemin ederim nineye söyleyeceğim!" },
            new[] { "mom", "calm", "إرجع ونحكي زي الكبار!", "إرجعي ونحكي زي الكبار!", "Come back and let's talk like grown-ups!", "¡Vuelve y hablemos como mayores!", "Reviens, on va parler comme des grands !", "Geri gel de büyükler gibi konuşalım!" },
            new[] { "mom", "calm", "عمرك ما ركضت هيك عالمدرسة!", "عمرك ما ركضتي هيك عالمدرسة!", "You never run like this to school!", "¡Nunca corres así para ir al cole!", "Tu ne cours jamais comme ça pour l’école !", "Okula hiç böyle koşmuyorsun!" },
            new[] { "mom", "calm", "مين كسر صحن ستّك المزهّر؟!", null, "Who broke Grandma's flowery plate?!", "¿Quién rompió el plato de flores de la abuela?", "Qui a cassé l’assiette à fleurs de Mamie ?!", "Ninenin çiçekli tabağını kim kırdı?!" },
            new[] { "mom", "calm", "بدّي أعرف مين ربّاك... آه، أنا!", "بدّي أعرف مين ربّاكي... آه، أنا!", "Who raised you like this... oh right, me!", "¿Quién te educó así...? Ah, sí, yo.", "Qui t’a élevé comme ça... ah oui, moi !", "Seni kim böyle yetiştirdi... ha, ben!" },
            new[] { "mom", "calm", "عيوني ورا راسي، شايفة كل إشي!", null, "I've got eyes in the back of my head!", "¡Tengo ojos en la nuca!", "J’ai des yeux derrière la tête !", "Ensemin arkasında da gözüm var!" },
            new[] { "mom", "calm", "إذا وصلت البيت قبلي، بستنّاك عالباب!", "إذا وصلتي البيت قبلي، بستنّاكي عالباب!", "Get home first and I'll be waiting at the door!", "Si llegas antes a casa, te espero en la puerta.", "Rentre avant moi et je t’attends à la porte !", "Eve benden önce varırsan kapıda beklerim!" },
            new[] { "mom", "calm", "وقّف! القهوة عالغاز!", "وقّفي! القهوة عالغاز!", "Stop! The coffee's on the stove!", "¡Para! ¡El café está en el fuego!", "Arrête ! Le café est sur le feu !", "Dur! Kahve ocakta!" },
            new[] { "mom", "calm", "بكرا عندك امتحان، مش وقت لعب!", null, "You've got a test tomorrow, this isn't playtime!", "¡Mañana tienes examen, no es hora de jugar!", "Tu as un contrôle demain, ce n’est pas l’heure de jouer !", "Yarın sınavın var, oyun zamanı değil!" },
            new[] { "mom", "calm", "مين علّمك تهرب هيك؟ أبوك؟!", "مين علّمك تهربي هيك؟ أبوكي؟!", "Who taught you to run like that? Your father?!", "¿Quién te enseñó a correr así? ¿Tu padre?", "Qui t’a appris à courir comme ça ? Ton père ?!", "Böyle kaçmayı kim öğretti? Baban mı?!" },
            new[] { "mom", "calm", "الصحون غسلت حالها لحالها؟!", null, "Did the dishes wash themselves?!", "¿Los platos se lavaron solos?", "La vaisselle s’est lavée toute seule ?!", "Bulaşıklar kendi kendini mi yıkadı?!" },
            new[] { "mom", "calm", "يا ربّي شو عملت لأستاهل هالولد؟", "يا ربّي شو عملت لأستاهل هالبنت؟", "What did I do to deserve this?", "¿Qué hice yo para merecer esto?", "Qu’est-ce que j’ai fait pour mériter ça ?", "Ben ne yaptım da bunu hak ettim?" },
            new[] { "mom", "calm", "حطّيت إيدك بالملوخية؟ اعترف!", "حطّيتي إيدك بالملوخية؟ اعترفي!", "Did you dip your hand in the molokhia? Confess!", "¿Metiste la mano en la molokhia? ¡Confiesa!", "Tu as mis la main dans la molokhia ? Avoue !", "Elini molohiyaya mı soktun? İtiraf et!" },
            new[] { "mom", "calm", "ولا إشي بيفوتني، فاهم؟", "ولا إشي بيفوتني، فاهمة؟", "Nothing gets past me, understood?", "Nada se me escapa, ¿entendido?", "Rien ne m’échappe, compris ?", "Benden hiçbir şey kaçmaz, anladın mı?" },
            new[] { "mom", "calm", "رح أخلّي خالتك تسكّر عليك الطريق!", null, "I'll get your auntie to block your way!", "¡Le diré a tu tía que te corte el paso!", "Je vais demander à ta tante de te barrer la route !", "Teyzene yolunu kestireceğim!" },
            new[] { "mom", "calm", "رجليّ وجعوني، بس ما رح أوقف!", null, "My feet hurt, but I'm not stopping!", "Me duelen los pies, ¡pero no paro!", "J’ai mal aux pieds, mais je ne m’arrête pas !", "Ayaklarım ağrıyor ama durmayacağım!" },
            new[] { "mom", "calm", "تخلّص الواجب وبعدين اركض قد ما بدّك!", "تخلّصي الواجب وبعدين اركضي قد ما بدّك!", "Finish your homework, then run all you like!", "Termina los deberes y luego corre lo que quieras.", "Finis tes devoirs, après tu cours autant que tu veux !", "Ödevini bitir, sonra istediğin kadar koş!" },
            new[] { "mom", "calm", "الجيران بيقولوا عنّا شو؟!", null, "What will the neighbours say?!", "¿Qué van a decir los vecinos?", "Qu’est-ce que les voisins vont dire ?!", "Komşular ne der?!" },
            new[] { "mom", "calm", "ريحة الشبشب واصلة قبلي!", null, "You can smell the slipper before you see me!", "¡La chancla huele antes de que me veas!", "On sent la pantoufle avant de me voir !", "Terliğin kokusu benden önce geliyor!" },
            // near: she is right on his heels
            new[] { "mom", "near", "قرّبت! قرّبت!", null, "Almost! Almost got you!", "¡Casi! ¡Casi te tengo!", "Presque ! Je t’ai presque !", "Az kaldı! Az kaldı!" },
            new[] { "mom", "near", "شامّة ريحتك يا شاطر!", "شامّة ريحتك يا شاطرة!", "I can smell you from here, smarty!", "¡Te huelo desde aquí, listillo!", "Je te sens d’ici, petit malin !", "Kokunu buradan alıyorum, akıllı!" },
            new[] { "mom", "near", "خطوة كمان وبتصير بإيدي!", "خطوة كمان وبتصيري بإيدي!", "One more step and you're mine!", "¡Un paso más y te tengo!", "Un pas de plus et je te tiens !", "Bir adım daha, elimdesin!" },
            new[] { "mom", "near", "حاسس فيّ ورا قفاك؟", "حاسّة فيّ ورا قفاكي؟", "Feel me breathing down your neck?", "¿Me notas en la nuca?", "Tu me sens dans ton cou ?", "Ensende nefesimi hissediyor musun?" },
            new[] { "mom", "near", "الشبشب بإيدي والهدف قدّامي!", null, "Slipper in hand, target in sight!", "¡Chancla en mano y blanco a la vista!", "Pantoufle en main, cible en vue !", "Terlik elimde, hedef karşımda!" },
            // hit: he just got knocked
            new[] { "mom", "hit", "هيييه! هيك بتتعلّم!", "هيييه! هيك بتتعلّمي!", "Ha! That'll teach you!", "¡Ja! ¡Así aprendes!", "Ha ! Ça t’apprendra !", "Ha! Bu sana ders olsun!" },
            new[] { "mom", "hit", "شفت؟ الشارع معي!", "شفتي؟ الشارع معي!", "See? Even the street is on my side!", "¿Ves? ¡Hasta la calle está de mi lado!", "Tu vois ? Même la rue est avec moi !", "Gördün mü? Sokak bile benden yana!" },
            new[] { "mom", "hit", "ما قلتلك تطلّع قدّامك؟", "ما قلتلك تطلّعي قدّامك؟", "Didn't I tell you to look where you're going?", "¿No te dije que miraras por dónde vas?", "Je ne t’avais pas dit de regarder devant toi ?", "Önüne bak demedim mi?" },
            new[] { "mom", "hit", "سلامتك... بس برضو رح أمسكك!", null, "Poor thing... but I'm still catching you!", "Pobrecito... ¡pero igual te pillo!", "Mon pauvre... mais je t’attrape quand même !", "Geçmiş olsun... ama yine de yakalayacağım!" },
            // far: he is well ahead of her
            new[] { "mom", "far", "إرجع! والله ما بحكيلك إشي!", "إرجعي! والله ما بحكيلك إشي!", "Come back! I won't say a word, promise!", "¡Vuelve! ¡Prometo no decir nada!", "Reviens ! Je ne dirai rien, promis !", "Geri dön! Söz, bir şey demeyeceğim!" },
            new[] { "mom", "far", "استنّى بس لأوصلك!", "استنّي بس لأوصلك!", "Just wait till I reach you!", "¡Espera a que te alcance!", "Attends un peu que je te rattrape !", "Bir yakalayayım da gör!" },
            new[] { "mom", "far", "مهما بعدت، العشا بالبيت!", "مهما بعدتي، العشا بالبيت!", "Run as far as you like, dinner's at home!", "Corre lo que quieras, ¡la cena es en casa!", "Cours aussi loin que tu veux, le dîner est à la maison !", "İstediğin kadar uzağa koş, akşam yemeği evde!" },
            // dodge: he keeps dodging her slippers
            new[] { "mom", "dodge", "كيف بتتزحلق هيك؟!", "كيف بتتزحلقي هيك؟!", "How are you so slippery?!", "¿Cómo puedes ser tan escurridizo?", "Comment tu fais pour glisser comme ça ?!", "Nasıl bu kadar kaygansın?!" },
            new[] { "mom", "dodge", "والله إنّك نمس!", "والله إنّك نمسة!", "You sneaky little weasel!", "¡Pero qué escurridizo eres!", "Petite anguille, va !", "Seni sinsi gelincik!" },
            new[] { "mom", "dodge", "طيب طيب، هالمرّة زبطت معك!", null, "Fine, fine, you got lucky this time!", "Vale, vale, esta vez tuviste suerte.", "Bon, bon, tu as eu de la chance cette fois !", "Peki peki, bu sefer şanslıydın!" },
            // ahead: she came through the alley and stands in front of him
            new[] { "mom", "ahead", "أنا بعرف كل زواريب الحارة!", null, "I know every alley in this neighbourhood!", "¡Me conozco todos los callejones del barrio!", "Je connais toutes les ruelles du quartier !", "Bu mahallenin her ara sokağını bilirim!" },
            new[] { "mom", "ahead", "مفاجأة! من هون أقصر!", null, "Surprise! This way's shorter!", "¡Sorpresa! ¡Por aquí es más corto!", "Surprise ! Par ici c’est plus court !", "Sürpriz! Buradan daha kısa!" },
            // skate: he got on the board
            new[] { "mom", "skate", "انزل عن هاللوح قبل ما تنكسر!", "انزلي عن هاللوح قبل ما تنكسري!", "Get off that board before you break something!", "¡Bájate de esa tabla antes de romperte algo!", "Descends de cette planche avant de te casser quelque chose !", "Bir yerini kırmadan in o tahtadan!" },
            new[] { "mom", "skate", "مين جابلك هالسكيت؟!", "مين جابلك هالسكيت؟!", "Who bought you that skateboard?!", "¿Quién te compró ese monopatín?", "Qui t’a acheté ce skate ?!", "O kaykayı sana kim aldı?!" },
            // pickup: Dad drove by and took him
            new[] { "mom", "pickup", "يا أبو العيال! وقّف السيارة!", null, "Dear! Stop the car!", "¡Cariño! ¡Para el coche!", "Chéri ! Arrête la voiture !", "Bey! Durdur arabayı!" },
            new[] { "mom", "pickup", "إنتو التنين متّفقين عليّ؟!", null, "You two are in this together?!", "¿Estáis los dos compinchados?", "Vous êtes de mèche, tous les deux ?!", "İkiniz anlaştınız mı bana karşı?!" },
            // umm: the weekly boss, Um Mohammad from next door
            new[] { "umm", "umm", "أنا معك يا جارة! وين راح؟", "أنا معك يا جارة! وين راحت؟", "I'm with you, neighbour! Where'd the kid go?", "¡Estoy contigo, vecina! ¿Adónde fue?", "Je suis avec toi, voisine ! Où est-il passé ?", "Seninleyim komşu! Nereye gitti?" },
            new[] { "umm", "umm", "تعال يا حبيبي، معي بسكوت!", "تعالي يا حبيبتي، معي بسكوت!", "Come here, sweetie, I've got biscuits!", "¡Ven, cariño, que tengo galletas!", "Viens, mon chou, j’ai des biscuits !", "Gel tatlım, bende bisküvi var!" },
            new[] { "umm", "umm", "أنا ربّيت سبعة، ما رح تفوتني!", "أنا ربّيت سبعة، ما رح تفوتيني!", "I raised seven kids, you won't get past me!", "Crié a siete hijos, ¡a mí no se me escapa nadie!", "J’ai élevé sept enfants, tu ne m’échapperas pas !", "Yedi çocuk büyüttüm, benden kaçamazsın!" },
            new[] { "umm", "umm", "محمد ابني عمره ما عمل هيك!", null, "My Mohammad never did anything like this!", "¡Mi Mohammad nunca hizo algo así!", "Mon Mohammad n’a jamais fait ça !", "Benim Mohammad hiç böyle yapmazdı!" },
            new[] { "umm", "umm", "ركبي بتوجعني... بس كمّلي يا جارة!", null, "My knees ache... keep going, neighbour!", "Me duelen las rodillas... ¡sigue, vecina!", "J’ai mal aux genoux... continue, voisine !", "Dizlerim ağrıyor... devam et komşu!" },
            new[] { "umm", "umm_done", "خلص يا جارة، أنا رايحة أعمل قهوة", null, "That's it, neighbour, I'm off to make coffee", "Ya está, vecina, me voy a hacer café", "C’est bon, voisine, je vais faire du café", "Tamam komşu, ben kahve yapmaya gidiyorum" },
        };

        public static int Count => L.Length - 1;

        static string[] Row(int n) => n >= 1 && n < L.Length ? L[n] : null;

        /// Who says line n: "mom" or "umm" (null for an unknown number).
        public static string Speaker(int n) => Row(n)?[0];
        public static string Group(int n) => Row(n)?[1];

        public static string Line(int n, Lang lang, bool girl = false)
        {
            var r = Row(n);
            if (r == null) return "";
            if (lang == Lang.Ar) return girl && r[3] != null ? r[3] : r[2];
            return r[3 + (int)lang];
        }

        /// The line numbers of a group, in order.
        public static List<int> Of(string group)
        {
            var list = new List<int>();
            for (int i = 1; i < L.Length; i++) if (L[i][1] == group) list.Add(i);
            return list;
        }

        /// Parses a fired "momline:N"; -1 if it is not one.
        public static int Parse(string fired)
        {
            if (fired == null || !fired.StartsWith("momline:", System.StringComparison.Ordinal)) return -1;
            return int.TryParse(fired.Substring(8), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) && n >= 1 && n <= Count ? n : -1;
        }

        /// A shuffled bag of one group's lines: every line comes once before any comes again, and a new round never starts
        /// with the line that ended the last one.
        public sealed class Bag
        {
            readonly List<int> _all, _left = new List<int>();
            int _last = -1;
            public Bag(string group) { _all = Of(group); }
            public int Size => _all.Count;

            public int Next(Rng rng)
            {
                if (_all.Count == 0) return -1;
                if (_left.Count == 0)
                {
                    _left.AddRange(_all);
                    for (int i = _left.Count - 1; i > 0; i--) { int j = rng.Range(0, i + 1); int t = _left[i]; _left[i] = _left[j]; _left[j] = t; }
                    if (_left.Count > 1 && _left[_left.Count - 1] == _last) { int t = _left[0]; _left[0] = _left[_left.Count - 1]; _left[_left.Count - 1] = t; }
                }
                int n = _left[_left.Count - 1]; _left.RemoveAt(_left.Count - 1);
                _last = n;
                return n;
            }
        }
    }
}
