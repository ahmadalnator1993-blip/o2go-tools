using System.Collections.Generic;

namespace MomNext.Core
{
    /// Seasons' strings, in all five languages in one row each: Arabic, English, Spanish, French, Turkish (the order of Lang).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> S5 = new Dictionary<string, string[]>
        {
            { "m_season", new[] { "الموسم", "Season", "Temporada", "Saison", "Sezon" } },
            { "season_title", new[] { "موسم {0}", "{0} season", "Temporada de {0}", "Saison {0}", "{0} sezonu" } },
            { "season_none", new[] { "ما في موسم هلأ. ارجع بالعيد!", "No season right now. Come back for the next holiday!", "No hay temporada ahora. ¡Vuelve en la próxima fiesta!", "Pas de saison en ce moment. Reviens à la prochaine fête !", "Şu an sezon yok. Bir sonraki bayramda gel!" } },
            { "season_ends", new[] { "باقي {0} يوم", "{0} days left", "Quedan {0} días", "Encore {0} jours", "{0} gün kaldı" } },
            { "season_ends_today", new[] { "آخر يوم!", "Last day!", "¡Último día!", "Dernier jour !", "Son gün!" } },
            { "season_goal_run", new[] { "اجمع {0} {1} بجولة وحدة", "Collect {0} {1} in one run", "Recoge {0} {1} en una carrera", "Ramasse {0} {1} en une course", "Bir koşuda {0} {1} topla" } },
            { "season_goal_total", new[] { "اجمع {0} {1} بالمجموع", "Collect {0} {1} in total", "Recoge {0} {1} en total", "Ramasse {0} {1} au total", "Toplam {0} {1} topla" } },
            { "season_goal_metres", new[] { "اركض {0} متر بالموسم", "Run {0} m this season", "Corre {0} m esta temporada", "Cours {0} m cette saison", "Bu sezon {0} m koş" } },
            { "season_claim", new[] { "خذ الجائزة", "Claim reward", "Reclamar premio", "Prendre la récompense", "Ödülü al" } },
            { "season_claimed", new[] { "أخذت جائزة الموسم", "Season reward claimed", "Premio de temporada reclamado", "Récompense de saison prise", "Sezon ödülü alındı" } },
            { "season_reward", new[] { "الجائزة: {0} مصاري و {1} جواهر", "Reward: {0} coins and {1} gems", "Premio: {0} monedas y {1} gemas", "Récompense : {0} pièces et {1} gemmes", "Ödül: {0} altın ve {1} mücevher" } },
            { "season_goal_done", new[] { "خلّصت هدف موسم!", "Season goal done!", "¡Meta de temporada lograda!", "Objectif de saison atteint !", "Sezon hedefi tamam!" } },
            { "season_run_tokens", new[] { "{0} هالجولة", "{0} this run", "{0} en esta carrera", "{0} cette course", "Bu koşuda {0}" } },

            { "combo_good", new[] { "حلو!", "Good!", "¡Bien!", "Bien !", "İyi!" } },
            { "combo_great", new[] { "قوي!", "Great!", "¡Genial!", "Super !", "Harika!" } },
            { "combo_amazing", new[] { "خرافي!", "Amazing!", "¡Increíble!", "Incroyable !", "Muhteşem!" } },
            { "combo_incredible", new[] { "مش طبيعي!", "Incredible!", "¡Asombroso!", "Inouï !", "İnanılmaz!" } },
            { "combo_unstoppable", new[] { "ما حدا بيوقفك!", "Unstoppable!", "¡Imparable!", "Inarrêtable !", "Durdurulamaz!" } },
            { "combo_legendary", new[] { "أسطورة!", "Legendary!", "¡Legendario!", "Légendaire !", "Efsane!" } },
            { "season_ramadan", new[] { "رمضان", "Ramadan", "Ramadán", "Ramadan", "Ramazan" } },
            { "season_eid", new[] { "العيد", "Eid", "Eid", "l'Aïd", "Bayram" } },
            { "season_summer", new[] { "الصيف", "Summer", "Verano", "Été", "Yaz" } },
            { "season_winter", new[] { "الشتا", "Winter", "Invierno", "Hiver", "Kış" } },
            { "season_christmas", new[] { "الميلاد", "Christmas", "Navidad", "Noël", "Noel" } },
            { "season_newyear", new[] { "راس السنة", "New Year", "Año Nuevo", "Nouvel An", "Yılbaşı" } },
            { "season_football", new[] { "بطولة الكورة", "Football cup", "Copa de fútbol", "Coupe de foot", "Futbol kupası" } },
            { "season_wedding", new[] { "الأعراس", "Weddings", "Bodas", "Mariages", "Düğünler" } },

            { "token_lantern", new[] { "فوانيس", "lanterns", "faroles", "lanternes", "fener" } },
            { "token_maamoul", new[] { "معمول", "maamoul cookies", "galletas maamoul", "maamouls", "mamul" } },
            { "token_icecream", new[] { "بوظة", "ice creams", "helados", "glaces", "dondurma" } },
            { "token_snowflake", new[] { "ندف ثلج", "snowflakes", "copos", "flocons", "kar tanesi" } },
            { "token_gift", new[] { "هدايا", "gifts", "regalos", "cadeaux", "hediye" } },
            { "token_firework", new[] { "ألعاب نارية", "fireworks", "fuegos", "feux d'artifice", "havai fişek" } },
            { "token_football", new[] { "طابات", "footballs", "balones", "ballons", "top" } },
            { "token_rose", new[] { "وردات", "roses", "rosas", "roses", "gül" } },
        };
    }
}
