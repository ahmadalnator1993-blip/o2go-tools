using System.Collections.Generic;

namespace MomNext.Core
{
    /// The street's new moves, set pieces and cast lines, in all five languages: Arabic, English, Spanish, French, Turkish (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> G5 = new Dictionary<string, string[]>
        {
            // Mom's shout a beat before she throws (#2), and the dodge chain
            { "play_shout_boy", new[] { "ولَك يا ولد!", "Oi, you boy!", "¡Eh, tú, niño!", "Hé, toi, le garçon !", "Hey, oğlum!" } },
            { "play_shout_girl", new[] { "ولِك يا بنت!", "Oi, you girl!", "¡Eh, tú, niña!", "Hé, toi, la fille !", "Hey, kızım!" } },
            { "play_dodge_chain", new[] { "تفادي ×{0}!", "Dodge x{0}!", "¡Esquiva x{0}!", "Esquive x{0} !", "Kaçış x{0}!" } },
            // Mom's arsenal (#25): the first time each one comes, and the cue when it flies
            { "weapon_new_double", new[] { "جديد: شبشبين مرة وحدة!", "New: two slippers at once!", "¡Nuevo: dos zapatillas a la vez!", "Nouveau : deux chaussons d’un coup !", "Yeni: aynı anda iki terlik!" } },
            { "weapon_new_boomerang", new[] { "جديد: شبشب بيلفّ عالمسرب اللي جنبه!", "New: the boomerang slipper curves into the next lane!", "¡Nuevo: la zapatilla bumerán gira al carril de al lado!", "Nouveau : le chausson boomerang tourne vers la voie d’à côté !", "Yeni: bumerang terlik yan şeride kıvrılıyor!" } },
            { "weapon_new_spoon", new[] { "جديد: معالق الخشب، سريعة ورا بعض!", "New: wooden spoons, quick, one after another!", "¡Nuevo: cucharas de madera, rápidas, una tras otra!", "Nouveau : les cuillères en bois, vite, l’une après l’autre !", "Yeni: tahta kaşıklar, hızlı, art arda!" } },
            { "weapon_new_pillow", new[] { "جديد: المخدة! عريضة بس طرية", "New: the pillow! Wide but soft", "¡Nuevo: la almohada! Ancha pero blanda", "Nouveau : l’oreiller ! Large mais doux", "Yeni: yastık! Geniş ama yumuşak" } },
            { "cast_weapon_double", new[] { "شبشبين!", "Two slippers!", "¡Dos zapatillas!", "Deux chaussons !", "İki terlik!" } },
            { "cast_weapon_boomerang", new[] { "الشبشب بيلفّ!", "It curves!", "¡Que gira!", "Il tourne !", "Kıvrılıyor!" } },
            { "cast_weapon_pillow", new[] { "مخدة طايرة!", "Flying pillow!", "¡Almohada volando!", "Oreiller volant !", "Uçan yastık!" } },
            { "play_pillow_hit", new[] { "بوف! مخدة طرية", "Poof! Only a pillow", "¡Puf! Solo una almohada", "Pouf ! Juste un oreiller", "Puf! Sadece bir yastık" } },
            // Teta's house (#7)
            { "event_tetahouse", new[] { "بيت تيتا! ماما وقفت تسلّم", "Teta’s house! Mom stops to say hello", "¡La casa de la abuela! Mamá se para a saludar", "Chez Mamie ! Maman s’arrête pour dire bonjour", "Ninenin evi! Annem selam vermeye durdu" } },
            { "play_teta_hello", new[] { "أهلين يا حبيبتي! فوتي اشربي فنجان قهوة", "Hello, dear! Come in for a coffee", "¡Hola, cariño! Pasa a tomar un café", "Bonjour ma chérie ! Entre prendre un café", "Merhaba canım! Gel bir kahve iç" } },
            { "play_teta_mom", new[] { "دقيقة بس يا خالتي... الولد هرب!", "Just a minute... the kid ran off!", "Solo un minuto... ¡el niño se escapó!", "Juste une minute... le petit s’est enfui !", "Bir dakika... çocuk kaçtı!" } },
            // the set pieces (#26)
            { "section_stairs", new[] { "درج طويل! نطّ ووطّي", "Long stairs! Jump and duck", "¡Escaleras! Salta y agáchate", "Les escaliers ! Saute et baisse-toi", "Merdivenler! Zıpla ve eğil" } },
            { "section_gastruck", new[] { "شاحنة الغاز! اطلع فوق الجرار", "The gas truck! Run along the cylinders", "¡El camión del gas! Corre sobre las bombonas", "Le camion de gaz ! Cours sur les bouteilles", "Tüp kamyonu! Tüplerin üstünden koş" } },
            { "section_souk", new[] { "السوق مزحوم! دير بالك عالناس", "The souk is packed! Mind the shoppers", "¡El zoco está lleno! Cuidado con la gente", "Le souk est bondé ! Attention aux passants", "Çarşı kalabalık! İnsanlara dikkat" } },
            // the spotter aunties (#27)
            { "play_auntie_shout", new[] { "هيّو هون!", "He’s over here!", "¡Está aquí!", "Il est là !", "Burada!" } },
            { "play_auntie_shout_girl", new[] { "هيّا هون!", "She’s over here!", "¡Está aquí!", "Elle est là !", "Burada!" } },
            { "play_auntie_wave", new[] { "يا عمري! خود هالمصاري", "Aww, sweetie! Here, have some coins", "¡Ay, cariño! Toma unas monedas", "Oh, mon chou ! Tiens, des pièces", "Ay canım! Al şu bozuklukları" } },
            { "who_auntie", new[] { "الجارة", "The neighbour", "La vecina", "La voisine", "Komşu" } },
            // the cat that follows the smell of food (#28)
            { "play_cat_follow", new[] { "البسّة لاحقة ريحة الأكل!", "A cat follows the smell of food!", "¡Un gato sigue el olor de la comida!", "Un chat suit l’odeur de la nourriture !", "Bir kedi yemek kokusunu takip ediyor!" } },
            { "play_cat_trip", new[] { "يا ساتر! بسّة بين إجريّ!", "A cat?! Right under my feet!", "¿¡Un gato!? ¡Justo entre mis pies!", "Un chat ?! Juste dans mes pieds !", "Kedi mi?! Tam ayaklarımın dibinde!" } },
            // the golden letter (#21)
            { "play_letter", new[] { "حرف ذهبي!", "A golden letter!", "¡Una letra dorada!", "Une lettre dorée !", "Altın harf!" } },
            // the cousins who change the world (#17)
            { "world_night", new[] { "ركضة بالليل! الشبابيك منوّرة", "A night run! The windows are lit", "¡Carrera nocturna! Las ventanas están encendidas", "Course de nuit ! Les fenêtres sont allumées", "Gece koşusu! Pencereler ışıl ışıl" } },
            { "world_rain", new[] { "الدنيا بتشتي! دير بالك من البرك", "It’s raining! Mind the puddles", "¡Está lloviendo! Cuidado con los charcos", "Il pleut ! Attention aux flaques", "Yağmur yağıyor! Su birikintilerine dikkat" } },
            // the first stage run (#31)
            { "first_stage_boost", new[] { "أول مرحلة: مغناطيس وبالونات هدية!", "First stage: a free magnet and balloons!", "Primera fase: ¡imán y globos gratis!", "Premier niveau : aimant et ballons offerts !", "İlk bölüm: hediye mıknatıs ve balonlar!" } },
        };

        /// Every key of the play table, for the five-language test.
        public static IEnumerable<string> PlayKeys => G5.Keys;
    }
}
