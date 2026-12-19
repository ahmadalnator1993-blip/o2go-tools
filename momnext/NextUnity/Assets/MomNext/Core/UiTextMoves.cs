using System.Collections.Generic;

namespace MomNext.Core
{
    /// The kid's new verbs (EndlessDirector.Moves.cs): the double jump, flips, the wall run, the trampoline, the wire, the
    /// handrail, the perfect landing and the trick chain, in all five languages (Arabic, English, Spanish, French, Turkish).
    public static partial class UiText
    {
        static readonly Dictionary<string, string[]> MV5 = new Dictionary<string, string[]>
        {
            { "mv_double", new[] { "دبل جمب!", "Double jump!", "¡Doble salto!", "Double saut !", "Çift zıplama!" } },
            { "mv_double_hint", new[] { "اسحب لفوق مرتين: دبل جمب لفوق الباص!", "Swipe up twice: double jump onto the bus!", "Desliza arriba dos veces: ¡doble salto al autobús!", "Glisse deux fois vers le haut : double saut sur le bus !", "İki kez yukarı kaydır: otobüse çift zıpla!" } },
            { "mv_flip", new[] { "شقلبة! +{0}", "Flip! +{0}", "¡Voltereta! +{0}", "Salto ! +{0}", "Takla! +{0}" } },
            { "mv_flip_hint", new[] { "وانت بالهوا اسحب لفوق: شقلبة!", "In the air, swipe up again: flip!", "En el aire, desliza arriba otra vez: ¡voltereta!", "En l’air, glisse encore vers le haut : salto !", "Havadayken yine yukarı kaydır: takla!" } },
            { "mv_flip_miss", new[] { "وقعت قبل ما تكمّل الشقلبة! راحت السلسلة", "Landed mid-flip! The chain is gone", "¡Caíste a media voltereta! Se fue la cadena", "Atterri en plein salto ! La chaîne est perdue", "Taklanın ortasında indin! Zincir gitti" } },
            { "mv_wall", new[] { "ركض عالحيط!", "Wall run!", "¡Carrera por la pared!", "Course sur le mur !", "Duvarda koşu!" } },
            { "mv_wall_hint", new[] { "اسحب صوب الحيط واركض عليه!", "Swipe into the wall and run along it!", "¡Desliza hacia la pared y corre por ella!", "Glisse vers le mur et cours dessus !", "Duvara doğru kaydır ve üstünde koş!" } },
            { "mv_wall_jump", new[] { "نطّة عن الحيط!", "Wall jump!", "¡Salto de pared!", "Saut du mur !", "Duvardan zıplama!" } },
            { "mv_trampoline", new[] { "ترامبولين! طِير يا بطل!", "Trampoline! Fly high!", "¡Trampolín! ¡A volar!", "Trampoline ! Envole-toi !", "Trambolin! Uç bakalım!" } },
            { "mv_trampoline_hint", new[] { "في ترامبولين فوق الباص! اطلع عليه", "A trampoline on the bus roof! Get up there", "¡Un trampolín en el techo del autobús! Sube", "Un trampoline sur le toit du bus ! Monte", "Otobüsün üstünde trambolin var! Çık üstüne" } },
            { "mv_wire", new[] { "انزل عالسلك!", "Zip down the wire!", "¡Baja por el cable!", "Descends la tyrolienne !", "Telden kay!" } },
            { "mv_wire_hint", new[] { "في سلك من آخر الباص: ضل فوق ومسكه!", "A wire from the end of the bus: stay on top and grab it!", "Un cable al final del autobús: ¡quédate arriba y agárralo!", "Un câble au bout du bus : reste en haut et attrape-le !", "Otobüsün sonunda tel var: üstte kal ve yakala!" } },
            { "mv_grind", new[] { "زحلقة عالدرابزين!", "Rail grind!", "¡Grind en la barandilla!", "Grind sur la rampe !", "Korkulukta kayış!" } },
            { "mv_rail_hint", new[] { "درابزين قدّامك! نطّ عليه بالسكيت", "A handrail ahead! Jump onto it on your ride", "¡Barandilla delante! Salta encima con tu vehículo", "Une rampe devant ! Saute dessus avec ton engin", "İleride korkuluk! Aracınla üstüne zıpla" } },
            { "mv_perfect", new[] { "هبوط مثالي! +{0}", "Perfect landing! +{0}", "¡Aterrizaje perfecto! +{0}", "Atterrissage parfait ! +{0}", "Mükemmel iniş! +{0}" } },
            { "mv_chain", new[] { "سلسلة", "Chain", "Cadena", "Chaîne", "Zincir" } },
            { "mv_chain_up", new[] { "السلسلة ×{0}! كمّل!", "Chain x{0}! Keep going!", "¡Cadena x{0}! ¡Sigue!", "Chaîne x{0} ! Continue !", "Zincir x{0}! Devam!" } },
            { "mv_chain_lost", new[] { "انكسرت السلسلة ({0})", "Chain broken ({0})", "Cadena rota ({0})", "Chaîne cassée ({0})", "Zincir koptu ({0})" } },
            { "mv_hang_hint", new[] { "ماسك بإيديك التنتين! اسحب لتحت لتنزل", "Holding on with both hands! Swipe down to drop", "¡Agarrado con las dos manos! Desliza abajo para soltarte", "Accroché à deux mains ! Glisse vers le bas pour lâcher", "İki elle tutunuyorsun! Bırakmak için aşağı kaydır" } },
        };
    }
}
